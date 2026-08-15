import { Edit, Eye, Plus, Search, UserCheck, UserRound, UserX } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { activateUser, deactivateUser, getUsers } from '../../api/userApi';
import Toast from '../../components/toast/Toast';
import CreateUserModal from './_CreateUserModal';
import EditUserModal from './_EditUserModal';
import UserDetailModal from './_UserDetailModal';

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
  roleId: valueOf(user, 'role_Id', 'Role_Id'),
  role: valueOf(user, 'role', 'Role') || '',
  raw: user,
});

const formatDate = (value) => {
  if (!value) return '-';
  return new Intl.DateTimeFormat('vi-VN').format(new Date(value));
};

const roleClassName = (role) => {
  if (String(role).toLowerCase() === 'admin') return 'bg-indigo-50 text-indigo-700 border-indigo-200';
  return 'bg-emerald-50 text-emerald-700 border-emerald-200';
};

const UserPage = () => {
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [toast, setToast] = useState({ message: '', type: 'error' });
  const [createOpen, setCreateOpen] = useState(false);
  const [editingUser, setEditingUser] = useState(null);
  const [selectedUserId, setSelectedUserId] = useState(null);

  const loadUsers = async ({ showLoading = true } = {}) => {
    try {
      if (showLoading) setLoading(true);
      const data = await getUsers();
      setUsers((data || []).map(normalizeUser));
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let ignore = false;

    const loadInitialUsers = async () => {
      try {
        const data = await getUsers();
        if (!ignore) setUsers((data || []).map(normalizeUser));
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadInitialUsers();

    return () => {
      ignore = true;
    };
  }, []);

  const filteredUsers = useMemo(() => {
    const keyword = search.trim().toLowerCase();
    if (!keyword) return users;

    return users.filter((user) =>
      [user.username, user.fullname, user.email, user.phone, user.role].some((value) => String(value || '').toLowerCase().includes(keyword)),
    );
  }, [search, users]);

  const closeAndReload = () => {
    setCreateOpen(false);
    setEditingUser(null);
    loadUsers({ showLoading: false });
  };

  const handleActiveStatus = async (user) => {
    const confirmationMessage = user.isActive
      ? `Vô hiệu hóa tài khoản "${user.username}"? Người dùng sẽ không thể đăng nhập.`
      : `Kích hoạt lại tài khoản "${user.username}"? Người dùng sẽ có thể đăng nhập trở lại.`;

    if (!window.confirm(confirmationMessage)) return;

    try {
      if (user.isActive) {
        await deactivateUser(user.id);
      } else {
        await activateUser(user.id);
      }

      setToast({
        message: user.isActive ? 'Đã vô hiệu hóa tài khoản.' : 'Đã kích hoạt lại tài khoản.',
        type: 'success',
      });
      loadUsers({ showLoading: false });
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
          <h1 className="mt-1 text-3xl font-black">Quản lý User</h1>
        </div>
        <button onClick={() => setCreateOpen(true)} className="inline-flex h-11 items-center gap-2 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white hover:bg-slate-800">
          <Plus className="h-4 w-4" />
          Thêm người dùng
        </button>
      </div>

      <div className="mb-5 rounded-lg border border-slate-200 bg-white p-4">
        <label className="relative block max-w-xl">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
          <input
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            className="h-11 w-full rounded-lg border border-slate-300 pl-10 pr-3 outline-none focus:border-slate-950"
            placeholder="Tìm username, họ tên, email, số điện thoại"
          />
        </label>
      </div>

      <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white shadow-sm">
        <table className="w-full min-w-[960px] table-fixed text-left text-sm">
          <colgroup>
            <col className="w-[17%]" />
            <col className="w-[24%]" />
            <col className="w-[10%]" />
            <col className="w-[11%]" />
            <col className="w-[14%]" />
            <col />
            <col className="w-[140px]" />
          </colgroup>
          <thead className="bg-slate-100 text-xs font-bold uppercase tracking-wide text-slate-600">
            <tr>
              <th className="px-4 py-3">Người dùng</th>
              <th className="px-4 py-3">Liên hệ</th>
              <th className="whitespace-nowrap px-3 py-3">Ngày sinh</th>
              <th className="px-4 py-3">Vai trò</th>
              <th className="px-4 py-3">Trạng thái</th>
              <th className="px-4 py-3">Địa chỉ</th>
              <th className="whitespace-nowrap px-3 py-3 text-right">Thao tác</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-200">
            {loading ? (
              <tr>
                <td colSpan="7" className="px-4 py-8 text-center font-semibold text-slate-500">
                  Đang tải người dùng...
                </td>
              </tr>
            ) : filteredUsers.length ? (
              filteredUsers.map((user) => (
                <tr key={user.id} className={user.isActive ? '' : 'bg-slate-50'}>
                  <td className="px-4 py-3">
                    <div className="flex items-center gap-3">
                      <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-slate-100 text-slate-600">
                        <UserRound className="h-5 w-5" />
                      </div>
                      <div className="min-w-0">
                        <p className="truncate font-black text-slate-950" title={user.fullname || user.username}>
                          {user.fullname || user.username}
                        </p>
                        <p className="truncate text-xs font-semibold text-slate-500" title={`@${user.username}`}>
                          @{user.username}
                        </p>
                      </div>
                    </div>
                  </td>
                  <td className="px-4 py-3">
                    <p className="truncate font-semibold text-slate-800" title={user.email}>
                      {user.email}
                    </p>
                    <p className="text-xs text-slate-500">{user.phone || '-'}</p>
                  </td>
                  <td className="whitespace-nowrap px-3 py-3">{formatDate(user.dateOfBirth)}</td>
                  <td className="px-4 py-3">
                    <span
                      className={`inline-flex max-w-full rounded-full border px-3 py-1 text-xs font-bold ${roleClassName(user.role)}`}
                      title={user.role}
                    >
                      <span className="truncate">{user.role}</span>
                    </span>
                  </td>
                  <td className="px-4 py-3">
                    <span
                      className={`inline-flex whitespace-nowrap rounded-full border px-3 py-1 text-xs font-bold ${
                        user.isActive
                          ? 'border-emerald-200 bg-emerald-50 text-emerald-700'
                          : 'border-slate-300 bg-slate-100 text-slate-600'
                      }`}
                    >
                      {user.isActive ? 'Hoạt động' : 'Đã vô hiệu hóa'}
                    </span>
                  </td>
                  <td className="truncate px-4 py-3 text-slate-600" title={user.address || '-'}>
                    {user.address || '-'}
                  </td>
                  <td className="px-3 py-3">
                    <div className="flex justify-end gap-2">
                      <button title="Xem chi tiết" onClick={() => setSelectedUserId(user.id)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950">
                        <Eye className="h-4 w-4" />
                      </button>
                      <button title="Sửa" onClick={() => setEditingUser(user.raw)} className="rounded-lg border border-slate-300 p-2 text-slate-700 hover:border-slate-950">
                        <Edit className="h-4 w-4" />
                      </button>
                      <button
                        title={user.isActive ? 'Vô hiệu hóa tài khoản' : 'Kích hoạt lại tài khoản'}
                        onClick={() => handleActiveStatus(user)}
                        className={`rounded-lg border p-2 transition ${
                          user.isActive
                            ? 'border-amber-200 text-amber-700 hover:bg-amber-50'
                            : 'border-emerald-200 text-emerald-700 hover:bg-emerald-50'
                        }`}
                      >
                        {user.isActive ? <UserX className="h-4 w-4" /> : <UserCheck className="h-4 w-4" />}
                      </button>
                    </div>
                  </td>
                </tr>
              ))
            ) : (
              <tr>
                <td colSpan="7" className="px-4 py-8 text-center font-semibold text-slate-500">
                  Không có người dùng.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      <p className="mt-5 text-sm font-medium text-slate-600">Tổng: {filteredUsers.length} người dùng</p>

      {createOpen && <CreateUserModal onClose={() => setCreateOpen(false)} onSaved={closeAndReload} />}
      {editingUser && <EditUserModal user={editingUser} onClose={() => setEditingUser(null)} onSaved={closeAndReload} />}
      {selectedUserId && <UserDetailModal userId={selectedUserId} onClose={() => setSelectedUserId(null)} />}
    </section>
  );
};

export default UserPage;
