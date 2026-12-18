import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { MatSelectHarness } from '@angular/material/select/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { App } from './app';
import { createAppConfig } from './app.config';
import { AuthSession } from '@app/core/auth/auth-session';
import { CONFIG_FIXTURE } from '@app/core/config/config-fixture';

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

const { apiBaseUrl } = CONFIG_FIXTURE;

async function openSignedInApp(url = '/component-lab') {
  TestBed.configureTestingModule({
    imports: [App],
    providers: [...createAppConfig(CONFIG_FIXTURE).providers, provideHttpClientTesting()],
  });
  await TestBed.inject(AuthSession).signIn();
  const fixture = TestBed.createComponent(App);
  await fixture.whenStable();
  const router = TestBed.inject(Router);
  await router.navigateByUrl(url);
  fixture.detectChanges();
  const root: HTMLElement = fixture.nativeElement;
  return { fixture, root, router, http: TestBed.inject(HttpTestingController) };
}

function expectList(http: HttpTestingController, url: string) {
  // The page's resource keeps the fixture unstable until the mocked GET resolves.
  return vi.waitFor(() => http.expectOne({ method: 'GET', url }));
}

function button(parent: ParentNode, label: string) {
  const match = Array.from(parent.querySelectorAll('button')).find(
    (candidate) => candidate.textContent?.trim() === label,
  );
  if (!match) throw new Error(`Missing button ${label}`);
  return match;
}

