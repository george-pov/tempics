import type { MessageSeverity } from '@app/shared/models/message-severity';
import type { DialogAction } from './dialog-action';

export interface DialogOptions<Id extends string = string> {
  readonly title: string;
  readonly message: string;
  readonly messageSeverity?: MessageSeverity;
  readonly actions: readonly [DialogAction<Id>, ...DialogAction<Id>[]];
}

export function deleteDialogOptions(
  label: string,
  message: string,
  title = `${label}?`,
): DialogOptions<'cancel' | 'delete'> {
  return {
    title,
    message,
    messageSeverity: 'warning',
    actions: [
      { id: 'cancel', label: 'Cancel' },
      { id: 'delete', label, primary: true, intent: 'destructive' },
    ],
  };
}
