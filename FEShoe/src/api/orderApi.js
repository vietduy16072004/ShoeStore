import { requestJson } from './request';

const jsonOptions = (method, body) => ({
  method,
  headers: {
    'Content-Type': 'application/json',
  },
  body: JSON.stringify(body),
});

const toQueryString = ({ search = '', fromDate = '', toDate = '' } = {}) => {
  const params = new URLSearchParams();

  if (search.trim()) params.set('search', search.trim());
  if (fromDate) params.set('fromDate', fromDate);
  if (toDate) params.set('toDate', toDate);

  return params.toString();
};

export const ORDER_STATUS = {
  Pending: 0,
  Failed: 1,
  InProgress: 2,
  Confirmed: 3,
  Shipping: 4,
  Success: 5,
  Canceled: 6,
};

export const getAdminOrders = (filters = {}) => {
  const query = toQueryString(filters);
  return requestJson(`/Order/admin${query ? `?${query}` : ''}`);
};

export const getAdminOrderById = (orderId) => requestJson(`/Order/admin/${orderId}`);

export const updateOrderStatus = (orderId, statusName) =>
  requestJson(
    `/Order/admin/status/${orderId}`,
    jsonOptions('PUT', {
      NewStatus: ORDER_STATUS[statusName],
    }),
  );

export const pushOrderToGhn = (orderId) =>
  requestJson(`/Order/admin/push-ghn/${orderId}`, {
    method: 'POST',
  });

export const getUserOrderHistory = ({ fromDate = '', toDate = '' } = {}) => {
  const query = toQueryString({ fromDate, toDate });
  return requestJson(`/Order/history${query ? `?${query}` : ''}`);
};

export const getUserOrderById = (orderId) => requestJson(`/Order/history/${orderId}`);

export const cancelUserOrder = (orderId) =>
  requestJson(`/Order/cancel/${orderId}`, {
    method: 'POST',
  });
