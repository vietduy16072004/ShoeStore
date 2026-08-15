import { requestJson } from './request';

const jsonOptions = (method, body, token) => ({
  method,
  headers: {
    'Content-Type': 'application/json',
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
  },
  body: body ? JSON.stringify(body) : undefined,
});

export const login = ({ username, password }) =>
  requestJson(
    '/Auth/login',
    jsonOptions('POST', {
      Username: username,
      Password: password,
    }),
  );

export const getGoogleConfig = () => requestJson('/Auth/google-config');

export const loginWithGoogle = (credential) =>
  requestJson(
    '/Auth/login-google',
    jsonOptions('POST', {
      Credential: credential,
    }),
  );

export const register = ({ username, password, email, fullname, phone, address, dateOfBirth }) =>
  requestJson(
    '/Auth/register',
    jsonOptions('POST', {
      Username: username,
      Password: password,
      Email: email,
      Fullname: fullname,
      Phone: phone || null,
      Address: address || null,
      DateOfBirth: dateOfBirth || null,
    }),
  );

export const forgotPassword = (email) =>
  requestJson(
    '/Auth/forgot-password',
    jsonOptions('POST', { Email: email }),
  );

export const getUserProfile = (token) =>
  requestJson('/Auth/profile', {
    headers: token ? { Authorization: `Bearer ${token}` } : undefined,
  });

export const updateUserProfile = (profile) =>
  requestJson(
    '/Auth/profile',
    jsonOptions('PUT', {
      Email: profile.email,
      Fullname: profile.fullname,
      Phone: profile.phone || null,
      Address: profile.address || null,
      DateOfBirth: profile.dateOfBirth || null,
    }),
  );

export const changePassword = ({ oldPassword, newPassword }) =>
  requestJson(
    '/Auth/change-password',
    jsonOptions('PUT', {
      OldPassword: oldPassword,
      NewPassword: newPassword,
    }),
  );

export const logout = () => requestJson('/Auth/logout', { method: 'POST' });
