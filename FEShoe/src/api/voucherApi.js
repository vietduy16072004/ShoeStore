import { requestJson } from './request';

const jsonOptions = (method, body) => ({
  method,
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify(body),
});

const toApiDateTime = (value) => {
  if (!value) return '';
  return value.length === 16 ? `${value}:00` : value;
};

const toOptionalPositiveNumber = (value) => {
  const number = Number(value);
  return value === '' || !Number.isFinite(number) || number <= 0 ? null : number;
};

const toVoucherPayload = (voucher) => ({
  Code: voucher.code?.trim(),
  Name: voucher.name?.trim(),
  Description: voucher.description?.trim() || null,
  DiscountType: Number(voucher.discountType),
  DiscountValue: Number(voucher.discountValue),
  MaxDiscountAmount: toOptionalPositiveNumber(voucher.maxDiscountAmount),
  MinOrderValue: Number(voucher.minOrderValue || 0),
  StartDate: toApiDateTime(voucher.startDate),
  EndDate: toApiDateTime(voucher.endDate),
  UsageLimit: voucher.usageLimit === '' ? null : Number(voucher.usageLimit),
  UsageLimitPerUser: voucher.usageLimitPerUser === '' ? null : Number(voucher.usageLimitPerUser),
  DistributionType: Number(voucher.distributionType),
  ShowOnHome: Boolean(voucher.showOnHome),
  AllowGuest: Boolean(voucher.allowGuest),
  IsActive: Boolean(voucher.isActive),
});

export const getVouchers = () => requestJson('/Voucher');

export const getVoucherById = (voucherId) => requestJson(`/Voucher/${voucherId}`);

export const getPublicVouchers = (homeOnly = false) =>
  requestJson(`/Voucher/public?homeOnly=${homeOnly}`);

export const getAvailableVouchers = () => requestJson('/Voucher/available');

export const createVoucher = (voucher) =>
  requestJson('/Voucher', jsonOptions('POST', toVoucherPayload(voucher)));

export const updateVoucher = (voucherId, voucher) =>
  requestJson(`/Voucher/${voucherId}`, jsonOptions('PUT', toVoucherPayload(voucher)));

export const deleteVoucher = (voucherId) =>
  requestJson(`/Voucher/${voucherId}`, { method: 'DELETE' });

export const distributeVouchers = ({ voucherIds, userIds, sendEmail }) =>
  requestJson('/Voucher/distribute', jsonOptions('POST', {
    VoucherIds: voucherIds.map(Number),
    UserIds: userIds,
    SendEmail: Boolean(sendEmail),
  }));

export const validateVoucher = ({ code, productDetailId, quantity }) =>
  requestJson('/Voucher/validate', jsonOptions('POST', {
    Code: code?.trim(),
    ProductDetailId: productDetailId ? Number(productDetailId) : null,
    Quantity: quantity ? Number(quantity) : null,
  }));
