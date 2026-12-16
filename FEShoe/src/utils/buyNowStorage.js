const BUY_NOW_ITEM_KEY = 'beshoe_buy_now_item';

const isPositiveInteger = (value) => {
  if (typeof value === 'string' && !/^\d+$/.test(value)) return false;
  if (typeof value !== 'number' && typeof value !== 'string') return false;
  return Number.isSafeInteger(Number(value)) && Number(value) > 0;
};

export const saveBuyNowItem = (item) => {
  sessionStorage.setItem(BUY_NOW_ITEM_KEY, JSON.stringify(item));
};

export const getBuyNowItem = () => {
  try {
    const item = JSON.parse(sessionStorage.getItem(BUY_NOW_ITEM_KEY) || 'null');
    if (item === null) return null;
    if (!isPositiveInteger(item.productDetailId) || !isPositiveInteger(item.quantity)) {
      sessionStorage.removeItem(BUY_NOW_ITEM_KEY);
      return null;
    }
    return item;
  } catch {
    sessionStorage.removeItem(BUY_NOW_ITEM_KEY);
    return null;
  }
};

export const clearBuyNowItem = () => {
  sessionStorage.removeItem(BUY_NOW_ITEM_KEY);
};
