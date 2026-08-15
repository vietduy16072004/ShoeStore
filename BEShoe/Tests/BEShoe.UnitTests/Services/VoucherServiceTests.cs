using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.Interfaces;
using BEShoe.Models;
using BEShoe.Services;
using BEShoe.UnitTests.TestHelpers;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BEShoe.UnitTests.Services;

public class VoucherServiceTests
{
    [Fact]
    public async Task ValidateForOrderAsync_PercentageVoucher_RespectsMaximumDiscount()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        database.Context.Vouchers.Add(CreateVoucher(
            code: "SAVE20",
            discountType: VoucherDiscountType.Percentage,
            discountValue: 20m,
            maxDiscount: 50_000m,
            allowGuest: true));
        await database.Context.SaveChangesAsync();

        var service = CreateService(database);
        var result = await service.ValidateForOrderAsync(null, "save20", 500_000m);

        result.Success.Should().BeTrue();
        result.Code.Should().Be("SAVE20");
        result.DiscountAmount.Should().Be(50_000m);
    }

    [Fact]
    public async Task ValidateForOrderAsync_ZeroMaximumDiscount_IsTreatedAsUnlimited()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        database.Context.Vouchers.Add(CreateVoucher(
            code: "HALFPRICE",
            discountType: VoucherDiscountType.Percentage,
            discountValue: 50m,
            maxDiscount: 0m,
            allowGuest: true));
        await database.Context.SaveChangesAsync();

        var service = CreateService(database);
        var result = await service.ValidateForOrderAsync(null, "HALFPRICE", 2_250_000m);

        result.Success.Should().BeTrue();
        result.DiscountAmount.Should().Be(1_125_000m);
    }

    [Fact]
    public async Task ValidateForOrderAsync_AssignedVoucher_RejectsUnassignedUser()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        database.Context.Vouchers.Add(CreateVoucher(
            code: "PRIVATE50",
            discountType: VoucherDiscountType.FixedAmount,
            discountValue: 50_000m,
            distributionType: VoucherDistributionType.Assigned));
        await database.Context.SaveChangesAsync();

        var service = CreateService(database);
        var result = await service.ValidateForOrderAsync(Guid.NewGuid(), "PRIVATE50", 500_000m);

        result.Success.Should().BeFalse();
        result.Message.Should().Contain("chưa được cấp");
    }

    [Fact]
    public async Task CreateAsync_PercentageAboveOneHundred_IsRejected()
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var service = CreateService(database);

        var result = await service.CreateAsync(new VoucherRequestDto
        {
            Code = "INVALID",
            Name = "Voucher không hợp lệ",
            DiscountType = VoucherDiscountType.Percentage,
            DiscountValue = 101m,
            StartDate = DateTime.Now.AddHours(-1),
            EndDate = DateTime.Now.AddDays(1),
            DistributionType = VoucherDistributionType.Public,
            AllowGuest = true
        });

        result.Success.Should().BeFalse();
        result.Message.Should().Contain("100%");
        database.Context.Vouchers.Should().BeEmpty();
    }

    private static VoucherService CreateService(SqliteUnitTestDatabase database)
    {
        var emailService = new Mock<IEmailService>();
        return new VoucherService(
            database.Context,
            new PriceService(database.Context),
            emailService.Object,
            NullLogger<VoucherService>.Instance);
    }

    private static Voucher CreateVoucher(
        string code,
        VoucherDiscountType discountType,
        decimal discountValue,
        decimal? maxDiscount = null,
        VoucherDistributionType distributionType = VoucherDistributionType.Public,
        bool allowGuest = false) => new()
    {
        Code = code,
        Name = code,
        DiscountType = discountType,
        DiscountValue = discountValue,
        MaxDiscountAmount = maxDiscount,
        MinOrderValue = 0,
        StartDate = DateTime.Now.AddDays(-1),
        EndDate = DateTime.Now.AddDays(1),
        DistributionType = distributionType,
        AllowGuest = allowGuest,
        IsActive = true,
        CreatedAt = DateTime.Now
    };
}
