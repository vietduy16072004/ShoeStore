import { requestJson } from './request';

const jsonOptions = (method, body) => ({
  method,
  headers: {
    'Content-Type': 'application/json',
  },
  body: JSON.stringify(body),
});

export const getCart = () => requestJson('/Cart');

export const addToCart = ({ productId, sizeId, variantId, quantity }) =>
  requestJson(
    '/Cart/add',
    jsonOptions('POST', {
      Product_Id: productId,
      Size_Id: sizeId,
      Variants_Id: variantId,
      Quantity: Number(quantity || 0),
    }),
  );

export const updateCartItem = ({ cartId, sizeId, variantId, quantity }) =>
  requestJson(
    '/Cart/update',
    jsonOptions('PUT', {
      Cart_Id: cartId,
      Size_Id: sizeId,
      Variants_Id: variantId,
      Quantity: Number(quantity || 0),
    }),
  );

export const removeCartItem = (cartId) =>
  requestJson(`/Cart/${cartId}`, {
    method: 'DELETE',
  });
