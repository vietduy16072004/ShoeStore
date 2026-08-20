using BEShoe.Services;
using BEShoe.Services.ExternalServices;
using BEShoe.Services.BackgroundServices;
using BEShoe.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System;
using System.Collections.Generic;
using System.Security.Claims;

using BEShoe.Interfaces;
using BEShoe.Interfaces.Chat;
using BEShoe.Models;
using BEShoe.Services.Chat;
using BEShoe.Settings;
using Microsoft.AspNetCore.Identity;

namespace BEShoe.Extensions
{
    public static class ServiceCollectionExtensions
    {
        // 1. ĐĂNG KÝ CÁC SERVICES (DEPENDENCY INJECTION)
        public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Các Service nghiệp vụ nội bộ
            services.AddScoped<PriceService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ICatalogService, CatalogService>();
            services.AddScoped<IBrandService, BrandService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<ISizeService, SizeService>();
            services.AddScoped<IVariantService, VariantService>();
            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<IProductDetailService, ProductDetailService>();
            services.AddScoped<IDiscountEventService, DiscountEventService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<ICartService, CartService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IShipmentService, ShipmentService>();
            services.AddScoped<ICheckoutService, CheckoutService>();
            services.AddScoped<IProductCommentService, ProductCommentService>();
            services.AddScoped<IChatService, ChatService>();
            services.AddScoped<IChatMessagingService, ChatMessagingService>();
            services.AddScoped<IChatBotOrchestrator, ChatBotOrchestrator>();
            services.AddScoped<IChatContextService, ChatContextService>();
            services.AddScoped<IChatNotificationService, ChatNotificationService>();
            services.AddScoped<IReportService, ReportService>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<IVoucherService, VoucherService>();
            services.AddScoped<IReturnService, ReturnService>();
            services.AddScoped<IWarrantyService, WarrantyService>();
            services.AddHostedService<VnpayCheckoutSessionCleanupService>();
            services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
            services.AddScoped<IEmailService, SmtpEmailService>();
            services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

            // Bật dịch vụ truy cập HttpContext cho thư viện VNPAY và các dịch vụ khác (Sửa lỗi Exception khi Build)
            services.AddHttpContextAccessor();

            // Các External Service (Bên thứ 3)
            services.AddHttpClient<GhnService>();
            services.AddHttpClient<GeminiApiService>();
            services.AddHttpClient<IVnpayRefundService, VnpayRefundService>();
            VNPAY.Extensions.ServiceCollectionExtensions.AddVnpayClient(services, options =>
            {
                var vnpaySection = configuration.GetSection("Vnpay");

                options.TmnCode = vnpaySection["TmnCode"] ?? string.Empty;
                options.HashSecret = vnpaySection["HashSecret"] ?? string.Empty;
                options.BaseUrl = vnpaySection["BaseUrl"] ?? string.Empty;
                options.CallbackUrl = vnpaySection["CallbackUrl"] ?? string.Empty;
                options.Version = vnpaySection["Version"] ?? "2.1.0";
                options.OrderType = vnpaySection["OrderType"] ?? "other";
            });
            services.AddScoped<IVnPayService, VnPayService>();

            return services;
        }

        // 2. CẤU HÌNH JWT AUTHENTICATION
        public static IServiceCollection AddCustomJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var jwtSecret = configuration["JwtConfig:Secret"];
            if (string.IsNullOrEmpty(jwtSecret))
            {
                throw new ArgumentNullException(nameof(jwtSecret), "Vui lòng cấu hình JwtConfig:Secret trong appsettings.json");
            }

            var key = Encoding.ASCII.GetBytes(jwtSecret);

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/chatHub"))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async context =>
                    {
                        var userIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                        if (!Guid.TryParse(userIdValue, out var userId))
                        {
                            context.Fail("Thông tin xác thực người dùng không hợp lệ.");
                            return;
                        }

                        var dbContext = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                        var isActive = await dbContext.Users
                            .AsNoTracking()
                            .AnyAsync(user => user.User_Id == userId && user.IsActive);

                        if (!isActive)
                        {
                            context.Fail("Tài khoản đã bị vô hiệu hóa.");
                        }
                    }
                };
            });

            return services;
        }

        // 3. CẤU HÌNH CORS
        public static IServiceCollection AddCustomCors(this IServiceCollection services)
        {
            services.AddCors(options =>
            {
                options.AddPolicy("AllowReactApp", policy =>
                {
                    policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials();
                });
            });

            return services;
        }

        // 4. CẤU HÌNH SWAGGER VỚI JWT
        public static IServiceCollection AddCustomSwagger(this IServiceCollection services)
        {
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "BEShoe API", Version = "v1" });

                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "JWT Authorization header.\r\n\r\nCú pháp: Nhập 'Bearer' [khoảng trắng] và dán Token của bạn vào.\r\n\r\nVí dụ: 'Bearer 12345abcdef...'",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer"
                });

                c.AddSecurityRequirement(new OpenApiSecurityRequirement()
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            },
                            Scheme = "oauth2",
                            Name = "Bearer",
                            In = ParameterLocation.Header,
                        },
                        new List<string>()
                    }
                });
            });

            return services;
        }
    }
}
