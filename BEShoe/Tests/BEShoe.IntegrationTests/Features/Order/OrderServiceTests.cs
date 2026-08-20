using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Models;
using BEShoe.Services;
using BEShoe.Services.ExternalServices;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace BEShoe.IntegrationTests.Features.Order;

public class OrderServiceTests
{
    [Fact]
    public async Task GetOrderDetail_ShouldEnforceUserOwnership()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var otherUser = await TestDataFactory.CreateUserAsync(database);
        var order = await CreateOrderAsync(database, owner, Status.InProgress);
        var service = CreateService(database);

        var ownerResult = await service.GetOrderDetailAsync(order.Order_Id, owner.User_Id);
        var otherResult = await service.GetOrderDetailAsync(order.Order_Id, otherUser.User_Id);

        ownerResult.Success.Should().BeTrue();
        ownerResult.Data!.Items.Should().ContainSingle();
        otherResult.Success.Should().BeFalse();
        otherResult.Data.Should().BeNull();
    }

    [Fact]
    public async Task UpdateStatus_ShouldAllowOnlyConfiguredTransition()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var order = await CreateOrderAsync(database, owner, Status.InProgress);
        var service = CreateService(database);

        var invalid = await service.UpdateStatusAsync(order.Order_Id, Status.Success);
        var valid = await service.UpdateStatusAsync(order.Order_Id, Status.Confirmed);

        invalid.Success.Should().BeFalse();
        valid.Success.Should().BeTrue();
        (await database.Context.Orders.FindAsync(order.Order_Id))!.Status.Should().Be(Status.Confirmed);
    }

    [Fact]
    public async Task UpdateStatus_ToSuccess_ShouldSnapshotDeliveryTime()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var order = await CreateOrderAsync(database, owner, Status.Shipping);

        var result = await CreateService(database).UpdateStatusAsync(order.Order_Id, Status.Success);

        result.Success.Should().BeTrue();
        var saved = await database.Context.Orders.FindAsync(order.Order_Id);
        saved!.DeliveredAt.Should().NotBeNull();
    }

    [Fact]
    public async Task CancelOrder_ShouldRestoreStockAndReverseVoucherUsage()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var order = await CreateOrderAsync(database, owner, Status.InProgress);
        var detail = await database.Context.OrderDetails
            .Include(x => x.ProductDetails)
            .SingleAsync(x => x.Order_Id == order.Order_Id);
        var stockBefore = detail.ProductDetails!.Quantity;
        var voucher = new BEShoe.Models.Voucher
        {
            Code = $"TEST-{Guid.NewGuid():N}",
            Name = "Order test voucher",
            DiscountType = VoucherDiscountType.FixedAmount,
            DiscountValue = 10_000m,
            MinOrderValue = 0,
            StartDate = DateTime.Now.AddDays(-1),
            EndDate = DateTime.Now.AddDays(1),
            UsageLimit = 10,
            IsActive = true,
            DistributionType = VoucherDistributionType.Public,
            AllowGuest = true,
            CreatedAt = DateTime.Now
        };
        database.Context.Vouchers.Add(voucher);
        await database.Context.SaveChangesAsync();
        database.Context.VoucherUsages.Add(new VoucherUsage
        {
            Voucher_Id = voucher.Voucher_Id,
            Order_Id = order.Order_Id,
            User_Id = owner.User_Id,
            DiscountAmount = 10_000m,
            UsedAt = DateTime.Now
        });
        await database.Context.SaveChangesAsync();

        var result = await CreateService(database).CancelOrderAsync(order.Order_Id, owner.User_Id);

        result.Success.Should().BeTrue();
        var savedOrder = await database.Context.Orders.FindAsync(order.Order_Id);
        savedOrder!.Status.Should().Be(Status.Canceled);
        var savedDetail = await database.Context.ProductDetails.FindAsync(detail.ProductDetail_Id);
        savedDetail!.Quantity.Should().Be(stockBefore + detail.Quantity);
        var usage = await database.Context.VoucherUsages.SingleAsync();
        usage.IsReversed.Should().BeTrue();
        usage.ReversedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task CancelOrder_ShouldRejectAnotherUsersOrder()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var otherUser = await TestDataFactory.CreateUserAsync(database);
        var order = await CreateOrderAsync(database, owner, Status.InProgress);

        var result = await CreateService(database).CancelOrderAsync(order.Order_Id, otherUser.User_Id);

        result.Success.Should().BeFalse();
        (await database.Context.Orders.FindAsync(order.Order_Id))!.Status.Should().Be(Status.InProgress);
    }

    [Fact]
    public async Task GetUserHistory_ShouldReturnOnlyOwnedOrdersInDateRange()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var otherUser = await TestDataFactory.CreateUserAsync(database);
        var included = await CreateOrderAsync(database, owner, Status.InProgress, DateTime.Today);
        await CreateOrderAsync(database, owner, Status.InProgress, DateTime.Today.AddMonths(-2));
        await CreateOrderAsync(database, otherUser, Status.InProgress, DateTime.Today);

        var result = (await CreateService(database).GetUserOrdersHistoryAsync(
            owner.User_Id,
            DateTime.Today.AddDays(-1),
            DateTime.Today.AddDays(1))).ToList();

        result.Should().ContainSingle(x => x.Order_Id == included.Order_Id);
    }

    [Fact]
    public async Task CancelVnpayOrder_WhenRefundIsAccepted_ShouldCancelAndRestoreStock()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var order = await CreatePaidVnpayOrderAsync(database, owner);
        var detail = await database.Context.OrderDetails
            .Include(item => item.ProductDetails)
            .SingleAsync(item => item.Order_Id == order.Order_Id);
        var stockBefore = detail.ProductDetails!.Quantity;
        var refundService = new StubVnpayRefundService
        {
            Result = new VnpayRefundResultDto
            {
                Accepted = true,
                ResponseCode = "00",
                TransactionStatus = "05",
                Message = "Refund request accepted",
                RefundTransactionNo = "RF-9001"
            }
        };

        var result = await CreateService(database, refundService)
            .CancelOrderAsync(order.Order_Id, owner.User_Id);

        result.Success.Should().BeTrue();
        result.Message.Should().Contain("đang xử lý");
        refundService.CallCount.Should().Be(1);
        refundService.LastRequest.Should().NotBeNull();
        refundService.LastRequest!.MerchantTransactionReference.Should().Be("8124");
        refundService.LastRequest.VnpayTransactionNo.Should().Be("9001");
        refundService.LastRequest.Amount.Should().Be(order.Totalprice);

        var savedOrder = await database.Context.Orders.FindAsync(order.Order_Id);
        savedOrder!.Status.Should().Be(Status.Canceled);
        var savedDetail = await database.Context.ProductDetails.FindAsync(detail.ProductDetail_Id);
        savedDetail!.Quantity.Should().Be(stockBefore + detail.Quantity);

        var refund = await database.Context.VnpayRefundTransactions.SingleAsync();
        refund.Status.Should().Be(VnpayRefundStatus.Processing);
        refund.VnpayRefundTransactionNo.Should().Be("RF-9001");
    }

    [Fact]
    public async Task CancelVnpayOrder_WhenRefundIsRejected_ShouldKeepOrderAndStockUnchanged()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var order = await CreatePaidVnpayOrderAsync(database, owner);
        var detail = await database.Context.OrderDetails
            .Include(item => item.ProductDetails)
            .SingleAsync(item => item.Order_Id == order.Order_Id);
        var stockBefore = detail.ProductDetails!.Quantity;
        var refundService = new StubVnpayRefundService
        {
            Result = new VnpayRefundResultDto
            {
                Accepted = false,
                ResponseCode = "91",
                TransactionStatus = "09",
                Message = "Transaction not found"
            }
        };

        var result = await CreateService(database, refundService)
            .CancelOrderAsync(order.Order_Id, owner.User_Id);

        result.Success.Should().BeFalse();
        result.Message.Should().Contain("VNPay chưa tiếp nhận");
        (await database.Context.Orders.FindAsync(order.Order_Id))!.Status.Should().Be(Status.InProgress);
        (await database.Context.ProductDetails.FindAsync(detail.ProductDetail_Id))!.Quantity.Should().Be(stockBefore);
        (await database.Context.VnpayRefundTransactions.SingleAsync()).Status.Should().Be(VnpayRefundStatus.Rejected);
    }

    [Fact]
    public async Task CancelVnpayOrder_WhenRepeated_ShouldNotRequestOrRestoreTwice()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var order = await CreatePaidVnpayOrderAsync(database, owner);
        var detail = await database.Context.OrderDetails
            .Include(item => item.ProductDetails)
            .SingleAsync(item => item.Order_Id == order.Order_Id);
        var stockBefore = detail.ProductDetails!.Quantity;
        var refundService = new StubVnpayRefundService();
        var service = CreateService(database, refundService);

        var first = await service.CancelOrderAsync(order.Order_Id, owner.User_Id);
        var second = await service.CancelOrderAsync(order.Order_Id, owner.User_Id);

        first.Success.Should().BeTrue();
        second.Success.Should().BeTrue();
        refundService.CallCount.Should().Be(1);
        (await database.Context.VnpayRefundTransactions.CountAsync()).Should().Be(1);
        (await database.Context.ProductDetails.FindAsync(detail.ProductDetail_Id))!
            .Quantity.Should().Be(stockBefore + detail.Quantity);
    }

    private static OrderService CreateService(
        SqliteTestDatabase database,
        IVnpayRefundService? refundService = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();
        return new OrderService(
            database.Context,
            new GhnService(new HttpClient(), configuration),
            refundService ?? new StubVnpayRefundService());
    }

    private static async Task<BEShoe.Models.Order> CreatePaidVnpayOrderAsync(
        SqliteTestDatabase database,
        BEShoe.Models.User owner)
    {
        var order = await CreateOrderAsync(database, owner, Status.InProgress);
        order.VnpayTxnRef = "9001";
        database.Context.VnpayCheckoutSessions.Add(new VnpayCheckoutSession
        {
            PaymentId = 8124,
            TransactionDate = "20260819110000",
            User_Id = owner.User_Id,
            CheckoutMode = "cart",
            Fullname = owner.Fullname,
            PhoneNumber = order.PhoneNumber,
            Email = order.Email,
            Address = order.Address,
            ProvinceId = order.ProvinceId,
            DistrictId = order.DistrictId,
            WardCode = order.WardCode,
            ShippingFee = order.ShippingFee,
            Subtotal = order.Subtotal,
            Totalprice = order.Totalprice,
            ItemsJson = "[]",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(30),
            IsCompleted = true,
            CompletedAt = DateTime.UtcNow,
            Order_Id = order.Order_Id,
            TransactionNo = "9001"
        });
        await database.Context.SaveChangesAsync();
        return order;
    }

    private static async Task<BEShoe.Models.Order> CreateOrderAsync(
        SqliteTestDatabase database,
        BEShoe.Models.User owner,
        Status status,
        DateTime? orderDate = null)
    {
        var catalog = await TestDataFactory.CreateCatalogAsync(database, stock: 2);
        var order = new BEShoe.Models.Order
        {
            User_Id = owner.User_Id,
            OrderDate = orderDate ?? DateTime.Now,
            Fullname = owner.Fullname,
            Email = owner.Email,
            PhoneNumber = "0900000000",
            Address = "1 Test Street",
            ProvinceId = 1,
            DistrictId = 1,
            WardCode = "001",
            Subtotal = 1_000_000m,
            ShippingFee = 30_000m,
            Totalprice = 1_030_000m,
            Status = status,
            WarrantyMonths = 6
        };
        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();
        database.Context.OrderDetails.Add(new OrderDetail
        {
            Order_Id = order.Order_Id,
            ProductDetail_Id = catalog.ProductDetail.ProductDetail_Id,
            Quantity = 1,
            Price = 1_000_000m
        });
        await database.Context.SaveChangesAsync();
        return order;
    }

    private sealed class StubVnpayRefundService : IVnpayRefundService
    {
        public int CallCount { get; private set; }
        public VnpayRefundRequestDto? LastRequest { get; private set; }
        public VnpayRefundResultDto Result { get; set; } = new()
        {
            Accepted = true,
            ResponseCode = "00",
            TransactionStatus = "05",
            Message = "Refund request accepted",
            RefundTransactionNo = "RF-DEFAULT"
        };

        public Task<VnpayRefundResultDto> RefundFullPaymentAsync(VnpayRefundRequestDto request)
        {
            CallCount++;
            LastRequest = request;
            return Task.FromResult(Result);
        }
    }
}
