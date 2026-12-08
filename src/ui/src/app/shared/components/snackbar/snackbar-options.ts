export interface SnackbarOptions {
  readonly message: string;
  readonly kind?: 'info' | 'warning' | 'error';
  /** Milliseconds before automatic dismissal. Defaults to 0 for manual dismissal. */
  readonly duration?: number;
}
