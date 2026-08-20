using BEShoe.Enums;
using System.Transactions;

namespace BEShoe.Models
{
    public class Order
    {
        public long Order_Id { set; get; }
        public DateTime OrderDate { set; get; }
        public string? Fullname { set; get; }
        public string? Address { set; get; }
        // --- BỔ SUNG CHO GHN ---
        public int ProvinceId { get; set; } // ID Tỉnh/TP
        public int DistrictId { get; set; } // ID Quận/Huyện (GHN cần cái này)
        public string? WardCode { get; set; } // Mã Phường/Xã (GHN cần cái này)

        public string? Email { set; get; }
        public string? PhoneNumber { set; get; }
        public decimal Totalprice { set; get; }
        public decimal Subtotal { get; set; }
        public decimal ShippingFee { set; get; }
        public int? Voucher_Id { get; set; }
        public string? VoucherCode { get; set; }
        public decimal VoucherDiscount { get; set; }
        public string? Note { set; get; }
        public Status Status { set; get; } //InProgress, Confirmed, Shipping, Success, Canceled
        // Snapshot chinh sach tai thoi diem tao don, khong bi thay doi theo cau hinh moi.
        public int ReturnWindowDays { get; set; } = 5;
        public int WarrantyMonths { get; set; } = 6;
        public DateTime? DeliveredAt { get; set; }
        public string? VnpayTxnRef { get; set; }
        public List<OrderDetail>? OrderDetails { get; set; }
        public Shipment? Shipment { get; set; }
        public Voucher? Voucher { get; set; }
        public VoucherUsage? VoucherUsage { get; set; }
        public User? AppUser { set; get; }
        // Don mua nhanh cua khach vang lai khong bat buoc gan voi tai khoan.
        public Guid? User_Id { set; get; }
        public ICollection<ReturnRequest> ReturnRequests { get; set; } = new List<ReturnRequest>();
        public ICollection<WarrantyRequest> WarrantyRequests { get; set; } = new List<WarrantyRequest>();
        public ICollection<VnpayRefundTransaction> VnpayRefundTransactions { get; set; } = new List<VnpayRefundTransaction>();
    }

}
