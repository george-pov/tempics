import { ChangeDetectionStrategy, Component, DestroyRef, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import {
  catchError,
  distinctUntilChanged,
  map,
  of,
  startWith,
  switchMap,
  type Observable,
} from 'rxjs';
import { AssetApi } from '@app/shared/api/assets/asset-api';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { ActionState } from '@app/shared/models/action-state';

type AssetViewerState =
  | { readonly state: ActionState.Loading | ActionState.Error }
  | { readonly state: ActionState.Ready; readonly key: string; readonly url: string };

@Component({
  selector: 'app-asset-viewer-page',
  imports: [ProgressBar],
  templateUrl: './asset-viewer-page.html',
  styleUrl: './asset-viewer-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssetViewerPage {
  private readonly api = inject(AssetApi);
  private readonly snackbar = inject(SnackbarService);
  private objectUrl: string | undefined;

  protected readonly states = ActionState;
  protected readonly assetViewer = toSignal(
    inject(ActivatedRoute).queryParamMap.pipe(
      map((params) => params.get('key')?.trim()),
      distinctUntilChanged(),
      switchMap((key) => this.loadAsset(key)),
    ),
    { initialValue: { state: ActionState.Loading as const } },
  );

  constructor() {
    inject(DestroyRef).onDestroy(() => this.revokeAssetUrl());
  }

  private loadAsset(key: string | undefined): Observable<AssetViewerState> {
    this.revokeAssetUrl();
    if (!key) return of(this.showLoadError());

    return this.api.getAssetContent(key).pipe(
      map((asset) => {
        this.objectUrl = URL.createObjectURL(asset.blob);
        return { state: ActionState.Ready as const, key: asset.key, url: this.objectUrl };
      }),
      catchError(() => of(this.showLoadError())),
      startWith({ state: ActionState.Loading as const }),
    );
  }

  private showLoadError() {
    this.snackbar.openError(COMMON_MESSAGES.loadError);
    return { state: ActionState.Error as const };
  }

  private revokeAssetUrl(): void {
    if (!this.objectUrl) return;
    URL.revokeObjectURL(this.objectUrl);
    this.objectUrl = undefined;
  }
}
