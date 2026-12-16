import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { AssetApi } from '@app/shared/api/assets/asset-api';
import type { AssetListResponse } from '@app/shared/api/assets/models/asset-list-response';
import { AssetListPage } from './asset-list-page';

describe('AssetListPage', () => {
  let fixture: ComponentFixture<AssetListPage>;
  let response: Subject<AssetListResponse>;
  let page: HTMLElement;

  beforeEach(() => {
    response = new Subject<AssetListResponse>();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AssetApi, useValue: { getAssets: () => response } },
      ],
    });
    fixture = TestBed.createComponent(AssetListPage);
    page = fixture.nativeElement;
    fixture.detectChanges();
  });

  it('shows progress until an empty list arrives', async () => {
    expect(page.querySelector('[role="progressbar"]')).not.toBeNull();
    response.next({ items: [] });
    await fixture.whenStable();

    expect(page.querySelector('[role="progressbar"]')).toBeNull();
    expect(page.querySelector('[role="status"]')?.textContent).toContain('No data available.');
  });

  it('reports a failed request without showing the empty list message', async () => {
    response.error(new Error('Asset list failed'));
    await fixture.whenStable();

    expect(document.querySelector('app-snackbar')?.textContent).toContain('Could not load data.');
    expect(page.querySelector('[role="status"]')).toBeNull();
  });
});
