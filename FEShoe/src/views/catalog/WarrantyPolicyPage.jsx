import { ArrowLeft, CalendarClock, CheckCircle2, Image, PackageCheck, ShieldCheck, Wrench } from 'lucide-react';
import { Link } from 'react-router-dom';
import CatalogFooter from '../../components/catalog/CatalogFooter';
import CatalogHeader from '../../components/catalog/CatalogHeader';

const WarrantyPolicyPage = () => (
  <main className="min-h-screen bg-slate-50 text-slate-950">
    <CatalogHeader />

    <section className="border-b border-slate-200 bg-white">
      <div className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
        <Link to="/" className="inline-flex items-center gap-2 text-sm font-bold text-slate-600 transition hover:text-slate-950">
          <ArrowLeft className="h-4 w-4" />
          Quay lại trang chủ
        </Link>
        <div className="mt-8 flex max-w-3xl items-start gap-4">
          <span className="flex h-12 w-12 shrink-0 items-center justify-center rounded-lg bg-emerald-100 text-emerald-700">
            <ShieldCheck className="h-6 w-6" />
          </span>
          <div>
            <p className="text-sm font-black uppercase text-emerald-700">Chăm sóc sau mua</p>
            <h1 className="mt-1 text-3xl font-black sm:text-4xl">Chính sách bảo hành</h1>
            <p className="mt-4 text-base leading-7 text-slate-600">
              Shoe Store tiếp nhận yêu cầu bảo hành theo từng sản phẩm trong đơn hàng và thời hạn đã được ghi nhận tại thời điểm đặt hàng.
            </p>
          </div>
        </div>
      </div>
    </section>

    <section className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
      <div className="grid gap-10 lg:grid-cols-[0.8fr_1.2fr]">
        <aside className="self-start border-l-4 border-emerald-500 bg-emerald-50 px-5 py-5">
          <h2 className="text-lg font-black text-emerald-900">Thời hạn áp dụng</h2>
          <p className="mt-3 text-sm leading-7 text-emerald-900/80">
            Thời hạn từ 1 đến 12 tháng được cửa hàng thiết lập và chốt riêng cho đơn hàng khi đơn được tạo. Việc thay đổi chính sách sau đó không làm giảm quyền lợi của đơn hàng đã đặt trước đó.
          </p>
          <p className="mt-3 text-sm font-bold text-emerald-800">Ngày hết hạn cụ thể được hiển thị trong lịch sử đơn hàng và email xác nhận.</p>
        </aside>

        <div className="space-y-10">
          <section>
            <h2 className="text-2xl font-black">Điều kiện tiếp nhận</h2>
            <div className="mt-5 grid gap-5 sm:grid-cols-2">
              {[
                [CheckCircle2, 'Đơn đã giao thành công', 'Chỉ đơn hàng ở trạng thái giao thành công mới được gửi yêu cầu bảo hành.'],
                [CalendarClock, 'Còn thời hạn bảo hành', 'Yêu cầu phải được gửi trước ngày hết hạn được ghi nhận trên đơn hàng.'],
                [PackageCheck, 'Theo từng sản phẩm', 'Khách hàng có thể chọn sản phẩm và số lượng cần bảo hành, không bắt buộc bảo hành toàn bộ đơn.'],
                [Image, 'Có thông tin lỗi rõ ràng', 'Cung cấp mô tả và tối đa 5 ảnh JPG, PNG hoặc WEBP, không quá 5 MB mỗi ảnh.'],
              ].map(([Icon, title, description]) => (
                <div key={title} className="border-t border-slate-300 pt-4">
                  <Icon className="h-5 w-5 text-emerald-600" />
                  <h3 className="mt-3 font-black">{title}</h3>
                  <p className="mt-2 text-sm leading-6 text-slate-600">{description}</p>
                </div>
              ))}
            </div>
          </section>

          <section className="border-t border-slate-200 pt-8">
            <h2 className="text-2xl font-black">Quy trình xử lý</h2>
            <ol className="mt-5 grid gap-4 sm:grid-cols-2">
              {[
                ['01', 'Gửi yêu cầu', 'Chọn sản phẩm, số lượng, mô tả lỗi và ảnh bằng chứng trong lịch sử đơn hàng.'],
                ['02', 'Cửa hàng đánh giá', 'Nhân viên kiểm tra từng sản phẩm và phản hồi số lượng được tiếp nhận.'],
                ['03', 'Gửi sản phẩm', 'Khách hàng gửi hoặc mang sản phẩm đến cửa hàng sau khi yêu cầu được duyệt.'],
                ['04', 'Sửa chữa hoặc đổi', 'Cửa hàng kiểm tra thực tế, lựa chọn phương án sửa chữa hoặc đổi sản phẩm phù hợp.'],
                ['05', 'Hoàn tất', 'Sản phẩm được gửi lại khách hàng và yêu cầu chuyển sang trạng thái hoàn tất.'],
              ].map(([number, title, description]) => (
                <li key={number} className="flex gap-4 border-b border-slate-200 pb-4">
                  <span className="text-xl font-black text-emerald-600">{number}</span>
                  <div>
                    <h3 className="font-black">{title}</h3>
                    <p className="mt-1 text-sm leading-6 text-slate-600">{description}</p>
                  </div>
                </li>
              ))}
            </ol>
          </section>

          <div className="flex items-start gap-3 bg-slate-950 px-5 py-4 text-sm leading-6 text-white">
            <Wrench className="mt-0.5 h-5 w-5 shrink-0 text-emerald-400" />
            <p>Sản phẩm đã được trả hoàn tất hoặc đang nằm trong một yêu cầu hậu mãi khác có thể không còn đủ số lượng để tạo yêu cầu bảo hành mới.</p>
          </div>
        </div>
      </div>
    </section>

    <CatalogFooter />
  </main>
);

export default WarrantyPolicyPage;
