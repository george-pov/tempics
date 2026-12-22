import { SignInCancelled } from './api/sign-in-cancelled';
import { COMMON_MESSAGES } from './common-messages';

export function getRequestErrorMessage(
  error: unknown,
  fallback: string = COMMON_MESSAGES.loadError,
): string {
  return error instanceof SignInCancelled ? COMMON_MESSAGES.signInCancelled : fallback;
}
