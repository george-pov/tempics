import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateListResponse } from '@app/shared/api/templates/template-list-response';
import type { TemplateSummary } from '@app/shared/api/templates/template-summary';
import { Templates } from './templates';

describe('Templates', () => {
  let fixture: ComponentFixture<Templates>;
  let responses: Subject<TemplateListResponse>[];
  let listTemplates: ReturnType<typeof vi.fn>;

  const items: TemplateSummary[] = [
    { id: 'first', name: 'Same name' },
    { id: 'second', name: 'Same name' },
  ];

  beforeEach(() => {
    responses = [];
    listTemplates = vi.fn(() => {
      const response = new Subject<TemplateListResponse>();
      responses.push(response);
      return response.asObservable();
    });
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: TemplateApi, useValue: { listTemplates } }],
    });
    fixture = TestBed.createComponent(Templates);
    fixture.detectChanges();
  });

  afterEach(() => fixture.destroy());

  function page(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function names(): string[] {
    return editLinks().map((link) => link.textContent?.trim() ?? '');
  }

  function editLinks(): HTMLAnchorElement[] {
    return Array.from(page().querySelectorAll<HTMLAnchorElement>('li > a'));
  }

  function load(itemsToShow: readonly TemplateSummary[] = items): void {
    responses[0].next({ items: itemsToShow });
    fixture.detectChanges();
  }

  it('starts one list read on activation', () => {
    expect(listTemplates).toHaveBeenCalledOnce();
  });

  it('shows loading feedback before a response', () => {
    expect(page().querySelector('[role="progressbar"]')?.getAttribute('aria-label')).toContain(
      'Loading your templates',
    );
    expect(page().textContent).not.toContain('no saved templates');
  });

  it('shows every returned name in order, including duplicates', () => {
    responses[0].next({
      items: [
        { id: 'first', name: 'Sample announcement' },
        { id: 'second', name: 'Sample announcement' },
        { id: 'third', name: 'Third name' },
      ],
    });
    responses[0].complete();
    fixture.detectChanges();

    expect(names()).toEqual(['Sample announcement', 'Sample announcement', 'Third name']);
  });

  it('renders an untrusted name as text', () => {
    const unsafeName = '<img src=x onerror="private details">';
    load([{ id: 'unsafe', name: unsafeName }]);
    expect(names()).toEqual([unsafeName]);
    expect(page().querySelector('img')).toBeNull();
  });

  it('keeps deletion off the list rows', () => {
    load();
    expect(page().querySelector('li button')).toBeNull();
  });

  it('links each duplicate-name row to its own editor with a distinct accessible name', () => {
    load();
    expect(editLinks().map((link) => link.getAttribute('href'))).toEqual([
      '/templates/first/edit',
      '/templates/second/edit',
    ]);
    expect(editLinks().map((link) => link.getAttribute('aria-label'))).toEqual([
      'Edit Same name, ID first',
      'Edit Same name, ID second',
    ]);
  });

  it('shows a useful empty state only after a successful empty response', () => {
    responses[0].next({ items: [] });
    responses[0].complete();
    fixture.detectChanges();

    expect(page().querySelector('.count')?.textContent?.trim()).toBe('0 templates');
    expect(page().querySelector('[role="status"]')?.textContent).toContain(
      'You have no saved templates yet.',
    );
  });

  it('uses singular count wording for one returned item', () => {
    responses[0].next({ items: [{ id: 'only', name: 'Only template' }] });
    fixture.detectChanges();
    expect(page().querySelector('.count')?.textContent?.trim()).toBe('1 template');
  });

  it('shows only safe error feedback when the list load fails', () => {
    responses[0].error(new Error('private backend details'));
    fixture.detectChanges();

    expect(document.querySelector('app-snackbar')?.textContent).toContain(
      'Could not load your templates.',
    );
    expect(page().textContent).not.toContain('private backend details');
  });
});
