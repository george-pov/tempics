import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { App } from './app';
import { createAppConfig } from './app.config';
import { AuthSession } from '@app/shared/auth/auth-session';
import { CONFIG_FIXTURE } from '@app/shared/config/config-fixture';

beforeEach(() => {
  const isSignedIn = signal(false);
  TestBed.configureTestingModule({
    providers: [
      {
        provide: AuthSession,
        useValue: {
          isSignedIn,
          isBusy: () => false,
          errorMessage: () => '',
          initialize: vi.fn().mockResolvedValue(undefined),
          signIn: vi.fn(async () => isSignedIn.set(true)),
          signOut: vi.fn(async () => {
            isSignedIn.set(false);
            await TestBed.inject(Router).navigateByUrl('/');
          }),
          acquireApiToken: vi.fn().mockResolvedValue('fixture-access-token'),
        },
      },
    ],
  });
});

describe('Sign-in route', () => {
  it('opens Images when the sign-in callback returns to the root', async () => {
    const config = CONFIG_FIXTURE;
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...createAppConfig(config).providers, provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(App);
    try {
      await fixture.whenStable();
      const router = TestBed.inject(Router);
      await router.navigateByUrl('/');
      await fixture.whenStable();
      const root: HTMLElement = fixture.nativeElement;
      root.querySelector<HTMLButtonElement>('app-home button')!.click();
      await router.navigateByUrl('/');
      await fixture.whenStable();
      expect(router.url).toBe('/images');
      const http = TestBed.inject(HttpTestingController);
      http.expectOne({ method: 'GET', url: `${config.apiBaseUrl}/images` }).flush({ items: [] });
      await fixture.whenStable();

      await router.navigateByUrl('/sign-in');
      expect(router.url).toBe('/images');
      http.verify();
    } finally {
      fixture.destroy();
    }
  });
});

describe('Component Lab route', () => {
  it('opens the public Component Lab route', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });
    const harness = await RouterTestingHarness.create('/component-lab');
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe('Component Lab');
    expect(harness.routeNativeElement?.querySelector('nav[aria-label="Breadcrumb"]')).toBeNull();
  });

  it('shows the Button example on first load', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });
    const harness = await RouterTestingHarness.create('/component-lab');
    expect(harness.routeNativeElement?.querySelector('app-button button')).not.toBeNull();
  });

  it.each([
    ['Button Link', 'app-button-link a'],
    ['Breadcrumbs', 'app-breadcrumbs nav[aria-label="Breadcrumb"] [aria-current="page"]'],
    ['Data Table', 'app-data-table table'],
    ['Icon', 'app-icon'],
    ['Input', 'app-input [role="alert"]'],
    ['Progress Bar', 'app-progress-bar [role="progressbar"]'],
    ['Dialog', 'app-dialog-lab app-button button'],
    ['Snackbar', 'app-snackbar-lab app-button button'],
  ] as const)('selects the %s example', async (label, selector) => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });
    const harness = await RouterTestingHarness.create('/component-lab');
    const item = Array.from(
      harness.routeNativeElement!.querySelectorAll<HTMLButtonElement>(
        'nav[aria-label="Components"] button',
      ),
    ).find((button) => button.textContent?.trim() === label);
    if (!item) throw new Error(`Missing Lab entry ${label}`);
    item.click();
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector(selector)).not.toBeNull();
  });
});

