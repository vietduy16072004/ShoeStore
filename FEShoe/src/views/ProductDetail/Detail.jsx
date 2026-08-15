import { ArrowLeft } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import Toast from '../../components/toast/Toast';
import { getProductDetailById } from '../../api/productDetailApi';
import { buildAssetUrl } from '../../api/request';
import { formatCurrency } from '../../utils/formatCurrency';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null);

const Detail = () => {
  const { detailId } = useParams();
  const [detail, setDetail] = useState(null);
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  useEffect(() => {
    let ignore = false;

    const loadDetail = async () => {
      setLoading(true);

      try {
        const data = await getProductDetailById(detailId);
        if (!ignore) setDetail(data);
      } catch (error) {
        if (!ignore) setToast({ message: error.message, type: 'error' });
      } finally {
        if (!ignore) setLoading(false);
      }
    };

    loadDetail();

    return () => {
      ignore = true;
    };
  }, [detailId]);

  const productId = valueOf(detail, 'product_Id', 'Product_Id');
  const images = valueOf(detail, 'productImages', 'ProductImages') || [];

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <Link to={productId ? `/admin/products/${productId}/details` : '/admin/products'} className="mb-5 inline-flex items-center gap-2 text-sm font-bold text-slate-600 hover:text-slate-950">
        <ArrowLeft className="h-4 w-4" />
        Quay lại danh sách chi tiết
      </Link>

      <div className="rounded-lg border border-slate-200 bg-white p-6 shadow-sm">
        <p className="text-sm font-semibold uppercase tracking-wide text-slate-500">Chi tiết cấu hình</p>
        <h1 className="mt-1 text-3xl font-black">{valueOf(detail, 'product_Name', 'Product_Name') || `Chi tiết #${detailId}`}</h1>

        {loading ? (
          <div className="mt-6 h-40 animate-pulse rounded-lg bg-slate-100" />
        ) : (
          <>
            <dl className="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
              <div className="rounded-lg border border-slate-200 p-4">
                <dt className="text-xs font-bold uppercase text-slate-500">Size</dt>
                <dd className="mt-1 font-black">{valueOf(detail, 'size_Name', 'Size_Name')}</dd>
              </div>
              <div className="rounded-lg border border-slate-200 p-4">
                <dt className="text-xs font-bold uppercase text-slate-500">Màu</dt>
                <dd className="mt-1 font-black">{valueOf(detail, 'variants_Name', 'Variants_Name')}</dd>
              </div>
              <div className="rounded-lg border border-slate-200 p-4">
                <dt className="text-xs font-bold uppercase text-slate-500">Số lượng</dt>
                <dd className="mt-1 font-black">{valueOf(detail, 'quantity', 'Quantity')}</dd>
              </div>
              <div className="rounded-lg border border-slate-200 p-4">
                <dt className="text-xs font-bold uppercase text-slate-500">Giá</dt>
                <dd className="mt-1 font-black">{formatCurrency(valueOf(detail, 'price', 'Price'))}</dd>
              </div>
            </dl>

            <div className="mt-6">
              <h2 className="mb-3 text-lg font-black">Ảnh chi tiết</h2>
              <div className="grid gap-4 sm:grid-cols-3">
                {images.length ? (
                  images.map((image) => (
                    <img key={image.productImage_Id || image.ProductImage_Id} src={buildAssetUrl(image.imageUrl || image.ImageUrl)} alt="" className="aspect-square rounded-lg border border-slate-200 object-cover" />
                  ))
                ) : (
                  <p className="text-sm font-semibold text-slate-500">Chưa có ảnh chi tiết.</p>
                )}
              </div>
            </div>
          </>
        )}
      </div>
    </section>
  );
};

export default Detail;
