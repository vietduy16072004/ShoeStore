import {
  ArrowLeft,
  CalendarDays,
  KeyRound,
  Mail,
  MapPin,
  Pencil,
  Phone,
  Save,
  ShieldCheck,
  UserRound,
  X,
} from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { Link, Navigate, useLocation } from 'react-router-dom';
import { getUserProfile, updateUserProfile } from '../../api/authApi';
import Toast from '../../components/toast/Toast';
import { getDefaultAdminPath, isCustomerRole } from '../../utils/adminPermissions';
import { getAuthUser, setAuthSession } from '../../utils/authStorage';
import UpdatePasswordModal from './_UpdatePasswordModal';

const valueOf = (source, ...keys) =>
  keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null) ?? '';

const toDateInputValue = (value) => {
  if (!value) return '';
  return String(value).slice(0, 10);
};

const normalizeProfile = (profile, authUser) => ({
  username: valueOf(profile, 'username', 'Username') || authUser?.username || '',
  fullname: valueOf(profile, 'fullname', 'Fullname') || authUser?.fullname || '',
  email: valueOf(profile, 'email', 'Email'),
  phone: valueOf(profile, 'phone', 'Phone'),
  address: valueOf(profile, 'address', 'Address'),
  dateOfBirth: toDateInputValue(valueOf(profile, 'dateOfBirth', 'DateOfBirth')),
  role: valueOf(profile, 'role', 'Role') || authUser?.role || '',
});

const isSafeReturnPath = (path) =>
  typeof path === 'string' && path.startsWith('/') && !path.startsWith('//') && path !== '/profile';

const ProfileField = ({ icon: Icon, label, name, value, editable, editing, type = 'text', onChange, className = '' }) => {
  const canEdit = editing && editable;

  return (
    <label className={`block ${className}`}>
      <span className="mb-1.5 flex items-center gap-2 text-xs font-black uppercase text-slate-500">
        <Icon className="h-4 w-4" />
        {label}
      </span>
      <input
        name={name}
        type={type}
        value={value}
        onChange={onChange}
        readOnly={!canEdit}
        className={`h-12 w-full rounded-lg border px-4 text-sm font-bold outline-none transition ${
          canEdit
            ? 'border-slate-400 bg-white text-slate-950 focus:border-slate-950 focus:ring-2 focus:ring-slate-200'
            : 'cursor-default border-slate-200 bg-slate-100 text-slate-600'
        }`}
      />
    </label>
  );
};

