import { Component, OnDestroy, OnInit, computed, signal, inject } from '@angular/core';
import { DialogService } from '../../core/dialog/dialog.service';
import { ActivatedRoute } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { ExamCommitteeService, committeeErrorKey } from '../../core/services/exam-committee.service';
import { GradeService } from '../../core/services/grade.service';
import { LanguageService } from '../../ThemeOptions/store/language.service';
import { CommitteeDetails, CommitteeStudent } from '../../core/models/exam-committee.model';
import { Grade } from '../../core/models/grade.model';

/** A committee's students and seat numbers; adding students of a grade */
@Component({
  selector: 'app-committee-details',
  standalone: false,
  templateUrl: './committee-details.component.html'
})
export class CommitteeDetailsComponent implements OnInit, OnDestroy {
  private readonly dialog = inject(DialogService);

  readonly committee = signal<CommitteeDetails | null>(null);
  readonly isLoading = signal(true);
  readonly isBusy = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly successKey = signal<string | null>(null);
  readonly lang = signal('ar');
  readonly grades = signal<Grade[]>([]);

  /** Seat numbers typed, by student */
  readonly seats = signal<Record<string, string>>({});
  readonly changedSeats = computed(() => {
    const typed = this.seats();
    return (this.committee()?.students ?? []).filter(s => (typed[s.studentId] ?? '') !== (s.seatNumber?.toString() ?? ''));
  });

  // Adding students
  readonly addGradeId = signal('');
  readonly candidates = signal<CommitteeStudent[]>([]);
  readonly candidateSearch = signal('');
  readonly chosen = signal<ReadonlySet<string>>(new Set());
  readonly loadingCandidates = signal(false);
  readonly visibleCandidates = computed(() => {
    const term = this.candidateSearch().trim().toLowerCase();
    return term ? this.candidates().filter(c => (c.nameAr + ' ' + c.nameEn).toLowerCase().includes(term)) : this.candidates();
  });
  readonly addGrades = computed(() => {
    const c = this.committee();
    if (!c) return [];
    if (c.gradeId) return this.grades().filter(g => g.id === c.gradeId);
    return c.stageId ? this.grades().filter(g => g.stageId === c.stageId) : this.grades();
  });

  private id = '';
  private destroy$ = new Subject<void>();

  constructor(
    private route: ActivatedRoute,
    private service: ExamCommitteeService,
    private gradeService: GradeService,
    private translate: TranslateService,
    languageService: LanguageService
  ) {
    languageService.currentLanguage$.pipe(takeUntil(this.destroy$)).subscribe(l => this.lang.set(l));
  }

