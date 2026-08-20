using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Models;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Runtime.Serialization;
using VNPAY.Models;

namespace BEShoe.IntegrationTests.Services;

public class CheckoutServiceTests
{
    [Fact]
    public async Task ProcessCheckoutAsync_WhenCartIsEmpty_ShouldRejectWithoutCreatingOrder()
    {
        // Arrange
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var service = CreateService(database);
        var request = CreateCodRequest();

        // Act
        var result = await service.ProcessCheckoutAsync(user.User_Id, request);

        // Assert
        result.Success.Should().BeFalse();
        result.OrderId.Should().BeNull();
        (await database.Context.Orders.AsNoTracking().CountAsync()).Should().Be(0);
        (await database.Context.OrderDetails.AsNoTracking().CountAsync()).Should().Be(0);
        (await database.Context.CartItems.AsNoTracking().CountAsync()).Should().Be(0);
        (await database.Context.ProductDetails.AsNoTracking().CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task ProcessCheckoutAsync_WhenStockIsInsufficient_ShouldRollbackAndPreserveCart()
    {
        // Arrange
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var catalog = await TestDataFactory.CreateCatalogAsync(database, stock: 1);
        database.Context.CartItems.Add(new CartItem
        {
            User_Id = user.User_Id,
            ProductDetail_Id = catalog.ProductDetail.ProductDetail_Id,
            Quantity = 2,
            Price = 2_000_000m,
            DateCreated = DateTime.Now
        });
        await database.Context.SaveChangesAsync();

        var service = CreateService(database);
        var request = CreateCodRequest();

        // Act
        var result = await service.ProcessCheckoutAsync(user.User_Id, request);

        // Assert
        result.Success.Should().BeFalse();
        result.OrderId.Should().BeNull();
        (await database.Context.Orders.AsNoTracking().CountAsync()).Should().Be(0);
        (await database.Context.OrderDetails.AsNoTracking().CountAsync()).Should().Be(0);

        var cartItem = await database.Context.CartItems.AsNoTracking().SingleAsync();
        cartItem.Quantity.Should().Be(2);
        cartItem.Price.Should().Be(2_000_000m);

        var detail = await database.Context.ProductDetails
            .AsNoTracking()
            .SingleAsync(item => item.ProductDetail_Id == catalog.ProductDetail.ProductDetail_Id);
        detail.Quantity.Should().Be(1);
    }

    [Fact]
    public async Task ProcessCheckoutAsync_WhenCodOrderIsValid_ShouldCreateOrderReduceStockAndClearCart()
    {
        // Arrange
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var catalog = await TestDataFactory.CreateCatalogAsync(database, stock: 5);
        var returnPolicy = await database.Context.ReturnPolicies.SingleAsync();
        returnPolicy.ReturnWindowDays = 12;
        database.Context.CartItems.Add(new CartItem
        {
            User_Id = user.User_Id,
            ProductDetail_Id = catalog.ProductDetail.ProductDetail_Id,
            Quantity = 2,
            Price = 1_800_000m,
            DateCreated = DateTime.Now
        });
        await database.Context.SaveChangesAsync();

        var emailService = new CapturingEmailService();
        var service = CreateService(database, emailService: emailService);
        var request = CreateCodRequest(shippingFee: 30_000m);

        // Act
        var result = await service.ProcessCheckoutAsync(user.User_Id, request);

        // Assert
        result.Success.Should().BeTrue();
        result.OrderId.Should().NotBeNull();

        var order = await database.Context.Orders
            .AsNoTracking()
            .SingleAsync(item => item.Order_Id == result.OrderId);
        order.User_Id.Should().Be(user.User_Id);
        order.Totalprice.Should().Be(1_830_000m);
        order.ShippingFee.Should().Be(30_000m);
        order.Status.Should().Be(Status.InProgress);
        order.VnpayTxnRef.Should().BeNull();
        order.Fullname.Should().Be(request.Fullname);
        order.PhoneNumber.Should().Be(request.PhoneNumber);
        order.Email.Should().Be(request.Email);
        order.Address.Should().Be(request.Address);
        order.ReturnWindowDays.Should().Be(12);

        var orderDetails = await database.Context.OrderDetails
            .AsNoTracking()
            .Where(item => item.Order_Id == order.Order_Id)
            .ToListAsync();
        orderDetails.Should().ContainSingle();
        orderDetails.Single().ProductDetail_Id.Should().Be(catalog.ProductDetail.ProductDetail_Id);
        orderDetails.Single().Quantity.Should().Be(2);
        orderDetails.Single().Price.Should().Be(900_000m);

        var detail = await database.Context.ProductDetails
            .AsNoTracking()
            .SingleAsync(item => item.ProductDetail_Id == catalog.ProductDetail.ProductDetail_Id);
        detail.Quantity.Should().Be(3);

        var remainingCartItems = await database.Context.CartItems
            .AsNoTracking()
            .Where(item => item.User_Id == user.User_Id)
            .CountAsync();
        remainingCartItems.Should().Be(0);

        var email = emailService.OrderConfirmationEmail;
        email.Should().NotBeNull();
        email!.RecipientEmail.Should().Be(request.Email);
        email.RecipientName.Should().Be(request.Fullname);
        email.OrderId.Should().Be(order.Order_Id);
        email.Address.Should().Be(request.Address);
        email.PhoneNumber.Should().Be(request.PhoneNumber);
        email.PaymentMethod.Should().Contain("COD");
        email.PaymentStatus.Should().Be("Chưa thanh toán");
        email.ShippingFee.Should().Be(30_000m);
        email.TotalPrice.Should().Be(1_830_000m);
        email.ReturnWindowDays.Should().Be(12);
        email.Items.Should().ContainSingle();
        email.Items.Single().ProductName.Should().Be(catalog.Product.Product_Name);
        email.Items.Single().SizeName.Should().Be(catalog.Size.Size_Name);
        email.Items.Single().VariantName.Should().Be(catalog.Variant.Variants_Name);
        email.Items.Single().Quantity.Should().Be(2);
        email.Items.Single().UnitPrice.Should().Be(900_000m);
    }

    [Fact]
    public async Task ProcessBuyNowAsync_WhenGuestOrderIsValid_ShouldCreateOrderWithoutUserAndReduceStock()
    {
        // Arrange
        await using var database = await SqliteTestDatabase.CreateAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(
            database,
            price: 1_000_000m,
            stock: 5,
            directDiscount: 10);
        var service = CreateService(database);
        var request = new BuyNowCheckoutRequestDto
        {
            Fullname = "Khach vang lai",
            PhoneNumber = "0900000001",
            Email = "guest@example.test",
            Address = "2 Guest Street",
            ProvinceId = 1,
            DistrictId = 2,
            WardCode = "00001",
            ShippingFee = 30_000m,
            Note = "Guest buy now integration test",
            PaymentMethod = "COD",
            ProductDetailId = catalog.ProductDetail.ProductDetail_Id,
            Quantity = 2
        };

        // Act
        var result = await service.ProcessBuyNowAsync(null, request);

        // Assert
        result.Success.Should().BeTrue();
        result.OrderId.Should().NotBeNull();

        var order = await database.Context.Orders
            .AsNoTracking()
            .SingleAsync(item => item.Order_Id == result.OrderId);
        order.User_Id.Should().BeNull();
        order.Totalprice.Should().Be(1_830_000m);
        order.ShippingFee.Should().Be(30_000m);
        order.Status.Should().Be(Status.InProgress);
        order.Fullname.Should().Be(request.Fullname);

        var orderDetail = await database.Context.OrderDetails
            .AsNoTracking()
            .SingleAsync(item => item.Order_Id == order.Order_Id);
        orderDetail.ProductDetail_Id.Should().Be(catalog.ProductDetail.ProductDetail_Id);
        orderDetail.Quantity.Should().Be(2);
        orderDetail.Price.Should().Be(900_000m);

        var productDetail = await database.Context.ProductDetails
            .AsNoTracking()
            .SingleAsync(item => item.ProductDetail_Id == catalog.ProductDetail.ProductDetail_Id);
        productDetail.Quantity.Should().Be(3);
        (await database.Context.CartItems.AsNoTracking().CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task ProcessVnpayReturnAsync_WhenCustomerCancels_ShouldNotCreateOrderAndShouldKeepStockAndCart()
    {
        // Arrange
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var catalog = await TestDataFactory.CreateCatalogAsync(database, stock: 5);
        database.Context.CartItems.Add(new CartItem
        {
            User_Id = user.User_Id,
            ProductDetail_Id = catalog.ProductDetail.ProductDetail_Id,
            Quantity = 2,
            Price = 2_000_000m,
            DateCreated = DateTime.Now
        });

        database.Context.VnpayCheckoutSessions.Add(new VnpayCheckoutSession
        {
            User_Id = user.User_Id,
            PaymentId = 8123,
            TransactionDate = "20260819110000",
            CheckoutMode = "cart",
            Fullname = user.Fullname,
            PhoneNumber = "0900000000",
            Email = "customer@gmail.com",
            Address = "1 Test Street",
            ProvinceId = 1,
            DistrictId = 2,
            WardCode = "00001",
            Totalprice = 2_025_000m,
            ShippingFee = 25_000m,
            ItemsJson = $"[{{\"ProductDetailId\":{catalog.ProductDetail.ProductDetail_Id},\"Quantity\":2,\"UnitPrice\":1000000}}]",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(30)
        });
        await database.Context.SaveChangesAsync();

        var emailService = new CapturingEmailService();
        var service = CreateService(
            database,
            new VnpayServiceProvider(new CancelledVnpayService()),
            emailService);
        var httpContext = new DefaultHttpContext();
        httpContext.Request.QueryString = new QueryString(
            "?vnp_TxnRef=8123&vnp_ResponseCode=24&vnp_TransactionStatus=02");

        // Act
        var result = await service.ProcessVnpayReturnAsync(httpContext.Request);

        // Assert
        result.Success.Should().BeFalse();
        result.ReturnToCheckout.Should().BeTrue();
        result.CheckoutMode.Should().Be("cart");
        result.OrderId.Should().BeNull();
        result.Message.Should().Contain("hủy thanh toán VNPay");

        (await database.Context.Orders.AsNoTracking().CountAsync()).Should().Be(0);
        (await database.Context.OrderDetails.AsNoTracking().CountAsync()).Should().Be(0);
        (await database.Context.CartItems.AsNoTracking().CountAsync()).Should().Be(1);
        (await database.Context.VnpayCheckoutSessions.AsNoTracking().CountAsync()).Should().Be(0);

        var unchangedDetail = await database.Context.ProductDetails
            .AsNoTracking()
            .SingleAsync(item => item.ProductDetail_Id == catalog.ProductDetail.ProductDetail_Id);
        unchangedDetail.Quantity.Should().Be(5);
        emailService.OrderConfirmationEmail.Should().BeNull();
    }

    [Fact]
    public async Task ProcessVnpayReturnAsync_WhenPaymentSucceeds_ShouldCreateInProgressOrderReduceStockAndClearCart()
    {
        // Arrange
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var catalog = await TestDataFactory.CreateCatalogAsync(database, stock: 5);
        var returnPolicy = await database.Context.ReturnPolicies.SingleAsync();
        returnPolicy.ReturnWindowDays = 9;
        database.Context.CartItems.Add(new CartItem
        {
            User_Id = user.User_Id,
            ProductDetail_Id = catalog.ProductDetail.ProductDetail_Id,
            Quantity = 2,
            Price = 2_000_000m,
            DateCreated = DateTime.Now
        });

        database.Context.VnpayCheckoutSessions.Add(new VnpayCheckoutSession
        {
            User_Id = user.User_Id,
            PaymentId = 8124,
            TransactionDate = "20260819110000",
            CheckoutMode = "cart",
            Fullname = user.Fullname,
            PhoneNumber = "0900000000",
            Email = "customer@gmail.com",
            Address = "1 Test Street",
            ProvinceId = 1,
            DistrictId = 2,
            WardCode = "00001",
            Totalprice = 2_025_000m,
            ShippingFee = 25_000m,
            ItemsJson = $"[{{\"ProductDetailId\":{catalog.ProductDetail.ProductDetail_Id},\"Quantity\":2,\"UnitPrice\":1000000}}]",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(30)
        });
        await database.Context.SaveChangesAsync();

        var emailService = new CapturingEmailService();
        var service = CreateService(
            database,
            new VnpayServiceProvider(new CancelledVnpayService()),
            emailService);
        var httpContext = new DefaultHttpContext();
        httpContext.Request.QueryString = new QueryString(
            "?vnp_TxnRef=8124&vnp_ResponseCode=00&vnp_TransactionStatus=00&vnp_TransactionNo=9001");

        // Act
        var result = await service.ProcessVnpayReturnAsync(httpContext.Request);

        // Assert
        result.Success.Should().BeTrue();
        result.ReturnToCheckout.Should().BeFalse();
        result.OrderId.Should().NotBeNull();

        var paidOrder = await database.Context.Orders.AsNoTracking().SingleAsync();
        paidOrder.Status.Should().Be(Status.InProgress);
        paidOrder.VnpayTxnRef.Should().Be("9001");
        paidOrder.ReturnWindowDays.Should().Be(9);
        (await database.Context.OrderDetails.AsNoTracking().CountAsync()).Should().Be(1);
        (await database.Context.CartItems.AsNoTracking().CountAsync()).Should().Be(0);

        var reducedDetail = await database.Context.ProductDetails
            .AsNoTracking()
            .SingleAsync(item => item.ProductDetail_Id == catalog.ProductDetail.ProductDetail_Id);
        reducedDetail.Quantity.Should().Be(3);

        var completedSession = await database.Context.VnpayCheckoutSessions.AsNoTracking().SingleAsync();
        completedSession.IsCompleted.Should().BeTrue();
        completedSession.Order_Id.Should().Be(paidOrder.Order_Id);
        completedSession.TransactionNo.Should().Be("9001");

        var email = emailService.OrderConfirmationEmail;
        email.Should().NotBeNull();
        email!.OrderId.Should().Be(paidOrder.Order_Id);
        email.PaymentMethod.Should().Be("VNPay");
        email.PaymentStatus.Should().Be("Đã thanh toán");
        email.ReturnWindowDays.Should().Be(9);
        email.Items.Should().ContainSingle();
        email.Items.Single().Quantity.Should().Be(2);
    }

    private static CheckoutService CreateService(
        SqliteTestDatabase database,
        IServiceProvider? serviceProvider = null,
        IEmailService? emailService = null)
    {
        var configuration = new ConfigurationBuilder().Build();
        return new CheckoutService(
            database.Context,
            serviceProvider ?? new RejectExternalServicesProvider(),
            configuration,
            emailService: emailService);
    }

    private static CheckoutRequestDto CreateCodRequest(decimal shippingFee = 25_000m)
    {
        return new CheckoutRequestDto
        {
            Fullname = "Nguoi nhan kiem thu",
            PhoneNumber = "0900000000",
            Email = "checkout@example.test",
            Address = "1 Test Street",
            ProvinceId = 1,
            DistrictId = 2,
            WardCode = "00001",
            ShippingFee = shippingFee,
            Note = "Integration test",
            PaymentMethod = "COD"
        };
    }

    private sealed class RejectExternalServicesProvider : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            throw new InvalidOperationException(
                $"Integration test COD khong duoc phep resolve dich vu ngoai: {serviceType.FullName}");
        }
    }

    private sealed class VnpayServiceProvider : IServiceProvider
    {
        private readonly IVnPayService _vnpayService;

        public VnpayServiceProvider(IVnPayService vnpayService)
        {
            _vnpayService = vnpayService;
        }

        public object? GetService(Type serviceType)
        {
            return serviceType == typeof(IVnPayService) ? _vnpayService : null;
        }
    }

    private sealed class CancelledVnpayService : IVnPayService
    {
        public PaymentUrlDetail CreatePaymentUrl(decimal totalAmount)
        {
            throw new NotSupportedException();
        }

        public VnpayPaymentResult GetPaymentResult(HttpRequest request)
        {
#pragma warning disable SYSLIB0050
            return (VnpayPaymentResult)FormatterServices.GetUninitializedObject(typeof(VnpayPaymentResult));
#pragma warning restore SYSLIB0050
        }
    }

    private sealed class CapturingEmailService : IEmailService
    {
        public OrderConfirmationEmailDto? OrderConfirmationEmail { get; private set; }

        public Task SendOrderConfirmationAsync(
            OrderConfirmationEmailDto dto,
            CancellationToken cancellationToken = default)
        {
            OrderConfirmationEmail = dto;
            return Task.CompletedTask;
        }

        public Task SendTemporaryPasswordAsync(
            TemporaryPasswordEmailDto dto,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendVoucherAssignmentAsync(
            VoucherAssignmentEmailDto dto,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
