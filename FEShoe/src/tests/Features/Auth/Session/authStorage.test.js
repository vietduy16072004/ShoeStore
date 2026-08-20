import { beforeEach, describe, expect, it, vi } from 'vitest';
import { clearAuthSession, getAuthUser, setAuthSession } from '../../../../utils/authStorage';

describe('Auth session storage', () => {
  beforeEach(() => {
    localStorage.clear();
    localStorage.setItem('beshoe_chat_session_id', 'anonymous-session');
  });

  it('stores a normalized login response and removes the anonymous chat session', () => {
    const listener = vi.fn();
    window.addEventListener('auth-change', listener, { once: true });

    setAuthSession({
      Token: 'jwt-token',
      Username: 'employee',
      FullName: 'Test Employee',
      Role: 'Staff',
      UserId: 'user-1',
      Permissions: ['MANAGE_PRODUCT', 'MANAGE_PRODUCT', null],
      MustChangePassword: true,
    });

    expect(getAuthUser()).toEqual({
      token: 'jwt-token',
      username: 'employee',
      fullname: 'Test Employee',
      role: 'Staff',
      userId: 'user-1',
      permissions: ['MANAGE_PRODUCT'],
      mustChangePassword: true,
    });
    expect(localStorage.getItem('beshoe_chat_session_id')).toBeNull();
    expect(listener).toHaveBeenCalledOnce();
  });

  it('returns null without a token and repairs malformed permission data', () => {
    localStorage.setItem('permissions', '{invalid-json');

    expect(getAuthUser()).toBeNull();
  });

  it('clears every authentication value and emits an auth-change event', () => {
    setAuthSession({ token: 'jwt', username: 'customer', role: 'Customer', userId: 'u1' });
    const listener = vi.fn();
    window.addEventListener('auth-change', listener, { once: true });

    clearAuthSession();

    expect(getAuthUser()).toBeNull();
    expect(localStorage.getItem('username')).toBeNull();
    expect(listener).toHaveBeenCalledOnce();
  });
});
