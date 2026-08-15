const BUY_NOW_ITEM_KEY = 'beshoe_buy_now_item';

export const saveBuyNowItem = (item) => {
  sessionStorage.setItem(BUY_NOW_ITEM_KEY, JSON.stringify(item));
};

export const getBuyNowItem = () => {
  try {
    const item = JSON.parse(sessionStorage.getItem(BUY_NOW_ITEM_KEY) || 'null');
    if (!item || Number(item.productDetailId) <= 0 || Number(item.quantity) <= 0) return null;
    return item;
  } catch {
    sessionStorage.removeItem(BUY_NOW_ITEM_KEY);
    return null;
  }
};

export const clearBuyNowItem = () => {
  sessionStorage.removeItem(BUY_NOW_ITEM_KEY);
};
