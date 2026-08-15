import { requestForm, requestJson } from './request';

const appendIfPresent = (formData, key, value) => {
  if (value !== undefined && value !== null && value !== '') {
    formData.append(key, value);
  }
};

const toProductDetailFormData = (detail) => {
  const formData = new FormData();

  appendIfPresent(formData, 'ProductDetail_Id', detail.productDetailId);
  appendIfPresent(formData, 'Product_Id', detail.productId);
  appendIfPresent(formData, 'Size_Id', detail.sizeId);
  appendIfPresent(formData, 'Variants_Id', detail.variantId);
  appendIfPresent(formData, 'Quantity', detail.quantity ?? 0);

  Array.from(detail.imageFiles || []).forEach((file) => {
    formData.append('ImageFiles', file);
  });

  return formData;
};

export const getProductDetailsByProductId = (productId) => requestJson(`/ProductDetail/product/${productId}`);

export const getProductDetailById = (id) => requestJson(`/ProductDetail/${id}`);

export const createProductDetail = (detail) =>
  requestForm('/ProductDetail', toProductDetailFormData(detail), {
    method: 'POST',
  });

export const updateProductDetail = (id, detail) =>
  requestForm(`/ProductDetail/${id}`, toProductDetailFormData({ ...detail, productDetailId: id }), {
    method: 'PUT',
  });

export const deleteProductDetail = (id) =>
  requestJson(`/ProductDetail/${id}`, {
    method: 'DELETE',
  });

export const deleteProductImage = (imageId) =>
  requestJson(`/ProductDetail/image/${imageId}`, {
    method: 'DELETE',
  });

export const replaceProductImage = (imageId, file) => {
  const formData = new FormData();
  formData.append('newFile', file);

  return requestForm(`/ProductDetail/image/${imageId}`, formData, {
    method: 'PUT',
  });
};
