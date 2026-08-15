import { CalendarDays, Mail, MapPin, Phone, ShieldCheck, UserRound, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { getUserById } from '../../api/userApi';
import Toast from '../../components/toast/Toast';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const normalizeUser = (user) => ({
  id: valueOf(user, 'user_Id', 'User_Id'),
  username: valueOf(user, 'username', 'Username') || '',
  fullname: valueOf(user, 'fullname', 'Fullname') || '',
  email: valueOf(user, 'email', 'Email') || '',
  phone: valueOf(user, 'phone', 'Phone') || '',
  dateOfBirth: valueOf(user, 'dateOfBirth', 'DateOfBirth'),
  address: valueOf(user, 'address', 'Address') || '',
  isActive: valueOf(user, 'isActive', 'IsActive') ?? true,
  role: valueOf(user, 'role', 'Role') || 'Chưa phân quyền',
});

const formatDate = (value) => {
  if (!value) return '-';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '-';
  return new Intl.DateTimeFormat('vi-VN').format(date);
};

const UserDetailModal = ({ userId, onClose }) => {
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  useEffect(() => {
    let ignore = false;

    const loadUser = async () => {
      setLoading(true);
      setUser(null);

      try {
        const data = await getUserById(userId);
        if (!ignore) setUser(normalizeUser(data));
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    if (userId) loadUser();
    return () => {
      ignore = true;
    };
  }, [userId]);

  if (!userId) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-sm">
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="flex max-h-[90vh] w-full max-w-3xl flex-col overflow-hidden rounded-xl bg-white shadow-2xl">
        <div className="flex items-center justify-between border-b border-slate-200 px-6 py-4">
          <div>
            <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Quản lý người dùng</p>
            <h2 className="text-2xl font-black text-slate-950">Chi tiết tài khoản</h2>
          </div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 transition hover:bg-slate-100" title="Đóng">
            <X className="h-5 w-5" />
          </button>
        </div>

        <div className="overflow-y-auto p-6">
          {loading ? (
            <div className="h-80 animate-pulse rounded-lg bg-slate-100" />
          ) : user ? (
            <div className="space-y-5">
              <div className="flex flex-col gap-4 rounded-lg border border-slate-200 bg-slate-50 p-5 sm:flex-row sm:items-center">
                <div className="flex h-16 w-16 shrink-0 items-center justify-center rounded-lg bg-slate-950 text-white">
                  <UserRound className="h-8 w-8" />
                </div>
                <div className="min-w-0 flex-1">
                  <h3 className="truncate text-2xl font-black text-slate-950">{user.fullname || user.username}</h3>
                  <p className="mt-1 truncate text-sm font-semibold text-slate-500">@{user.username}</p>
                </div>
                <span className="inline-flex w-fit items-center gap-2 whitespace-nowrap rounded-full border border-indigo-200 bg-indigo-50 px-3 py-1.5 text-sm font-bold text-indigo-700">
                  <ShieldCheck className="h-4 w-4" />
                  {user.role}
                </span>
                <span
                  className={`inline-flex w-fit whitespace-nowrap rounded-full border px-3 py-1.5 text-sm font-bold ${
                    user.isActive
                      ? 'border-emerald-200 bg-emerald-50 text-emerald-700'
                      : 'border-slate-300 bg-slate-100 text-slate-600'
                  }`}
                >
                  {user.isActive ? 'Đang hoạt động' : 'Đã vô hiệu hóa'}
                </span>
              </div>

              <dl className="grid gap-4 sm:grid-cols-2">
                <div className="rounded-lg border border-slate-200 p-4">
                  <dt className="flex items-center gap-2 text-xs font-bold uppercase tracking-wide text-slate-500">
                    <Mail className="h-4 w-4" />
                    Email
                  </dt>
                  <dd className="mt-2 break-all font-bold text-slate-950">{user.email || '-'}</dd>
                </div>
                <div className="rounded-lg border border-slate-200 p-4">
                  <dt className="flex items-center gap-2 text-xs font-bold uppercase tracking-wide text-slate-500">
                    <Phone className="h-4 w-4" />
                    Số điện thoại
                  </dt>
                  <dd className="mt-2 font-bold text-slate-950">{user.phone || '-'}</dd>
                </div>
                <div className="rounded-lg border border-slate-200 p-4">
                  <dt className="flex items-center gap-2 text-xs font-bold uppercase tracking-wide text-slate-500">
                    <CalendarDays className="h-4 w-4" />
                    Ngày sinh
                  </dt>
                  <dd className="mt-2 font-bold text-slate-950">{formatDate(user.dateOfBirth)}</dd>
                </div>
                <div className="rounded-lg border border-slate-200 p-4">
                  <dt className="text-xs font-bold uppercase tracking-wide text-slate-500">Mã người dùng</dt>
                  <dd className="mt-2 break-all font-mono text-sm font-bold text-slate-700">{user.id}</dd>
                </div>
              </dl>

              <div className="rounded-lg border border-slate-200 p-4">
                <p className="flex items-center gap-2 text-xs font-bold uppercase tracking-wide text-slate-500">
                  <MapPin className="h-4 w-4" />
                  Địa chỉ
                </p>
                <p className="mt-2 whitespace-pre-wrap font-semibold leading-6 text-slate-800">{user.address || '-'}</p>
              </div>
            </div>
          ) : (
            <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-10 text-center text-sm font-bold text-red-700">
              Không tải được thông tin tài khoản.
            </div>
          )}
        </div>

        <div className="flex justify-end border-t border-slate-200 px-6 py-4">
          <button type="button" onClick={onClose} className="h-10 rounded-lg bg-slate-950 px-5 text-sm font-bold text-white transition hover:bg-slate-800">
            Đóng
          </button>
        </div>
      </div>
    </div>
  );
};

export default UserDetailModal;
