import type { DialogAction } from './dialog-action';

export interface DialogOptions<Id extends string = string> {
  readonly title: string;
  readonly message: string;
  readonly kind?: 'info' | 'warning' | 'error';
  readonly actions: readonly [DialogAction<Id>, ...DialogAction<Id>[]];
}
