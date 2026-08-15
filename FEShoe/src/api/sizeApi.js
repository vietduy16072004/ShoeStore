import { requestJson } from './request';

const jsonOptions = (method, body) => ({
  method,
  headers: {
    'Content-Type': 'application/json',
  },
  body: JSON.stringify(body),
});

export const getSizes = () => requestJson('/Size');

export const createSize = (sizeName) => requestJson('/Size', jsonOptions('POST', { Size_Name: sizeName }));

export const updateSize = (sizeId, sizeName) =>
  requestJson(`/Size/${sizeId}`, jsonOptions('PUT', { Size_Id: sizeId, Size_Name: sizeName }));

export const deleteSize = (sizeId) => requestJson(`/Size/${sizeId}`, { method: 'DELETE' });
