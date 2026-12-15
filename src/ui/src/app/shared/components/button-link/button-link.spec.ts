import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ButtonLink } from './button-link';

@Component({ template: '' })
class DemoPage {}

@Component({
  imports: [ButtonLink],
  template: `<app-button-link route="/component-lab" icon="add"
    >Add template demo</app-button-link
  >`,
})
class ButtonLinkHost {}

describe('ButtonLink', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: 'component-lab', component: DemoPage }])],
    });
  });

  it('navigates through a labeled, focusable anchor', async () => {
    const fixture = TestBed.createComponent(ButtonLinkHost);
    await fixture.whenStable();
    const anchor = fixture.nativeElement.querySelector('a') as HTMLAnchorElement;
    expect(anchor.getAttribute('href')).toBe('/component-lab');
    expect(anchor.textContent).toContain('Add template demo');
    expect(anchor.querySelector('app-icon')?.getAttribute('aria-hidden')).toBe('true');
    anchor.focus();
    expect(document.activeElement).toBe(anchor);
    anchor.click();
    await fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/component-lab');
  });
});
