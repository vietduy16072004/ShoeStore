using BEShoe.DTO;

namespace BEShoe.Interfaces
{
    public interface IShipmentService
    {
        Task<IEnumerable<ShipmentResponseDto>> GetAllShipmentsAsync();
        Task<(bool Success, string Message, ShipmentTrackingDto? Data)> GetShipmentTrackingAsync(long shipmentId);
        Task<(bool Success, string Message, ShipmentTrackingDto? Data)> GetUserShipmentTrackingAsync(long shipmentId, Guid userId);
    }
}
