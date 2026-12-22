import { TestBed } from '@angular/core/testing';
import { MarkupGuide } from './markup-guide';

it('reveals parameter and asset examples when the guide is opened', async () => {
  const fixture = TestBed.createComponent(MarkupGuide);
  await fixture.whenStable();

  const root: HTMLElement = fixture.nativeElement;
  const guide = root.querySelector('details')!;
  const summary = guide.querySelector('summary')!;

  expect(summary.textContent).toBe('Using parameters and assets');
  expect(guide.open).toBe(false);

  summary.click();

  expect(guide.open).toBe(true);
  expect(Array.from(guide.querySelectorAll('code'), (code) => code.textContent)).toEqual([
    '<TextBlock Text="Hello, [[Guest]]!" />',
    '<Image Source="{DynamicResource Parameter_Photo}" />',
    '<Image Source="{DynamicResource Asset_Logo}" />',
  ]);
});
