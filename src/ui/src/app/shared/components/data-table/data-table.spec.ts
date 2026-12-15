import { TestBed } from '@angular/core/testing';
import { DataTable } from './data-table';

describe('DataTable', () => {
  it('shows custom headers and binds values in the configured column order', async () => {
    const fixture = TestBed.createComponent(DataTable);
    fixture.componentRef.setInput('label', 'Inventory');
    fixture.componentRef.setInput('columns', [
      { key: 'quantity', header: 'In stock' },
      { key: 'item', header: 'Product name' },
    ]);
    fixture.componentRef.setInput('rows', [
      { item: 'Notebook', quantity: 4 },
      { item: 'Pencil', quantity: 0 },
    ]);
    await fixture.whenStable();

    const root: HTMLElement = fixture.nativeElement;
    const table = root.querySelector<HTMLTableElement>('table[aria-label="Inventory"]')!;
    const cells = (row: HTMLTableRowElement) =>
      Array.from(row.cells, (cell) => cell.textContent.trim());

    expect(Array.from(table.querySelectorAll<HTMLTableRowElement>('thead tr'), cells)).toEqual([
      ['In stock', 'Product name'],
    ]);
    expect(Array.from(table.querySelectorAll<HTMLTableRowElement>('tbody tr'), cells)).toEqual([
      ['4', 'Notebook'],
      ['0', 'Pencil'],
    ]);
  });
});
