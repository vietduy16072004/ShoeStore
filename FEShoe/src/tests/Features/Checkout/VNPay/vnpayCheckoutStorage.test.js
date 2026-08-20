import { describe, expect, it } from 'vitest';
import {
  clearVnpayCheckoutMode,
  getVnpayCheckoutDraft,
  getVnpayCheckoutMode,
  saveVnpayCheckoutMode,
} from '../../../../utils/vnpayCheckoutStorage';

describe('VNPay redirect storage', () => {
  it('stores Buy Now mode and checkout draft across the external redirect', () => {
    saveVnpayCheckoutMode('buy-now', { receiverName: 'Customer' });
    expect(getVnpayCheckoutMode()).toBe('buy-now');
    expect(getVnpayCheckoutDraft()).toEqual({ receiverName: 'Customer' });
  });

  it('normalizes unknown mode to cart and clears all redirect state', () => {
    saveVnpayCheckoutMode('unknown', { note: 'test' });
    expect(getVnpayCheckoutMode()).toBe('cart');

    clearVnpayCheckoutMode();
    expect(getVnpayCheckoutMode()).toBeNull();
    expect(getVnpayCheckoutDraft()).toBeNull();
  });

  it('returns null for a corrupted draft', () => {
    sessionStorage.setItem('beshoe_vnpay_checkout_draft', '{bad-json');
    expect(getVnpayCheckoutDraft()).toBeNull();
  });
});
