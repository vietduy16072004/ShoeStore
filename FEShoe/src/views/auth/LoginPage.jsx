import { Eye, EyeOff } from 'lucide-react';
import { useCallback, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { getUserProfile, login, loginWithGoogle } from '../../api/authApi';
import GoogleLoginButton from '../../components/auth/GoogleLoginButton';
import Toast from '../../components/toast/Toast';
import { getDefaultAdminPath, isCustomerRole } from '../../utils/adminPermissions';
import { getAuthUser, setAuthSession } from '../../utils/authStorage';
import ForgotPasswordModal from './_ForgotPasswordModal';

const LoginPage = () => {
  const navigate = useNavigate();
  const [formData, setFormData] = useState({ username: '', password: '' });
  const [loading, setLoading] = useState(false);
  const [toast, setToast] = useState({ message: '', type: '' });
  const [showPassword, setShowPassword] = useState(false);
  const [forgotPasswordOpen, setForgotPasswordOpen] = useState(false);

  const finishLogin = useCallback(
    async (data, successMessage) => {
      setAuthSession(data);

      const token = data.token || data.Token;
      let role = data.role || data.Role;

      if (token) {
        try {
          const profile = await getUserProfile(token);
          setAuthSession(profile);
          role = profile.role || profile.Role || role;
        } catch (profileError) {
          console.error(profileError);
        }
      }

      setToast({ message: successMessage, type: 'success' });
      const currentUser = getAuthUser();
      const redirectPath = currentUser?.mustChangePassword
        ? '/profile'
        : isCustomerRole(role) ? '/' : getDefaultAdminPath(currentUser);
      window.setTimeout(() => navigate(redirectPath), 700);
    },
    [navigate],
  );

  const handleChange = (event) => {
    setFormData((current) => ({ ...current, [event.target.name]: event.target.value }));
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    setLoading(true);

    try {
      const data = await login(formData);
      await finishLogin(data, 'Đăng nhập thành công!');
    } catch (error) {
      setToast({ message: error.message || 'Không thể đăng nhập. Vui lòng thử lại.', type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  const handleGoogleCredential = useCallback(
    async (credential) => {
      setLoading(true);

      try {
        const data = await loginWithGoogle(credential);
        await finishLogin(data, 'Đăng nhập Google thành công!');
      } catch (error) {
        setToast({ message: error.message || 'Không thể đăng nhập bằng Google.', type: 'error' });
      } finally {
        setLoading(false);
      }
    },
    [finishLogin],
  );

  const handleGoogleError = useCallback((error) => {
    setToast({
      message: error?.message || 'Không tải được dịch vụ đăng nhập Google.',
      type: 'error',
    });
  }, []);

  return (
    <div className="flex min-h-screen items-center justify-center bg-slate-50 px-4 py-10">
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: '' })} />

      <div className="w-full max-w-md rounded-lg border border-slate-200 bg-white p-8 shadow-xl">
        <div className="mb-8 text-center">
          <Link
            to="/"
            className="inline-flex rounded-lg border border-slate-200 bg-white px-5 py-3 text-3xl font-black text-slate-950 shadow-sm transition hover:border-slate-950"
          >
            Đăng nhập
          </Link>
        </div>

        <form className="space-y-5" onSubmit={handleSubmit}>
          <div>
            <label className="mb-1 block text-sm font-bold text-slate-700">Tên đăng nhập</label>
            <input
              name="username"
              type="text"
              required
              value={formData.username}
              onChange={handleChange}
              className="w-full rounded-lg border border-slate-300 px-4 py-3 outline-none transition focus:border-slate-950"
              placeholder="Nhập tên đăng nhập"
            />
          </div>

          <div>
            <label className="mb-1 block text-sm font-bold text-slate-700">Mật khẩu</label>
            <div className="relative">
              <input
                name="password"
                type={showPassword ? 'text' : 'password'}
                required
                value={formData.password}
                onChange={handleChange}
                className="w-full rounded-lg border border-slate-300 px-4 py-3 pr-11 outline-none transition focus:border-slate-950"
                placeholder="Nhập mật khẩu"
              />
              <button
                type="button"
                onClick={() => setShowPassword((current) => !current)}
                className="absolute inset-y-0 right-0 flex w-11 items-center justify-center text-slate-500 transition hover:text-slate-950"
                title={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
              >
                {showPassword ? <EyeOff className="h-5 w-5" /> : <Eye className="h-5 w-5" />}
              </button>
            </div>
            <button
              type="button"
              onClick={() => setForgotPasswordOpen(true)}
              className="mt-2 block text-xs font-black text-slate-600 underline underline-offset-4 transition hover:text-slate-950"
            >
              Quên mật khẩu?
            </button>
          </div>

          <button
            type="submit"
            disabled={loading}
            className="flex h-12 w-full items-center justify-center rounded-lg bg-slate-950 px-4 font-black text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-60"
          >
            {loading ? <span className="h-5 w-5 animate-spin rounded-full border-2 border-white border-t-transparent" /> : 'Đăng nhập'}
          </button>
        </form>

        <div className="my-6 flex items-center gap-3">
          <span className="h-px flex-1 bg-slate-200" />
          <span className="text-xs font-bold uppercase text-slate-400">Hoặc</span>
          <span className="h-px flex-1 bg-slate-200" />
        </div>

        <GoogleLoginButton
          disabled={loading}
          onCredential={handleGoogleCredential}
          onError={handleGoogleError}
        />

        <p className="mt-7 text-center text-sm text-slate-600">
          Chưa có tài khoản?{' '}
          <button
            type="button"
            onClick={() => navigate('/register')}
            className="font-black text-slate-950 underline underline-offset-4"
          >
            Đăng ký ngay
          </button>
        </p>
      </div>

      {forgotPasswordOpen && (
        <ForgotPasswordModal
          onClose={() => setForgotPasswordOpen(false)}
          onSuccess={(message) => {
            setForgotPasswordOpen(false);
            setToast({ message, type: 'success' });
          }}
          onError={(message) => setToast({ message, type: 'error' })}
        />
      )}
    </div>
  );
};

export default LoginPage;
