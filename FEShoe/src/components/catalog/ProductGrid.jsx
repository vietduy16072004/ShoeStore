import { ShoppingBag } from 'lucide-react';
import { PAGE_SIZE } from '../../hooks/useCatalogProducts';
import ProductCard from './ProductCard';

const ProductGridSkeleton = () => (
  <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
    {Array.from({ length: PAGE_SIZE }).map((_, index) => (
      <div key={index} className="h-96 animate-pulse rounded-lg border border-slate-200 bg-white" />
    ))}
  </div>
);

const ProductEmptyState = () => (
  <div className="rounded-lg border border-slate-200 bg-white px-6 py-14 text-center">
    <ShoppingBag className="mx-auto h-12 w-12 text-slate-300" />
    <h3 className="mt-4 text-lg font-bold text-slate-950">Không có sản phẩm phù hợp</h3>
    <p className="mt-2 text-sm text-slate-600">Hãy thử thay đổi từ khóa hoặc khoảng giá.</p>
  </div>
);

const ProductGrid = ({ products, loading, onAddToCart, onBuyNow }) => {
  if (loading) return <ProductGridSkeleton />;
  if (!products.length) return <ProductEmptyState />;

  return (
    <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
      {products.map((product) => (
        <ProductCard key={product.id} product={product} onAddToCart={onAddToCart} onBuyNow={onBuyNow} />
      ))}
    </div>
  );
};

export default ProductGrid;
