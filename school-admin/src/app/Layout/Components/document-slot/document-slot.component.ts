import { Component, OnDestroy, computed, effect, input, output, signal, untracked, inject } from '@angular/core';
import { DialogService } from '../../../core/dialog/dialog.service';
import { TranslateService } from '@ngx-translate/core';
import { Subscription } from 'rxjs';
import {
  DocumentSource,
  FAMILY_DOCUMENT_LABELS,
  FAMILY_DOCUMENT_MAX_BYTES,
  FamilyDocumentService,
  StoredDocument,
  FamilyDocumentType,
  familyDocumentErrorKey
} from '../../../core/services/family-document.service';

/**
 * One private document (national ID, birth certificate, personal image, teacher's certificate…): preview, view, upload / replace, remove.
 * - The owner is saved (ownerId set): changes are sent straight away and reported with documentChange.
 * - The owner is new (no ownerId): the chosen file is reported with pendingChange; the page uploads it after saving.
 */
@Component({
  selector: 'app-document-slot',
  standalone: false,
  templateUrl: './document-slot.component.html',
  styleUrl: './document-slot.component.scss'
})
export class DocumentSlotComponent implements OnDestroy {
  private readonly dialog = inject(DialogService);

  readonly type = input.required<number>();
  /** Where the document is kept (default: family documents) */
  readonly source = input<DocumentSource | null>(null);
  /** Shown instead of the family document's name */
  readonly title = input<string | null>(null);
  readonly imageOnly = input(false);
  readonly canReplace = input(true);
  readonly ownerId = input<string | null>(null);
  readonly document = input<StoredDocument | null>(null);
  readonly readOnly = input(false);
  readonly disabled = input(false);

  readonly documentChange = output<StoredDocument | null>();
  readonly pendingChange = output<File | null>();

  readonly pending = signal<File | null>(null);
  readonly imageUrl = signal<string | null>(null);
  readonly busy = signal(false);
  readonly errorKey = signal<string | null>(null);

  readonly label = computed(() => FAMILY_DOCUMENT_LABELS[this.type() as FamilyDocumentType]);
  private readonly store = computed(() => this.source() ?? this.familyDocuments);
  readonly accept = computed(() =>
    'image/jpeg,image/png,image/webp' + (this.imageOnly() ? '' : ',application/pdf'));
  readonly hasFile = computed(() => !!this.pending() || !!this.document());
  readonly isPdf = computed(() =>
    (this.pending()?.type ?? this.document()?.contentType) === 'application/pdf');

  private previewRequest?: Subscription;

  constructor(private familyDocuments: FamilyDocumentService, private translate: TranslateService) {
    // Saved pictures: load the preview again whenever the document is replaced
    effect(() => {
      const doc = this.document();
      untracked(() => {
        if (!this.pending()) this.loadPreview(doc);
      });
    });
  }

  ngOnDestroy(): void {
    this.previewRequest?.unsubscribe();
    this.setImage(null);
  }

  choose(event: Event): void {
    const inputElement = event.target as HTMLInputElement;
    const file = inputElement.files?.[0];
    // The same file can be chosen again after an error
    inputElement.value = '';
    if (!file) return;

    this.errorKey.set(null);
    if (!this.accept().split(',').includes(file.type)) {
      this.errorKey.set(this.imageOnly() ? 'familyDocuments.errors.imageOnly' : 'familyDocuments.errors.FileTypeNotAllowed');
      return;
    }
    if (file.size > FAMILY_DOCUMENT_MAX_BYTES) {
      this.errorKey.set('familyDocuments.errors.FileTooLarge');
      return;
    }

    const ownerId = this.ownerId();
    if (!ownerId) {
      this.pending.set(file);
      this.setImage(file.type.startsWith('image/') ? file : null);
      this.pendingChange.emit(file);
      return;
    }

    this.busy.set(true);
    this.store().upload(ownerId, this.type(), file).subscribe({
      next: saved => {
        this.busy.set(false);
        this.documentChange.emit(saved);
      },
      error: error => this.failed(error)
    });
  }

  async remove(): Promise<void> {
    this.errorKey.set(null);
    if (this.pending()) {
      this.pending.set(null);
      this.setImage(null);
      this.pendingChange.emit(null);
      return;
    }

    const doc = this.document();
    if (!doc || !(await this.dialog.confirmKey('familyDocuments.confirmRemove', undefined, { tone: 'danger', confirmKey: 'common.delete' }))) return;
    this.busy.set(true);
    this.store().delete(doc.id).subscribe({
      next: () => {
        this.busy.set(false);
        this.documentChange.emit(null);
      },
      error: error => this.failed(error)
    });
  }

  /** Opens the file in a new tab (opened now, so the browser does not block it, and filled when the file arrives) */
  view(): void {
    this.errorKey.set(null);
    const tab = window.open('', '_blank');
    const show = (file: Blob) => {
      const url = URL.createObjectURL(file);
      if (tab) tab.location.href = url;
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    };

    const pending = this.pending();
    if (pending) {
      show(pending);
      return;
    }
    const doc = this.document();
    if (!doc) {
      tab?.close();
      return;
    }
    this.store().getFile(doc.id).subscribe({
      next: show,
      error: error => {
        tab?.close();
        this.failed(error);
      }
    });
  }

  private loadPreview(doc: StoredDocument | null): void {
    this.previewRequest?.unsubscribe();
    this.setImage(null);
    if (!doc || !doc.contentType.startsWith('image/')) return;
    this.previewRequest = this.store().getFile(doc.id).subscribe({
      next: file => this.setImage(file),
      error: error => this.errorKey.set(familyDocumentErrorKey(error))
    });
  }

  private setImage(file: Blob | null): void {
    const old = this.imageUrl();
    if (old) URL.revokeObjectURL(old);
    this.imageUrl.set(file ? URL.createObjectURL(file) : null);
  }

  private failed(error: unknown): void {
    this.busy.set(false);
    this.errorKey.set(familyDocumentErrorKey(error));
  }
}
