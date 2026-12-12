import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, Subject } from 'rxjs';
import { ImageRenderApi } from '@app/shared/api/image-render/image-render-api';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateSummary } from '@app/shared/api/templates/template-summary';
import { DEFAULT_TEMPLATE } from './default-template';
import { TemplateEditor } from './template-editor';

describe('TemplateEditor create mode', () => {
  let fixture: ComponentFixture<TemplateEditor>;
  let response: Subject<TemplateSummary>;
  let previewResponse: Subject<Blob>;
  let createTemplate: ReturnType<typeof vi.fn>;
  let getTemplate: ReturnType<typeof vi.fn>;
  let updateTemplate: ReturnType<typeof vi.fn>;
  let renderPreview: ReturnType<typeof vi.fn>;
  let createUrl: ReturnType<typeof vi.fn>;
  let revokeUrl: ReturnType<typeof vi.fn>;
  const png = new Blob(['preview'], { type: 'image/png' });
  const originalCreate = Object.getOwnPropertyDescriptor(URL, 'createObjectURL');
  const originalRevoke = Object.getOwnPropertyDescriptor(URL, 'revokeObjectURL');

  beforeEach(async () => {
    response = new Subject<TemplateSummary>();
    previewResponse = new Subject<Blob>();
    createTemplate = vi.fn(() => response.asObservable());
    getTemplate = vi.fn();
    updateTemplate = vi.fn();
    renderPreview = vi.fn(() => previewResponse.asObservable());
    createUrl = vi.fn().mockReturnValueOnce('blob:first').mockReturnValueOnce('blob:second');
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
          useValue: { paramMap: of(convertToParamMap({})) },
        },
        {
          provide: TemplateApi,
          useValue: {
            createTemplate,
            getTemplate,
            updateTemplate,
            getParameters: () => of({ items: [] }),
          },
        },
        { provide: ImageRenderApi, useValue: { renderPreview } },
      ],
    });
    fixture = TestBed.createComponent(TemplateEditor);
    await fixture.whenStable();
  });

  afterEach(() => {
    fixture.destroy();
    if (originalCreate) Object.defineProperty(URL, 'createObjectURL', originalCreate);
    else Reflect.deleteProperty(URL, 'createObjectURL');
    if (originalRevoke) Object.defineProperty(URL, 'revokeObjectURL', originalRevoke);
    else Reflect.deleteProperty(URL, 'revokeObjectURL');
  });

  function nameField(): HTMLInputElement {
    return fixture.nativeElement.querySelector('app-input input');
  }

  function templateField(): HTMLTextAreaElement {
    return fixture.nativeElement.querySelector('app-input textarea');
  }

  function button(label: RegExp): HTMLButtonElement {
    const match = Array.from(fixture.nativeElement.querySelectorAll('button')).find((entry) =>
      label.test((entry as HTMLButtonElement).textContent ?? ''),
    );
    if (!match) throw new Error(`Missing button ${label}`);
    return match as HTMLButtonElement;
  }

  async function edit(field: HTMLInputElement | HTMLTextAreaElement, value: string): Promise<void> {
    field.value = value;
    field.dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();
  }

  it('opens with the default draft', () => {
    expect(nameField().value).toBe('Event invitation');
    expect(templateField().value).toBe(DEFAULT_TEMPLATE.template);
    expect(fixture.nativeElement.textContent).not.toContain('Delete template');
    expect(getTemplate).not.toHaveBeenCalled();
    expect(updateTemplate).not.toHaveBeenCalled();
  });

  it('disables Cancel and Save for the unchanged draft', () => {
    expect(button(/cancel/i).disabled).toBe(true);
    expect(button(/save template/i).disabled).toBe(true);
  });

  it('leaves manual Preview available without requesting it automatically', () => {
    expect(button(/preview/i).disabled).toBe(false);
    expect(renderPreview).not.toHaveBeenCalled();
  });

  it('requests a preview for the exact current unsaved AXAML', async () => {
    const currentMarkup = `${DEFAULT_TEMPLATE.template}\n`;
    await edit(templateField(), currentMarkup);
    button(/preview/i).click();
    await fixture.whenStable();
    expect(renderPreview).toHaveBeenCalledExactlyOnceWith(currentMarkup);
  });

  it('displays a valid preview PNG as an accessible image', async () => {
    const preview = fixture.nativeElement.querySelector(
      '[aria-labelledby="preview-title"]',
    ) as HTMLElement;
    expect(preview.textContent).toContain('Use Preview to render the current markup.');

    button(/preview/i).click();
    await fixture.whenStable();
    expect(preview.textContent).toContain('Rendering your preview...');
    expect(preview.textContent).not.toContain('Use Preview to render the current markup.');

    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
    const image = preview.querySelector('img') as HTMLImageElement;
    expect(image.getAttribute('src')).toBe('blob:first');
    expect(image.alt).toMatch(/current template markup/i);
    expect(preview.querySelector('[role="status"]')?.textContent).toBe('Preview is ready.');
  });

  it('keeps Preview independent of the template name', async () => {
    await edit(nameField(), '  ');
    expect(button(/preview/i).disabled).toBe(false);
    expect(button(/save template/i).disabled).toBe(true);
  });

  it('disables Preview for blank markup', async () => {
    await edit(templateField(), ' \n ');
    expect(button(/preview/i).disabled).toBe(true);
    button(/preview/i).click();
    expect(renderPreview).not.toHaveBeenCalled();
  });

  it('honors the 2 KB encoded preview body cap', async () => {
    const maxAsciiLength = 2_048 - JSON.stringify({ template: '' }).length;
    await edit(templateField(), 'x'.repeat(maxAsciiLength));
    expect(button(/preview/i).disabled).toBe(false);

    await edit(templateField(), 'x'.repeat(maxAsciiLength + 1));
    expect(button(/preview/i).disabled).toBe(true);
    button(/preview/i).click();
    expect(renderPreview).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Preview request: max 2 KB');
  });

  it('counts UTF-8 bytes when limiting Preview', async () => {
    const maxAsciiLength = 2_048 - JSON.stringify({ template: '' }).length;
    await edit(templateField(), '\u00e9'.repeat(maxAsciiLength));
    expect(button(/preview/i).disabled).toBe(true);
  });

  it('keeps Save available for drafts above the Preview limit', async () => {
    await edit(templateField(), 'x'.repeat(2_048));
    expect(button(/preview/i).disabled).toBe(true);
    expect(button(/save template/i).disabled).toBe(false);
  });

  it('keeps the draft and valid Save state after a failed preview', async () => {
    await edit(templateField(), '<Unsupported />');
    button(/preview/i).click();
    previewResponse.error(new Error('private API problem details'));
    await fixture.whenStable();
    expect(templateField().value).toBe('<Unsupported />');
    expect(button(/save template/i).disabled).toBe(false);
    expect(document.querySelector('app-snackbar')?.textContent).toMatch(
      /could not preview.*try again/i,
    );
    expect(fixture.nativeElement.textContent).not.toContain('private API problem details');
  });

  it('rejects a non-PNG preview without creating an object URL', async () => {
    button(/preview/i).click();
    previewResponse.next(new Blob(['bad'], { type: 'application/problem+json' }));
    previewResponse.complete();
    await fixture.whenStable();
    expect(createUrl).not.toHaveBeenCalled();
    expect(document.querySelector('app-snackbar')?.textContent).toMatch(
      /could not preview.*try again/i,
    );
  });

  it('supersedes a pending request and accepts only its newest response', async () => {
    const first = previewResponse;
    button(/preview/i).click();
    previewResponse = new Subject<Blob>();
    button(/preview/i).click();
    first.next(png);
    expect(createUrl).not.toHaveBeenCalled();
    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelector('img')?.getAttribute('src')).toBe('blob:first');
  });

  it('revokes a completed preview when a newer Preview replaces it', async () => {
    button(/preview/i).click();
    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
    previewResponse = new Subject<Blob>();
    button(/preview/i).click();
    expect(revokeUrl).toHaveBeenCalledExactlyOnceWith('blob:first');
    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelector('img')?.getAttribute('src')).toBe('blob:second');
  });

  it('clears a stale preview when AXAML changes', async () => {
    button(/preview/i).click();
    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
    await edit(templateField(), '<Unsupported />');
    expect(fixture.nativeElement.querySelector('img')).toBeNull();
    expect(revokeUrl).toHaveBeenCalledExactlyOnceWith('blob:first');
  });

  it('clears a preview and resets the draft on Cancel', async () => {
    button(/preview/i).click();
    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
    await edit(nameField(), 'Changed');
    button(/cancel/i).click();
    await fixture.whenStable();
    expect(nameField().value).toBe(DEFAULT_TEMPLATE.name);
    expect(fixture.nativeElement.querySelector('img')).toBeNull();
    expect(revokeUrl).toHaveBeenCalledExactlyOnceWith('blob:first');
  });

  it('keeps Cancel disabled for Preview alone', async () => {
    button(/preview/i).click();
    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
    expect(button(/cancel/i).disabled).toBe(true);
  });

  it('cancels a pending preview when the draft is reset', async () => {
    await edit(nameField(), 'Changed');
    button(/preview/i).click();
    expect(previewResponse.observed).toBe(true);

    button(/cancel/i).click();
    expect(previewResponse.observed).toBe(false);
    previewResponse.next(png);
    await fixture.whenStable();

    expect(createUrl).not.toHaveBeenCalled();
    expect(button(/preview/i).textContent?.trim()).toBe('Preview');
  });

  it('revokes its preview URL on destruction', async () => {
    button(/preview/i).click();
    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
    fixture.destroy();
    expect(revokeUrl).toHaveBeenCalledExactlyOnceWith('blob:first');
  });

  it('ignores a pending preview after AXAML edit', async () => {
    const first = previewResponse;
    button(/preview/i).click();
    await edit(templateField(), `${DEFAULT_TEMPLATE.template}\n`);
    first.next(png);
    expect(createUrl).not.toHaveBeenCalled();
  });

  it('ignores a pending preview after destruction', () => {
    button(/preview/i).click();
    fixture.destroy();
    previewResponse.next(png);
    expect(createUrl).not.toHaveBeenCalled();
  });

  it('recognizes and reverts a literal name-only change', async () => {
    await edit(nameField(), 'Event invitation ');
    expect(button(/cancel/i).disabled).toBe(false);
    expect(button(/save template/i).disabled).toBe(false);
    await edit(nameField(), DEFAULT_TEMPLATE.name);
    expect(button(/cancel/i).disabled).toBe(true);
    expect(button(/save template/i).disabled).toBe(true);
  });

  it('recognizes and reverts an AXAML-only change', async () => {
    await edit(templateField(), `${DEFAULT_TEMPLATE.template}\n`);
    expect(button(/cancel/i).disabled).toBe(false);
    expect(button(/save template/i).disabled).toBe(false);
    await edit(templateField(), DEFAULT_TEMPLATE.template);
    expect(button(/cancel/i).disabled).toBe(true);
    expect(button(/save template/i).disabled).toBe(true);
  });

  it('shows a required-name error', async () => {
    await edit(nameField(), '   ');
    expect(button(/save template/i).disabled).toBe(true);
    expect(nameField().getAttribute('aria-invalid')).toBe('true');
    expect(nameField().getAttribute('aria-describedby')).toContain('description');
    expect(fixture.nativeElement.textContent).toContain('Enter a template name.');
  });

  it('enforces the 100-character trimmed name limit', async () => {
    await edit(nameField(), ` ${'x'.repeat(101)} `);
    expect(button(/save template/i).disabled).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Max 100 characters.');
    await edit(nameField(), ` ${'x'.repeat(100)} `);
    expect(button(/save template/i).disabled).toBe(false);
  });

  it('shows a name error and disables Save for unsupported characters', async () => {
    await edit(nameField(), 'Event invitation!');
    expect(button(/save template/i).disabled).toBe(true);
    expect(nameField().getAttribute('aria-invalid')).toBe('true');
    expect(fixture.nativeElement.textContent).toContain(
      'Use only A-Z, a-z, 0-9, spaces, hyphens, and underscores.',
    );
  });

  it('shows a required-markup error', async () => {
    await edit(templateField(), '\n  ');
    expect(button(/save template/i).disabled).toBe(true);
    expect(templateField().getAttribute('aria-invalid')).toBe('true');
    expect(fixture.nativeElement.textContent).toContain('Enter template markup.');
  });

  it('keeps Cancel available when a changed field is invalid', async () => {
    await edit(nameField(), '   ');
    expect(button(/cancel/i).disabled).toBe(false);
  });

  it('enforces the 16,384-character AXAML limit', async () => {
    await edit(templateField(), 'x'.repeat(16_385));
    expect(button(/save template/i).disabled).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Max 16,384 characters.');
    await edit(templateField(), 'x'.repeat(16_384));
    expect(button(/save template/i).disabled).toBe(false);
  });

  it('resets both controls and their validation state on Cancel', async () => {
    await edit(nameField(), '  ');
    await edit(templateField(), '  ');
    button(/cancel/i).click();
    await fixture.whenStable();
    expect(nameField().value).toBe(DEFAULT_TEMPLATE.name);
    expect(templateField().value).toBe(DEFAULT_TEMPLATE.template);
    expect(document.querySelector('app-snackbar')).toBeNull();
    expect(button(/cancel/i).disabled).toBe(true);
    expect(button(/save template/i).disabled).toBe(true);
  });

  it('submits the trimmed name and exact AXAML once', async () => {
    const axaml = `${DEFAULT_TEMPLATE.template}\n  `;
    await edit(nameField(), '  Invitation_updated-v2  ');
    await edit(templateField(), axaml);
    button(/save template/i).click();
    fixture.nativeElement
      .querySelector('form')
      .dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    await fixture.whenStable();
    expect(createTemplate).toHaveBeenCalledExactlyOnceWith({
      name: 'Invitation_updated-v2',
      template: axaml,
    });
    expect(updateTemplate).not.toHaveBeenCalled();
  });

  it('keeps a newer name when the first save assigns an ID and resets to the saved name on Cancel', async () => {
    await edit(nameField(), 'Invitation');
    button(/save template/i).click();
    await edit(nameField(), 'Invitation revised');
    response.next({ id: 'created', name: 'Invitation' });
    response.complete();
    await fixture.whenStable();

    expect(nameField().value).toBe('Invitation revised');
    button(/cancel/i).click();
    await fixture.whenStable();
    expect(nameField().value).toBe('Invitation');
  });

  it('locks actions while a save is pending', async () => {
    await edit(nameField(), 'Changed');
    button(/save template/i).click();
    await fixture.whenStable();
    expect(button(/cancel/i).disabled).toBe(true);
    expect(button(/saving/i).disabled).toBe(true);
    expect(fixture.nativeElement.querySelector('[role="progressbar"]')).not.toBeNull();
  });

  it('retains the draft and gives a safe ambiguous-save warning on failure', async () => {
    await edit(nameField(), 'Changed');
    button(/save template/i).click();
    response.error(new Error('private backend details'));
    await fixture.whenStable();
    expect(nameField().value).toBe('Changed');
    expect(document.querySelector('app-snackbar')?.textContent).toMatch(
      /check templates before retrying/i,
    );
    expect(fixture.nativeElement.textContent).not.toContain('private backend details');
  });

  it('cancels the owned create subscription when leaving the page', async () => {
    await edit(nameField(), 'Changed');
    button(/save template/i).click();
    fixture.destroy();
    expect(response.observed).toBe(false);
  });
});
