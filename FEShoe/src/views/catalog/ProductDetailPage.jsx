import { ArrowLeft, BadgePercent, ImageOff, Minus, PackageCheck, Plus, ShoppingBag, ShoppingCart, Truck } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { addToCart } from '../../api/cartApi';
import { getProductById } from '../../api/productApi';
import { buildAssetUrl } from '../../api/request';
import CatalogFooter from '../../components/catalog/CatalogFooter';
import CatalogHeader from '../../components/catalog/CatalogHeader';
import ProductComments from '../../components/catalog/ProductComments';
import Toast from '../../components/toast/Toast';
import { getAuthUser } from '../../utils/authStorage';
import { saveBuyNowItem } from '../../utils/buyNowStorage';
import { formatCurrency } from '../../utils/formatCurrency';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null && value !== '');

const normalizeOption = (item, idKeys, nameKeys) => ({
  id: valueOf(item, ...idKeys),
  name: valueOf(item, ...nameKeys),
});

const normalizeDetail = (item) => ({
  id: valueOf(item, 'productDetail_Id', 'ProductDetail_Id'),
  sizeId: valueOf(item, 'size_Id', 'Size_Id'),
  variantId: valueOf(item, 'variants_Id', 'Variants_Id'),
  quantity: Number(valueOf(item, 'quantity', 'Quantity') || 0),
});

const normalizeImage = (image) => ({
  id: valueOf(image, 'productImage_Id', 'ProductImage_Id', 'id', 'Id'),
  url: buildAssetUrl(valueOf(image, 'imageUrl', 'ImageUrl', 'url', 'Url')),
  order: Number(valueOf(image, 'displayOrder', 'DisplayOrder') || 0),
});

