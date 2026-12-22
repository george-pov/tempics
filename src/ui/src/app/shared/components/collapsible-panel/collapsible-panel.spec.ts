import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { CollapsiblePanel } from './collapsible-panel';

@Component({
  imports: [CollapsiblePanel],
  template: `
    <app-collapsible-panel label="Notes">
      <input aria-label="Note" />
    </app-collapsible-panel>
  `,
})
class PanelExample {}

describe('CollapsiblePanel', () => {
  async function renderPanel() {
    const fixture = TestBed.createComponent(PanelExample);
    await fixture.whenStable();
    const host: HTMLElement = fixture.nativeElement;
    return { fixture, host, toggle: host.querySelector('button')! };
  }

  it('starts expanded and updates the toggle label and state on each click', async () => {
    const { fixture, toggle } = await renderPanel();
    expect(toggle.type).toBe('button');
    expect(toggle.getAttribute('aria-label')).toBe('Collapse Notes');
    expect(toggle.getAttribute('aria-expanded')).toBe('true');

    toggle.click();
    await fixture.whenStable();
    expect(toggle.getAttribute('aria-label')).toBe('Expand Notes');
    expect(toggle.getAttribute('aria-expanded')).toBe('false');

    toggle.click();
    await fixture.whenStable();
    expect(toggle.getAttribute('aria-label')).toBe('Collapse Notes');
    expect(toggle.getAttribute('aria-expanded')).toBe('true');
  });

  it('hides projected content and preserves edits when reopened', async () => {
    const { fixture, host, toggle } = await renderPanel();
    const note = host.querySelector('input')!;
    note.value = 'Draft';

    toggle.click();
    await fixture.whenStable();
    expect(note.closest('[hidden]')).not.toBeNull();

    toggle.click();
    await fixture.whenStable();
    expect(note.closest('[hidden]')).toBeNull();
    expect(host.querySelector('input')?.value).toBe('Draft');
  });
});
