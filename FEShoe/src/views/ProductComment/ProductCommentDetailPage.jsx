import { ArrowLeft, ImageOff, MessageSquareText, Send, Trash2, UserRound } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import {
  deleteProductComment,
  getProductComments,
  markProductCommentAsRead,
  replyToProductComment,
} from '../../api/productCommentApi';
import { getProductById } from '../../api/productApi';
import { buildAssetUrl } from '../../api/request';
import Toast from '../../components/toast/Toast';
import { formatCurrency } from '../../utils/formatCurrency';

const valueOf = (source, ...keys) => keys.map((key) => source?.[key]).find((value) => value !== undefined && value !== null && value !== '');

const formatDateTime = (value) => {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';

  return new Intl.DateTimeFormat('vi-VN', {
    hour: '2-digit',
    minute: '2-digit',
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  }).format(date);
};

const normalizeProduct = (product) => ({
  id: valueOf(product, 'product_Id', 'Product_Id'),
  name: valueOf(product, 'product_Name', 'Product_Name') || 'Sản phẩm',
  brandName: valueOf(product, 'brand_Name', 'Brand_Name') || 'Thương hiệu',
  categoryName: valueOf(product, 'category_Name', 'Category_Name') || 'Loại giày',
  imageUrl: buildAssetUrl(valueOf(product, 'imageUrl', 'ImageUrl')),
  price: Number(valueOf(product, 'finalPrice', 'FinalPrice') || valueOf(product, 'price', 'Price') || 0),
  status: valueOf(product, 'status', 'Status') || '',
  description: valueOf(product, 'description', 'Description') || '',
});

const normalizeComment = (comment) => ({
  id: valueOf(comment, 'comment_Id', 'Comment_Id'),
  fullname: valueOf(comment, 'fullname', 'Fullname') || 'Khách hàng',
  userId: valueOf(comment, 'user_Id', 'User_Id'),
  role: valueOf(comment, 'role', 'Role') || 'Customer',
  comment: valueOf(comment, 'comment', 'Comment') || '',
  createdAt: valueOf(comment, 'createdAt', 'CreatedAt'),
  isRead: Boolean(valueOf(comment, 'isRead', 'IsRead')),
  replies: (valueOf(comment, 'replies', 'Replies') || []).map((reply) => ({
    id: valueOf(reply, 'comment_Id', 'Comment_Id'),
    fullname: valueOf(reply, 'fullname', 'Fullname') || 'Quản trị viên',
    role: valueOf(reply, 'role', 'Role') || 'Admin',
    comment: valueOf(reply, 'comment', 'Comment') || '',
    createdAt: valueOf(reply, 'createdAt', 'CreatedAt'),
  })),
});

