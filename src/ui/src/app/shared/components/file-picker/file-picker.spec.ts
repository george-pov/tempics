import { TestBed } from '@angular/core/testing';
import { FilePicker } from './file-picker';

describe('FilePicker', () => {
  function setup() {
    const fixture = TestBed.createComponent(FilePicker);
    fixture.detectChanges();
    const host: HTMLElement = fixture.nativeElement;
    const input = host.querySelector<HTMLInputElement>('input[type="file"]')!;
    const button = host.querySelector('button')!;
    const status = host.querySelector('[role="status"]')!;
    return { fixture, host, input, button, status };
  }

  it('opens the single-file input from the Choose file button', () => {
    const { input, button } = setup();
    const openPicker = vi.spyOn(input, 'click').mockImplementation(() => {});
    expect(button.textContent?.trim()).toBe('Choose file');
    expect(input.multiple).toBe(false);
    button.click();
    expect(openPicker).toHaveBeenCalledOnce();
  });

  it('keeps optional help separate from the file chooser', async () => {
    const { fixture, host, input } = setup();
    expect(host.querySelectorAll('button')).toHaveLength(1);
    fixture.componentRef.setInput('label', 'Logo');
    fixture.componentRef.setInput('tooltip', 'Choose an image.');
    await fixture.whenStable();

    const openPicker = vi.fn();
    input.addEventListener('click', openPicker);
    const help = host.querySelector<HTMLButtonElement>('button[aria-label="Logo help"]')!;
    help.click();
    expect(openPicker).not.toHaveBeenCalled();
    expect(input.labels?.[0]?.textContent?.trim()).toBe('Logo');
    expect(document.getElementById(help.getAttribute('aria-describedby')!)?.textContent).toBe(
      'Choose an image.',
    );
  });

  it('emits the selected file and announces its name', () => {
    const { fixture, input, status } = setup();
    const selected = vi.fn();
    fixture.componentInstance.file.subscribe(selected);
    expect(status.textContent).toBe('No file chosen');

    const file = new File(['example'], 'example.txt');
    Object.defineProperty(input, 'files', { value: [file] });
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    expect(selected).toHaveBeenCalledExactlyOnceWith(file);
    expect(status.textContent).toBe(file.name);
  });

  it('disables both the button and the input', () => {
    const { fixture, input, button } = setup();
    fixture.componentRef.setInput('disabled', true);
    fixture.detectChanges();
    expect(button.disabled).toBe(true);
    expect(input.disabled).toBe(true);
  });
});
