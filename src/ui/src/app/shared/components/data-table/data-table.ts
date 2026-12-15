import { LiveAnnouncer } from '@angular/cdk/a11y';
import { NgTemplateOutlet } from '@angular/common';
import {
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  signal,
  type TemplateRef,
} from '@angular/core';
import { MatPaginator, type PageEvent } from '@angular/material/paginator';
import { MatSortModule, type Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import type { DataTableColumn } from './data-table-column';

const COLLATOR = new Intl.Collator(undefined, { numeric: true, sensitivity: 'base' });

@Component({
  selector: 'app-data-table',
  imports: [MatPaginator, MatSortModule, MatTableModule, NgTemplateOutlet],
  templateUrl: './data-table.html',
  styleUrl: './data-table.scss',
})
export class DataTable<Row extends object> {
  private readonly announcer = inject(LiveAnnouncer);
  private readonly sort = signal<Sort>({ active: '', direction: '' });

  readonly label = input.required<string>();
  readonly rows = input.required<readonly Row[]>();
  readonly columns = input.required<readonly DataTableColumn<Row>[]>();
  readonly rowActions = input<TemplateRef<{ $implicit: Row }>>();
  readonly isPaginated = input(true);

  private readonly sortColumn = computed(() =>
    this.columns().find((column) => column.key === this.sort().active),
  );
  private readonly sortedRows = computed(() => {
    const rows = this.rows();
    const column = this.sortColumn();
    const { direction } = this.sort();
    if (!column || !direction) return rows;

    const value = column.sortValue ?? ((row: Row) => row[column.key]);
    const order = direction === 'asc' ? 1 : -1;
    return [...rows].sort((a, b) => {
      const left = value(a);
      const right = value(b);
      const comparison =
        typeof left === 'number' && typeof right === 'number'
          ? left - right
          : COLLATOR.compare(String(left), String(right));
      return comparison * order;
    });
  });

  protected readonly pageSizeOptions = [10, 25, 50] as const;
  protected readonly pageSize = signal<number>(this.pageSizeOptions[0]);
  protected readonly pageIndex = linkedSignal({ source: this.sortedRows, computation: () => 0 });
  protected readonly pageRows = computed(() => {
    const rows = this.sortedRows();
    if (!this.isPaginated()) return rows;

    const size = this.pageSize();
    const start = this.pageIndex() * size;
    return rows.slice(start, start + size);
  });

  protected readonly dataColumns = computed(() =>
    this.columns().map((column) => ({ ...column, id: `data-${column.key}` })),
  );
  protected readonly columnIds = computed(() => {
    const ids = this.dataColumns().map((column) => column.id);
    if (this.rowActions()) ids.push('actions');
    return ids;
  });

  protected changePage(page: PageEvent): void {
    this.pageSize.set(page.pageSize);
    this.pageIndex.set(page.pageIndex);
  }

  protected changeSort(sort: Sort): void {
    this.sort.set(sort);
    const column = this.sortColumn();
    const direction = sort.direction === 'asc' ? 'ascending' : 'descending';
    void this.announcer.announce(
      column && sort.direction ? `Sorted by ${column.header}, ${direction}.` : 'Sorting cleared.',
    );
  }
}
