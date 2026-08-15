# Hệ thống kiểm thử BEShoe

## Mục đích

Thư mục `Tests` chứa hai test project có trách nhiệm riêng:

- `BEShoe.UnitTests`: kiểm tra hành vi tính giá và bộ lọc phân quyền trong phạm vi cô lập. Vì implementation hiện tại của `PriceService` và `RequirePermissionAttribute` truy cập trực tiếp `ApplicationDbContext`, test dùng một SQLite in-memory riêng thay cho database thật.
- `BEShoe.IntegrationTests`: kiểm tra `CartService` và `CheckoutService` cùng Entity Framework Core, quan hệ dữ liệu và transaction bằng SQLite in-memory.

Không test nào đọc connection string từ `appsettings`, chạy migration, truy cập database thật hoặc gọi VNPay, GHN, Google hay Gemini.

## Mười nhóm kiểm thử

1. Giữ nguyên giá gốc khi không có chương trình giảm giá hợp lệ.
2. Áp dụng đúng chương trình giảm giá đang hoạt động.
3. Bỏ qua chương trình chưa bắt đầu, đã kết thúc hoặc không hoạt động.
4. Tạo CartItem khi biến thể chưa có trong giỏ.
5. Tăng số lượng CartItem hiện có mà không tạo bản ghi trùng.
6. Từ chối số lượng giỏ vượt tồn kho và bảo toàn dữ liệu.
7. Từ chối checkout khi giỏ hàng trống.
8. Từ chối checkout khi thiếu tồn kho và bảo toàn giỏ hàng.
9. Checkout COD thành công: tạo Order/OrderDetail, trừ kho và xóa giỏ.
10. Cho phép Admin hoặc nhân viên có quyền và từ chối nhân viên thiếu quyền.

Một số nhóm dùng `[Theory]`, vì vậy số lần thực thi được test runner báo cáo có thể lớn hơn 10 nhóm logic.

## Công nghệ

- xUnit
- FluentAssertions
- Moq
- Microsoft.NET.Test.Sdk
- Microsoft.EntityFrameworkCore.Sqlite 6.0.36

SQLite connection được giữ mở suốt từng test. Mỗi test gọi `EnsureCreated` trên database in-memory độc lập và dispose toàn bộ context/connection sau khi hoàn tất.

## Chạy kiểm thử

Từ thư mục `BEShoe` chứa solution:

```powershell
dotnet test BEShoe.sln
```

Chạy riêng unit test:

```powershell
dotnet test Tests/BEShoe.UnitTests/BEShoe.UnitTests.csproj
```

Chạy riêng integration test:

```powershell
dotnet test Tests/BEShoe.IntegrationTests/BEShoe.IntegrationTests.csproj
```

Chạy với mức log chi tiết hơn:

```powershell
dotnet test BEShoe.sln --logger "console;verbosity=normal"
```
