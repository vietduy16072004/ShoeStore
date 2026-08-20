import { describe, expect, it } from 'vitest';
import {
  ADMIN_PERMISSIONS,
  getDefaultAdminPath,
  hasAdminPermission,
  isAdministratorRole,
  isCustomerRole,
} from '../../../../utils/adminPermissions';

describe('Admin permission helpers', () => {
  it('recognizes role names without depending on letter casing or whitespace', () => {
    expect(isCustomerRole(' Customer ')).toBe(true);
    expect(isAdministratorRole('ADMIN')).toBe(true);
  });

  it('allows Admin every permission and restricts staff to assigned permissions', () => {
    expect(hasAdminPermission({ role: 'Admin', permissions: [] }, ADMIN_PERMISSIONS.MANAGE_USER)).toBe(true);
    expect(hasAdminPermission({ role: 'Staff', permissions: ['MANAGE_PRODUCT'] }, 'MANAGE_PRODUCT')).toBe(true);
    expect(hasAdminPermission({ role: 'Staff', permissions: ['MANAGE_PRODUCT'] }, 'MANAGE_ORDER')).toBe(false);
  });

  it('selects the first accessible admin destination', () => {
    expect(getDefaultAdminPath({ token: 'jwt', role: 'Staff', permissions: ['MANAGE_ORDER'] })).toBe('/admin/orders');
    expect(getDefaultAdminPath({ token: 'jwt', role: 'Staff', permissions: [] })).toBe('/admin/no-access');
    expect(getDefaultAdminPath({ token: 'jwt', role: 'Customer', permissions: [] })).toBe('/');
  });
});
