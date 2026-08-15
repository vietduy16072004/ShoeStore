import { buildAssetUrl } from '../api/request';

export const valueOf = (source, ...keys) => keys
  .map((key) => source?.[key])
  .find((value) => value !== undefined && value !== null);

export const formatDateTime = (value) => {
  if (!value) return '-';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '-';
  return new Intl.DateTimeFormat('vi-VN', { dateStyle: 'short', timeStyle: 'short' }).format(date);
};

export const formatDate = (value) => {
  if (!value) return '-';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '-';
  return new Intl.DateTimeFormat('vi-VN', { dateStyle: 'short' }).format(date);
};

export const RETURN_STATUS = Object.freeze({
  Requested: 0,
  PartiallyApproved: 1,
  Approved: 2,
  Rejected: 3,
  AwaitingReturn: 4,
  Received: 5,
  Inspecting: 6,
  Refunded: 7,
  Completed: 8,
  Canceled: 9,
  Replacing: 10,
  ReturningToCustomer: 11,
});

export const WARRANTY_STATUS = Object.freeze({
  Requested: 0,
  PartiallyApproved: 1,
  Approved: 2,
  Rejected: 3,
  AwaitingProduct: 4,
  Received: 5,
  Inspecting: 6,
  Repairing: 7,
  Replacing: 8,
  ReturningToCustomer: 9,
  Completed: 10,
  Canceled: 11,
});

export const WARRANTY_RESOLUTION = Object.freeze({ None: 0, Repair: 1, Replace: 2, Reject: 3 });
export const RETURN_RESOLUTION = Object.freeze({ None: 0, Refund: 1, Replace: 2, Reject: 3 });

const resolutionLabel = {
  None: 'Chưa chọn',
  Refund: 'Hoàn tiền',
  Repair: 'Sửa chữa',
  Replace: 'Đổi sản phẩm',
  Reject: 'Từ chối',
};

export const getAfterSalesResolutionLabel = (resolution) => resolutionLabel[resolution] || resolution || '-';

const statusClass = {
  Requested: 'border-amber-200 bg-amber-50 text-amber-700',
  PartiallyApproved: 'border-sky-200 bg-sky-50 text-sky-700',
  Approved: 'border-indigo-200 bg-indigo-50 text-indigo-700',
  Rejected: 'border-red-200 bg-red-50 text-red-700',
  AwaitingReturn: 'border-violet-200 bg-violet-50 text-violet-700',
  AwaitingProduct: 'border-violet-200 bg-violet-50 text-violet-700',
  Received: 'border-blue-200 bg-blue-50 text-blue-700',
  Inspecting: 'border-cyan-200 bg-cyan-50 text-cyan-700',
  Refunded: 'border-emerald-200 bg-emerald-50 text-emerald-700',
  Repairing: 'border-orange-200 bg-orange-50 text-orange-700',
  Replacing: 'border-fuchsia-200 bg-fuchsia-50 text-fuchsia-700',
  ReturningToCustomer: 'border-teal-200 bg-teal-50 text-teal-700',
  Completed: 'border-emerald-200 bg-emerald-50 text-emerald-700',
  Canceled: 'border-slate-200 bg-slate-100 text-slate-600',
};

const statusLabel = {
  Requested: 'Chờ duyệt',
  PartiallyApproved: 'Duyệt một phần',
  Approved: 'Đã duyệt',
  Rejected: 'Từ chối',
  AwaitingReturn: 'Chờ khách gửi hàng',
  AwaitingProduct: 'Chờ khách gửi sản phẩm',
  Received: 'Đã nhận sản phẩm',
  Inspecting: 'Đang kiểm tra',
  Refunded: 'Đã hoàn tiền',
  Repairing: 'Đang sửa chữa',
  Replacing: 'Đang đổi sản phẩm',
  ReturningToCustomer: 'Đang gửi lại khách',
  Completed: 'Hoàn tất',
  Canceled: 'Đã hủy',
};

export const getAfterSalesStatusMeta = (status) => ({
  label: statusLabel[status] || status || '-',
  className: statusClass[status] || 'border-slate-200 bg-slate-100 text-slate-600',
});

