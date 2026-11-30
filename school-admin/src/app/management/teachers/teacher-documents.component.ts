import { Component, OnDestroy, OnInit, computed, input, output, signal } from '@angular/core';
import { Subject, firstValueFrom } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { FAMILY_DOCUMENT_MAX_BYTES, StoredDocument, familyDocumentErrorKey } from '../../core/services/family-document.service';
import {
  TEACHER_DOCUMENT_MAX_TITLE,
  TeacherDocument,
  TeacherDocumentService,
  TeacherDocumentType
} from '../../core/services/teacher-document.service';

/** A certificate chosen for a teacher that is not saved yet */
interface WaitingCertificate {
  title: string;
  file: File;
}

/**
 * A teacher's national ID and certificates (part of the teacher page).
 * - Saved teacher (teacherId set): every change is sent straight away.
 * - New teacher: files wait until the page calls uploadWaiting() with the new id. finished is emitted when all are
 *   uploaded; otherwise the failed ones are listed here to try again (leave: the user goes back without them).
 */
@Component({
  selector: 'app-teacher-documents',
  standalone: false,
  templateUrl: './teacher-documents.component.html'
})
export class TeacherDocumentsComponent implements OnInit, OnDestroy {
  readonly teacherId = input<string | null>(null);
  readonly disabled = input(false);
  readonly finished = output<void>();
  readonly leave = output<void>();

  readonly types = TeacherDocumentType;
  readonly maxTitle = TEACHER_DOCUMENT_MAX_TITLE;
  readonly accept = 'image/jpeg,image/png,image/webp,application/pdf';

  readonly documents = signal<TeacherDocument[]>([]);
  /** false while the saved documents are not known: the ID can't be replaced by mistake */
  readonly ready = signal(false);
  readonly loadErrorKey = signal<string | null>(null);
  readonly nationalId = computed(() => this.documents().find(d => d.type === TeacherDocumentType.NationalId) ?? null);
  readonly certificates = computed(() => this.documents().filter(d => d.type === TeacherDocumentType.Certificate));

  // Add a certificate
  readonly newTitle = signal('');
  readonly adding = signal(false);
  readonly addErrorKey = signal<string | null>(null);

  // Files of a new teacher
  readonly waiting = signal<WaitingCertificate[]>([]);
  private waitingId: File | null = null;
  private savedTeacherId: string | null = null;
  readonly uploading = signal(false);
  /** The ID could not be uploaded after the save (its translation key) */
  readonly idFailure = signal<string | null>(null);
  readonly certificateFailures = signal<{ title: string; errorKey: string }[]>([]);
  readonly hasFailures = computed(() => !!this.idFailure() || this.certificateFailures().length > 0);

  private destroy$ = new Subject<void>();

  constructor(public service: TeacherDocumentService) {}

  ngOnInit(): void {
    this.load();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  load(): void {
    this.loadErrorKey.set(null);
    const id = this.teacherId();
    if (!id) {
      this.ready.set(true);
      return;
    }
    this.service.getByTeacher(id).pipe(takeUntil(this.destroy$)).subscribe({
      next: documents => {
        this.documents.set(documents);
        this.ready.set(true);
      },
      error: error => this.loadErrorKey.set(familyDocumentErrorKey(error))
    });
  }

  setNationalId(saved: StoredDocument | null): void {
    this.documents.update(list => {
      const others = list.filter(d => d.type !== TeacherDocumentType.NationalId);
      return saved ? [saved as TeacherDocument, ...others] : others;
    });
  }

  setWaitingId(file: File | null): void {
    this.waitingId = file;
  }

  certificateRemoved(id: string): void {
    this.documents.update(list => list.filter(d => d.id !== id));
  }

  removeWaiting(item: WaitingCertificate): void {
    this.waiting.update(list => list.filter(w => w !== item));
  }

  addCertificate(event: Event): void {
    const element = event.target as HTMLInputElement;
    const file = element.files?.[0];
    // The same file can be chosen again after an error
    element.value = '';
    const title = this.newTitle().trim();
    if (!file || !title) return;

    this.addErrorKey.set(null);
    if (!this.accept.split(',').includes(file.type)) {
      this.addErrorKey.set('familyDocuments.errors.FileTypeNotAllowed');
      return;
    }
    if (file.size > FAMILY_DOCUMENT_MAX_BYTES) {
      this.addErrorKey.set('familyDocuments.errors.FileTooLarge');
      return;
    }

    const id = this.teacherId();
    if (!id) {
      this.waiting.update(list => [...list, { title, file }]);
      this.newTitle.set('');
      return;
    }

    this.adding.set(true);
    this.service.upload(id, TeacherDocumentType.Certificate, file, title).subscribe({
      next: saved => {
        this.adding.set(false);
        this.newTitle.set('');
        this.documents.update(list => [...list, saved]);
      },
      error: error => {
        this.adding.set(false);
        this.addErrorKey.set(familyDocumentErrorKey(error));
      }
    });
  }

  /** Uploads the waiting files of the teacher just saved; uploaded ones are never sent twice */
  async uploadWaiting(teacherId: string | null): Promise<void> {
    this.savedTeacherId = teacherId;
    this.idFailure.set(null);
    this.certificateFailures.set([]);
    this.uploading.set(true);

    if (this.waitingId) {
      const errorKey = await this.send(this.waitingId, TeacherDocumentType.NationalId);
      if (errorKey) {
        this.idFailure.set(errorKey);
      } else {
        this.waitingId = null;
      }
    }

    const failures: { title: string; errorKey: string }[] = [];
    for (const item of this.waiting()) {
      const errorKey = await this.send(item.file, TeacherDocumentType.Certificate, item.title);
      if (errorKey) {
        failures.push({ title: item.title, errorKey });
      } else {
        this.removeWaiting(item);
      }
    }
    this.certificateFailures.set(failures);

    this.uploading.set(false);
    if (!this.hasFailures()) this.finished.emit();
  }

  retry(): void {
    void this.uploadWaiting(this.savedTeacherId);
  }

  /** Null when uploaded, else the error's translation key */
  private async send(file: File, type: TeacherDocumentType, title?: string): Promise<string | null> {
    if (!this.savedTeacherId) return 'familyDocuments.errors.failed';
    try {
      await firstValueFrom(this.service.upload(this.savedTeacherId, type, file, title));
      return null;
    } catch (error) {
      return familyDocumentErrorKey(error);
    }
  }
}
