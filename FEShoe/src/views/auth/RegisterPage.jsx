import { useState } from 'react';
import { register } from '/src/api/authApi';
import Toast from '/src/components/toast/Toast';
import { Eye, EyeOff } from 'lucide-react';
import { useNavigate } from 'react-router-dom';

const RegisterPage = () => {
  const navigate = useNavigate();
  const [formData, setFormData] = useState({
    username: '',
    email: '',
    password: '',
    confirmPassword: '',
    fullname: '',
    phone: '',
    address: '',
    dateOfBirth: '',
  });
  const [loading, setLoading] = useState(false);
  const [toast, setToast] = useState({ message: '', type: '' });
  const [showPassword, setShowPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);

  const handleChange = (event) => {
    setFormData((current) => ({ ...current, [event.target.name]: event.target.value }));
  };

  const handleSubmit = async (event) => {
    event.preventDefault();

    if (formData.password !== formData.confirmPassword) {
      setToast({ message: 'Mật khẩu xác nhận không khớp!', type: 'error' });
      return;
    }

    setLoading(true);

    try {
      await register(formData);
      setToast({ message: 'Đăng ký thành công! Đang chuyển trang đăng nhập...', type: 'success' });
      setTimeout(() => {
        navigate('/login');
      }, 2000);
    } catch (error) {
      console.error(error);
      setToast({ message: error.message || 'Lỗi kết nối. Không thể liên lạc với Server ASP.NET.', type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="flex min-h-screen items-center justify-center bg-gray-50 px-4 py-12 sm:px-6 lg:px-8">
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: '' })} />

      <div className="w-full max-w-2xl rounded-2xl bg-white p-8 shadow-xl">
        <div className="mb-8 text-center">
          <h2 className="text-3xl font-black tracking-tight text-gray-900">Tạo tài khoản</h2>
        </div>

        <form className="space-y-6" onSubmit={handleSubmit}>
          <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
            <div className="space-y-4">
              <h3 className="border-b pb-2 text-lg font-semibold text-gray-700">Thông tin đăng nhập</h3>

              <div>
                <label className="mb-1 block text-sm font-medium text-gray-700">Tên đăng nhập <span className="text-red-500">*</span></label>
                <input name="username" type="text" value={formData.username} onChange={handleChange} className="w-full rounded-lg border border-gray-300 px-4 py-2.5 outline-none transition focus:ring-2 focus:ring-indigo-600" />
              </div>

              <div>
                <label className="mb-1 block text-sm font-medium text-gray-700">Địa chỉ email <span className="text-red-500">*</span></label>
                <input name="email" type="text" value={formData.email} onChange={handleChange} className="w-full rounded-lg border border-gray-300 px-4 py-2.5 outline-none transition focus:ring-2 focus:ring-indigo-600" />
              </div>

              <div>
                <label className="mb-1 block text-sm font-medium text-gray-700">Mật khẩu <span className="text-red-500">*</span></label>
                <div className="relative">
                  <input name="password" type={showPassword ? 'text' : 'password'} value={formData.password} onChange={handleChange} className="w-full rounded-lg border border-gray-300 px-4 py-2.5 pr-10 outline-none transition focus:ring-2 focus:ring-indigo-600" />
                  <button type="button" onClick={() => setShowPassword((current) => !current)} className="absolute inset-y-0 right-0 flex items-center pr-3 text-gray-500 transition hover:text-indigo-600">
                    {showPassword ? <EyeOff className="h-5 w-5" /> : <Eye className="h-5 w-5" />}
                  </button>
                </div>
              </div>

              <div>
                <label className="mb-1 block text-sm font-medium text-gray-700">Xác nhận mật khẩu <span className="text-red-500">*</span></label>
                <div className="relative">
                  <input name="confirmPassword" type={showConfirmPassword ? 'text' : 'password'} value={formData.confirmPassword} onChange={handleChange} className="w-full rounded-lg border border-gray-300 px-4 py-2.5 pr-10 outline-none transition focus:ring-2 focus:ring-indigo-600" />
                  <button type="button" onClick={() => setShowConfirmPassword((current) => !current)} className="absolute inset-y-0 right-0 flex items-center pr-3 text-gray-500 transition hover:text-indigo-600">
                    {showConfirmPassword ? <EyeOff className="h-5 w-5" /> : <Eye className="h-5 w-5" />}
                  </button>
                </div>
              </div>
            </div>

            <div className="space-y-4">
              <h3 className="border-b pb-2 text-lg font-semibold text-gray-700">Thông tin cá nhân</h3>

              <div>
                <label className="mb-1 block text-sm font-medium text-gray-700">Họ và tên <span className="text-red-500">*</span></label>
                <input name="fullname" type="text" value={formData.fullname} onChange={handleChange} className="w-full rounded-lg border border-gray-300 px-4 py-2.5 outline-none transition focus:ring-2 focus:ring-indigo-600" />
              </div>

              <div>
                <label className="mb-1 block text-sm font-medium text-gray-700">Số điện thoại</label>
                <input name="phone" type="tel" value={formData.phone} onChange={handleChange} className="w-full rounded-lg border border-gray-300 px-4 py-2.5 outline-none transition focus:ring-2 focus:ring-indigo-600" />
              </div>

              <div>
                <label className="mb-1 block text-sm font-medium text-gray-700">Ngày sinh</label>
                <input name="dateOfBirth" type="date" value={formData.dateOfBirth} onChange={handleChange} className="w-full rounded-lg border border-gray-300 px-4 py-2.5 outline-none transition focus:ring-2 focus:ring-indigo-600" />
              </div>

              <div>
                <label className="mb-1 block text-sm font-medium text-gray-700">Địa chỉ cá nhân</label>
                <input name="address" type="text" value={formData.address} onChange={handleChange} className="w-full rounded-lg border border-gray-300 px-4 py-2.5 outline-none transition focus:ring-2 focus:ring-indigo-600" placeholder="Số nhà, tên đường,..." />
              </div>
            </div>
          </div>

          <button type="submit" disabled={loading} className="mt-6 flex w-full items-center justify-center rounded-lg bg-indigo-600 px-4 py-3 font-bold text-white shadow-lg transition hover:bg-indigo-700 disabled:opacity-60">
            {loading ? <div className="h-5 w-5 animate-spin rounded-full border-b-2 border-white" /> : 'Hoàn tất đăng ký'}
          </button>
        </form>

        <p className="mt-8 text-center text-sm text-gray-600">
          Đã có tài khoản?{' '}
          <button onClick={() => navigate('/login')} className="font-medium text-indigo-600 hover:text-indigo-500">
            Đăng nhập ngay
          </button>
        </p>
      </div>
    </div>
  );
};

export default RegisterPage;