export const normalizeEligibility = (data, type) => ({
  orderId: valueOf(data, 'order_Id', 'Order_Id'),
  orderStatus: valueOf(data, 'orderStatus', 'OrderStatus') || '',
  deliveredAt: valueOf(data, 'deliveredAt', 'DeliveredAt'),
  canCreateRequest: Boolean(valueOf(data, 'canCreateRequest', 'CanCreateRequest')),
  generalReason: valueOf(data, 'generalReason', 'GeneralReason') || '',
  items: (valueOf(data, 'items', 'Items') || []).map((item) => ({
    orderDetailId: valueOf(item, 'orderDetail_Id', 'OrderDetail_Id'),
    productDetailId: valueOf(item, 'productDetail_Id', 'ProductDetail_Id'),
    productName: valueOf(item, 'productName', 'ProductName') || 'Sản phẩm',
    imageUrl: buildAssetUrl(valueOf(item, 'imageUrl', 'ImageUrl')),
    sizeName: valueOf(item, 'sizeName', 'SizeName') || '-',
    variantName: valueOf(item, 'variantName', 'VariantName') || '-',
    purchasedQuantity: Number(valueOf(item, 'purchasedQuantity', 'PurchasedQuantity') || 0),
    unavailableQuantity: Number(valueOf(item, 'unavailableQuantity', 'UnavailableQuantity') || 0),
    eligibleQuantity: Number(valueOf(item, 'eligibleQuantity', 'EligibleQuantity') || 0),
    isEligible: Boolean(valueOf(item, 'isEligible', 'IsEligible')),
    ineligibleReason: valueOf(item, 'ineligibleReason', 'IneligibleReason') || '',
    deadline: valueOf(item, type === 'return' ? 'returnDeadline' : 'warrantyDeadline', type === 'return' ? 'ReturnDeadline' : 'WarrantyDeadline'),
  })),
});

export const normalizeRequestListItem = (item, type) => ({
  id: valueOf(item, type === 'return' ? 'returnRequest_Id' : 'warrantyRequest_Id', type === 'return' ? 'ReturnRequest_Id' : 'WarrantyRequest_Id'),
  orderId: valueOf(item, 'order_Id', 'Order_Id'),
  customerName: valueOf(item, 'customerName', 'CustomerName') || 'Khách hàng',
  email: valueOf(item, 'email', 'Email') || '',
  status: valueOf(item, 'status', 'Status') || '',
  reason: valueOf(item, 'reason', 'Reason') || '',
  requestedAt: valueOf(item, 'requestedAt', 'RequestedAt'),
  itemCount: Number(valueOf(item, 'itemCount', 'ItemCount') || 0),
  refundAmount: Number(valueOf(item, 'refundAmount', 'RefundAmount') || 0),
});

export const normalizeRequestDetail = (data, type) => ({
  ...normalizeRequestListItem(data, type),
  customerNote: valueOf(data, 'customerNote', 'CustomerNote') || '',
  adminNote: valueOf(data, 'adminNote', 'AdminNote') || '',
  reviewedAt: valueOf(data, 'reviewedAt', 'ReviewedAt'),
  receivedAt: valueOf(data, 'receivedAt', 'ReceivedAt'),
  completedAt: valueOf(data, 'completedAt', 'CompletedAt'),
  refundMethod: valueOf(data, 'refundMethod', 'RefundMethod') || '',
  refundTransactionCode: valueOf(data, 'refundTransactionCode', 'RefundTransactionCode') || '',
  imageUrls: (valueOf(data, 'imageUrls', 'ImageUrls') || []).map(buildAssetUrl),
  items: (valueOf(data, 'items', 'Items') || []).map((item) => ({
    id: valueOf(item, type === 'return' ? 'returnRequestItem_Id' : 'warrantyRequestItem_Id', type === 'return' ? 'ReturnRequestItem_Id' : 'WarrantyRequestItem_Id'),
    orderDetailId: valueOf(item, 'orderDetail_Id', 'OrderDetail_Id'),
    productDetailId: valueOf(item, 'productDetail_Id', 'ProductDetail_Id'),
    productName: valueOf(item, 'productName', 'ProductName') || 'Sản phẩm',
    imageUrl: buildAssetUrl(valueOf(item, 'imageUrl', 'ImageUrl')),
    sizeName: valueOf(item, 'sizeName', 'SizeName') || '-',
    variantName: valueOf(item, 'variantName', 'VariantName') || '-',
    purchasedQuantity: Number(valueOf(item, 'purchasedQuantity', 'PurchasedQuantity') || 0),
    requestedQuantity: Number(valueOf(item, 'requestedQuantity', 'RequestedQuantity') || 0),
    approvedQuantity: Number(valueOf(item, 'approvedQuantity', 'ApprovedQuantity') || 0),
    restockQuantity: Number(valueOf(item, 'restockQuantity', 'RestockQuantity') || 0),
    refundAmount: Number(valueOf(item, 'refundAmount', 'RefundAmount') || 0),
    status: valueOf(item, 'status', 'Status') || '',
    resolution: valueOf(item, 'resolution', 'Resolution') || 'None',
    adminNote: valueOf(item, 'adminNote', 'AdminNote') || '',
    replacementProductDetailId: valueOf(item, 'replacementProductDetail_Id', 'ReplacementProductDetail_Id'),
    replacementQuantity: Number(valueOf(item, 'replacementQuantity', 'ReplacementQuantity') || 0),
    replacementProductName: valueOf(item, 'replacementProductName', 'ReplacementProductName') || '',
    replacementImageUrl: buildAssetUrl(valueOf(item, 'replacementImageUrl', 'ReplacementImageUrl')),
    replacementSizeName: valueOf(item, 'replacementSizeName', 'ReplacementSizeName') || '-',
    replacementVariantName: valueOf(item, 'replacementVariantName', 'ReplacementVariantName') || '-',
  })),
});
