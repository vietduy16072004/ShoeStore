import { ArrowLeft, CreditCard, Eye, Package, PackageCheck, RefreshCcw, ShieldCheck, Trash2, Truck, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, Navigate } from 'react-router-dom';
import { cancelUserOrder, getUserOrderById, getUserOrderHistory } from '../../api/orderApi';
import { buildAssetUrl } from '../../api/request';
import { getUserShipmentTracking } from '../../api/shipmentApi';
import AdminShipmentDetailModal from '../../components/admin/AdminShipmentDetailModal';
import CatalogHeader from '../../components/catalog/CatalogHeader';
import ReturnWarrantyRequestModal from '../../components/order/ReturnWarrantyRequestModal';
import Toast from '../../components/toast/Toast';
import { getAuthUser } from '../../utils/authStorage';
import { formatCurrency } from '../../utils/formatCurrency';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const statusMeta = {
  Pending: { label: 'Chờ thanh toán', className: 'border-amber-200 bg-amber-50 text-amber-700' },
  Failed: { label: 'Thanh toán thất bại', className: 'border-red-200 bg-red-50 text-red-700' },
  InProgress: { label: 'Chờ xác nhận', className: 'border-sky-200 bg-sky-50 text-sky-700' },
  Confirmed: { label: 'Đã xác nhận', className: 'border-indigo-200 bg-indigo-50 text-indigo-700' },
  Shipping: { label: 'Đang giao', className: 'border-blue-200 bg-blue-50 text-blue-700' },
  Success: { label: 'Hoàn thành', className: 'border-emerald-200 bg-emerald-50 text-emerald-700' },
  Canceled: { label: 'Đã hủy', className: 'border-slate-200 bg-slate-100 text-slate-600' },
};

const formatDateTime = (value) => {
  if (!value) return '-';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '-';

  return new Intl.DateTimeFormat('vi-VN', {
    dateStyle: 'short',
    timeStyle: 'short',
  }).format(date);
};

const formatDate = (value) => {
  if (!value) return '-';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '-';
  return new Intl.DateTimeFormat('vi-VN', { dateStyle: 'short' }).format(date);
};

const normalizeOrder = (order) => ({
  id: valueOf(order, 'order_Id', 'Order_Id'),
  orderDate: valueOf(order, 'orderDate', 'OrderDate'),
  fullname: valueOf(order, 'fullname', 'Fullname') || 'Khách hàng',
  email: valueOf(order, 'email', 'Email') || '',
  totalPrice: Number(valueOf(order, 'totalprice', 'Totalprice') || 0),
  status: valueOf(order, 'status', 'Status') || '',
  refundStatus: valueOf(order, 'refundStatus', 'RefundStatus') || '',
  refundAmount: Number(valueOf(order, 'refundAmount', 'RefundAmount') || 0),
  refundMessage: valueOf(order, 'refundMessage', 'RefundMessage') || '',
  warrantyMonths: Number(valueOf(order, 'warrantyMonths', 'WarrantyMonths') || 0),
  warrantyExpiresAt: valueOf(order, 'warrantyExpiresAt', 'WarrantyExpiresAt'),
});

const normalizeItem = (item) => ({
  orderDetailId: valueOf(item, 'orderDetail_Id', 'OrderDetail_Id'),
  productDetailId: valueOf(item, 'productDetail_Id', 'ProductDetail_Id'),
  productName: valueOf(item, 'product_Name', 'Product_Name') || 'Sản phẩm',
  imageUrl: buildAssetUrl(valueOf(item, 'imageUrl', 'ImageUrl')),
  sizeName: valueOf(item, 'size_Name', 'Size_Name'),
  variantName: valueOf(item, 'variants_Name', 'Variants_Name'),
  quantity: Number(valueOf(item, 'quantity', 'Quantity') || 0),
  price: Number(valueOf(item, 'price', 'Price') || 0),
  returnWindowDays: Number(valueOf(item, 'returnWindowDays', 'ReturnWindowDays') ?? 7),
});

