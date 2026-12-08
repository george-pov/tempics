import type { DialogOptions } from './dialog-options';

export interface DialogData {
  readonly options: DialogOptions;
  readonly titleId: string;
  readonly messageId: string;
}
