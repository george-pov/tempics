import { TestBed } from '@angular/core/testing';
import { DataTable } from './data-table';

describe('DataTable', () => {
  async function pagedTable() {
    const fixture = TestBed.createComponent(DataTable);
    const rows = Array.from({ length: 52 }, (_, index) => ({ quantity: 52 - index }));
    fixture.componentRef.setInput('label', 'Inventory');
    fixture.componentRef.setInput('columns', [{ key: 'quantity', header: 'In stock' }]);
    fixture.componentRef.setInput('rows', rows);
    await fixture.whenStable();

    const root: HTMLElement = fixture.nativeElement;
    const values = () =>
      Array.from(root.querySelectorAll('td'), (cell) => Number(cell.textContent));
    const next = root.querySelector<HTMLButtonElement>('button[aria-label="Next page"]')!;
    const previous = root.querySelector<HTMLButtonElement>('button[aria-label="Previous page"]')!;
    return { fixture, root, values, next, previous, rows };
  }

  it('starts with ten rows and lets users select 25 or 50 rows per page', async () => {
    const { fixture, root, values, next, previous } = await pagedTable();
    expect(values()).toHaveLength(10);
    expect(previous.getAttribute('aria-disabled')).toBe('true');
    const size = root.querySelector<HTMLElement>('[role="combobox"]')!;
    for (const count of [25, 50]) {
      size.click();
      await fixture.whenStable();
      const options = Array.from(document.querySelectorAll<HTMLElement>('[role="option"]'));
      expect(options.map((option) => option.textContent.trim())).toEqual(['10', '25', '50']);
      options.find((option) => option.textContent.trim() === String(count))!.click();
      await fixture.whenStable();
      expect(values()).toHaveLength(count);
    }

    next.click();
    await fixture.whenStable();
    expect(values()).toEqual([2, 1]);
    expect(next.getAttribute('aria-disabled')).toBe('true');
    previous.click();
    await fixture.whenStable();
    expect(values()[0]).toBe(52);
  });

  it('sorts the full list before paging and returns to the first page', async () => {
    const { fixture, root, values, next } = await pagedTable();
    next.click();
    await fixture.whenStable();
    expect(values()[0]).toBe(42);
    root.querySelector<HTMLElement>('th [role="button"]')!.click();
    await fixture.whenStable();
    expect(values()).toEqual([1, 2, 3, 4, 5, 6, 7, 8, 9, 10]);
    next.click();
    await fixture.whenStable();
    expect(values()[0]).toBe(11);
  });

  it('shows the first page when the replacement list is shorter', async () => {
    const { fixture, values, next, rows } = await pagedTable();
    next.click();
    await fixture.whenStable();
    fixture.componentRef.setInput('rows', rows.slice(0, 2));
    await fixture.whenStable();
    expect(values()).toEqual([52, 51]);
  });

  it('cycles through ascending, descending and original order without changing the input', async () => {
    const fixture = TestBed.createComponent(DataTable);
    fixture.componentRef.setInput('label', 'Inventory');
    fixture.componentRef.setInput('columns', [{ key: 'quantity', header: 'In stock' }]);
    fixture.componentRef.setInput(
      'rows',
      Object.freeze([{ quantity: 2 }, { quantity: 10 }, { quantity: 1 }]),
    );
    await fixture.whenStable();

    const root: HTMLElement = fixture.nativeElement;
    const header = root.querySelector('th')!;
    const button = header.querySelector<HTMLElement>('[role="button"]')!;
    const values = () =>
      Array.from(root.querySelectorAll('td'), (cell) => Number(cell.textContent));

    button.click();
    await fixture.whenStable();
    expect(header.getAttribute('aria-sort')).toBe('ascending');
    expect(values()).toEqual([1, 2, 10]);

    button.click();
    await fixture.whenStable();
    expect(header.getAttribute('aria-sort')).toBe('descending');
    expect(values()).toEqual([10, 2, 1]);

    button.click();
    await fixture.whenStable();
    expect(values()).toEqual([2, 10, 1]);
  });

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
