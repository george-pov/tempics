import type { TemplateRef } from '@angular/core';

export interface DataTableColumn<Row extends object> {
  readonly key: Extract<keyof Row, string>;
  readonly header: string;
  readonly cell?: TemplateRef<{ $implicit: Row }>;
  readonly sortValue?: (row: Row) => string | number;
}
