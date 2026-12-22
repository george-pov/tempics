import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { provideRouter } from '@angular/router';
import { AuthSession } from '@app/core/auth/auth-session';
import { bearerInterceptor } from '@app/core/auth/bearer-interceptor';
import { CONFIG_FIXTURE } from '@app/core/config/config-fixture';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import type { TemplateParameter } from '@app/shared/api/templates/models/template-parameter';
import { ParameterDefinitions } from './parameter-definitions';

describe('ParameterDefinitions', () => {
  const templateId = 'invitation';
  const guest: TemplateParameter = { name: 'Guest', parameterType: 'text' };
  const greeting: TemplateParameter = {
    name: 'Greeting',
    parameterType: 'text',
  };
  const url = `${CONFIG_FIXTURE.apiBaseUrl}/templates/${templateId}/parameters`;
  const list = { method: 'GET', url };
  const update = { method: 'PUT', url: `${url}/${guest.name}` };
  const remove = { method: 'DELETE', url: `${url}/${guest.name}` };
  let fixture: ComponentFixture<ParameterDefinitions>;
  let http: HttpTestingController;
  let panel: HTMLElement;
  let focusHeading: ReturnType<typeof vi.fn<() => void>>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([bearerInterceptor])),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: CONFIG_FIXTURE },
        { provide: AuthSession, useValue: { acquireApiToken: async () => 'fixture-access-token' } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ParameterDefinitions);
    panel = fixture.nativeElement;
    focusHeading = vi.fn<() => void>();
    fixture.componentInstance.headingFocusRequested.subscribe(focusHeading);
    fixture.componentRef.setInput('templateId', templateId);
  });

  afterEach(() => http.verify());

  async function load(items: TemplateParameter[]) {
    await fixture.whenStable();
    http.expectOne(list).flush({ items });
    await fixture.whenStable();
  }

  function dialog() {
    return document.querySelector<HTMLElement>('[role="dialog"]');
  }

  function action(label: string) {
    return Array.from(dialog()!.querySelectorAll('button')).find(
      (button) => button.textContent?.trim() === label,
    )!;
  }

  async function openDialog(button: HTMLButtonElement) {
    button.focus();
    button.click();
    await fixture.whenStable();
  }

  function addButton() {
    return panel.querySelector<HTMLButtonElement>('app-button button')!;
  }

  function deleteButton() {
    return panel.querySelector<HTMLButtonElement>('button[aria-label="Delete parameter Guest"]')!;
  }

  async function enterName(value: string) {
    const input = dialog()!.querySelector('input')!;
    input.value = value;
    input.dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();
  }

  async function editGuest() {
    await openDialog(
      panel.querySelector<HTMLButtonElement>('button[aria-label="Edit parameter Guest"]')!,
    );
    expect(dialog()?.getAttribute('aria-label')).toBe('Edit parameter');
  }

  function typeSelect() {
    return TestbedHarnessEnvironment.documentRootLoader(fixture).getHarness(MatSelectHarness);
  }

  async function saveEdit() {
    action('Save').click();
    await fixture.whenStable();
    return http.expectOne(update);
  }

  async function renameGuest(name: string) {
    await editGuest();
    await enterName(name);
    return saveEdit();
  }

  it('prompts the user to save a draft before adding parameters', async () => {
    fixture.componentRef.setInput('templateId', null);
    await fixture.whenStable();
    expect(panel.textContent).toContain('Save the template to add parameters.');
    expect(addButton().disabled).toBe(true);

    fixture.componentRef.setInput('templateId', templateId);
    await load([]);
    expect(panel.textContent).toContain('No data available.');
    expect(addButton().disabled).toBe(false);
  });

  it('shows all parameters without pagination beyond ten rows', async () => {
    const items: TemplateParameter[] = Array.from({ length: 12 }, (_, i) => ({
      name: `Field${i}`,
      parameterType: 'text',
    }));
    await load(items);

    expect(panel.querySelectorAll('tbody tr')).toHaveLength(items.length);
    expect(panel.querySelector('[aria-label="Template Parameters pagination"]')).toBeNull();
  });

  it('sorts by type and shows the matching case-sensitive reference in each row', async () => {
    await load([guest, { name: 'Profile_Photo', parameterType: 'image' }]);
    const headers = panel.querySelectorAll<HTMLElement>('th [role="button"]');
    expect(headers[1]?.textContent).toContain('Parameter type');
    headers[1]!.click();
    await fixture.whenStable();

    const rows = panel.querySelectorAll('tbody tr');
    expect(rows[0]?.querySelector('code')?.textContent).toBe(
      '{DynamicResource Parameter_Profile_Photo}',
    );
    expect(rows[0]?.querySelectorAll('td')[1]?.textContent.trim()).toBe('Image');
    expect(rows[1]?.querySelector('code')?.textContent).toBe('[[Guest]]');
    expect(rows[1]?.querySelectorAll('td')[1]?.textContent.trim()).toBe('Text');
  });

  it('sorts by parameter name and keeps actions with the matching row', async () => {
    await load([guest, greeting]);
    const headers = panel.querySelectorAll<HTMLElement>('th [role="button"]');
    expect(headers[0]?.textContent).toContain('Parameter name');
    headers[0]!.click();
    await fixture.whenStable();

    const first = panel.querySelector('tbody tr')!;
    expect(first.querySelector('code')?.textContent).toBe('[[Greeting]]');
    expect(first.querySelector('button[aria-label="Edit parameter Greeting"]')).not.toBeNull();
    expect(first.querySelector('button[aria-label="Delete parameter Greeting"]')).not.toBeNull();
  });

  it('focuses the name field and restores focus to Add on cancellation', async () => {
    await load([]);
    const add = addButton();
    await openDialog(add);
    expect(dialog()?.getAttribute('aria-label')).toBe('Add parameter');
    const input = dialog()!.querySelector('input')!;
    expect(input.value).toBe('');
    expect(action('Save').disabled).toBe(true);
    await vi.waitFor(() => expect(document.activeElement).toBe(input));
    await enterName('Guest');
    action('Cancel').click();
    await vi.waitFor(() => expect(dialog()).toBeNull());
    expect(document.activeElement).toBe(add);
    http.expectNone(url);
  });

  it('adds a text parameter by default and refreshes after creation', async () => {
    await load([]);
    await openDialog(addButton());
    await enterName('  Guest_1  ');
    action('Save').click();
    await fixture.whenStable();
    const post = http.expectOne({ method: 'POST', url });
    expect(post.request.body).toEqual({ name: 'Guest_1', parameterType: 'text' });
    expect(post.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    expect(action('Saving...').disabled).toBe(true);
    expect(action('Cancel').disabled).toBe(true);
    const created = { name: 'Guest_1', parameterType: 'text' };
    post.flush(created, { status: 201, statusText: 'Created' });
    const refresh = await vi.waitFor(() => http.expectOne(list));
    refresh.flush({ items: [created] });
    await fixture.whenStable();
    expect(panel.querySelector('button[aria-label="Edit parameter Guest_1"]')).not.toBeNull();
  });

  it.each([
    [400, 'image_parameter_limit', 'A template can have up to 4 image parameters.'],
    [400, 'parameter_invalid', 'Save failed.'],
    [413, 'parameter_too_large', 'The parameter list is too large.'],
    [409, 'parameter_exists', 'A parameter with this name already exists.'],
  ])('keeps the selected image type after HTTP %i %s', async (status, code, message) => {
    await load([]);
    await openDialog(addButton());
    await enterName('Photo');
    const type = await typeSelect();
    expect(dialog()?.textContent).toContain('Parameter type');
    expect(await type.getValueText()).toBe('Text');
    await type.clickOptions({ text: 'Image' });
    action('Save').click();
    await fixture.whenStable();

    const post = http.expectOne({ method: 'POST', url });
    expect(post.request.body).toEqual({ name: 'Photo', parameterType: 'image' });
    expect(await type.isDisabled()).toBe(true);
    post.flush({ code }, { status, statusText: 'Save failed' });
    await fixture.whenStable();
    expect(dialog()?.querySelector('[role="alert"]')?.textContent).toContain(message);
    expect(await type.isDisabled()).toBe(false);
    expect(await type.getValueText()).toBe('Image');
    http.expectNone(list);
  });

  it('changes only the type and shows the saved image reference and selection on reopen', async () => {
    await load([guest]);
    await editGuest();
    const type = await typeSelect();
    await type.clickOptions({ text: 'Image' });
    expect(action('Save').disabled).toBe(false);

    const put = await saveEdit();
    expect(put.request.body).toEqual({ name: 'Guest', parameterType: 'image' });
    expect(await type.isDisabled()).toBe(true);
    put.flush({ ...guest, parameterType: 'image' });
    await vi.waitFor(() => expect(dialog()).toBeNull());
    await fixture.whenStable();
    expect(panel.querySelector('code')?.textContent).toBe('{DynamicResource Parameter_Guest}');

    await editGuest();
    const savedType = await typeSelect();
    expect(await savedType.getValueText()).toBe('Image');
    expect(action('Save').disabled).toBe(true);
  });

  it('saves a new name and text type together for an image parameter', async () => {
    await load([{ ...guest, parameterType: 'image' }]);
    await editGuest();
    const type = await typeSelect();
    await type.clickOptions({ text: 'Text' });
    await enterName(' Caption ');

    const put = await saveEdit();
    expect(put.request.body).toEqual({ name: 'Caption', parameterType: 'text' });
    put.flush({ name: 'Caption', parameterType: 'text' });
    await vi.waitFor(() => expect(dialog()).toBeNull());
    await fixture.whenStable();
    expect(panel.querySelector('code')?.textContent).toBe('[[Caption]]');
  });

  it('keeps a rejected image selection and clears the limit error when reverted', async () => {
    await load([guest]);
    await editGuest();
    const type = await typeSelect();
    await type.clickOptions({ text: 'Image' });
    const put = await saveEdit();
    put.flush({ code: 'image_parameter_limit' }, { status: 400, statusText: 'Bad Request' });
    await fixture.whenStable();

    expect(dialog()?.textContent).toContain('A template can have up to 4 image parameters.');
    expect(await type.getValueText()).toBe('Image');
    await type.clickOptions({ text: 'Text' });
    expect(dialog()?.querySelector('[role="alert"]')).toBeNull();
    expect(action('Save').disabled).toBe(true);
    action('Cancel').click();
    await vi.waitFor(() => expect(dialog()).toBeNull());
    expect(panel.querySelector('code')?.textContent).toBe('[[Guest]]');
  });

  it('keeps the attempted rename and shows a safe error if saving fails', async () => {
    await load([guest]);
    const request = await renameGuest('Greeting');
    request.flush(null, { status: 503, statusText: 'Service Unavailable' });
    await fixture.whenStable();
    expect(dialog()?.querySelector('[role="alert"]')?.textContent).toContain('Save failed.');
    expect(dialog()?.querySelector('input')?.value).toBe('Greeting');
    expect(action('Save').disabled).toBe(false);
    http.expectNone(list);
  });

  it('keeps the attempted rename after a conflict and applies the successful retry', async () => {
    await load([guest]);
    const conflict = await renameGuest('Greeting');
    expect(conflict.request.body).toEqual({ name: 'Greeting' });
    expect(conflict.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    conflict.flush(null, { status: 409, statusText: 'Conflict' });
    await fixture.whenStable();
    expect(dialog()?.textContent).toContain('A parameter with this name already exists.');
    expect(dialog()?.querySelector('input')?.value).toBe('Greeting');
    http.expectNone(list);

    const newName = `G${'x'.repeat(63)}`;
    await enterName(newName);
    action('Save').click();
    await fixture.whenStable();
    const retry = http.expectOne(update);
    expect(retry.request.body).toEqual({ name: newName });
    retry.flush({ ...guest, name: newName });
    await vi.waitFor(() => expect(dialog()).toBeNull());
    expect(focusHeading).toHaveBeenCalledOnce();
    await fixture.whenStable();
    expect(panel.querySelector('td')?.textContent).toContain(newName);
    expect(panel.querySelector('code')?.textContent).toBe(`[[${newName}]]`);
  });

  it('uses the returned type and name for consecutive edits without reloading the list', async () => {
    await load([guest]);
    const first = await renameGuest('Greeting');
    expect(first.request.body).toEqual({ name: 'Greeting' });
    first.flush({ name: 'Greeting', parameterType: 'image' });
    await vi.waitFor(() => expect(dialog()).toBeNull());
    await fixture.whenStable();
    expect(panel.querySelector('code')?.textContent).toBe('{DynamicResource Parameter_Greeting}');
    await openDialog(
      panel.querySelector<HTMLButtonElement>('button[aria-label="Edit parameter Greeting"]')!,
    );
    await enterName('LatestName');
    action('Save').click();
    await fixture.whenStable();
    const second = http.expectOne({ method: 'PUT', url: url + '/Greeting' });
    expect(second.request.body).toEqual({ name: 'LatestName' });
    second.flush({ name: 'LatestName', parameterType: 'image' });
    await vi.waitFor(() => expect(dialog()).toBeNull());
    await fixture.whenStable();
    expect(panel.querySelector('code')?.textContent).toBe('{DynamicResource Parameter_LatestName}');
    http.expectNone(list);
  });

  it('supersedes a pending creation refresh when an existing row is renamed', async () => {
    await load([guest]);
    await openDialog(addButton());
    await enterName('Greeting');
    action('Save').click();
    await fixture.whenStable();
    http.expectOne({ method: 'POST', url }).flush(greeting);
    const pending = await vi.waitFor(() => http.expectOne(list));

    const edit = await renameGuest('Speaker');
    const speaker = { ...guest, name: 'Speaker' };
    edit.flush(speaker);
    const latest = await vi.waitFor(() => http.expectOne(list));
    expect(pending.cancelled).toBe(true);
    latest.flush({ items: [speaker, greeting] });
    await fixture.whenStable();
    expect(panel.textContent).toContain('[[Speaker]]');
    expect(panel.textContent).toContain('[[Greeting]]');
  });

  it('restores focus to the row on cancellation without deleting or refreshing', async () => {
    await load([greeting, guest]);
    const button = deleteButton();
    await openDialog(button);
    expect(dialog()?.textContent).toContain('Delete "Guest" from this template?');
    http.expectNone(remove);
    action('Cancel').click();
    await vi.waitFor(() => expect(dialog()).toBeNull());
    expect(document.activeElement).toBe(button);
    http.expectNone(remove);
    http.expectNone(list);
  });

  it('keeps the row available after a failed delete without refreshing', async () => {
    await load([guest]);
    await openDialog(deleteButton());
    action('Delete parameter').click();
    const failed = await vi.waitFor(() => http.expectOne(remove));
    expect(deleteButton().disabled).toBe(true);
    failed.flush(null, { status: 503, statusText: 'Service Unavailable' });
    await fixture.whenStable();
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Delete failed.');
    expect(panel.querySelector('tbody')?.textContent).toContain('Guest');
    expect(deleteButton().disabled).toBe(false);
    http.expectNone(list);
    await openDialog(deleteButton());
    action('Cancel').click();
    await vi.waitFor(() => expect(dialog()).toBeNull());
    http.expectNone(remove);
  });

  it('deletes the confirmed row, keeps the table visible and requests heading focus', async () => {
    await load([greeting, guest]);
    await openDialog(deleteButton());
    action('Delete parameter').click();
    const deletion = await vi.waitFor(() => http.expectOne(remove));
    expect(deletion.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    expect(deletion.request.body).toBeNull();
    deletion.flush(null, { status: 204, statusText: 'No Content' });
    const refresh = await vi.waitFor(() => http.expectOne(list));
    expect(panel.querySelector('tbody')?.textContent).toContain('Greeting');
    refresh.flush({ items: [greeting] });
    await fixture.whenStable();
    expect(panel.querySelector('tbody')?.textContent).toContain('Greeting');
    expect(panel.querySelector('tbody')?.textContent).not.toContain('Guest');
    expect(focusHeading).toHaveBeenCalledOnce();
  });
});
