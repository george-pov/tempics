import type { AccountInfo } from '@azure/msal-browser';
import { vi } from 'vitest';

export const ACCOUNT_FIXTURE: AccountInfo = {
  homeAccountId: 'fixture-account',
  tenantId: 'tenant',
  localAccountId: 'local-account',
  environment: 'tenant.example.test',
  username: 'test@example.test',
};

export function createAuthClient(initialAccount: AccountInfo | null = null) {
  let active = initialAccount;
  const account = initialAccount ?? ACCOUNT_FIXTURE;
  return {
    initialize: vi.fn().mockResolvedValue(undefined),
    handleRedirectPromise: vi.fn().mockResolvedValue(null),
    getActiveAccount: vi.fn(() => active),
    getAllAccounts: vi.fn((): AccountInfo[] => []),
    setActiveAccount: vi.fn((value: AccountInfo | null) => {
      active = value;
    }),
    loginRedirect: vi.fn().mockResolvedValue(undefined),
    logoutRedirect: vi.fn(async () => {
      active = null;
    }),
    acquireTokenSilent: vi
      .fn()
      .mockResolvedValue({ account, accessToken: 'api-access-token', idToken: 'id-token' }),
    acquireTokenPopup: vi.fn().mockResolvedValue({ account, accessToken: 'renewed-token' }),
  };
}

export function pendingResponse<T>(value: T) {
  let finish!: () => void;
  const promise = new Promise<T>((resolve) => {
    finish = () => resolve(value);
  });
  return { promise, finish };
}
