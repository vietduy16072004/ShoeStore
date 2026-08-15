import { Edit, Plus, Search, Trash2 } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import Toast from '../toast/Toast';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const AdminDataPage = ({
  title,
  subtitle,
  searchPlaceholder,
  nameHeader,
  emptyText,
  loadItems,
  deleteItem,
  getId,
  getName,
  getProductCount,
  showProductCount = true,
  CreateModal,
  EditModal,
}) => {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [toast, setToast] = useState({ message: '', type: 'error' });
  const [createOpen, setCreateOpen] = useState(false);
  const [editingItem, setEditingItem] = useState(null);

  const loadData = async ({ showLoading = true } = {}) => {
    try {
      if (showLoading) setLoading(true);
      const data = await loadItems();
      setItems(data || []);
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let ignore = false;

    const loadInitialData = async () => {
      try {
        const data = await loadItems();
        if (!ignore) setItems(data || []);
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadInitialData();

    return () => {
      ignore = true;
    };
  }, [loadItems]);

  const filteredItems = useMemo(() => {
    const keyword = search.trim().toLowerCase();
    if (!keyword) return items;
    return items.filter((item) => String(getName(item)).toLowerCase().includes(keyword));
  }, [getName, items, search]);

  const handleDelete = async (item) => {
    const name = getName(item);
    if (!window.confirm(`Xóa "${name}"?`)) return;

    try {
      await deleteItem(getId(item));
      setToast({ message: 'Đã xóa dữ liệu.', type: 'success' });
      loadData();
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    }
  };

  const closeAndReload = () => {
    setCreateOpen(false);
    setEditingItem(null);
    loadData();
  };

  const columnCount = showProductCount ? 4 : 3;

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="mb-6 flex flex-col justify-between gap-4 lg:flex-row lg:items-center">
        <div>
          <p className="text-sm font-semibold uppercase tracking-wide text-slate-500">{subtitle}</p>
          <h1 className="mt-1 text-3xl font-black">{title}</h1>
        </div>
        <button
          onClick={() => setCreateOpen(true)}
          className="inline-flex h-11 items-center gap-2 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white hover:bg-slate-800"
        >
          <Plus className="h-4 w-4" />
          Thêm mới
        </button>
      </div>

      <div className="mb-5 rounded-lg border border-slate-200 bg-white p-4">
        <label className="relative block max-w-xl">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
          <input
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            className="h-11 w-full rounded-lg border border-slate-300 pl-10 pr-3 outline-none focus:border-slate-950"
            placeholder={searchPlaceholder}
          />
        </label>
      </div>

      <div className="overflow-hidden rounded-lg border border-slate-200 bg-white shadow-sm">
        <table className="w-full min-w-[640px] text-left text-sm">
          <thead className="bg-slate-100 text-xs font-bold uppercase tracking-wide text-slate-600">
            <tr>
              <th className="px-4 py-3">ID</th>
              <th className="px-4 py-3">{nameHeader}</th>
              {showProductCount && <th className="px-4 py-3">Số sản phẩm</th>}
              <th className="px-4 py-3 text-right">Thao tác</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-200">
            {loading ? (
              <tr>
                <td colSpan={columnCount} className="px-4 py-8 text-center font-semibold text-slate-500">
                  Đang tải dữ liệu...
                </td>
              </tr>
            ) : filteredItems.length ? (
              filteredItems.map((item) => (
                <tr key={getId(item)}>
                  <td className="px-4 py-3 font-bold text-slate-500">{getId(item)}</td>
                  <td className="px-4 py-3 font-bold text-slate-950">{getName(item)}</td>
                  {showProductCount && <td className="px-4 py-3">{getProductCount ? getProductCount(item) : valueOf(item, 'productCount', 'ProductCount') || '-'}</td>}
                  <td className="px-4 py-3">
                    <div className="flex justify-end gap-2">
                      <button
                        title="Sửa"
                        onClick={() => setEditingItem(item)}
                        className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950"
                      >
                        <Edit className="h-4 w-4" />
                      </button>
                      <button
                        title="Xóa"
                        onClick={() => handleDelete(item)}
                        className="rounded-lg border border-red-200 p-2 text-red-700 hover:bg-red-50"
                      >
                        <Trash2 className="h-4 w-4" />
                      </button>
                    </div>
                  </td>
                </tr>
              ))
            ) : (
              <tr>
                <td colSpan={columnCount} className="px-4 py-8 text-center font-semibold text-slate-500">
                  {emptyText}
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      {createOpen && <CreateModal onClose={() => setCreateOpen(false)} onSaved={closeAndReload} />}
      {editingItem && <EditModal item={editingItem} onClose={() => setEditingItem(null)} onSaved={closeAndReload} />}
    </section>
  );
};

export default AdminDataPage;
