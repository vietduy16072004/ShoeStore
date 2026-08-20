import { requestForm, requestJson } from './request';

const jsonOptions = (method, body) => ({
  method,
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify(body),
});

const toRequestFormData = (request) => {
  const formData = new FormData();
  formData.append('Order_Id', request.orderId);
  formData.append('Reason', request.reason.trim());
  if (request.customerNote?.trim()) formData.append('CustomerNote', request.customerNote.trim());

  request.items.forEach((item, index) => {
    formData.append(`Items[${index}].OrderDetail_Id`, item.orderDetailId);
    formData.append(`Items[${index}].Quantity`, item.quantity);
  });
  Array.from(request.evidenceImages || []).forEach((file) => formData.append('EvidenceImages', file));
  return formData;
};

export const getReturnEligibility = (orderId) => requestJson(`/Return/eligibility/${orderId}`);

export const createReturnRequest = (request) => requestForm('/Return', toRequestFormData(request), { method: 'POST' });

export const getMyReturnRequests = () => requestJson('/Return/my');

export const getMyReturnRequestDetail = (requestId) => requestJson(`/Return/my/${requestId}`);

export const cancelMyReturnRequest = (requestId) => requestJson(`/Return/my/${requestId}/cancel`, { method: 'POST' });

export const getAdminReturnRequests = (status = '') =>
  requestJson(`/Return/admin${status !== '' ? `?status=${encodeURIComponent(status)}` : ''}`);

export const getReturnPolicy = () => requestJson('/Return/admin/policy');

export const updateReturnPolicy = (returnWindowDays) =>
  requestJson('/Return/admin/policy', jsonOptions('PUT', { returnWindowDays }));

export const getAdminReturnRequestDetail = (requestId) => requestJson(`/Return/admin/${requestId}`);

export const reviewReturnRequest = (requestId, payload) =>
  requestJson(`/Return/admin/${requestId}/review`, jsonOptions('PUT', payload));

export const updateReturnRequestStatus = (requestId, payload) =>
  requestJson(`/Return/admin/${requestId}/status`, jsonOptions('PUT', payload));
