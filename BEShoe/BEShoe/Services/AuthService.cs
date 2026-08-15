using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Models;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace BEShoe.Services
{
    public class AuthService : IAuthService
    {
        private const int CustomerRoleId = 1;
        private const string PermissionClaimType = "permission";

        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IEmailService? _emailService;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly ILogger<AuthService>? _logger;

        public AuthService(
            ApplicationDbContext context,
            IConfiguration configuration,
            IEmailService? emailService = null,
            IPasswordHasher<User>? passwordHasher = null,
            ILogger<AuthService>? logger = null)
        {
            _context = context;
            _configuration = configuration;
            _emailService = emailService;
            _passwordHasher = passwordHasher ?? new PasswordHasher<User>();
            _logger = logger;
        }

        public async Task<(bool Success, string Message, string? Token, string? Role, string? Username, Guid? UserId, string? Fullname, bool MustChangePassword)> LoginAsync(LoginRequestDto dto)
        {
            var user = await UsersWithAuthorization()
                .FirstOrDefaultAsync(u => u.Username == dto.Username);

            if (user == null || !VerifyPassword(user, dto.Password))
                return (false, "Sai tên đăng nhập hoặc mật khẩu!", null, null, null, null, null, false);

            if (!user.IsActive)
                return (false, "Tài khoản đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.", null, null, null, null, null, false);

            if (user.Role == null || !user.Role.IsActive)
                return (false, "Tài khoản chưa được gán vai trò hợp lệ!", null, null, null, null, null, false);

            if (user.MustChangePassword && user.TemporaryPasswordExpiresAt <= DateTime.UtcNow)
                return (false, "Mật khẩu tạm thời đã hết hạn. Vui lòng yêu cầu cấp lại mật khẩu.", null, null, null, null, null, false);

            if (!IsPasswordHash(user.Password))
            {
                user.Password = _passwordHasher.HashPassword(user, dto.Password);
                await _context.SaveChangesAsync();
            }

            var token = GenerateJwtToken(user);
            return (true, "Đăng nhập thành công!", token, user.Role.Role_Name, user.Username, user.User_Id, user.Fullname, user.MustChangePassword);
        }

        public async Task<(bool Success, string Message, string? Token, string? Role, string? Username, Guid? UserId, string? Fullname, bool MustChangePassword)> LoginWithGoogleAsync(GoogleLoginRequestDto dto)
        {
            var clientId = _configuration["Authentication:Google:ClientId"];
            if (string.IsNullOrWhiteSpace(clientId))
                return (false, "Chưa cấu hình Google Client ID.", null, null, null, null, null, false);

            GoogleJsonWebSignature.Payload payload;
            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(
                    dto.Credential,
                    new GoogleJsonWebSignature.ValidationSettings
                    {
                        Audience = new[] { clientId }
                    });
            }
            catch (InvalidJwtException)
            {
                return (false, "Thông tin xác thực Google không hợp lệ hoặc đã hết hạn.", null, null, null, null, null, false);
            }

            if (string.IsNullOrWhiteSpace(payload.Subject) ||
                string.IsNullOrWhiteSpace(payload.Email) ||
                !payload.EmailVerified)
            {
                return (false, "Tài khoản Google chưa xác minh email.", null, null, null, null, null, false);
            }

            var user = await UsersWithAuthorization()
                .FirstOrDefaultAsync(item => item.Provider == "Google" && item.ProviderId == payload.Subject);

            if (user == null)
            {
                user = await UsersWithAuthorization()
                    .FirstOrDefaultAsync(item => item.Email == payload.Email);

                if (user == null)
                {
                    var customerRole = await _context.Roles
                        .Include(role => role.RolePermissions)!
                            .ThenInclude(rolePermission => rolePermission.Permission)
                        .FirstOrDefaultAsync(
                            role => role.Role_Id == CustomerRoleId && role.Role_Name == "Customer" && role.IsActive);

                    if (customerRole == null)
                        return (false, "Vai trò Customer chưa được cấu hình!", null, null, null, null, null, false);

                    var usernameBase = payload.Email.Split('@')[0];
                    var username = usernameBase;
                    var suffix = 1;

                    while (await _context.Users.AnyAsync(item => item.Username == username))
                    {
                        username = $"{usernameBase}{suffix++}";
                    }

                    user = new User
                    {
                        User_Id = Guid.NewGuid(),
                        Username = username,
                        Password = string.Empty,
                        Email = payload.Email,
                        Fullname = string.IsNullOrWhiteSpace(payload.Name) ? username : payload.Name,
                        Role_Id = customerRole.Role_Id,
                        Role = customerRole,
                        Provider = "Google",
                        ProviderId = payload.Subject,
                        IsActive = true
                    };
                    user.Password = _passwordHasher.HashPassword(user, GenerateTemporaryPassword());

                    _context.Users.Add(user);
                }
                else
                {
                    if (!user.IsActive)
                        return (false, "Tài khoản đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.", null, null, null, null, null, false);

                    if (user.Role == null || !user.Role.IsActive)
                        return (false, "Tài khoản chưa được gán vai trò hợp lệ!", null, null, null, null, null, false);

                    user.Provider = "Google";
                    user.ProviderId = payload.Subject;

                    if (string.IsNullOrWhiteSpace(user.Fullname) && !string.IsNullOrWhiteSpace(payload.Name))
                        user.Fullname = payload.Name;
                }

                await _context.SaveChangesAsync();
            }

            if (!user.IsActive)
                return (false, "Tài khoản đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.", null, null, null, null, null, false);

            if (user.Role == null || !user.Role.IsActive)
                return (false, "Tài khoản chưa được gán vai trò hợp lệ!", null, null, null, null, null, false);

            var token = GenerateJwtToken(user);
            return (true, "Đăng nhập Google thành công!", token, user.Role.Role_Name, user.Username, user.User_Id, user.Fullname, false);
        }

        public async Task<(bool Success, string Message)> RegisterAsync(RegisterRequestDto dto)
        {
            if (await _context.Users.AnyAsync(u => u.Username == dto.Username))
                return (false, "Tên đăng nhập đã tồn tại!");

            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return (false, "Email này đã được đăng ký!");

            var customerRole = await _context.Roles.FirstOrDefaultAsync(
                role => role.Role_Id == CustomerRoleId && role.Role_Name == "Customer" && role.IsActive);

            if (customerRole == null)
                return (false, "Vai trò Customer chưa được cấu hình!");

            var newUser = new User
            {
                User_Id = Guid.NewGuid(),
                Username = dto.Username,
                Password = string.Empty,
                Email = dto.Email,
                Fullname = dto.Fullname,
                DateOfBirth = dto.DateOfBirth,
                Phone = dto.Phone,
                Address = dto.Address,
                Role_Id = customerRole.Role_Id,
                Role = customerRole,
                IsActive = true
            };
            newUser.Password = _passwordHasher.HashPassword(newUser, dto.Password);

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();

            return (true, "Đăng ký tài khoản thành công!");
        }

        public async Task<(bool Success, string Message)> ForgotPasswordAsync(ForgotPasswordDto dto)
        {
            const string genericMessage = "Nếu email tồn tại trong hệ thống, mật khẩu tạm thời sẽ được gửi đến hộp thư của bạn.";
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _context.Users.FirstOrDefaultAsync(item => item.Email.ToLower() == normalizedEmail);

            if (user == null)
                return (true, genericMessage);

            if (!user.IsActive)
                return (false, "Tài khoản đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.");

            if (_emailService == null)
                return (false, "Dịch vụ gửi email chưa được cấu hình.");

            var oldPassword = user.Password;
            var oldMustChangePassword = user.MustChangePassword;
            var oldExpiresAt = user.TemporaryPasswordExpiresAt;
            var temporaryPassword = GenerateTemporaryPassword();
            var expiresAt = DateTime.UtcNow.AddMinutes(30);

            user.Password = _passwordHasher.HashPassword(user, temporaryPassword);
            user.MustChangePassword = true;
            user.TemporaryPasswordExpiresAt = expiresAt;
            await _context.SaveChangesAsync();

            try
            {
                await _emailService.SendTemporaryPasswordAsync(new TemporaryPasswordEmailDto
                {
                    RecipientEmail = user.Email,
                    RecipientName = user.Fullname,
                    Username = user.Username,
                    TemporaryPassword = temporaryPassword,
                    ExpiresAtUtc = expiresAt
                });

                return (true, genericMessage);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Không thể gửi mật khẩu tạm thời cho người dùng {UserId}", user.User_Id);

                user.Password = oldPassword;
                user.MustChangePassword = oldMustChangePassword;
                user.TemporaryPasswordExpiresAt = oldExpiresAt;
                await _context.SaveChangesAsync();

                return (false, "Không thể gửi email khôi phục mật khẩu. Vui lòng thử lại sau.");
            }
        }

        public async Task<UserProfileResponseDto?> GetProfileAsync(Guid userId)
        {
            var user = await UsersWithAuthorization()
                .FirstOrDefaultAsync(u => u.User_Id == userId && u.IsActive);
            if (user == null) return null;

            return new UserProfileResponseDto
            {
                User_Id = user.User_Id,
                Username = user.Username,
                Email = user.Email,
                Fullname = user.Fullname,
                Phone = user.Phone,
                DateOfBirth = user.DateOfBirth,
                Address = user.Address,
                Role = user.Role?.Role_Name ?? string.Empty,
                MustChangePassword = user.MustChangePassword,
                Permissions = user.Role?.RolePermissions?
                    .Where(rolePermission => rolePermission.Permission != null)
                    .Select(rolePermission => rolePermission.Permission_Id)
                    .Distinct()
                    .ToList() ?? new List<string>()
            };
        }

        public async Task<(bool Success, string Message)> EditProfileAsync(Guid userId, UpdateProfileDto dto)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return (false, "Không tìm thấy người dùng!");
            if (!user.IsActive) return (false, "Tài khoản đã bị vô hiệu hóa.");

            if (await _context.Users.AnyAsync(u => u.Email == dto.Email && u.User_Id != userId))
                return (false, "Email đã được sử dụng bởi tài khoản khác!");

            user.Email = dto.Email;
            user.Phone = dto.Phone;
            user.Address = dto.Address;
            user.Fullname = dto.Fullname;
            user.DateOfBirth = dto.DateOfBirth;

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            return (true, "Cập nhật hồ sơ thành công!");
        }

        public async Task<(bool Success, string Message)> ChangePasswordAsync(Guid userId, ChangePasswordDto dto)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return (false, "Không tìm thấy người dùng!");
            if (!user.IsActive) return (false, "Tài khoản đã bị vô hiệu hóa.");

            if (!VerifyPassword(user, dto.OldPassword))
                return (false, "Mật khẩu cũ không đúng!");

            if (dto.NewPassword == dto.OldPassword)
                return (false, "Mật khẩu mới không được trùng mật khẩu cũ!");

            user.Password = _passwordHasher.HashPassword(user, dto.NewPassword);
            user.MustChangePassword = false;
            user.TemporaryPasswordExpiresAt = null;
            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            return (true, "Cập nhật mật khẩu thành công!");
        }

        private IQueryable<User> UsersWithAuthorization()
        {
            return _context.Users
                .Include(user => user.Role)
                    .ThenInclude(role => role!.RolePermissions)!
                    .ThenInclude(rolePermission => rolePermission.Permission);
        }

        private bool VerifyPassword(User user, string suppliedPassword)
        {
            if (!IsPasswordHash(user.Password))
                return user.Password == suppliedPassword;

            try
            {
                return _passwordHasher.VerifyHashedPassword(user, user.Password, suppliedPassword)
                    != PasswordVerificationResult.Failed;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static bool IsPasswordHash(string password)
        {
            return password.StartsWith("AQAAAA", StringComparison.Ordinal);
        }

        private static string GenerateTemporaryPassword()
        {
            const string lower = "abcdefghijkmnopqrstuvwxyz";
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string digits = "23456789";
            const string symbols = "!@#$%";
            var allCharacters = lower + upper + digits + symbols;

            var characters = new List<char>
            {
                lower[RandomNumberGenerator.GetInt32(lower.Length)],
                upper[RandomNumberGenerator.GetInt32(upper.Length)],
                digits[RandomNumberGenerator.GetInt32(digits.Length)],
                symbols[RandomNumberGenerator.GetInt32(symbols.Length)]
            };

            while (characters.Count < 12)
            {
                characters.Add(allCharacters[RandomNumberGenerator.GetInt32(allCharacters.Length)]);
            }

            for (var index = characters.Count - 1; index > 0; index--)
            {
                var targetIndex = RandomNumberGenerator.GetInt32(index + 1);
                (characters[index], characters[targetIndex]) = (characters[targetIndex], characters[index]);
            }

            return new string(characters.ToArray());
        }

        private string GenerateJwtToken(User user)
        {
            var jwtKey = _configuration["JwtConfig:Secret"] ?? "Dung-Chuoi-Nay-De-Test-Tam-Thoi-Bao-Mat-1234567890!!!";
            var key = Encoding.ASCII.GetBytes(jwtKey);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.User_Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role?.Role_Name ?? string.Empty)
            };

            claims.AddRange(user.Role?.RolePermissions?
                .Select(rolePermission => rolePermission.Permission_Id)
                .Distinct()
                .Select(permissionId => new Claim(PermissionClaimType, permissionId))
                ?? Enumerable.Empty<Claim>());

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddDays(7),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);

            return tokenHandler.WriteToken(token);
        }
    }
}
