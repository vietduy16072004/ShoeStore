import { Eye, Package, RefreshCcw, Truck } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { getAdminShipments } from '../../api/shipmentApi';
import AdminShipmentDetailModal from '../../components/admin/AdminShipmentDetailModal';
import Toast from '../../components/toast/Toast';
import { formatCurrency } from '../../utils/formatCurrency';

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

const normalizeShipment = (shipment) => ({
  id: valueOf(shipment, 'shipment_Id', 'Shipment_Id'),
  orderId: valueOf(shipment, 'order_Id', 'Order_Id'),
  customerName: valueOf(shipment, 'customerName', 'CustomerName') || 'Khách hàng',
  carrierName: valueOf(shipment, 'carrierName', 'CarrierName') || 'GHN',
  trackingCode: valueOf(shipment, 'trackingCode', 'TrackingCode') || '',
  expectedDeliveryTime: valueOf(shipment, 'expectedDeliveryTime', 'ExpectedDeliveryTime'),
  actualShippingFee: Number(valueOf(shipment, 'actualShippingFee', 'ActualShippingFee') || 0),
});

const ShipmentPage = () => {
  const [shipments, setShipments] = useState([]);
  const [loading, setLoading] = useState(true);
  const [selectedShipmentId, setSelectedShipmentId] = useState(null);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  const loadShipments = async () => {
    setLoading(true);

    try {
      const data = await getAdminShipments();
      setShipments((data || []).map(normalizeShipment));
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadShipments();
  }, []);

  const totalShippingFee = useMemo(() => shipments.reduce((sum, shipment) => sum + shipment.actualShippingFee, 0), [shipments]);

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="mb-6 flex flex-col justify-between gap-4 lg:flex-row lg:items-center">
        <div>
          <p className="text-sm font-semibold uppercase tracking-wide text-slate-500">Quản trị vận hành</p>
          <h1 className="mt-1 text-3xl font-black">Quản lý vận đơn</h1>
        </div>
        <button type="button" onClick={loadShipments} className="inline-flex h-11 items-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-bold text-slate-700 hover:border-slate-950">
          <RefreshCcw className="h-4 w-4" />
          Tải lại
        </button>
      </div>

      <div className="mb-5 grid gap-4 md:grid-cols-3">
        <div className="rounded-lg border border-slate-200 bg-white p-4">
          <p className="text-sm font-bold text-slate-500">Số vận đơn</p>
          <p className="mt-1 text-2xl font-black">{shipments.length}</p>
        </div>
        <div className="rounded-lg border border-slate-200 bg-white p-4">
          <p className="text-sm font-bold text-slate-500">Tổng phí GHN</p>
          <p className="mt-1 text-2xl font-black">{formatCurrency(totalShippingFee)}</p>
        </div>
        <div className="rounded-lg border border-slate-200 bg-white p-4">
          <p className="text-sm font-bold text-slate-500">Nhà vận chuyển</p>
          <p className="mt-1 text-2xl font-black">{shipments.filter((shipment) => shipment.carrierName).length ? 'GHN' : '-'}</p>
        </div>
      </div>

      <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white shadow-sm">
        <table className="w-full table-fixed text-left text-sm">
          <colgroup>
            <col className="w-[16%]" />
            <col className="w-[9%]" />
            <col className="w-[18%]" />
            <col className="w-[16%]" />
            <col className="w-[15%]" />
            <col className="w-[14%]" />
            <col className="w-[12%]" />
          </colgroup>
          <thead className="bg-slate-100 text-xs font-bold uppercase tracking-wide text-slate-600">
            <tr>
              <th className="px-4 py-3">Vận đơn</th>
              <th className="px-4 py-3">Đơn hàng</th>
              <th className="px-4 py-3">Khách hàng</th>
              <th className="px-4 py-3">Mã GHN</th>
              <th className="px-4 py-3">Dự kiến giao</th>
              <th className="px-4 py-3 text-right">Phí thực tế</th>
              <th className="px-3 py-3 text-center">Thao tác</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-200">
            {loading ? (
              <tr>
                <td colSpan="7" className="px-4 py-8 text-center font-semibold text-slate-500">Đang tải vận đơn...</td>
              </tr>
            ) : shipments.length ? (
              shipments.map((shipment) => (
                <tr key={shipment.id} className="align-middle">
                  <td className="px-4 py-3">
                    <div className="flex items-center gap-3">
                      <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-lg bg-indigo-50 text-indigo-700">
                        <Truck className="h-5 w-5" />
                      </span>
                      <div className="min-w-0">
                        <p className="truncate font-black text-slate-950">#{shipment.id}</p>
                        <p className="truncate text-xs font-semibold text-slate-500">{shipment.carrierName}</p>
                      </div>
                    </div>
                  </td>
                  <td className="px-4 py-3 font-bold text-slate-700">#{shipment.orderId}</td>
                  <td className="px-4 py-3">
                    <p className="truncate font-bold text-slate-950">{shipment.customerName}</p>
                  </td>
                  <td className="px-4 py-3">
                    <span className="inline-flex max-w-full truncate whitespace-nowrap rounded-lg bg-slate-100 px-2.5 py-1 text-xs font-black text-slate-700">{shipment.trackingCode || '-'}</span>
                  </td>
                  <td className="px-4 py-3 whitespace-nowrap font-semibold text-slate-700">{formatDateTime(shipment.expectedDeliveryTime)}</td>
                  <td className="px-4 py-3 text-right font-black">{formatCurrency(shipment.actualShippingFee)}</td>
                  <td className="px-3 py-3">
                    <div className="flex justify-center">
                      <button type="button" title="Xem hành trình" onClick={() => setSelectedShipmentId(shipment.id)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950">
                        <Eye className="h-4 w-4" />
                      </button>
                    </div>
                  </td>
                </tr>
              ))
            ) : (
              <tr>
                <td colSpan="7" className="px-4 py-10 text-center">
                  <Package className="mx-auto h-10 w-10 text-slate-300" />
                  <p className="mt-3 text-sm font-bold text-slate-500">Chưa có vận đơn. Hãy tạo GHN từ đơn hàng đã xác nhận.</p>
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      <AdminShipmentDetailModal shipmentId={selectedShipmentId} onClose={() => setSelectedShipmentId(null)} />
    </section>
  );
};

export default ShipmentPage;
