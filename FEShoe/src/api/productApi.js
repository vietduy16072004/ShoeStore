import { requestForm, requestJson } from './request';

const appendIfPresent = (formData, key, value) => {
  if (value !== undefined && value !== null && value !== '') {
    formData.append(key, value);
  }
};

const toProductFormData = (product) => {
  const formData = new FormData();

  appendIfPresent(formData, 'Product_Id', product.productId || product.Product_Id || product.product_Id);
  appendIfPresent(formData, 'Product_Name', product.productName);
  appendIfPresent(formData, 'Price', product.price);
  appendIfPresent(formData, 'Discount', product.discount ?? 0);
  appendIfPresent(formData, 'Description', product.description || '');
  appendIfPresent(formData, 'Status', product.status);
  appendIfPresent(formData, 'Category_Id', product.categoryId);
  appendIfPresent(formData, 'Brand_Id', product.brandId);

  if (product.imageFile) {
    formData.append('ImageFile', product.imageFile);
  }

  return formData;
};

export const getProducts = ({ searchName = '', brandId = '', categoryId = '', status = '', page = 1 }) => {
  const params = new URLSearchParams({ page: String(page) });

  if (searchName.trim()) params.set('searchName', searchName.trim());
  if (brandId) params.set('brandId', brandId);
  if (categoryId) params.set('categoryId', categoryId);
  if (status) params.set('status', status);

  return requestJson(`/Product?${params.toString()}`);
};

export const getProductById = (id) => requestJson(`/Product/${id}`);

export const getAllProducts = async (filters = {}) => {
  const firstPage = await getProducts({ ...filters, page: 1 });
  const items = [...(firstPage.items || firstPage.Items || [])];
  const totalPages = Number(firstPage.totalPages || firstPage.TotalPages || 1);

  for (let page = 2; page <= totalPages; page += 1) {
    const data = await getProducts({ ...filters, page });
    items.push(...(data.items || data.Items || []));
  }

  return items;
};

export const createProduct = (product) =>
  requestForm('/Product', toProductFormData(product), {
    method: 'POST',
  });

export const updateProduct = (id, product) =>
  requestForm(`/Product/${id}`, toProductFormData({ ...product, productId: id }), {
    method: 'PUT',
  });

export const deleteProduct = (id) =>
  requestJson(`/Product/${id}`, {
    method: 'DELETE',
  });
