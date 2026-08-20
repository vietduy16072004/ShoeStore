import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, expect, it } from 'vitest';
import AdminPermissionRoute, { AdminHomeRedirect } from '../../../../components/admin/AdminPermissionRoute';
import { setAuthSession } from '../../../../utils/authStorage';

const renderRoutes = (element, initialPath = '/admin/protected') => render(
  <MemoryRouter initialEntries={[initialPath]}>
    <Routes>
      <Route path="/admin/protected" element={element} />
      <Route path="/admin" element={<AdminHomeRedirect />} />
      <Route path="/admin/products" element={<div>Products admin</div>} />
      <Route path="/admin/orders" element={<div>Orders admin</div>} />
      <Route path="/admin/no-access" element={<div>No access</div>} />
      <Route path="/login" element={<div>Login page</div>} />
      <Route path="/" element={<div>Customer home</div>} />
    </Routes>
  </MemoryRouter>,
);

describe('Admin permission routing', () => {
  it('redirects unauthenticated users to login', () => {
    renderRoutes(<AdminPermissionRoute permission="MANAGE_PRODUCT"><div>Protected</div></AdminPermissionRoute>);
    expect(screen.getByText('Login page')).toBeInTheDocument();
  });

  it('redirects Customer accounts to the storefront', () => {
    setAuthSession({ token: 'jwt', role: 'Customer', userId: 'customer-1' });
    renderRoutes(<AdminPermissionRoute permission="MANAGE_PRODUCT"><div>Protected</div></AdminPermissionRoute>);
    expect(screen.getByText('Customer home')).toBeInTheDocument();
  });

  it('renders an authorized employee route', () => {
    setAuthSession({ token: 'jwt', role: 'Product Staff', userId: 'staff-1', permissions: ['MANAGE_PRODUCT'] });
    renderRoutes(<AdminPermissionRoute permission="MANAGE_PRODUCT"><div>Protected</div></AdminPermissionRoute>);
    expect(screen.getByText('Protected')).toBeInTheDocument();
  });

  it('redirects staff to their first permitted admin page', () => {
    setAuthSession({ token: 'jwt', role: 'Order Staff', userId: 'staff-2', permissions: ['MANAGE_ORDER'] });
    renderRoutes(<AdminHomeRedirect />, '/admin');
    expect(screen.getByText('Orders admin')).toBeInTheDocument();
  });
});
