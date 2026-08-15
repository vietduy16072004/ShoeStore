import { requestJson } from './request';

const jsonOptions = (method, body) => ({
  method,
  headers: {
    'Content-Type': 'application/json',
  },
  body: JSON.stringify(body),
});

export const getVariants = () => requestJson('/Variant');

export const createVariant = (variantName) => requestJson('/Variant', jsonOptions('POST', { Variants_Name: variantName }));

export const updateVariant = (variantId, variantName) =>
  requestJson(`/Variant/${variantId}`, jsonOptions('PUT', { Variants_Id: variantId, Variants_Name: variantName }));

export const deleteVariant = (variantId) => requestJson(`/Variant/${variantId}`, { method: 'DELETE' });