describe('Images route', () => {
  it('previews, downloads, and deletes the selected image after confirmation', async () => {
    const config = CONFIG_FIXTURE;
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...createAppConfig(config).providers, provideHttpClientTesting()],
    });
    await TestBed.inject(AuthSession).signIn();
    const originalCreate = Object.getOwnPropertyDescriptor(URL, 'createObjectURL');
    const originalRevoke = Object.getOwnPropertyDescriptor(URL, 'revokeObjectURL');
    const createUrl = vi.fn().mockReturnValue('blob:preview');
    const revokeUrl = vi.fn();
    Object.defineProperty(URL, 'createObjectURL', { configurable: true, value: createUrl });
    Object.defineProperty(URL, 'revokeObjectURL', { configurable: true, value: revokeUrl });
    const fixture = TestBed.createComponent(App);
    try {
      await fixture.whenStable();
      const router = TestBed.inject(Router);
      await router.navigateByUrl('/images');
      await fixture.whenStable();
      const root: HTMLElement = fixture.nativeElement;
      const http = TestBed.inject(HttpTestingController);
      const id = '22222222-2222-2222-2222-222222222222';
      const filename = 'Event invitation.png';
      http.expectOne(`${config.apiBaseUrl}/images`).flush({
        items: [{ id, filename, templateName: 'Invitation', createdUtc: '2026-12-04T20:00:00Z' }],
      });
      await fixture.whenStable();
      root
        .querySelector<HTMLAnchorElement>(`app-images li a[href="/images/preview?id=${id}"]`)!
        .click();
      await fixture.whenStable();

      const request = http.expectOne({
        method: 'GET',
        url: `${config.apiBaseUrl}/images/${id}/content`,
      });
      expect(request.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      const png = new Blob(['preview'], { type: 'image/png' });
      request.flush(png, {
        headers: { 'Content-Disposition': "attachment; filename*=UTF-8''Event%20invitation.png" },
      });
      await fixture.whenStable();

      expect(createUrl).toHaveBeenCalledExactlyOnceWith(png);
      expect(root.querySelector('app-image-preview img')?.getAttribute('src')).toBe('blob:preview');
      const anchorClick = vi
        .spyOn(HTMLAnchorElement.prototype, 'click')
        .mockImplementation(() => {});
      try {
        root.querySelector<HTMLButtonElement>('app-image-preview button')!.click();
        expect(anchorClick).toHaveBeenCalledOnce();
        const download = anchorClick.mock.contexts[0] as HTMLAnchorElement;
        expect(download.href).toBe('blob:preview');
        expect(download.download).toBe(filename);
      } finally {
        anchorClick.mockRestore();
      }

      const buttons = root.querySelectorAll<HTMLButtonElement>('app-image-preview button');
      const deleteImage = Array.from(buttons).find(
        (button) => button.textContent?.trim() === 'Delete image',
      )!;
      const deleteUrl = `${config.apiBaseUrl}/images/${id}`;
      const deleteRequest = { method: 'DELETE', url: deleteUrl };
      const chooseAction = (label: string) => {
        const action = Array.from(
          document.querySelectorAll<HTMLButtonElement>('[role="dialog"] button'),
        ).find((button) => button.textContent?.trim() === label);
        expect(action).toBeDefined();
        action!.click();
      };

      deleteImage.click();
      await fixture.whenStable();
      expect(document.querySelector('[role="dialog"] p')?.textContent).toContain(filename);
      http.expectNone(deleteRequest);
      chooseAction('Cancel');
      await vi.waitFor(() => expect(document.querySelector('[role="dialog"]')).toBeNull());
      http.expectNone(deleteRequest);
      expect(router.url).toBe(`/images/preview?id=${id}`);

      deleteImage.click();
      await fixture.whenStable();
      chooseAction('Delete image');
      const failedDeletion = await vi.waitFor(() => http.expectOne(deleteRequest));
      await fixture.whenStable();
      expect(deleteImage.disabled).toBe(true);
      failedDeletion.flush(null, {
        status: 500,
        statusText: 'Internal Server Error',
      });
      await fixture.whenStable();
      expect(document.querySelector('app-snackbar')?.textContent).toContain(
        'Could not delete this image.',
      );
      expect(
        document.querySelector('app-snackbar button[aria-label="Close snackbar"]'),
      ).not.toBeNull();
      expect(deleteImage.disabled).toBe(false);
      deleteImage.click();
      await fixture.whenStable();

      http.expectNone(deleteRequest);
      chooseAction('Delete image');
      const deletion = await vi.waitFor(() => http.expectOne(deleteRequest));
      expect(deletion.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      deletion.flush(null, { status: 204, statusText: 'No Content' });
      await fixture.whenStable();
      expect(router.url).toBe('/images');
      http.expectOne({ method: 'GET', url: `${config.apiBaseUrl}/images` }).flush({ items: [] });
      await vi.waitFor(() =>
        expect(document.querySelector('app-snackbar')?.textContent).toContain('Image deleted.'),
      );
      expect(document.querySelector('app-snackbar button[aria-label="Close snackbar"]')).toBeNull();
      http.verify();
    } finally {
      fixture.destroy();
      if (originalCreate) Object.defineProperty(URL, 'createObjectURL', originalCreate);
      else Reflect.deleteProperty(URL, 'createObjectURL');
      if (originalRevoke) Object.defineProperty(URL, 'revokeObjectURL', originalRevoke);
      else Reflect.deleteProperty(URL, 'revokeObjectURL');
    }
    expect(revokeUrl).toHaveBeenCalledExactlyOnceWith('blob:preview');
  });

  it('cancels a pending image read when the preview ID changes', async () => {
    const config = CONFIG_FIXTURE;
    TestBed.configureTestingModule({
      providers: [...createAppConfig(config).providers, provideHttpClientTesting()],
    });
    await TestBed.inject(AuthSession).signIn();
    const harness = await RouterTestingHarness.create('/images/preview?id=first');
    await harness.fixture.whenStable();
    const http = TestBed.inject(HttpTestingController);
    const first = http.expectOne({
      method: 'GET',
      url: `${config.apiBaseUrl}/images/first/content`,
    });

    await harness.navigateByUrl('/images/preview?id=second');
    await harness.fixture.whenStable();
    expect(first.cancelled).toBe(true);
    const second = http.expectOne({
      method: 'GET',
      url: `${config.apiBaseUrl}/images/second/content`,
    });
    second.flush(null, { status: 404, statusText: 'Not Found' });
    await harness.fixture.whenStable();

    expect(document.querySelector('app-snackbar')?.textContent).toContain(
      'Could not load this image.',
    );
    http.verify();
  });

  it('opens the generated image preview after creation succeeds', async () => {
    const config = CONFIG_FIXTURE;
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...createAppConfig(config).providers, provideHttpClientTesting()],
    });
    await TestBed.inject(AuthSession).signIn();
    const fixture = TestBed.createComponent(App);
    try {
      await fixture.whenStable();
      const router = TestBed.inject(Router);
      await router.navigateByUrl('/images');
      await fixture.whenStable();
      const root: HTMLElement = fixture.nativeElement;
      const http = TestBed.inject(HttpTestingController);
      const imagesUrl = `${config.apiBaseUrl}/images`;
      http.expectOne({ method: 'GET', url: imagesUrl }).flush({ items: [] });
      await fixture.whenStable();

      const link = root.querySelector<HTMLAnchorElement>('app-images a[href="/images/generate"]')!;
      expect(link.textContent).toContain('Generate image');
      link.click();
      await fixture.whenStable();
      const templates = http.expectOne({ method: 'GET', url: `${config.apiBaseUrl}/templates` });
      expect(templates.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      const templateId = '11111111-1111-1111-1111-111111111111';
      templates.flush({ items: [{ id: templateId, name: 'Invitation' }] });
      await fixture.whenStable();

      const page = root.querySelector('app-image-generator')!;
      const select = page.querySelector('select')!;
      const generate = page.querySelector('button[type="submit"]') as HTMLButtonElement;
      expect(page.querySelector('h1')?.textContent).toBe('Generate image');
      expect(generate.textContent?.trim()).toBe('Generate image');
      expect(generate.disabled).toBe(true);
      expect(select.options[1].textContent).toBe('Invitation');
      select.value = templateId;
      select.dispatchEvent(new Event('change', { bubbles: true }));
      await fixture.whenStable();
      generate.click();
      await fixture.whenStable();

      const request = http.expectOne({ method: 'POST', url: imagesUrl });
      expect(request.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      expect(request.request.body).toEqual({ templateId });
      expect(generate.disabled).toBe(true);
      const imageId = '22222222-2222-2222-2222-222222222222';
      request.flush(
        {
          id: imageId,
          filename: 'invitation.png',
          createdUtc: '2026-12-04T20:00:00Z',
          templateName: 'Invitation',
        },
        { status: 201, statusText: 'Created' },
      );
      await fixture.whenStable();

      expect(router.url).toBe(`/images/preview?id=${imageId}`);
      expect(root.querySelector('app-image-preview h1')?.textContent).toBe('Image preview');
      http.expectOne({ method: 'GET', url: `${imagesUrl}/${imageId}/content` });
      expect(document.querySelector('app-snackbar')?.textContent).toContain('Image generated.');
      expect(document.querySelector('app-snackbar button[aria-label="Close snackbar"]')).toBeNull();
      http.verify();
    } finally {
      fixture.destroy();
    }
  });

  it.each([
    {
      label: 'generated images',
      body: {
        items: [
          {
            id: '11111111-1111-1111-1111-111111111111',
            filename: 'invitation.png',
            createdUtc: '2026-12-04T20:00:00Z',
            templateName: 'Invitation',
          },
        ],
      },
      status: 200,
      statusText: 'OK',
      selector: 'app-images li',
      text: 'invitation.png',
    },
    {
      label: 'the empty state',
      body: { items: [] },
      status: 200,
      statusText: 'OK',
      selector: 'app-images [role="status"]',
      text: 'You have no generated images yet.',
    },
    {
      label: 'the error state',
      body: null,
      status: 500,
      statusText: 'Internal Server Error',
      selector: 'app-snackbar',
      text: 'Could not load your images.',
    },
  ])(
    'shows $label through signed-in navigation',
    async ({ body, status, statusText, selector, text }) => {
      const config = CONFIG_FIXTURE;
      TestBed.configureTestingModule({
        imports: [App],
        providers: [...createAppConfig(config).providers, provideHttpClientTesting()],
      });
      await TestBed.inject(AuthSession).signIn();
      const fixture = TestBed.createComponent(App);
      try {
        await fixture.whenStable();
        const root: HTMLElement = fixture.nativeElement;
        await TestBed.inject(Router).navigateByUrl('/component-lab');
        await fixture.whenStable();
        root.querySelector<HTMLAnchorElement>('nav a[href="/images"]')!.click();
        await fixture.whenStable();

        const http = TestBed.inject(HttpTestingController);
        const request = http.expectOne({ method: 'GET', url: `${config.apiBaseUrl}/images` });
        expect(request.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
        expect(root.querySelector('app-images [role="progressbar"]')).not.toBeNull();

        request.flush(body, { status, statusText });
        await fixture.whenStable();
        expect(document.querySelector(selector)?.textContent).toContain(text);
        http.verify();
      } finally {
        fixture.destroy();
      }
    },
  );
});

