import {
  Directive, DoCheck, ElementRef, HostListener, Injectable, Input, OnDestroy, OnInit, Renderer2, afterNextRender, inject
} from '@angular/core';
import { HttpEvent, HttpHandler, HttpInterceptor, HttpRequest, HttpResponse } from '@angular/common/http';
import { CanDeactivateFn } from '@angular/router';
import { FormGroupDirective } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { Observable, Subject, Subscription } from 'rxjs';
import { tap } from 'rxjs/operators';
import { DialogService } from '../dialog/dialog.service';

/**
 * The forms on screen, to warn before leaving one with unsaved changes (other page, refresh, closing the tab).
 * A form is "unsaved" when the user changed it and it has not been saved since.
 */
@Injectable({ providedIn: 'root' })
export class FormTrackerService {
  private readonly forms = new Set<FormHelpDirective>();

  /** A POST / PUT / PATCH / DELETE succeeded (see SavedRequestInterceptor) */
  readonly saved$ = new Subject<void>();

  constructor() {
    if (typeof window !== 'undefined') {
      window.addEventListener('beforeunload', event => {
        if (this.hasUnsaved()) {
          event.preventDefault();
          event.returnValue = '';
        }
      });
    }
  }

  register(form: FormHelpDirective): void {
    this.forms.add(form);
  }

  unregister(form: FormHelpDirective): void {
    this.forms.delete(form);
  }

  hasUnsaved(): boolean {
    return [...this.forms].some(f => f.isUnsaved);
  }
}

/** Tells the forms when something was saved, so a saved form no longer counts as unsaved */
@Injectable()
export class SavedRequestInterceptor implements HttpInterceptor {
  private readonly tracker = inject(FormTrackerService);

  intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    const saving = ['POST', 'PUT', 'PATCH', 'DELETE'].includes(request.method);
    return next.handle(request).pipe(
      tap(event => {
        if (saving && event instanceof HttpResponse && event.ok) this.tracker.saved$.next();
      })
    );
  }
}

/** Leaving a page with unsaved changes asks first (not when signing out / sent to the login page) */
export const unsavedChangesGuard: CanDeactivateFn<unknown> = (_component, _route, _state, next) => {
  const tracker = inject(FormTrackerService);
  if (!tracker.hasUnsaved() || (next && /^\/(login|not-authorized)\b/.test(next.url))) return true;
  return inject(DialogService).confirmKey('common.unsavedChanges', undefined, {
    tone: 'warning', title: inject(TranslateService).instant('dialog.unsavedTitle'), confirmKey: 'dialog.leave', cancelKey: 'dialog.stay'
  });
};

/**
 * Every reactive form (<form [formGroup]>):
 * - Save pressed while something is missing: the errors show and the first wrong field is scrolled to and focused
 * - changes not saved: leaving the page asks first (opt out: [appLeaveWarning]="false")
 * - the row with the Save button stays visible at the bottom of long forms
 */
@Directive({
  selector: 'form[formGroup]',
  standalone: false
})
export class FormHelpDirective implements OnInit, OnDestroy {
  /** false: no "unsaved changes" warning for this form (e.g. filters) */
  @Input() appLeaveWarning: boolean | '' = true;

  private readonly formGroup = inject(FormGroupDirective);
  private readonly element = inject<ElementRef<HTMLFormElement>>(ElementRef);
  private readonly tracker = inject(FormTrackerService);
  private submittedAt = 0;
  private subscription?: Subscription;

  constructor() {
    afterNextRender(() => this.markActionsRow());
  }

  get isUnsaved(): boolean {
    return this.appLeaveWarning !== false && !!this.formGroup.form?.dirty;
  }

  ngOnInit(): void {
    this.tracker.register(this);
    // Saved after this form was submitted: its changes are no longer "unsaved"
    this.subscription = this.tracker.saved$.subscribe(() => {
      if (this.submittedAt && Date.now() - this.submittedAt < 120_000) {
        this.formGroup.form?.markAsPristine();
        this.submittedAt = 0;
      }
    });
  }

