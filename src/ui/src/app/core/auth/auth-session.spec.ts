import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import {
  BrowserAuthError,
  BrowserAuthErrorCodes,
  InteractionRequiredAuthError,
} from '@azure/msal-browser';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import { CONFIG_FIXTURE } from '@app/core/config/config-fixture';
import { SignInCancelled } from '@app/shared/api/sign-in-cancelled';
import { button } from '@app/testing/button';
import { waitForDialog } from '@app/testing/wait-for-dialog';
import { AUTH_CLIENT } from './auth-client';
import {
  ACCOUNT_FIXTURE as account,
  createAuthClient,
  pendingResponse,
} from './auth-client-fixture';
import { AuthSession } from './auth-session';

describe('AuthSession', () => {
  let client: ReturnType<typeof createAuthClient>;
  let session: AuthSession;

  beforeEach(() => {
    client = createAuthClient();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AUTH_CLIENT, useValue: client },
        { provide: RUNTIME_CONFIG, useValue: CONFIG_FIXTURE },
      ],
    });
    session = TestBed.inject(AuthSession);
  });

  it('completes a redirect before exposing a signed-in session', async () => {
    const redirect = pendingResponse({ account });
    client.handleRedirectPromise.mockReturnValue(redirect.promise);
    const ready = session.initialize();
    expect(session.isSignedIn()).toBe(false);
    redirect.finish();
    await ready;
    expect(client.getActiveAccount()).toBe(account);
    expect(session.isSignedIn()).toBe(true);
    expect(client.handleRedirectPromise).toHaveBeenCalledWith({ navigateToLoginRequestUrl: false });
  });

  it('restores the active account after a reload without starting a new sign-in', async () => {
    client.setActiveAccount(account);
    await session.initialize();
    expect(session.isSignedIn()).toBe(true);
    expect(client.loginRedirect).not.toHaveBeenCalled();
  });

  it('stays signed out when a cached account is not active', async () => {
    client.getAllAccounts.mockReturnValue([account]);
    await session.initialize();
    expect(session.isSignedIn()).toBe(false);
    expect(client.getActiveAccount()).toBeNull();
  });

  it('shows safe retry feedback when sign-in is cancelled or denied', async () => {
    client.handleRedirectPromise.mockRejectedValue(new Error('private identity details'));
    await session.initialize();
    expect(session.isSignedIn()).toBe(false);
    expect(session.errorMessage()).toContain('try again');
    expect(session.errorMessage()).not.toContain('private');
  });

  it('requests the configured API scope at sign-in', async () => {
    await session.signIn();
    expect(client.loginRedirect).toHaveBeenCalledExactlyOnceWith({
      scopes: CONFIG_FIXTURE.auth.apiScopes,
    });
  });

  it('ignores repeated sign-in while a redirect is pending', async () => {
    const redirect = pendingResponse(undefined);
    client.loginRedirect.mockReturnValue(redirect.promise);
    const pending = session.signIn();
    await session.signIn();
    expect(client.loginRedirect).toHaveBeenCalledOnce();
    expect(session.isBusy()).toBe(true);
    redirect.finish();
    await pending;
  });

  it('clears busy state and gives retry feedback after sign-in failure', async () => {
    client.loginRedirect.mockRejectedValue(new Error('private provider detail'));
    await session.signIn();
    expect(session.isBusy()).toBe(false);
    expect(session.errorMessage()).toContain('try again');
  });

  it('acquires an API access token for the active account, never the ID token', async () => {
    client.setActiveAccount(account);
    expect(await session.acquireApiToken()).toBe('api-access-token');
    expect(client.acquireTokenSilent).toHaveBeenCalledWith({
      account,
      scopes: CONFIG_FIXTURE.auth.apiScopes,
    });
  });

  it('rejects token requests while signed out', async () => {
    await expect(session.acquireApiToken()).rejects.toThrow('Sign in');
    expect(client.acquireTokenSilent).not.toHaveBeenCalled();
  });

  it('prevents pending and new requests from using a silent token after sign-out starts', async () => {
    client.setActiveAccount(account);
    const silent = pendingResponse({ account, accessToken: 'late-token' });
    const logout = pendingResponse(undefined);
    client.acquireTokenSilent.mockReturnValueOnce(silent.promise);
    client.logoutRedirect.mockReturnValueOnce(logout.promise);

    const pending = session.acquireApiToken();
    const signingOut = session.signOut();
    const duringSignOut = session.acquireApiToken();
    silent.finish();

    await expect(duringSignOut).rejects.toThrow('Sign in');
    await expect(pending).rejects.toBeInstanceOf(SignInCancelled);
    expect(client.acquireTokenSilent).toHaveBeenCalledOnce();
    logout.finish();
    await signingOut;
  });

  it('rejects an empty API access token', async () => {
    client.setActiveAccount(account);
    client.acquireTokenSilent.mockResolvedValue({
      account,
      accessToken: '',
      idToken: 'not-an-access-token',
    });
    await expect(session.acquireApiToken()).rejects.toThrow('No API access token');
  });

  it('shares one user-initiated popup between requests before and during renewal', async () => {
    expireSession();
    const first = session.acquireApiToken();
    const second = session.acquireApiToken();
    const signIn = button(await waitForDialog(), 'Sign in');
    expect(client.acquireTokenPopup).not.toHaveBeenCalled();
    expect(session.isBusy()).toBe(true);
    const third = session.acquireApiToken();
    signIn.click();
    expect(client.acquireTokenSilent).toHaveBeenCalledOnce();
    expect(client.acquireTokenPopup).toHaveBeenCalledExactlyOnceWith({
      account,
      scopes: CONFIG_FIXTURE.auth.apiScopes,
    });
    expect(await Promise.all([first, second, third])).toEqual(Array(3).fill('renewed-token'));
    expect(session.isBusy()).toBe(false);
    expect(client.loginRedirect).not.toHaveBeenCalled();
  });

  it('cancels all pending requests and allows a later attempt', async () => {
    expireSession();
    const first = expect(session.acquireApiToken()).rejects.toBeInstanceOf(SignInCancelled);
    const second = expect(session.acquireApiToken()).rejects.toBeInstanceOf(SignInCancelled);
    button(await waitForDialog(), 'Cancel').click();
    await Promise.all([first, second]);
    expect(client.acquireTokenPopup).not.toHaveBeenCalled();
    expect(session.isBusy()).toBe(false);
    expect(await session.acquireApiToken()).toBe('api-access-token');
  });

  it('prevents dismissal while the sign-in popup is still open', async () => {
    const { token, finish, dialog } = await openPendingPopup();
    const cancel = button(dialog, 'Cancel');
    await vi.waitFor(() => expect(cancel.disabled).toBe(true));
    document.querySelector<HTMLElement>('.cdk-overlay-backdrop')!.click();
    // A disabled Material button passes pointer clicks through to its host.
    cancel.closest<HTMLElement>('app-button')!.click();
    await session.signOut();
    expect(client.logoutRedirect).not.toHaveBeenCalled();
    finish();
    expect(await token).toBe('renewed-token');
    expect(session.isBusy()).toBe(false);
  });

  it('cancels on navigation but stays busy until the popup finishes', async () => {
    const { token, finish } = await openPendingPopup();
    const cancelled = expect(token).rejects.toBeInstanceOf(SignInCancelled);
    await TestBed.inject(Router).navigateByUrl('/');
    await cancelled;
    expect(document.querySelector('[role="dialog"]')).toBeNull();
    expect(session.isBusy()).toBe(true);
    await session.signOut();
    expect(client.logoutRedirect).not.toHaveBeenCalled();
    finish();
    await vi.waitFor(() => expect(session.isBusy()).toBe(false));
    expect(await session.acquireApiToken()).toBe('api-access-token');
  });

  it.each([
    {
      error: new BrowserAuthError(BrowserAuthErrorCodes.popupWindowError),
      message: 'Allow pop-ups',
    },
    { error: new Error('private provider details'), message: 'try again' },
  ])('keeps the prompt open for retry with "$message" feedback', async ({ error, message }) => {
    client.acquireTokenPopup.mockRejectedValueOnce(error);
    const { token, signIn, dialog } = await tryRenewal();
    await vi.waitFor(() =>
      expect(document.querySelector('[role="alert"]')?.textContent).toContain(message),
    );
    expect(document.body.textContent).not.toContain('private');
    expect(button(dialog, 'Cancel').disabled).toBe(false);
    signIn.click();
    expect(await token).toBe('renewed-token');
  });

  it('keeps the original account when the popup returns a different user', async () => {
    client.acquireTokenPopup.mockResolvedValueOnce({
      account: { ...account, localAccountId: 'other-user' },
      accessToken: 'other-token',
    });
    const { token, signIn } = await tryRenewal();
    await vi.waitFor(() =>
      expect(document.querySelector('[role="alert"]')?.textContent).toContain('same account'),
    );
    expect(client.getActiveAccount()).toBe(account);
    signIn.click();
    expect(await token).toBe('renewed-token');
  });

  it('passes failures through without an automatic retry or redirect loop', async () => {
    client.setActiveAccount(account);
    client.acquireTokenSilent.mockRejectedValue(new Error('network failure'));
    await expect(session.acquireApiToken()).rejects.toThrow('network failure');
    expect(client.acquireTokenPopup).not.toHaveBeenCalled();
    expect(document.querySelector('[role="dialog"]')).toBeNull();
  });

  it('ends the provider session for the active account on sign-out', async () => {
    client.setActiveAccount(account);
    await session.initialize();
    await session.signOut();
    expect(client.logoutRedirect).toHaveBeenCalledWith({ account });
    expect(session.isSignedIn()).toBe(false);
  });

  async function openPendingPopup() {
    const { promise, finish } = pendingResponse({ account, accessToken: 'renewed-token' });
    client.acquireTokenPopup.mockReturnValueOnce(promise);
    const { token, dialog } = await tryRenewal();
    return { token, dialog, finish };
  }

  async function tryRenewal() {
    expireSession();
    const token = session.acquireApiToken();
    const dialog = await waitForDialog();
    const signIn = button(dialog, 'Sign in');
    signIn.click();
    return { token, dialog, signIn };
  }

  function expireSession() {
    client.setActiveAccount(account);
    client.acquireTokenSilent.mockRejectedValueOnce(new InteractionRequiredAuthError());
  }
});
