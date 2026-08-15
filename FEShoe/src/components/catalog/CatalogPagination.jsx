import { ChevronLeft, ChevronRight } from 'lucide-react';

const CatalogPagination = ({ pagination, onPageChange }) => (
  <div className="mt-8 flex flex-col items-center justify-between gap-4 border-t border-slate-200 pt-5 sm:flex-row">
    <p className="text-sm text-slate-600">
      Trang {pagination.currentPage} / {pagination.totalPages}
    </p>

    <div className="flex items-center gap-2">
      <button
        type="button"
        onClick={() => onPageChange(pagination.currentPage - 1)}
        disabled={pagination.currentPage <= 1}
        className="flex h-10 w-10 items-center justify-center rounded-lg border border-slate-300 bg-white text-slate-700 transition hover:border-slate-950 disabled:cursor-not-allowed disabled:opacity-40"
        aria-label="Trang truoc"
      >
        <ChevronLeft className="h-5 w-5" />
      </button>
      <button
        type="button"
        onClick={() => onPageChange(pagination.currentPage + 1)}
        disabled={pagination.currentPage >= pagination.totalPages}
        className="flex h-10 w-10 items-center justify-center rounded-lg border border-slate-300 bg-white text-slate-700 transition hover:border-slate-950 disabled:cursor-not-allowed disabled:opacity-40"
        aria-label="Trang sau"
      >
        <ChevronRight className="h-5 w-5" />
      </button>
    </div>
  </div>
);

export default CatalogPagination;
