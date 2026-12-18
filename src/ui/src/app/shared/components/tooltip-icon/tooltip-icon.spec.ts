import { TestBed } from '@angular/core/testing';
import { TooltipIcon } from './tooltip-icon';

describe('TooltipIcon', () => {
  async function setup() {
    const fixture = TestBed.createComponent(TooltipIcon);
    fixture.componentRef.setInput('label', 'About image size');
    fixture.componentRef.setInput('text', 'Set the width and height in pixels.');
    await fixture.whenStable();
    const host: HTMLElement = fixture.nativeElement;
    return { fixture, button: host.querySelector('button')! };
  }

  it('gives the button a name and description without submitting its form', async () => {
    const { button } = await setup();
    expect(button.type).toBe('button');
    expect(button.getAttribute('aria-label')).toBe('About image size');
    const description = document.getElementById(button.getAttribute('aria-describedby')!);
    expect(description?.textContent).toBe('Set the width and height in pixels.');
  });

  it('shows the description on activation without requiring hover', async () => {
    const { fixture, button } = await setup();
    button.click();
    await fixture.whenStable();
    expect(document.querySelector('.app-tooltip')?.textContent).toBe(
      'Set the width and height in pixels.',
    );
  });
});
