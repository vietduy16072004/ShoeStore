import { ArrowRight } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getBrands } from '../../api/brandApi';
import { getCategories } from '../../api/categoryApi';
import { buildAssetUrl } from '../../api/request';
import AddToCartModal from '../../components/catalog/AddToCartModal';
import CatalogFilters from '../../components/catalog/CatalogFilters';
import CatalogFooter from '../../components/catalog/CatalogFooter';
import CatalogHeader from '../../components/catalog/CatalogHeader';
import CatalogPagination from '../../components/catalog/CatalogPagination';
import ProductGrid from '../../components/catalog/ProductGrid';
import Toast from '../../components/toast/Toast';
import { useCatalogProducts } from '../../hooks/useCatalogProducts';

const eventBanner = {
  imageUrl: buildAssetUrl('/assets/banner/Banner_discountevent.avif'),
  imageAlt: 'Chương trình giảm giá tại Shoe Store',
};

const HomePage = () => {
  const [filters, setFilters] = useState({
    search: '',
    brandId: '',
    categoryId: '',
    minPrice: '',
    maxPrice: '',
    page: 1,
  });
  const [filterOptions, setFilterOptions] = useState({ brands: [], categories: [] });
  const [productSelection, setProductSelection] = useState(null);
  const [toast, setToast] = useState({ message: '', type: 'success' });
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
        if (!ignore) {
          setToast({
            message: loadError.message || 'Không thể tải dữ liệu bộ lọc.',
            type: 'error',
          });
        }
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

      <section className="relative h-[140px] overflow-hidden border-b border-white bg-slate-200 sm:h-[180px] lg:h-[230px]">
        <img
          src={eventBanner.imageUrl}
          alt={eventBanner.imageAlt}
          className="absolute inset-0 h-full w-full object-cover object-center"
        />
        <div className="absolute inset-x-0 bottom-4 flex justify-center px-4 sm:bottom-5">
          <Link
            to="/events"
            className="inline-flex h-12 items-center justify-center gap-2 rounded-lg bg-slate-950 px-7 text-sm font-black uppercase text-white shadow-lg transition hover:bg-white hover:text-slate-950 focus:outline-none focus:ring-4 focus:ring-white/70"
          >
            Xem sự kiện
            <ArrowRight className="h-4 w-4" />
          </Link>
        </div>
      </section>

      <section className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8 lg:py-12">
        <div className="mb-7">
          <p className="text-sm font-bold uppercase text-slate-500">Shoe Store</p>
          <h2 className="mt-1 text-4xl font-black">Sản phẩm</h2>
        </div>

        <CatalogFilters
          filters={filters}
          brands={filterOptions.brands}
          categories={filterOptions.categories}
          totalItems={pagination.totalItems}
          onFilterChange={updateFilter}
        />

        {error && (
          <div className="mb-6 whitespace-pre-line rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-red-700">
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

      <Toast
        message={toast.message}
        type={toast.type}
        onClose={() => setToast({ message: '', type: 'success' })}
      />
    </main>
  );
};

export default HomePage;
