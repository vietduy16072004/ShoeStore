import { requestJson } from './request';

const jsonOptions = (method, body) => ({
  method,
  headers: {
    'Content-Type': 'application/json',
  },
  body: JSON.stringify(body),
});

const normalizeDateValue = (value) => value || null;

export const getUsers = () => requestJson('/User');

export const getUserById = (userId) => requestJson(`/User/${userId}`);

export const createUser = (user) =>
  requestJson(
    '/User',
    jsonOptions('POST', {
      Username: user.username,
      Password: user.password,
      Fullname: user.fullname,
      Email: user.email,
      Phone: user.phone || null,
      DateOfBirth: normalizeDateValue(user.dateOfBirth),
      Address: user.address || null,
      Role_Id: Number(user.roleId),
    }),
  );

export const updateUser = (userId, user) =>
  requestJson(
    `/User/${userId}`,
    jsonOptions('PUT', {
      Fullname: user.fullname,
      Email: user.email,
      Phone: user.phone || null,
      DateOfBirth: normalizeDateValue(user.dateOfBirth),
      Address: user.address || null,
      Role_Id: Number(user.roleId),
    }),
  );

export const deactivateUser = (userId) =>
  requestJson(`/User/${userId}/deactivate`, {
    method: 'PATCH',
  });

export const activateUser = (userId) =>
  requestJson(`/User/${userId}/activate`, {
    method: 'PATCH',
  });
