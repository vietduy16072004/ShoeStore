import { requestJson } from './request';

const jsonOptions = (method, body) => ({
  method,
  headers: {
    'Content-Type': 'application/json',
  },
  body: JSON.stringify(body),
});

const toPayload = (role) => ({
  Role_Name: role.roleName,
  Description: role.description || null,
  IsActive: Boolean(role.isActive),
  PermissionIds: role.permissionIds || [],
});

const noStoreOptions = {
  cache: 'no-store',
};

export const getPermissions = () => requestJson('/admin/Role/permissions', noStoreOptions);

export const getRoles = () => requestJson('/admin/Role', noStoreOptions);

export const getRoleOptions = () => requestJson('/admin/Role/options', noStoreOptions);

export const getRoleById = (roleId) => requestJson(`/admin/Role/${roleId}`, noStoreOptions);

export const createRole = (role) =>
  requestJson('/admin/Role', jsonOptions('POST', toPayload(role)));

export const updateRole = (roleId, role) =>
  requestJson(`/admin/Role/${roleId}`, jsonOptions('PUT', toPayload(role)));

export const deleteRole = (roleId) =>
  requestJson(`/admin/Role/${roleId}`, {
    method: 'DELETE',
  });
