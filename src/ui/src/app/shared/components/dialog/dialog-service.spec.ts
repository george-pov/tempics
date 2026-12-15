import { Component, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter, Router } from '@angular/router';
import { DialogService } from './dialog-service';
import { deleteDialogOptions, type DialogOptions } from './dialog-options';

const options: DialogOptions = {
  title: 'Confirm action',
  message: 'Continue with this action?',
  actions: [
    { id: 'remove', label: 'Remove', primary: true, intent: 'destructive' },
    { id: 'cancel', label: 'Cancel' },
  ],
};

@Component({ template: '<button type="button" (click)="open()">Open dialog</button>' })
class DialogInvoker {
  private readonly dialog = inject(DialogService);
  results: (string | undefined)[] = [];

  open(): void {
    this.dialog.open(options).subscribe((result) => this.results.push(result));
  }
}

describe('DialogService', () => {
  beforeEach(() => TestBed.configureTestingModule({ providers: [provideRouter([])] }));

  afterEach(() => TestBed.inject(MatDialog).closeAll());

  async function settle(fixture: { whenStable(): Promise<unknown> }): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve, 50));
    await fixture.whenStable();
  }

  async function open() {
    const fixture = TestBed.createComponent(DialogInvoker);
    await fixture.whenStable();
    const invoker = fixture.nativeElement.querySelector('button') as HTMLButtonElement;
    invoker.focus();
    invoker.click();
    await settle(fixture);
    const dialog = document.querySelector<HTMLElement>('[role="dialog"]')!;
    return { fixture, invoker, dialog };
  }

  it('starts focus on Cancel and returns it to the connected invoker', async () => {
    const { fixture, invoker, dialog } = await open();
    const cancel = dialog.querySelector<HTMLButtonElement>('.is-safe button')!;
    expect(document.activeElement).toBe(cancel);
    cancel.click();
    await settle(fixture);
    expect(fixture.componentInstance.results).toEqual(['cancel']);
    expect(document.activeElement).toBe(invoker);
  });

  it('opens a delete warning with Cancel focused and an explicit delete action', async () => {
    const fixture = TestBed.createComponent(DialogInvoker);
    const result = vi.fn();
    TestBed.inject(DialogService)
      .open(deleteDialogOptions('Delete parameter', 'Delete "Guest" from this template?'))
      .subscribe(result);
    await settle(fixture);

    const dialog = document.querySelector<HTMLElement>('[role="dialog"]')!;
    expect(dialog.querySelector('h2')?.textContent).toContain('Delete parameter?');
    expect(dialog.querySelector('app-icon')?.textContent).toBe('warning');
    const [cancel, confirm] = dialog.querySelectorAll('button');
    assert.isDefined(cancel);
    assert.isDefined(confirm);
    expect(cancel.textContent?.trim()).toBe('Cancel');
    expect(document.activeElement).toBe(cancel);
    expect(confirm.textContent?.trim()).toBe('Delete parameter');
    expect(result).not.toHaveBeenCalled();
    confirm.click();
    await settle(fixture);
    expect(result).toHaveBeenCalledExactlyOnceWith('delete');
  });

  it('focuses the heading when there are only destructive actions', async () => {
    TestBed.inject(DialogService).open({ ...options, actions: [options.actions[0]] });
    await new Promise((resolve) => setTimeout(resolve, 50));
    const heading = document.querySelector('[role="dialog"] h2');
    expect(heading).not.toBeNull();
    expect(document.activeElement).toBe(heading);
  });

  it('treats Escape as dismissal', async () => {
    const { fixture, dialog } = await open();
    const escape = new KeyboardEvent('keydown', { key: 'Escape', bubbles: true });
    Object.defineProperty(escape, 'keyCode', { value: 27 });
    dialog.querySelector<HTMLButtonElement>('.is-safe button')!.dispatchEvent(escape);
    await settle(fixture);
    expect(fixture.componentInstance.results).toEqual([undefined]);
  });

  it('treats backdrop dismissal as dismissal', async () => {
    const { fixture } = await open();
    document.querySelector<HTMLElement>('.cdk-overlay-backdrop')!.click();
    await settle(fixture);
    expect(fixture.componentInstance.results).toEqual([undefined]);
  });

  it('closes on route navigation without restoring focus to the former page', async () => {
    const { fixture, invoker } = await open();
    const next = document.createElement('button');
    document.body.append(next);
    next.focus();
    try {
      await TestBed.inject(Router)
        .navigateByUrl('/gone')
        .catch(() => false);
      await settle(fixture);
      expect(fixture.componentInstance.results).toEqual([undefined]);
      expect(document.activeElement).not.toBe(invoker);
    } finally {
      next.remove();
    }
  });
});
