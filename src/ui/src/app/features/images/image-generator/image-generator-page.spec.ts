import { manualChangeDetection } from '@angular/cdk/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { provideRouter } from '@angular/router';
import { CONFIG_FIXTURE } from '@app/core/config/config-fixture';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import type { TemplateSummary } from '@app/shared/api/templates/models/template-summary';
import { ImageGeneratorPage } from './image-generator-page';

describe('ImageGeneratorPage', () => {
  const templatesUrl = `${CONFIG_FIXTURE.apiBaseUrl}/templates`;
  const first = { id: 'first', name: 'Invitation' };
  const second = { id: 'second', name: 'Second' };
  const guest = { name: 'Guest', parameterType: 'text' };
  const parameters = [{ name: 'Greeting', parameterType: 'text' }, guest];
  let fixture: ComponentFixture<ImageGeneratorPage>;
  let http: HttpTestingController;
  let page: HTMLElement;
  let generate: HTMLButtonElement;
  let select: MatSelectHarness;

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
    http.expectOne({ method: 'GET', url: templatesUrl }).flush({ items: [first, second] });
    await fixture.whenStable();
    select = await TestbedHarnessEnvironment.loader(fixture).getHarness(MatSelectHarness);
    generate = page.querySelector<HTMLButtonElement>('button[type="submit"]')!;
  }

  async function selectTemplate({ id, name }: TemplateSummary) {
    await manualChangeDetection(async () => {
      await select.open();
      fixture.detectChanges();
      await select.clickOptions({ text: name });
      fixture.detectChanges();
    });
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
    (await selectTemplate(first)).flush({ items: [] });
    await fixture.whenStable();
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
    expect(await select.isEmpty()).toBe(true);
    expect(await select.isRequired()).toBe(true);
    expect(page.querySelector('input, [role="status"], [role="alert"]')).toBeNull();
    expect(generate.disabled).toBe(true);

    (await selectTemplate(first)).flush({ items: parameters });
    await fixture.whenStable();
    const inputs = Array.from(page.querySelectorAll<HTMLInputElement>('input[type="text"]'));
    expect(inputs.map((input) => input.labels?.[0]?.textContent?.trim())).toEqual([
      'Greeting',
      'Guest',
    ]);
    expect(inputs.every((input) => input.required && input.value === '')).toBe(true);
    expect(page.textContent).toContain('0 / 1000');
    expect(generate.disabled).toBe(true);
  });

  it('submits each selected file and text value by parameter name in one request', async () => {
    await loadTemplates();
    const logo = { name: 'Logo', parameterType: 'image' };
    const banner = { name: 'Banner', parameterType: 'image' };
    (await selectTemplate(first)).flush({ items: [logo, guest, banner] });
    await fixture.whenStable();

    const inputs = Array.from(page.querySelectorAll<HTMLInputElement>('input'));
    expect(inputs.map((input) => input.type)).toEqual(['file', 'text', 'file']);
    expect(inputs.map((input) => input.labels?.[0]?.textContent?.trim())).toEqual([
      'Logo',
      'Guest',
      'Banner',
    ]);
    enterValue(inputs[1]!, 'Sam');
    const logoFile = new File(['logo'], 'Logo.png', { type: 'image/png' });
    const bannerFile = new File(['banner'], 'Banner.png', { type: 'image/png' });
    for (const [input, file] of [
      [inputs[0]!, logoFile],
      [inputs[2]!, bannerFile],
    ] as const) {
      expect(generate.disabled).toBe(true);
      expect(input.accept).toBe('image/png,image/jpeg,image/webp,image/bmp');
      Object.defineProperty(input, 'files', { value: [file] });
      input.dispatchEvent(new Event('change'));
      fixture.detectChanges();
    }
    expect(
      Array.from(page.querySelectorAll('app-file-picker [role="status"]'), (status) =>
        status.textContent?.trim(),
      ),
    ).toEqual(['Logo.png', 'Banner.png']);
    expect(generate.disabled).toBe(false);
    // jsdom's native required check cannot see the mocked file lists.
    generate.form!.dispatchEvent(new Event('submit', { cancelable: true }));
    const request = http.expectOne({ method: 'POST', url: `${CONFIG_FIXTURE.apiBaseUrl}/images` });
    const body = request.request.body;
    expect(body).toBeInstanceOf(FormData);
    expect(body.get('templateId')).toBe(first.id);
    expect(JSON.parse(body.get('text'))).toEqual({ Guest: 'Sam' });
    expect(body.get(logo.name)).toBe(logoFile);
    expect(body.get(banner.name)).toBe(bannerFile);
    request.flush(null, { status: 400, statusText: 'Bad Request' });

    (await selectTemplate(second)).flush({ items: [logo] });
    await fixture.whenStable();
    expect(page.textContent).toContain('No file chosen');
    expect(generate.disabled).toBe(true);
  });

  it('requires a nonblank value in every field', async () => {
    await loadTemplates();
    (await selectTemplate(first)).flush({ items: parameters });
    await fixture.whenStable();
    const [greeting, name] = page.querySelectorAll('input');
    assert.isDefined(greeting);
    assert.isDefined(name);
    expect(page.querySelector('[role="alert"]')).toBeNull();
    greeting.focus();
    greeting.blur();
    fixture.detectChanges();
    expect(page.querySelector('[role="alert"]')?.textContent).toContain('Enter a value.');

    enterValue(greeting, '   ');
    expect(generate.disabled).toBe(true);
    expect(greeting.getAttribute('aria-invalid')).toBe('true');
    const error = page.querySelector('[role="alert"]')!;
    expect(error.textContent).toContain('Enter a value.');
    expect(greeting.getAttribute('aria-describedby')?.split(' ')).toContain(error.id);

    enterValue(greeting, 'Hello');
    expect(page.querySelector('[role="alert"]')).toBeNull();
    expect(generate.disabled).toBe(true);
    enterValue(name, 'Sam');
    expect(generate.disabled).toBe(false);
    enterValue(greeting, '');
    expect(generate.disabled).toBe(true);
  });

  it('allows text up to the maximum shown in the counter', async () => {
    await loadTemplates();
    (await selectTemplate(first)).flush({ items: [guest] });
    await fixture.whenStable();
    const input = page.querySelector('input')!;
    enterValue(input, 'x'.repeat(1_001));
    expect(page.textContent).toContain('1001 / 1000');
    expect(page.querySelector('[role="alert"]')?.textContent).toContain('Max 1000 characters.');
    expect(generate.disabled).toBe(true);

    enterValue(input, 'x'.repeat(1_000));
    expect(page.textContent).toContain('1000 / 1000');
    expect(page.querySelector('[role="alert"]')).toBeNull();
    expect(generate.disabled).toBe(false);
  });

  it('discards values and cancels superseded parameter reads', async () => {
    await loadTemplates();
    (await selectTemplate(first)).flush({ items: [guest] });
    await fixture.whenStable();
    enterValue(page.querySelector('input')!, 'Sam');
    expect(generate.disabled).toBe(false);

    const pending = await selectTemplate(second);
    expect(generate.disabled).toBe(true);
    expect(page.querySelector('input')).toBeNull();
    expect(page.querySelector('[role="status"]')?.textContent).toContain('Loading...');

    const reloaded = await selectTemplate(first);
    expect(pending.cancelled).toBe(true);
    reloaded.flush({ items: [guest] });
    await fixture.whenStable();
    expect(page.querySelector('input')!.value).toBe('');
    expect(generate.disabled).toBe(true);

    (await selectTemplate(second)).flush({ items: [] });
    await fixture.whenStable();
    expect(generate.disabled).toBe(false);
  });

  it('allows another selection after a parameter load fails', async () => {
    await loadTemplates();
    (await selectTemplate(first)).flush(null, { status: 503, statusText: 'Service Unavailable' });
    await fixture.whenStable();
    expect(page.querySelector('[role="alert"]')?.textContent).toContain('Could not load data.');
    expect(generate.disabled).toBe(true);

    const next = await selectTemplate(second);
    expect(page.querySelector('[role="alert"]')).toBeNull();
    expect(generate.disabled).toBe(true);
    next.flush({ items: [] });
    await fixture.whenStable();
    expect(page.querySelector('[role="alert"]')).toBeNull();
    expect(page.textContent).toContain('No data available.');
    expect(generate.disabled).toBe(false);
  });
});
