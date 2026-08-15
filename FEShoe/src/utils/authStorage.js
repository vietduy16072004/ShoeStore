const TOKEN_KEY = 'jwt_token';
const USERNAME_KEY = 'username';
const FULLNAME_KEY = 'fullname';
const ROLE_KEY = 'role';
const USER_ID_KEY = 'user_id';
const PERMISSIONS_KEY = 'permissions';
const MUST_CHANGE_PASSWORD_KEY = 'must_change_password';
const ANONYMOUS_CHAT_SESSION_KEY = 'beshoe_chat_session_id';

const firstValue = (...values) => values.find((value) => value !== undefined && value !== null && value !== '');

export const getAuthUser = () => {
  const token = localStorage.getItem(TOKEN_KEY);
  if (!token) return null;

  const username = localStorage.getItem(USERNAME_KEY) || '';
  const fullname = localStorage.getItem(FULLNAME_KEY) || username;

  let permissions = [];
  try {
    const storedPermissions = JSON.parse(localStorage.getItem(PERMISSIONS_KEY) || '[]');
    if (Array.isArray(storedPermissions)) permissions = storedPermissions;
  } catch {
    localStorage.removeItem(PERMISSIONS_KEY);
  }

  return {
    token,
    username,
    fullname,
    role: localStorage.getItem(ROLE_KEY) || '',
    userId: localStorage.getItem(USER_ID_KEY) || '',
    permissions,
    mustChangePassword: localStorage.getItem(MUST_CHANGE_PASSWORD_KEY) === 'true',
  };
};

export const setAuthSession = (data) => {
  const token = firstValue(data.token, data.Token);
  const username = firstValue(data.username, data.Username);
  const fullname = firstValue(data.fullname, data.fullName, data.Fullname, data.FullName, username);
  const role = firstValue(data.role, data.Role);
  const userId = firstValue(data.userId, data.UserId, data.user_Id, data.User_Id);
  const permissions = firstValue(data.permissions, data.Permissions);
  const mustChangePassword = firstValue(data.mustChangePassword, data.MustChangePassword);

  if (token) localStorage.setItem(TOKEN_KEY, token);
  if (username) localStorage.setItem(USERNAME_KEY, username);
  if (fullname) localStorage.setItem(FULLNAME_KEY, fullname);
  if (role) localStorage.setItem(ROLE_KEY, role);
  if (userId) localStorage.setItem(USER_ID_KEY, userId);
  if (Array.isArray(permissions)) {
    localStorage.setItem(
      PERMISSIONS_KEY,
      JSON.stringify([...new Set(permissions.filter(Boolean).map(String))]),
    );
  } else if (token && userId) {
    localStorage.removeItem(PERMISSIONS_KEY);
  }
  if (typeof mustChangePassword === 'boolean') {
    localStorage.setItem(MUST_CHANGE_PASSWORD_KEY, String(mustChangePassword));
  }
  localStorage.removeItem(ANONYMOUS_CHAT_SESSION_KEY);

  window.dispatchEvent(new Event('auth-change'));
};

export const clearAuthSession = () => {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(USERNAME_KEY);
  localStorage.removeItem(FULLNAME_KEY);
  localStorage.removeItem(ROLE_KEY);
  localStorage.removeItem(USER_ID_KEY);
  localStorage.removeItem(PERMISSIONS_KEY);
  localStorage.removeItem(MUST_CHANGE_PASSWORD_KEY);
  localStorage.removeItem(ANONYMOUS_CHAT_SESSION_KEY);

  window.dispatchEvent(new Event('auth-change'));
};
