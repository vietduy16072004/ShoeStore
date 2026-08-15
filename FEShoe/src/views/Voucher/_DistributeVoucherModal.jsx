import { Mail, Search, Send, TicketPercent, UserRound, X } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { getUsers } from '../../api/userApi';
import { distributeVouchers } from '../../api/voucherApi';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const normalizeUser = (user) => ({
  id: valueOf(user, 'user_Id', 'User_Id'),
  fullname: valueOf(user, 'fullname', 'Fullname') || valueOf(user, 'username', 'Username') || 'Người dùng',
  username: valueOf(user, 'username', 'Username') || '',
  email: valueOf(user, 'email', 'Email') || '',
  role: valueOf(user, 'role', 'Role') || '',
  isActive: valueOf(user, 'isActive', 'IsActive') ?? true,
});

const DistributionModal = ({ vouchers, onClose, onSaved }) => {
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');
  const [voucherSearch, setVoucherSearch] = useState('');
  const [userSearch, setUserSearch] = useState('');
  const [voucherIds, setVoucherIds] = useState([]);
  const [userIds, setUserIds] = useState([]);
  const [sendEmail, setSendEmail] = useState(true);

  useEffect(() => {
    let ignore = false;
    const loadUsers = async () => {
      try {
        const data = await getUsers();
        if (!ignore) {
          setUsers((data || []).map(normalizeUser).filter((user) => user.isActive && user.role.toLowerCase() === 'customer'));
        }
      } catch (loadError) {
        if (!ignore) setError(loadError.message);
      } finally {
        if (!ignore) setLoading(false);
      }
    };
    loadUsers();
    return () => { ignore = true; };
  }, []);

  const selectableVouchers = useMemo(() => vouchers.filter((voucher) => voucher.isActive && new Date(voucher.endDate) >= new Date()), [vouchers]);
  const filteredVouchers = useMemo(() => {
    const keyword = voucherSearch.trim().toLowerCase();
    return selectableVouchers.filter((voucher) => !keyword || [voucher.code, voucher.name].some((value) => String(value).toLowerCase().includes(keyword)));
  }, [selectableVouchers, voucherSearch]);
  const filteredUsers = useMemo(() => {
    const keyword = userSearch.trim().toLowerCase();
    return users.filter((user) => !keyword || [user.fullname, user.username, user.email].some((value) => value.toLowerCase().includes(keyword)));
  }, [userSearch, users]);

  const toggle = (setter, values, id) => setter(values.includes(id) ? values.filter((item) => item !== id) : [...values, id]);
  const toggleAll = (setter, selected, visibleIds) => {
    const allSelected = visibleIds.length > 0 && visibleIds.every((id) => selected.includes(id));
    setter(allSelected ? selected.filter((id) => !visibleIds.includes(id)) : [...new Set([...selected, ...visibleIds])]);
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    if (!voucherIds.length || !userIds.length) {
      setError('Vui lòng chọn ít nhất một voucher và một khách hàng.');
      return;
    }
    setSubmitting(true);
    setError('');
    try {
      const result = await distributeVouchers({ voucherIds, userIds, sendEmail });
      await onSaved(valueOf(result, 'message', 'Message') || 'Đã phân phối voucher.');
    } catch (submitError) {
      setError(submitError.message);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-sm">
      <form onSubmit={handleSubmit} className="flex max-h-[92vh] w-full max-w-6xl flex-col overflow-hidden rounded-lg bg-white shadow-2xl">
        <header className="flex shrink-0 items-center justify-between border-b border-slate-200 px-6 py-5">
          <div>
            <p className="text-xs font-bold uppercase tracking-wide text-slate-500">Gửi qua email</p>
            <h2 className="mt-1 text-2xl font-black">Phân phối voucher</h2>
          </div>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100" aria-label="Đóng"><X className="h-5 w-5" /></button>
        </header>

        <div className="flex-1 overflow-y-auto p-6">
          {error && <div className="mb-5 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold whitespace-pre-line text-red-700">{error}</div>}
          <div className="grid gap-6 lg:grid-cols-2">
            <section className="overflow-hidden rounded-lg border border-slate-200">
              <div className="border-b border-slate-200 bg-slate-50 p-4">
                <div className="flex items-center justify-between gap-3">
                  <h3 className="flex items-center gap-2 font-black"><TicketPercent className="h-5 w-5" /> Voucher ({voucherIds.length})</h3>
                  <button type="button" onClick={() => toggleAll(setVoucherIds, voucherIds, filteredVouchers.map((voucher) => voucher.id))} className="text-xs font-black text-indigo-700 hover:underline">
                    {filteredVouchers.length && filteredVouchers.every((voucher) => voucherIds.includes(voucher.id)) ? 'Bỏ chọn kết quả' : 'Chọn tất cả kết quả'}
                  </button>
                </div>
                <label className="relative mt-3 block">
                  <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
                  <input value={voucherSearch} onChange={(event) => setVoucherSearch(event.target.value)} className="h-10 w-full rounded-lg border border-slate-300 pl-9 pr-3 outline-none focus:border-slate-950" placeholder="Tìm mã hoặc tên voucher" />
                </label>
              </div>
              <div className="max-h-80 divide-y divide-slate-200 overflow-y-auto">
                {filteredVouchers.map((voucher) => (
                  <label key={voucher.id} className="flex cursor-pointer items-center gap-3 p-4 hover:bg-slate-50">
                    <input type="checkbox" checked={voucherIds.includes(voucher.id)} onChange={() => toggle(setVoucherIds, voucherIds, voucher.id)} className="h-4 w-4 accent-slate-950" />
                    <span className="min-w-0 flex-1"><span className="block truncate font-black">{voucher.code}</span><span className="block truncate text-xs font-semibold text-slate-500">{voucher.name}</span></span>
                    <span className="rounded-full bg-emerald-50 px-3 py-1 text-xs font-black text-emerald-700">{voucher.discountDisplay}</span>
                  </label>
                ))}
                {!filteredVouchers.length && <p className="p-8 text-center text-sm font-semibold text-slate-500">Không có voucher phù hợp.</p>}
              </div>
            </section>

            <section className="overflow-hidden rounded-lg border border-slate-200">
              <div className="border-b border-slate-200 bg-slate-50 p-4">
                <div className="flex items-center justify-between gap-3">
                  <h3 className="flex items-center gap-2 font-black"><UserRound className="h-5 w-5" /> Khách hàng ({userIds.length})</h3>
                  <button type="button" onClick={() => toggleAll(setUserIds, userIds, filteredUsers.map((user) => user.id))} className="text-xs font-black text-indigo-700 hover:underline">
                    {filteredUsers.length && filteredUsers.every((user) => userIds.includes(user.id)) ? 'Bỏ chọn kết quả' : 'Chọn tất cả kết quả'}
                  </button>
                </div>
                <label className="relative mt-3 block">
                  <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
                  <input value={userSearch} onChange={(event) => setUserSearch(event.target.value)} className="h-10 w-full rounded-lg border border-slate-300 pl-9 pr-3 outline-none focus:border-slate-950" placeholder="Tìm tên, username hoặc email" />
                </label>
              </div>
              <div className="max-h-80 divide-y divide-slate-200 overflow-y-auto">
                {loading ? <p className="p-8 text-center text-sm font-semibold text-slate-500">Đang tải khách hàng...</p> : filteredUsers.map((user) => (
                  <label key={user.id} className="flex cursor-pointer items-center gap-3 p-4 hover:bg-slate-50">
                    <input type="checkbox" checked={userIds.includes(user.id)} onChange={() => toggle(setUserIds, userIds, user.id)} className="h-4 w-4 accent-slate-950" />
                    <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-slate-100"><UserRound className="h-4 w-4 text-slate-500" /></span>
                    <span className="min-w-0 flex-1"><span className="block truncate font-black">{user.fullname}</span><span className="block truncate text-xs font-semibold text-slate-500">{user.email}</span></span>
                  </label>
                ))}
                {!loading && !filteredUsers.length && <p className="p-8 text-center text-sm font-semibold text-slate-500">Không có khách hàng phù hợp.</p>}
              </div>
            </section>
          </div>

          <label className="mt-5 flex items-center gap-3 rounded-lg border border-sky-200 bg-sky-50 p-4 text-sm font-bold text-sky-900">
            <input type="checkbox" checked={sendEmail} onChange={(event) => setSendEmail(event.target.checked)} className="h-4 w-4 accent-slate-950" />
            <Mail className="h-5 w-5" />
            Gửi một email tổng hợp các voucher đã cấp cho từng khách hàng
          </label>
        </div>

        <footer className="flex shrink-0 justify-end gap-3 border-t border-slate-200 px-6 py-4">
          <button type="button" onClick={onClose} className="h-11 rounded-lg border border-slate-300 px-5 text-sm font-bold text-slate-700">Hủy</button>
          <button type="submit" disabled={submitting || loading} className="inline-flex h-11 items-center gap-2 rounded-lg bg-slate-950 px-5 text-sm font-black text-white hover:bg-slate-800 disabled:opacity-50"><Send className="h-4 w-4" />{submitting ? 'Đang phân phối...' : 'Phân phối voucher'}</button>
        </footer>
      </form>
    </div>
  );
};

export default DistributionModal;
