import { SignInCancelled } from './api/sign-in-cancelled';
import { getRequestErrorMessage } from './request-error-message';

describe('getRequestErrorMessage', () => {
  it('uses the sign-in cancellation message instead of exception details or the fallback', () => {
    const error = new SignInCancelled('private sign-in details');
    expect(getRequestErrorMessage(error, 'Save failed.')).toBe(
      'Sign-in canceled. Try again to continue.',
    );
  });

  it('defaults to a safe load error', () => {
    expect(getRequestErrorMessage(new Error('private details'))).toBe('Could not load data.');
  });

  it('uses the action fallback for an unknown error', () => {
    expect(getRequestErrorMessage({ message: 'private details' }, 'Delete failed.')).toBe(
      'Delete failed.',
    );
  });
});
