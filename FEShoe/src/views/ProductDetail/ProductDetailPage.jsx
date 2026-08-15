import { ArrowLeft, Edit, Eye, ImageOff, Plus, Trash2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import Toast from '../../components/toast/Toast';
import { getSizes } from '../../api/sizeApi';
import { getVariants } from '../../api/variantApi';
import { getProductById } from '../../api/productApi';
import { deleteProductDetail, getProductDetailsByProductId } from '../../api/productDetailApi';
import { buildAssetUrl } from '../../api/request';
import { formatCurrency } from '../../utils/formatCurrency';
import CreateProductDetailModal from './_CreateProductDetailModal';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const normalizeDetail = (detail) => ({
  id: valueOf(detail, 'productDetail_Id', 'ProductDetail_Id'),
  productId: valueOf(detail, 'product_Id', 'Product_Id'),
  sizeName: valueOf(detail, 'size_Name', 'Size_Name'),
  variantName: valueOf(detail, 'variants_Name', 'Variants_Name'),
  quantity: valueOf(detail, 'quantity', 'Quantity') || 0,
  images: valueOf(detail, 'productImages', 'ProductImages') || [],
});

const ProductDetailPage = () => {
  const { productId } = useParams();
  const navigate = useNavigate();
  const [product, setProduct] = useState(null);
  const [details, setDetails] = useState([]);
  const [sizes, setSizes] = useState([]);
  const [variants, setVariants] = useState([]);
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState({ message: '', type: 'error' });
  const [createOpen, setCreateOpen] = useState(false);

  useEffect(() => {
    let ignore = false;

    const loadPage = async () => {
      setLoading(true);

      try {
        const [productData, detailData, sizeData, variantData] = await Promise.all([
          getProductById(productId),
          getProductDetailsByProductId(productId),
          getSizes(),
          getVariants(),
        ]);

        if (!ignore) {
          setProduct(productData);
          setDetails((detailData || []).map(normalizeDetail));
          setSizes(sizeData || []);
          setVariants(variantData || []);
        }
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadPage();

    return () => {
      ignore = true;
    };
  }, [productId]);

  const reload = async () => {
    setCreateOpen(false);
    const detailData = await getProductDetailsByProductId(productId);
    setDetails((detailData || []).map(normalizeDetail));
  };

  const handleDelete = async (detail) => {
    if (!window.confirm(`Xóa chi tiết size ${detail.sizeName} - ${detail.variantName}?`)) return;

    try {
      await deleteProductDetail(detail.id);
      setToast({ message: 'Đã xóa chi tiết sản phẩm.', type: 'success' });
      reload();
    } catch (error) {
      setToast({ message: error.message, type: 'error' });
    }
  };

  const productName = valueOf(product, 'product_Name', 'Product_Name') || `Sản phẩm #${productId}`;
  const brandName = valueOf(product, 'brand_Name', 'Brand_Name');
  const categoryName = valueOf(product, 'category_Name', 'Category_Name');
  const price = valueOf(product, 'price', 'Price');
  const finalPrice = valueOf(product, 'finalPrice', 'FinalPrice');
  const discount = valueOf(product, 'discount', 'Discount') || 0;
  const description = valueOf(product, 'description', 'Description');

  return (
    <section className="mx-auto max-w-7xl">
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <div className="mb-8 flex flex-col gap-6 rounded-[2rem] border border-slate-100 bg-white p-6 shadow-sm lg:flex-row lg:items-end lg:justify-between lg:p-8">
        <div className="flex flex-col gap-5 sm:flex-row sm:items-center">
          <Link to="/admin/products" className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-slate-50 text-slate-400 transition hover:text-indigo-600">
            <ArrowLeft className="h-5 w-5" />
          </Link>

          <div>
            <h1 className="text-2xl font-black uppercase leading-none tracking-normal text-slate-950 sm:text-3xl">{productName}</h1>

            <div className="mt-3 flex flex-wrap items-center gap-x-3 gap-y-2 text-[11px] font-bold uppercase tracking-wide text-slate-400">
              {brandName && <span className="text-indigo-600">{brandName}</span>}
              {brandName && categoryName && <span className="h-1 w-1 rounded-full bg-slate-300" />}
              {categoryName && <span>{categoryName}</span>}
              <span className="h-1 w-1 rounded-full bg-slate-300" />
              <span>Giá gốc: {formatCurrency(price)}</span>
              {Number(discount) > 0 && <span className="text-red-500">Giảm: {discount}%</span>}
              <span className="h-1 w-1 rounded-full bg-slate-300" />
              <span className="text-slate-950">Giá bán: {formatCurrency(finalPrice)}</span>
            </div>

            {description && <p className="mt-2 max-w-2xl truncate text-xs italic text-slate-400">{description}</p>}
          </div>
        </div>

        <button onClick={() => setCreateOpen(true)} className="inline-flex h-12 items-center justify-center gap-2 rounded-2xl bg-indigo-600 px-6 text-xs font-black uppercase tracking-wide text-white shadow-lg transition hover:bg-indigo-700">
          <Plus className="h-4 w-4" />
          Thêm cấu hình mới
        </button>
      </div>

      {loading ? (
        <div className="grid grid-cols-1 gap-8 md:grid-cols-2 xl:grid-cols-3">
          {[1, 2, 3].map((item) => (
            <div key={item} className="h-96 animate-pulse rounded-[2.5rem] bg-white shadow-sm" />
          ))}
        </div>
      ) : details.length ? (
        <div className="grid grid-cols-1 gap-8 md:grid-cols-2 xl:grid-cols-3">
          {details.map((detail) => {
            const firstImage = detail.images[0];
            const firstImageUrl = buildAssetUrl(firstImage?.imageUrl || firstImage?.ImageUrl);

            return (
              <article key={detail.id} className="group overflow-hidden rounded-[2.5rem] bg-white shadow-xl">
                <div className="relative h-64 overflow-hidden bg-slate-100">
                  {firstImageUrl ? (
                    <img src={firstImageUrl} alt={`${productName} ${detail.sizeName}`} className="h-full w-full object-cover transition duration-500 group-hover:scale-105" />
                  ) : (
                    <div className="flex h-full w-full flex-col items-center justify-center gap-3 text-slate-400">
                      <ImageOff className="h-10 w-10" />
                      <span className="text-xs font-black uppercase tracking-wide">Chưa có ảnh</span>
                    </div>
                  )}
                </div>

                <div className="p-7">
                  <div className="mb-4 flex items-center justify-between gap-4">
                    <span className="text-xl font-black text-slate-950">{detail.sizeName}</span>
                    <span className="truncate text-sm font-black uppercase text-indigo-600">{detail.variantName}</span>
                  </div>

                  <div className="mb-6 flex items-center justify-between rounded-2xl bg-slate-50 p-4">
                    <span className="text-[10px] font-black uppercase tracking-widest text-slate-400">Số lượng tồn kho</span>
                    <span className={`text-lg font-black ${Number(detail.quantity) > 0 ? 'text-emerald-600' : 'text-red-600'}`}>{detail.quantity}</span>
                  </div>

                  <div className="flex gap-3">
                    <button type="button" onClick={() => navigate(`/admin/product-details/${detail.id}/edit`)} className="inline-flex flex-1 items-center justify-center gap-2 rounded-xl bg-slate-950 py-3 text-[10px] font-black uppercase text-white transition hover:bg-slate-800">
                      <Edit className="h-4 w-4" />
                      Sửa
                    </button>
                    <button type="button" title="Xem chi tiết" onClick={() => navigate(`/admin/product-details/${detail.id}`)} className="rounded-xl border border-slate-200 px-4 text-slate-600 transition hover:border-slate-950 hover:text-slate-950">
                      <Eye className="h-4 w-4" />
                    </button>
                    <button type="button" title="Xóa" onClick={() => handleDelete(detail)} className="rounded-xl px-4 text-red-500 transition hover:bg-red-50">
                      <Trash2 className="h-4 w-4" />
                    </button>
                  </div>
                </div>
              </article>
            );
          })}
        </div>
      ) : (
        <div className="rounded-[2rem] border border-dashed border-slate-200 bg-white p-10 text-center">
          <p className="text-sm font-bold text-slate-500">Sản phẩm chưa có chi tiết size/màu.</p>
          <button onClick={() => setCreateOpen(true)} className="mt-5 inline-flex h-11 items-center gap-2 rounded-2xl bg-indigo-600 px-5 text-xs font-black uppercase tracking-wide text-white hover:bg-indigo-700">
            <Plus className="h-4 w-4" />
            Thêm cấu hình mới
          </button>
        </div>
      )}

      {createOpen && <CreateProductDetailModal productId={productId} sizes={sizes} variants={variants} onClose={() => setCreateOpen(false)} onSaved={reload} />}
    </section>
  );
};

export default ProductDetailPage;
