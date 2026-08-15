import { MessageCircle, Send, UserRound } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { createProductComment, getProductComments } from '../../api/productCommentApi';
import { getAuthUser } from '../../utils/authStorage';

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

const normalizeComment = (comment) => ({
  id: valueOf(comment, 'comment_Id', 'Comment_Id'),
  fullname: valueOf(comment, 'fullname', 'Fullname') || 'Khách hàng',
  role: valueOf(comment, 'role', 'Role') || 'Customer',
  comment: valueOf(comment, 'comment', 'Comment') || '',
  createdAt: valueOf(comment, 'createdAt', 'CreatedAt'),
  replies: (valueOf(comment, 'replies', 'Replies') || []).map(normalizeComment),
});

const ProductComments = ({ productId, onToast }) => {
  const [comments, setComments] = useState([]);
  const [content, setContent] = useState('');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [user, setUser] = useState(() => getAuthUser());

  const loadComments = async () => {
    setLoading(true);

    try {
      const data = await getProductComments(productId);
      setComments((data || []).map(normalizeComment));
    } catch (error) {
      onToast?.({ message: error.message || 'Không tải được bình luận.', type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (!productId) return;
    loadComments();
  }, [productId]);

  useEffect(() => {
    const syncUser = () => setUser(getAuthUser());

    window.addEventListener('auth-change', syncUser);
    window.addEventListener('storage', syncUser);

    return () => {
      window.removeEventListener('auth-change', syncUser);
      window.removeEventListener('storage', syncUser);
    };
  }, []);

  const handleSubmit = async (event) => {
    event.preventDefault();

    const trimmedContent = content.trim();
    if (!trimmedContent) {
      onToast?.({ message: 'Vui lòng nhập nội dung bình luận.', type: 'error' });
      return;
    }

    if (trimmedContent.length > 500) {
      onToast?.({ message: 'Bình luận tối đa 500 ký tự.', type: 'error' });
      return;
    }

    setSaving(true);

    try {
      await createProductComment({ productId, comment: trimmedContent });
      setContent('');
      onToast?.({ message: 'Đã thêm bình luận.', type: 'success' });
      await loadComments();
    } catch (error) {
      onToast?.({ message: error.message || 'Không thể thêm bình luận.', type: 'error' });
    } finally {
      setSaving(false);
    }
  };

  const handleCommentKeyDown = (event) => {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      event.currentTarget.form?.requestSubmit();
    }
  };

  return (
    <section className="mt-8 rounded-lg border border-slate-200 bg-white p-6">
      <div className="mb-5 flex items-center gap-3">
        <span className="flex h-10 w-10 items-center justify-center rounded-lg bg-slate-950 text-white">
          <MessageCircle className="h-5 w-5" />
        </span>
        <div>
          <p className="text-sm font-semibold uppercase tracking-wide text-slate-500">Khách hàng</p>
          <h2 className="text-xl font-black text-slate-950">Bình luận sản phẩm</h2>
        </div>
      </div>

      {user?.token ? (
        <form onSubmit={handleSubmit} className="rounded-lg border border-slate-200 bg-slate-50 p-4">
          <div className="mb-3 flex items-center gap-3">
            <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-white text-slate-700 ring-1 ring-slate-200">
              <UserRound className="h-4 w-4" />
            </span>
            <div>
              <p className="text-sm font-black text-slate-950">{user.fullname || user.username}</p>
              <p className="text-xs font-semibold text-slate-500">Đang bình luận bằng tài khoản của bạn</p>
            </div>
          </div>

          <textarea
            value={content}
            onChange={(event) => setContent(event.target.value)}
            onKeyDown={handleCommentKeyDown}
            maxLength={500}
            rows={4}
            className="w-full resize-none rounded-lg border border-slate-300 bg-white px-4 py-3 text-sm font-semibold text-slate-800 outline-none transition focus:border-slate-950"
            placeholder="Nhập bình luận của bạn về sản phẩm..."
          />

          <div className="mt-3 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
            <span className="text-xs font-semibold text-slate-500">{content.length}/500 ký tự</span>
            <button
              type="submit"
              disabled={saving}
              className="inline-flex h-10 items-center justify-center gap-2 rounded-lg bg-slate-950 px-4 text-sm font-black text-white transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-60"
            >
              <Send className="h-4 w-4" />
              {saving ? 'Đang gửi...' : 'Gửi bình luận'}
            </button>
          </div>
        </form>
      ) : (
        <div className="rounded-lg border border-slate-200 bg-slate-50 p-4">
          <p className="text-sm font-semibold text-slate-700">Đăng nhập để gửi bình luận cho sản phẩm này.</p>
          <Link to="/login" className="mt-3 inline-flex h-10 items-center rounded-lg bg-slate-950 px-4 text-sm font-black text-white transition hover:bg-slate-800">
            Đăng nhập
          </Link>
        </div>
      )}

      <div className="mt-6">
        <h3 className="mb-3 text-sm font-black uppercase tracking-wide text-slate-600">Danh sách bình luận</h3>

        {loading ? (
          <div className="rounded-lg border border-slate-200 px-4 py-8 text-center text-sm font-semibold text-slate-500">Đang tải bình luận...</div>
        ) : comments.length ? (
          <div className="space-y-3">
            {comments.map((item) => (
              <article key={item.id} className="rounded-lg border border-slate-200 p-4">
                <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
                  <div className="flex items-center gap-2">
                    <span className="flex h-8 w-8 items-center justify-center rounded-lg bg-slate-100 text-slate-600">
                      <UserRound className="h-4 w-4" />
                    </span>
                    <p className="font-black text-slate-950">{item.fullname}</p>
                  </div>
                  {item.createdAt && <time className="text-xs font-semibold text-slate-500">{formatDateTime(item.createdAt)}</time>}
                </div>
                <p className="whitespace-pre-line text-sm font-semibold leading-6 text-slate-700">{item.comment}</p>

                {item.replies.length > 0 && (
                  <div className="mt-4 space-y-3 border-l-2 border-indigo-200 pl-4">
                    {item.replies.map((reply) => (
                      <div key={reply.id} className="rounded-lg bg-indigo-50 p-3">
                        <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
                          <div className="flex items-center gap-2">
                            <span className="font-black text-indigo-950">{reply.fullname}</span>
                            {String(reply.role).toLowerCase() === 'admin' && (
                              <span className="rounded-md bg-indigo-600 px-2 py-0.5 text-[11px] font-black uppercase text-white">
                                Quản trị viên
                              </span>
                            )}
                          </div>
                          {reply.createdAt && <time className="text-xs font-semibold text-indigo-700">{formatDateTime(reply.createdAt)}</time>}
                        </div>
                        <p className="whitespace-pre-line text-sm font-semibold leading-6 text-slate-700">{reply.comment}</p>
                      </div>
                    ))}
                  </div>
                )}
              </article>
            ))}
          </div>
        ) : (
          <div className="rounded-lg border border-dashed border-slate-300 px-4 py-8 text-center text-sm font-semibold text-slate-500">Chưa có bình luận nào cho sản phẩm này.</div>
        )}
      </div>
    </section>
  );
};

export default ProductComments;
