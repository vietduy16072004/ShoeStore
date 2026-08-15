import { requestJson } from './request';

const jsonOptions = (method, body) => ({
  method,
  headers: {
    'Content-Type': 'application/json',
  },
  body: JSON.stringify(body),
});

export const getCategories = () => requestJson('/Category');

export const createCategory = (categoryName) => requestJson('/Category', jsonOptions('POST', { Category_Name: categoryName }));

export const updateCategory = (categoryId, categoryName) =>
  requestJson(`/Category/${categoryId}`, jsonOptions('PUT', { Category_Id: categoryId, Category_Name: categoryName }));

export const deleteCategory = (categoryId) => requestJson(`/Category/${categoryId}`, { method: 'DELETE' });
