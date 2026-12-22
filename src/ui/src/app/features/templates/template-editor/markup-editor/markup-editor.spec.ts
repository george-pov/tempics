import { TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { MarkupEditor } from './markup-editor';

async function setup(markup: string) {
  const fixture = TestBed.createComponent(MarkupEditor);
  const control = new FormControl(markup, { nonNullable: true });
  fixture.componentRef.setInput('control', control);
  fixture.componentRef.setInput('hint', 'Template hint');
  fixture.componentRef.setInput('error', '');
  await fixture.whenStable();

  const root: HTMLElement = fixture.nativeElement;
  const textarea = root.querySelector('textarea')!;

  function edit(value: string): void {
    textarea.value = value;
    textarea.dispatchEvent(new Event('input', { bubbles: true }));
  }

  function history(inputType: 'historyUndo' | 'historyRedo'): void {
    textarea.dispatchEvent(new InputEvent('beforeinput', { inputType, cancelable: true }));
  }

  return { fixture, root, textarea, control, edit, history };
}

it('keeps markup help separate from the editor label and validation hint', async () => {
  const { root, textarea } = await setup('<Canvas />');
  expect(root.querySelector('label')?.control).toBe(textarea);
  expect(root.querySelector('label')?.textContent).toBe('Template markup (AXAML)');
  expect(root.querySelector('button[aria-label="About template markup"]')).not.toBeNull();
  expect(textarea.getAttribute('aria-describedby')).toBe('markup-hint');
});

it('links to the Avalonia XAML reference in a new tab', async () => {
  const { root } = await setup('<Canvas />');
  const link = root.querySelector('a')!;

  expect(link.textContent).toContain('AXAML documentation');
  expect(link.href).toBe('https://docs.avaloniaui.net/docs/xaml/');
  expect(link.target).toBe('_blank');
});

it('keeps the draft unchanged when opening the markup guide', async () => {
  const { root, control } = await setup('<Canvas />');

  root.querySelector('summary')!.click();

  expect(control.value).toBe('<Canvas />');
  expect(control.pristine).toBe(true);
});

it('highlights XML while keeping the edited AXAML as plain text', async () => {
  const { fixture, root, textarea, control, edit } = await setup('<Canvas />');
  expect(root.querySelector('.token.tag')?.textContent).toContain('Canvas');

  const markup = '<TextBlock Text="[[Name]] &amp; friends" />';
  edit(markup);
  await fixture.whenStable();

  expect(root.querySelector('.token.tag')?.textContent).toContain('TextBlock');
  expect(root.querySelector('.token.attr-name')?.textContent).toBe('Text');
  expect(root.textContent).toContain(`${markup.length} characters`);
  expect(control.value).toBe(markup);
});

it('keeps the form in sync with undo and redo and clears history on reset', async () => {
  const original = '<Grid>\r\n</Grid>';
  const { control, textarea, edit, history } = await setup(original);

  edit('<Canvas />');
  history('historyUndo');
  expect(control.value).toBe(textarea.value);
  expect(textarea.value).toBe('<Grid>\n</Grid>');
  history('historyRedo');
  expect(control.value).toBe('<Canvas />');

  control.reset();
  history('historyUndo');
  expect(control.value).toBe(original);
  expect(control.pristine).toBe(true);
});

it('clears undo and redo when a reset keeps the same markup', async () => {
  const { control, edit, history } = await setup('<Grid />');
  edit('<Canvas />');
  edit('<Border />');
  history('historyUndo');
  expect(control.value).toBe('<Canvas />');

  control.reset('<Canvas />');
  history('historyUndo');
  expect(control.value).toBe('<Canvas />');
  history('historyRedo');
  expect(control.value).toBe('<Canvas />');
  expect(control.pristine).toBe(true);
});

it('leaves Enter to the input method during text composition', async () => {
  const { textarea } = await setup('<Grid />');
  textarea.focus();
  textarea.setSelectionRange(0, 0);
  const enter = new KeyboardEvent('keydown', { key: 'Enter', isComposing: true, cancelable: true });

  textarea.dispatchEvent(enter);

  expect(enter.defaultPrevented).toBe(false);
});
