import {
  ChangeDetectionStrategy,
  Component,
  effect,
  ElementRef,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { type FormControl, FormResetEvent, ValueChangeEvent } from '@angular/forms';
import { createEditor } from 'prism-code-editor';
import { editHistory, editorCommands, insertLineAndIndent } from 'prism-code-editor/commands';
import 'prism-code-editor/languages/xml';
import { matchTags } from 'prism-code-editor/match-tags';
import 'prism-code-editor/prism/languages/xml';
import type { Subscription } from 'rxjs';
import { TooltipIcon } from '@app/shared/components/tooltip-icon/tooltip-icon';
import { MarkupGuide } from '@app/features/templates/template-editor/markup-guide/markup-guide';

@Component({
  selector: 'app-markup-editor',
  imports: [TooltipIcon, MarkupGuide],
  templateUrl: './markup-editor.html',
  styleUrl: './markup-editor.scss',
  host: { '[class.is-error]': '!!error()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MarkupEditor {
  readonly control = input.required<FormControl<string>>();
  readonly hint = input.required<string>();
  readonly error = input.required<string>();

  protected readonly characterCount = signal(0);
  private readonly host = viewChild.required<ElementRef<HTMLElement>>('editor');

  private readonly history = editHistory();
  private readonly editor = createEditor(
    undefined,
    { language: 'xml', lineNumbers: false, wordWrap: true, insertSpaces: true, tabSize: 2 },
    editorCommands(
      { Enter: (editor, event) => !event.isComposing && insertLineAndIndent(editor) },
      ['""', "''"],
    ),
    matchTags(),
    this.history,
  );

  constructor() {
    this.configureTextarea();
    this.bindEditor();
  }

  private configureTextarea(): void {
    const textarea = this.editor.textarea;
    textarea.id = 'template-markup';
    textarea.setAttribute('aria-describedby', 'markup-hint');
    effect(() => textarea.setAttribute('aria-invalid', String(!!this.error())));
  }

  private bindEditor(): void {
    effect((onCleanup) => {
      this.host().nativeElement.append(this.editor.container);
      const controlSubscription = this.watchControl(this.control());
      const stopEditing = this.editor.on('update', (value) => this.edit(value));
      onCleanup(() => {
        stopEditing();
        controlSubscription.unsubscribe();
        this.editor.remove();
      });
    });
  }

  private watchControl(control: FormControl<string>): Subscription {
    this.showMarkup(control.value);
    return control.events.subscribe((event) => {
      if (event instanceof ValueChangeEvent) this.showMarkup(event.value);
      if (event instanceof FormResetEvent) this.history.clear();
    });
  }

  private showMarkup(value: string): void {
    this.characterCount.set(value.length);
    if (value !== this.editor.value) this.editor.setOptions({ value });
  }

  private edit(value: string): void {
    const control = this.control();
    // The textarea normalizes line endings when a saved draft is restored.
    if (value === control.value.replace(/\r\n?/g, '\n')) return;
    control.markAsDirty();
    control.setValue(value);
  }
}
