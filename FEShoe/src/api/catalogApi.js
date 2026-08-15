import { requestJson } from './request';

export const getCatalogProducts = ({ search, brandId, categoryId, minPrice, maxPrice, page, pageSize }) => {
  const params = new URLSearchParams({
    page: String(page),
    pageSize: String(pageSize),
  });

  if (search?.trim()) params.set('search', search.trim());
  if (brandId) params.set('brandId', brandId);
  if (categoryId) params.set('categoryId', categoryId);
  if (minPrice) params.set('minPrice', minPrice);
  if (maxPrice) params.set('maxPrice', maxPrice);

  return requestJson(`/Catalog/products?${params.toString()}`);
};

export const getActiveSaleEvents = () => requestJson('/Catalog/sale-events');
