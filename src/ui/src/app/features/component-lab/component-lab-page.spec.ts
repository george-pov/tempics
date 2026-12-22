import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ComponentLabPage } from './component-lab-page';

describe('ComponentLabPage', () => {
  const examples = ['Collapsible Panel', 'Data Table', 'File Picker', 'Select', 'Tooltip Icon'];

  it.each(examples)('marks only %s as current', (label) => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(ComponentLabPage);
    const page: HTMLElement = fixture.nativeElement;
    fixture.detectChanges();
    const nav = page.querySelector('nav[aria-label="Components"]')!;
    const current = () =>
      Array.from(nav.querySelectorAll('button[aria-current="true"]'), (button) =>
        button.textContent?.trim(),
      );
    expect(current()).toEqual(['Button']);
    expect(page.querySelector('h2')?.textContent).toBe('Button');
    const item = Array.from(nav.querySelectorAll('button')).find(
      (button) => button.textContent?.trim() === label,
    )!;
    item.click();
    fixture.detectChanges();
    expect(current()).toEqual([label]);
    expect(page.querySelector('h2')?.textContent).toBe(label);
  });
});
