using BEShoe.DTO;

namespace BEShoe.Interfaces
{
    public interface IEmailService
    {
        Task SendOrderConfirmationAsync(OrderConfirmationEmailDto dto, CancellationToken cancellationToken = default);
        Task SendTemporaryPasswordAsync(TemporaryPasswordEmailDto dto, CancellationToken cancellationToken = default);
        Task SendVoucherAssignmentAsync(VoucherAssignmentEmailDto dto, CancellationToken cancellationToken = default);
    }
}
