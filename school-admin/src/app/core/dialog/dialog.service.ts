import { Component, Injectable, inject, signal } from '@angular/core';
import { NgbActiveModal, NgbModal } from '@ng-bootstrap/ng-bootstrap';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

export type DialogTone = 'primary' | 'danger' | 'warning' | 'success';

export interface DialogOptions {
  /** Already translated */
  message: string;
  /** Already translated; a default per tone when empty */
  title?: string;
  /** Translation key of the main button (default: Confirm / OK) */
  confirmKey?: string;
  /** Translation key of the other button (default: Cancel); null: no second button */
  cancelKey?: string | null;
  tone?: DialogTone;
}

const ICONS: Record<DialogTone, string> = {
  primary: 'pe-7s-help1',
  danger: 'pe-7s-trash',
  warning: 'pe-7s-attention',
  success: 'pe-7s-check'
};

/** The dialog itself: an icon, the title, the message and the buttons */
@Component({
  selector: 'app-dialog',
  standalone: true,
  imports: [TranslatePipe],
  template: `
    @let o = options();
    @let tone = o.tone ?? 'primary';
    <div class="app-dialog" [attr.data-tone]="tone">
      <button type="button" class="btn-close app-dialog__close" [attr.aria-label]="'common.cancel' | translate" (click)="modal.dismiss()"></button>
      <div class="app-dialog__icon"><i [class]="icon(tone)"></i></div>
      <h5 class="app-dialog__title" id="app-dialog-title">{{ o.title || ((tone === 'danger' ? 'dialog.deleteTitle' : tone === 'warning' ? 'dialog.warningTitle' : 'dialog.confirmTitle') | translate) }}</h5>
      <p class="app-dialog__message">{{ o.message }}</p>
      <div class="app-dialog__actions">
        @if (o.cancelKey !== null) {
          <button type="button" class="btn btn-light" (click)="modal.close(false)">{{ (o.cancelKey || 'common.cancel') | translate }}</button>
        }
        <button type="button" class="btn" data-dialog-confirm [class]="'btn btn-' + tone" (click)="modal.close(true)" ngbAutofocus>
          {{ (o.confirmKey || (o.cancelKey === null ? 'dialog.ok' : 'common.confirm')) | translate }}
        </button>
      </div>
    </div>
  `
})
export class DialogComponent {
  readonly modal = inject(NgbActiveModal);
  readonly options = signal<DialogOptions>({ message: '' });

  icon(tone: DialogTone): string {
    return ICONS[tone];
  }
}

/**
 * Asks or tells the user in a styled dialog, in place of the browser's confirm() / alert().
 *   if (!(await this.dialog.confirm({ message, tone: 'danger', confirmKey: 'common.delete' }))) return;
 */
@Injectable({ providedIn: 'root' })
export class DialogService {
  private readonly modal = inject(NgbModal);
  private readonly translate = inject(TranslateService);

  /** True when the user pressed the main button; false for the other one, Esc or outside the dialog */
  confirm(options: DialogOptions): Promise<boolean> {
    const ref = this.modal.open(DialogComponent, { centered: true, windowClass: 'app-dialog-window', ariaLabelledBy: 'app-dialog-title' });
    (ref.componentInstance as DialogComponent).options.set(options);
    return ref.result.then(result => result === true, () => false);
  }

  /** A message with one OK button */
  async alert(message: string, options: Omit<DialogOptions, 'message' | 'cancelKey'> = {}): Promise<void> {
    await this.confirm({ ...options, message, cancelKey: null });
  }

  /** confirm() with the message from a translation key */
  confirmKey(key: string, params: Record<string, unknown> | undefined, options: Omit<DialogOptions, 'message'> = {}): Promise<boolean> {
    return this.confirm({ ...options, message: this.translate.instant(key, params) });
  }
}