const ProfilePage = () => {
  const location = useLocation();
  const [authUser] = useState(() => getAuthUser());
  const [profile, setProfile] = useState(null);
  const [form, setForm] = useState(() => normalizeProfile(null, authUser));
  const [loading, setLoading] = useState(Boolean(authUser?.token));
  const [saving, setSaving] = useState(false);
  const [editing, setEditing] = useState(false);
  const [passwordModalOpen, setPasswordModalOpen] = useState(false);
  const [forcePasswordChange, setForcePasswordChange] = useState(Boolean(authUser?.mustChangePassword));
  const [toast, setToast] = useState({ message: '', type: 'error' });

  useEffect(() => {
    if (!authUser?.token) return;
    let ignore = false;

    getUserProfile(authUser.token)
      .then((data) => {
        if (ignore) return;
        const normalized = normalizeProfile(data, authUser);
        setProfile(normalized);
        setForm(normalized);
        setAuthSession(data);
        if (valueOf(data, 'mustChangePassword', 'MustChangePassword') === true) {
          setForcePasswordChange(true);
          setPasswordModalOpen(true);
          setToast({
            message: 'Bạn đang dùng mật khẩu tạm thời. Vui lòng đổi mật khẩu mới để tiếp tục sử dụng tài khoản.',
            type: 'error',
          });
        }
      })
      .catch((error) => {
        if (!ignore) {
          setToast({
            message: error.message || 'Không thể tải thông tin cá nhân. Vui lòng đăng nhập lại.',
            type: 'error',
          });
        }
      })
      .finally(() => {
        if (!ignore) setLoading(false);
      });

    return () => {
      ignore = true;
    };
  }, [authUser]);

  const fallbackPath = useMemo(
    () => {
      const role = form.role || authUser?.role;
      return isCustomerRole(role) ? '/' : getDefaultAdminPath({ ...authUser, role });
    },
    [authUser, form.role],
  );
  const returnTo = isSafeReturnPath(location.state?.returnTo) ? location.state.returnTo : fallbackPath;

  if (!authUser) return <Navigate to="/login" replace />;

  const handleChange = (event) => {
    setForm((current) => ({ ...current, [event.target.name]: event.target.value }));
  };

  const handleEdit = () => {
    setForm(profile || normalizeProfile(null, authUser));
    setEditing(true);
  };

  const handleCancel = () => {
    setForm(profile || normalizeProfile(null, authUser));
    setEditing(false);
  };

  const handleSave = async () => {
    const fullname = form.fullname.trim();
    const phone = form.phone.trim();
    const address = form.address.trim();

    if (!fullname) {
      setToast({ message: 'Vui lòng nhập họ tên.', type: 'error' });
      return;
    }

    if (fullname.length > 100) {
      setToast({ message: 'Họ tên không được vượt quá 100 ký tự.', type: 'error' });
      return;
    }

    if (phone && !/^(03|05|07|08|09)\d{8}$/.test(phone)) {
      setToast({ message: 'Số điện thoại phải là số hợp lệ tại Việt Nam.', type: 'error' });
      return;
    }

    if (address.length > 200) {
      setToast({ message: 'Địa chỉ không được vượt quá 200 ký tự.', type: 'error' });
      return;
    }

    setSaving(true);

    try {
      await updateUserProfile({
        email: form.email,
        fullname,
        phone,
        address,
        dateOfBirth: form.dateOfBirth,
      });

      const updatedProfile = { ...form, fullname, phone, address };
      setProfile(updatedProfile);
      setForm(updatedProfile);
      setAuthSession({ Fullname: fullname });
      setEditing(false);
      setToast({ message: 'Cập nhật hồ sơ thành công.', type: 'success' });
    } catch (error) {
      setToast({ message: error.message || 'Không thể cập nhật hồ sơ.', type: 'error' });
    } finally {
      setSaving(false);
    }
  };

  return (
    <main className="min-h-screen bg-slate-100 px-4 py-8 text-slate-950 sm:px-6">
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <section className="mx-auto max-w-5xl">
        <Link
          to={returnTo}
          className="mb-5 inline-flex h-10 items-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-black text-slate-700 transition hover:border-slate-950"
        >
          <ArrowLeft className="h-4 w-4" />
          Quay lại
        </Link>

        <div className="overflow-hidden rounded-lg border border-slate-200 bg-white shadow-sm">
          <header className="border-b border-slate-200 bg-slate-950 px-6 py-7 text-white sm:px-8">
            <div className="flex flex-col gap-5 sm:flex-row sm:items-center">
              <span className="flex h-20 w-20 shrink-0 items-center justify-center rounded-lg bg-white text-slate-950">
                <UserRound className="h-9 w-9" />
              </span>
              <div className="min-w-0">
                <p className="text-xs font-black uppercase text-slate-400">Hồ sơ tài khoản</p>
                <h1 className="mt-1 truncate text-3xl font-black">{form.fullname || form.username}</h1>
                <p className="mt-1 text-sm font-semibold text-slate-300">@{form.username}</p>
              </div>
              <span className="inline-flex w-fit items-center gap-2 rounded-lg bg-white/10 px-3 py-2 text-sm font-black sm:ml-auto">
                <ShieldCheck className="h-4 w-4" />
                {form.role}
              </span>
            </div>
          </header>

          {loading ? (
            <div className="grid gap-5 p-6 sm:grid-cols-2 sm:p-8">
              {Array.from({ length: 7 }).map((_, index) => (
                <div key={index} className="h-16 animate-pulse rounded-lg bg-slate-100" />
              ))}
            </div>
          ) : (
            <div className="p-6 sm:p-8">
              <div className="mb-6">
                <p className="text-sm font-black uppercase text-slate-500">Thông tin cá nhân</p>
                <p className="mt-1 text-sm text-slate-600">
                  {editing ? 'Cập nhật các trường được phép chỉnh sửa và nhấn Lưu thay đổi.' : 'Thông tin đang được lưu trên tài khoản của bạn.'}
                </p>
              </div>

              <div className="grid gap-5 sm:grid-cols-2">
                <ProfileField icon={UserRound} label="Họ tên" name="fullname" value={form.fullname} editable editing={editing} onChange={handleChange} />
                <ProfileField icon={UserRound} label="Tên đăng nhập" name="username" value={form.username} editing={editing} onChange={handleChange} />
                <ProfileField icon={Mail} label="Email" name="email" value={form.email} editing={editing} onChange={handleChange} />
                <ProfileField icon={Phone} label="Số điện thoại" name="phone" value={form.phone} editable editing={editing} onChange={handleChange} />
                <ProfileField icon={CalendarDays} label="Ngày sinh" name="dateOfBirth" value={form.dateOfBirth} editable editing={editing} type="date" onChange={handleChange} />
                <ProfileField icon={ShieldCheck} label="Vai trò" name="role" value={form.role} editing={editing} onChange={handleChange} />
                <ProfileField icon={MapPin} label="Địa chỉ" name="address" value={form.address} editable editing={editing} onChange={handleChange} className="sm:col-span-2" />
              </div>

              <div className="mt-8 flex flex-col-reverse gap-3 border-t border-slate-200 pt-6 sm:flex-row sm:justify-end">
                {editing ? (
                  <>
                    <button
                      type="button"
                      onClick={handleCancel}
                      disabled={saving}
                      className="inline-flex h-11 items-center justify-center gap-2 rounded-lg border border-slate-300 px-5 text-sm font-black text-slate-700 transition hover:border-slate-950 disabled:opacity-50"
                    >
                      <X className="h-4 w-4" />
                      Hủy
                    </button>
                    <button
                      type="button"
                      onClick={handleSave}
                      disabled={saving}
                      className="inline-flex h-11 items-center justify-center gap-2 rounded-lg bg-slate-950 px-5 text-sm font-black text-white transition hover:bg-slate-800 disabled:opacity-60"
                    >
                      <Save className="h-4 w-4" />
                      {saving ? 'Đang lưu...' : 'Lưu thay đổi'}
                    </button>
                  </>
                ) : (
                  <>
                    <button
                      type="button"
                      onClick={() => setPasswordModalOpen(true)}
                      className="inline-flex h-11 items-center justify-center gap-2 rounded-lg border border-slate-300 px-5 text-sm font-black text-slate-700 transition hover:border-slate-950"
                    >
                      <KeyRound className="h-4 w-4" />
                      Đổi mật khẩu
                    </button>
                    <button
                      type="button"
                      onClick={handleEdit}
                      className="inline-flex h-11 items-center justify-center gap-2 rounded-lg bg-slate-950 px-5 text-sm font-black text-white transition hover:bg-slate-800"
                    >
                      <Pencil className="h-4 w-4" />
                      Chỉnh sửa
                    </button>
                  </>
                )}
              </div>
            </div>
          )}
        </div>
      </section>

      {passwordModalOpen && (
        <UpdatePasswordModal
          onClose={() => {
            if (!forcePasswordChange) setPasswordModalOpen(false);
          }}
          onSuccess={(message) => {
            setForcePasswordChange(false);
            setPasswordModalOpen(false);
            setAuthSession({ MustChangePassword: false });
            setToast({ message, type: 'success' });
          }}
          onError={(message) => setToast({ message, type: 'error' })}
        />
      )}
    </main>
  );
};

export default ProfilePage;
