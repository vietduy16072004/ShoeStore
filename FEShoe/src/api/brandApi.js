import { requestJson } from './request';

const jsonOptions = (method, body) => ({
  method,
  headers: {
    'Content-Type': 'application/json',
  },
  body: JSON.stringify(body),
});

export const getBrands = () => requestJson('/Brand');

export const getBrandById = (brandId) => requestJson(`/Brand/${brandId}`);

export const createBrand = (brandName) => requestJson('/Brand', jsonOptions('POST', { Brand_Name: brandName }));

export const updateBrand = (brandId, brandName) =>
  requestJson(`/Brand/${brandId}`, jsonOptions('PUT', { Brand_Id: brandId, Brand_Name: brandName }));

export const deleteBrand = (brandId) => requestJson(`/Brand/${brandId}`, { method: 'DELETE' });
