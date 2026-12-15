import { TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { Subject } from 'rxjs';
import { PreviewApi } from '@app/shared/api/preview/preview-api';
import { DraftPreview } from './draft-preview';

it('cancels a preview on control replacement and follows only the new control', () => {
  const response = new Subject<Blob>();
  TestBed.configureTestingModule({
    providers: [{ provide: PreviewApi, useValue: { renderPreview: () => response } }],
  });
  const fixture = TestBed.createComponent(DraftPreview);
  const first = new FormControl('<Grid />', { nonNullable: true });
  const second = new FormControl('<Border />', { nonNullable: true });
  fixture.componentRef.setInput('markupControl', first);
  fixture.detectChanges();
  fixture.componentInstance.renderPreview();
  expect(response.observed).toBe(true);

  fixture.componentRef.setInput('markupControl', second);
  fixture.detectChanges();
  expect(response.observed).toBe(false);

  fixture.componentInstance.renderPreview();
  first.setValue('<Panel />');
  expect(response.observed).toBe(true);
  second.setValue('<Canvas />');
  expect(response.observed).toBe(false);
});
