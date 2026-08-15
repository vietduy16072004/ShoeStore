import { Routes, Route } from 'react-router-dom';
import AdminLayout from '../components/admin/AdminLayout';
import AdminPermissionRoute, { AdminHomeRedirect } from '../components/admin/AdminPermissionRoute';
import { ADMIN_PERMISSIONS } from '../utils/adminPermissions';
import LoginPage from '../views/auth/LoginPage';
import ProfilePage from '../views/auth/ProfilePage';
import RegisterPage from '../views/auth/RegisterPage';
import BrandPage from '../views/Brand/BrandPage';
import CartPage from '../views/cart/CartPage';
import EditCartPage from '../views/cart/EditCartPage';
import CheckoutPage from '../views/checkout/CheckoutPage';
import CheckoutSuccessPage from '../views/checkout/CheckoutSuccessPage';
import ChatPage from '../views/Chat/ChatPage';
import CategoryPage from '../views/Category/CategoryPage';
import DashboardPage from '../views/Dashboard/DashboardPage';
import AdminAccessDeniedPage from '../views/Dashboard/AdminAccessDeniedPage';
import DiscountEventPage from '../views/DiscountEvent/DiscountEventPage';
import DiscountEventDetailPage from '../views/DiscountEvent/Detail';
import HomePage from '../views/catalog/HomePage';
import EventPage from '../views/catalog/EventPage';
import ListProductPage from '../views/catalog/ListProductPage';
import CatalogProductDetailPage from '../views/catalog/ProductDetailPage';
import ReturnPolicyPage from '../views/catalog/ReturnPolicyPage';
import WarrantyPolicyPage from '../views/catalog/WarrantyPolicyPage';
import OrderPage from '../views/Order/OrderPage';
import OrderHistoryPage from '../views/Order/OrderHistoryPage';
import AfterSalesPage from '../views/Order/AfterSalesPage';
import ProductPage from '../views/Product/ProductPage';
import ProductCommentPage from '../views/ProductComment/ProductCommentPage';
import ProductCommentDetailPage from '../views/ProductComment/ProductCommentDetailPage';
import ProductDetailPage from '../views/ProductDetail/ProductDetailPage';
import ProductDetailInfoPage from '../views/ProductDetail/Detail';
import EditProductDetailPage from '../views/ProductDetail/EditProductDetailPage';
import RolePage from '../views/Role/RolePage';
import ReturnPage from '../views/Return/ReturnPage';
import ShipmentPage from '../views/Shipment/ShipmentPage';
import SizePage from '../views/Size/SizePage';
import UserPage from '../views/User/UserPage';
import VariantPage from '../views/Variant/VariantPage';
import VoucherPage from '../views/Voucher/VoucherPage';
import WarrantyPage from '../views/Warranty/WarrantyPage';

const withAdminPermission = (permission, page) => (
  <AdminPermissionRoute permission={permission}>{page}</AdminPermissionRoute>
);

export const AppRoutes = () => {
  return (
    <Routes>
      <Route path="/" element={<HomePage />} />
      <Route path="/events" element={<EventPage />} />
      <Route path="/products" element={<ListProductPage />} />
      <Route path="/products/:productId" element={<CatalogProductDetailPage />} />
      <Route path="/chinhsachbaohanh" element={<WarrantyPolicyPage />} />
      <Route path="/chinhsachtrahang" element={<ReturnPolicyPage />} />
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />
      <Route path="/profile" element={<ProfilePage />} />
      <Route path="/cart" element={<CartPage />} />
      <Route path="/cart/:cartId/edit" element={<EditCartPage />} />
      <Route path="/checkout" element={<CheckoutPage />} />
      <Route path="/checkout-success" element={<CheckoutSuccessPage />} />
      <Route path="/orders" element={<OrderHistoryPage />} />
      <Route path="/after-sales" element={<AfterSalesPage />} />
      <Route path="/admin" element={<AdminLayout />}>
        <Route index element={<AdminHomeRedirect />} />
        <Route path="no-access" element={<AdminAccessDeniedPage />} />
        <Route path="dashboard" element={withAdminPermission(ADMIN_PERMISSIONS.VIEW_REPORT, <DashboardPage />)} />
        <Route path="products" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_PRODUCT, <ProductPage />)} />
        <Route path="comments" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_CHAT, <ProductCommentPage />)} />
        <Route path="comments/:productId" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_CHAT, <ProductCommentDetailPage />)} />
        <Route path="products/:productId/details" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_PRODUCT, <ProductDetailPage />)} />
        <Route path="product-details/:detailId" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_PRODUCT, <ProductDetailInfoPage />)} />
        <Route path="product-details/:detailId/edit" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_PRODUCT, <EditProductDetailPage />)} />
        <Route path="brands" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_PRODUCT, <BrandPage />)} />
        <Route path="categories" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_PRODUCT, <CategoryPage />)} />
        <Route path="sizes" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_PRODUCT, <SizePage />)} />
        <Route path="variants" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_PRODUCT, <VariantPage />)} />
        <Route path="discount-events" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_DISCOUNT, <DiscountEventPage />)} />
        <Route path="discount-events/:eventId" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_DISCOUNT, <DiscountEventDetailPage />)} />
        <Route path="vouchers" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_DISCOUNT, <VoucherPage />)} />
        <Route path="orders" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_ORDER, <OrderPage />)} />
        <Route path="shipments" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_ORDER, <ShipmentPage />)} />
        <Route path="returns" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_ORDER, <ReturnPage />)} />
        <Route path="warranties" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_ORDER, <WarrantyPage />)} />
        <Route path="chats" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_CHAT, <ChatPage />)} />
        <Route path="users" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_USER, <UserPage />)} />
        <Route path="roles" element={withAdminPermission(ADMIN_PERMISSIONS.MANAGE_ROLE, <RolePage />)} />
      </Route>
    </Routes>
  );
};