describe('Sign-in route', () => {
  it('opens Images when the sign-in callback returns to the root', async () => {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [...createAppConfig(CONFIG_FIXTURE).providers, provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(App);
    try {
      await fixture.whenStable();
      const router = TestBed.inject(Router);
      await router.navigateByUrl('/');
      await fixture.whenStable();
      const root: HTMLElement = fixture.nativeElement;
      root.querySelector<HTMLButtonElement>('app-landing-page button')!.click();
      await router.navigateByUrl('/');
      expect(router.url).toBe('/images');
      const http = TestBed.inject(HttpTestingController);
      const list = await expectList(http, `${apiBaseUrl}/images`);
      list.flush({ items: [] });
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
});

describe('Images route', () => {
  const imagesUrl = `${apiBaseUrl}/images`;

  it('opens the selected image through signed-in navigation and returns to Images after deletion', async () => {
    const { fixture, root, router, http } = await openSignedInApp();
    vi.stubGlobal(
      'URL',
      class extends URL {
        static override createObjectURL = () => 'blob:preview';
        static override revokeObjectURL = vi.fn();
      },
    );
    try {
      root.querySelector<HTMLAnchorElement>('nav a[href="/images"]')!.click();
      const list = await expectList(http, imagesUrl);
      expect(list.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      const id = '22222222-2222-2222-2222-222222222222';
      const filename = 'Event invitation.png';
      list.flush({
        items: [{ id, filename, templateName: 'Invitation', createdUtc: '2026-12-04T20:00:00Z' }],
      });
      await fixture.whenStable();
      const link = root.querySelector<HTMLAnchorElement>(`a[href="/images/preview?id=${id}"]`)!;
      expect(link.textContent).toContain(filename);
      link.click();
      await fixture.whenStable();
      expect(router.url).toBe(`/images/preview?id=${id}`);
      const request = http.expectOne({ method: 'GET', url: `${imagesUrl}/${id}/content` });
      expect(request.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      request.flush(new Blob(['preview'], { type: 'image/png' }), {
        headers: { 'Content-Disposition': "attachment; filename*=UTF-8''Event%20invitation.png" },
      });
      await fixture.whenStable();
      expect(root.querySelector('main img')?.getAttribute('alt')).toBe(filename);

      const deleteRequest = { method: 'DELETE', url: `${imagesUrl}/${id}` };
      button(root, 'Delete image').click();
      await fixture.whenStable();
      http.expectNone(deleteRequest);
      button(document.querySelector('[role="dialog"]')!, 'Delete image').click();
      const deletion = await vi.waitFor(() => http.expectOne(deleteRequest));
      expect(deletion.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      deletion.flush(null, { status: 204, statusText: 'No Content' });
      const refreshed = await expectList(http, imagesUrl);
      refreshed.flush({ items: [] });
      await fixture.whenStable();
      expect(router.url).toBe('/images');
      await vi.waitFor(() =>
        expect(document.querySelector('app-snackbar')?.textContent).toContain('Deleted.'),
      );
      http.verify();
    } finally {
      fixture.destroy();
      vi.unstubAllGlobals();
    }
  });

  it('cancels a pending image read when the preview ID changes', async () => {
    const { router, fixture, http } = await openSignedInApp('/images/preview?id=first');
    const first = http.expectOne({ method: 'GET', url: `${imagesUrl}/first/content` });

    await router.navigateByUrl('/images/preview?id=second');
    await fixture.whenStable();
    expect(first.cancelled).toBe(true);
    const second = http.expectOne({ method: 'GET', url: `${imagesUrl}/second/content` });
    second.flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect(document.querySelector('app-snackbar')?.textContent).toContain('Could not load data.');
    http.verify();
  });

  it.each([
    { scenario: 'without parameters', items: [], values: [] },
    {
      scenario: 'with parameters',
      items: [
        { id: '33333333-3333-3333-3333-333333333333', name: 'Greeting', parameterType: 'text' },
        { id: '44444444-4444-4444-4444-444444444444', name: 'Guest', parameterType: 'text' },
      ],
      values: [
        { parameterId: '33333333-3333-3333-3333-333333333333', value: ' Hello ' },
        { parameterId: '44444444-4444-4444-4444-444444444444', value: 'Sam' },
      ],
    },
  ])('posts the selected template $scenario and opens the preview', async ({ items, values }) => {
    const { root, router, fixture, http } = await openSignedInApp('/images');
    const images = await expectList(http, imagesUrl);
    images.flush({ items: [] });
    await fixture.whenStable();

    const link = root.querySelector<HTMLAnchorElement>(
      'app-image-list-page a[href="/images/generate"]',
    )!;
    expect(link.textContent).toContain('Generate image');
    link.click();
    const templates = await expectList(http, `${apiBaseUrl}/templates`);
    expect(templates.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    const templateId = '11111111-1111-1111-1111-111111111111';
    templates.flush({ items: [{ id: templateId, name: 'Invitation' }] });
    await fixture.whenStable();

    const page = root.querySelector('app-image-generator-page')!;
    const select = await TestbedHarnessEnvironment.loader(fixture).getHarness(MatSelectHarness);
    const generate = page.querySelector('button[type="submit"]') as HTMLButtonElement;
    expect(page.querySelector('h1')?.textContent).toBe('Generate image');
    const selection = select.clickOptions({ text: 'Invitation' });
    const parameters = await vi.waitFor(() =>
      http.expectOne({
        method: 'GET',
        url: `${apiBaseUrl}/templates/${templateId}/parameters`,
      }),
    );
    expect(parameters.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    parameters.flush({ items });
    await selection;
    const inputs = page.querySelectorAll('input');
    expect(inputs).toHaveLength(items.length);
    for (const [index, input] of inputs.entries()) {
      input.value = values[index]!.value;
      input.dispatchEvent(new Event('input', { bubbles: true }));
    }
    await fixture.whenStable();
    expect(generate.disabled).toBe(false);
    generate.click();
    await fixture.whenStable();

    const request = http.expectOne({ method: 'POST', url: imagesUrl });
    expect(request.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    expect(request.request.body).toBeInstanceOf(FormData);
    expect(Array.from(request.request.body.entries())).toEqual([
      ['templateId', templateId],
      ...values.map(({ parameterId, value }) => [parameterId, value]),
    ]);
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
    expect(root.querySelector('app-image-viewer-page h1')?.textContent).toBe('Image preview');
    http.expectOne({ method: 'GET', url: `${imagesUrl}/${imageId}/content` });
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Generated.');
    http.verify();
  });
});

describe('Templates route', () => {
  it('cancels a pending list read when leaving the page', async () => {
    const { router, fixture, http } = await openSignedInApp('/templates');
    const request = await expectList(http, `${apiBaseUrl}/templates`);

    await router.navigateByUrl('/component-lab');
    await fixture.whenStable();
    expect(request.cancelled).toBe(true);
    http.verify({ ignoreCancelled: true });
  });

  it('stays in the editor after creating a template through Add', async () => {
    const { root, router, fixture, http } = await openSignedInApp('/templates');
    const main = root.querySelector('main')!;
    const templates = await expectList(http, `${apiBaseUrl}/templates`);
    templates.flush({ items: [] });
    await fixture.whenStable();

    const addLink = main.querySelector<HTMLAnchorElement>('a[href="/templates/new"]');
    addLink!.click();
    await fixture.whenStable();
    http.expectNone((request) => request.url.endsWith('/parameters'));
    const addParameter = main.querySelector<HTMLButtonElement>(
      'app-parameter-definitions app-button button',
    )!;
    expect(addParameter.disabled).toBe(true);

    const name = main.querySelector<HTMLInputElement>(
      'app-template-editor-page app-text-field input',
    )!;
    name.value = '  Launch invitation  ';
    name.dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();
    const save = button(main, 'Save template');
    save.click();
    await fixture.whenStable();
    const id = '33333333-3333-3333-3333-333333333333';
    const create = http.expectOne({ method: 'POST', url: `${apiBaseUrl}/templates` });
    expect(create.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    create.flush({ id, name: 'Launch invitation' }, { status: 201, statusText: 'Created' });
    await fixture.whenStable();
    http
      .expectOne({ method: 'GET', url: `${apiBaseUrl}/templates/${id}/parameters` })
      .flush({ items: [] });
    await fixture.whenStable();
    expect(router.url).toBe('/templates/new');
    expect(name.value).toBe('Launch invitation');
    expect(save.disabled).toBe(true);
    expect(addParameter.disabled).toBe(false);
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Saved.');

    name.value = 'Updated invitation';
    name.dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();
    save.click();
    await fixture.whenStable();
    const update = http.expectOne({ method: 'PUT', url: `${apiBaseUrl}/templates/${id}` });
    expect(update.request.body.name).toBe('Updated invitation');
    update.flush(null, { status: 204, statusText: 'No Content' });
    await fixture.whenStable();
    expect(router.url).toBe('/templates/new');
    http.verify();
  });

  it('loads a template and its parameters through Edit and stays in the editor after saving', async () => {
    const { root, router, fixture, http } = await openSignedInApp();
    root.querySelector<HTMLAnchorElement>('nav a[href="/templates"]')!.click();
    const id = '22222222-2222-2222-2222-222222222222';
    const list = await expectList(http, `${apiBaseUrl}/templates`);
    expect(list.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    list.flush({ items: [{ id, name: 'Event invitation!' }] });
    await fixture.whenStable();

    root
      .querySelector<HTMLAnchorElement>(`app-template-list-page a[href="/templates/${id}/edit"]`)!
      .click();
    await fixture.whenStable();
    const detail = http.expectOne(`${apiBaseUrl}/templates/${id}`);
    expect(detail.request.method).toBe('GET');
    expect(detail.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    detail.flush({ id, name: 'Event invitation!', template: '<Border />\n' });
    await fixture.whenStable();

    const parameterUrl = `${apiBaseUrl}/templates/${id}/parameters`;
    const parameters = http.expectOne({ method: 'GET', url: parameterUrl });
    expect(parameters.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    parameters.flush({ items: [{ id: 'parameter-id', name: 'Guest', parameterType: 'text' }] });
    await fixture.whenStable();
    expect(root.querySelector('app-parameter-definitions td')?.textContent).toContain('Guest');

    const name = root.querySelector<HTMLInputElement>(
      'app-template-editor-page app-text-field input',
    )!;
    const markup = root.querySelector<HTMLTextAreaElement>(
      'app-template-editor-page app-markup-editor textarea',
    )!;
    expect(name.value).toBe('Event invitation!');
    expect(markup.value).toBe('<Border />\n');
    markup.value = '<Grid />\n  ';
    markup.dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();
    const save = button(root, 'Save template');
    expect(save.disabled).toBe(true);
    name.value = '  Updated invitation  ';
    name.dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();
    save.click();
    await fixture.whenStable();

    const update = http.expectOne(`${apiBaseUrl}/templates/${id}`);
    expect(update.request.method).toBe('PUT');
    expect(update.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    expect(update.request.body).toEqual({
      name: 'Updated invitation',
      template: '<Grid />\n  ',
    });
    update.flush(null, { status: 204, statusText: 'No Content' });
    await fixture.whenStable();

    expect(router.url).toBe(`/templates/${id}/edit`);
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Saved.');
    expect(name.value).toBe('Updated invitation');
    expect(save.disabled).toBe(true);
    http.verify();
  });

  it('deletes the saved template from its editor after confirmation and returns to the list', async () => {
    const { root, router, fixture, http } = await openSignedInApp('/templates');
    const firstId = '11111111-1111-1111-1111-111111111111';
    const selectedId = '22222222-2222-2222-2222-222222222222';
    const templates = await expectList(http, `${apiBaseUrl}/templates`);
    templates.flush({
      items: [
        { id: firstId, name: 'Same name' },
        { id: selectedId, name: 'Same name' },
      ],
    });
    await fixture.whenStable();

    const selected = root.querySelectorAll<HTMLAnchorElement>('a[href$="/edit"]')[1];
    assert.isDefined(selected);
    selected.click();
    const templateUrl = `${apiBaseUrl}/templates/${selectedId}`;
    const detail = await vi.waitFor(() => http.expectOne({ method: 'GET', url: templateUrl }));
    detail.flush({ id: selectedId, name: 'Same name', template: '<Panel />' });
    await fixture.whenStable();
    http.expectOne({ method: 'GET', url: `${templateUrl}/parameters` }).flush({ items: [] });
    await fixture.whenStable();

    const deleteRequest = { method: 'DELETE', url: templateUrl };
    button(root, 'Delete template').click();
    await fixture.whenStable();
    http.expectNone(deleteRequest);
    button(document.querySelector('[role="dialog"]')!, 'Delete template').click();
    const deletion = await vi.waitFor(() => http.expectOne(deleteRequest));
    expect(deletion.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    deletion.flush(null, { status: 204, statusText: 'No Content' });
    const list = await expectList(http, `${apiBaseUrl}/templates`);
    list.flush({ items: [{ id: firstId, name: 'Same name' }] });
    await fixture.whenStable();
    expect(router.url).toBe('/templates');
    expect(
      Array.from(root.querySelectorAll('a[href$="/edit"]'), (link) => link.getAttribute('href')),
    ).toEqual([`/templates/${firstId}/edit`]);
    http.verify();
  });
});

describe('Assets route', () => {
  it('deletes the confirmed asset and returns to the refreshed list', async () => {
    const { fixture, root, router, http } = await openSignedInApp('/assets/preview?key=Logo');
    const assetsUrl = `${apiBaseUrl}/assets`;
    try {
      http.expectOne(`${assetsUrl}/Logo/content`).flush(new Blob(['logo'], { type: 'image/png' }), {
        headers: { 'X-Asset-Key': 'Logo' },
      });
      await fixture.whenStable();
      button(root, 'Delete asset').click();
      await fixture.whenStable();
      const dialog = document.querySelector('[role="dialog"]')!;
      expect(dialog.textContent).toContain('"Logo"');
      const request = { method: 'DELETE', url: `${assetsUrl}/Logo` };
      http.expectNone(request);
      button(dialog, 'Delete asset').click();
      const deletion = await vi.waitFor(() => http.expectOne(request));
      expect(deletion.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      deletion.flush(null, { status: 204, statusText: 'No Content' });
      (await expectList(http, assetsUrl)).flush({ items: [] });
      await fixture.whenStable();
      expect(router.url).toBe('/assets');
      expect(document.querySelector('app-snackbar')?.textContent).toContain('Deleted.');
      http.verify();
    } finally {
      fixture.destroy();
    }
  });

  it('opens only the selected asset and returns through the Assets breadcrumb', async () => {
    const { fixture, root, router, http } = await openSignedInApp('/assets');
    const assetsUrl = `${apiBaseUrl}/assets`;
    vi.stubGlobal(
      'URL',
      class extends URL {
        static override createObjectURL = () => 'blob:asset';
        static override revokeObjectURL = vi.fn();
      },
    );
    try {
      const list = await expectList(http, assetsUrl);
      list.flush({
        items: [
          { key: 'Logo', width: 100, height: 50 },
          { key: 'Banner', width: 200, height: 80 },
        ],
      });
      await fixture.whenStable();
      http.verify();
      root.querySelector<HTMLAnchorElement>('a[href="/assets/preview?key=Banner"]')!.click();
      await fixture.whenStable();
      expect(router.url).toBe('/assets/preview?key=Banner');
      const request = http.expectOne({ method: 'GET', url: `${assetsUrl}/Banner/content` });
      expect(request.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      expect(request.request.responseType).toBe('blob');
      request.flush(new Blob(['banner'], { type: 'image/jpeg' }), {
        headers: { 'X-Asset-Key': 'Banner' },
      });
      await fixture.whenStable();
      expect(root.querySelector('main h1')?.textContent).toBe('Asset preview');
      expect(root.querySelector('main img')?.getAttribute('alt')).toBe('Banner');
      root
        .querySelector<HTMLAnchorElement>('nav[aria-label="Breadcrumb"] a[href="/assets"]')!
        .click();
      (await expectList(http, assetsUrl)).flush({ items: [] });
      await fixture.whenStable();
      expect(router.url).toBe('/assets');
      http.verify();
    } finally {
      fixture.destroy();
      vi.unstubAllGlobals();
    }
  });

  it('opens an asset URL directly without loading the list', async () => {
    const { http, fixture, root } = await openSignedInApp('/assets/preview?key=Missing');
    const request = http.expectOne(`${apiBaseUrl}/assets/Missing/content`);
    request.flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();
    expect(root.querySelector('main h1')?.textContent).toBe('Asset preview');
    expect(root.querySelector('nav[aria-label="Breadcrumb"] a[href="/assets"]')).not.toBeNull();
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Could not load data.');
    http.verify();
  });

  it('keeps a rejected upload for retry and refreshes Assets after saving', async () => {
    const { fixture, root, router, http } = await openSignedInApp('/assets/new');
    vi.stubGlobal(
      'URL',
      class extends URL {
        static override createObjectURL = () => 'blob:logo';
        static override revokeObjectURL = vi.fn();
      },
    );
    try {
      const key = root.querySelector<HTMLInputElement>('main app-text-field input')!;
      const picker = root.querySelector<HTMLInputElement>('main input[type="file"]')!;
      const file = new File(['image'], 'logo.webp', { type: 'image/webp' });
      key.value = '  Logo  ';
      key.dispatchEvent(new Event('input'));
      Object.defineProperty(picker, 'files', { value: [file] });
      picker.dispatchEvent(new Event('change'));
      fixture.detectChanges();

      const upload = { method: 'POST', url: `${apiBaseUrl}/assets` };
      button(root, 'Save').click();
      fixture.detectChanges();
      expect(button(root, 'Saving...').disabled).toBe(true);
      expect(button(root, 'Cancel').disabled).toBe(true);
      const first = await vi.waitFor(() => http.expectOne(upload));
      expect(key.disabled).toBe(true);
      expect(picker.disabled).toBe(true);
      expect(first.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
      expect(first.request.body).toBeInstanceOf(FormData);
      expect(first.request.body.get('key')).toBe('Logo');
      expect(first.request.body.get('file')).toBe(file);
      first.flush(null, { status: 409, statusText: 'Conflict' });
      await fixture.whenStable();
      expect(router.url).toBe('/assets/new');
      expect(key.disabled).toBe(false);
      expect(picker.disabled).toBe(false);
      expect(document.querySelector('app-snackbar')?.textContent).toContain('already exists');
      expect(root.querySelector('main img')?.getAttribute('alt')).toBe(file.name);

      key.value = 'NewLogo';
      key.dispatchEvent(new Event('input'));
      fixture.detectChanges();
      button(root, 'Save').click();
      const retry = await vi.waitFor(() => http.expectOne(upload));
      expect(retry.request.body.get('key')).toBe('NewLogo');
      expect(retry.request.body.get('file')).toBe(file);
      const asset = { key: 'NewLogo', width: 320, height: 160 };
      retry.flush(asset, { status: 201, statusText: 'Created' });
      const list = await expectList(http, upload.url);
      list.flush({ items: [asset] });
      await fixture.whenStable();
      expect(router.url).toBe('/assets');
      expect(root.querySelector('main table')?.textContent).toContain('NewLogo');
      http.verify();
    } finally {
      fixture.destroy();
      vi.unstubAllGlobals();
    }
  });

  it('opens Add Asset from an empty list without another request', async () => {
    const { fixture, root, router, http } = await openSignedInApp('/assets');
    const list = await expectList(http, `${apiBaseUrl}/assets`);
    list.flush({ items: [] });
    await fixture.whenStable();

    const link = root.querySelector<HTMLAnchorElement>('a[href="/assets/new"]')!;
    expect(link.textContent).toContain('Add Asset');
    link.click();
    await fixture.whenStable();

    expect(router.url).toBe('/assets/new');
    expect(root.querySelector('main h1')?.textContent).toBe('Add Asset');
    expect(root.querySelector('nav[aria-label="Breadcrumb"] a[href="/assets"]')).not.toBeNull();
    const key = root.querySelector<HTMLInputElement>('main input[type="text"]')!;
    const image = root.querySelector<HTMLInputElement>('main input[type="file"]')!;
    expect(key.labels?.[0]?.textContent).toContain('Key');
    expect(key.required).toBe(true);
    expect(image.labels?.[0]?.textContent?.trim()).toBe('Image');
    expect(image.accept).toBe('image/png,image/jpeg,image/webp,image/bmp');
    expect(button(root.querySelector('main')!, 'Choose image').disabled).toBe(false);

    http.verify();
  });

  it('loads asset keys and dimensions through signed-in navigation', async () => {
    const { fixture, root, router, http } = await openSignedInApp();
    const link = root.querySelector<HTMLAnchorElement>('nav a[href="/assets"]')!;
    link.click();

    const list = await expectList(http, `${apiBaseUrl}/assets`);
    expect(list.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    list.flush({
      items: [
        { key: 'CompanyLogo', width: 320, height: 160 },
        { key: 'Background', width: 1200, height: 630 },
      ],
    });
    await fixture.whenStable();

    expect(router.url).toBe('/assets');
    expect(link.getAttribute('aria-current')).toBe('page');
    const table = root.querySelector('table[aria-label="Assets"]')!;
    expect(Array.from(table.querySelectorAll('th'), (cell) => cell.textContent.trim())).toEqual([
      'Key',
      'Width (px)',
      'Height (px)',
    ]);
    expect(Array.from(table.querySelectorAll('td'), (cell) => cell.textContent.trim())).toEqual([
      'CompanyLogo',
      '320',
      '160',
      'Background',
      '1200',
      '630',
    ]);
    http.verify();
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
    '/assets',
    '/assets/new',
    '/assets/preview?key=Logo',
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
  it('marks only the current section when navigating between nested routes', async () => {
    const { root, router, fixture, http } = await openSignedInApp();
    const navigation = root.querySelector('nav[aria-label="Primary navigation"]')!;
    const currentLinks = () =>
      Array.from(navigation.querySelectorAll('[aria-current="page"]'), (link) =>
        link.textContent?.trim(),
      );

    await router.navigateByUrl('/images/generate');
    const templates = await expectList(http, `${apiBaseUrl}/templates`);
    templates.flush({ items: [] });
    await fixture.whenStable();
    expect(currentLinks()).toEqual(['Images']);

    await router.navigateByUrl('/templates/template-id/edit');
    await fixture.whenStable();
    expect(currentLinks()).toEqual(['Templates']);

    await router.navigateByUrl('/images/preview?id=image');
    await fixture.whenStable();
    expect(currentLinks()).toEqual(['Images']);
  });

  it.each([
    ['/images/preview?id=image', 'Image preview', 'Images', '/images'],
    ['/templates/template-id/edit', 'Edit template', 'Templates', '/templates'],
  ])('shows the breadcrumb for %s and links to its parent', async (url, page, section, path) => {
    const { root, router, fixture, http } = await openSignedInApp();
    await router.navigateByUrl(url);
    await fixture.whenStable();

    const breadcrumb = root.querySelector('nav[aria-label="Breadcrumb"]')!;
    expect(breadcrumb.querySelector('[aria-current="page"]')?.textContent?.trim()).toBe(page);
    const parent = breadcrumb.querySelector<HTMLAnchorElement>('a')!;
    expect(parent.textContent?.trim()).toBe(section);
    expect(parent.getAttribute('href')).toBe(path);

    parent.click();
    const list = await expectList(http, apiBaseUrl + path);
    list.flush({ items: [] });
    await fixture.whenStable();

    expect(router.url).toBe(path);
    expect(breadcrumb.querySelector('[aria-current="page"]')?.textContent?.trim()).toBe(section);
    expect(breadcrumb.querySelector('a')).toBeNull();
  });

  it('updates the title and moves focus to main after a route change', async () => {
    const { root, router, fixture, http } = await openSignedInApp();
    await router.navigateByUrl('/images/generate');
    const templates = await expectList(http, `${apiBaseUrl}/templates`);
    templates.flush({ items: [] });
    await fixture.whenStable();
    expect(document.title).toBe('Generate image | Tempics');
    const main = root.querySelector('main')!;
    expect(document.activeElement).toBe(main);
  });

  it('moves focus to main through the skip link', async () => {
    const { root, fixture } = await openSignedInApp();
    const main = root.querySelector('main')!;
    const skipLink = root.querySelector<HTMLAnchorElement>('a[href="#main-content"]')!;
    skipLink.focus();
    skipLink.click();
    expect(document.activeElement).toBe(main);
  });

  it('returns to the sign-in view after sign-out', async () => {
    const { root, router, fixture } = await openSignedInApp();
    Array.from(root.querySelectorAll('button'))
      .find((entry) => entry.textContent?.trim() === 'Sign out')!
      .click();
    await fixture.whenStable();
    expect(router.url).toBe('/sign-in');
    expect(root.querySelector('button')?.textContent?.trim()).toBe('Sign in');
  });
});
