import { requestJson } from './request';

const jsonOptions = (method, body) => ({
  method,
  headers: {
    'Content-Type': 'application/json',
  },
  body: JSON.stringify(body),
});

const toApiDateTime = (value) => {
  if (!value) return '';
  return value.length === 16 ? `${value}:00` : value;
};

const toDiscountEventPayload = (event) => ({
  EventName: event.eventName,
  Description: event.description || '',
  DiscountValue: Number(event.discountValue || 0),
  DiscountType: Number(event.discountType || 1),
  StartDate: toApiDateTime(event.startDate),
  EndDate: toApiDateTime(event.endDate),
  IsActive: Boolean(event.isActive),
  SelectedProductIds: event.selectedProductIds || [],
});

export const getDiscountEvents = () => requestJson('/DiscountEvents');

export const getDiscountEventById = (id) => requestJson(`/DiscountEvents/${id}`);

export const createDiscountEvent = (event) =>
  requestJson('/DiscountEvents', jsonOptions('POST', toDiscountEventPayload(event)));

export const updateDiscountEvent = (id, event) =>
  requestJson(`/DiscountEvents/${id}`, jsonOptions('PUT', toDiscountEventPayload(event)));

export const deleteDiscountEvent = (id) =>
  requestJson(`/DiscountEvents/${id}`, {
    method: 'DELETE',
  });
