import { useEffect, useState } from 'react';
import { getDiscountEventById, updateDiscountEvent } from '../../api/discountEventApi';
import DiscountEventFormModal from './DiscountEventFormModal';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const normalizeEvent = (event) => ({
  eventName: valueOf(event, 'eventName', 'EventName') || '',
  description: valueOf(event, 'description', 'Description') || '',
  discountType: valueOf(event, 'discountType', 'DiscountType') || (String(valueOf(event, 'discountDisplay', 'DiscountDisplay') || '').includes('%') ? 1 : 2),
  discountValue: valueOf(event, 'discountValue', 'DiscountValue') || Number(String(valueOf(event, 'discountDisplay', 'DiscountDisplay') || '').replace(/[^\d.]/g, '')) || '',
  startDate: valueOf(event, 'startDate', 'StartDate'),
  endDate: valueOf(event, 'endDate', 'EndDate'),
  isActive: valueOf(event, 'isActive', 'IsActive') ?? true,
});

const productIdOf = (product) => valueOf(product, 'product_Id', 'Product_Id');

const EditDiscountEventModal = ({ eventId, onClose, onSaved }) => {
  const [eventDetail, setEventDetail] = useState(null);
  const [selectedProductIds, setSelectedProductIds] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let ignore = false;

    const loadEvent = async () => {
      setLoading(true);
      try {
        const data = await getDiscountEventById(eventId);
        if (!ignore) {
          setEventDetail(normalizeEvent(data));
          setSelectedProductIds((valueOf(data, 'products', 'Products') || []).map(productIdOf).filter(Boolean));
        }
      } catch (loadError) {
        if (!ignore) setError(loadError.message);
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadEvent();

    return () => {
      ignore = true;
    };
  }, [eventId]);

  if (loading || error) {
    return (
      <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-sm">
        <div className="w-full max-w-md rounded-xl bg-white p-6 shadow-xl">
          <h2 className="text-xl font-black">Sửa chương trình</h2>
          <p className={`mt-3 text-sm font-semibold ${error ? 'text-red-600' : 'text-slate-500'}`}>
            {error || 'Đang tải dữ liệu chương trình...'}
          </p>
          {error && (
            <button type="button" onClick={onClose} className="mt-5 h-10 rounded-lg border border-slate-300 px-4 text-sm font-bold">
              Đóng
            </button>
          )}
        </div>
      </div>
    );
  }

  return (
    <DiscountEventFormModal
      title="Sửa chương trình"
      submitText="Lưu thay đổi"
      initialEvent={eventDetail}
      selectedProductIds={selectedProductIds}
      onClose={onClose}
      onSubmit={async (form) => {
        await updateDiscountEvent(eventId, form);
        onSaved();
      }}
    />
  );
};

export default EditDiscountEventModal;
