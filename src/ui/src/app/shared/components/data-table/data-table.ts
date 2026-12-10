import { Component, computed, input } from '@angular/core';
import { MatTableModule } from '@angular/material/table';
import type { DataTableColumn } from './data-table-column';

@Component({
  selector: 'app-data-table',
  imports: [MatTableModule],
  templateUrl: './data-table.html',
})
export class DataTable<Row extends object> {
  readonly label = input.required<string>();
  readonly rows = input.required<readonly Row[]>();
  readonly columns = input.required<readonly DataTableColumn<Row>[]>();

  protected readonly columnKeys = computed(() => this.columns().map((column) => column.key));
}