describe('Templates route', () => {
  it('loads the owner list through the signed-in navigation and bearer interceptor', async () => {
    const config = CONFIG_FIXTURE;
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...createAppConfig(config).providers, provideHttpClientTesting()],
    });
    await TestBed.inject(AuthSession).signIn();
    const fixture = TestBed.createComponent(App);
    try {
      await fixture.whenStable();
      const router = TestBed.inject(Router);
      await router.navigateByUrl('/component-lab');
      await fixture.whenStable();
      const root: HTMLElement = fixture.nativeElement;
      const main = root.querySelector('main')!;
      const navLink = root.querySelector<HTMLAnchorElement>(
        'nav[aria-label="Primary navigation"] a[href="/templates"]',
      );
      navLink!.click();
      await fixture.whenStable();
      const http = TestBed.inject(HttpTestingController);
      const request = http.expectOne(`${config.apiBaseUrl}/templates`);
      expect(request.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      request.flush({
        items: [
          { id: '11111111-1111-1111-1111-111111111111', name: 'Spring sale' },
          { id: '22222222-2222-2222-2222-222222222222', name: 'Summer launch' },
        ],
      });
      await fixture.whenStable();
      expect(main.textContent).toContain('Spring sale');
      http.verify();
    } finally {
      fixture.destroy();
    }
  });

  it('cancels a pending list read when leaving the page', async () => {
    const config = CONFIG_FIXTURE;
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...createAppConfig(config).providers, provideHttpClientTesting()],
    });
    await TestBed.inject(AuthSession).signIn();
    const fixture = TestBed.createComponent(App);
    try {
      await fixture.whenStable();
      const router = TestBed.inject(Router);
      await router.navigateByUrl('/templates');
      await fixture.whenStable();
      const http = TestBed.inject(HttpTestingController);
      const request = http.expectOne(`${config.apiBaseUrl}/templates`);

      await router.navigateByUrl('/component-lab');
      await fixture.whenStable();
      expect(request.cancelled).toBe(true);
      http.verify({ ignoreCancelled: true });
    } finally {
      fixture.destroy();
    }
  });

  it('stays in the editor after creating a template through Add', async () => {
    const config = CONFIG_FIXTURE;
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...createAppConfig(config).providers, provideHttpClientTesting()],
    });
    await TestBed.inject(AuthSession).signIn();
    const fixture = TestBed.createComponent(App);
    try {
      await fixture.whenStable();
      const router = TestBed.inject(Router);
      await router.navigateByUrl('/templates');
      await fixture.whenStable();
      const root: HTMLElement = fixture.nativeElement;
      const main = root.querySelector('main')!;
      const http = TestBed.inject(HttpTestingController);
      http.expectOne(`${config.apiBaseUrl}/templates`).flush({ items: [] });
      await fixture.whenStable();

      const addLink = main.querySelector<HTMLAnchorElement>('a[href="/templates/new"]');
      addLink!.click();
      await fixture.whenStable();
      http.expectNone((request) => request.url.endsWith('/parameters'));
      const addParameter = main.querySelector<HTMLButtonElement>(
        'app-template-parameters app-button button',
      )!;
      expect(addParameter.disabled).toBe(true);

      const name = main.querySelector<HTMLInputElement>('app-template-editor app-input input')!;
      name.value = '  Launch invitation  ';
      name.dispatchEvent(new Event('input', { bubbles: true }));
      await fixture.whenStable();
      const save = Array.from(main.querySelectorAll<HTMLButtonElement>('button')).find(
        (button) => button.textContent?.trim() === 'Save template',
      );
      save!.click();
      await fixture.whenStable();
      const id = '33333333-3333-3333-3333-333333333333';
      const create = http.expectOne({ method: 'POST', url: `${config.apiBaseUrl}/templates` });
      create.flush({ id, name: 'Launch invitation' }, { status: 201, statusText: 'Created' });
      await fixture.whenStable();
      http
        .expectOne({ method: 'GET', url: `${config.apiBaseUrl}/templates/${id}/parameters` })
        .flush({ items: [] });
      await fixture.whenStable();
      expect(router.url).toBe('/templates/new');
      expect(name.value).toBe('Launch invitation');
      expect(save!.disabled).toBe(true);
      expect(addParameter.disabled).toBe(false);
      expect(document.querySelector('app-snackbar')?.textContent).toContain('Template saved.');

      name.value = 'Updated invitation';
      name.dispatchEvent(new Event('input', { bubbles: true }));
      await fixture.whenStable();
      save!.click();
      await fixture.whenStable();
      const update = http.expectOne({ method: 'PUT', url: `${config.apiBaseUrl}/templates/${id}` });
      expect(update.request.body.name).toBe('Updated invitation');
      update.flush(null, { status: 204, statusText: 'No Content' });
      await fixture.whenStable();
      expect(router.url).toBe('/templates/new');
      http.verify();
    } finally {
      fixture.destroy();
    }
  });

  it('loads a template and its parameters through Edit and stays in the editor after saving', async () => {
    const config = CONFIG_FIXTURE;
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...createAppConfig(config).providers, provideHttpClientTesting()],
    });
    await TestBed.inject(AuthSession).signIn();
    const fixture = TestBed.createComponent(App);
    try {
      await fixture.whenStable();
      await TestBed.inject(Router).navigateByUrl('/templates');
      await fixture.whenStable();
      const root: HTMLElement = fixture.nativeElement;
      const http = TestBed.inject(HttpTestingController);
      const id = '22222222-2222-2222-2222-222222222222';
      http.expectOne(`${config.apiBaseUrl}/templates`).flush({
        items: [{ id, name: 'Event invitation!' }],
      });
      await fixture.whenStable();

      root
        .querySelector<HTMLAnchorElement>(`app-templates a[href="/templates/${id}/edit"]`)!
        .click();
      await fixture.whenStable();
      const detail = http.expectOne(`${config.apiBaseUrl}/templates/${id}`);
      expect(detail.request.method).toBe('GET');
      expect(detail.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      detail.flush({ id, name: 'Event invitation!', template: '<Border />\n' });
      await fixture.whenStable();

      const parameterUrl = `${config.apiBaseUrl}/templates/${id}/parameters`;
      const parameters = http.expectOne({ method: 'GET', url: parameterUrl });
      expect(parameters.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      parameters.flush({ items: [{ id: 'parameter-id', name: 'Guest' }] });
      await fixture.whenStable();

      const panel = root.querySelector('app-template-parameters')!;
      expect(panel.querySelector('h2')?.textContent).toBe('Template Parameters');
      const table = panel.querySelector('table')!;
      expect(Array.from(table.tHead!.rows[0].cells, (cell) => cell.textContent.trim())).toEqual([
        'Parameter name',
        '',
      ]);
      const row = table.tBodies[0].rows[0];
      expect(row.cells[0].textContent.trim()).toBe('Guest');
      const add = panel.querySelector<HTMLButtonElement>('app-button button')!;
      expect(add.textContent.trim()).toBe('Add Parameter');
      expect(add.disabled).toBe(false);

      const name = root.querySelector<HTMLInputElement>('app-template-editor app-input input')!;
      const markup = root.querySelector<HTMLTextAreaElement>(
        'app-template-editor app-input textarea',
      )!;
      expect(name.value).toBe('Event invitation!');
      expect(markup.value).toBe('<Border />\n');
      markup.value = '<Grid />\n  ';
      markup.dispatchEvent(new Event('input', { bubbles: true }));
      await fixture.whenStable();
      const save = Array.from(
        root.querySelectorAll<HTMLButtonElement>('app-template-editor button'),
      ).find((button) => button.textContent?.trim() === 'Save template');
      expect(save?.disabled).toBe(true);
      name.value = '  Updated invitation  ';
      name.dispatchEvent(new Event('input', { bubbles: true }));
      await fixture.whenStable();
      save!.click();
      await fixture.whenStable();

      const update = http.expectOne(`${config.apiBaseUrl}/templates/${id}`);
      expect(update.request.method).toBe('PUT');
      expect(update.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      expect(update.request.body).toEqual({
        name: 'Updated invitation',
        template: '<Grid />\n  ',
      });
      update.flush(null, { status: 204, statusText: 'No Content' });
      await fixture.whenStable();

      expect(TestBed.inject(Router).url).toBe(`/templates/${id}/edit`);
      expect(document.querySelector('app-snackbar')?.textContent).toContain('Template saved.');
      expect(name.value).toBe('Updated invitation');
      expect(save!.disabled).toBe(true);
      http.verify();
    } finally {
      fixture.destroy();
    }
  });

  it('creates and renames template parameters from the modal editor', async () => {
    const config = CONFIG_FIXTURE;
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...createAppConfig(config).providers, provideHttpClientTesting()],
    });
    await TestBed.inject(AuthSession).signIn();
    const fixture = TestBed.createComponent(App);
    try {
      const id = '22222222-2222-2222-2222-222222222222';
      const parameterId = '33333333-3333-3333-3333-333333333333';
      const templateUrl = `${config.apiBaseUrl}/templates/${id}`;
      const parameterUrl = `${templateUrl}/parameters`;
      const listRequest = { method: 'GET', url: parameterUrl };
      const http = TestBed.inject(HttpTestingController);
      await fixture.whenStable();
      await TestBed.inject(Router).navigateByUrl(`/templates/${id}/edit`);
      await fixture.whenStable();
      http.expectOne({ method: 'GET', url: templateUrl }).flush({
        id,
        name: 'Invitation',
        template: '<Border />',
      });
      await fixture.whenStable();
      http.expectOne(listRequest).flush({ items: [] });
      await fixture.whenStable();

      const root: HTMLElement = fixture.nativeElement;
      const add = root.querySelector<HTMLButtonElement>(
        'app-template-parameters app-button button',
      )!;
      const modal = () => document.querySelector<HTMLElement>('[role="dialog"]');
      const name = () => modal()!.querySelector<HTMLInputElement>('input')!;
      const action = (label: string) =>
        Array.from(modal()!.querySelectorAll('button')).find(
          (button) => button.textContent?.trim() === label,
        )!;
      const enterName = async (value: string) => {
        name().value = value;
        name().dispatchEvent(new Event('input', { bubbles: true }));
        await fixture.whenStable();
      };

      add.focus();
      add.click();
      await fixture.whenStable();
      expect(modal()?.getAttribute('aria-label')).toBe('Add parameter');
      expect(name().value).toBe('');
      expect(action('Save').disabled).toBe(true);
      await vi.waitFor(() => expect(document.activeElement).toBe(name()));
      await enterName('Guest');
      action('Cancel').click();
      await vi.waitFor(() => expect(modal()).toBeNull());
      expect(document.activeElement).toBe(add);
      http.expectNone(parameterUrl);

      add.click();
      await fixture.whenStable();
      for (const invalidName of ['1Guest', 'Guest name', 'Guest-name', ' Guest', 'A'.repeat(65)]) {
        await enterName(invalidName);
        expect(action('Save').disabled).toBe(true);
        expect(name().getAttribute('aria-invalid')).toBe('true');
      }
      http.expectNone(parameterUrl);

      await enterName('Guest_1');
      action('Save').click();
      await fixture.whenStable();
      const post = http.expectOne({ method: 'POST', url: parameterUrl });
      expect(post.request.body).toEqual({ name: 'Guest_1' });
      expect(post.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      expect(action('Saving...').disabled).toBe(true);
      expect(action('Cancel').disabled).toBe(true);
      post.flush({ id: parameterId, name: 'Guest_1' }, { status: 201, statusText: 'Created' });
      const afterCreate = await vi.waitFor(() => http.expectOne(listRequest));
      afterCreate.flush({ items: [{ id: parameterId, name: 'Guest_1' }] });
      await fixture.whenStable();

      root.querySelector<HTMLButtonElement>('button[aria-label="Edit parameter Guest_1"]')!.click();
      await fixture.whenStable();
      expect(modal()?.getAttribute('aria-label')).toBe('Edit parameter');
      expect(name().value).toBe('Guest_1');
      expect(action('Save').disabled).toBe(true);
      await enterName('Greeting');
      action('Save').click();
      await fixture.whenStable();
      const rename = { method: 'PUT', url: `${parameterUrl}/${parameterId}` };
      const conflict = http.expectOne(rename);
      expect(conflict.request.body).toEqual({ name: 'Greeting' });
      expect(conflict.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      conflict.flush(null, { status: 409, statusText: 'Conflict' });
      await fixture.whenStable();
      expect(modal()?.textContent).toContain('A parameter with this name already exists.');
      expect(name().value).toBe('Greeting');
      http.expectNone(listRequest);

      const newName = `G${'x'.repeat(63)}`;
      await enterName(newName);
      action('Save').click();
      await fixture.whenStable();
      const update = http.expectOne(rename);
      expect(update.request.body).toEqual({ name: newName });
      update.flush(null, { status: 204, statusText: 'No Content' });
      const afterUpdate = await vi.waitFor(() => http.expectOne(listRequest));
      await fixture.whenStable();
      expect(modal()).toBeNull();
      expect(document.activeElement).toBe(root.querySelector('#parameters-title'));

      // The displayed row can still be edited while its refresh is pending.
      root.querySelector<HTMLButtonElement>('button[aria-label="Edit parameter Guest_1"]')!.click();
      await fixture.whenStable();
      await enterName('LatestName');
      action('Save').click();
      await fixture.whenStable();
      const latestUpdate = http.expectOne(rename);
      expect(latestUpdate.request.body).toEqual({ name: 'LatestName' });
      latestUpdate.flush(null, { status: 204, statusText: 'No Content' });
      const latestList = await vi.waitFor(() => http.expectOne(listRequest));
      expect(afterUpdate.cancelled).toBe(true);
      latestList.flush({ items: [{ id: parameterId, name: 'LatestName' }] });
      await fixture.whenStable();
      expect(root.querySelector('app-template-parameters td')?.textContent).toContain('LatestName');
      http.verify();
    } finally {
      fixture.destroy();
    }
  });

  it('deletes only the confirmed parameter and refreshes the table after success', async () => {
    const config = CONFIG_FIXTURE;
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...createAppConfig(config).providers, provideHttpClientTesting()],
    });
    await TestBed.inject(AuthSession).signIn();
    const fixture = TestBed.createComponent(App);
    try {
      const id = '22222222-2222-2222-2222-222222222222';
      const greeting = { id: '11111111-1111-1111-1111-111111111111', name: 'Greeting' };
      const guest = { id: '33333333-3333-3333-3333-333333333333', name: 'Guest' };
      const templateUrl = `${config.apiBaseUrl}/templates/${id}`;
      const listRequest = { method: 'GET', url: `${templateUrl}/parameters` };
      const deleteRequest = { method: 'DELETE', url: `${listRequest.url}/${guest.id}` };
      const http = TestBed.inject(HttpTestingController);
      await fixture.whenStable();
      await TestBed.inject(Router).navigateByUrl(`/templates/${id}/edit`);
      await fixture.whenStable();
      http.expectOne({ method: 'GET', url: templateUrl }).flush({
        id,
        name: 'Invitation',
        template: '<Border />',
      });
      await fixture.whenStable();
      http.expectOne(listRequest).flush({ items: [greeting, guest] });
      await fixture.whenStable();

      const root: HTMLElement = fixture.nativeElement;
      const panel = root.querySelector('app-template-parameters')!;
      const deleteGuest = panel.querySelector<HTMLButtonElement>(
        'button[aria-label="Delete parameter Guest"]',
      )!;
      const dialog = () => document.querySelector('[role="dialog"]');
      const action = (label: string) =>
        Array.from(dialog()!.querySelectorAll('button')).find(
          (button) => button.textContent?.trim() === label,
        )!;

      deleteGuest.focus();
      deleteGuest.click();
      await fixture.whenStable();
      expect(dialog()?.textContent).toContain('Delete "Guest" from this template?');
      http.expectNone(deleteRequest);
      action('Cancel').click();
      await vi.waitFor(() => expect(dialog()).toBeNull());
      expect(document.activeElement).toBe(deleteGuest);
      http.expectNone(deleteRequest);
      http.expectNone(listRequest);

      deleteGuest.click();
      await fixture.whenStable();
      action('Delete parameter').click();
      const failed = await vi.waitFor(() => http.expectOne(deleteRequest));
      expect(deleteGuest.disabled).toBe(true);
      failed.flush(null, { status: 503, statusText: 'Service Unavailable' });
      await fixture.whenStable();
      expect(document.querySelector('app-snackbar')?.textContent).toContain(
        'Could not delete this parameter.',
      );
      expect(panel.querySelector('tbody')?.textContent).toContain('Guest');
      expect(deleteGuest.disabled).toBe(false);
      http.expectNone(listRequest);

      deleteGuest.click();
      await fixture.whenStable();
      action('Delete parameter').click();
      const deletion = await vi.waitFor(() => http.expectOne(deleteRequest));
      expect(deletion.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      expect(deletion.request.body).toBeNull();
      deletion.flush(null, { status: 204, statusText: 'No Content' });
      const updatedList = await vi.waitFor(() => http.expectOne(listRequest));
      await fixture.whenStable();
      expect(panel.querySelector('tbody')?.textContent).toContain('Greeting');
      updatedList.flush({ items: [greeting] });
      await fixture.whenStable();
      expect(panel.querySelector('tbody')?.textContent).toContain('Greeting');
      expect(panel.querySelector('tbody')?.textContent).not.toContain('Guest');
      expect(document.activeElement).toBe(panel.querySelector('h2'));
      http.verify();
    } finally {
      fixture.destroy();
    }
  });

  it('deletes the saved template from its editor after confirmation and returns to the list', async () => {
    const config = CONFIG_FIXTURE;
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...createAppConfig(config).providers, provideHttpClientTesting()],
    });
    await TestBed.inject(AuthSession).signIn();
    const fixture = TestBed.createComponent(App);
    try {
      await fixture.whenStable();
      await TestBed.inject(Router).navigateByUrl('/templates');
      await fixture.whenStable();
      const root: HTMLElement = fixture.nativeElement;
      const http = TestBed.inject(HttpTestingController);
      const firstId = '11111111-1111-1111-1111-111111111111';
      const selectedId = '22222222-2222-2222-2222-222222222222';
      http.expectOne(`${config.apiBaseUrl}/templates`).flush({
        items: [
          { id: firstId, name: 'Same name' },
          { id: selectedId, name: 'Same name' },
        ],
      });
      await fixture.whenStable();

      root.querySelectorAll<HTMLAnchorElement>('app-templates li > a')[1].click();
      const templateUrl = `${config.apiBaseUrl}/templates/${selectedId}`;
      const detail = await vi.waitFor(() => http.expectOne({ method: 'GET', url: templateUrl }));
      detail.flush({ id: selectedId, name: 'Same name', template: '<Panel />' });
      await fixture.whenStable();
      http.expectOne({ method: 'GET', url: `${templateUrl}/parameters` }).flush({ items: [] });
      await fixture.whenStable();

      const button = (parent: ParentNode, label: string) =>
        Array.from(parent.querySelectorAll<HTMLButtonElement>('button')).find(
          (candidate) => candidate.textContent?.trim() === label,
        )!;
      const dialog = () => document.querySelector('mat-dialog-container')!;
      const deleteButton = button(root, 'Delete template');
      const deleteRequest = { method: 'DELETE', url: templateUrl };

      deleteButton.click();
      await fixture.whenStable();
      http.expectNone(deleteRequest);
      button(dialog(), 'Cancel').click();
      await vi.waitFor(() => expect(deleteButton.disabled).toBe(false));
      http.expectNone(deleteRequest);

      deleteButton.click();
      await fixture.whenStable();
      button(dialog(), 'Delete template').click();
      const failedDeletion = await vi.waitFor(() => http.expectOne(deleteRequest));
      expect(deleteButton.disabled).toBe(true);
      failedDeletion.flush(null, { status: 404, statusText: 'Not Found' });
      await fixture.whenStable();
      expect(document.querySelector('app-snackbar')?.textContent).toContain('Could not delete');
      expect(TestBed.inject(Router).url).toBe(`/templates/${selectedId}/edit`);

      deleteButton.click();
      await fixture.whenStable();
      button(dialog(), 'Delete template').click();
      const deletion = await vi.waitFor(() => http.expectOne(deleteRequest));
      expect(deletion.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      deletion.flush(null, { status: 204, statusText: 'No Content' });
      const list = await vi.waitFor(() => http.expectOne(`${config.apiBaseUrl}/templates`));
      list.flush({ items: [{ id: firstId, name: 'Same name' }] });
      await fixture.whenStable();
      expect(TestBed.inject(Router).url).toBe('/templates');
      expect(root.querySelectorAll('app-templates li')).toHaveLength(1);
      http.verify();
    } finally {
      fixture.destroy();
    }
  });
});

