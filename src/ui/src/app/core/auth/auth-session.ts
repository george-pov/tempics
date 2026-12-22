import { computed, inject, Injectable, signal } from '@angular/core';
import {
  type AccountInfo,
  type AuthenticationResult,
  BrowserAuthError,
  BrowserAuthErrorCodes,
  InteractionRequiredAuthError,
} from '@azure/msal-browser';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import { SignInCancelled } from '@app/shared/api/sign-in-cancelled';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { AUTH_CLIENT } from './auth-client';
import { injectRenewalDialog, type RenewalFailure } from './renewal-dialog/inject-renewal-dialog';

type Interaction = 'redirect' | 'renewal';
type PopupResult =
  { readonly status: 'success'; readonly token: string } | { readonly status: RenewalFailure };

@Injectable({ providedIn: 'root' })
export class AuthSession {
  private readonly client = inject(AUTH_CLIENT);
  private readonly config = inject(RUNTIME_CONFIG).auth;
  private readonly openRenewalDialog = injectRenewalDialog();
  private readonly signedIn = signal(false);
  private readonly interaction = signal<Interaction | null>(null);
  private readonly popup = signal<Promise<PopupResult> | null>(null);
  private readonly error = signal('');
  private tokenRequest?: Promise<string>;

  readonly isSignedIn = this.signedIn.asReadonly();
  readonly isBusy = computed(() => this.interaction() !== null || this.popup() !== null);
  readonly errorMessage = this.error.asReadonly();

  async initialize(): Promise<void> {
    await this.client.initialize();
    try {
      const result = await this.client.handleRedirectPromise({ navigateToLoginRequestUrl: false });
      const account = result?.account ?? this.client.getActiveAccount();
      this.client.setActiveAccount(account);
      this.signedIn.set(account !== null);
    } catch {
      this.client.setActiveAccount(null);
      this.signedIn.set(false);
      this.error.set(COMMON_MESSAGES.signInError);
    }
  }

  signIn(): Promise<void> {
    return this.runRedirect(
      () => this.client.loginRedirect({ scopes: [...this.config.apiScopes] }),
      'Could not open sign-in. Please try again.',
    );
  }

  signOut(): Promise<void> {
    return this.runRedirect(async () => {
      await this.client.logoutRedirect({ account: this.client.getActiveAccount() ?? undefined });
      this.signedIn.set(false);
    }, 'Could not sign out. Please try again.');
  }

  private async runRedirect(action: () => Promise<void>, failureMessage: string): Promise<void> {
    if (this.isBusy()) return;
    this.interaction.set('redirect');
    this.error.set('');
    try {
      await action();
    } catch {
      this.error.set(failureMessage);
    } finally {
      this.interaction.set(null);
    }
  }

  async acquireApiToken(): Promise<string> {
    const account = this.activeAccount();
    if (!account) throw new Error('Sign in to continue');

    this.tokenRequest ??= this.getAccessToken(account).finally(() => {
      this.tokenRequest = undefined;
    });
    return this.tokenRequest;
  }

  private async getAccessToken(account: AccountInfo): Promise<string> {
    // A previous page's popup may still be open after its dialog was canceled.
    const popup = this.popup();
    if (popup) await popup;

    const token = await this.silentToken(account);
    if (!this.activeAccount()) throw new SignInCancelled();
    return token ?? this.renewSession(account);
  }

  private activeAccount(): AccountInfo | null {
    return this.interaction() === 'redirect' ? null : this.client.getActiveAccount();
  }

  private async silentToken(account: AccountInfo): Promise<string | undefined> {
    try {
      const result = await this.client.acquireTokenSilent(this.apiRequest(account));
      return accessTokenFor(account, result);
    } catch (error) {
      if (!(error instanceof InteractionRequiredAuthError)) throw error;
      return undefined;
    }
  }

  private async renewSession(account: AccountInfo): Promise<string> {
    this.interaction.set('renewal');
    let token: string | undefined;
    try {
      const confirmed = await this.openRenewalDialog(async () => {
        const result = await this.signInWithPopup(account);
        if (result.status === 'success') token = result.token;
        return result.status;
      });
      if (!confirmed || !token) throw new SignInCancelled();
      return token;
    } finally {
      this.interaction.set(null);
    }
  }

  private signInWithPopup(account: AccountInfo): Promise<PopupResult> {
    const pending = this.acquirePopupToken(account).finally(() => this.popup.set(null));
    this.popup.set(pending);
    return pending;
  }

  private async acquirePopupToken(account: AccountInfo): Promise<PopupResult> {
    try {
      const result = await this.client.acquireTokenPopup(this.apiRequest(account));
      const token = accessTokenFor(account, result);
      return token ? { status: 'success', token } : { status: 'wrongAccount' };
    } catch (error) {
      const blocked =
        error instanceof BrowserAuthError &&
        error.errorCode === BrowserAuthErrorCodes.popupWindowError;
      return { status: blocked ? 'popupBlocked' : 'failed' };
    }
  }

  private apiRequest(account: AccountInfo) {
    return { account, scopes: [...this.config.apiScopes] };
  }
}

function accessTokenFor(expected: AccountInfo, result: AuthenticationResult): string | undefined {
  const actual = result.account;
  if (
    actual?.homeAccountId !== expected.homeAccountId ||
    actual.tenantId !== expected.tenantId ||
    actual.localAccountId !== expected.localAccountId
  ) {
    return undefined;
  }
  if (!result.accessToken) throw new Error('No API access token was returned');
  return result.accessToken;
}
