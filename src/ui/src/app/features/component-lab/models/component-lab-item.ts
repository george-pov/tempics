import type { Type } from '@angular/core';

export interface ComponentLabItem {
  readonly label: string;
  readonly component: Type<unknown>;
}