  ngOnInit(): void {
    this.id = this.route.snapshot.paramMap.get('id') ?? '';
    this.gradeService.getAllGrades().subscribe({ next: r => this.grades.set(r.data ?? []) });
    this.load();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  load(): void {
    this.isLoading.set(true);
    this.service.get(this.id).subscribe({
      next: c => {
        this.committee.set(c);
        this.seats.set(Object.fromEntries(c.students.map(s => [s.studentId, s.seatNumber?.toString() ?? ''])));
        this.isLoading.set(false);
        if (c.gradeId && !this.addGradeId()) this.chooseGrade(c.gradeId);
      },
      error: e => {
        this.errorKey.set(committeeErrorKey(e));
        this.isLoading.set(false);
      }
    });
  }

  gradeName(id: string): string {
    const grade = this.grades().find(g => g.id === id);
    return grade ? this.name(grade) : '';
  }

  setSeat(studentId: string, value: string): void {
    this.seats.update(s => ({ ...s, [studentId]: value.trim() }));
  }

  // Seat numbers from … to …
  readonly rangeFrom = signal('');
  readonly rangeTo = signal('');
  readonly rangeError = signal<string | null>(null);
  readonly rangeSize = computed(() => {
    const from = Number(this.rangeFrom()), to = Number(this.rangeTo());
    return this.rangeFrom() && this.rangeTo() && Number.isInteger(from) && Number.isInteger(to) ? to - from + 1 : 0;
  });

  /** "From" typed: "to" follows (from + students - 1) until the user changes it */
  setRangeFrom(value: string): void {
    const previousAuto = this.autoTo(this.rangeFrom());
    this.rangeFrom.set(value.trim());
    if (!this.rangeTo() || this.rangeTo() === previousAuto) this.rangeTo.set(this.autoTo(value.trim()));
    this.rangeError.set(null);
  }

  private autoTo(from: string): string {
    const count = this.committee()?.students.length ?? 0;
    return from && Number.isInteger(Number(from)) && Number(from) > 0 && count ? String(Number(from) + count - 1) : '';
  }

  /** Fills the seat numbers of the committee's students, in the list order, from … to … (saved with "Save seat numbers") */
  fillRange(): void {
    const students = this.committee()?.students ?? [];
    const from = Number(this.rangeFrom()), to = Number(this.rangeTo());
    if (!Number.isInteger(from) || !Number.isInteger(to) || from < 1 || to < from) {
      this.rangeError.set('committees.rangeInvalid');
      return;
    }
    if (to - from + 1 < students.length) {
      this.rangeError.set('committees.rangeTooSmall');
      return;
    }
    this.rangeError.set(null);
    this.seats.set(Object.fromEntries(students.map((s, i) => [s.studentId, String(from + i)])));
  }

  saveSeats(): void {
    const c = this.committee();
    if (!c) return;
    const typed = this.seats();
    this.run(this.service.setSeats(c.academicYearId, this.changedSeats().map(s => ({
      studentId: s.studentId,
      seatNumber: typed[s.studentId] ? Number(typed[s.studentId]) : null
    }))), 'committees.seatsSaved');
  }

  async remove(student: CommitteeStudent): Promise<void> {
    if (!(await this.dialog.confirmKey('committees.confirmRemoveStudent', { name: this.name(student) }, { tone: 'danger', confirmKey: 'committees.removeStudent' }))) return;
    this.run(this.service.removeStudent(this.id, student.studentId), 'committees.studentRemoved');
  }

  chooseGrade(gradeId: string): void {
    this.addGradeId.set(gradeId);
    this.chosen.set(new Set());
    this.candidates.set([]);
    const c = this.committee();
    if (!gradeId || !c) return;
    this.loadingCandidates.set(true);
    this.service.candidates(c.academicYearId, gradeId).subscribe({
      next: list => {
        this.candidates.set(list);
        this.loadingCandidates.set(false);
      },
      error: e => {
        this.errorKey.set(committeeErrorKey(e));
        this.loadingCandidates.set(false);
      }
    });
  }

  toggle(id: string): void {
    this.chosen.update(set => {
      const next = new Set(set);
      if (!next.delete(id)) next.add(id);
      return next;
    });
  }

  /** How many students to choose from the top of the list (the committee's size) */
  readonly chooseCount = signal('');
  readonly chooseCountNote = signal<{ key: string; params: Record<string, unknown> } | null>(null);

  /** Chooses the first N students of the list (as shown, after the search); the user then presses Add */
  chooseFirst(): void {
    const count = Math.floor(Number(this.chooseCount()));
    const list = this.visibleCandidates();
    if (!Number.isFinite(count) || count < 1) {
      this.chooseCountNote.set({ key: 'committees.chooseCountInvalid', params: {} });
      return;
    }
    this.chosen.set(new Set(list.slice(0, count).map(c => c.studentId)));
    this.chooseCountNote.set(count > list.length ? { key: 'committees.chooseCountTooMany', params: { count, available: list.length } } : null);
  }

  chooseAllVisible(): void {
    this.chosen.set(new Set(this.visibleCandidates().map(c => c.studentId)));
  }

  addChosen(): void {
    const ids = [...this.chosen()];
    if (ids.length === 0) return;
    this.run(this.service.addStudents(this.id, ids), 'committees.studentsAdded', () => this.chooseGrade(this.addGradeId()));
  }

  private run(call: import('rxjs').Observable<unknown>, successKey: string, after?: () => void): void {
    this.isBusy.set(true);
    this.errorKey.set(null);
    this.successKey.set(null);
    call.subscribe({
      next: () => {
        this.isBusy.set(false);
        this.successKey.set(successKey);
        this.load();
        after?.();
      },
      error: e => {
        this.isBusy.set(false);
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
