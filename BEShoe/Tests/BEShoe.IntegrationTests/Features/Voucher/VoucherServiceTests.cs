using BEShoe.DTO;
using BEShoe.Enums;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Interfaces;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace BEShoe.IntegrationTests.Features.Voucher;

public class VoucherServiceTests
{
    [Fact]
    public async Task CreateAndUpdate_ShouldNormalizeCodeAndPersistChanges()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = CreateService(database, new RecordingEmailService());
        var dto = ValidRequest(" save20 ");

        var created = await service.CreateAsync(dto);
        var voucherId = await database.Context.Vouchers.Select(x => x.Voucher_Id).SingleAsync();
        dto.Code = "summer20";
        dto.Name = "Summer campaign";
        var updated = await service.UpdateAsync(voucherId, dto);

        created.Success.Should().BeTrue();
        updated.Success.Should().BeTrue();
        var saved = await database.Context.Vouchers.FindAsync(voucherId);
        saved!.Code.Should().Be("SUMMER20");
        saved.Name.Should().Be("Summer campaign");
    }

    [Fact]
    public async Task Create_ShouldRejectDuplicateNormalizedCode()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = CreateService(database, new RecordingEmailService());
        await service.CreateAsync(ValidRequest("WELCOME"));

        var duplicate = await service.CreateAsync(ValidRequest(" welcome "));

        duplicate.Success.Should().BeFalse();
        (await database.Context.Vouchers.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Distribute_ShouldAssignEachVoucherOnceAndSendOneEmailPerUser()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var firstUser = await TestDataFactory.CreateUserAsync(database);
        var secondUser = await TestDataFactory.CreateUserAsync(database);
        var email = new RecordingEmailService();
        var service = CreateService(database, email);
        var dto = ValidRequest("PRIVATE10");
        dto.DistributionType = VoucherDistributionType.Assigned;
        dto.AllowGuest = false;
        await service.CreateAsync(dto);
        var voucherId = await database.Context.Vouchers.Select(x => x.Voucher_Id).SingleAsync();
        var request = new VoucherDistributionRequestDto
        {
            VoucherIds = new List<int> { voucherId },
            UserIds = new List<Guid> { firstUser.User_Id, secondUser.User_Id },
            SendEmail = true
        };

        var first = await service.DistributeAsync(request);
        var second = await service.DistributeAsync(request);

        first.AssignedCount.Should().Be(2);
        first.EmailSuccessCount.Should().Be(2);
        second.AssignedCount.Should().Be(0);
        second.DuplicateCount.Should().Be(2);
        email.VoucherEmails.Should().HaveCount(2);
        (await database.Context.UserVouchers.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Available_ShouldRespectAssignmentAndGuestVisibility()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var assignedUser = await TestDataFactory.CreateUserAsync(database);
        var otherUser = await TestDataFactory.CreateUserAsync(database);
        var service = CreateService(database, new RecordingEmailService());
        var publicVoucher = ValidRequest("PUBLIC10");
        publicVoucher.AllowGuest = true;
        publicVoucher.UsageLimitPerUser = null;
        await service.CreateAsync(publicVoucher);
        var assignedVoucher = ValidRequest("PRIVATE10");
        assignedVoucher.DistributionType = VoucherDistributionType.Assigned;
        assignedVoucher.AllowGuest = false;
        await service.CreateAsync(assignedVoucher);
        var privateId = await database.Context.Vouchers
            .Where(x => x.Code == "PRIVATE10")
            .Select(x => x.Voucher_Id)
            .SingleAsync();
        await service.DistributeAsync(new VoucherDistributionRequestDto
        {
            VoucherIds = new List<int> { privateId },
            UserIds = new List<Guid> { assignedUser.User_Id },
            SendEmail = false
        });

        var guest = (await service.GetAvailableAsync(null)).Select(x => x.Code);
        var assigned = (await service.GetAvailableAsync(assignedUser.User_Id)).Select(x => x.Code);
        var other = (await service.GetAvailableAsync(otherUser.User_Id)).Select(x => x.Code);

        guest.Should().Contain("PUBLIC10").And.NotContain("PRIVATE10");
        assigned.Should().Contain(new[] { "PUBLIC10", "PRIVATE10" });
        other.Should().Contain("PUBLIC10").And.NotContain("PRIVATE10");
    }

    [Fact]
    public async Task DeleteOrDeactivate_ShouldDeleteUnusedAndDeactivateReferencedVoucher()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var service = CreateService(database, new RecordingEmailService());
        await service.CreateAsync(ValidRequest("UNUSED"));
        await service.CreateAsync(ValidRequest("ASSIGNED"));
        var unusedId = await database.Context.Vouchers.Where(x => x.Code == "UNUSED").Select(x => x.Voucher_Id).SingleAsync();
        var assignedId = await database.Context.Vouchers.Where(x => x.Code == "ASSIGNED").Select(x => x.Voucher_Id).SingleAsync();
        await service.DistributeAsync(new VoucherDistributionRequestDto
        {
            VoucherIds = new List<int> { assignedId },
            UserIds = new List<Guid> { user.User_Id },
            SendEmail = false
        });

        var deleted = await service.DeleteOrDeactivateAsync(unusedId);
        var deactivated = await service.DeleteOrDeactivateAsync(assignedId);

        deleted.Success.Should().BeTrue();
        deactivated.Success.Should().BeTrue();
        (await database.Context.Vouchers.FindAsync(unusedId)).Should().BeNull();
        (await database.Context.Vouchers.FindAsync(assignedId))!.IsActive.Should().BeFalse();
    }

    private static VoucherService CreateService(SqliteTestDatabase database, IEmailService emailService) =>
        new(
            database.Context,
            new PriceService(database.Context),
            emailService,
            NullLogger<VoucherService>.Instance);

    private static VoucherRequestDto ValidRequest(string code) => new()
    {
        Code = code,
        Name = code.Trim(),
        DiscountType = VoucherDiscountType.Percentage,
        DiscountValue = 10,
        MaxDiscountAmount = 100_000m,
        MinOrderValue = 0,
        StartDate = DateTime.Now.AddDays(-1),
        EndDate = DateTime.Now.AddDays(2),
        UsageLimit = 100,
        UsageLimitPerUser = 1,
        DistributionType = VoucherDistributionType.Public,
        ShowOnHome = true,
        AllowGuest = false,
        IsActive = true
    };

    private sealed class RecordingEmailService : IEmailService
    {
        public List<VoucherAssignmentEmailDto> VoucherEmails { get; } = new();

        public Task SendOrderConfirmationAsync(OrderConfirmationEmailDto dto, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task SendTemporaryPasswordAsync(TemporaryPasswordEmailDto dto, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task SendVoucherAssignmentAsync(VoucherAssignmentEmailDto dto, CancellationToken cancellationToken = default)
        {
            VoucherEmails.Add(dto);
            return Task.CompletedTask;
        }
    }
}
