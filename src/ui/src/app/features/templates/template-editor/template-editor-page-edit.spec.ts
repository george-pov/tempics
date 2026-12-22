import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  ActivatedRoute,
  convertToParamMap,
  type ParamMap,
  provideRouter,
  Router,
} from '@angular/router';
import { BehaviorSubject, of, Subject } from 'rxjs';
import { PreviewApi } from '@app/shared/api/preview/preview-api';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateDetail } from '@app/shared/api/templates/models/template-detail';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { TemplateEditorPage } from './template-editor-page';

describe('TemplateEditorPage edit mode', () => {
  const id = '11111111-1111-1111-1111-111111111111';
  const nextId = '22222222-2222-2222-2222-222222222222';
  const saved: TemplateDetail = {
    id,
    name: 'Event invitation',
    template: '<Border />\n  ',
  };

  let fixture: ComponentFixture<TemplateEditorPage>;
  let routeParams: BehaviorSubject<ParamMap>;
  let detailResponse: Subject<TemplateDetail>;
  let detailResponses: Map<string, Subject<TemplateDetail>>;
  let updateResponse: Subject<void>;
  let updateResponses: Subject<void>[];
  let previewResponse: Subject<Blob>;
  let getTemplate: ReturnType<typeof vi.fn>;
  let getParameters: ReturnType<typeof vi.fn>;
  let updateTemplate: ReturnType<typeof vi.fn>;
  let createTemplate: ReturnType<typeof vi.fn>;
  let deleteTemplate: ReturnType<typeof vi.fn>;
  let renderPreview: ReturnType<typeof vi.fn>;
  let createUrl: ReturnType<typeof vi.fn>;
  let revokeUrl: ReturnType<typeof vi.fn>;
  const png = new Blob(['preview'], { type: 'image/png' });
  const originalCreate = Object.getOwnPropertyDescriptor(URL, 'createObjectURL');
  const originalRevoke = Object.getOwnPropertyDescriptor(URL, 'revokeObjectURL');

  beforeEach(async () => {
    routeParams = new BehaviorSubject<ParamMap>(convertToParamMap({ id }));
    detailResponse = new Subject<TemplateDetail>();
    detailResponses = new Map([[id, detailResponse]]);
    updateResponse = new Subject<void>();
    updateResponses = [updateResponse];
    previewResponse = new Subject<Blob>();
    getTemplate = vi.fn((requestedId: string) => {
      let response = detailResponses.get(requestedId);
      if (!response) {
        response = new Subject<TemplateDetail>();
        detailResponses.set(requestedId, response);
      }
      return response.asObservable();
    });
    getParameters = vi.fn(() => of({ items: [] }));
    let nextUpdate = 0;
    updateTemplate = vi.fn(() => {
      const response = updateResponses[nextUpdate] ?? new Subject<void>();
      updateResponses[nextUpdate] = response;
      nextUpdate++;
      return response.asObservable();
    });
    createTemplate = vi.fn();
    deleteTemplate = vi.fn(() => of(undefined));
    renderPreview = vi.fn(() => previewResponse.asObservable());
    createUrl = vi.fn(() => 'blob:first');
    revokeUrl = vi.fn();
    Object.defineProperty(URL, 'createObjectURL', {
      configurable: true,
      writable: true,
      value: createUrl,
    });
    Object.defineProperty(URL, 'revokeObjectURL', {
      configurable: true,
      writable: true,
      value: revokeUrl,
    });
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { paramMap: routeParams.asObservable() },
        },
        {
          provide: TemplateApi,
          useValue: {
            createTemplate,
            deleteTemplate,
            deleteParameter: () => of(undefined),
            getTemplate,
            updateTemplate,
            getParameters,
          },
        },
        { provide: PreviewApi, useValue: { renderPreview } },
      ],
    });
    fixture = TestBed.createComponent(TemplateEditorPage);
    await fixture.whenStable();
  });

  afterEach(() => {
    fixture.destroy();
    if (originalCreate) Object.defineProperty(URL, 'createObjectURL', originalCreate);
    else Reflect.deleteProperty(URL, 'createObjectURL');
    if (originalRevoke) Object.defineProperty(URL, 'revokeObjectURL', originalRevoke);
    else Reflect.deleteProperty(URL, 'revokeObjectURL');
  });

  function page(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function nameField(): HTMLInputElement {
    return page().querySelector('app-text-field input') as HTMLInputElement;
  }

  function markupField(): HTMLTextAreaElement {
    return page().querySelector('app-markup-editor textarea') as HTMLTextAreaElement;
  }

  function button(label: RegExp): HTMLButtonElement {
    const match = Array.from(page().querySelectorAll<HTMLButtonElement>('button')).find((entry) =>
      label.test(entry.textContent ?? ''),
    );
    if (!match) throw new Error(`Missing button ${label}`);
    return match;
  }

  async function edit(field: HTMLInputElement | HTMLTextAreaElement, value: string): Promise<void> {
    field.value = value;
    field.dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();
  }

  async function load(detail: TemplateDetail = saved): Promise<void> {
    detailResponse.next(detail);
    detailResponse.complete();
    await fixture.whenStable();
  }

  async function changeRouteId(nextId: string): Promise<void> {
    routeParams.next(convertToParamMap({ id: nextId }));
    await fixture.whenStable();
  }

  it('loads only the selected detail before showing the form', async () => {
    expect(getTemplate).toHaveBeenCalledExactlyOnceWith(id);
    expect(page().querySelector('[role="progressbar"]')?.getAttribute('aria-label')).toContain(
      'Loading...',
    );
    expect(page().querySelector('form')).toBeNull();

    await load();
    expect(nameField().value).toBe(saved.name);
    expect(markupField().value).toBe(saved.template);
    expect(page().querySelector('form')).not.toBeNull();
    expect(button(/save template/i).disabled).toBe(true);
    await changeRouteId(id);
    expect(getTemplate).toHaveBeenCalledOnce();
    expect(createTemplate).not.toHaveBeenCalled();
    expect(renderPreview).not.toHaveBeenCalled();
  });

  it('keeps draft edits and loaded parameters when the panel is collapsed and reopened', async () => {
    await load();
    await edit(markupField(), '<Grid />');
    const table = page().querySelector('table[aria-label="Template Parameters"]')!;
    const toggle = page().querySelector<HTMLButtonElement>(
      'button[aria-label="Collapse Template Parameters"]',
    )!;
    toggle.click();
    await fixture.whenStable();
    expect(table.closest('[hidden]')).not.toBeNull();
    expect(markupField().value).toBe('<Grid />');

    toggle.click();
    await fixture.whenStable();
    expect(table.closest('[hidden]')).toBeNull();
    expect(markupField().value).toBe('<Grid />');
    expect(getParameters).toHaveBeenCalledExactlyOnceWith(id);
  });

  it('returns focus to the panel heading when a parameter is deleted', async () => {
    getParameters.mockReturnValueOnce(of({ items: [{ name: 'Guest', parameterType: 'text' }] }));
    vi.spyOn(TestBed.inject(DialogService), 'open').mockReturnValueOnce(of('delete'));
    await load();
    page().querySelector<HTMLButtonElement>('button[aria-label="Delete parameter Guest"]')!.click();
    await fixture.whenStable();

    expect(document.activeElement).toBe(page().querySelector('app-collapsible-panel h2'));
    expect(document.activeElement?.textContent).toBe('Template Parameters');
  });

  it('resets both fields when another template loads before the next render', async () => {
    await load();
    await edit(nameField(), 'Unsaved name');
    await edit(markupField(), '<Panel />');

    routeParams.next(convertToParamMap({ id: nextId }));
    detailResponses.get(nextId)!.next({ id: nextId, name: 'Second', template: '<Grid />' });
    await fixture.whenStable();

    expect(nameField().value).toBe('Second');
    expect(markupField().value).toBe('<Grid />');
    expect(button(/save template/i).disabled).toBe(true);
    expect(button(/cancel/i).disabled).toBe(true);
  });

  it('cancels a pending detail read and loads only the new route ID', async () => {
    expect(detailResponse.observed).toBe(true);
    await changeRouteId(nextId);
    expect(detailResponse.observed).toBe(false);
    expect(getTemplate).toHaveBeenCalledTimes(2);
    expect(getTemplate).toHaveBeenLastCalledWith(nextId);
    expect(page().querySelector('form')).toBeNull();
    expect(page().querySelector('[role="progressbar"]')).not.toBeNull();

    detailResponse.next(saved);
    await fixture.whenStable();
    expect(page().querySelector('form')).toBeNull();

    const nextDetail: TemplateDetail = {
      id: nextId,
      name: 'Second-template',
      template: '<Grid />',
    };
    detailResponses.get(nextId)!.next(nextDetail);
    detailResponses.get(nextId)!.complete();
    await fixture.whenStable();
    expect(nameField().value).toBe(nextDetail.name);
    expect(markupField().value).toBe(nextDetail.template);
  });

  it.each([404, 503])(
    'shows a generic error and a Templates link when loading fails with status %i',
    async (status) => {
      detailResponse.error(new HttpErrorResponse({ status, error: 'private backend details' }));
      await fixture.whenStable();
      expect(page().querySelector('form')).toBeNull();
      expect(document.querySelector('app-snackbar')?.textContent).toContain('Could not load data.');
      expect(page().querySelector('a[href="/templates"]')).not.toBeNull();
      expect(document.body.textContent).not.toContain('private backend details');
    },
  );

  it('hides the image preview until Preview is clicked', async () => {
    await load();
    const panel = page().querySelector('[aria-labelledby="preview-title"]')!;
    expect(panel.closest('[hidden]')).not.toBeNull();

    button(/preview/i).click();
    await fixture.whenStable();
    expect(panel.closest('[hidden]')).toBeNull();
    expect(panel.querySelector('[role="progressbar"]')).not.toBeNull();

    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
    expect(panel.closest('[hidden]')).toBeNull();
    expect(panel.querySelector('img')?.getAttribute('src')).toBe('blob:first');
  });

  it('revokes the old preview when the route changes to another template', async () => {
    await load();
    button(/preview/i).click();
    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
    expect(page().querySelector('img')?.getAttribute('src')).toBe('blob:first');

    await changeRouteId(nextId);
    expect(revokeUrl).toHaveBeenCalledExactlyOnceWith('blob:first');
    expect(page().querySelector('img')).toBeNull();
    expect(page().querySelector('form')).toBeNull();

    detailResponses.get(nextId)!.next({ id: nextId, name: 'Second', template: '<Grid />' });
    detailResponses.get(nextId)!.complete();
    await fixture.whenStable();
    expect(page().querySelector('img')).toBeNull();
    expect(renderPreview).toHaveBeenCalledOnce();
  });

  it('cancels a pending preview when the route changes to another template', async () => {
    await load();
    button(/preview/i).click();
    expect(previewResponse.observed).toBe(true);

    await changeRouteId(nextId);
    expect(previewResponse.observed).toBe(false);
    previewResponse.next(png);
    expect(createUrl).not.toHaveBeenCalled();
  });

  it('updates the template once with the trimmed name and exact markup while a save is pending', async () => {
    await load();
    await edit(nameField(), '  Updated invitation_v2  ');
    await edit(markupField(), '<Grid />\n  ');
    button(/save template/i).click();
    page()
      .querySelector('form')!
      .dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    await fixture.whenStable();

    expect(updateTemplate).toHaveBeenCalledExactlyOnceWith(id, {
      name: 'Updated invitation_v2',
      template: '<Grid />\n  ',
    });
    expect(createTemplate).not.toHaveBeenCalled();
    expect(button(/saving/i).disabled).toBe(true);
    expect(button(/cancel/i).disabled).toBe(true);
    expect(button(/delete template/i).disabled).toBe(true);
    expect(page().querySelector('[role="progressbar"]')).not.toBeNull();
  });

  it('keeps changes made during a save and cancels back to the saved version', async () => {
    await load();
    await edit(nameField(), '  Updated  ');
    button(/save template/i).click();
    await edit(markupField(), '<Grid />');
    updateResponse.next(undefined);
    updateResponse.complete();
    await fixture.whenStable();

    expect(nameField().value).toBe('Updated');
    expect(markupField().value).toBe('<Grid />');
    expect(button(/save template/i).disabled).toBe(false);
    button(/cancel/i).click();
    await fixture.whenStable();
    expect(nameField().value).toBe('Updated');
    expect(markupField().value).toBe(saved.template);
    expect(button(/save template/i).disabled).toBe(true);
  });

  it('keeps a failed update available for retry or cancellation', async () => {
    await load();
    await edit(nameField(), 'Changed');
    await edit(markupField(), '<Grid />\n');
    button(/save template/i).click();
    updateResponse.error(new HttpErrorResponse({ status: 503, error: 'private backend details' }));
    await fixture.whenStable();

    expect(nameField().value).toBe('Changed');
    expect(markupField().value).toBe('<Grid />\n');
    expect(document.querySelector('app-snackbar')?.textContent).toContain(
      'Save failed. Your changes are still here.',
    );
    expect(document.body.textContent).not.toContain('private backend details');
    expect(button(/save template/i).disabled).toBe(false);
    expect(updateTemplate).toHaveBeenCalledOnce();

    button(/cancel/i).click();
    await fixture.whenStable();
    expect(nameField().value).toBe(saved.name);
    expect(markupField().value).toBe(saved.template);
    expect(button(/save template/i).disabled).toBe(true);
  });

  it('cancels the pending update on route change and saves the newly selected template', async () => {
    await load();
    await edit(nameField(), 'Updated first');
    button(/save template/i).click();
    expect(updateTemplate).toHaveBeenCalledExactlyOnceWith(id, {
      name: 'Updated first',
      template: saved.template,
    });
    expect(updateResponse.observed).toBe(true);

    await changeRouteId(nextId);
    expect(updateResponse.observed).toBe(false);
    expect(page().querySelector('form')).toBeNull();
    updateResponse.next(undefined);

    detailResponses.get(nextId)!.next({ id: nextId, name: 'Second', template: '<Grid />' });
    detailResponses.get(nextId)!.complete();
    await fixture.whenStable();
    await edit(nameField(), 'Updated second');
    button(/save template/i).click();
    expect(updateTemplate).toHaveBeenCalledTimes(2);
    expect(updateTemplate).toHaveBeenLastCalledWith(nextId, {
      name: 'Updated second',
      template: '<Grid />',
    });
    expect(updateResponses[1]?.observed).toBe(true);
    expect(createTemplate).not.toHaveBeenCalled();
  });

  it('keeps the template open when the user cancels deletion', async () => {
    await load();
    button(/delete template/i).click();
    await fixture.whenStable();
    const dialog = document.querySelector('[role="dialog"]')!;
    Array.from(dialog.querySelectorAll('button'))
      .find((action) => action.textContent?.trim() === 'Cancel')!
      .click();
    await vi.waitFor(() => expect(document.querySelector('[role="dialog"]')).toBeNull());
    expect(deleteTemplate).not.toHaveBeenCalled();
    expect(button(/delete template/i).disabled).toBe(false);
    expect(nameField().value).toBe(saved.name);
  });

  it('reports a failed deletion and keeps the editor available for retry', async () => {
    await load();
    const deletion = new Subject<void>();
    deleteTemplate.mockReturnValueOnce(deletion);
    const confirm = vi
      .spyOn(TestBed.inject(DialogService), 'open')
      .mockReturnValueOnce(of('delete'));
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    button(/delete template/i).click();
    await fixture.whenStable();
    expect(button(/delete template/i).disabled).toBe(true);
    deletion.error(new HttpErrorResponse({ status: 404 }));
    await fixture.whenStable();
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Delete failed.');
    expect(button(/delete template/i).disabled).toBe(false);
    confirm.mockReturnValueOnce(of('cancel'));
    button(/delete template/i).click();
    expect(confirm).toHaveBeenCalledTimes(2);
    expect(deleteTemplate).toHaveBeenCalledOnce();
    expect(navigate).not.toHaveBeenCalled();
  });

  it('ignores a delete confirmation after the selected template changes', async () => {
    await load();
    const confirmation = new Subject<'delete'>();
    vi.spyOn(TestBed.inject(DialogService), 'open').mockReturnValue(confirmation);
    button(/delete template/i).click();
    expect(confirmation.observed).toBe(true);

    await changeRouteId(nextId);
    confirmation.next('delete');
    confirmation.complete();

    expect(deleteTemplate).not.toHaveBeenCalled();
  });

  it.each(['success', 'failure'])(
    'ignores a late delete %s after switching templates',
    async (outcome) => {
      await load();
      const deletion = new Subject<void>();
      const secondDeletion = new Subject<void>();
      deleteTemplate.mockReturnValueOnce(deletion).mockReturnValueOnce(secondDeletion);
      vi.spyOn(TestBed.inject(DialogService), 'open').mockReturnValue(of('delete'));
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
      button(/delete template/i).click();
      expect(deleteTemplate).toHaveBeenCalledExactlyOnceWith(id);

      await changeRouteId(nextId);
      detailResponses.get(nextId)!.next({ ...saved, id: nextId, name: 'Second' });
      await fixture.whenStable();
      expect(page().textContent).not.toContain('Deleting...');
      expect(button(/delete template/i).disabled).toBe(false);
      await edit(nameField(), 'Updated second');
      expect(button(/save template/i).disabled).toBe(false);

      button(/delete template/i).click();
      await fixture.whenStable();
      expect(deleteTemplate).toHaveBeenLastCalledWith(nextId);
      expect(button(/delete template/i).disabled).toBe(true);

      if (outcome === 'success') {
        deletion.next();
        deletion.complete();
      } else {
        deletion.error(new Error('Delete failed'));
      }
      await fixture.whenStable();

      expect(navigate).not.toHaveBeenCalled();
      expect(document.querySelector('app-snackbar')).toBeNull();
      expect(button(/delete template/i).disabled).toBe(true);
      expect(button(/save template/i).disabled).toBe(true);

      secondDeletion.error(new Error('Delete failed'));
      await fixture.whenStable();
      expect(button(/delete template/i).disabled).toBe(false);
      expect(button(/save template/i).disabled).toBe(false);
    },
  );

  it('cancels a pending detail read on destruction', () => {
    expect(detailResponse.observed).toBe(true);
    fixture.destroy();
    expect(detailResponse.observed).toBe(false);
  });
});
