import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationInitStatus } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { InteractionRequiredAuthError } from '@azure/msal-browser';
import { createAppConfig } from '@app/app.config';
import { CONFIG_FIXTURE } from '@app/core/config/config-fixture';
import { button } from '@app/testing/button';
import { waitForDialog } from '@app/testing/wait-for-dialog';
import { AUTH_CLIENT } from './auth-client';
import { ACCOUNT_FIXTURE, createAuthClient, pendingResponse } from './auth-client-fixture';

describe('Session renewal in the template editor', () => {
  const id = '22222222-2222-2222-2222-222222222222';
  const pageUrl = `/templates/${id}/edit`;
  const apiUrl = `${CONFIG_FIXTURE.apiBaseUrl}/templates/${id}`;
  const draft = '<Grid><TextBlock Text="Unsaved" /></Grid>';

  it('resumes the original save once with the renewed token and draft', async () => {
    const { http, editor, dialog } = await startSave();
    button(dialog, 'Sign in').click();
    const save = await vi.waitFor(() => http.expectOne({ method: 'PUT', url: apiUrl }));
    expect(save.request.headers.get('Authorization')).toBe('Bearer renewed-token');
    expect(save.request.body).toEqual({ name: 'Invitation', template: draft });
    save.flush(null, { status: 204, statusText: 'No Content' });
    expect(TestBed.inject(Router).url).toBe(pageUrl);
    expect(editor.querySelector('textarea')?.value).toBe(draft);
    http.verify();
  });

  it('leaves the draft editable without sending a request when sign-in is canceled', async () => {
    const { http, editor, dialog, client } = await startSave();
    button(dialog, 'Cancel').click();
    await vi.waitFor(() => expect(button(editor, 'Save template').disabled).toBe(false));
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Sign-in canceled');
    expect(TestBed.inject(Router).url).toBe(pageUrl);
    expect(editor.querySelector('textarea')?.value).toBe(draft);
    expect(client.acquireTokenPopup).not.toHaveBeenCalled();
    http.verify();
  });

  it('loads the destination with a fresh token after navigation cancels a pending save', async () => {
    const { client, dialog, http } = await startSave();
    const popup = pendingResponse({ account: ACCOUNT_FIXTURE, accessToken: 'discarded-token' });
    client.acquireTokenPopup.mockReturnValueOnce(popup.promise);
    button(dialog, 'Sign in').click();

    await TestBed.inject(Router).navigateByUrl('/templates');
    await vi.waitFor(() =>
      expect(document.querySelector('app-template-list-page [role="progressbar"]')).not.toBeNull(),
    );
    const listUrl = `${CONFIG_FIXTURE.apiBaseUrl}/templates`;
    http.expectNone(listUrl);
    popup.finish();

    const list = await vi.waitFor(() => http.expectOne({ method: 'GET', url: listUrl }));
    expect(list.request.headers.get('Authorization')).toBe('Bearer api-access-token');
    list.flush({ items: [] });
    http.expectNone(apiUrl);
    http.verify();
  });

  async function startSave() {
    const { http, harness, client } = await openEditor();
    const editor = harness.routeNativeElement!;
    enterDraft(editor);
    harness.detectChanges();
    client.acquireTokenSilent.mockRejectedValueOnce(new InteractionRequiredAuthError());
    button(editor, 'Save template').click();
    const dialog = await waitForDialog();
    http.expectNone(apiUrl);
    return { http, editor, dialog, client };
  }

  async function openEditor() {
    const client = createAuthClient(ACCOUNT_FIXTURE);
    TestBed.configureTestingModule({
      providers: [
        ...createAppConfig(CONFIG_FIXTURE).providers,
        { provide: AUTH_CLIENT, useValue: client },
        provideHttpClientTesting(),
      ],
    });
    await TestBed.inject(ApplicationInitStatus).donePromise;
    const http = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create(pageUrl);
    await loadTemplate(http);
    return { http, harness, client };
  }

  async function loadTemplate(http: HttpTestingController) {
    const detail = await vi.waitFor(() => http.expectOne(apiUrl));
    detail.flush({ id, name: 'Invitation', template: '<Panel />' });
    const parameters = await vi.waitFor(() => http.expectOne(`${apiUrl}/parameters`));
    parameters.flush({ items: [] });
  }

  function enterDraft(editor: HTMLElement) {
    const markup = editor.querySelector<HTMLTextAreaElement>('app-markup-editor textarea')!;
    markup.value = draft;
    markup.dispatchEvent(new Event('input', { bubbles: true }));
  }
});
