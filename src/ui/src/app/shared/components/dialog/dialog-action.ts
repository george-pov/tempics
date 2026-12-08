import type { ButtonIntent } from '@app/shared/components/button/button';

export interface DialogAction<Id extends string = string> {
  readonly id: Id;
  readonly label: string;
  readonly primary?: boolean;
  readonly variant?: ButtonIntent;
}
