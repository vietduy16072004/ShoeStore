import { ShieldX } from 'lucide-react';

const AdminAccessDeniedPage = () => (
  <section className="flex min-h-[70vh] items-center justify-center">
    <div className="w-full max-w-xl rounded-lg border border-slate-200 bg-white p-8 text-center shadow-sm">
      <span className="mx-auto flex h-14 w-14 items-center justify-center rounded-lg bg-amber-50 text-amber-700">
        <ShieldX className="h-7 w-7" />
      </span>
      <h1 className="mt-5 text-2xl font-black text-slate-950">Chưa được cấp quyền quản trị</h1>
      <p className="mt-2 text-sm font-medium leading-6 text-slate-600">
        Tài khoản đã đăng nhập nhưng vai trò hiện tại chưa có quyền sử dụng chức năng quản trị nào.
      </p>
    </div>
  </section>
);

export default AdminAccessDeniedPage;
