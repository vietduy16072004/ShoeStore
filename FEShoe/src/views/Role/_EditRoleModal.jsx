import { X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { getRoleById, updateRole } from '../../api/roleApi';
import RoleFormModal from './RoleFormModal';

const EditRoleModal = ({ roleId, onClose, onSaved }) => {
  const [role, setRole] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let ignore = false;

    const loadRole = async () => {
      try {
        const data = await getRoleById(roleId);
        if (!ignore) setRole(data);
      } catch (loadError) {
        if (!ignore) setError(loadError.message);
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadRole();

    return () => {
      ignore = true;
    };
  }, [roleId]);

  if (loading || error) {
    return (
      <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-sm">
        <div className="w-full max-w-md rounded-lg bg-white p-6 shadow-2xl">
          <div className="flex items-center justify-between">
            <h2 className="text-xl font-black text-slate-950">Sửa vai trò</h2>
            <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100" aria-label="Đóng cửa sổ">
              <X className="h-5 w-5" />
            </button>
          </div>
          <p className={`mt-5 rounded-lg border px-4 py-3 text-sm font-semibold ${error ? 'border-red-200 bg-red-50 text-red-700' : 'border-slate-200 bg-slate-50 text-slate-600'}`}>
            {error || 'Đang tải thông tin vai trò...'}
          </p>
        </div>
      </div>
    );
  }

  return (
    <RoleFormModal
      title="Sửa vai trò"
      submitText="Lưu thay đổi"
      initialRole={role}
      onClose={onClose}
      onSubmit={async (form) => {
        await updateRole(roleId, form);
        await onSaved('Đã cập nhật vai trò.');
      }}
    />
  );
};

export default EditRoleModal;
