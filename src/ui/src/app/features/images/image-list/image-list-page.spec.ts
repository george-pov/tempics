import { formatDate } from '@angular/common';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { ImageApi } from '@app/shared/api/images/image-api';
import type { ImageListResponse } from '@app/shared/api/images/models/image-list-response';
import { ImageListPage } from './image-list-page';

describe('ImageListPage', () => {
  let fixture: ComponentFixture<ImageListPage>;
  let response: Subject<ImageListResponse>;
  let page: HTMLElement;

  beforeEach(() => {
    response = new Subject<ImageListResponse>();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: ImageApi, useValue: { getImages: () => response } },
      ],
    });
    fixture = TestBed.createComponent(ImageListPage);
    page = fixture.nativeElement;
    fixture.detectChanges();
  });

  it('shows progress until a successful empty response', async () => {
    expect(page.querySelector('[role="progressbar"]')).not.toBeNull();
    response.next({ items: [] });
    await fixture.whenStable();
    expect(page.querySelector('[role="progressbar"]')).toBeNull();
    expect(page.querySelector('[role="status"]')?.textContent).toContain(
      'You have no generated images yet.',
    );
  });

  it('shows the preview link, creation time and template name from the image summary', async () => {
    const createdUtc = '2026-12-04T20:00:00Z';
    response.next({
      items: [{ id: 'first', filename: 'Card.png', createdUtc, templateName: 'Greeting card' }],
    });
    await fixture.whenStable();

    const table = page.querySelector('table[aria-label="Images"]')!;
    expect(Array.from(table.querySelectorAll('th'), (cell) => cell.textContent.trim())).toEqual([
      'Filename',
      'Created On',
      'Template Name',
    ]);
    const link = table.querySelector('a');
    expect(link?.textContent).toBe('Card.png');
    expect(link?.getAttribute('href')).toBe('/images/preview?id=first');
    const time = table.querySelector('time');
    expect(time?.dateTime).toBe(createdUtc);
    expect(time?.textContent).toBe(formatDate(createdUtc, 'medium', 'en-US'));
    expect(table.querySelector('td:last-child')?.textContent.trim()).toBe('Greeting card');
  });

  it('sorts each image column by its value and keeps the preview links with their images', async () => {
    response.next({
      items: [
        {
          id: 'one',
          filename: 'Card 10.png',
          createdUtc: '2026-01-01T01:00:00+02:00',
          templateName: 'Beta',
        },
        {
          id: 'two',
          filename: 'Card 2.png',
          createdUtc: '2026-01-01T00:00:00Z',
          templateName: 'Gamma',
        },
        {
          id: 'three',
          filename: 'Poster.png',
          createdUtc: '2026-01-02T00:00:00Z',
          templateName: 'Alpha',
        },
      ],
    });
    await fixture.whenStable();

    async function sortBy(header: string) {
      const buttons = page.querySelectorAll<HTMLElement>('th [role="button"]');
      Array.from(buttons)
        .find((button) => button.textContent.trim() === header)!
        .click();
      await fixture.whenStable();
      return page.querySelector('td a')?.getAttribute('href');
    }

    expect(await sortBy('Filename')).toBe('/images/preview?id=two');
    expect(await sortBy('Created On')).toBe('/images/preview?id=one');
    expect(await sortBy('Template Name')).toBe('/images/preview?id=three');
  });

  it('reports a failed request without showing an empty list message', async () => {
    response.error(new Error('Image list failed'));
    await fixture.whenStable();
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Could not load data.');
    expect(page.querySelector('[role="status"]')).toBeNull();
  });
});
