import type { MessageSeverity } from '@app/shared/models/message-severity';

export interface SnackbarOptions {
  readonly message: string;
  readonly messageSeverity?: MessageSeverity;
  /** Milliseconds before automatic dismissal. Defaults to 0 for manual dismissal. */
  readonly duration?: number;
}
