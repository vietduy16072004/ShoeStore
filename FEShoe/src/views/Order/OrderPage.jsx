import { Eye, PackageCheck, RefreshCcw, Search, Send, Truck, X } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { getAdminOrderById, getAdminOrders, pushOrderToGhn, updateOrderStatus } from '../../api/orderApi';
import { buildAssetUrl } from '../../api/request';
import AdminShipmentDetailModal from '../../components/admin/AdminShipmentDetailModal';
import Toast from '../../components/toast/Toast';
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

const nextStatuses = {
  InProgress: ['Confirmed', 'Canceled'],
  Shipping: ['Success'],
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
});

const normalizeItem = (item) => ({
  productDetailId: valueOf(item, 'productDetail_Id', 'ProductDetail_Id'),
  productName: valueOf(item, 'product_Name', 'Product_Name') || 'Sản phẩm',
  imageUrl: buildAssetUrl(valueOf(item, 'imageUrl', 'ImageUrl')),
  sizeName: valueOf(item, 'size_Name', 'Size_Name'),
  variantName: valueOf(item, 'variants_Name', 'Variants_Name'),
  quantity: Number(valueOf(item, 'quantity', 'Quantity') || 0),
  price: Number(valueOf(item, 'price', 'Price') || 0),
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
  trackingCode: valueOf(order, 'trackingCode', 'TrackingCode') || '',
  shipmentId: valueOf(order, 'shipmentId', 'ShipmentId'),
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

const OrderDetailModal = ({ orderId, onClose, onChanged }) => {
  const [order, setOrder] = useState(null);
  const [selectedStatus, setSelectedStatus] = useState('');
  const [selectedShipmentId, setSelectedShipmentId] = useState(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  const loadOrder = async () => {
    setLoading(true);

    try {
      const data = await getAdminOrderById(orderId);
      const normalized = normalizeOrderDetail(data);
      setOrder(normalized);
      setSelectedStatus('');
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadOrder();
  }, [orderId]);

  const allowedStatuses = useMemo(() => nextStatuses[order?.status] || [], [order?.status]);
  const canUpdateStatus = order?.status !== 'Confirmed' && allowedStatuses.length > 0;
  const canPushGhn = order?.status === 'Confirmed' && !order?.shipmentId && !order?.trackingCode;
  const payment = getPaymentInfo(order);

  const handleUpdateStatus = async () => {
    if (!selectedStatus) {
      setToast({ message: 'Vui lòng chọn trạng thái mới.', type: 'error' });
      return;
    }

    setSaving(true);

    try {
      const result = await updateOrderStatus(order.id, selectedStatus);
      setToast({ message: result?.message || 'Đã cập nhật trạng thái đơn hàng.', type: 'success' });
      await loadOrder();
      onChanged?.();
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setSaving(false);
    }
  };

  const handlePushGhn = async () => {
    if (!window.confirm('Tạo vận đơn GHN cho đơn hàng này?')) return;
    setSaving(true);

    try {
      await pushOrderToGhn(order.id);
      setToast({ message: 'Đã tạo vận đơn GHN.', type: 'success' });
      await loadOrder();
      onChanged?.();
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setSaving(false);
    }
  };

  const handleViewShipment = () => {
    if (!order?.shipmentId) return;
    setSelectedShipmentId(order.shipmentId);
  };

  return (
    <>
      <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-sm">
        <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="flex max-h-[92vh] w-full max-w-5xl flex-col overflow-hidden rounded-2xl bg-white shadow-2xl">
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
          <div className="m-6 h-96 animate-pulse rounded-xl bg-slate-100" />
        ) : order ? (
          <div className="overflow-y-auto p-6">
            <div className="grid gap-4 lg:grid-cols-3">
              <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
                <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Khách hàng</p>
                <h3 className="mt-2 text-lg font-black">{order.fullname}</h3>
                <p className="mt-1 text-sm font-semibold text-slate-600">{order.email || '-'}</p>
                <p className="text-sm text-slate-600">{order.phoneNumber || '-'}</p>
              </div>
              <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
                <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Giao hàng</p>
                <p className="mt-2 text-sm font-semibold leading-6 text-slate-700">{order.address || '-'}</p>
                <p className="mt-2 text-sm font-bold text-slate-600">Phí ship: {formatCurrency(order.shippingFee)}</p>
              </div>
              <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
                <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Thanh toán</p>
                <p className="mt-2 text-xl font-black text-slate-950">{formatCurrency(order.totalPrice)}</p>
                <div className="mt-2 flex flex-wrap gap-2">
                  <span className="inline-flex whitespace-nowrap rounded-full border border-slate-200 bg-white px-3 py-1 text-xs font-bold text-slate-700">{payment.method}</span>
                  <span className={`inline-flex whitespace-nowrap rounded-full border px-3 py-1 text-xs font-bold ${payment.className}`}>{payment.label}</span>
                </div>
                {payment.method === 'VNPay' && <p className="mt-2 truncate text-xs font-semibold text-slate-500">Mã VNPay: {order.vnpayTxnRef || 'Chưa có'}</p>}
                {order.refundStatus && (
                  <p className="mt-1 text-xs font-bold text-sky-700">
                    Hoàn tiền: {formatCurrency(order.refundAmount)}
                    {order.refundMessage ? ` - ${order.refundMessage}` : ''}
                  </p>
                )}
                {order.voucherCode && <p className="mt-1 truncate text-xs font-bold text-emerald-700">Voucher {order.voucherCode}: -{formatCurrency(order.voucherDiscount)}</p>}
                <p className="mt-1 text-sm font-semibold text-slate-600">GHN: {order.trackingCode || 'Chưa tạo vận đơn'}</p>
              </div>
            </div>

            <div className="mt-5 rounded-xl border border-slate-200 bg-white p-4">
              <div className="flex flex-col justify-between gap-3 lg:flex-row lg:items-center">
                <div>
                  <p className="text-sm font-bold text-slate-500">Trạng thái hiện tại</p>
                  <div className="mt-2">
                    <StatusBadge status={order.status} />
                  </div>
                </div>
                <div className="flex flex-col gap-2 sm:flex-row sm:items-center">
                  {canUpdateStatus && (
                    <>
                      <select
                        value={selectedStatus}
                        onChange={(event) => setSelectedStatus(event.target.value)}
                        disabled={saving}
                        className="h-10 rounded-lg border border-slate-300 px-3 text-sm font-bold outline-none disabled:bg-slate-100"
                      >
                        <option value="">Chọn trạng thái mới</option>
                        {allowedStatuses.map((status) => (
                          <option key={status} value={status}>
                            {statusMeta[status]?.label || status}
                          </option>
                        ))}
                      </select>
                      <button
                        type="button"
                        onClick={handleUpdateStatus}
                        disabled={!selectedStatus || saving}
                        className="inline-flex h-10 items-center justify-center gap-2 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white disabled:opacity-50"
                      >
                        <PackageCheck className="h-4 w-4" />
                        Cập nhật
                      </button>
                    </>
                  )}
                  {order.shipmentId ? (
                    <button
                      type="button"
                      onClick={handleViewShipment}
                      className="inline-flex h-10 items-center justify-center gap-2 rounded-lg bg-emerald-600 px-4 text-sm font-bold text-white hover:bg-emerald-700"
                    >
                      <Truck className="h-4 w-4" />
                      Xem vận đơn
                    </button>
                  ) : (
                    <button
                      type="button"
                      onClick={handlePushGhn}
                      disabled={!canPushGhn || saving}
                      className="inline-flex h-10 items-center justify-center gap-2 rounded-lg bg-indigo-600 px-4 text-sm font-bold text-white disabled:opacity-50"
                    >
                      <Send className="h-4 w-4" />
                      Tạo vận đơn GHN
                    </button>
                  )}
                </div>
              </div>
            </div>

            <div className="mt-5 overflow-hidden rounded-xl border border-slate-200">
              <table className="w-full min-w-[760px] text-left text-sm">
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
                          <div className="h-14 w-14 overflow-hidden rounded-lg bg-slate-100">
                            {item.imageUrl && <img src={item.imageUrl} alt={item.productName} className="h-full w-full object-cover" />}
                          </div>
                          <div>
                            <p className="font-black text-slate-950">{item.productName}</p>
                            <p className="text-xs font-semibold text-slate-500">Detail ID: {item.productDetailId}</p>
                          </div>
                        </div>
                      </td>
                      <td className="px-4 py-3">
                        <p className="font-semibold text-slate-700">Size: {item.sizeName || '-'}</p>
                        <p className="text-xs font-semibold text-slate-500">Màu: {item.variantName || '-'}</p>
                      </td>
                      <td className="px-4 py-3 font-bold">{item.quantity}</td>
                      <td className="px-4 py-3 text-right font-black">{formatCurrency(item.price)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {order.note && (
              <div className="mt-5 rounded-xl border border-slate-200 bg-slate-50 p-4">
                <p className="text-sm font-bold text-slate-500">Ghi chú</p>
                <p className="mt-1 text-sm font-semibold text-slate-700">{order.note}</p>
              </div>
            )}
          </div>
        ) : (
          <div className="p-6 text-sm font-bold text-red-600">Không tải được đơn hàng.</div>
        )}
      </div>
      </div>
      <AdminShipmentDetailModal shipmentId={selectedShipmentId} onClose={() => setSelectedShipmentId(null)} />
    </>
  );
};

const OrderPage = () => {
  const [orders, setOrders] = useState([]);
  const [filters, setFilters] = useState({ search: '', fromDate: '', toDate: '' });
  const [loading, setLoading] = useState(true);
  const [selectedOrderId, setSelectedOrderId] = useState(null);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  const loadOrders = async ({ showLoading = true } = {}) => {
    if (showLoading) setLoading(true);

    try {
      const data = await getAdminOrders(filters);
      setOrders((data || []).map(normalizeOrder));
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadOrders();
  }, []);

  const totalRevenue = useMemo(() => orders.reduce((sum, order) => sum + order.totalPrice, 0), [orders]);

  const updateFilter = (field, value) => {
    setFilters((current) => ({ ...current, [field]: value }));
  };

  const handleSearch = (event) => {
    event.preventDefault();
    loadOrders();
  };

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="mb-6 flex flex-col justify-between gap-4 lg:flex-row lg:items-center">
        <div>
          <p className="text-sm font-semibold uppercase tracking-wide text-slate-500">Quản trị vận hành</p>
          <h1 className="mt-1 text-3xl font-black">Tổng đơn hàng</h1>
        </div>
        <button type="button" onClick={() => loadOrders()} className="inline-flex h-11 items-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-bold text-slate-700 hover:border-slate-950">
          <RefreshCcw className="h-4 w-4" />
          Tải lại
        </button>
      </div>

      <form onSubmit={handleSearch} className="mb-5 grid gap-3 rounded-lg border border-slate-200 bg-white p-4 lg:grid-cols-[1fr_auto_auto_auto]">
        <label className="relative block">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
          <input value={filters.search} onChange={(event) => updateFilter('search', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 pl-10 pr-3 outline-none focus:border-slate-950" placeholder="Tìm username hoặc email" />
        </label>
        <input type="date" value={filters.fromDate} onChange={(event) => updateFilter('fromDate', event.target.value)} className="h-11 rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" />
        <input type="date" value={filters.toDate} onChange={(event) => updateFilter('toDate', event.target.value)} className="h-11 rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950" />
        <button type="submit" className="h-11 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white hover:bg-slate-800">Lọc đơn hàng</button>
      </form>

      <div className="mb-5 grid gap-4 md:grid-cols-3">
        <div className="rounded-lg border border-slate-200 bg-white p-4">
          <p className="text-sm font-bold text-slate-500">Số đơn</p>
          <p className="mt-1 text-2xl font-black">{orders.length}</p>
        </div>
        <div className="rounded-lg border border-slate-200 bg-white p-4">
          <p className="text-sm font-bold text-slate-500">Tổng giá trị</p>
          <p className="mt-1 text-2xl font-black">{formatCurrency(totalRevenue)}</p>
        </div>
        <div className="rounded-lg border border-slate-200 bg-white p-4">
          <p className="text-sm font-bold text-slate-500">Đang giao</p>
          <p className="mt-1 text-2xl font-black">{orders.filter((order) => order.status === 'Shipping').length}</p>
        </div>
      </div>

      <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white shadow-sm">
        <table className="w-full table-fixed text-left text-sm">
          <colgroup>
            <col className="w-[11%]" />
            <col className="w-[27%]" />
            <col className="w-[17%]" />
            <col className="w-[16%]" />
            <col className="w-[17%]" />
            <col className="w-[12%]" />
          </colgroup>
          <thead className="bg-slate-100 text-xs font-bold uppercase tracking-wide text-slate-600">
            <tr>
              <th className="px-4 py-3">Đơn hàng</th>
              <th className="px-4 py-3">Khách hàng</th>
              <th className="px-4 py-3">Ngày đặt</th>
              <th className="px-4 py-3 text-right">Tổng tiền</th>
              <th className="px-4 py-3">Trạng thái</th>
              <th className="px-4 py-3 text-right">Thao tác</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-200">
            {loading ? (
              <tr>
                <td colSpan="6" className="px-4 py-8 text-center font-semibold text-slate-500">Đang tải đơn hàng...</td>
              </tr>
            ) : orders.length ? (
              orders.map((order) => (
                <tr key={order.id} className="align-middle">
                  <td className="px-4 py-3">
                    <p className="font-black text-slate-950">#{order.id}</p>
                  </td>
                  <td className="px-4 py-3">
                    <p className="truncate font-bold text-slate-950">{order.fullname}</p>
                    <p className="truncate text-xs text-slate-500">{order.email || '-'}</p>
                  </td>
                  <td className="px-4 py-3 whitespace-nowrap font-semibold text-slate-700">{formatDateTime(order.orderDate)}</td>
                  <td className="px-4 py-3 text-right font-black">{formatCurrency(order.totalPrice)}</td>
                  <td className="px-4 py-3">
                    <StatusBadge status={order.status} />
                  </td>
                  <td className="px-3 py-3">
                    <div className="flex justify-center">
                      <button type="button" title="Xem chi tiết" onClick={() => setSelectedOrderId(order.id)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950">
                        <Eye className="h-4 w-4" />
                      </button>
                    </div>
                  </td>
                </tr>
              ))
            ) : (
              <tr>
                <td colSpan="6" className="px-4 py-8 text-center font-semibold text-slate-500">Không có đơn hàng.</td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      {selectedOrderId && <OrderDetailModal orderId={selectedOrderId} onClose={() => setSelectedOrderId(null)} onChanged={() => loadOrders({ showLoading: false })} />}
    </section>
  );
};

export default OrderPage;