const normalizeOrderDetail = (order) => ({
  ...normalizeOrder(order),
  address: valueOf(order, 'address', 'Address') || '',
  phoneNumber: valueOf(order, 'phoneNumber', 'PhoneNumber') || '',
  shippingFee: Number(valueOf(order, 'shippingFee', 'ShippingFee') || 0),
  subtotal: Number(valueOf(order, 'subtotal', 'Subtotal') || 0),
  voucherCode: valueOf(order, 'voucherCode', 'VoucherCode') || '',
  voucherDiscount: Number(valueOf(order, 'voucherDiscount', 'VoucherDiscount') || 0),
  note: valueOf(order, 'note', 'Note') || '',
  vnpayTxnRef: valueOf(order, 'vnpayTxnRef', 'VnpayTxnRef') || '',
  shipmentId: valueOf(order, 'shipmentId', 'ShipmentId'),
  trackingCode: valueOf(order, 'trackingCode', 'TrackingCode') || '',
  items: (valueOf(order, 'items', 'Items') || []).map(normalizeItem),
});

const getPaymentInfo = (order) => {
  const method = order?.vnpayTxnRef ? 'VNPay' : 'COD';
  const refundStates = {
    Pending: { label: 'Chờ hoàn tiền', className: 'border-amber-200 bg-amber-50 text-amber-700' },
    Processing: { label: 'Đang hoàn tiền', className: 'border-sky-200 bg-sky-50 text-sky-700' },
    Completed: { label: 'Đã hoàn tiền', className: 'border-emerald-200 bg-emerald-50 text-emerald-700' },
    Rejected: { label: 'Hoàn tiền bị từ chối', className: 'border-red-200 bg-red-50 text-red-700' },
    Failed: { label: 'Hoàn tiền thất bại', className: 'border-red-200 bg-red-50 text-red-700' },
  };

  if (method === 'VNPay' && refundStates[order?.refundStatus]) {
    return {
      method,
      paid: order.refundStatus !== 'Completed',
      ...refundStates[order.refundStatus],
    };
  }

  const paid = method === 'VNPay' ? Boolean(order?.vnpayTxnRef) : order?.status === 'Success';

  return {
    method,
    paid,
    label: paid ? 'Đã thanh toán' : 'Chưa thanh toán',
    className: paid ? 'border-emerald-200 bg-emerald-50 text-emerald-700' : 'border-amber-200 bg-amber-50 text-amber-700',
  };
};

const StatusBadge = ({ status }) => {
  const meta = statusMeta[status] || { label: status || '-', className: 'border-slate-200 bg-slate-100 text-slate-600' };
  return <span className={`inline-flex whitespace-nowrap rounded-full border px-3 py-1 text-xs font-bold ${meta.className}`}>{meta.label}</span>;
};

