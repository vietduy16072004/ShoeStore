using BEShoe.Data;
using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Models;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.Services
{
    public class ShipmentService : IShipmentService
    {
        private readonly ApplicationDbContext _context;

        public ShipmentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ShipmentResponseDto>> GetAllShipmentsAsync()
        {
            return await _context.Shipments
                .Include(s => s.Order).ThenInclude(o => o.AppUser)
                .Include(s => s.Carrier)
                .OrderByDescending(s => s.Shipment_Id) // Sửa theo model
                .Select(s => new ShipmentResponseDto
                {
                    Shipment_Id = s.Shipment_Id, // Sửa theo model
                    Order_Id = s.Order.Order_Id,
                    CustomerName = s.Order.Fullname ?? s.Order.AppUser!.Fullname,
                    CarrierName = s.Carrier != null ? s.Carrier.CarrierName : "GHN",
                    TrackingCode = s.TrackingCode,
                    ExpectedDeliveryTime = s.ExpectedDeliveryTime,
                    ActualShippingFee = s.ActualShippingFee
                })
                .ToListAsync();
        }

        public async Task<(bool Success, string Message, ShipmentTrackingDto? Data)> GetShipmentTrackingAsync(long shipmentId)
        {
            var shipment = await TrackingQuery()
                .FirstOrDefaultAsync(s => s.Shipment_Id == shipmentId);

            if (shipment == null) return (false, "Không tìm thấy vận đơn", null);

            return (true, "Thành công", MapTracking(shipment));
        }

        public async Task<(bool Success, string Message, ShipmentTrackingDto? Data)> GetUserShipmentTrackingAsync(
            long shipmentId,
            Guid userId)
        {
            var shipment = await TrackingQuery()
                .FirstOrDefaultAsync(s => s.Shipment_Id == shipmentId && s.Order.User_Id == userId);

            if (shipment == null)
                return (false, "Không tìm thấy vận đơn thuộc tài khoản này", null);

            return (true, "Thành công", MapTracking(shipment));
        }

        private IQueryable<Shipment> TrackingQuery()
        {
            return _context.Shipments
                .AsNoTracking()
                .Include(s => s.Order)
                .Include(s => s.Carrier)
                .Include(s => s.ShippingLogs);
        }

        private static ShipmentTrackingDto MapTracking(Shipment shipment)
        {
            return new ShipmentTrackingDto
            {
                Shipment_Id = shipment.Shipment_Id,
                Order_Id = shipment.Order.Order_Id,
                CustomerName = shipment.Order.Fullname,
                OrderAddress = shipment.Order.Address,
                OrderPhone = shipment.Order.PhoneNumber,
                CarrierName = shipment.Carrier != null ? shipment.Carrier.CarrierName : "GHN",
                TrackingCode = shipment.TrackingCode,
                ExpectedDeliveryTime = shipment.ExpectedDeliveryTime,
                ActualShippingFee = shipment.ActualShippingFee,
                ShippingLogs = shipment.ShippingLogs?.OrderByDescending(l => l.Timestamp).Select(l => new HistoryShippingDto
                {
                    Status = l.Status,
                    Description = l.Description,
                    Location = l.Location,
                    Timestamp = l.Timestamp
                }).ToList() ?? new List<HistoryShippingDto>()
            };
        }
    }
}
