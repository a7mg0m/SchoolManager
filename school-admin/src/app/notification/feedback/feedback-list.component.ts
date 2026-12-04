import { Component, OnDestroy, OnInit, computed, signal, inject } from '@angular/core';
import { DialogService } from '../../core/dialog/dialog.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { NgbModal, NgbModalRef } from '@ng-bootstrap/ng-bootstrap';
import { TranslateService } from '@ngx-translate/core';
import {
  FEEDBACK_SENDERS, FEEDBACK_STATUSES, FEEDBACK_TYPES, Feedback, FeedbackService, FeedbackStatus
} from '../../core/services/feedback.service';

/**
 * Complaints & suggestions sent from the parent, teacher and driver apps: filter, read, reply and set the status.
 * A new reply is sent to the sender as a notification in their app.
 */
@Component({
  selector: 'app-feedback-list',
  templateUrl: './feedback-list.component.html',
  styleUrls: ['./feedback-list.component.scss'],
  standalone: false
})
export class FeedbackListComponent implements OnInit, OnDestroy {
  private readonly dialog = inject(DialogService);

  readonly types = FEEDBACK_TYPES;
  readonly statuses = FEEDBACK_STATUSES;
  readonly senders = FEEDBACK_SENDERS;

  isLoading = signal(true);
  isSaving = signal(false);
  errorMessage = signal<string | null>(null);
  successMessage = signal<string | null>(null);

  private items = signal<Feedback[]>([]);
  typeFilter = signal<number | null>(null);
  statusFilter = signal<number | null>(null);
  senderFilter = signal<number | null>(null);
  search = signal('');

  /** The one open in the reply dialog */
  selected = signal<Feedback | null>(null);
  replyText = signal('');
  replyStatus = signal<FeedbackStatus>(FeedbackStatus.InProgress);
  private modalRef?: NgbModalRef;

  private destroy$ = new Subject<void>();

  filtered = computed(() => {
    const term = this.search().trim().toLowerCase();
    return this.items().filter(f =>
      (this.typeFilter() === null || f.type === this.typeFilter()) &&
      (this.statusFilter() === null || f.status === this.statusFilter()) &&
      (this.senderFilter() === null || f.senderType === this.senderFilter()) &&
      (!term || [f.subject, f.message, f.senderName, f.studentName, f.reply].some(v => (v || '').toLowerCase().includes(term))));
  });

  /** Numbers for the cards (of everything, not the filter) */
  counts = computed(() => {
    const all = this.items();
    return {
      total: all.length,
      complaints: all.filter(f => f.type === 1).length,
      suggestions: all.filter(f => f.type === 2).length,
      new: all.filter(f => f.status === FeedbackStatus.New).length,
      inProgress: all.filter(f => f.status === FeedbackStatus.InProgress).length,
      resolved: all.filter(f => f.status === FeedbackStatus.Resolved || f.status === FeedbackStatus.Closed).length
    };
  });

  constructor(
    private feedbackService: FeedbackService,
    private modalService: NgbModal,
    private translate: TranslateService
  ) {}

  ngOnInit(): void {
    this.load();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  load(): void {
    this.isLoading.set(true);
    this.feedbackService.getAll().pipe(takeUntil(this.destroy$)).subscribe({
      next: res => {
        this.items.set(res.data || []);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMessage.set(this.translate.instant('feedback.loadFailed'));
        this.isLoading.set(false);
      }
    });
  }

  /** Clicking a card filters by it (again: all) */
  toggleStatus(status: number | null): void {
    this.statusFilter.set(this.statusFilter() === status ? null : status);
  }

  open(item: Feedback, content: any): void {
    this.selected.set(item);
    this.replyText.set(item.reply ?? '');
    // A new one is being looked at: suggest "in progress"
    this.replyStatus.set(item.status === FeedbackStatus.New ? FeedbackStatus.InProgress : item.status);
    this.modalRef = this.modalService.open(content, { size: 'lg', centered: true, scrollable: true });
  }

  save(): void {
    const item = this.selected();
    if (!item || this.isSaving()) return;
    this.isSaving.set(true);
    const text = this.replyText().trim();
    this.feedbackService.reply(item.id, text || null, this.replyStatus()).pipe(takeUntil(this.destroy$)).subscribe({
      next: res => {
        const updated = res.data;
        if (updated) this.items.set(this.items().map(f => f.id === updated.id ? updated : f));
        const notified = !!text && text !== (item.reply ?? '');
        this.successMessage.set(this.translate.instant(notified ? 'feedback.repliedNotified' : 'feedback.saved'));
        this.isSaving.set(false);
        this.modalRef?.close();
      },
      error: () => {
        this.errorMessage.set(this.translate.instant('feedback.saveFailed'));
        this.isSaving.set(false);
      }
    });
  }

  async remove(item: Feedback): Promise<void> {
    if (!(await this.dialog.confirmKey('feedback.confirmDelete', undefined, { tone: 'danger', confirmKey: 'common.delete' }))) return;
    this.feedbackService.delete(item.id).pipe(takeUntil(this.destroy$)).subscribe({
      next: () => {
        this.items.set(this.items().filter(f => f.id !== item.id));
        this.modalRef?.close();
        this.successMessage.set(this.translate.instant('feedback.deleted'));
      },
      error: () => this.errorMessage.set(this.translate.instant('feedback.saveFailed'))
    });
  }

  typeOf(value: number) { return this.types.find(t => t.value === value) ?? this.types[0]; }
  statusOf(value: number) { return this.statuses.find(s => s.value === value) ?? this.statuses[0]; }
  senderOf(value: number) { return this.senders.find(s => s.value === value) ?? this.senders[0]; }

  toNumber(value: string): number | null {
    return value === '' ? null : Number(value);
  }
}
