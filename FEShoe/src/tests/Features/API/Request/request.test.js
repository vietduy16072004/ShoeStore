import { beforeEach, describe, expect, it, vi } from 'vitest';
import { requestJson } from '../../../../api/request';
import { setAuthSession } from '../../../../utils/authStorage';

describe('Shared API request client', () => {
  beforeEach(() => {
    vi.stubGlobal('fetch', vi.fn());
  });

  it('adds the JWT bearer token and returns the data envelope', async () => {
    setAuthSession({ token: 'test-jwt', username: 'staff', role: 'Staff', userId: 'u1' });
    fetch.mockResolvedValue(new Response(JSON.stringify({ success: true, data: { id: 5 } }), {
      status: 200,
      headers: { 'Content-Type': 'application/json' },
    }));

    const result = await requestJson('/products/5');

    expect(result).toEqual({ id: 5 });
    const [, options] = fetch.mock.calls[0];
    expect(options.headers.get('Authorization')).toBe('Bearer test-jwt');
  });

  it('combines backend validation messages into a readable error', async () => {
    fetch.mockResolvedValue(new Response(JSON.stringify({
      success: false,
      message: 'Dữ liệu không hợp lệ.',
      errors: { Email: ['Email không hợp lệ.'], Phone: ['Số điện thoại không hợp lệ.'] },
    }), { status: 400 }));

    const error = await requestJson('/checkout').catch((caughtError) => caughtError);
    expect(error.message).toContain('Email không hợp lệ.');
    expect(error.message).toContain('Số điện thoại không hợp lệ.');
  });

  it('turns a non-JSON server response into a bounded readable error', async () => {
    fetch.mockResolvedValue(new Response('<html><body>Proxy failure</body></html>', { status: 500 }));

    await expect(requestJson('/failure')).rejects.toThrow('Proxy failure');
  });
});
