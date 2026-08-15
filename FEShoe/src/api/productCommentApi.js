import { requestJson } from './request';

export const getProductComments = (productId) => requestJson(`/ProductComment/product/${productId}`);

export const createProductComment = ({ productId, comment }) =>
  requestJson('/ProductComment', {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify({
      Product_Id: Number(productId),
      Comment: comment,
    }),
  });

export const deleteProductComment = (commentId) =>
  requestJson(`/ProductComment/admin/${commentId}`, {
    method: 'DELETE',
  });

export const getUnreadProductCommentSummary = () =>
  requestJson('/ProductComment/admin/unread-summary');

export const markProductCommentAsRead = (commentId) =>
  requestJson(`/ProductComment/admin/mark-read/${commentId}`, {
    method: 'PUT',
  });

export const replyToProductComment = ({ parentId, comment }) =>
  requestJson('/ProductComment/admin/reply', {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify({
      Parent_Id: Number(parentId),
      Comment: comment,
    }),
  });
