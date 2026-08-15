import { ArrowLeft, CalendarDays, CheckCircle2, Image, PackageCheck, RotateCcw, WalletCards } from 'lucide-react';
import { Link } from 'react-router-dom';
import CatalogFooter from '../../components/catalog/CatalogFooter';
import CatalogHeader from '../../components/catalog/CatalogHeader';

const ReturnPolicyPage = () => (
  <main className="min-h-screen bg-slate-50 text-slate-950">
    <CatalogHeader />

    <section className="border-b border-slate-200 bg-white">
      <div className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
        <Link to="/" className="inline-flex items-center gap-2 text-sm font-bold text-slate-600 transition hover:text-slate-950">
          <ArrowLeft className="h-4 w-4" />
          Quay lại trang chủ
        </Link>
        <div className="mt-8 flex max-w-3xl items-start gap-4">
          <span className="flex h-12 w-12 shrink-0 items-center justify-center rounded-lg bg-amber-100 text-amber-700">
            <RotateCcw className="h-6 w-6" />
          </span>
          <div>
            <p className="text-sm font-black uppercase text-amber-700">Chăm sóc sau mua</p>
            <h1 className="mt-1 text-3xl font-black sm:text-4xl">Chính sách trả hàng</h1>
            <p className="mt-4 text-base leading-7 text-slate-600">
              Khách hàng có thể tạo yêu cầu trả riêng cho từng sản phẩm và số lượng đủ điều kiện trong đơn hàng đã giao thành công.
            </p>
          </div>
        </div>
      </div>
    </section>

    <section className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
      <div className="grid gap-10 lg:grid-cols-[0.8fr_1.2fr]">
        <aside className="self-start border-l-4 border-amber-500 bg-amber-50 px-5 py-5">
          <h2 className="text-lg font-black text-amber-950">Thời hạn áp dụng</h2>
          <p className="mt-3 text-sm leading-7 text-amber-950/80">
            Thời hạn trả hàng được quy định theo từng sản phẩm, mặc định là 7 ngày và được tính từ ngày giao hàng thành công. Sản phẩm có thể được thiết lập thời hạn khác hoặc không áp dụng trả hàng.
          </p>
          <p className="mt-3 text-sm font-bold text-amber-900">Hạn trả cụ thể của từng sản phẩm được hệ thống kiểm tra khi khách hàng tạo yêu cầu.</p>
        </aside>

        <div className="space-y-10">
          <section>
            <h2 className="text-2xl font-black">Điều kiện tiếp nhận</h2>
            <div className="mt-5 grid gap-5 sm:grid-cols-2">
              {[
                [CheckCircle2, 'Đơn đã giao thành công', 'Yêu cầu chỉ được tạo sau khi đơn hàng hoàn tất giao nhận.'],
                [CalendarDays, 'Trong thời hạn trả hàng', 'Ngày gửi yêu cầu không được vượt quá hạn trả của sản phẩm.'],
                [PackageCheck, 'Số lượng còn đủ điều kiện', 'Số lượng đã trả hoặc đang nằm trong yêu cầu hậu mãi khác sẽ không được tính lại.'],
                [Image, 'Lý do và bằng chứng', 'Nhập lý do, ghi chú và tối đa 5 ảnh JPG, PNG hoặc WEBP, không quá 5 MB mỗi ảnh.'],
              ].map(([Icon, title, description]) => (
                <div key={title} className="border-t border-slate-300 pt-4">
                  <Icon className="h-5 w-5 text-amber-600" />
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
                ['01', 'Gửi yêu cầu', 'Chọn đúng sản phẩm, số lượng cần trả và cung cấp thông tin tình trạng.'],
                ['02', 'Cửa hàng xét duyệt', 'Nhân viên đánh giá riêng từng sản phẩm và phản hồi số lượng được chấp thuận.'],
                ['03', 'Khách gửi hàng', 'Sau khi được duyệt, khách tự gửi hoặc mang sản phẩm đến cửa hàng; quy trình này không tự tạo vận đơn GHN.'],
                ['04', 'Kiểm tra thực tế', 'Cửa hàng tiếp nhận và kiểm tra tình trạng sản phẩm trước khi xác định giá trị hoàn.'],
                ['05', 'Hoàn tiền', 'Tiền được hoàn bằng tiền mặt hoặc chuyển khoản theo thông tin xử lý của yêu cầu.'],
              ].map(([number, title, description]) => (
                <li key={number} className="flex gap-4 border-b border-slate-200 pb-4">
                  <span className="text-xl font-black text-amber-600">{number}</span>
                  <div>
                    <h3 className="font-black">{title}</h3>
                    <p className="mt-1 text-sm leading-6 text-slate-600">{description}</p>
                  </div>
                </li>
              ))}
            </ol>
          </section>

          <div className="flex items-start gap-3 bg-slate-950 px-5 py-4 text-sm leading-6 text-white">
            <WalletCards className="mt-0.5 h-5 w-5 shrink-0 text-amber-400" />
            <p>Giá trị hoàn được tính theo số lượng được duyệt và giá thực tế sau ưu đãi của đơn hàng. Phí vận chuyển không mặc định được cộng vào giá trị hoàn.</p>
          </div>
        </div>
      </div>
    </section>

    <CatalogFooter />
  </main>
);

export default ReturnPolicyPage;
