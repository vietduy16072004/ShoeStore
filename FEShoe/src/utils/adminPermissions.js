export const ADMIN_PERMISSIONS = Object.freeze({
  VIEW_REPORT: 'VIEW_REPORT',
  MANAGE_CHAT: 'MANAGE_CHAT',
  MANAGE_PRODUCT: 'MANAGE_PRODUCT',
  MANAGE_DISCOUNT: 'MANAGE_DISCOUNT',
  MANAGE_ORDER: 'MANAGE_ORDER',
  MANAGE_USER: 'MANAGE_USER',
  MANAGE_ROLE: 'MANAGE_ROLE',
});

const adminDestinations = [
  { permission: ADMIN_PERMISSIONS.VIEW_REPORT, path: '/admin/dashboard' },
  { permission: ADMIN_PERMISSIONS.MANAGE_CHAT, path: '/admin/chats' },
  { permission: ADMIN_PERMISSIONS.MANAGE_PRODUCT, path: '/admin/products' },
  { permission: ADMIN_PERMISSIONS.MANAGE_DISCOUNT, path: '/admin/discount-events' },
  { permission: ADMIN_PERMISSIONS.MANAGE_ORDER, path: '/admin/orders' },
  { permission: ADMIN_PERMISSIONS.MANAGE_USER, path: '/admin/users' },
  { permission: ADMIN_PERMISSIONS.MANAGE_ROLE, path: '/admin/roles' },
];

export const isCustomerRole = (role) => String(role || '').trim().toLowerCase() === 'customer';

export const isAdministratorRole = (role) => String(role || '').trim().toLowerCase() === 'admin';

export const hasAdminPermission = (user, permission) =>
  Boolean(permission) && (
    isAdministratorRole(user?.role) || (user?.permissions || []).includes(permission)
  );

export const getDefaultAdminPath = (user) => {
  if (!user?.token || isCustomerRole(user.role)) return '/';

  return adminDestinations.find(({ permission }) => hasAdminPermission(user, permission))?.path
    || '/admin/no-access';
};