const OrderDetailModal = ({ orderId, onClose, onCanceled }) => {
  const [order, setOrder] = useState(null);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [shipmentOpen, setShipmentOpen] = useState(false);
  const [afterSalesType, setAfterSalesType] = useState(null);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  const loadOrder = async () => {
    setLoading(true);

    try {
      const data = await getUserOrderById(orderId);
      setOrder(normalizeOrderDetail(data));
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let ignore = false;

    const loadInitialOrder = async () => {
      try {
        const data = await getUserOrderById(orderId);
        if (!ignore) setOrder(normalizeOrderDetail(data));
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadInitialOrder();
    return () => {
      ignore = true;
    };
  }, [orderId]);

  const canCancel = ['InProgress', 'Confirmed', 'Shipping'].includes(order?.status);
  const payment = getPaymentInfo(order);
  const returnWindowDays = [...new Set((order?.items || []).map((item) => item.returnWindowDays))].sort((a, b) => a - b);
  const returnPolicyMessage = returnWindowDays.length === 1
    ? returnWindowDays[0] > 0
      ? `Bạn có quyền yêu cầu trả hàng trong vòng ${returnWindowDays[0]} ngày kể từ ngày giao hàng thành công.`
      : 'Các sản phẩm trong đơn này không áp dụng trả hàng.'
    : `Thời hạn trả hàng được áp dụng theo từng sản phẩm: ${returnWindowDays.map((days) => (days > 0 ? `${days} ngày` : 'không áp dụng')).join(', ')}.`;

  const handleCancel = async () => {
    if (!window.confirm('Bạn có chắc muốn hủy đơn hàng này?')) return;
    setSubmitting(true);

    try {
      const result = await cancelUserOrder(order.id);
      setToast({ message: result?.message || 'Đã hủy đơn hàng.', type: 'success' });
      await loadOrder();
      onCanceled?.();
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-sm">
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="flex max-h-[92vh] w-full max-w-4xl flex-col overflow-hidden rounded-2xl bg-white shadow-2xl">
        <div className="flex items-center justify-between border-b border-slate-200 px-6 py-4">
          <div>
            <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Chi tiết đơn hàng</p>
            <h2 className="text-2xl font-black text-slate-950">Đơn #{orderId}</h2>
          </div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100">
            <X className="h-5 w-5" />
          </button>
        </div>

        {loading ? (
          <div className="m-6 h-80 animate-pulse rounded-xl bg-slate-100" />
        ) : order ? (
          <div className="overflow-y-auto p-6">
            <div className="grid gap-4 lg:grid-cols-3">
              <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
                <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Trạng thái</p>
                <div className="mt-2">
                  <StatusBadge status={order.status} />
                </div>
                <p className="mt-3 text-sm font-semibold text-slate-600">{formatDateTime(order.orderDate)}</p>
              </div>
              <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
                <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Người nhận</p>
                <p className="mt-2 font-black text-slate-950">{order.fullname}</p>
                <p className="mt-1 text-sm font-semibold text-slate-600">{order.phoneNumber || '-'}</p>
              </div>
              <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
                <p className="flex items-center gap-2 text-xs font-bold uppercase tracking-wide text-slate-500">
                  <CreditCard className="h-4 w-4" />
                  Thanh toán
                </p>
                <p className="mt-2 text-xl font-black text-slate-950">{formatCurrency(order.totalPrice)}</p>
                <div className="mt-2 flex flex-wrap gap-2">
                  <span className="inline-flex whitespace-nowrap rounded-full border border-slate-200 bg-white px-3 py-1 text-xs font-bold text-slate-700">{payment.method}</span>
                  <span className={`inline-flex whitespace-nowrap rounded-full border px-3 py-1 text-xs font-bold ${payment.className}`}>{payment.label}</span>
                </div>
                {order.refundStatus && (
                  <p className="mt-2 text-xs font-bold text-sky-700">
                    Hoàn tiền: {formatCurrency(order.refundAmount)}
                    {order.refundMessage ? ` - ${order.refundMessage}` : ''}
                  </p>
                )}
                {order.voucherCode && (
                  <p className="mt-2 text-xs font-bold text-emerald-700">
                    Voucher {order.voucherCode}: -{formatCurrency(order.voucherDiscount)}
                  </p>
                )}
              </div>
            </div>

            {order.warrantyMonths > 0 && (
              <div className="mt-5 flex flex-col gap-2 rounded-xl border border-indigo-200 bg-indigo-50 p-4 text-indigo-950 sm:flex-row sm:items-center sm:justify-between">
                <p className="flex items-center gap-2 font-black">
                  <ShieldCheck className="h-5 w-5 text-indigo-600" />
                  Bảo hành {order.warrantyMonths} tháng
                </p>
                <p className="text-sm font-bold text-indigo-700">
                  Từ ngày đặt đến hết {formatDate(order.warrantyExpiresAt)}
                </p>
              </div>
            )}

            <div className="mt-5 rounded-xl border border-slate-200 bg-slate-50 p-4 text-sm font-semibold leading-6 text-slate-700">
              {order.address || '-'}
            </div>

            <div className="mt-5 overflow-hidden rounded-xl border border-slate-200">
              <table className="w-full min-w-[720px] text-left text-sm">
                <thead className="bg-slate-100 text-xs font-bold uppercase tracking-wide text-slate-600">
                  <tr>
                    <th className="px-4 py-3">Sản phẩm</th>
                    <th className="px-4 py-3">Phân loại</th>
                    <th className="px-4 py-3">Số lượng</th>
                    <th className="px-4 py-3 text-right">Đơn giá</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-200">
                  {order.items.map((item) => (
                    <tr key={`${item.productDetailId}-${item.productName}`}>
                      <td className="px-4 py-3">
                        <div className="flex items-center gap-3">
                          <div className="flex h-14 w-14 items-center justify-center overflow-hidden rounded-lg bg-slate-100">
                            {item.imageUrl ? <img src={item.imageUrl} alt={item.productName} className="h-full w-full object-cover" /> : <Package className="h-6 w-6 text-slate-400" />}
                          </div>
                          <p className="font-black text-slate-950">{item.productName}</p>
                        </div>
                      </td>
                      <td className="px-4 py-3">
                        <p className="font-semibold">Size: {item.sizeName || '-'}</p>
                        <p className="text-xs font-semibold text-slate-500">Màu: {item.variantName || '-'}</p>
                      </td>
                      <td className="px-4 py-3 font-bold">{item.quantity}</td>
                      <td className="px-4 py-3 text-right font-black">{formatCurrency(item.price)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {order.items.length > 0 && (
              <div className="mt-5 flex items-start gap-3 rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm font-bold leading-6 text-emerald-900">
                <PackageCheck className="mt-0.5 h-5 w-5 shrink-0 text-emerald-600" />
                <p>{returnPolicyMessage}</p>
              </div>
            )}

            <div className="mt-5 flex flex-wrap justify-end gap-3">
              {order.shipmentId && (
                <button type="button" onClick={() => setShipmentOpen(true)} className="inline-flex h-10 items-center gap-2 rounded-lg border border-indigo-200 px-4 text-sm font-bold text-indigo-700 transition hover:bg-indigo-50">
                  <Truck className="h-4 w-4" />
                  Xem vận đơn
                </button>
              )}
              {order.status === 'Success' && (
                <>
                  <button type="button" onClick={() => setAfterSalesType('return')} className="inline-flex h-10 items-center gap-2 rounded-lg border border-emerald-200 px-4 text-sm font-bold text-emerald-700 transition hover:bg-emerald-50">
                    <PackageCheck className="h-4 w-4" /> Yêu cầu trả hàng
                  </button>
                  <button type="button" onClick={() => setAfterSalesType('warranty')} className="inline-flex h-10 items-center gap-2 rounded-lg border border-indigo-200 px-4 text-sm font-bold text-indigo-700 transition hover:bg-indigo-50">
                    <ShieldCheck className="h-4 w-4" /> Yêu cầu bảo hành
                  </button>
                </>
              )}
              {canCancel && (
                <button type="button" onClick={handleCancel} disabled={submitting} className="inline-flex h-10 items-center gap-2 rounded-lg border border-red-200 px-4 text-sm font-bold text-red-700 transition hover:bg-red-50 disabled:cursor-not-allowed disabled:opacity-50">
                  <Trash2 className="h-4 w-4" /> Hủy đơn hàng
                </button>
              )}
            </div>
          </div>
        ) : (
          <div className="p-6 text-sm font-bold text-red-600">Không tải được đơn hàng.</div>
        )}
      </div>

      {shipmentOpen && order?.shipmentId && (
        <AdminShipmentDetailModal
          shipmentId={order.shipmentId}
          trackingRequest={getUserShipmentTracking}
          onClose={() => setShipmentOpen(false)}
        />
      )}
      {afterSalesType && order && (
        <ReturnWarrantyRequestModal
          orderId={order.id}
          type={afterSalesType}
          onClose={() => setAfterSalesType(null)}
          onSuccess={(message) => setToast({ message, type: 'success' })}
        />
      )}
    </div>
  );
};

const OrderHistoryPage = () => {
  const authUser = getAuthUser();
  const [orders, setOrders] = useState([]);
  const [filters, setFilters] = useState({ fromDate: '', toDate: '' });
  const [loading, setLoading] = useState(true);
  const [selectedOrderId, setSelectedOrderId] = useState(null);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  const loadOrders = async ({ showLoading = true } = {}) => {
    if (showLoading) setLoading(true);

    try {
      const data = await getUserOrderHistory(filters);
      setOrders((data || []).map(normalizeOrder));
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let ignore = false;

    const loadInitialOrders = async () => {
      try {
        const data = await getUserOrderHistory({ fromDate: '', toDate: '' });
        if (!ignore) setOrders((data || []).map(normalizeOrder));
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    if (authUser?.token) loadInitialOrders();
    return () => {
      ignore = true;
    };
  }, [authUser?.token]);

  if (!authUser?.token) return <Navigate to="/login" replace />;

  const handleSubmit = (event) => {
    event.preventDefault();
    loadOrders();
  };

  return (
    <main className="min-h-screen bg-slate-50 text-slate-950">
      <CatalogHeader />
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <section className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
        <div className="mb-6 flex flex-col justify-between gap-4 sm:flex-row sm:items-end">
          <div>
            <p className="text-sm font-bold uppercase tracking-wide text-slate-500">Shoe Store</p>
            <h1 className="text-3xl font-black">Lịch sử đơn hàng</h1>
          </div>
          <div className="flex flex-col gap-3 sm:flex-row">
            <Link to="/after-sales" className="inline-flex h-11 items-center justify-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-bold text-slate-700 hover:border-slate-950">
              <ShieldCheck className="h-4 w-4" />
              Trả hàng và bảo hành
            </Link>
            <Link to="/" className="inline-flex h-11 items-center justify-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-bold text-slate-700 hover:border-slate-950">
              <ArrowLeft className="h-4 w-4" />
              Quay về trang chủ
            </Link>
            <button type="button" onClick={() => loadOrders()} className="inline-flex h-11 items-center justify-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-bold text-slate-700 hover:border-slate-950">
              <RefreshCcw className="h-4 w-4" />
              Tải lại
            </button>
          </div>
        </div>

        <form onSubmit={handleSubmit} className="mb-5 grid gap-3 rounded-xl border border-slate-200 bg-white p-4 sm:grid-cols-[auto_auto_auto]">
          <input type="date" value={filters.fromDate} onChange={(event) => setFilters((current) => ({ ...current, fromDate: event.target.value }))} className="h-11 rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" />
          <input type="date" value={filters.toDate} onChange={(event) => setFilters((current) => ({ ...current, toDate: event.target.value }))} className="h-11 rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" />
          <button type="submit" className="h-11 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white hover:bg-slate-800">Lọc đơn hàng</button>
        </form>

        <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          <table className="w-full min-w-[980px] table-fixed text-left text-sm">
            <colgroup>
              <col className="w-[13%]" />
              <col className="w-[20%]" />
              <col className="w-[20%]" />
              <col className="w-[20%]" />
              <col className="w-[17%]" />
              <col className="w-[10%]" />
            </colgroup>
            <thead className="bg-slate-100 text-xs font-bold uppercase tracking-wide text-slate-600">
              <tr>
                <th className="px-4 py-3">Đơn hàng</th>
                <th className="px-4 py-3">Ngày đặt</th>
                <th className="px-4 py-3 text-right">Tổng tiền</th>
                <th className="px-4 py-3">Bảo hành</th>
                <th className="px-4 py-3">Trạng thái</th>
                <th className="px-4 py-3 text-right">Thao tác</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200">
              {loading ? (
                <tr>
                  <td colSpan="6" className="px-4 py-8 text-center font-semibold text-slate-500">Đang tải lịch sử đơn hàng...</td>
                </tr>
              ) : orders.length ? (
                orders.map((order) => (
                  <tr key={order.id}>
                    <td className="px-4 py-3 font-black text-slate-950">#{order.id}</td>
                    <td className="px-4 py-3 font-semibold text-slate-700">{formatDateTime(order.orderDate)}</td>
                    <td className="px-4 py-3 text-right font-black">{formatCurrency(order.totalPrice)}</td>
                    <td className="px-4 py-3">
                      <p className="font-black text-indigo-700">{order.warrantyMonths} tháng</p>
                      <p className="mt-1 text-xs font-semibold text-slate-500">Đến {formatDate(order.warrantyExpiresAt)}</p>
                    </td>
                    <td className="px-4 py-3">
                      <StatusBadge status={order.status} />
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex justify-end">
                        <button type="button" onClick={() => setSelectedOrderId(order.id)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950" title="Xem chi tiết">
                          <Eye className="h-4 w-4" />
                        </button>
                      </div>
                    </td>
                  </tr>
                ))
              ) : (
                <tr>
                  <td colSpan="6" className="px-4 py-10 text-center font-semibold text-slate-500">Bạn chưa có đơn hàng nào.</td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </section>

      {selectedOrderId && <OrderDetailModal orderId={selectedOrderId} onClose={() => setSelectedOrderId(null)} onCanceled={() => loadOrders({ showLoading: false })} />}
    </main>
  );
};

export default OrderHistoryPage;
