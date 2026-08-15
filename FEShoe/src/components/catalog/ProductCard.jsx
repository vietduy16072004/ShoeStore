import { ShoppingBag, ShoppingCart } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { formatCurrency } from '../../utils/formatCurrency';

const ProductCard = ({ product, onAddToCart, onBuyNow }) => {
  const navigate = useNavigate();
  const openProductDetail = () => navigate(`/products/${product.id}`);

  return (
    <article
      role="link"
      tabIndex="0"
      onClick={openProductDetail}
      onKeyDown={(event) => {
        if (event.target === event.currentTarget && (event.key === 'Enter' || event.key === ' ')) {
          event.preventDefault();
          openProductDetail();
        }
      }}
      className="group cursor-pointer overflow-hidden rounded-lg border border-slate-200 bg-white transition hover:-translate-y-0.5 hover:border-slate-300 hover:shadow-lg focus:outline-none focus:ring-2 focus:ring-slate-950/20"
    >
      <div className="aspect-[4/3] overflow-hidden bg-slate-100">
        {product.imageUrl ? (
          <img src={product.imageUrl} alt={product.name} className="h-full w-full object-cover transition duration-300 group-hover:scale-[1.02]" loading="lazy" />
        ) : (
          <div className="flex h-full w-full items-center justify-center text-slate-400">
            <ShoppingBag className="h-12 w-12" />
          </div>
        )}
      </div>

      <div className="p-5">
        <div className="mb-3 flex items-center justify-between gap-3 text-xs font-semibold uppercase tracking-wide text-slate-500">
          <span className="truncate">{product.brandName}</span>
          <span className="truncate">{product.categoryName}</span>
        </div>

        <h3 className="line-clamp-2 min-h-14 text-lg font-bold leading-7 text-slate-950">{product.name}</h3>

        <div className="mt-4 flex items-end justify-between gap-3">
          <div>
            <p className="text-xl font-black text-slate-950">{formatCurrency(product.finalPrice)}</p>
            {product.discountPercent > 0 && <p className="mt-1 text-sm text-slate-500 line-through">{formatCurrency(product.originalPrice)}</p>}
          </div>
          {product.discountPercent > 0 && <span className="rounded-lg bg-emerald-100 px-3 py-1 text-sm font-bold text-emerald-700">-{product.discountPercent}%</span>}
        </div>

        <div className={`mt-5 grid gap-2 ${onAddToCart ? 'grid-cols-2' : 'grid-cols-1'}`}>
          <button
            type="button"
            onClick={(event) => {
              event.stopPropagation();
              onBuyNow?.(product);
            }}
            className="flex h-11 items-center justify-center gap-2 rounded-lg bg-slate-950 px-3 text-sm font-bold text-white transition hover:bg-slate-800"
          >
            <ShoppingBag className="h-4 w-4" />
            Mua ngay
          </button>

          {onAddToCart && (
            <button
              type="button"
              onClick={(event) => {
                event.stopPropagation();
                onAddToCart(product);
              }}
              className="flex h-11 items-center justify-center gap-2 rounded-lg border border-slate-300 bg-white px-3 text-sm font-bold text-slate-800 transition hover:border-slate-950"
            >
              <ShoppingCart className="h-4 w-4" />
              Thêm giỏ
            </button>
          )}
        </div>
      </div>
    </article>
  );
};

export default ProductCard;