const ProductCommentDetailPage = () => {
  const { productId } = useParams();
  const [product, setProduct] = useState(null);
  const [comments, setComments] = useState([]);
  const [replyDrafts, setReplyDrafts] = useState({});
  const [replyingId, setReplyingId] = useState(null);
  const [loading, setLoading] = useState(true);
  const [toast, setToast] = useState({ message: '', type: 'error' });

  const loadData = async () => {
    setLoading(true);

    try {
      const [productData, commentData] = await Promise.all([
        getProductById(productId),
        getProductComments(productId),
      ]);

      const normalizedComments = (commentData || []).map(normalizeComment);
      setProduct(normalizeProduct(productData));
      setComments(normalizedComments);

      const unreadIds = normalizedComments.filter((comment) => !comment.isRead).map((comment) => comment.id);
      if (unreadIds.length > 0) {
        await Promise.allSettled(unreadIds.map(markProductCommentAsRead));
        setComments((current) => current.map((comment) => ({ ...comment, isRead: true })));
      }
    } catch (error) {
      setToast({ message: error.message || 'Không tải được dữ liệu bình luận.', type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (productId) loadData();
  }, [productId]);

  const handleDelete = async (comment) => {
    if (!window.confirm('Xóa bình luận này?')) return;

    try {
      await deleteProductComment(comment.id);
      setToast({ message: 'Đã xóa bình luận.', type: 'success' });
      await loadData();
    } catch (error) {
      setToast({ message: error.message || 'Không thể xóa bình luận.', type: 'error' });
    }
  };

  const handleDeleteReply = async (reply) => {
    if (!window.confirm('Xóa câu trả lời này?')) return;

    try {
      await deleteProductComment(reply.id);
      setToast({ message: 'Đã xóa câu trả lời.', type: 'success' });
      await loadData();
    } catch (error) {
      setToast({ message: error.message || 'Không thể xóa câu trả lời.', type: 'error' });
    }
  };

  const handleReply = async (commentId) => {
    const content = (replyDrafts[commentId] || '').trim();
    if (!content) {
      setToast({ message: 'Vui lòng nhập nội dung trả lời.', type: 'error' });
      return;
    }

    setReplyingId(commentId);

    try {
      await replyToProductComment({ parentId: commentId, comment: content });
      setReplyDrafts((current) => ({ ...current, [commentId]: '' }));
      setToast({ message: 'Đã trả lời bình luận.', type: 'success' });
      await loadData();
    } catch (error) {
      setToast({ message: error.message || 'Không thể trả lời bình luận.', type: 'error' });
    } finally {
      setReplyingId(null);
    }
  };

  const handleReplyKeyDown = (event, commentId) => {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      handleReply(commentId);
    }
  };

  return (
    <section>
      <Toast message={toast.message} type={toast.type} onClose={() => setToast({ message: '', type: 'error' })} />

      <Link to="/admin/comments" className="mb-5 inline-flex items-center gap-2 rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-black text-slate-700 transition hover:border-slate-950">
        <ArrowLeft className="h-4 w-4" />
        Quay lại danh sách
      </Link>

      {loading ? (
        <div className="rounded-lg border border-slate-200 bg-white p-8 text-center font-semibold text-slate-500">Đang tải bình luận...</div>
      ) : (
        <>
          <div className="mb-6 rounded-lg border border-slate-200 bg-white p-5 shadow-sm">
            <div className="flex flex-col gap-4 md:flex-row md:items-center">
              <div className="flex h-28 w-28 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-slate-100">
                {product?.imageUrl ? <img src={product.imageUrl} alt={product.name} className="h-full w-full object-cover" /> : <ImageOff className="h-8 w-8 text-slate-400" />}
              </div>
              <div className="min-w-0 flex-1">
                <p className="text-sm font-semibold uppercase tracking-wide text-slate-500">Sản phẩm</p>
                <h1 className="mt-1 text-3xl font-black text-slate-950">{product?.name}</h1>
                <div className="mt-3 flex flex-wrap gap-2 text-sm font-bold text-slate-700">
                  <span className="rounded-lg bg-slate-100 px-3 py-1.5">Thương hiệu: {product?.brandName}</span>
                  <span className="rounded-lg bg-slate-100 px-3 py-1.5">Loại giày: {product?.categoryName}</span>
                  <span className="rounded-lg bg-slate-100 px-3 py-1.5">Trạng thái: {product?.status}</span>
                </div>
                <p className="mt-3 text-xl font-black text-red-600">{formatCurrency(product?.price)}</p>
              </div>
              <div className="rounded-lg bg-indigo-50 px-4 py-3 text-center text-indigo-700">
                <MessageSquareText className="mx-auto h-5 w-5" />
                <p className="mt-1 text-2xl font-black">{comments.length}</p>
                <p className="text-xs font-black uppercase">Bình luận</p>
              </div>
            </div>
          </div>

          <div className="rounded-lg border border-slate-200 bg-white shadow-sm">
            <div className="border-b border-slate-200 px-5 py-4">
              <h2 className="text-xl font-black text-slate-950">Danh sách bình luận</h2>
            </div>

            {comments.length ? (
              <div className="divide-y divide-slate-200">
                {comments.map((comment) => (
                  <article key={comment.id} className="px-5 py-5">
                    <div className="flex flex-col gap-4 md:flex-row md:items-start md:justify-between">
                      <div className="min-w-0 flex-1">
                        <div className="mb-2 flex flex-wrap items-center gap-2">
                          <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-slate-100 text-slate-600">
                            <UserRound className="h-4 w-4" />
                          </span>
                          <div>
                            <p className="font-black text-slate-950">{comment.fullname}</p>
                            <p className="text-xs font-semibold text-slate-500">{formatDateTime(comment.createdAt)}</p>
                          </div>
                          {!comment.isRead && <span className="rounded-full bg-red-600 px-2 py-0.5 text-xs font-black text-white">Mới</span>}
                        </div>
                        <p className="whitespace-pre-line text-sm font-semibold leading-6 text-slate-700">{comment.comment}</p>
                      </div>
                      <button
                        type="button"
                        onClick={() => handleDelete(comment)}
                        className="inline-flex h-10 items-center justify-center gap-2 rounded-lg border border-red-200 px-3 text-sm font-black text-red-700 transition hover:bg-red-50 md:w-auto"
                      >
                        <Trash2 className="h-4 w-4" />
                        Xóa
                      </button>
                    </div>

                    {comment.replies.length > 0 && (
                      <div className="ml-4 mt-4 space-y-3 border-l-2 border-indigo-200 pl-4 md:ml-12">
                        {comment.replies.map((reply) => (
                          <div key={reply.id} className="flex gap-3 rounded-lg bg-indigo-50 p-3">
                            <div className="min-w-0 flex-1">
                              <div className="flex flex-wrap items-center gap-2">
                                <span className="font-black text-indigo-950">{reply.fullname}</span>
                                <span className="rounded-md bg-indigo-600 px-2 py-0.5 text-[11px] font-black uppercase text-white">
                                  Quản trị viên
                                </span>
                                <time className="text-xs font-semibold text-indigo-700">{formatDateTime(reply.createdAt)}</time>
                              </div>
                              <p className="mt-1 whitespace-pre-line text-sm font-semibold leading-6 text-slate-700">{reply.comment}</p>
                            </div>
                            <button
                              type="button"
                              title="Xóa câu trả lời"
                              onClick={() => handleDeleteReply(reply)}
                              className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg text-red-700 transition hover:bg-red-100"
                            >
                              <Trash2 className="h-4 w-4" />
                            </button>
                          </div>
                        ))}
                      </div>
                    )}

                    <div className="ml-0 mt-4 flex gap-2 md:ml-12">
                      <input
                        value={replyDrafts[comment.id] || ''}
                        onChange={(event) =>
                          setReplyDrafts((current) => ({ ...current, [comment.id]: event.target.value }))
                        }
                        onKeyDown={(event) => handleReplyKeyDown(event, comment.id)}
                        maxLength={500}
                        placeholder="Nhập câu trả lời cho khách hàng..."
                        className="h-10 min-w-0 flex-1 rounded-lg border border-slate-300 px-3 text-sm font-semibold outline-none transition focus:border-indigo-600"
                      />
                      <button
                        type="button"
                        onClick={() => handleReply(comment.id)}
                        disabled={replyingId === comment.id}
                        className="inline-flex h-10 shrink-0 items-center gap-2 rounded-lg bg-indigo-600 px-4 text-sm font-black text-white transition hover:bg-indigo-700 disabled:opacity-60"
                      >
                        <Send className="h-4 w-4" />
                        <span className="hidden sm:inline">{replyingId === comment.id ? 'Đang gửi' : 'Trả lời'}</span>
                      </button>
                    </div>
                  </article>
                ))}
              </div>
            ) : (
              <div className="px-5 py-10 text-center font-semibold text-slate-500">Sản phẩm này chưa có bình luận.</div>
            )}
          </div>
        </>
      )}
    </section>
  );
};

export default ProductCommentDetailPage;
