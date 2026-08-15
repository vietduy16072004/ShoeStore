import { Camera, Mail, MapPin, MessageCircle, Phone, ShoppingBag } from 'lucide-react';
import { Link } from 'react-router-dom';

const socialLinks = [
  { label: 'Facebook', href: 'https://www.facebook.com', Icon: MessageCircle },
  { label: 'Instagram', href: 'https://www.instagram.com', Icon: Camera },
  { label: 'Email', href: 'mailto:nguyenduyjob1607@gmail.com', Icon: Mail },
];

const CatalogFooter = () => (
  <footer className="border-t border-slate-800 bg-slate-950 text-white">
    <div className="mx-auto grid max-w-7xl gap-10 px-4 py-12 sm:px-6 md:grid-cols-2 lg:grid-cols-[1.15fr_0.75fr_1fr] lg:px-8">
      <div>
        <Link to="/" className="inline-flex items-center gap-3 transition hover:opacity-80" aria-label="Về trang chủ Shoe Store">
          <span className="flex h-11 w-11 items-center justify-center rounded-lg bg-white text-slate-950">
            <ShoppingBag className="h-5 w-5" />
          </span>
          <span>
            <span className="block text-xl font-black">Shoe Store</span>
            <span className="block text-xs font-bold uppercase text-emerald-400">Cửa hàng bán giày</span>
          </span>
        </Link>
        <p className="mt-5 max-w-md text-sm leading-7 text-slate-300">
          Sản phẩm giày được tuyển chọn theo nhu cầu sử dụng, với thông tin cấu hình, tồn kho và chính sách sau mua minh bạch.
        </p>
        <div className="mt-6 flex items-center gap-3">
          {socialLinks.map(({ label, href, Icon }) => (
            <a
              key={label}
              href={href}
              target={href.startsWith('http') ? '_blank' : undefined}
              rel={href.startsWith('http') ? 'noreferrer' : undefined}
              title={label}
              aria-label={label}
              className="flex h-10 w-10 items-center justify-center rounded-lg border border-slate-700 text-slate-300 transition hover:border-emerald-400 hover:bg-emerald-400 hover:text-slate-950"
            >
              <Icon className="h-5 w-5" />
            </a>
          ))}
        </div>
      </div>

      <nav aria-label="Chính sách cửa hàng">
        <h2 className="text-sm font-black uppercase text-slate-400">Chính sách</h2>
        <div className="mt-5 flex flex-col items-start gap-4 text-sm font-bold">
          <Link to="/chinhsachbaohanh" className="transition hover:text-emerald-400">
            Chính sách bảo hành
          </Link>
          <Link to="/chinhsachtrahang" className="transition hover:text-emerald-400">
            Chính sách trả hàng
          </Link>
        </div>
      </nav>

      <div>
        <h2 className="text-sm font-black uppercase text-slate-400">Liên hệ</h2>
        <div className="mt-5 space-y-4 text-sm leading-6 text-slate-300">
          <p className="flex items-start gap-3">
            <MapPin className="mt-0.5 h-5 w-5 shrink-0 text-emerald-400" />
            <span>180 Cao Lỗ, Phường 4, Quận 8, TP. Hồ Chí Minh</span>
          </p>
          <a href="tel:0339129677" className="flex items-center gap-3 transition hover:text-white">
            <Phone className="h-5 w-5 shrink-0 text-emerald-400" />
            0339129677
          </a>
          <a href="mailto:nguyenduyjob1607@gmail.com" className="flex items-start gap-3 break-all transition hover:text-white">
            <Mail className="mt-0.5 h-5 w-5 shrink-0 text-emerald-400" />
            nguyenduyjob1607@gmail.com
          </a>
        </div>
      </div>
    </div>

    <div className="border-t border-slate-800">
      <div className="mx-auto flex max-w-7xl flex-col gap-2 px-4 py-5 text-xs font-semibold text-slate-500 sm:flex-row sm:items-center sm:justify-between sm:px-6 lg:px-8">
        <span>© 2026 Shoe Store. All rights reserved.</span>
        <span>Thông tin hỗ trợ được cập nhật theo chính sách hiện hành của cửa hàng.</span>
      </div>
    </div>
  </footer>
);

export default CatalogFooter;
