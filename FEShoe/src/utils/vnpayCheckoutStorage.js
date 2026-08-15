const VNPAY_CHECKOUT_MODE_KEY = 'beshoe_vnpay_checkout_mode';
const VNPAY_CHECKOUT_DRAFT_KEY = 'beshoe_vnpay_checkout_draft';

export const saveVnpayCheckoutMode = (mode, checkoutDraft) => {
  sessionStorage.setItem(VNPAY_CHECKOUT_MODE_KEY, mode === 'buy-now' ? 'buy-now' : 'cart');
  if (checkoutDraft) {
    sessionStorage.setItem(VNPAY_CHECKOUT_DRAFT_KEY, JSON.stringify(checkoutDraft));
  }
};

export const getVnpayCheckoutMode = () => sessionStorage.getItem(VNPAY_CHECKOUT_MODE_KEY);

export const getVnpayCheckoutDraft = () => {
  try {
    return JSON.parse(sessionStorage.getItem(VNPAY_CHECKOUT_DRAFT_KEY) || 'null');
  } catch {
    return null;
  }
};

export const clearVnpayCheckoutMode = () => {
  sessionStorage.removeItem(VNPAY_CHECKOUT_MODE_KEY);
  sessionStorage.removeItem(VNPAY_CHECKOUT_DRAFT_KEY);
};
