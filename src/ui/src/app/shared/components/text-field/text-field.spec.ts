import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { TextField } from './text-field';

@Component({
  imports: [TextField],
  template: `<app-text-field
    [control]="control()"
    [label]="label()"
    [multiline]="multiline()"
    [hint]="hint()"
    [tooltip]="tooltip()"
    [error]="error()"
    [showCharacterCount]="showCount()"
    [maxLength]="maxLength()"
  />`,
})
class TextFieldHost {
  readonly control = signal(new FormControl('Initial', { nonNullable: true }));
  readonly label = signal('Template name');
  readonly multiline = signal(false);
  readonly hint = signal('Choose a clear name.');
  readonly tooltip = signal('');
  readonly error = signal('');
  readonly showCount = signal(false);
  readonly maxLength = signal<number | undefined>(64);
}

describe('TextField', () => {
  let fixture: ComponentFixture<TextFieldHost>;

  beforeEach(async () => {
    fixture = TestBed.createComponent(TextFieldHost);
    await fixture.whenStable();
  });

  function field(): HTMLInputElement | HTMLTextAreaElement {
    return fixture.nativeElement.querySelector('input, textarea');
  }

  function description(): HTMLElement | null {
    return fixture.nativeElement.querySelector('mat-hint:not(.count)');
  }

  it('associates its visible label and hint with the field', () => {
    const input = field() as HTMLInputElement;
    expect(fixture.nativeElement.querySelector(`label[for="${input.id}"]`)?.textContent).toContain(
      'Template name',
    );
    expect(input.getAttribute('aria-describedby')?.split(' ')).toContain(description()?.id);
    expect(description()?.textContent).toContain('Choose a clear name.');
  });

  it('offers optional help without replacing the hint or focusing the input', async () => {
    const host: HTMLElement = fixture.nativeElement;
    expect(host.querySelector('button')).toBeNull();

    fixture.componentInstance.tooltip.set('Start with a letter.');
    await fixture.whenStable();
    const help = host.querySelector<HTMLButtonElement>('button[aria-label="Template name help"]')!;
    help.focus();
    help.click();
    await fixture.whenStable();

    expect(document.activeElement).toBe(help);
    expect(description()?.textContent).toContain('Choose a clear name.');
    expect(document.getElementById(help.getAttribute('aria-describedby')!)?.textContent).toBe(
      'Start with a letter.',
    );
  });

  it('keeps its text field and form control in sync', async () => {
    const input = field() as HTMLInputElement;
    expect(input.value).toBe('Initial');
    input.value = 'Typed name';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    expect(fixture.componentInstance.control().value).toBe('Typed name');

    fixture.componentInstance.control().setValue('Programmatic name');
    await fixture.whenStable();
    expect(input.value).toBe('Programmatic name');
  });

  it('edits multiline markup as plain text in both directions', async () => {
    fixture.componentInstance.multiline.set(true);
    await fixture.whenStable();
    const textarea = field() as HTMLTextAreaElement;
    expect(textarea.tagName).toBe('TEXTAREA');
    const markup = '<Grid><TextBlock Text="Hello" /></Grid>';
    textarea.value = markup;
    textarea.dispatchEvent(new Event('input', { bubbles: true }));
    expect(fixture.componentInstance.control().value).toBe(markup);
    expect(fixture.nativeElement.querySelector('grid, textblock')).toBeNull();

    fixture.componentInstance.control().setValue('<Canvas />');
    await fixture.whenStable();
    expect(textarea.value).toBe('<Canvas />');
  });

  it('rebinds when the caller replaces the control', async () => {
    const oldControl = fixture.componentInstance.control();
    const replacement = new FormControl('Replacement', { nonNullable: true });
    fixture.componentInstance.control.set(replacement);
    await fixture.whenStable();
    expect(field().value).toBe('Replacement');
    replacement.setValue('Enabled');
    await fixture.whenStable();
    expect(field().value).toBe('Enabled');
    oldControl.setValue('Obsolete');
    await fixture.whenStable();
    expect(field().value).toBe('Enabled');
  });

  it('follows the current control disabled state', async () => {
    const control = fixture.componentInstance.control();
    control.disable();
    await fixture.whenStable();
    expect(field().disabled).toBe(true);
    control.enable();
    await fixture.whenStable();
    expect(field().disabled).toBe(false);
  });

  it('replaces the hint with an accessible error until the error clears', async () => {
    expect(fixture.componentInstance.control().valid).toBe(true);
    fixture.componentInstance.error.set('The name is already in use.');
    await fixture.whenStable();
    const alert = fixture.nativeElement.querySelector('[role="alert"]') as HTMLElement;
    expect(alert.textContent).toContain('The name is already in use.');
    expect(alert.textContent).not.toContain('Choose a clear name.');
    expect(field().getAttribute('aria-describedby')?.split(' ')).toContain(alert.id);
    expect(field().getAttribute('aria-invalid')).toBe('true');

    fixture.componentInstance.error.set('');
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelector('[role="alert"]')).toBeNull();
    expect(description()?.textContent).toContain('Choose a clear name.');
  });

  it('hides the count when disabled even with a maximum', () => {
    expect(fixture.nativeElement.querySelector('mat-hint.count')).toBeNull();
  });

  it('throws when counting is enabled without a maximum', () => {
    fixture.componentInstance.maxLength.set(undefined);
    fixture.componentInstance.showCount.set(true);
    expect(() => fixture.detectChanges()).toThrowError(
      'TextField requires maxLength when showCharacterCount is true.',
    );
  });

  it('updates the count for typing, setValue, and control replacement', async () => {
    fixture.componentInstance.showCount.set(true);
    await fixture.whenStable();
    const count = () => fixture.nativeElement.querySelector('mat-hint.count')?.textContent?.trim();
    expect(count()).toBe('7 / 64');

    field().value = 'A longer name';
    field().dispatchEvent(new Event('input', { bubbles: true }));
    await fixture.whenStable();
    expect(count()).toBe('13 / 64');

    fixture.componentInstance.control().setValue('Two');
    await fixture.whenStable();
    expect(count()).toBe('3 / 64');

    const oldControl = fixture.componentInstance.control();
    fixture.componentInstance.control.set(new FormControl('New value', { nonNullable: true }));
    await fixture.whenStable();
    expect(count()).toBe('9 / 64');
    oldControl.setValue('This must not appear');
    await fixture.whenStable();
    expect(count()).toBe('9 / 64');
  });
});
