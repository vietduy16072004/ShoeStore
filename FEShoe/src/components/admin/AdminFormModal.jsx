import { X } from 'lucide-react';
import { useState } from 'react';

const AdminFormModal = ({ title, label, initialValue = '', submitText, onClose, onSubmit }) => {
  const [name, setName] = useState(initialValue);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  const handleSubmit = async (event) => {
    event.preventDefault();
    setSaving(true);
    setError('');

    try {
      await onSubmit(name.trim());
    } catch (submitError) {
      setError(submitError.message);
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/50 p-4">
      <form onSubmit={handleSubmit} className="w-full max-w-md rounded-lg bg-white p-6 shadow-xl">
        <div className="mb-5 flex items-center justify-between">
          <h2 className="text-xl font-black">{title}</h2>
          <button type="button" onClick={onClose} className="rounded-lg p-2 text-slate-500 hover:bg-slate-100">
            <X className="h-5 w-5" />
          </button>
        </div>

        {error && (
          <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold whitespace-pre-line text-red-700">
            {error}
          </div>
        )}

        <label>
          <span className="mb-1 block text-sm font-bold text-slate-700">{label}</span>
          <input

            value={name}
            onChange={(event) => setName(event.target.value)}
            className="h-11 w-full rounded-lg border border-slate-300 px-3 outline-none focus:border-slate-950"
          />
        </label>

        <div className="mt-6 flex justify-end gap-3">
          <button type="button" onClick={onClose} className="h-10 rounded-lg border border-slate-300 px-4 text-sm font-bold text-slate-700">
            Hủy
          </button>
          <button type="submit" disabled={saving} className="h-10 rounded-lg bg-slate-950 px-4 text-sm font-bold text-white disabled:opacity-60">
            {saving ? 'Đang lưu...' : submitText}
          </button>
        </div>
      </form>
    </div>
  );
};

export default AdminFormModal;
