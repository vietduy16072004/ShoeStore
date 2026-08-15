import { Eye, EyeOff, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { getRoleOptions } from '../../api/roleApi';

const valueOf = (source, ...keys) =>
  keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const normalizeRole = (role) => ({
  id: Number(valueOf(role, 'role_Id', 'Role_Id')),
  name: valueOf(role, 'role_Name', 'Role_Name') || '',
  isActive: valueOf(role, 'isActive', 'IsActive') ?? false,
});

const toDateInputValue = (value) => {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  return date.toISOString().slice(0, 10);
};

const UserFormModal = ({ title, submitText, initialUser, mode = 'create', onClose, onSubmit }) => {
  const [form, setForm] = useState({
    username: initialUser?.username || '',
    password: '',
    fullname: initialUser?.fullname || '',
    email: initialUser?.email || '',
    phone: initialUser?.phone || '',
    dateOfBirth: toDateInputValue(initialUser?.dateOfBirth),
    address: initialUser?.address || '',
    roleId: initialUser?.roleId ? String(initialUser.roleId) : '',
  });
  const [roles, setRoles] = useState([]);
  const [loadingRoles, setLoadingRoles] = useState(true);
  const [roleError, setRoleError] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    let ignore = false;

    const loadRoles = async () => {
      try {
        const data = await getRoleOptions();
        if (ignore) return;

        const normalizedRoles = (data || [])
          .map(normalizeRole)
          .filter((role) => role.id !== 2 && role.name.trim().toLowerCase() !== 'admin');
        setRoles(normalizedRoles);
        setForm((current) => {
          if (current.roleId) return current;

          const defaultRole = normalizedRoles.find(
            (role) => role.isActive && role.name.toLowerCase() === 'customer',
          ) || normalizedRoles.find((role) => role.isActive);

          return { ...current, roleId: defaultRole ? String(defaultRole.id) : '' };
        });
      } catch (loadError) {
        if (!ignore) setRoleError(loadError.message);
      } finally {
        if (!ignore) setLoadingRoles(false);
      }
    };

    loadRoles();

    return () => {
      ignore = true;
    };
  }, []);

  const updateField = (field, value) => {
    setForm((current) => ({ ...current, [field]: value }));
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    const selectedRole = roles.find((role) => String(role.id) === String(form.roleId));

    if (!selectedRole || !selectedRole.isActive) {
      setError('Vui lòng chọn một vai trò đang hoạt động.');
      return;
    }

    setSaving(true);
    setError('');

    try {
      await onSubmit(form);
    } catch (submitError) {
      setError(submitError.message);
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
      <form onSubmit={handleSubmit} className="max-h-[90vh] w-full max-w-2xl overflow-y-auto rounded-xl bg-white p-6 shadow-xl">
        <div className="mb-5 flex items-center justify-between">
          <div>
            <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Quản lý User</p>
            <h2 className="text-xl font-black text-slate-950">{title}</h2>
          </div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100">
            <X className="h-5 w-5" />
          </button>
        </div>

        {error && <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold whitespace-pre-line text-red-700">{error}</div>}

        <div className="grid gap-4 sm:grid-cols-2">
          <label>
            <span className="mb-1 block text-sm font-bold text-slate-700">Tên đăng nhập</span>
            <input
              value={form.username}
              disabled={mode === 'edit'}
              onChange={(event) => updateField('username', event.target.value)}
              className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none transition focus:border-slate-950 disabled:bg-slate-100 disabled:text-slate-500"
            />
          </label>

          {mode === 'create' && (
            <label>
              <span className="mb-1 block text-sm font-bold text-slate-700">Mật khẩu</span>
              <div className="relative">
                <input
                  type={showPassword ? 'text' : 'password'}
                  value={form.password}
                  onChange={(event) => updateField('password', event.target.value)}
                  className="h-11 w-full rounded-lg border border-slate-300 px-3 pr-10 outline-none transition focus:border-slate-950"
                />
                <button type="button" onClick={() => setShowPassword((current) => !current)} className="absolute inset-y-0 right-0 flex items-center px-3 text-slate-500 hover:text-slate-950">
                  {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                </button>
              </div>
            </label>
          )}

          <label className={mode === 'edit' ? 'sm:col-span-2' : ''}>
            <span className="mb-1 block text-sm font-bold text-slate-700">Họ tên</span>
            <input value={form.fullname} onChange={(event) => updateField('fullname', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none transition focus:border-slate-950" />
          </label>

          <label>
            <span className="mb-1 block text-sm font-bold text-slate-700">Email</span>
            <input value={form.email} onChange={(event) => updateField('email', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none transition focus:border-slate-950" />
          </label>

          <label>
            <span className="mb-1 block text-sm font-bold text-slate-700">Số điện thoại</span>
            <input value={form.phone} onChange={(event) => updateField('phone', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none transition focus:border-slate-950" />
          </label>

          <label>
            <span className="mb-1 block text-sm font-bold text-slate-700">Ngày sinh</span>
            <input type="date" value={form.dateOfBirth} onChange={(event) => updateField('dateOfBirth', event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none transition focus:border-slate-950" />
          </label>

          <label>
            <span className="mb-1 block text-sm font-bold text-slate-700">Vai trò</span>
            <select
              value={form.roleId}
              disabled={loadingRoles}
              onChange={(event) => updateField('roleId', event.target.value)}
              className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none transition focus:border-slate-950 disabled:bg-slate-100"
            >
              <option value="">{loadingRoles ? 'Đang tải vai trò...' : 'Chọn vai trò'}</option>
              {roles.map((role) => (
                <option key={role.id} value={role.id} disabled={!role.isActive}>
                  {role.name}{role.isActive ? '' : ' (Đã tắt)'}
                </option>
              ))}
            </select>
            {roleError && <span className="mt-1 block text-xs font-semibold text-red-600">{roleError}</span>}
          </label>

          <label className="sm:col-span-2">
            <span className="mb-1 block text-sm font-bold text-slate-700">Địa chỉ</span>
            <textarea value={form.address} onChange={(event) => updateField('address', event.target.value)} rows="3" className="w-full rounded-lg border border-slate-300 px-3 py-2 outline-none transition focus:border-slate-950" />
          </label>
        </div>

        <div className="mt-6 flex justify-end gap-3">
          <button type="button" onClick={onClose} className="h-10 rounded-lg border border-slate-300 px-4 text-sm font-bold text-slate-700">
            Hủy
          </button>
          <button type="submit" disabled={saving || loadingRoles || Boolean(roleError)} className="h-10 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white disabled:opacity-60">
            {saving ? 'Đang lưu...' : submitText}
          </button>
        </div>
      </form>
    </div>
  );
};

export default UserFormModal;
