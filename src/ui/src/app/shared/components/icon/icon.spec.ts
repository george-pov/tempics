import { TestBed } from '@angular/core/testing';
import { Icon } from './icon';

describe('Icon', () => {
  it('renders the requested icon as decoration outside the tab order', async () => {
    const fixture = TestBed.createComponent(Icon);
    fixture.componentRef.setInput('name', 'add');
    await fixture.whenStable();
    const host: HTMLElement = fixture.nativeElement;
    expect(host.textContent?.trim()).toBe('add');
    expect(host.getAttribute('aria-hidden')).toBe('true');
    expect(host.tabIndex).toBe(-1);
    expect(host.querySelector<HTMLElement>('mat-icon')?.tabIndex).toBe(-1);
  });
});
