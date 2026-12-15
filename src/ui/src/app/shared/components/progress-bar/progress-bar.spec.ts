import { TestBed } from '@angular/core/testing';
import { ProgressBar } from './progress-bar';

describe('ProgressBar', () => {
  it.each([
    { label: undefined, expected: 'Loading...' },
    { label: 'Saving...', expected: 'Saving...' },
  ])('announces "$expected" once for indeterminate progress', async ({ label, expected }) => {
    const fixture = TestBed.createComponent(ProgressBar);
    if (label !== undefined) fixture.componentRef.setInput('label', label);
    await fixture.whenStable();
    const root = fixture.nativeElement as HTMLElement;
    const bar = root.querySelector('[role="progressbar"]') as HTMLElement;
    expect(root.querySelectorAll('[role="status"]')).toHaveLength(1);
    expect(root.querySelector('[role="status"]')?.textContent).toBe(expected);
    expect(bar.getAttribute('aria-label')).toBe(expected);
    expect(bar.getAttribute('aria-valuenow')).toBeNull();
  });
});
