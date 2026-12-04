import { Component, OnDestroy, OnInit, computed, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Subject, forkJoin, of } from 'rxjs';
import { catchError, takeUntil } from 'rxjs/operators';
import { ExamCommitteeService, committeeErrorKey, toApiTime } from '../../core/services/exam-committee.service';
import { SubjectService } from '../../core/services/subject.service';
import { MenuPermissionService } from '../../core/services/menu-permission.service';
import { LanguageService } from '../../ThemeOptions/store/language.service';
import { ATTENDANCE_STATUSES, AttendanceItem, AttendanceSheet, ExamAttendanceStatus } from '../../core/models/exam-committee.model';
import { EXAM_TYPES } from '../../core/models/exam.model';
import { Subject as SchoolSubject } from '../../core/models/subject.model';

interface Row {
  status: ExamAttendanceStatus | null;
  checkIn: string;
  checkOut: string;
  notes: string;
}

/** A committee's attendance for an exam (staff, or the committee's proctor from "My committees") */
@Component({
  selector: 'app-attendance-sheet',
  standalone: false,
  templateUrl: './attendance-sheet.component.html'
})
export class AttendanceSheetComponent implements OnInit, OnDestroy {
  readonly statuses = ATTENDANCE_STATUSES;
  readonly sheet = signal<AttendanceSheet | null>(null);
  readonly rows = signal<Record<string, Row>>({});
  readonly isLoading = signal(true);
  readonly isSaving = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly successKey = signal<string | null>(null);
  readonly lang = signal('ar');
  readonly subjects = signal<SchoolSubject[]>([]);
  /** From "My committees" (a proctor) or the exam's committees page */
  readonly isMine = signal(false);
  readonly canEdit = computed(() => this.isMine() || this.permissions.can('edit', '/exam/committees'));

  readonly changed = computed(() => {
    const rows = this.rows();
    return (this.sheet()?.students ?? []).filter(s => {
      const r = rows[s.studentId];
      return !!r && !!r.status && (r.status !== s.status || toApiTime(r.checkIn) !== s.checkInTime
        || toApiTime(r.checkOut) !== s.checkOutTime || (r.notes.trim() || null) !== (s.notes || null));
    });
  });
  readonly counts = computed(() => {
    const rows = Object.values(this.rows());
    return this.statuses.map(s => ({ ...s, count: rows.filter(r => r.status === s.value).length }));
  });

  examId = '';
  committeeId = '';
  private destroy$ = new Subject<void>();

  constructor(
    private route: ActivatedRoute,
    private service: ExamCommitteeService,
    private subjectService: SubjectService,
    private permissions: MenuPermissionService,
    languageService: LanguageService
  ) {
    languageService.currentLanguage$.pipe(takeUntil(this.destroy$)).subscribe(l => this.lang.set(l));
  }

  ngOnInit(): void {
    const params = this.route.snapshot.paramMap;
    this.examId = params.get('examId') ?? params.get('id') ?? '';
    this.committeeId = params.get('committeeId') ?? '';
    this.isMine.set(!!this.route.snapshot.data['mine']);
    this.subjectService.getAll().pipe(catchError(() => of(null))).subscribe(r => this.subjects.set(r?.data ?? []));
    this.load();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  load(): void {
    this.isLoading.set(true);
    this.service.sheet(this.examId, this.committeeId).subscribe({
      next: sheet => {
        this.sheet.set(sheet);
        this.rows.set(Object.fromEntries(sheet.students.map(s => [s.studentId, {
          status: s.status, checkIn: this.time(s.checkInTime), checkOut: this.time(s.checkOutTime), notes: s.notes ?? ''
        }])));
        this.isLoading.set(false);
      },
      error: e => {
        this.errorKey.set(committeeErrorKey(e));
        this.isLoading.set(false);
      }
    });
  }

  subjectName(id: string): string {
    const subject = this.subjects().find(s => s.id === id);
    return subject ? this.name(subject) : '';
  }

  typeKey(type: number): string {
    return EXAM_TYPES.find(t => t.value === type)?.key ?? '';
  }

  isAway(status: ExamAttendanceStatus | null): boolean {
    return status === ExamAttendanceStatus.Absent || status === ExamAttendanceStatus.Excused;
  }

  set(studentId: string, change: Partial<Row>): void {
    this.rows.update(rows => {
      const row = { ...rows[studentId], ...change };
      // Absent / excused: no times
      if (this.isAway(row.status)) {
        row.checkIn = '';
        row.checkOut = '';
      }
      return { ...rows, [studentId]: row };
    });
  }

  /** Present now: the students without a status, with the time now */
  allPresent(): void {
    const now = new Date().toTimeString().substring(0, 5);
    this.rows.update(rows => Object.fromEntries(Object.entries(rows).map(([id, r]) =>
      [id, r.status ? r : { ...r, status: ExamAttendanceStatus.Present, checkIn: now }])));
  }

  /** Check-out now for the students who are in */
  allOut(): void {
    const now = new Date().toTimeString().substring(0, 5);
    this.rows.update(rows => Object.fromEntries(Object.entries(rows).map(([id, r]) =>
      [id, r.status && !this.isAway(r.status) && r.checkIn && !r.checkOut ? { ...r, checkOut: now } : r])));
  }

  save(): void {
    const rows = this.rows();
    const items: AttendanceItem[] = this.changed().map(s => {
      const r = rows[s.studentId];
      return { studentId: s.studentId, status: r.status!, checkInTime: toApiTime(r.checkIn), checkOutTime: toApiTime(r.checkOut), notes: r.notes.trim() || null };
    });
    if (items.length === 0) return;
    this.isSaving.set(true);
    this.errorKey.set(null);
    this.successKey.set(null);
    this.service.recordAttendance(this.examId, this.committeeId, items).subscribe({
      next: () => {
        this.isSaving.set(false);
        this.successKey.set('committees.attendanceSaved');
        this.load();
      },
      error: e => {
        this.isSaving.set(false);
        this.errorKey.set(committeeErrorKey(e));
      }
    });
  }

  name(item: { nameAr?: string | null; nameEn?: string | null } | null | undefined): string {
    if (!item) return '';
    return this.lang() === 'ar' ? item.nameAr || item.nameEn || '' : item.nameEn || item.nameAr || '';
  }

  time(value: string | null | undefined): string {
    return (value ?? '').substring(0, 5);
  }
}
