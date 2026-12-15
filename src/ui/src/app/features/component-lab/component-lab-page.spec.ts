import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ComponentLabPage } from './component-lab-page';

describe('ComponentLabPage', () => {
  it('marks only the displayed example as current when selection changes', () => {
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
      (button) => button.textContent?.trim() === 'Data Table',
    )!;
    item.click();
    fixture.detectChanges();
    expect(current()).toEqual(['Data Table']);
    expect(page.querySelector('h2')?.textContent).toBe('Data Table');
  });
});
