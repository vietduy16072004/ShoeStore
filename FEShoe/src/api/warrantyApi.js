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

export const getWarrantyEligibility = (orderId) => requestJson(`/Warranty/eligibility/${orderId}`);

export const createWarrantyRequest = (request) => requestForm('/Warranty', toRequestFormData(request), { method: 'POST' });

export const getMyWarrantyRequests = () => requestJson('/Warranty/my');

export const getMyWarrantyRequestDetail = (requestId) => requestJson(`/Warranty/my/${requestId}`);

export const cancelMyWarrantyRequest = (requestId) => requestJson(`/Warranty/my/${requestId}/cancel`, { method: 'POST' });

export const getAdminWarrantyRequests = (status = '') =>
  requestJson(`/Warranty/admin${status !== '' ? `?status=${encodeURIComponent(status)}` : ''}`);

export const getWarrantyPolicy = () => requestJson('/Warranty/admin/policy');

export const updateWarrantyPolicy = (warrantyMonths) =>
  requestJson('/Warranty/admin/policy', jsonOptions('PUT', { warrantyMonths }));

export const getAdminWarrantyRequestDetail = (requestId) => requestJson(`/Warranty/admin/${requestId}`);

export const reviewWarrantyRequest = (requestId, payload) =>
  requestJson(`/Warranty/admin/${requestId}/review`, jsonOptions('PUT', payload));

export const updateWarrantyRequestStatus = (requestId, payload) =>
  requestJson(`/Warranty/admin/${requestId}/status`, jsonOptions('PUT', payload));
