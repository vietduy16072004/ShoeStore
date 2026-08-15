import { AlertCircle, CheckCircle2, X } from 'lucide-react';

const toastStyles = {
  error: {
    container: 'border-red-200 bg-red-50 text-red-800',
    icon: 'text-red-600',
    close: 'text-red-700 hover:bg-red-100',
    Icon: AlertCircle,
  },
  success: {
    container: 'border-emerald-200 bg-emerald-50 text-emerald-800',
    icon: 'text-emerald-600',
    close: 'text-emerald-700 hover:bg-emerald-100',
    Icon: CheckCircle2,
  },
};

const Toast = ({ message, type = 'error', onClose }) => {
  if (!message) return null;

  const style = toastStyles[type] || toastStyles.error;
  const Icon = style.Icon;

  return (
    <div
      className={`fixed right-4 top-4 z-[70] flex w-[calc(100%-2rem)] max-w-md items-start gap-3 rounded-lg border p-4 shadow-lg ${style.container}`}
      role="alert"
    >
      <Icon className={`mt-0.5 h-5 w-5 flex-shrink-0 ${style.icon}`} />

      <p className="min-w-0 flex-1 whitespace-pre-line text-sm font-semibold leading-6">{message}</p>

      <button
        type="button"
        onClick={onClose}
        className={`flex h-7 w-7 flex-shrink-0 items-center justify-center rounded-md transition ${style.close}`}
        aria-label="Dong thong bao"
      >
        <X className="w-4 h-4" />
      </button>
    </div>
  );
};

export default Toast;
