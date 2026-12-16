import { describe, expect, it } from 'vitest';
import { clearBuyNowItem, getBuyNowItem, saveBuyNowItem } from '../../../../utils/buyNowStorage';

describe('Buy Now checkout storage', () => {
  it('round-trips a valid selected product detail', () => {
    const item = { productDetailId: 9, quantity: 2, productName: 'Shoe' };
    saveBuyNowItem(item);
    expect(getBuyNowItem()).toEqual(item);
  });

  it.each([
    [{}],
    [{ productDetailId: 'invalid', quantity: 1 }],
    [{ productDetailId: 1, quantity: 1.5 }],
    [{ productDetailId: true, quantity: 2 }],
    [{ productDetailId: 1, quantity: [1] }],
    [{ productDetailId: 0, quantity: 1 }],
    [{ productDetailId: 1, quantity: 0 }],
  ])('rejects an invalid checkout item', (item) => {
    saveBuyNowItem(item);
    expect(getBuyNowItem()).toBeNull();
    expect(sessionStorage.getItem('beshoe_buy_now_item')).toBeNull();
  });

  it('keeps positive integer strings from existing sessions', () => {
    const item = { productDetailId: '9', quantity: '2' };
    saveBuyNowItem(item);
    expect(getBuyNowItem()).toEqual(item);
  });

  it('removes corrupted JSON and supports explicit clearing', () => {
    sessionStorage.setItem('beshoe_buy_now_item', '{bad-json');
    expect(getBuyNowItem()).toBeNull();
    expect(sessionStorage.getItem('beshoe_buy_now_item')).toBeNull();

    saveBuyNowItem({ productDetailId: 1, quantity: 1 });
    clearBuyNowItem();
    expect(getBuyNowItem()).toBeNull();
  });
});
