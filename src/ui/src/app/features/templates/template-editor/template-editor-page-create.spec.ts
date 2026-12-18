import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, Subject } from 'rxjs';
import { PreviewApi } from '@app/shared/api/preview/preview-api';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateSummary } from '@app/shared/api/templates/models/template-summary';
import { DEFAULT_TEMPLATE } from './default-template';
import { TemplateEditorPage } from './template-editor-page';

describe('TemplateEditorPage create mode', () => {
  let fixture: ComponentFixture<TemplateEditorPage>;
  let createResponse: Subject<TemplateSummary>;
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
    createResponse = new Subject<TemplateSummary>();
    previewResponse = new Subject<Blob>();
    createTemplate = vi.fn(() => createResponse.asObservable());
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

  function nameField(): HTMLInputElement {
    return fixture.nativeElement.querySelector('app-text-field input');
  }

  function markupField(): HTMLTextAreaElement {
    return fixture.nativeElement.querySelector('app-markup-editor textarea');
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

  async function completePreview(): Promise<void> {
    button(/preview/i).click();
    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
  }

  it('opens with the default draft', () => {
    expect(nameField().value).toBe(DEFAULT_TEMPLATE.name);
    expect(markupField().value).toBe(DEFAULT_TEMPLATE.template);
    const root = new DOMParser().parseFromString(
      markupField().value,
      'application/xml',
    ).documentElement;
    expect(root.getAttribute('Width')).toBe('1200');
    expect(root.getAttribute('Height')).toBe('630');
    expect(fixture.nativeElement.textContent).not.toContain('Delete template');
    expect(getTemplate).not.toHaveBeenCalled();
    expect(button(/cancel/i).disabled).toBe(true);
    expect(button(/save template/i).disabled).toBe(true);
    expect(button(/preview/i).disabled).toBe(false);
    expect(renderPreview).not.toHaveBeenCalled();
  });

  it('renders the exact unsaved AXAML as an accessible PNG preview', async () => {
    const currentMarkup = `${DEFAULT_TEMPLATE.template}\n`;
    await edit(markupField(), currentMarkup);
    const preview = fixture.nativeElement.querySelector(
      '[aria-labelledby="preview-title"]',
    ) as HTMLElement;

    button(/preview/i).click();
    await fixture.whenStable();
    expect(renderPreview).toHaveBeenCalledExactlyOnceWith(currentMarkup);
    expect(preview.querySelector('[role="progressbar"]')).not.toBeNull();

    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
    const image = preview.querySelector('img') as HTMLImageElement;
    expect(image.getAttribute('src')).toBe('blob:first');
    expect(image.alt).toMatch(/current template markup/i);
    expect(image.hasAttribute('width')).toBe(false);
    expect(image.hasAttribute('height')).toBe(false);
    expect(preview.querySelector('[role="status"]')?.textContent).toBe('Preview is ready.');
  });

  it('allows saving and previewing multibyte markup at the character limit', async () => {
    const markup = '\u00e9'.repeat(32_768);
    await edit(markupField(), markup);

    expect(fixture.nativeElement.textContent).toContain('Max 32,768 characters.');
    expect(button(/save template/i).disabled).toBe(false);
    button(/preview/i).click();
    expect(renderPreview).toHaveBeenCalledExactlyOnceWith(markup);
  });

  it('keeps the draft and valid Save state after a failed preview', async () => {
    await edit(markupField(), '<Unsupported />');
    button(/preview/i).click();
    previewResponse.error(new Error('private API problem details'));
    await fixture.whenStable();
    expect(markupField().value).toBe('<Unsupported />');
    expect(button(/save template/i).disabled).toBe(false);
    expect(document.querySelector('app-snackbar')?.textContent).toMatch(
      /could not preview.*try again/i,
    );
    expect(document.body.textContent).not.toContain('private API problem details');
  });

  it.each([
    ['non-PNG', new Blob(['bad'], { type: 'application/problem+json' })],
    ['empty PNG', new Blob([], { type: 'image/png' })],
  ] as const)('rejects %s preview output without creating an object URL', async (_, blob) => {
    button(/preview/i).click();
    previewResponse.next(blob);
    previewResponse.complete();
    await fixture.whenStable();
    expect(createUrl).not.toHaveBeenCalled();
    expect(fixture.nativeElement.querySelector('img')).toBeNull();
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
    await completePreview();
    previewResponse = new Subject<Blob>();
    button(/preview/i).click();
    expect(revokeUrl).toHaveBeenCalledExactlyOnceWith('blob:first');
    previewResponse.next(png);
    previewResponse.complete();
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelector('img')?.getAttribute('src')).toBe('blob:second');
  });

  it('clears a stale preview when AXAML changes', async () => {
    await completePreview();
    await edit(markupField(), '<Unsupported />');
    expect(fixture.nativeElement.querySelector('img')).toBeNull();
    expect(revokeUrl).toHaveBeenCalledExactlyOnceWith('blob:first');
  });

  it('clears a preview and resets the draft on Cancel', async () => {
    await completePreview();
    expect(button(/cancel/i).disabled).toBe(true);
    await edit(nameField(), 'Changed');
    button(/cancel/i).click();
    await fixture.whenStable();
    expect(nameField().value).toBe(DEFAULT_TEMPLATE.name);
    expect(fixture.nativeElement.querySelector('img')).toBeNull();
    expect(revokeUrl).toHaveBeenCalledExactlyOnceWith('blob:first');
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
    await completePreview();
    fixture.destroy();
    expect(revokeUrl).toHaveBeenCalledExactlyOnceWith('blob:first');
  });

  it('ignores a pending preview after AXAML edit', async () => {
    const first = previewResponse;
    button(/preview/i).click();
    await edit(markupField(), `${DEFAULT_TEMPLATE.template}\n`);
    first.next(png);
    expect(createUrl).not.toHaveBeenCalled();
  });

  it('ignores a pending preview after destruction', () => {
    button(/preview/i).click();
    expect(previewResponse.observed).toBe(true);
    fixture.destroy();
    expect(previewResponse.observed).toBe(false);
    previewResponse.next(png);
    expect(createUrl).not.toHaveBeenCalled();
  });

  it('recognizes and reverts a literal name-only change', async () => {
    await edit(nameField(), `${DEFAULT_TEMPLATE.name} `);
    expect(button(/cancel/i).disabled).toBe(false);
    expect(button(/save template/i).disabled).toBe(false);
    await edit(nameField(), DEFAULT_TEMPLATE.name);
    expect(button(/cancel/i).disabled).toBe(true);
    expect(button(/save template/i).disabled).toBe(true);
  });

  it('recognizes and reverts an AXAML-only change', async () => {
    await edit(markupField(), `${DEFAULT_TEMPLATE.template}\n`);
    expect(button(/cancel/i).disabled).toBe(false);
    expect(button(/save template/i).disabled).toBe(false);
    await edit(markupField(), DEFAULT_TEMPLATE.template);
    expect(button(/cancel/i).disabled).toBe(true);
    expect(button(/save template/i).disabled).toBe(true);
  });

  it('keeps naming rules in the tooltip and the character count visible', () => {
    const field: HTMLElement = fixture.nativeElement.querySelector('app-text-field');
    const help = field.querySelector('button[aria-label="Template name help"]')!;
    const rules = document.getElementById(help.getAttribute('aria-describedby')!)?.textContent;
    expect(rules).toContain('Start with a letter.');
    expect(rules).toContain('Max 64 characters.');
    expect(field.textContent).not.toContain('Start with a letter.');
    expect(field.textContent).toContain(`${DEFAULT_TEMPLATE.name.length} characters`);
  });

  it('requires a name to save but allows previewing and cancelling', async () => {
    await edit(nameField(), '   ');
    expect(button(/save template/i).disabled).toBe(true);
    expect(nameField().getAttribute('aria-invalid')).toBe('true');
    expect(button(/preview/i).disabled).toBe(false);
    expect(button(/cancel/i).disabled).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('This field is required.');
  });

  it('enforces the 64-character trimmed name limit', async () => {
    await edit(nameField(), ` ${'x'.repeat(65)} `);
    expect(button(/save template/i).disabled).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Max 64 characters.');
    await edit(nameField(), ` ${'x'.repeat(64)} `);
    expect(button(/save template/i).disabled).toBe(false);
  });

  it('shows a name error and disables Save for unsupported characters', async () => {
    await edit(nameField(), 'Event-invitation');
    expect(button(/save template/i).disabled).toBe(true);
    expect(nameField().getAttribute('aria-invalid')).toBe('true');
    expect(fixture.nativeElement.textContent).toContain(
      'Use only A-Z, a-z, 0-9, spaces, and underscores.',
    );
  });

  it('blocks saving and previewing blank markup', async () => {
    await edit(markupField(), '\n  ');
    expect(button(/save template/i).disabled).toBe(true);
    expect(button(/preview/i).disabled).toBe(true);
    expect(markupField().getAttribute('aria-invalid')).toBe('true');
    expect(fixture.nativeElement.textContent).toContain('Enter template markup.');
  });

  it('blocks saving and previewing markup over 32,768 characters', async () => {
    await edit(markupField(), 'x'.repeat(32_769));
    expect(button(/save template/i).disabled).toBe(true);
    expect(button(/preview/i).disabled).toBe(true);
    expect(markupField().getAttribute('aria-invalid')).toBe('true');
    expect(fixture.nativeElement.textContent).toContain('Max 32,768 characters.');
  });

  it('resets both controls and their validation state on Cancel', async () => {
    await edit(nameField(), '  ');
    await edit(markupField(), '  ');
    button(/cancel/i).click();
    await fixture.whenStable();
    expect(nameField().value).toBe(DEFAULT_TEMPLATE.name);
    expect(markupField().value).toBe(DEFAULT_TEMPLATE.template);
    expect(fixture.nativeElement.querySelector('[aria-invalid="true"]')).toBeNull();
    expect(button(/cancel/i).disabled).toBe(true);
    expect(button(/save template/i).disabled).toBe(true);
  });

  it('submits the trimmed name and exact AXAML once', async () => {
    const markup = `${DEFAULT_TEMPLATE.template}\n  `;
    await edit(nameField(), '  Invitation updated_v2  ');
    await edit(markupField(), markup);
    button(/save template/i).click();
    fixture.nativeElement
      .querySelector('form')
      .dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    await fixture.whenStable();
    expect(createTemplate).toHaveBeenCalledExactlyOnceWith({
      name: 'Invitation updated_v2',
      template: markup,
    });
    expect(updateTemplate).not.toHaveBeenCalled();
  });

  it('keeps edits during the first save and restores the saved draft on Cancel', async () => {
    await edit(nameField(), '  Invitation  ');
    await edit(markupField(), '<Border />');
    button(/save template/i).click();
    await edit(nameField(), 'Invitation revised');
    await edit(markupField(), '<Grid />');
    createResponse.next({ id: 'created', name: 'Invitation' });
    createResponse.complete();
    await fixture.whenStable();

    expect(nameField().value).toBe('Invitation revised');
    expect(markupField().value).toBe('<Grid />');
    expect(button(/save template/i).disabled).toBe(false);
    button(/cancel/i).click();
    await fixture.whenStable();
    expect(nameField().value).toBe('Invitation');
    expect(markupField().value).toBe('<Border />');
    expect(button(/save template/i).disabled).toBe(true);
  });

  it('retains the draft and gives a safe ambiguous-save warning on failure', async () => {
    await edit(nameField(), 'Changed');
    button(/save template/i).click();
    createResponse.error(new Error('private backend details'));
    await fixture.whenStable();
    expect(nameField().value).toBe('Changed');
    expect(document.querySelector('app-snackbar')?.textContent).toMatch(
      /check templates before retrying/i,
    );
    expect(document.body.textContent).not.toContain('private backend details');
  });

  it('cancels the owned create subscription when leaving the page', async () => {
    await edit(nameField(), 'Changed');
    button(/save template/i).click();
    expect(createResponse.observed).toBe(true);
    fixture.destroy();
    expect(createResponse.observed).toBe(false);
  });
});
