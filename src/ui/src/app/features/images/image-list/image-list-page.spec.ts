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

  it('reports a failed request without showing an empty list message', async () => {
    response.error(new Error('Image list failed'));
    await fixture.whenStable();
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Could not load data.');
    expect(page.querySelector('[role="status"]')).toBeNull();
  });
});
