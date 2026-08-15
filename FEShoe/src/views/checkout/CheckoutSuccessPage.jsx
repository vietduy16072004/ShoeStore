import { AlertCircle, CheckCircle2, Home, ReceiptText } from 'lucide-react';
import { useEffect } from 'react';
import { Link, useLocation, useSearchParams } from 'react-router-dom';
import CatalogHeader from '../../components/catalog/CatalogHeader';
import { getAuthUser } from '../../utils/authStorage';
import { clearBuyNowItem } from '../../utils/buyNowStorage';
import { clearVnpayCheckoutMode } from '../../utils/vnpayCheckoutStorage';

const CheckoutSuccessPage = () => {
  const location = useLocation();
  const [searchParams] = useSearchParams();
  const authUser = getAuthUser();

  const status = searchParams.get('status');
  const isFailed = status === 'failed';
  const message =
    searchParams.get('message') ||
    location.state?.message ||
    (isFailed ? 'Thanh toán không thành công.' : 'Thanh toán/đặt hàng đã được ghi nhận thành công.');
  const orderId = searchParams.get('orderId') || location.state?.orderId;

  useEffect(() => {
    clearBuyNowItem();
    clearVnpayCheckoutMode();
  }, []);

  return (
    <main className="min-h-screen bg-slate-50 text-slate-950">
      <CatalogHeader />

      <section className="mx-auto flex max-w-3xl flex-col items-center px-4 py-16 text-center sm:px-6 lg:px-8">
        <div className={`flex h-20 w-20 items-center justify-center rounded-full ${isFailed ? 'bg-red-100 text-red-700' : 'bg-emerald-100 text-emerald-700'}`}>
          {isFailed ? <AlertCircle className="h-11 w-11" /> : <CheckCircle2 className="h-11 w-11" />}
        </div>

        <h1 className="mt-6 text-3xl font-black">{isFailed ? 'Thanh toán thất bại' : 'Đặt hàng thành công'}</h1>
        <p className="mt-3 max-w-xl text-base font-semibold leading-7 text-slate-600">{message}</p>
        {orderId && <p className="mt-3 rounded-lg bg-white px-4 py-2 text-sm font-black text-slate-700 shadow-sm">Mã đơn hàng: #{orderId}</p>}

        <div className="mt-8 flex flex-col gap-3 sm:flex-row">
          <Link to="/" className="inline-flex h-11 items-center justify-center gap-2 rounded-lg bg-slate-950 px-5 text-sm font-bold text-white hover:bg-slate-800">
            <Home className="h-4 w-4" />
            Về trang chủ
          </Link>
          {authUser?.token && (
            <Link to="/orders" className="inline-flex h-11 items-center justify-center gap-2 rounded-lg border border-slate-300 bg-white px-5 text-sm font-bold text-slate-700 hover:border-slate-950">
              <ReceiptText className="h-4 w-4" />
              Xem lịch sử đơn hàng
            </Link>
          )}
        </div>
      </section>
    </main>
  );
};

export default CheckoutSuccessPage;
