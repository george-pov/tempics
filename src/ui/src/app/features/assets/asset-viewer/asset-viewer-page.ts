import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import {
  catchError,
  distinctUntilChanged,
  filter,
  finalize,
  map,
  of,
  startWith,
  switchMap,
  type Observable,
  type Subscription,
} from 'rxjs';
import { AssetApi } from '@app/shared/api/assets/asset-api';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { Button } from '@app/shared/components/button/button';
import { CopyableCode } from '@app/shared/components/copyable-code/copyable-code';
import { deleteDialogOptions } from '@app/shared/components/dialog/dialog-options';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { ActionState, type DeleteState } from '@app/shared/models/action-state';

type AssetViewerState =
  | { readonly state: ActionState.Loading | ActionState.Error }
  | { readonly state: ActionState.Ready; readonly key: string; readonly url: string };

@Component({
  selector: 'app-asset-viewer-page',
  imports: [Button, CopyableCode, ProgressBar],
  templateUrl: './asset-viewer-page.html',
  styleUrl: './asset-viewer-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssetViewerPage {
  private readonly api = inject(AssetApi);
  private readonly dialog = inject(DialogService);
  private readonly router = inject(Router);
  private readonly snackbar = inject(SnackbarService);
  private readonly actionState = signal<DeleteState | null>(null);
  private deleteSubscription?: Subscription;
  private objectUrl: string | undefined;

  protected readonly messages = COMMON_MESSAGES;
  protected readonly isDeleting = computed(() => this.actionState() === ActionState.Deleting);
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
    inject(DestroyRef).onDestroy(() => this.clearPreview());
  }

  private loadAsset(key: string | undefined): Observable<AssetViewerState> {
    this.clearPreview();
    if (!key) return of(this.showLoadError());

    return this.api.getAssetContent(key).pipe(
      map((asset) => {
        this.objectUrl = URL.createObjectURL(asset.blob);
        return { state: ActionState.Ready as const, key: asset.key, url: this.objectUrl };
      }),
      catchError((error: unknown) => of(this.showLoadError(error))),
      startWith({ state: ActionState.Loading as const }),
    );
  }

  private showLoadError(error?: unknown) {
    this.snackbar.openRequestError(error);
    return { state: ActionState.Error as const };
  }

  private clearPreview(): void {
    this.deleteSubscription?.unsubscribe();
    if (!this.objectUrl) return;
    URL.revokeObjectURL(this.objectUrl);
    this.objectUrl = undefined;
  }

  protected deleteAsset(): void {
    const current = this.assetViewer();
    if (current.state !== ActionState.Ready || this.actionState() !== null) return;

    this.deleteSubscription = this.deleteWithConfirmation(current.key).subscribe({
      next: () => this.onAssetDeleted(),
      error: this.snackbar.onRequestError(this.messages.deleteError),
    });
  }

  private deleteWithConfirmation(key: string): Observable<void> {
    return this.confirmDelete(key).pipe(
      filter((action) => action === 'delete'),
      switchMap(() => this.deleteConfirmedAsset(key)),
      finalize(() => this.actionState.set(null)),
    );
  }

  private confirmDelete(key: string) {
    this.actionState.set(ActionState.Confirming);
    return this.dialog.open(
      deleteDialogOptions(
        'Delete asset',
        `Delete "${key}"? Templates that use this asset will fail to render until you replace it or update the templates.`,
      ),
    );
  }

  private deleteConfirmedAsset(key: string): Observable<void> {
    this.actionState.set(ActionState.Deleting);
    return this.api.deleteAsset(key);
  }

  private onAssetDeleted(): void {
    this.snackbar.openInfo(this.messages.deleted);
    void this.router.navigateByUrl('/assets', { replaceUrl: true });
  }
}
