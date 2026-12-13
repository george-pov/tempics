import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input, type TemplateRef } from '@angular/core';
import { MatTableModule } from '@angular/material/table';
import type { DataTableColumn } from './data-table-column';

@Component({
  selector: 'app-data-table',
  imports: [MatTableModule, NgTemplateOutlet],
  templateUrl: './data-table.html',
  styleUrl: './data-table.scss',
})
export class DataTable<Row extends object> {
  readonly label = input.required<string>();
  readonly rows = input.required<readonly Row[]>();
  readonly columns = input.required<readonly DataTableColumn<Row>[]>();
  readonly rowActions = input<TemplateRef<{ $implicit: Row }>>();

  protected readonly textColumns = computed(() =>
    this.columns().map((column) => ({ ...column, id: `data-${column.key}` })),
  );
  protected readonly columnIds = computed(() => {
    const ids = this.textColumns().map((column) => column.id);
    if (this.rowActions()) ids.push('actions');
    return ids;
  });
}
