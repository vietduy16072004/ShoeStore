import { ArrowLeft } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { getBrands } from '../../api/brandApi';
import { getCategories } from '../../api/categoryApi';
import AddToCartModal from '../../components/catalog/AddToCartModal';
import CatalogFilters from '../../components/catalog/CatalogFilters';
import CatalogFooter from '../../components/catalog/CatalogFooter';
import CatalogHeader from '../../components/catalog/CatalogHeader';
import CatalogPagination from '../../components/catalog/CatalogPagination';
import ProductGrid from '../../components/catalog/ProductGrid';
import Toast from '../../components/toast/Toast';
import { useCatalogProducts } from '../../hooks/useCatalogProducts';

const ListProductContent = ({ searchKeyword }) => {
  const [filters, setFilters] = useState({
    search: searchKeyword,
    brandId: '',
    categoryId: '',
    minPrice: '',
    maxPrice: '',
    page: 1,
  });
  const [productSelection, setProductSelection] = useState(null);
  const [toast, setToast] = useState({ message: '', type: 'success' });
  const [filterOptions, setFilterOptions] = useState({ brands: [], categories: [] });

  const { products, pagination, loading, error } = useCatalogProducts(filters);

  useEffect(() => {
    let ignore = false;

    const loadFilterOptions = async () => {
      try {
        const [brands, categories] = await Promise.all([getBrands(), getCategories()]);
        if (ignore) return;

        setFilterOptions({
          brands: (brands || []).map((brand) => ({
            id: brand.brand_Id ?? brand.Brand_Id,
            name: brand.brand_Name ?? brand.Brand_Name,
          })),
          categories: (categories || []).map((category) => ({
            id: category.category_Id ?? category.Category_Id,
            name: category.category_Name ?? category.Category_Name,
          })),
        });
      } catch (loadError) {
        if (!ignore) setToast({ message: loadError.message, type: 'error' });
      }
    };

    loadFilterOptions();
    return () => {
      ignore = true;
    };
  }, []);

  const updateFilter = (name, value) => {
    setFilters((current) => ({ ...current, [name]: value, page: 1 }));
  };

  const goToPage = (page) => {
    setFilters((current) => ({
      ...current,
      page: Math.min(Math.max(page, 1), pagination.totalPages),
    }));
  };

  return (
    <main className="min-h-screen bg-slate-50 text-slate-950">
      <CatalogHeader />

      <section className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
        <div className="mb-7 flex flex-wrap items-end justify-between gap-4">
          <div>
            <p className="text-sm font-bold uppercase text-slate-500">Shoe Store</p>
            <h1 className="mt-1 text-4xl font-black">Giày dép</h1>
            {searchKeyword && (
              <p className="mt-2 text-sm font-semibold text-slate-600">
                Kết quả tìm kiếm cho: <span className="text-slate-950">{searchKeyword}</span>
              </p>
            )}
          </div>
          <Link
            to="/"
            className="inline-flex h-11 w-full items-center justify-center gap-2 rounded-lg border border-slate-300 bg-white px-4 text-sm font-bold text-slate-700 transition hover:border-slate-950 hover:text-slate-950 sm:w-auto"
          >
            <ArrowLeft className="h-4 w-4" />
            Về trang chủ
          </Link>
        </div>

        <CatalogFilters
          filters={filters}
          brands={filterOptions.brands}
          categories={filterOptions.categories}
          totalItems={pagination.totalItems}
          onFilterChange={updateFilter}
        />

        {error && (
          <div className="mb-6 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium whitespace-pre-line text-red-700">
            {error}
          </div>
        )}

        <ProductGrid
          products={products}
          loading={loading}
          onAddToCart={(product) => setProductSelection({ product, mode: 'cart' })}
          onBuyNow={(product) => setProductSelection({ product, mode: 'buy-now' })}
        />
        <CatalogPagination pagination={pagination} onPageChange={goToPage} />
      </section>

      <CatalogFooter />

      {productSelection && (
        <AddToCartModal
          product={productSelection.product}
          mode={productSelection.mode}
          onClose={() => setProductSelection(null)}
          onAdded={(message) => setToast({ message, type: 'success' })}
        />
      )}

      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'success' })} />
    </main>
  );
};

const ListProductPage = () => {
  const [searchParams] = useSearchParams();
  const searchKeyword = searchParams.get('search')?.trim() || '';

  return <ListProductContent key={searchKeyword} searchKeyword={searchKeyword} />;
};

export default ListProductPage;
