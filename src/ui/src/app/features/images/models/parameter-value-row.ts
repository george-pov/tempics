import type { FormControl } from '@angular/forms';

export interface ParameterValueRow {
  readonly id: string;
  readonly name: string;
  readonly control: FormControl<string>;
}
