using BEShoe.Data;
using BEShoe.Extensions; // Import các hàm cấu hình mở rộng
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.StaticFiles;
using System.Text.Json.Serialization;
using BEShoe.Hubs.Chat;

var builder = WebApplication.CreateBuilder(args);

// ===================================================  =====
// 1. CẤU HÌNH DATABASE
// ========================================================
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ========================================================
// 2. GỌI CÁC EXTENSION METHODS (CLEAN ARCHITECTURE)
// ========================================================
builder.Services.AddApplicationServices(builder.Configuration);     // Đăng ký toàn bộ DI (Services, API bên thứ 3)
builder.Services.AddCustomCors();                                  // Cấu hình CORS cho React
builder.Services.AddCustomJwtAuthentication(builder.Configuration); // Cấu hình Token JWT
builder.Services.AddCustomSwagger();                               // Cấu hình giao diện Swagger

// ========================================================
// 3. CẤU HÌNH CONTROLLERS & JSON
// ========================================================
builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Bỏ qua vòng lặp tham chiếu JSON
    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

builder.Services.AddSignalR();

var app = builder.Build();

// ========================================================
// 4. HTTP REQUEST PIPELINE (MIDDLEWARES)
// ========================================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowReactApp");

var staticContentTypes = new FileExtensionContentTypeProvider();
staticContentTypes.Mappings[".avif"] = "image/avif";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = staticContentTypes
});

// Xác thực & Phân quyền bắt buộc phải nằm trước MapControllers
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHub<ChatHub>("/chatHub");

await PermissionSeeder.SeedPermissionsAutomatically(app.Services);

app.Run();
