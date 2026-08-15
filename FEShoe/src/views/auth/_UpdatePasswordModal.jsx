import { Eye, EyeOff, KeyRound, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { changePassword } from '../../api/authApi';

const initialForm = {
  oldPassword: '',
  newPassword: '',
  confirmPassword: '',
};

const UpdatePasswordModal = ({ onClose, onSuccess, onError }) => {
  const [form, setForm] = useState(initialForm);
  const [showPassword, setShowPassword] = useState(false);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    const handleKeyDown = (event) => {
      if (event.key === 'Escape' && !saving) onClose();
    };

    document.addEventListener('keydown', handleKeyDown);

    return () => {
      document.body.style.overflow = previousOverflow;
      document.removeEventListener('keydown', handleKeyDown);
    };
  }, [onClose, saving]);

  const handleChange = (event) => {
    setForm((current) => ({ ...current, [event.target.name]: event.target.value }));
  };

  const handleSubmit = async (event) => {
    event.preventDefault();

    if (form.newPassword.length < 6) {
      onError('Mật khẩu mới phải có ít nhất 6 ký tự.');
      return;
    }

    if (form.newPassword !== form.confirmPassword) {
      onError('Xác nhận mật khẩu mới không khớp.');
      return;
    }

    if (form.oldPassword === form.newPassword) {
      onError('Mật khẩu mới không được trùng mật khẩu cũ.');
      return;
    }

    setSaving(true);

    try {
      await changePassword({
        oldPassword: form.oldPassword,
        newPassword: form.newPassword,
      });
      onSuccess('Đổi mật khẩu thành công.');
    } catch (error) {
      onError(error.message || 'Không thể đổi mật khẩu.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/55 p-4 backdrop-blur-sm"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget && !saving) onClose();
      }}
    >
      <section
        role="dialog"
        aria-modal="true"
        aria-labelledby="update-password-title"
        className="w-full max-w-md overflow-hidden rounded-lg border border-slate-200 bg-white shadow-2xl"
      >
        <header className="flex items-start justify-between border-b border-slate-200 px-6 py-5">
          <div className="flex items-center gap-3">
            <span className="flex h-11 w-11 items-center justify-center rounded-lg bg-slate-950 text-white">
              <KeyRound className="h-5 w-5" />
            </span>
            <div>
              <p className="text-xs font-bold uppercase text-slate-500">Bảo mật tài khoản</p>
              <h2 id="update-password-title" className="text-xl font-black text-slate-950">
                Đổi mật khẩu
              </h2>
            </div>
          </div>
          <button
            type="button"
            onClick={onClose}
            disabled={saving}
            title="Đóng"
            className="flex h-9 w-9 items-center justify-center rounded-lg text-slate-500 transition hover:bg-slate-100 hover:text-slate-950 disabled:opacity-50"
          >
            <X className="h-5 w-5" />
          </button>
        </header>

        <form onSubmit={handleSubmit}>
          <div className="space-y-4 px-6 py-5">
            <PasswordField
              label="Mật khẩu cũ"
              name="oldPassword"
              value={form.oldPassword}
              showPassword={showPassword}
              onChange={handleChange}
              autoComplete="current-password"
            />
            <PasswordField
              label="Mật khẩu mới"
              name="newPassword"
              value={form.newPassword}
              showPassword={showPassword}
              onChange={handleChange}
              autoComplete="new-password"
            />
            <PasswordField
              label="Xác nhận mật khẩu mới"
              name="confirmPassword"
              value={form.confirmPassword}
              showPassword={showPassword}
              onChange={handleChange}
              autoComplete="new-password"
            />

            <label className="flex cursor-pointer items-center gap-2 text-sm font-semibold text-slate-600">
              <input
                type="checkbox"
                checked={showPassword}
                onChange={(event) => setShowPassword(event.target.checked)}
                className="h-4 w-4 rounded border-slate-300"
              />
              {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
              Hiển thị mật khẩu
            </label>
          </div>

          <footer className="flex justify-end gap-3 border-t border-slate-200 bg-slate-50 px-6 py-4">
            <button
              type="button"
              onClick={onClose}
              disabled={saving}
              className="h-11 rounded-lg border border-slate-300 bg-white px-5 text-sm font-black text-slate-700 transition hover:border-slate-950 disabled:opacity-50"
            >
              Hủy
            </button>
            <button
              type="submit"
              disabled={saving}
              className="inline-flex h-11 min-w-36 items-center justify-center rounded-lg bg-slate-950 px-5 text-sm font-black text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-60"
            >
              {saving ? 'Đang cập nhật...' : 'Đổi mật khẩu'}
            </button>
          </footer>
        </form>
      </section>
    </div>
  );
};

const PasswordField = ({ label, name, value, showPassword, onChange, autoComplete }) => (
  <label className="block">
    <span className="mb-1.5 block text-sm font-bold text-slate-700">{label}</span>
    <input
      name={name}
      type={showPassword ? 'text' : 'password'}
      value={value}
      onChange={onChange}
      autoComplete={autoComplete}
      required
      className="h-11 w-full rounded-lg border border-slate-300 px-3 text-sm font-semibold outline-none transition focus:border-slate-950"
    />
  </label>
);

export default UpdatePasswordModal;
