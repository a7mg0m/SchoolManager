import { Component, OnDestroy, computed, effect, signal, untracked, inject } from '@angular/core';
import { DialogService } from '../../core/dialog/dialog.service';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { AcademicContextService } from '../../core/services/academic-context.service';
import { ExamCommitteeService, committeeErrorKey } from '../../core/services/exam-committee.service';
import { GradeService } from '../../core/services/grade.service';
import { LanguageService } from '../../ThemeOptions/store/language.service';
import { Committee, SaveCommitteeRequest } from '../../core/models/exam-committee.model';
import { Grade } from '../../core/models/grade.model';
import { Stage } from '../../core/models/stage.model';

/** Exam committees of the academic year chosen in the header, and their seat numbers */
@Component({
  selector: 'app-committee-list',
  standalone: false,
  templateUrl: './committee-list.component.html'
})
export class CommitteeListComponent implements OnDestroy {
  private readonly dialog = inject(DialogService);

  readonly committees = signal<Committee[]>([]);
  readonly isLoading = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly successKey = signal<string | null>(null);
  readonly lang = signal('ar');
  readonly stages = signal<Stage[]>([]);
  readonly grades = signal<Grade[]>([]);
  readonly defaultSchool = signal<string | null>(null);

  // Add / edit
  readonly editing = signal<Committee | null | 'new'>(null);
  readonly formError = signal<string | null>(null);
  readonly isSaving = signal(false);
  form = { committeeNumber: '', location: '', schoolName: '', stageId: '', gradeId: '' };
  readonly formGrades = signal<Grade[]>([]);

  // Seat numbers
  seatStart: number | string | null = '';
  /** Optional: the last seat number that may be used */
  seatEnd: number | string | null = '';
  renumberAll = false;
  readonly isGenerating = signal(false);

  readonly totals = computed(() => ({
    students: this.committees().reduce((n, c) => n + c.studentCount, 0),
    seated: this.committees().reduce((n, c) => n + c.seatedCount, 0)
  }));

  private destroy$ = new Subject<void>();

  constructor(
    public academic: AcademicContextService,
    private service: ExamCommitteeService,
    private gradeService: GradeService,
    private translate: TranslateService,
    private router: Router,
    languageService: LanguageService
  ) {
    this.academic.load();
    languageService.currentLanguage$.pipe(takeUntil(this.destroy$)).subscribe(l => this.lang.set(l));
    this.gradeService.getActiveStages().subscribe({ next: r => this.stages.set(r.data ?? []) });
    this.gradeService.getAllGrades().subscribe({ next: r => this.grades.set(r.data ?? []) });
    this.service.defaultSchoolName().subscribe({ next: n => this.defaultSchool.set(n), error: () => {} });
    effect(() => {
      const year = this.academic.yearId();
      untracked(() => this.load(year));
    });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  load(year = this.academic.yearId()): void {
    this.committees.set([]);
    if (!year) return;
    this.isLoading.set(true);
    this.errorKey.set(null);
    this.service.getByYear(year).subscribe({
      next: list => {
        this.committees.set(list);
        this.isLoading.set(false);
      },
      error: e => {
        this.errorKey.set(committeeErrorKey(e));
        this.isLoading.set(false);
      }
    });
  }

  gradeName(id: string | null): string {
    const grade = this.grades().find(g => g.id === id);
    return grade ? this.name(grade) : '';
  }

  stageName(id: string | null): string {
    const stage = this.stages().find(s => s.id === id);
    return stage ? this.name(stage) : '';
  }

  open(committee: Committee | null): void {
    this.formError.set(null);
    this.successKey.set(null);
    const next = committee ? committee.committeeNumber : Math.max(0, ...this.committees().map(c => c.committeeNumber)) + 1;
    this.form = {
      committeeNumber: String(next),
      location: committee?.location ?? '',
      schoolName: committee?.schoolName ?? '',
      stageId: committee?.stageId ?? '',
      gradeId: committee?.gradeId ?? ''
    };
    this.stageChanged(this.form.stageId, false);
    this.editing.set(committee ?? 'new');
  }

  stageChanged(stageId: string, clearGrade = true): void {
    this.form.stageId = stageId;
    if (clearGrade) this.form.gradeId = '';
    this.formGrades.set(stageId ? this.grades().filter(g => g.stageId === stageId) : this.grades());
  }

  save(): void {
    const editing = this.editing();
    if (!editing || this.isSaving()) return;
    const request: SaveCommitteeRequest = {
      academicYearId: this.academic.yearId(),
      committeeNumber: Number(this.form.committeeNumber),
      location: this.form.location.trim() || null,
      schoolName: this.form.schoolName.trim() || null,
      stageId: this.form.stageId || null,
      gradeId: this.form.gradeId || null
    };
    this.isSaving.set(true);
    this.formError.set(null);
    const call = editing === 'new' ? this.service.create(request) : this.service.update(editing.id, request);
    call.subscribe({
      next: () => {
        this.isSaving.set(false);
        this.editing.set(null);
        this.successKey.set('committees.saved');
        this.load();
      },
      error: e => {
        this.isSaving.set(false);
        this.formError.set(committeeErrorKey(e));
      }
    });
  }

  async remove(committee: Committee): Promise<void> {
    if (!(await this.dialog.confirmKey('committees.confirmDelete', { number: committee.committeeNumber }, { tone: 'danger', confirmKey: 'common.delete' }))) return;
    this.service.delete(committee.id).subscribe({
      next: () => {
        this.successKey.set('committees.deleted');
        this.load();
      },
      error: e => this.errorKey.set(committeeErrorKey(e))
    });
  }

  openStudents(committee: Committee): void {
    this.router.navigate(['/exam/committees', committee.id]);
  }

  async generate(): Promise<void> {
    if (this.renumberAll && !(await this.dialog.confirmKey('committees.confirmRenumber', undefined, { tone: 'warning', confirmKey: 'committees.generate' }))) return;
    const start = String(this.seatStart ?? '').trim() ? Number(this.seatStart) : null;
    const end = String(this.seatEnd ?? '').trim() ? Number(this.seatEnd) : null;
    this.isGenerating.set(true);
    this.errorKey.set(null);
    this.successKey.set(null);
    this.service.generateSeats(this.academic.yearId(), start, this.renumberAll, end).subscribe({
      next: count => {
        this.isGenerating.set(false);
        this.successKey.set(count ? 'committees.seatsGenerated' : 'committees.seatsNothingToDo');
        this.load();
      },
      error: e => {
        this.isGenerating.set(false);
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
