import { API_BASE_URL } from '../api/apiConfig';

const API_ORIGIN = API_BASE_URL.replace(/\/api\/?$/i, '');

const valueOf = (source, ...keys) => {
  for (const key of keys) {
    if (source && source[key] !== undefined && source[key] !== null) {
      return source[key];
    }
  }

  return undefined;
};

export const buildImageUrl = (imageUrl) => {
  if (!imageUrl) return '';
  if (/^https?:\/\//i.test(imageUrl)) return imageUrl;
  return `${API_ORIGIN}${imageUrl.startsWith('/') ? imageUrl : `/${imageUrl}`}`;
};

export const normalizeProduct = (product) => {
  const originalPrice = Number(valueOf(product, 'originalPrice', 'OriginalPrice') || 0);
  const finalPrice = Number(valueOf(product, 'finalPrice', 'FinalPrice') || originalPrice);

  return {
    id: valueOf(product, 'product_Id', 'Product_Id', 'productId', 'id'),
    name: valueOf(product, 'product_Name', 'Product_Name', 'productName', 'name') || 'San pham',
    originalPrice,
    finalPrice,
    discountPercent: Number(valueOf(product, 'discountPercent', 'DiscountPercent') || 0),
    imageUrl: buildImageUrl(valueOf(product, 'imageUrl', 'ImageUrl')),
    categoryName: valueOf(product, 'category_Name', 'Category_Name', 'categoryName') || 'Chua phan loai',
    brandName: valueOf(product, 'brand_Name', 'Brand_Name', 'brandName') || 'Thuong hieu',
    status: valueOf(product, 'status', 'Status') || '',
  };
};

export const normalizeSaleEvent = (event) => ({
  id: valueOf(event, 'event_Id', 'Event_Id', 'id', 'Id'),
  name: valueOf(event, 'eventName', 'EventName') || 'Uu dai dang dien ra',
  discountValue: valueOf(event, 'discountValue', 'DiscountValue'),
  discountType: valueOf(event, 'discountType', 'DiscountType'),
  endDate: valueOf(event, 'endDate', 'EndDate'),
  products: valueOf(event, 'productsInEvent', 'ProductsInEvent') || [],
});
