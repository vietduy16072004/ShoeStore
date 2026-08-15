using System.Globalization;
using System.Net;
using System.Text;
using BEShoe.DTO;
using BEShoe.Interfaces;
using BEShoe.Settings;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace BEShoe.Services.ExternalServices
{
    public class SmtpEmailService : IEmailService
    {
        private readonly EmailSettings _settings;

        public SmtpEmailService(IOptions<EmailSettings> options)
        {
            _settings = options.Value;
        }

        public Task SendOrderConfirmationAsync(
            OrderConfirmationEmailDto dto,
            CancellationToken cancellationToken = default)
        {
            var subject = $"Shoe Store - Xác nhận đơn hàng #{dto.OrderId}";
            return SendAsync(dto.RecipientEmail, dto.RecipientName, subject, BuildOrderBody(dto), cancellationToken);
        }

        public Task SendTemporaryPasswordAsync(
            TemporaryPasswordEmailDto dto,
            CancellationToken cancellationToken = default)
        {
            const string subject = "Shoe Store - Mật khẩu tạm thời";
            return SendAsync(dto.RecipientEmail, dto.RecipientName, subject, BuildTemporaryPasswordBody(dto), cancellationToken);
        }

        public Task SendVoucherAssignmentAsync(
            VoucherAssignmentEmailDto dto,
            CancellationToken cancellationToken = default)
        {
            const string subject = "Shoe Store - Voucher dành riêng cho bạn";
            return SendAsync(dto.RecipientEmail, dto.RecipientName, subject, BuildVoucherAssignmentBody(dto), cancellationToken);
        }

        private async Task SendAsync(
            string recipientEmail,
            string recipientName,
            string subject,
            string htmlBody,
            CancellationToken cancellationToken)
        {
            ValidateSettings();

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
            message.To.Add(new MailboxAddress(recipientName, recipientEmail));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var client = new SmtpClient();
            var socketOptions = _settings.UseSsl
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTls;

            await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, socketOptions, cancellationToken);
            await client.AuthenticateAsync(_settings.Username, _settings.Password, cancellationToken);
            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }

        private void ValidateSettings()
        {
            if (string.IsNullOrWhiteSpace(_settings.SmtpHost) ||
                _settings.SmtpPort <= 0 ||
                string.IsNullOrWhiteSpace(_settings.SenderEmail) ||
                string.IsNullOrWhiteSpace(_settings.Username) ||
                string.IsNullOrWhiteSpace(_settings.Password))
            {
                throw new InvalidOperationException(
                    "Chưa cấu hình đầy đủ Email trong appsettings.json. Hãy nhập App Password của Gmail vào Email:Password.");
            }
        }

        private string BuildOrderBody(OrderConfirmationEmailDto dto)
        {
            var frontendBaseUrl = (_settings.FrontendBaseUrl ?? "http://localhost:5173").TrimEnd('/');
            var warrantyPolicyUrl = $"{frontendBaseUrl}/chinhsachbaohanh";
            var returnPolicyUrl = $"{frontendBaseUrl}/chinhsachtrahang";
            var orderDate = dto.OrderDate.ToString(
                "HH:mm dd/MM/yyyy",
                CultureInfo.GetCultureInfo("vi-VN"));
            var warrantyExpiresAt = dto.WarrantyExpiresAt.ToString(
                "dd/MM/yyyy",
                CultureInfo.GetCultureInfo("vi-VN"));
            var returnWindows = dto.Items
                .Select(item => item.ReturnWindowDays)
                .Distinct()
                .OrderBy(days => days)
                .ToArray();
            var returnPolicy = returnWindows.Length switch
            {
                0 => "Không có thông tin thời hạn trả hàng.",
                1 when returnWindows[0] <= 0 => "Đơn hàng này không áp dụng chính sách trả hàng.",
                1 => $"Bạn có quyền yêu cầu trả hàng trong vòng {returnWindows[0]} ngày kể từ ngày giao hàng thành công.",
                _ => $"Thời hạn yêu cầu trả hàng tùy theo sản phẩm: {string.Join(", ", returnWindows.Select(days => days <= 0 ? "không áp dụng" : $"{days} ngày"))}, tính từ ngày giao hàng thành công."
            };
            var rows = new StringBuilder();
            foreach (var item in dto.Items)
            {
                var classification = string.Join(" - ", new[] { item.SizeName, item.VariantName }
                    .Where(value => !string.IsNullOrWhiteSpace(value)));

                rows.Append("<tr>");
                rows.Append($"<td style='padding:12px;border-bottom:1px solid #e2e8f0'><strong>{Encode(item.ProductName)}</strong><br />");
                rows.Append($"<span style='color:#64748b'>{Encode(classification)}</span></td>");
                rows.Append($"<td style='padding:12px;text-align:center;border-bottom:1px solid #e2e8f0'>{item.Quantity}</td>");
                rows.Append($"<td style='padding:12px;text-align:right;border-bottom:1px solid #e2e8f0'>{Money(item.UnitPrice)}</td>");
                rows.Append($"<td style='padding:12px;text-align:right;border-bottom:1px solid #e2e8f0'>{Money(item.UnitPrice * item.Quantity)}</td>");
                rows.Append("</tr>");
            }

            return string.Concat(
                "<!doctype html><html lang='vi'>",
                "<body style='margin:0;background:#f1f5f9;font-family:Arial,sans-serif;color:#0f172a'>",
                "<div style='max-width:680px;margin:0 auto;padding:28px 16px'>",
                "<div style='background:#020617;color:#fff;padding:22px 26px;border-radius:8px 8px 0 0'>",
                "<div style='font-size:24px;font-weight:700'>Shoe Store</div>",
                 $"<div style='margin-top:6px;color:#cbd5e1'>Xác nhận đơn hàng #{dto.OrderId}</div></div>",
                 "<div style='background:#fff;padding:26px;border:1px solid #e2e8f0;border-top:0'>",
                 $"<p>Xin chào <strong>{Encode(dto.RecipientName)}</strong>,</p>",
                 "<p>Đơn hàng của bạn đã được tạo thành công và đang chờ cửa hàng xác nhận.</p>",
                 $"<p><strong>Thời gian đặt hàng:</strong> {orderDate}</p>",
                 "<div style='margin:18px 0;padding:16px 18px;border:1px solid #a7f3d0;border-radius:8px;background:#ecfdf5;line-height:1.7'>",
                 "<div style='font-weight:700;color:#047857;margin-bottom:6px'>Chính sách sau mua</div>",
                 $"<div><strong>Trả hàng:</strong> {Encode(returnPolicy)}</div>",
                 $"<div><strong>Bảo hành:</strong> {dto.WarrantyMonths} tháng kể từ ngày đặt hàng, đến hết ngày {warrantyExpiresAt}.</div>",
                 "</div>",
                 "<table style='width:100%;border-collapse:collapse;margin:22px 0'>",
                "<thead style='background:#f8fafc'><tr>",
                "<th style='padding:12px;text-align:left'>Sản phẩm</th>",
                "<th style='padding:12px;text-align:center'>SL</th>",
                "<th style='padding:12px;text-align:right'>Đơn giá</th>",
                "<th style='padding:12px;text-align:right'>Thành tiền</th>",
                $"</tr></thead><tbody>{rows}</tbody></table>",
                $"<p><strong>Phí vận chuyển:</strong> {Money(dto.ShippingFee)}</p>",
                string.IsNullOrWhiteSpace(dto.VoucherCode)
                    ? string.Empty
                    : $"<p><strong>Voucher:</strong> {Encode(dto.VoucherCode)} (-{Money(dto.VoucherDiscount)})</p>",
                $"<p style='font-size:18px'><strong>Tổng thanh toán:</strong> {Money(dto.TotalPrice)}</p>",
                "<hr style='border:0;border-top:1px solid #e2e8f0;margin:22px 0' />",
                 $"<p><strong>Người nhận:</strong> {Encode(dto.RecipientName)} - {Encode(dto.PhoneNumber)}</p>",
                 $"<p><strong>Địa chỉ:</strong> {Encode(dto.Address)}</p>",
                 $"<p><strong>Thanh toán:</strong> {Encode(dto.PaymentMethod)} - {Encode(dto.PaymentStatus)}</p>",
                 "<div style='margin-top:24px;padding-top:18px;border-top:1px solid #e2e8f0;color:#475569;font-size:13px;line-height:1.7'>",
                 "<strong style='color:#0f172a'>Liên hệ:</strong> Cửa hàng Shoe Store &nbsp;|&nbsp; Nhân viên quản lý: Nguyễn Văn A &nbsp;|&nbsp; ",
                 "Số điện thoại: <a href='tel:0339129677' style='color:#0f172a;text-decoration:none'>0339129677</a> &nbsp;|&nbsp; ",
                 "Email: <a href='mailto:nguyenduyjob1607@gmail.com' style='color:#0f172a;text-decoration:none'>nguyenduyjob1607@gmail.com</a>",
                 "<div style='margin-top:10px'>",
                 $"<a href='{Encode(warrantyPolicyUrl)}' style='color:#047857;font-weight:700'>Chính sách bảo hành</a>",
                 " &nbsp;|&nbsp; ",
                 $"<a href='{Encode(returnPolicyUrl)}' style='color:#047857;font-weight:700'>Chính sách trả hàng</a>",
                 "</div>",
                 "</div>",
                 "</div></div></body></html>");
        }

        private static string BuildTemporaryPasswordBody(TemporaryPasswordEmailDto dto)
        {
            var expiresAt = dto.ExpiresAtUtc.ToLocalTime().ToString("HH:mm dd/MM/yyyy", CultureInfo.GetCultureInfo("vi-VN"));
            return string.Concat(
                "<!doctype html><html lang='vi'>",
                "<body style='margin:0;background:#f1f5f9;font-family:Arial,sans-serif;color:#0f172a'>",
                "<div style='max-width:560px;margin:0 auto;padding:28px 16px'>",
                "<div style='background:#020617;color:#fff;padding:22px 26px;border-radius:8px 8px 0 0'>",
                "<div style='font-size:24px;font-weight:700'>Shoe Store</div>",
                "<div style='margin-top:6px;color:#cbd5e1'>Khôi phục mật khẩu</div></div>",
                "<div style='background:#fff;padding:26px;border:1px solid #e2e8f0;border-top:0'>",
                $"<p>Xin chào <strong>{Encode(dto.RecipientName)}</strong>,</p>",
                $"<p>Hệ thống đã tạo mật khẩu tạm thời cho tài khoản <strong>{Encode(dto.Username)}</strong>:</p>",
                "<div style='margin:22px 0;padding:16px;background:#f8fafc;border:1px solid #cbd5e1;border-radius:8px;text-align:center;font-size:24px;font-weight:700;letter-spacing:2px'>",
                $"{Encode(dto.TemporaryPassword)}</div>",
                $"<p>Mật khẩu này hết hạn lúc <strong>{expiresAt}</strong>. Sau khi đăng nhập, bạn bắt buộc phải đổi sang mật khẩu mới.</p>",
                "<p style='color:#64748b'>Nếu bạn không yêu cầu đặt lại mật khẩu, hãy liên hệ quản trị viên của Shoe Store.</p>",
                "</div></div></body></html>");
        }

        private static string BuildVoucherAssignmentBody(VoucherAssignmentEmailDto dto)
        {
            var cards = new StringBuilder();
            foreach (var voucher in dto.Vouchers)
            {
                cards.Append("<div style='margin-top:14px;padding:18px;border:1px solid #cbd5e1;border-radius:8px;background:#f8fafc'>");
                cards.Append($"<div style='font-size:18px;font-weight:700'>{Encode(voucher.Name)}</div>");
                cards.Append($"<div style='margin:10px 0;font-size:24px;font-weight:800;color:#047857'>{Encode(voucher.Code)}</div>");
                cards.Append($"<div><strong>Ưu đãi:</strong> {Encode(voucher.DiscountDisplay)}</div>");
                cards.Append($"<div style='margin-top:6px'><strong>Đơn tối thiểu:</strong> {Money(voucher.MinOrderValue)}</div>");
                if (voucher.MaxDiscountAmount.HasValue)
                {
                    cards.Append($"<div style='margin-top:6px'><strong>Giảm tối đa:</strong> {Money(voucher.MaxDiscountAmount.Value)}</div>");
                }
                cards.Append($"<div style='margin-top:6px'><strong>Hạn sử dụng:</strong> {voucher.EndDate:HH:mm dd/MM/yyyy}</div>");
                cards.Append("</div>");
            }

            return string.Concat(
                "<!doctype html><html lang='vi'>",
                "<body style='margin:0;background:#f1f5f9;font-family:Arial,sans-serif;color:#0f172a'>",
                "<div style='max-width:620px;margin:0 auto;padding:28px 16px'>",
                "<div style='background:#020617;color:#fff;padding:22px 26px;border-radius:8px 8px 0 0'>",
                "<div style='font-size:24px;font-weight:700'>Shoe Store</div>",
                "<div style='margin-top:6px;color:#cbd5e1'>Voucher ưu đãi dành cho bạn</div></div>",
                "<div style='background:#fff;padding:26px;border:1px solid #e2e8f0;border-top:0'>",
                $"<p>Xin chào <strong>{Encode(dto.RecipientName)}</strong>,</p>",
                "<p>Shoe Store đã gửi tặng bạn các voucher dưới đây. Hãy đăng nhập đúng tài khoản nhận email để sử dụng voucher được cấp riêng.</p>",
                cards.ToString(),
                "<div style='margin-top:24px;padding-top:18px;border-top:1px solid #e2e8f0;color:#475569;font-size:13px;line-height:1.7'>",
                "<strong style='color:#0f172a'>Liên hệ:</strong> Cửa hàng Shoe Store &nbsp;|&nbsp; Nhân viên quản lý: Nguyễn Văn A &nbsp;|&nbsp; ",
                "Số điện thoại: <a href='tel:0339129677' style='color:#0f172a;text-decoration:none'>0339129677</a> &nbsp;|&nbsp; ",
                "Email: <a href='mailto:nguyenduyjob1607@gmail.com' style='color:#0f172a;text-decoration:none'>nguyenduyjob1607@gmail.com</a>",
                "</div></div></div></body></html>");
        }

        private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

        private static string Money(decimal value) => string.Format(
            CultureInfo.GetCultureInfo("vi-VN"),
            "{0:N0} đ",
            value);
    }
}
