import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { SignInCancelled } from '@app/shared/api/sign-in-cancelled';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateListResponse } from '@app/shared/api/templates/models/template-list-response';
import type { TemplateSummary } from '@app/shared/api/templates/models/template-summary';
import { TemplateListPage } from './template-list-page';

describe('TemplateListPage', () => {
  let fixture: ComponentFixture<TemplateListPage>;
  let response: Subject<TemplateListResponse>;

  const items: TemplateSummary[] = [
    { id: 'first', name: 'Same name' },
    { id: 'second', name: 'Same name' },
  ];

  beforeEach(() => {
    response = new Subject<TemplateListResponse>();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: TemplateApi, useValue: { getTemplates: () => response } },
      ],
    });
    fixture = TestBed.createComponent(TemplateListPage);
    fixture.detectChanges();
  });

  afterEach(() => fixture.destroy());

  function page(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function editLinks(): HTMLAnchorElement[] {
    return Array.from(
      page().querySelectorAll<HTMLAnchorElement>('table[aria-label="Templates"] a'),
    );
  }

  async function load(itemsToShow: readonly TemplateSummary[] = items) {
    response.next({ items: itemsToShow });
    await fixture.whenStable();
  }

  it('shows the empty state only after a successful empty response', async () => {
    expect(page().querySelector('[role="progressbar"]')?.getAttribute('aria-label')).toContain(
      'Loading...',
    );
    expect(page().textContent).not.toContain('No data available.');
    await load([]);
    expect(page().querySelector('[role="progressbar"]')).toBeNull();
    expect(page().querySelector('[role="status"]')?.textContent).toContain('No data available.');
  });

  it('renders an untrusted name as text', async () => {
    const unsafeName = '<img src=x onerror="private details">';
    await load([{ id: 'unsafe', name: unsafeName }]);
    expect(editLinks()[0]?.textContent?.trim()).toBe(unsafeName);
    expect(page().querySelector('img')).toBeNull();
  });

  it('links each duplicate-name row to its own editor with a distinct accessible name', async () => {
    await load();
    expect(editLinks().map((link) => link.textContent?.trim())).toEqual(['Same name', 'Same name']);
    expect(editLinks().map((link) => link.getAttribute('href'))).toEqual([
      '/templates/first/edit',
      '/templates/second/edit',
    ]);
    expect(editLinks().map((link) => link.getAttribute('aria-label'))).toEqual([
      'Edit Same name, ID first',
      'Edit Same name, ID second',
    ]);
  });

  it('sorts edit links by template name', async () => {
    await load([
      { id: 'first', name: 'Poster' },
      { id: 'second', name: 'card' },
    ]);
    page().querySelector<HTMLElement>('th [role="button"]')!.click();
    await fixture.whenStable();

    expect(editLinks().map((link) => link.getAttribute('href'))).toEqual([
      '/templates/second/edit',
      '/templates/first/edit',
    ]);
  });

  it('explains when canceled sign-in prevents loading the list', async () => {
    response.error(new SignInCancelled());
    await fixture.whenStable();

    expect(document.querySelector('app-snackbar')?.textContent).toContain(
      'Sign-in canceled. Try again to continue.',
    );
  });

  it('shows only safe error feedback when the list load fails', async () => {
    response.error(new Error('private backend details'));
    await fixture.whenStable();

    expect(page().querySelector('[role="progressbar"], [role="status"]')).toBeNull();
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Could not load data.');
    expect(document.body.textContent).not.toContain('private backend details');
  });
});
