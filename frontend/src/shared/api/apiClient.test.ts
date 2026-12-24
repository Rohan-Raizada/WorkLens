import { apiRequest, onSessionExpired, setAccessToken } from '@/shared/api/apiClient';
import { fakeApi } from '@/test/fakeApi';

const unauthorized = { status: 401, body: { errorCode: 'UNAUTHORIZED' } };
const refreshed = { status: 200, body: { accessToken: 'new', expiresIn: 900 } };

describe('apiClient auth refresh', () => {
  it('keeps the session when the refresh fails because the server is down', async () => {
    fakeApi({
      'GET /api/v1/things': unauthorized,
      'POST /api/v1/auth/refresh': { status: 503 },
    });
    const expired = vi.fn();
    onSessionExpired(expired);
    setAccessToken('old');

    await expect(apiRequest('/things')).rejects.toMatchObject({ status: 503 });
    expect(expired).not.toHaveBeenCalled();
  });

  it('PLT-S19: refreshes once after a 401 and replays the request', async () => {
    const calls = fakeApi({
      'GET /api/v1/things': [unauthorized, { status: 200, body: { ok: true } }],
      'POST /api/v1/auth/refresh': refreshed,
    });
    setAccessToken('old');

    await expect(apiRequest('/things')).resolves.toEqual({ ok: true });
    expect(calls).toEqual([
      'GET /api/v1/things',
      'POST /api/v1/auth/refresh',
      'GET /api/v1/things',
    ]);
  });

  it('PLT-S19: reports an expired session when the replay is refused too', async () => {
    fakeApi({ 'GET /api/v1/things': unauthorized, 'POST /api/v1/auth/refresh': refreshed });
    const expired = vi.fn();
    onSessionExpired(expired);
    setAccessToken('old');

    await expect(apiRequest('/things')).rejects.toMatchObject({ status: 401 });
    expect(expired).toHaveBeenCalledOnce();
  });
});
