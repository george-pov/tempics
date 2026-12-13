import { TestBed } from '@angular/core/testing';
import { IconButton } from './icon-button';

describe('IconButton', () => {
  it('renders a labeled native button and lets its click bubble to callers', async () => {
    const fixture = TestBed.createComponent(IconButton);
    fixture.componentRef.setInput('icon', 'edit');
    fixture.componentRef.setInput('label', 'Edit parameter');
    await fixture.whenStable();

    const host: HTMLElement = fixture.nativeElement;
    const button = host.querySelector('button')!;
    expect(button.type).toBe('button');
    expect(button.getAttribute('aria-label')).toBe('Edit parameter');
    expect(button.querySelector('app-icon')?.textContent?.trim()).toBe('edit');

    const click = vi.fn();
    host.addEventListener('click', click);
    button.click();
    expect(click).toHaveBeenCalledOnce();
  });
});
