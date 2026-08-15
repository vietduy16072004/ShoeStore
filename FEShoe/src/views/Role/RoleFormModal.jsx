import { Search, ShieldCheck, X } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { getPermissions } from '../../api/roleApi';

const valueOf = (source, ...keys) =>
  keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const normalizePermission = (permission) => ({
  id: valueOf(permission, 'permission_Id', 'Permission_Id') || '',
  name: valueOf(permission, 'permission_Name', 'Permission_Name') || '',
});

const selectedPermissionIds = (role) => {
  const permissions = valueOf(role, 'permissions', 'Permissions') || [];
  return permissions
    .map((permission) => valueOf(permission, 'permission_Id', 'Permission_Id'))
    .filter(Boolean);
};

const RoleFormModal = ({ title, submitText, initialRole, onClose, onSubmit }) => {
  const [form, setForm] = useState({
    roleName: valueOf(initialRole, 'role_Name', 'Role_Name') || '',
    description: valueOf(initialRole, 'description', 'Description') || '',
    isActive: valueOf(initialRole, 'isActive', 'IsActive') ?? true,
    permissionIds: selectedPermissionIds(initialRole),
  });
  const [permissions, setPermissions] = useState([]);
  const [search, setSearch] = useState('');
  const [loadingPermissions, setLoadingPermissions] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    let ignore = false;

    const loadPermissions = async () => {
      try {
        const data = await getPermissions();
        if (!ignore) setPermissions((data || []).map(normalizePermission));
      } catch (loadError) {
        if (!ignore) setError(loadError.message);
      } finally {
        if (!ignore) setLoadingPermissions(false);
      }
    };

    loadPermissions();

    return () => {
      ignore = true;
    };
  }, []);

  const filteredPermissions = useMemo(() => {
    const keyword = search.trim().toLowerCase();
    if (!keyword) return permissions;

    return permissions.filter((permission) =>
      [permission.id, permission.name]
        .some((value) => String(value).toLowerCase().includes(keyword)),
    );
  }, [permissions, search]);

  const selectedSet = useMemo(() => new Set(form.permissionIds), [form.permissionIds]);
  const filteredIds = useMemo(() => filteredPermissions.map((permission) => permission.id), [filteredPermissions]);
  const allFilteredSelected = filteredIds.length > 0 && filteredIds.every((id) => selectedSet.has(id));

  const updateField = (field, value) => {
    setForm((current) => ({ ...current, [field]: value }));
  };

  const togglePermission = (permissionId) => {
    setForm((current) => {
      const next = new Set(current.permissionIds);
      if (next.has(permissionId)) next.delete(permissionId);
      else next.add(permissionId);
      return { ...current, permissionIds: Array.from(next) };
    });
  };

  const toggleFilteredPermissions = () => {
    setForm((current) => {
      const next = new Set(current.permissionIds);
      if (allFilteredSelected) filteredIds.forEach((id) => next.delete(id));
      else filteredIds.forEach((id) => next.add(id));
      return { ...current, permissionIds: Array.from(next) };
    });
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    const roleName = form.roleName.trim();

    if (!roleName) {
      setError('Vui lòng nhập tên vai trò.');
      return;
    }

    setSaving(true);
    setError('');

    try {
      await onSubmit({
        ...form,
        roleName,
        description: form.description.trim(),
      });
    } catch (submitError) {
      setError(submitError.message);
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-sm">
      <form onSubmit={handleSubmit} className="flex max-h-[92vh] w-full max-w-4xl flex-col overflow-hidden rounded-lg bg-white shadow-2xl">
        <div className="flex items-center justify-between border-b border-slate-200 px-6 py-4">
          <div>
            <p className="text-xs font-bold uppercase text-slate-500">Quản lý phân quyền</p>
            <h2 className="mt-1 text-2xl font-black text-slate-950">{title}</h2>
          </div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100" aria-label="Đóng cửa sổ">
            <X className="h-5 w-5" />
          </button>
        </div>

        <div className="overflow-y-auto p-6">
          {error && (
            <div className="mb-5 whitespace-pre-line rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold text-red-700" role="alert">
              {error}
            </div>
          )}

          <div className="grid gap-5 md:grid-cols-2">
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Tên vai trò</span>
              <input
                value={form.roleName}
                maxLength={100}
                onChange={(event) => updateField('roleName', event.target.value)}
                className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950"
                placeholder="Ví dụ: Nhân viên bán hàng"
                autoFocus
              />
            </label>

            <label className="flex h-11 items-center gap-3 self-end rounded-lg border border-slate-300 px-4">
              <input
                type="checkbox"
                checked={form.isActive}
                onChange={(event) => updateField('isActive', event.target.checked)}
                className="h-4 w-4 accent-slate-950"
              />
              <span className="text-sm font-bold text-slate-700">Vai trò đang hoạt động</span>
            </label>

            <label className="md:col-span-2">
              <span className="mb-1 block text-sm font-bold text-slate-700">Mô tả</span>
              <textarea
                value={form.description}
                onChange={(event) => updateField('description', event.target.value)}
                rows="3"
                className="w-full rounded-lg border border-slate-300 px-3 py-2 outline-none focus:border-slate-950"
                placeholder="Mô tả phạm vi công việc của vai trò"
              />
            </label>
          </div>

          <div className="mt-7 border-t border-slate-200 pt-6">
            <div className="mb-4 flex flex-col justify-between gap-3 lg:flex-row lg:items-end">
              <div>
                <div className="flex items-center gap-2">
                  <ShieldCheck className="h-5 w-5 text-indigo-600" />
                  <h3 className="text-lg font-black text-slate-950">Quyền truy cập</h3>
                </div>
                <p className="mt-1 text-sm font-medium text-slate-500">Đã chọn {selectedSet.size}/{permissions.length} quyền</p>
              </div>

              <div className="flex flex-col gap-2 sm:flex-row">
                <label className="flex h-10 items-center gap-2 rounded-lg border border-slate-300 px-3 text-sm font-bold text-slate-700">
                  <input
                    type="checkbox"
                    checked={allFilteredSelected}
                    disabled={!filteredIds.length || loadingPermissions}
                    onChange={toggleFilteredPermissions}
                    className="h-4 w-4 accent-slate-950"
                  />
                  Chọn tất cả kết quả
                </label>
                <label className="relative block sm:w-72">
                  <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
                  <input
                    value={search}
                    onChange={(event) => setSearch(event.target.value)}
                    className="h-10 w-full rounded-lg border border-slate-300 pl-10 pr-3 text-sm outline-none focus:border-slate-950"
                    placeholder="Tìm mã hoặc tên quyền"
                  />
                </label>
              </div>
            </div>

            <div className="grid max-h-72 gap-3 overflow-y-auto rounded-lg border border-slate-200 bg-slate-50 p-3 md:grid-cols-2">
              {loadingPermissions ? (
                <p className="col-span-full py-8 text-center text-sm font-bold text-slate-500">Đang tải danh sách quyền...</p>
              ) : filteredPermissions.length ? (
                filteredPermissions.map((permission) => {
                  const checked = selectedSet.has(permission.id);

                  return (
                    <label
                      key={permission.id}
                      className={`flex cursor-pointer gap-3 rounded-lg border p-3 transition ${
                        checked ? 'border-indigo-400 bg-indigo-50' : 'border-slate-200 bg-white hover:border-slate-400'
                      }`}
                    >
                      <input
                        type="checkbox"
                        checked={checked}
                        onChange={() => togglePermission(permission.id)}
                        className="mt-1 h-4 w-4 shrink-0 accent-indigo-600"
                      />
                      <span className="min-w-0">
                        <span className="block font-black text-slate-950">{permission.name}</span>
                        <span className="mt-0.5 block break-all text-xs font-bold text-indigo-700">{permission.id}</span>
                      </span>
                    </label>
                  );
                })
              ) : (
                <p className="col-span-full py-8 text-center text-sm font-bold text-slate-500">Không tìm thấy quyền phù hợp.</p>
              )}
            </div>
          </div>
        </div>

        <div className="flex justify-end gap-3 border-t border-slate-200 px-6 py-4">
          <button type="button" onClick={onClose} className="h-10 rounded-lg border border-slate-300 px-4 text-sm font-bold text-slate-700 hover:bg-slate-50">
            Hủy
          </button>
          <button type="submit" disabled={saving || loadingPermissions} className="h-10 rounded-lg bg-slate-950 px-5 text-sm font-bold text-white hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-60">
            {saving ? 'Đang lưu...' : submitText}
          </button>
        </div>
      </form>
    </div>
  );
};

export default RoleFormModal;