  ngOnDestroy(): void {
    this.tracker.unregister(this);
    this.subscription?.unsubscribe();
  }

  @HostListener('submit')
  onSubmit(): void {
    this.submittedAt = Date.now();
    const form = this.formGroup.form;
    if (form?.invalid) {
      form.markAllAsTouched();
      // after the page has shown the errors
      setTimeout(() => this.focusFirstInvalid(), 50);
    }
  }

  private focusFirstInvalid(): void {
    const candidates = this.element.nativeElement.querySelectorAll<HTMLElement>(
      'input.ng-invalid, select.ng-invalid, textarea.ng-invalid, input.is-invalid, select.is-invalid, textarea.is-invalid, .ng-invalid[tabindex]'
    );
    const field = Array.from(candidates).find(el => el.offsetParent !== null && (el as HTMLInputElement).type !== 'hidden');
    if (!field) return;
    field.scrollIntoView({ behavior: 'smooth', block: 'center' });
    field.focus({ preventScroll: true });
  }

  /** The row holding the Save button sticks to the bottom of the screen on long forms */
  private markActionsRow(): void {
    const submit = this.element.nativeElement.querySelector<HTMLElement>('button[type="submit"]');
    const row = submit?.parentElement;
    if (!row || row === this.element.nativeElement || row.closest('.modal')) return;
    row.classList.add('form-actions-bar');
  }
}

/**
 * Visible file inputs (<input type="file" class="form-control">) get a translated "Choose file" button and the chosen
 * file's name, instead of the browser's own English "Choose File / No file chosen".
 */
@Directive({
  selector: 'input[type="file"].form-control',
  standalone: false
})
export class FilePickerDirective implements OnInit, DoCheck, OnDestroy {
  private readonly input = inject<ElementRef<HTMLInputElement>>(ElementRef).nativeElement;
  private readonly renderer = inject(Renderer2);
  private readonly translate = inject(TranslateService);
  private box!: HTMLElement;
  private button!: HTMLButtonElement;
  private label!: HTMLElement;
  private shown = '';
  private langSubscription?: Subscription;

  ngOnInit(): void {
    const r = this.renderer;
    this.box = r.createElement('div');
    r.addClass(this.box, 'file-picker');
    this.button = r.createElement('button');
    r.setAttribute(this.button, 'type', 'button');
    r.addClass(this.button, 'btn');
    r.addClass(this.button, 'btn-outline-primary');
    r.addClass(this.button, 'btn-sm');
    this.label = r.createElement('span');
    r.addClass(this.label, 'file-picker__name');
    r.appendChild(this.box, this.button);
    r.appendChild(this.box, this.label);
    r.listen(this.button, 'click', () => this.input.click());
    // the label of the field opens the picker too
    if (this.input.id) r.setAttribute(this.button, 'aria-describedby', this.input.id);
    r.insertBefore(this.input.parentNode, this.box, this.input.nextSibling);
    r.addClass(this.input, 'visually-hidden');
    this.langSubscription = this.translate.onLangChange.subscribe(() => {
      this.shown = '';
      this.ngDoCheck();
    });
    this.ngDoCheck();
  }

  /** Follows the input: chosen file (also when the page clears it), disabled, invalid */
  ngDoCheck(): void {
    if (!this.box) return;
    const files = Array.from(this.input.files ?? []);
    const text = files.length === 0
      ? this.translate.instant('common.noFileChosen')
      : files.length === 1 ? files[0].name : this.translate.instant('common.filesChosen', { count: files.length });
    const key = text + '|' + this.translate.currentLang;
    if (key !== this.shown) {
      this.shown = key;
      this.button.textContent = this.translate.instant(this.input.multiple ? 'common.chooseFiles' : 'common.chooseFile');
      this.label.textContent = text;
      this.label.classList.toggle('text-muted', files.length === 0);
    }
    this.button.disabled = this.input.disabled;
    this.box.classList.toggle('is-invalid', this.input.classList.contains('is-invalid'));
  }

  ngOnDestroy(): void {
    this.langSubscription?.unsubscribe();
    this.box?.remove();
  }
}