const ProductDetailPage = () => {
  const { productId } = useParams();
  const navigate = useNavigate();
  const [product, setProduct] = useState(null);
  const [selectedImage, setSelectedImage] = useState('');
  const [sizeId, setSizeId] = useState('');
  const [variantId, setVariantId] = useState('');
  const [quantity, setQuantity] = useState(1);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [toast, setToast] = useState({ message: '', type: 'success' });

  useEffect(() => {
    let ignore = false;

    const loadProduct = async () => {
      setLoading(true);
      setProduct(null);
      setSelectedImage('');
      setSizeId('');
      setVariantId('');
      setQuantity(1);

      try {
        const data = await getProductById(productId);
        if (!ignore) setProduct(data);
      } catch (error) {
        if (!ignore) setToast({ message: error.message || 'Không tải được chi tiết sản phẩm.', type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadProduct();

    return () => {
      ignore = true;
    };
  }, [productId]);

  const productName = valueOf(product, 'product_Name', 'Product_Name') || 'Sản phẩm';
  const brandName = valueOf(product, 'brand_Name', 'Brand_Name') || 'Thương hiệu';
  const categoryName = valueOf(product, 'category_Name', 'Category_Name') || 'Loại giày';
  const description = valueOf(product, 'description', 'Description') || 'Sản phẩm chưa có mô tả.';
  const originalPrice = Number(valueOf(product, 'price', 'Price') || 0);
  const finalPrice = Number(valueOf(product, 'finalPrice', 'FinalPrice') || originalPrice);
  const discount = Number(valueOf(product, 'discount', 'Discount') || 0);

  const images = useMemo(() => {
    const displayImages = (valueOf(product, 'displayImages', 'DisplayImages') || []).map(normalizeImage).filter((image) => image.url);
    const mainImage = buildAssetUrl(valueOf(product, 'imageUrl', 'ImageUrl'));
    const allImages = mainImage ? [{ id: 'main', url: mainImage, order: 0 }, ...displayImages] : displayImages;

    return allImages.filter((image, index, source) => source.findIndex((item) => item.url === image.url) === index).sort((a, b) => a.order - b.order);
  }, [product]);

  const activeImage = images.some((image) => image.url === selectedImage) ? selectedImage : images[0]?.url || '';

  const sizes = useMemo(
    () => (valueOf(product, 'availableSizes', 'AvailableSizes') || []).map((item) => normalizeOption(item, ['size_Id', 'Size_Id'], ['size_Name', 'Size_Name'])).filter((item) => item.id),
    [product],
  );

  const variants = useMemo(
    () =>
      (valueOf(product, 'availableVariants', 'AvailableVariants') || [])
        .map((item) => normalizeOption(item, ['variants_Id', 'Variants_Id'], ['variants_Name', 'Variants_Name']))
        .filter((item) => item.id),
    [product],
  );

  const details = useMemo(() => (valueOf(product, 'productDetailsJson', 'ProductDetailsJson') || []).map(normalizeDetail), [product]);

  const selectedDetail = useMemo(
    () => details.find((detail) => String(detail.sizeId) === String(sizeId) && String(detail.variantId) === String(variantId)),
    [details, sizeId, variantId],
  );

  const stockQuantity = selectedDetail?.quantity ?? null;
  const hasAttributes = sizes.length > 0 && variants.length > 0 && details.length > 0;
  const hasAnyStock = details.some((detail) => detail.quantity > 0);
  const canSubmit = Boolean(hasAttributes && hasAnyStock && selectedDetail && stockQuantity > 0 && Number(quantity) > 0);

  const hasVariantForSize = (nextVariantId) => {
    if (!sizeId) return true;
    return details.some((detail) => String(detail.sizeId) === String(sizeId) && String(detail.variantId) === String(nextVariantId) && detail.quantity > 0);
  };

  const hasSizeForVariant = (nextSizeId) => {
    if (!variantId) return true;
    return details.some((detail) => String(detail.sizeId) === String(nextSizeId) && String(detail.variantId) === String(variantId) && detail.quantity > 0);
  };

  const updateQuantity = (nextQuantity) => {
    const nextValue = Math.max(1, Number(nextQuantity) || 1);
    setQuantity(stockQuantity ? Math.min(nextValue, stockQuantity) : nextValue);
  };

  const handleAddToCart = async () => {
    if (!getAuthUser()?.token) {
      navigate('/login');
      return;
    }

    if (!hasAttributes) {
      setToast({ message: 'Sản phẩm này chưa có size/màu để thêm vào giỏ hàng.', type: 'error' });
      return;
    }

    if (!hasAnyStock) {
      setToast({ message: 'Sản phẩm này hiện không còn hàng.', type: 'error' });
      return;
    }

    if (!canSubmit) {
      setToast({ message: 'Vui lòng chọn size, màu và số lượng hợp lệ.', type: 'error' });
      return;
    }

    setSaving(true);

    try {
      await addToCart({
        productId,
        sizeId,
        variantId,
        quantity,
      });
      setToast({ message: 'Đã thêm sản phẩm vào giỏ hàng.', type: 'success' });
    } catch (error) {
      setToast({ message: error.message || 'Không thể thêm sản phẩm vào giỏ hàng.', type: 'error' });
    } finally {
      setSaving(false);
    }
  };

  const handleBuyNow = () => {
    if (!hasAttributes) {
      setToast({ message: 'Sản phẩm này chưa có size/màu để mua.', type: 'error' });
      return;
    }

    if (!hasAnyStock) {
      setToast({ message: 'Sản phẩm này hiện không còn hàng.', type: 'error' });
      return;
    }

    if (!canSubmit) {
      setToast({ message: 'Vui lòng chọn size, màu và số lượng hợp lệ.', type: 'error' });
      return;
    }

    const selectedSize = sizes.find((size) => String(size.id) === String(sizeId));
    const selectedVariant = variants.find((variant) => String(variant.id) === String(variantId));

    saveBuyNowItem({
      productDetailId: selectedDetail.id,
      productId: Number(productId),
      productName,
      imageUrl: activeImage,
      sizeName: selectedSize?.name || '',
      variantName: selectedVariant?.name || '',
      quantity: Number(quantity),
      unitPrice: finalPrice,
      totalPrice: finalPrice * Number(quantity),
    });
    navigate('/checkout?mode=buy-now');
  };

  return (
    <main className="min-h-screen bg-slate-50 text-slate-950">
      <CatalogHeader />

      <section className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
        <Link to="/" className="mb-6 inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-4 py-2 text-sm font-bold text-slate-700 transition hover:border-slate-950">
          <ArrowLeft className="h-4 w-4" />
          Quay lại trang chủ
        </Link>

        {loading ? (
          <div className="grid gap-8 lg:grid-cols-[1.05fr_0.95fr]">
            <div className="h-[560px] animate-pulse rounded-lg bg-white" />
            <div className="h-[560px] animate-pulse rounded-lg bg-white" />
          </div>
        ) : (
          <>
            <div className="grid gap-8 lg:grid-cols-[1.05fr_0.95fr]">
              <div className="grid gap-4 sm:grid-cols-[92px_1fr]">
                <div className="order-2 flex gap-3 overflow-x-auto sm:order-1 sm:flex-col sm:overflow-visible">
                  {images.length ? (
                    images.map((image) => (
                      <button
                        key={`${image.id}-${image.url}`}
                        type="button"
                        onClick={() => setSelectedImage(image.url)}
                        className={`h-20 w-20 shrink-0 overflow-hidden rounded-lg border bg-white p-1 transition ${
                          activeImage === image.url ? 'border-slate-950 ring-2 ring-slate-950/10' : 'border-slate-200 hover:border-slate-400'
                        }`}
                      >
                        <img src={image.url} alt={productName} className="h-full w-full rounded-md object-cover" onError={(event) => event.currentTarget.closest('button')?.classList.add('hidden')} />
                      </button>
                    ))
                  ) : (
                    <div className="flex h-20 w-20 items-center justify-center rounded-lg border border-slate-200 bg-white text-slate-400">
                      <ImageOff className="h-6 w-6" />
                    </div>
                  )}
                </div>

                <div className="order-1 flex aspect-square items-center justify-center overflow-hidden rounded-lg border border-slate-200 bg-white sm:order-2">
                  {activeImage ? <img key={`${productId}-${activeImage}`} src={activeImage} alt={productName} className="h-full w-full object-contain p-6" /> : <ImageOff className="h-16 w-16 text-slate-300" />}
                </div>
              </div>

              <div className="self-start rounded-lg border border-slate-200 bg-white p-5">
                <div className="mb-4 flex flex-wrap items-center gap-2">
                  <span className="rounded-md bg-emerald-100 px-2.5 py-1 text-xs font-black text-emerald-700">{hasAnyStock ? 'Đang bán' : 'Hết hàng'}</span>
                  {discount > 0 && (
                    <span className="inline-flex items-center gap-1 rounded-md bg-red-100 px-2.5 py-1 text-xs font-black text-red-700">
                      <BadgePercent className="h-3.5 w-3.5" />
                      Giảm {discount}%
                    </span>
                  )}
                </div>

                <div className="border-b border-slate-200 pb-4">
                  <h1 className="text-2xl font-black leading-tight text-slate-950 sm:text-3xl">{productName}</h1>
                  <div className="mt-3 flex flex-wrap gap-2 text-xs font-bold text-slate-700">
                    <span className="rounded-md bg-slate-100 px-2.5 py-1.5">Thương hiệu: {brandName}</span>
                    <span className="rounded-md bg-slate-100 px-2.5 py-1.5">Loại giày: {categoryName}</span>
                  </div>
                </div>

                <div className="mt-4 flex flex-wrap items-end gap-3">
                  <p className="text-2xl font-black text-red-600 sm:text-3xl">{formatCurrency(finalPrice)}</p>
                  {finalPrice < originalPrice && <p className="pb-0.5 text-sm font-semibold text-slate-400 line-through">{formatCurrency(originalPrice)}</p>}
                </div>

                {!hasAttributes && (
                  <div className="mt-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold text-red-700">
                    Sản phẩm này chưa có cấu hình size/màu nên chưa thể thêm vào giỏ hàng.
                  </div>
                )}

                {hasAttributes && !hasAnyStock && (
                  <div className="mt-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm font-semibold text-red-700">Sản phẩm này hiện không còn hàng.</div>
                )}

                <div className="mt-5 space-y-4">
                  <div>
                    <span className="mb-2 block text-sm font-black text-slate-800">Màu sắc</span>
                    <div className="flex flex-wrap gap-2">
                      {variants.map((variant) => {
                        const disabled = !hasVariantForSize(variant.id);

                        return (
                          <button
                            key={variant.id}
                            type="button"
                            disabled={disabled}
                            onClick={() => setVariantId(variant.id)}
                            className={`h-10 rounded-lg border px-3.5 text-sm font-bold transition disabled:cursor-not-allowed disabled:opacity-40 ${
                              String(variantId) === String(variant.id) ? 'border-slate-950 bg-slate-950 text-white' : 'border-slate-300 bg-white text-slate-700 hover:border-slate-950'
                            }`}
                          >
                            {variant.name}
                          </button>
                        );
                      })}
                    </div>
                  </div>

                  <div>
                    <span className="mb-2 block text-sm font-black text-slate-800">Size</span>
                    <div className="flex flex-wrap gap-2">
                      {sizes.map((size) => {
                        const disabled = !hasSizeForVariant(size.id);

                        return (
                          <button
                            key={size.id}
                            type="button"
                            disabled={disabled}
                            onClick={() => setSizeId(size.id)}
                            className={`h-10 min-w-11 rounded-lg border px-3.5 text-sm font-bold transition disabled:cursor-not-allowed disabled:opacity-40 ${
                              String(sizeId) === String(size.id) ? 'border-indigo-600 bg-indigo-50 text-indigo-700' : 'border-slate-300 bg-white text-slate-700 hover:border-slate-950'
                            }`}
                          >
                            {size.name}
                          </button>
                        );
                      })}
                    </div>
                  </div>

                  <div className="flex flex-col gap-3 rounded-lg border border-slate-200 bg-slate-50 p-3 sm:flex-row sm:items-center sm:justify-between">
                    <div>
                      <span className="mb-1 block text-sm font-black text-slate-800">Số lượng</span>
                      <div className="flex items-center gap-2 text-sm font-bold">
                        <PackageCheck className="h-4 w-4 text-emerald-600" />
                        {sizeId && variantId ? (
                          selectedDetail ? (
                            <span className={stockQuantity > 0 ? 'rounded-md bg-emerald-100 px-2.5 py-1 text-emerald-700' : 'rounded-md bg-red-100 px-2.5 py-1 text-red-700'}>Trong kho: {stockQuantity}</span>
                          ) : (
                            <span className="rounded-md bg-red-100 px-2.5 py-1 text-red-700">Không có cấu hình này</span>
                          )
                        ) : (
                          <span className="rounded-md bg-slate-200 px-2.5 py-1 text-slate-600">Chọn size và màu</span>
                        )}
                      </div>
                    </div>

                    <div className="inline-flex h-11 w-max overflow-hidden rounded-lg border border-slate-300 bg-white">
                      <button type="button" onClick={() => updateQuantity(quantity - 1)} disabled={quantity <= 1} className="flex w-12 items-center justify-center text-slate-700 transition hover:bg-slate-100 disabled:opacity-40">
                        <Minus className="h-4 w-4" />
                      </button>
                      <input
                        type="number"
                        min="1"
                        max={stockQuantity || undefined}
                        value={quantity}
                        onChange={(event) => updateQuantity(event.target.value)}
                        className="w-16 border-x border-slate-300 text-center font-black outline-none"
                      />
                      <button
                        type="button"
                        onClick={() => updateQuantity(quantity + 1)}
                        disabled={stockQuantity !== null && quantity >= stockQuantity}
                        className="flex w-12 items-center justify-center text-slate-700 transition hover:bg-slate-100 disabled:opacity-40"
                      >
                        <Plus className="h-4 w-4" />
                      </button>
                    </div>
                  </div>

                  <div className="grid gap-3 sm:grid-cols-2">
                    <button
                      type="button"
                      onClick={handleBuyNow}
                      disabled={!canSubmit}
                      className="flex h-12 items-center justify-center gap-2 rounded-lg bg-slate-950 px-5 text-sm font-black uppercase text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-50"
                    >
                      <ShoppingBag className="h-5 w-5" />
                      Mua ngay
                    </button>
                    <button
                      type="button"
                      onClick={handleAddToCart}
                      disabled={saving || !hasAttributes || !hasAnyStock}
                      className="flex h-12 items-center justify-center gap-2 rounded-lg border border-red-300 bg-white px-5 text-sm font-black uppercase text-red-600 transition hover:bg-red-50 disabled:cursor-not-allowed disabled:opacity-50"
                    >
                      <ShoppingCart className="h-5 w-5" />
                      {saving ? 'Đang thêm...' : 'Thêm vào giỏ'}
                    </button>
                  </div>

                  <div className="flex items-center gap-2 rounded-lg bg-slate-100 px-4 py-3 text-sm font-semibold text-slate-600">
                    <Truck className="h-4 w-4 text-slate-500" />
                    Kiểm tra đúng size và màu trước khi thêm vào giỏ hàng.
                  </div>
                </div>
              </div>
            </div>

            <section className="mt-8 rounded-lg border border-slate-200 bg-white p-6">
              <h2 className="text-xl font-black text-slate-950">Mô tả sản phẩm</h2>
              <p className="mt-4 max-w-none whitespace-pre-line text-base leading-8 text-slate-700">{description}</p>
            </section>

            <ProductComments productId={productId} onToast={setToast} />
          </>
        )}
      </section>

      <CatalogFooter />

      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'success' })} />
    </main>
  );
};

export default ProductDetailPage;
