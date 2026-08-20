import { describe, expect, it } from 'vitest';
import {
  getAfterSalesResolutionLabel,
  getAfterSalesStatusMeta,
  normalizeEligibility,
  normalizeRequestDetail,
} from '../../../../utils/afterSales';

describe('Return and warranty response mapping', () => {
  it('maps status and resolution metadata shown to customers and admins', () => {
    expect(getAfterSalesStatusMeta('AwaitingReturn').label).toBe('Chờ khách gửi hàng');
    expect(getAfterSalesStatusMeta('Replacing').className).toContain('fuchsia');
    expect(getAfterSalesResolutionLabel('Refund')).toBe('Hoàn tiền');
  });

  it('normalizes return eligibility quantities and deadline', () => {
    const result = normalizeEligibility({
      Order_Id: 12,
      CanCreateRequest: true,
      Items: [{
        OrderDetail_Id: 4,
        ProductName: 'Air Force 1',
        PurchasedQuantity: 2,
        UnavailableQuantity: 1,
        EligibleQuantity: 1,
        IsEligible: true,
        ReturnDeadline: '2026-08-20T00:00:00Z',
      }],
    }, 'return');

    expect(result.orderId).toBe(12);
    expect(result.items[0]).toMatchObject({ purchasedQuantity: 2, unavailableQuantity: 1, eligibleQuantity: 1 });
    expect(result.items[0].deadline).toBe('2026-08-20T00:00:00Z');
  });

  it('maps replacement information in request details', () => {
    const result = normalizeRequestDetail({
      WarrantyRequest_Id: 8,
      Items: [{ WarrantyRequestItem_Id: 3, Resolution: 'Replace', ReplacementProductDetail_Id: 21, ReplacementQuantity: 1 }],
    }, 'warranty');

    expect(result.id).toBe(8);
    expect(result.items[0]).toMatchObject({ id: 3, resolution: 'Replace', replacementProductDetailId: 21, replacementQuantity: 1 });
  });
});
