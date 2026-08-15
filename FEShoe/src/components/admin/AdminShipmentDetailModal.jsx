import { MapPin, Package, Truck, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { getShipmentTracking } from '../../api/shipmentApi';
import { formatCurrency } from '../../utils/formatCurrency';
import Toast from '../toast/Toast';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const formatDateTime = (value) => {
  if (!value) return '-';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '-';

  return new Intl.DateTimeFormat('vi-VN', {
    dateStyle: 'short',
    timeStyle: 'short',
  }).format(date);
};

const normalizeTracking = (tracking) => ({
  id: valueOf(tracking, 'shipment_Id', 'Shipment_Id'),
  orderId: valueOf(tracking, 'order_Id', 'Order_Id'),
  customerName: valueOf(tracking, 'customerName', 'CustomerName') || 'Khách hàng',
  carrierName: valueOf(tracking, 'carrierName', 'CarrierName') || 'GHN',
  trackingCode: valueOf(tracking, 'trackingCode', 'TrackingCode') || '',
  expectedDeliveryTime: valueOf(tracking, 'expectedDeliveryTime', 'ExpectedDeliveryTime'),
  actualShippingFee: Number(valueOf(tracking, 'actualShippingFee', 'ActualShippingFee') || 0),
  orderAddress: valueOf(tracking, 'orderAddress', 'OrderAddress') || '',
  orderPhone: valueOf(tracking, 'orderPhone', 'OrderPhone') || '',
  shippingLogs: (valueOf(tracking, 'shippingLogs', 'ShippingLogs') || []).map((log) => ({
    status: valueOf(log, 'status', 'Status') || '',
    description: valueOf(log, 'description', 'Description') || '',
    location: valueOf(log, 'location', 'Location') || '',
    timestamp: valueOf(log, 'timestamp', 'Timestamp'),
  })),
});

const AdminShipmentDetailModal = ({ shipmentId, onClose, trackingRequest = getShipmentTracking }) => {
  const [tracking, setTracking] = useState(null);
  const [loading, setLoading] = useState(false);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  useEffect(() => {
    let ignore = false;

    const loadTracking = async () => {
      setLoading(true);
      setTracking(null);

      try {
        const data = await trackingRequest(shipmentId);
        if (!ignore) setTracking(normalizeTracking(data));
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    if (shipmentId) loadTracking();

    return () => {
      ignore = true;
    };
  }, [shipmentId, trackingRequest]);

  if (!shipmentId) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-sm">
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="flex max-h-[92vh] w-full max-w-4xl flex-col overflow-hidden rounded-2xl bg-white shadow-2xl">
        <div className="flex items-center justify-between border-b border-slate-200 px-6 py-4">
          <div>
            <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Hành trình vận đơn</p>
            <h2 className="text-2xl font-black text-slate-950">Vận đơn #{shipmentId}</h2>
          </div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100">
            <X className="h-5 w-5" />
          </button>
        </div>

        <div className="overflow-y-auto p-6">
          {loading ? (
            <div className="h-80 animate-pulse rounded-xl bg-slate-100" />
          ) : tracking ? (
            <div className="space-y-5">
              <div className="grid gap-4 lg:grid-cols-3">
                <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
                  <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Mã GHN</p>
                  <p className="mt-2 text-lg font-black text-slate-950">{tracking.trackingCode || '-'}</p>
                  <p className="mt-1 text-sm font-semibold text-slate-600">{tracking.carrierName}</p>
                </div>
                <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
                  <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Người nhận</p>
                  <p className="mt-2 text-lg font-black text-slate-950">{tracking.customerName}</p>
                  <p className="mt-1 text-sm font-semibold text-slate-600">{tracking.orderPhone || '-'}</p>
                </div>
                <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
                  <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Phí vận chuyển</p>
                  <p className="mt-2 text-lg font-black text-slate-950">{formatCurrency(tracking.actualShippingFee)}</p>
                  <p className="mt-1 text-sm font-semibold text-slate-600">Dự kiến: {formatDateTime(tracking.expectedDeliveryTime)}</p>
                </div>
              </div>

              <div className="rounded-xl border border-slate-200 bg-white p-4">
                <div className="flex gap-2 text-sm font-semibold leading-6 text-slate-700">
                  <MapPin className="mt-1 h-4 w-4 shrink-0 text-slate-500" />
                  <span>{tracking.orderAddress || '-'}</span>
                </div>
              </div>

              <div className="rounded-xl border border-slate-200 bg-white p-4">
                <h3 className="flex items-center gap-2 text-lg font-black text-slate-950">
                  <Truck className="h-5 w-5" />
                  Lịch sử vận chuyển
                </h3>
                <div className="mt-4 space-y-4">
                  {tracking.shippingLogs.length ? (
                    tracking.shippingLogs.map((log, index) => (
                      <div key={`${log.timestamp}-${index}`} className="relative border-l-2 border-slate-200 pl-4">
                        <span className="absolute -left-[7px] top-1 h-3 w-3 rounded-full bg-indigo-600" />
                        <div className="rounded-lg bg-slate-50 p-3">
                          <div className="flex flex-col justify-between gap-1 sm:flex-row sm:items-center">
                            <p className="font-black text-slate-950">{log.status || 'Cập nhật vận đơn'}</p>
                            <p className="text-xs font-bold text-slate-500">{formatDateTime(log.timestamp)}</p>
                          </div>
                          <p className="mt-1 text-sm font-semibold text-slate-700">{log.description || '-'}</p>
                          <p className="mt-1 text-xs font-semibold text-slate-500">{log.location || '-'}</p>
                        </div>
                      </div>
                    ))
                  ) : (
                    <div className="rounded-lg bg-slate-50 px-4 py-8 text-center text-sm font-bold text-slate-500">Chưa có lịch sử vận chuyển.</div>
                  )}
                </div>
              </div>
            </div>
          ) : (
            <div className="rounded-xl border border-slate-200 bg-white px-4 py-10 text-center">
              <Package className="mx-auto h-10 w-10 text-slate-300" />
              <p className="mt-3 text-sm font-bold text-red-600">Không tải được vận đơn.</p>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};

export default AdminShipmentDetailModal;
