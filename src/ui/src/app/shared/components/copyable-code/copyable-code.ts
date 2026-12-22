import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { IconButton } from '@app/shared/components/icon-button/icon-button';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';

@Component({
  selector: 'app-copyable-code',
  imports: [IconButton],
  templateUrl: './copyable-code.html',
  styleUrl: './copyable-code.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CopyableCode {
  private readonly snackbar = inject(SnackbarService);
  readonly code = input.required<string>();

  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.code());
    } catch {
      this.snackbar.openError('Copy failed. Select the code and copy it manually.');
      return;
    }

    this.snackbar.openInfo('Copied');
  }
}
