import { SlidersHorizontal } from 'lucide-react';
import CurrencyInput from '../form/CurrencyInput';

const CatalogFilters = ({ filters, brands, categories, totalItems, onFilterChange }) => (
  <div className="mb-6 grid gap-3 rounded-lg border border-slate-200 bg-white p-4 md:grid-cols-2 xl:grid-cols-[minmax(200px,1fr)_minmax(220px,1fr)_minmax(300px,1.35fr)_minmax(140px,0.65fr)]">
    <select
      value={filters.brandId}
      onChange={(event) => onFilterChange('brandId', event.target.value)}
      className="h-11 min-w-0 rounded-lg border border-slate-300 bg-white px-3 text-sm outline-none transition focus:border-slate-950 focus:ring-2 focus:ring-slate-200"
      aria-label="Lọc theo thương hiệu"
    >
      <option value="">Tất cả thương hiệu</option>
      {brands.map((brand) => (
        <option key={brand.id} value={brand.id}>{brand.name}</option>
      ))}
    </select>

    <select
      value={filters.categoryId}
      onChange={(event) => onFilterChange('categoryId', event.target.value)}
      className="h-11 min-w-0 rounded-lg border border-slate-300 bg-white px-3 text-sm outline-none transition focus:border-slate-950 focus:ring-2 focus:ring-slate-200"
      aria-label="Lọc theo loại sản phẩm"
    >
      <option value="">Tất cả loại sản phẩm</option>
      {categories.map((category) => (
        <option key={category.id} value={category.id}>{category.name}</option>
      ))}
    </select>

    <div className="grid min-w-0 grid-cols-2 gap-3">
      <CurrencyInput
        value={filters.minPrice}
        onChange={(value) => onFilterChange('minPrice', value)}
        className="h-11 min-w-0 w-full rounded-lg border border-slate-300 px-3 text-sm outline-none transition focus:border-slate-950 focus:ring-2 focus:ring-slate-200"
        placeholder="Giá từ"
      />
      <CurrencyInput
        value={filters.maxPrice}
        onChange={(value) => onFilterChange('maxPrice', value)}
        className="h-11 min-w-0 w-full rounded-lg border border-slate-300 px-3 text-sm outline-none transition focus:border-slate-950 focus:ring-2 focus:ring-slate-200"
        placeholder="Giá đến"
      />
    </div>

    <div className="flex h-11 min-w-0 items-center justify-center gap-2 whitespace-nowrap rounded-lg border border-slate-200 px-3 text-sm font-medium text-slate-700 md:col-span-2 xl:col-span-1">
      <SlidersHorizontal className="h-4 w-4" />
      <span>{totalItems} kết quả</span>
    </div>
  </div>
);

export default CatalogFilters;
