import { Mail, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { forgotPassword } from '../../api/authApi';

const ForgotPasswordModal = ({ onClose, onSuccess, onError }) => {
  const [email, setEmail] = useState('');
  const [sending, setSending] = useState(false);

  useEffect(() => {
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    const handleKeyDown = (event) => {
      if (event.key === 'Escape' && !sending) onClose();
    };

    document.addEventListener('keydown', handleKeyDown);
    return () => {
      document.body.style.overflow = previousOverflow;
      document.removeEventListener('keydown', handleKeyDown);
    };
  }, [onClose, sending]);

  const handleSubmit = async (event) => {
    event.preventDefault();
    const normalizedEmail = email.trim();

    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(normalizedEmail)) {
      onError('Vui lòng nhập địa chỉ email hợp lệ.');
      return;
    }

    setSending(true);
    try {
      const result = await forgotPassword(normalizedEmail);
      onSuccess(result.message || 'Mật khẩu tạm thời đã được gửi nếu email tồn tại trong hệ thống.');
    } catch (error) {
      onError(error.message || 'Không thể gửi email khôi phục mật khẩu.');
    } finally {
      setSending(false);
    }
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/55 p-4 backdrop-blur-sm"
      onMouseDown={(event) => {
        if (event.target === event.currentTarget && !sending) onClose();
      }}
    >
      <section
        role="dialog"
        aria-modal="true"
        aria-labelledby="forgot-password-title"
        className="w-full max-w-md overflow-hidden rounded-lg border border-slate-200 bg-white shadow-2xl"
      >
        <header className="flex items-start justify-between border-b border-slate-200 px-6 py-5">
          <div className="flex items-center gap-3">
            <span className="flex h-11 w-11 items-center justify-center rounded-lg bg-slate-950 text-white">
              <Mail className="h-5 w-5" />
            </span>
            <div>
              <p className="text-xs font-bold uppercase text-slate-500">Khôi phục tài khoản</p>
              <h2 id="forgot-password-title" className="text-xl font-black text-slate-950">
                Quên mật khẩu
              </h2>
            </div>
          </div>
          <button
            type="button"
            onClick={onClose}
            disabled={sending}
            title="Đóng"
            className="flex h-9 w-9 items-center justify-center rounded-lg text-slate-500 transition hover:bg-slate-100 hover:text-slate-950 disabled:opacity-50"
          >
            <X className="h-5 w-5" />
          </button>
        </header>

        <form onSubmit={handleSubmit}>
          <div className="px-6 py-5">
            <p className="mb-4 text-sm leading-6 text-slate-600">
              Nhập email đã đăng ký. Hệ thống sẽ gửi mật khẩu tạm thời có hiệu lực trong 30 phút.
            </p>
            <label className="block">
              <span className="mb-1.5 block text-sm font-bold text-slate-700">Email</span>
              <input
                type="email"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                autoComplete="email"
                required
                autoFocus
                placeholder="email@gmail.com"
                className="h-11 w-full rounded-lg border border-slate-300 px-3 text-sm font-semibold outline-none transition focus:border-slate-950"
              />
            </label>
          </div>

          <footer className="flex justify-end gap-3 border-t border-slate-200 bg-slate-50 px-6 py-4">
            <button
              type="button"
              onClick={onClose}
              disabled={sending}
              className="h-11 rounded-lg border border-slate-300 bg-white px-5 text-sm font-black text-slate-700 transition hover:border-slate-950 disabled:opacity-50"
            >
              Hủy
            </button>
            <button
              type="submit"
              disabled={sending}
              className="inline-flex h-11 min-w-36 items-center justify-center rounded-lg bg-slate-950 px-5 text-sm font-black text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-60"
            >
              {sending ? 'Đang gửi...' : 'Gửi mật khẩu tạm'}
            </button>
          </footer>
        </form>
      </section>
    </div>
  );
};

export default ForgotPasswordModal;
