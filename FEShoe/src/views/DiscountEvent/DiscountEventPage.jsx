import { Edit, Eye, Plus, Search, Trash2 } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { deleteDiscountEvent, getDiscountEvents } from '../../api/discountEventApi';
import Toast from '../../components/toast/Toast';
import CreateDiscountEventModal from './_CreateDiscountEventModal';
import EditDiscountEventModal from './_EditDiscountEventModal';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const formatDate = (value) => {
  if (!value) return '-';
  return new Intl.DateTimeFormat('vi-VN', {
    dateStyle: 'short',
    timeStyle: 'short',
  }).format(new Date(value));
};

const normalizeEvent = (event) => ({
  id: valueOf(event, 'event_Id', 'Event_Id', 'id', 'Id'),
  eventName: valueOf(event, 'eventName', 'EventName'),
  description: valueOf(event, 'description', 'Description'),
  discountDisplay: valueOf(event, 'discountDisplay', 'DiscountDisplay'),
  startDate: valueOf(event, 'startDate', 'StartDate'),
  endDate: valueOf(event, 'endDate', 'EndDate'),
  isActive: valueOf(event, 'isActive', 'IsActive'),
  productCount: valueOf(event, 'productCount', 'ProductCount') || 0,
  statusLabel: valueOf(event, 'statusLabel', 'StatusLabel') || '',
});

const statusClassName = (statusLabel) => {
  if (statusLabel === 'Đang diễn ra') return 'bg-emerald-50 text-emerald-700 border-emerald-200';
  if (statusLabel === 'Sắp diễn ra') return 'bg-indigo-50 text-indigo-700 border-indigo-200';
  if (statusLabel === 'Đã tắt') return 'bg-slate-100 text-slate-600 border-slate-200';
  return 'bg-red-50 text-red-700 border-red-200';
};

const DiscountEventPage = () => {
  const navigate = useNavigate();
  const [events, setEvents] = useState([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [toast, setToast] = useState({ message: '', type: 'error' });
  const [createOpen, setCreateOpen] = useState(false);
  const [editingEventId, setEditingEventId] = useState(null);

  const loadEvents = async ({ showLoading = true } = {}) => {
    try {
      if (showLoading) setLoading(true);
      const data = await getDiscountEvents();
      setEvents((data || []).map(normalizeEvent));
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadEvents();
  }, []);

  const filteredEvents = useMemo(() => {
    const keyword = search.trim().toLowerCase();
    if (!keyword) return events;
    return events.filter((event) => [event.eventName, event.description, event.statusLabel].some((value) => String(value || '').toLowerCase().includes(keyword)));
  }, [events, search]);

  const closeAndReload = () => {
    setCreateOpen(false);
    setEditingEventId(null);
    loadEvents({ showLoading: false });
  };

  const handleDelete = async (event) => {
    if (!window.confirm(`Xóa chương trình "${event.eventName}"?`)) return;

    try {
      await deleteDiscountEvent(event.id);
      setToast({ message: 'Đã xóa chương trình giảm giá.', type: 'success' });
      loadEvents({ showLoading: false });
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    }
  };

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="mb-6 flex flex-col justify-between gap-4 lg:flex-row lg:items-center">
        <div>
          <p className="text-sm font-semibold uppercase tracking-wide text-slate-500">Quản trị</p>
          <h1 className="mt-1 text-3xl font-black">Chương trình giảm giá</h1>
        </div>
        <button onClick={() => setCreateOpen(true)} className="inline-flex h-11 items-center gap-2 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white hover:bg-slate-800">
          <Plus className="h-4 w-4" />
          Thêm chương trình
        </button>
      </div>

      <div className="mb-5 rounded-lg border border-slate-200 bg-white p-4">
        <label className="relative block max-w-xl">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
          <input value={search} onChange={(event) => setSearch(event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 pl-10 pr-3 outline-none focus:border-slate-950" placeholder="Tìm chương trình giảm giá" />
        </label>
      </div>

      <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white shadow-sm">
        <table className="w-full table-fixed text-left text-sm">
          <colgroup>
            <col className="w-[33%]" />
            <col className="w-[9%]" />
            <col className="w-[17%]" />
            <col className="w-[9%]" />
            <col className="w-[16%]" />
            <col className="w-[16%]" />
          </colgroup>
          <thead className="bg-slate-100 text-xs font-bold uppercase tracking-wide text-slate-600">
            <tr>
              <th className="px-4 py-3">Chương trình</th>
              <th className="px-4 py-3 text-center">Giảm giá</th>
              <th className="px-4 py-3">Thời gian</th>
              <th className="px-4 py-3 text-center">Sản phẩm</th>
              <th className="px-4 py-3">Trạng thái</th>
              <th className="px-4 py-3 text-right">Thao tác</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-200">
            {loading ? (
              <tr>
                <td colSpan="6" className="px-4 py-8 text-center font-semibold text-slate-500">Đang tải chương trình...</td>
              </tr>
            ) : filteredEvents.length ? (
              filteredEvents.map((event) => (
                <tr key={event.id} className="align-middle">
                  <td className="px-4 py-3">
                    <p className="truncate font-black text-slate-950">{event.eventName}</p>
                    <p className="mt-1 line-clamp-1 text-xs text-slate-500">{event.description || 'Không có mô tả'}</p>
                  </td>
                  <td className="px-4 py-3 text-center font-black text-indigo-700">{event.discountDisplay}</td>
                  <td className="px-4 py-3">
                    <p className="whitespace-nowrap font-semibold text-slate-800">{formatDate(event.startDate)}</p>
                    <p className="whitespace-nowrap text-xs text-slate-500">đến {formatDate(event.endDate)}</p>
                  </td>
                  <td className="px-4 py-3 text-center font-bold">{event.productCount}</td>
                  <td className="px-4 py-3">
                    <span className={`inline-flex whitespace-nowrap rounded-full border px-3 py-1 text-xs font-bold ${statusClassName(event.statusLabel)}`}>{event.statusLabel}</span>
                  </td>
                  <td className="px-3 py-3">
                    <div className="flex justify-center gap-2">
                      <button title="Xem chi tiết" onClick={() => navigate(`/admin/discount-events/${event.id}`)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950">
                        <Eye className="h-4 w-4" />
                      </button>
                      <button title="Sửa" onClick={() => setEditingEventId(event.id)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950">
                        <Edit className="h-4 w-4" />
                      </button>
                      <button title="Xóa" onClick={() => handleDelete(event)} className="rounded-lg border border-red-200 p-2 text-red-700 hover:bg-red-50">
                        <Trash2 className="h-4 w-4" />
                      </button>
                    </div>
                  </td>
                </tr>
              ))
            ) : (
              <tr>
                <td colSpan="6" className="px-4 py-8 text-center font-semibold text-slate-500">Không có chương trình giảm giá.</td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      {createOpen && <CreateDiscountEventModal onClose={() => setCreateOpen(false)} onSaved={closeAndReload} />}
      {editingEventId && <EditDiscountEventModal eventId={editingEventId} onClose={() => setEditingEventId(null)} onSaved={closeAndReload} />}
    </section>
  );
};

export default DiscountEventPage;
