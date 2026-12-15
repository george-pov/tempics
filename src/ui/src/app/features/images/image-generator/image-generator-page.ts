import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { rxResource, takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize, tap, type Subscription } from 'rxjs';
import { ImageApi } from '@app/shared/api/images/image-api';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateParameter } from '@app/shared/api/templates/models/template-parameter';
import { Button } from '@app/shared/components/button/button';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { ActionState } from '@app/shared/models/action-state';
import type { ParameterValuesState } from '@app/features/images/models/parameter-values-state';
import { ParameterValueFields } from './parameter-value-fields/parameter-value-fields';

@Component({
  selector: 'app-image-generator-page',
  imports: [Button, ParameterValueFields, ProgressBar, ReactiveFormsModule],
  templateUrl: './image-generator-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImageGeneratorPage {
  private readonly templateApi = inject(TemplateApi);
  private readonly imageApi = inject(ImageApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snackbar = inject(SnackbarService);
  private readonly router = inject(Router);
  private parameterSubscription: Subscription | undefined;

  protected readonly templateIdControl = new FormControl('', { nonNullable: true });
  private readonly parameterValues = new FormArray<FormControl<string>>([]);
  private readonly parameterFormStatus = toSignal(this.parameterValues.statusChanges, {
    initialValue: this.parameterValues.status,
  });
  protected readonly isGenerating = signal(false);
  protected readonly messages = COMMON_MESSAGES;
  protected readonly templates = rxResource({
    stream: () =>
      this.templateApi
        .getTemplates()
        .pipe(tap({ error: () => this.snackbar.openError(this.messages.loadError) })),
  });
  protected readonly parameterFields = signal<ParameterValuesState | null>(null);
  protected readonly canGenerate = computed(
    () =>
      this.parameterFields()?.state === ActionState.Ready &&
      this.parameterFormStatus() === 'VALID' &&
      !this.isGenerating(),
  );

  constructor() {
    this.templateIdControl.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((templateId) => this.loadParameters(templateId));
  }

  private loadParameters(templateId: string): void {
    this.parameterSubscription?.unsubscribe();
    this.parameterValues.clear();
    if (!templateId) {
      this.parameterFields.set(null);
      return;
    }

    this.parameterFields.set({ state: ActionState.Loading });
    this.parameterSubscription = this.templateApi
      .getParameters(templateId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ items }) => this.initializeParameterValues(items),
        error: () => this.parameterFields.set({ state: ActionState.Error }),
      });
  }

  private initializeParameterValues(items: readonly TemplateParameter[]): void {
    const rows = items.map(({ id, name }) => ({
      id,
      name,
      control: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, Validators.pattern(/\S/)],
      }),
    }));
    this.parameterValues.push(rows.map((row) => row.control));
    this.parameterFields.set({ state: ActionState.Ready, rows });
  }

  protected generateImage(): void {
    const templateId = this.templateIdControl.value;
    const fields = this.parameterFields();
    if (!templateId || fields?.state !== ActionState.Ready || !this.canGenerate()) return;

    const values = fields.rows.map(({ id, control }) => ({
      parameterId: id,
      value: control.value,
    }));
    this.isGenerating.set(true);
    this.imageApi
      .createImage({ templateId, values })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isGenerating.set(false)),
      )
      .subscribe({
        next: ({ id }) => {
          this.snackbar.openInfo(this.messages.generated);
          void this.router.navigate(['/images/preview'], { queryParams: { id } });
        },
        error: () =>
          this.snackbar.openError(
            'Image generation could not be confirmed. Check Images before trying again.',
          ),
      });
  }
}
