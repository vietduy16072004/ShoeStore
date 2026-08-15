import { Navigate } from 'react-router-dom';
import {
  getDefaultAdminPath,
  hasAdminPermission,
  isCustomerRole,
} from '../../utils/adminPermissions';
import { getAuthUser } from '../../utils/authStorage';

export const AdminHomeRedirect = () => {
  const user = getAuthUser();

  if (!user?.token) return <Navigate to="/login" replace />;
  if (isCustomerRole(user.role)) return <Navigate to="/" replace />;

  return <Navigate to={getDefaultAdminPath(user)} replace />;
};

const AdminPermissionRoute = ({ permission, children }) => {
  const user = getAuthUser();

  if (!user?.token) return <Navigate to="/login" replace />;
  if (isCustomerRole(user.role)) return <Navigate to="/" replace />;

  if (!hasAdminPermission(user, permission)) {
    return <Navigate to={getDefaultAdminPath(user)} replace />;
  }

  return children;
};

export default AdminPermissionRoute;
