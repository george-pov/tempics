import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import type { ParameterNameDialogData } from '@app/features/templates/models/parameter-name-dialog-data';
import { ParameterNameDialog } from './parameter-name-dialog';

describe('ParameterNameDialog', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: TemplateApi, useValue: {} }],
    });
  });

  function open(data: ParameterNameDialogData) {
    TestBed.inject(DialogService).openForm(ParameterNameDialog, data, 'app-text-field input');
    TestBed.tick();
    const dialog = document.querySelector<HTMLElement>('[role="dialog"]')!;
    const input = dialog.querySelector('input')!;
    const save = dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!;
    return { dialog, input, save };
  }

  it('keeps the type fixed when renaming an image parameter', () => {
    const { dialog } = open({
      title: 'Edit parameter',
      templateId: 'invitation',
      parameter: { id: 'photo-id', name: 'Photo', parameterType: 'image' },
    });
    expect(dialog.querySelector('[role="combobox"]')).toBeNull();
  });

  it('requires a change to the original name before saving', () => {
    const { input, save } = open({
      title: 'Edit parameter',
      templateId: 'invitation',
      parameter: { id: 'guest-id', name: 'Guest', parameterType: 'text' },
    });
    expect(input.value).toBe('Guest');
    input.value = ' Guest ';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    TestBed.tick();
    expect(input.getAttribute('aria-invalid')).not.toBe('true');
    expect(save.disabled).toBe(true);
  });

  it('shows the naming rules in the parameter name tooltip', () => {
    const { dialog } = open({ title: 'Add parameter', templateId: 'invitation' });
    const help = dialog.querySelector('button[aria-label="Parameter name help"]')!;
    const rules = document.getElementById(help.getAttribute('aria-describedby')!)?.textContent;
    expect(rules).toContain('Start with a letter.');
    expect(rules).toContain('Max 64 characters.');
    expect(dialog.textContent).not.toContain('Start with a letter.');
  });

  it('accepts a name at the advertised 64-character limit', () => {
    const { input, save } = open({ title: 'Add parameter', templateId: 'invitation' });
    input.value = 'A'.repeat(64);
    input.dispatchEvent(new Event('input', { bubbles: true }));
    TestBed.tick();
    expect(save.disabled).toBe(false);
  });

  it.each(['1Guest', 'Guest name', 'Guest-name', '   ', 'A'.repeat(65)])(
    'marks %j invalid and disables Save',
    (name) => {
      const { dialog, input, save } = open({ title: 'Add parameter', templateId: 'invitation' });
      input.value = name;
      input.dispatchEvent(new Event('input', { bubbles: true }));
      TestBed.tick();
      expect(save.disabled).toBe(true);
      expect(input.getAttribute('aria-invalid')).toBe('true');
      expect(dialog.querySelector('[role="alert"]')).not.toBeNull();
    },
  );
});
