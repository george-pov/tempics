import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CONFIG_FIXTURE } from '@app/core/config/config-fixture';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import { ImageGeneratorPage } from './image-generator-page';

describe('ImageGeneratorPage', () => {
  const templatesUrl = `${CONFIG_FIXTURE.apiBaseUrl}/templates`;
  const guest = { id: 'guest-id', name: 'Guest' };
  let fixture: ComponentFixture<ImageGeneratorPage>;
  let http: HttpTestingController;
  let page: HTMLElement;
  let generate: HTMLButtonElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: CONFIG_FIXTURE },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ImageGeneratorPage);
    page = fixture.nativeElement;
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  async function loadTemplates() {
    http.expectOne({ method: 'GET', url: templatesUrl }).flush({
      items: [
        { id: 'first', name: 'Invitation' },
        { id: 'second', name: 'Second' },
      ],
    });
    await fixture.whenStable();
    generate = page.querySelector<HTMLButtonElement>('button[type="submit"]')!;
  }

  function selectTemplate(id: string) {
    const select = page.querySelector('select')!;
    select.value = id;
    select.dispatchEvent(new Event('change', { bubbles: true }));
    fixture.detectChanges();
    return http.expectOne({ method: 'GET', url: `${templatesUrl}/${id}/parameters` });
  }

  function enterValue(input: HTMLInputElement, value: string) {
    input.value = value;
    input.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
  }

  it('explains that a template is needed when the list is empty', async () => {
    http.expectOne(templatesUrl).flush({ items: [] });
    await fixture.whenStable();
    expect(page.querySelector('[role="status"]')?.textContent).toContain(
      'Create a template before generating an image.',
    );
    expect(page.querySelector('form')).toBeNull();
  });

  it('reports a failed template load without showing the form or empty state', async () => {
    expect(page.querySelector('[role="progressbar"]')).not.toBeNull();
    http.expectOne(templatesUrl).flush(null, { status: 503, statusText: 'Service Unavailable' });
    await fixture.whenStable();
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Could not load data.');
    expect(page.querySelector('form, [role="progressbar"], [role="status"]')).toBeNull();
  });

  it('warns the user to check Images before retrying a failed generation', async () => {
    await loadTemplates();
    selectTemplate('first').flush({ items: [] });
    fixture.detectChanges();
    generate.click();
    http.expectOne({ method: 'POST', url: `${CONFIG_FIXTURE.apiBaseUrl}/images` }).flush(null, {
      status: 503,
      statusText: 'Service Unavailable',
    });
    await fixture.whenStable();

    expect(document.querySelector('app-snackbar')?.textContent).toContain(
      'Check Images before trying again.',
    );
    expect(generate.disabled).toBe(false);
  });

  it('shows blank, labeled fields in template order only after selection', async () => {
    await loadTemplates();
    expect(page.querySelector('input, [role="status"], [role="alert"]')).toBeNull();
    expect(generate.disabled).toBe(true);

    selectTemplate('first').flush({ items: [{ id: 'greeting-id', name: 'Greeting' }, guest] });
    fixture.detectChanges();
    const inputs = Array.from(page.querySelectorAll<HTMLInputElement>('input[type="text"]'));
    expect(inputs.map((input) => input.labels?.[0]?.textContent?.trim())).toEqual([
      'Greeting',
      'Guest',
    ]);
    expect(inputs.every((input) => input.required && input.value === '')).toBe(true);
    expect(generate.disabled).toBe(true);
  });

  it('requires a nonblank value in every field', async () => {
    await loadTemplates();
    selectTemplate('first').flush({ items: [{ id: 'greeting-id', name: 'Greeting' }, guest] });
    fixture.detectChanges();
    const [greeting, name] = page.querySelectorAll('input');
    assert.isDefined(greeting);
    assert.isDefined(name);
    enterValue(greeting, '   ');
    expect(generate.disabled).toBe(true);
    expect(greeting.getAttribute('aria-invalid')).toBe('true');
    const error = page.querySelector('[role="alert"]')!;
    expect(error.textContent).toContain('Enter a value.');
    expect(greeting.getAttribute('aria-describedby')).toBe(error.id);

    enterValue(greeting, 'Hello');
    expect(generate.disabled).toBe(true);
    enterValue(name, 'Sam');
    expect(generate.disabled).toBe(false);
  });

  it('discards values and cancels superseded parameter reads', async () => {
    await loadTemplates();
    selectTemplate('first').flush({ items: [guest] });
    fixture.detectChanges();
    enterValue(page.querySelector('input')!, 'Sam');
    expect(generate.disabled).toBe(false);

    const pending = selectTemplate('second');
    expect(generate.disabled).toBe(true);
    expect(page.querySelector('input')).toBeNull();
    expect(page.querySelector('[role="status"]')?.textContent).toContain('Loading...');

    const reloaded = selectTemplate('first');
    expect(pending.cancelled).toBe(true);
    reloaded.flush({ items: [guest] });
    fixture.detectChanges();
    expect(page.querySelector('input')!.value).toBe('');
    expect(generate.disabled).toBe(true);
  });

  it('allows another selection after a parameter load fails', async () => {
    await loadTemplates();
    selectTemplate('first').flush(null, { status: 503, statusText: 'Service Unavailable' });
    fixture.detectChanges();
    expect(page.querySelector('[role="alert"]')?.textContent).toContain('Could not load data.');
    expect(generate.disabled).toBe(true);

    const next = selectTemplate('second');
    expect(page.querySelector('[role="alert"]')).toBeNull();
    expect(generate.disabled).toBe(true);
    next.flush({ items: [] });
    fixture.detectChanges();
    expect(page.querySelector('[role="alert"]')).toBeNull();
    expect(page.textContent).toContain('This template has no parameters.');
    expect(generate.disabled).toBe(false);
  });
});
