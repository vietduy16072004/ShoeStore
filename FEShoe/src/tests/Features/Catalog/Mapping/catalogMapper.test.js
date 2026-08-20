import { describe, expect, it } from 'vitest';
import { buildImageUrl, normalizeProduct, normalizeSaleEvent } from '../../../../utils/catalogMapper';

describe('Catalog response mapping', () => {
  it('keeps absolute image URLs and resolves backend-relative URLs', () => {
    expect(buildImageUrl('https://cdn.test/shoe.jpg')).toBe('https://cdn.test/shoe.jpg');
    expect(buildImageUrl('/assets/product/shoe.jpg')).toBe('https://localhost:7108/assets/product/shoe.jpg');
  });

  it('normalizes both PascalCase and camelCase product responses', () => {
    expect(normalizeProduct({
      Product_Id: 7,
      Product_Name: 'Air Force 1',
      OriginalPrice: '2500000',
      FinalPrice: '2250000',
      DiscountPercent: '10',
      Brand_Name: 'Nike',
      Category_Name: 'Sneaker',
      ImageUrl: '/shoe.jpg',
    })).toMatchObject({
      id: 7,
      name: 'Air Force 1',
      originalPrice: 2500000,
      finalPrice: 2250000,
      discountPercent: 10,
      brandName: 'Nike',
      categoryName: 'Sneaker',
    });
  });

  it('normalizes sale events and defaults a missing product list', () => {
    expect(normalizeSaleEvent({ Event_Id: 3, EventName: 'Summer', DiscountValue: 20 })).toEqual({
      id: 3,
      name: 'Summer',
      discountValue: 20,
      discountType: undefined,
      endDate: undefined,
      products: [],
    });
  });
});
