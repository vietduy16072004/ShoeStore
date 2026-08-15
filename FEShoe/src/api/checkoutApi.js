import { requestJson } from './request';

const jsonOptions = (method, body) => ({
  method,
  headers: {
    'Content-Type': 'application/json',
  },
  body: JSON.stringify(body),
});

export const placeOrder = (checkout) =>
  requestJson(
    '/Checkout/place-order',
    jsonOptions('POST', {
      Fullname: checkout.fullname,
      PhoneNumber: checkout.phoneNumber,
      Email: checkout.email,
      Address: checkout.address,
      ProvinceId: Number(checkout.provinceId),
      DistrictId: Number(checkout.districtId),
      WardCode: checkout.wardCode,
      ShippingFee: Number(checkout.shippingFee || 0),
      Note: checkout.note || null,
      PaymentMethod: checkout.paymentMethod || 'COD',
      VoucherCode: checkout.voucherCode || null,
    }),
  );

export const buyNow = (checkout, item) =>
  requestJson(
    '/Checkout/buy-now',
    jsonOptions('POST', {
      Fullname: checkout.fullname,
      PhoneNumber: checkout.phoneNumber,
      Email: checkout.email,
      Address: checkout.address,
      ProvinceId: Number(checkout.provinceId),
      DistrictId: Number(checkout.districtId),
      WardCode: checkout.wardCode,
      ShippingFee: Number(checkout.shippingFee || 0),
      Note: checkout.note || null,
      PaymentMethod: checkout.paymentMethod || 'COD',
      VoucherCode: checkout.voucherCode || null,
      ProductDetailId: Number(item.productDetailId),
      Quantity: Number(item.quantity),
    }),
  );