describe('Signed-out routing', () => {
  it.each([
    '/',
    '/sign-in',
    '/images',
    '/images/generate',
    '/images/preview?id=image',
    '/templates',
    '/templates/new',
    '/templates/one/edit',
  ])('starts a fresh app at the sign-in page when opening %s', async (url) => {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
    const harness = await RouterTestingHarness.create(url);
    expect(TestBed.inject(Router).url).toBe('/sign-in');
    expect(harness.routeNativeElement?.querySelector('button')?.textContent?.trim()).toBe(
      'Sign in',
    );
    expect(
      harness.routeNativeElement
        ?.querySelector('nav[aria-label="Breadcrumb"] [aria-current="page"]')
        ?.textContent?.trim(),
    ).toBe('Sign in');
  });
});

describe('Application layout', () => {
  let fixture: ComponentFixture<App> | undefined;

  afterEach(() => {
    fixture?.destroy();
    fixture = undefined;
  });

  async function openSignedInApp(): Promise<{ root: HTMLElement; router: Router }> {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...createAppConfig(CONFIG_FIXTURE).providers, provideHttpClientTesting()],
    });
    await TestBed.inject(AuthSession).signIn();
    fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/component-lab');
    await fixture.whenStable();
    return { root: fixture.nativeElement as HTMLElement, router };
  }

  it('keeps the application shell when navigating between pages', async () => {
    const { root } = await openSignedInApp();
    const shell = root.querySelector('app-layout');
    root.querySelector<HTMLAnchorElement>('nav a[href="/images"]')!.click();
    await fixture!.whenStable();
    expect(root.querySelector('app-layout')).toBe(shell);
  });

  it('marks the active navigation link after a route change', async () => {
    const { root, router } = await openSignedInApp();
    await router.navigateByUrl('/images/generate');
    await fixture!.whenStable();
    expect(
      root
        .querySelector('nav[aria-label="Primary navigation"] [aria-current="page"]')
        ?.textContent?.trim(),
    ).toBe('Images');
  });

  it.each([
    ['/images/generate', 'Generate image', 'Images', '/images'],
    ['/images/preview?id=image', 'Image preview', 'Images', '/images'],
    ['/templates/new', 'Create template', 'Templates', '/templates'],
    ['/templates/template-id/edit', 'Edit template', 'Templates', '/templates'],
  ])('shows the breadcrumb for %s and links to its parent', async (url, page, section, path) => {
    const { root, router } = await openSignedInApp();
    await router.navigateByUrl(url);
    await fixture!.whenStable();

    const breadcrumb = root.querySelector('nav[aria-label="Breadcrumb"]')!;
    expect(breadcrumb.querySelector('[aria-current="page"]')?.textContent?.trim()).toBe(page);
    const parent = breadcrumb.querySelector<HTMLAnchorElement>('a')!;
    expect(parent.textContent?.trim()).toBe(section);
    expect(parent.getAttribute('href')).toBe(path);

    parent.click();
    await fixture!.whenStable();

    expect(router.url).toBe(path);
    expect(breadcrumb.querySelector('[aria-current="page"]')?.textContent?.trim()).toBe(section);
    expect(breadcrumb.querySelector('a')).toBeNull();
  });

  it('updates the document title after a route change', async () => {
    const { router } = await openSignedInApp();
    await router.navigateByUrl('/images/generate');
    await fixture!.whenStable();
    expect(document.title).toBe('Generate image | Tempics');
  });

  it('moves focus into the main landmark after a route change', async () => {
    const { root, router } = await openSignedInApp();
    await router.navigateByUrl('/images/generate');
    await fixture!.whenStable();
    const main = root.querySelector('main')!;
    expect(document.activeElement).toBe(main);
  });

  it('moves focus to main through the skip link', async () => {
    const { root } = await openSignedInApp();
    const main = root.querySelector('main')!;
    const skipLink = root.querySelector<HTMLAnchorElement>('a[href="#main-content"]')!;
    skipLink.focus();
    skipLink.click();
    expect(document.activeElement).toBe(main);
  });

  it('returns to the sign-in view after sign-out', async () => {
    const { root, router } = await openSignedInApp();
    Array.from(root.querySelectorAll('button'))
      .find((entry) => entry.textContent?.trim() === 'Sign out')!
      .click();
    await fixture!.whenStable();
    expect(router.url).toBe('/sign-in');
    expect(root.querySelector('button')?.textContent?.trim()).toBe('Sign in');
  });
});
