import { Edit, Plus, Search, ShieldCheck, Trash2 } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { deleteRole, getRoles } from '../../api/roleApi';
import Toast from '../../components/toast/Toast';
import CreateRoleModal from './_CreateRoleModal';
import EditRoleModal from './_EditRoleModal';

const valueOf = (source, ...keys) =>
  keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const normalizePermission = (permission) => ({
  id: valueOf(permission, 'permission_Id', 'Permission_Id') || '',
  name: valueOf(permission, 'permission_Name', 'Permission_Name') || '',
});

const normalizeRole = (role) => ({
  id: Number(valueOf(role, 'role_Id', 'Role_Id')),
  name: valueOf(role, 'role_Name', 'Role_Name') || '',
  description: valueOf(role, 'description', 'Description') || '',
  isActive: valueOf(role, 'isActive', 'IsActive') ?? false,
  permissions: (valueOf(role, 'permissions', 'Permissions') || []).map(normalizePermission),
});

const isSystemRole = (roleId) => roleId === 1 || roleId === 2;

const RolePage = () => {
  const [roles, setRoles] = useState([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [toast, setToast] = useState({ message: '', type: 'error' });
  const [createOpen, setCreateOpen] = useState(false);
  const [editingRoleId, setEditingRoleId] = useState(null);

  const loadRoles = async ({ showLoading = true } = {}) => {
    try {
      if (showLoading) setLoading(true);
      const data = await getRoles();
      setRoles((data || []).map(normalizeRole));
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let ignore = false;

    const loadInitialRoles = async () => {
      try {
        const data = await getRoles();
        if (!ignore) setRoles((data || []).map(normalizeRole));
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadInitialRoles();

    return () => {
      ignore = true;
    };
  }, []);

  const filteredRoles = useMemo(() => {
    const keyword = search.trim().toLowerCase();
    if (!keyword) return roles;

    return roles.filter((role) =>
      [role.name, role.description, ...role.permissions.flatMap((permission) => [permission.id, permission.name])]
        .some((value) => String(value).toLowerCase().includes(keyword)),
    );
  }, [roles, search]);

  const activeCount = useMemo(() => roles.filter((role) => role.isActive).length, [roles]);

  const closeAndReload = async (message) => {
    setCreateOpen(false);
    setEditingRoleId(null);
    if (message) setToast({ message, type: 'success' });
    await loadRoles({ showLoading: false });
  };

  const handleDelete = async (role) => {
    if (isSystemRole(role.id)) return;
    if (!window.confirm(`Xóa vai trò "${role.name}"?`)) return;

    try {
      await deleteRole(role.id);
      setToast({ message: 'Đã xóa vai trò.', type: 'success' });
      loadRoles({ showLoading: false });
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    }
  };

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="mb-6 flex flex-col justify-between gap-4 lg:flex-row lg:items-center">
        <div>
          <p className="text-sm font-semibold uppercase text-slate-500">Quản trị hệ thống</p>
          <h1 className="mt-1 text-3xl font-black text-slate-950">Quản lý phân quyền</h1>
        </div>
        <button
          type="button"
          onClick={() => setCreateOpen(true)}
          className="inline-flex h-11 items-center justify-center gap-2 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white hover:bg-slate-800"
        >
          <Plus className="h-4 w-4" />
          Thêm vai trò
        </button>
      </div>

      <div className="mb-5 grid gap-4 sm:grid-cols-2">
        <div className="rounded-lg border border-slate-200 bg-white p-4">
          <p className="text-sm font-bold text-slate-500">Tổng vai trò</p>
          <p className="mt-1 text-2xl font-black text-slate-950">{roles.length}</p>
        </div>
        <div className="rounded-lg border border-slate-200 bg-white p-4">
          <p className="text-sm font-bold text-slate-500">Đang hoạt động</p>
          <p className="mt-1 text-2xl font-black text-emerald-700">{activeCount}</p>
        </div>
      </div>

      <div className="mb-5 rounded-lg border border-slate-200 bg-white p-4">
        <label className="relative block max-w-2xl">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
          <input
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            className="h-11 w-full rounded-lg border border-slate-300 pl-10 pr-3 outline-none focus:border-slate-950"
            placeholder="Tìm vai trò hoặc quyền truy cập"
          />
        </label>
      </div>

      <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white shadow-sm">
        <table className="w-full min-w-[980px] table-fixed text-left text-sm">
          <colgroup>
            <col className="w-[8%]" />
            <col className="w-[20%]" />
            <col className="w-[25%]" />
            <col className="w-[28%]" />
            <col className="w-[10%]" />
            <col className="w-[9%]" />
          </colgroup>
          <thead className="bg-slate-100 text-xs font-bold uppercase text-slate-600">
            <tr>
              <th className="px-4 py-3">ID</th>
              <th className="px-4 py-3">Vai trò</th>
              <th className="px-4 py-3">Mô tả</th>
              <th className="px-4 py-3">Quyền truy cập</th>
              <th className="px-4 py-3">Trạng thái</th>
              <th className="px-4 py-3 text-right">Thao tác</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-200">
            {loading ? (
              <tr>
                <td colSpan="6" className="px-4 py-10 text-center font-semibold text-slate-500">Đang tải danh sách vai trò...</td>
              </tr>
            ) : filteredRoles.length ? (
              filteredRoles.map((role) => (
                <tr key={role.id} className="align-middle">
                  <td className="px-4 py-4 font-bold text-slate-500">#{role.id}</td>
                  <td className="px-4 py-4">
                    <div className="flex items-center gap-3">
                      <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg bg-indigo-50 text-indigo-700">
                        <ShieldCheck className="h-4 w-4" />
                      </span>
                      <span className="min-w-0">
                        <span className="block truncate font-black text-slate-950">{role.name}</span>
                        {isSystemRole(role.id) && <span className="text-xs font-semibold text-slate-500">Vai trò hệ thống</span>}
                      </span>
                    </div>
                  </td>
                  <td className="px-4 py-4 text-slate-600">
                    <p className="line-clamp-2 leading-5">{role.description || 'Chưa có mô tả'}</p>
                  </td>
                  <td className="px-4 py-4">
                    {role.permissions.length ? (
                      <div className="flex flex-wrap gap-1.5">
                        {role.permissions.slice(0, 3).map((permission) => (
                          <span key={permission.id} title={permission.id} className="max-w-[160px] truncate rounded-md bg-slate-100 px-2 py-1 text-xs font-bold text-slate-700">
                            {permission.name}
                          </span>
                        ))}
                        {role.permissions.length > 3 && (
                          <span className="rounded-md bg-indigo-50 px-2 py-1 text-xs font-bold text-indigo-700">+{role.permissions.length - 3}</span>
                        )}
                      </div>
                    ) : (
                      <span className="text-sm font-medium text-slate-400">Chưa cấp quyền</span>
                    )}
                  </td>
                  <td className="px-4 py-4">
                    <span className={`inline-flex whitespace-nowrap rounded-full border px-2.5 py-1 text-xs font-bold ${
                      role.isActive
                        ? 'border-emerald-200 bg-emerald-50 text-emerald-700'
                        : 'border-slate-200 bg-slate-100 text-slate-600'
                    }`}>
                      {role.isActive ? 'Hoạt động' : 'Đã tắt'}
                    </span>
                  </td>
                  <td className="px-4 py-4">
                    {!isSystemRole(role.id) && (
                      <div className="flex justify-end gap-2">
                        <button
                          type="button"
                          title="Sửa vai trò"
                          onClick={() => setEditingRoleId(role.id)}
                          className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950"
                        >
                          <Edit className="h-4 w-4" />
                        </button>
                        <button
                          type="button"
                          title="Xóa vai trò"
                          onClick={() => handleDelete(role)}
                          className="rounded-lg border border-red-200 p-2 text-red-700 hover:bg-red-50"
                        >
                          <Trash2 className="h-4 w-4" />
                        </button>
                      </div>
                    )}
                  </td>
                </tr>
              ))
            ) : (
              <tr>
                <td colSpan="6" className="px-4 py-10 text-center font-semibold text-slate-500">Không tìm thấy vai trò.</td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      <p className="mt-5 text-sm font-medium text-slate-600">Hiển thị {filteredRoles.length}/{roles.length} vai trò</p>

      {createOpen && <CreateRoleModal onClose={() => setCreateOpen(false)} onSaved={closeAndReload} />}
      {editingRoleId !== null && (
        <EditRoleModal roleId={editingRoleId} onClose={() => setEditingRoleId(null)} onSaved={closeAndReload} />
      )}
    </section>
  );
};

export default RolePage;
