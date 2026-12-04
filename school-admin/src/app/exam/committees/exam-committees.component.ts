import { Component, OnDestroy, OnInit, computed, signal, inject } from '@angular/core';
import { DialogService } from '../../core/dialog/dialog.service';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { Subject, forkJoin } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { ExamCommitteeService, committeeErrorKey } from '../../core/services/exam-committee.service';
import { ExamService } from '../../core/services/exam.service';
import { SubjectService } from '../../core/services/subject.service';
import { GradeService } from '../../core/services/grade.service';
import { LanguageService } from '../../ThemeOptions/store/language.service';
import { ExamCommitteeOverview, ExamCommittees, PersonOption, ProctorRole, ProctorType, isGradeWide } from '../../core/models/exam-committee.model';
import { EXAM_TYPES, Exam } from '../../core/models/exam.model';
import { Subject as SchoolSubject } from '../../core/models/subject.model';
import { Grade } from '../../core/models/grade.model';

/** The committees of one Midterm / Final exam: proctors (teachers or employees) and attendance */
@Component({
  selector: 'app-exam-committees',
  standalone: false,
  templateUrl: './exam-committees.component.html'
})
export class ExamCommitteesComponent implements OnInit, OnDestroy {
  private readonly dialog = inject(DialogService);

  readonly types = ProctorType;
  readonly roles = ProctorRole;
  readonly overview = signal<ExamCommittees | null>(null);
  readonly isLoading = signal(true);
  readonly isBusy = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly successKey = signal<string | null>(null);
  readonly successParams = signal<Record<string, unknown>>({});
  readonly lang = signal('ar');
  readonly subjects = signal<SchoolSubject[]>([]);
  readonly grades = signal<Grade[]>([]);
  readonly otherExams = signal<Exam[]>([]);

  // Adding a proctor: one form at a time
  readonly addingTo = signal<string | null>(null);
  readonly proctorType = signal<ProctorType>(ProctorType.Teacher);
  readonly people = signal<Record<number, PersonOption[]>>({});
  readonly personSearch = signal('');
  personId = '';
  role: ProctorRole = ProctorRole.Proctor;
  readonly visiblePeople = computed(() => {
    const term = this.personSearch().trim().toLowerCase();
    const list = this.people()[this.proctorType()] ?? [];
    return term ? list.filter(p => (p.nameAr + ' ' + p.nameEn).toLowerCase().includes(term)) : list;
  });
  copyFrom = '';

  private examId = '';
  private destroy$ = new Subject<void>();

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private service: ExamCommitteeService,
    private examService: ExamService,
    private subjectService: SubjectService,
    private gradeService: GradeService,
    private translate: TranslateService,
    languageService: LanguageService
  ) {
    languageService.currentLanguage$.pipe(takeUntil(this.destroy$)).subscribe(l => this.lang.set(l));
  }

  ngOnInit(): void {
    this.examId = this.route.snapshot.paramMap.get('id') ?? '';
    forkJoin({ subjects: this.subjectService.getAll(), grades: this.gradeService.getAllGrades(), exams: this.examService.getAll() }).subscribe({
      next: ({ subjects, grades, exams }) => {
        this.subjects.set(subjects.data ?? []);
        this.grades.set(grades.data ?? []);
        this.otherExams.set((exams.data ?? []).filter(e => e.id !== this.examId && isGradeWide(e.examType)));
      },
      error: () => {}
    });
    this.load();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  load(): void {
    this.service.examOverview(this.examId).subscribe({
      next: o => {
        this.overview.set(o);
        this.isLoading.set(false);
        this.otherExams.update(list => list.filter(e => e.academicYearId === o.academicYearId));
      },
      error: e => {
        this.errorKey.set(committeeErrorKey(e));
        this.isLoading.set(false);
      }
    });
  }

  subjectName(id: string | undefined): string {
    const subject = this.subjects().find(s => s.id === id);
    return subject ? this.name(subject) : '';
  }

  gradeName(id: string | undefined): string {
    const grade = this.grades().find(g => g.id === id);
    return grade ? this.name(grade) : '';
  }

  typeKey(type: number | undefined): string {
    return EXAM_TYPES.find(t => t.value === type)?.key ?? '';
  }

  examLabel(e: Exam): string {
    return this.subjectName(e.subjectId) + ' - ' + this.translate.instant(this.typeKey(e.examType)) + ' - ' + e.examDate + ' ' + this.time(e.startTime);
  }

  startAdding(committee: ExamCommitteeOverview): void {
    this.addingTo.set(committee.committeeId);
    this.personId = '';
    this.personSearch.set('');
    this.role = committee.proctors.some(p => p.role === ProctorRole.Head) ? ProctorRole.Proctor : ProctorRole.Head;
    this.chooseType(this.proctorType());
  }

  chooseType(type: ProctorType): void {
    this.proctorType.set(Number(type));
    this.personId = '';
    if (this.people()[type]) return;
    this.service.proctorOptions(type).subscribe({
      next: list => this.people.update(p => ({ ...p, [type]: list })),
      error: e => this.errorKey.set(committeeErrorKey(e))
    });
  }

  addProctor(): void {
    const committeeId = this.addingTo();
    if (!committeeId || !this.personId) return;
    this.run(this.service.addProctor(this.examId, committeeId, this.proctorType(), this.personId, Number(this.role)), 'committees.proctorAdded',
      () => this.addingTo.set(null));
  }

  async removeProctor(id: string): Promise<void> {
    if (!(await this.dialog.confirmKey('committees.confirmRemoveProctor', undefined, { tone: 'danger', confirmKey: 'committees.removeProctor' }))) return;
    this.run(this.service.removeProctor(id), 'committees.proctorRemoved');
  }

  copy(): void {
    if (!this.copyFrom) return;
    this.isBusy.set(true);
    this.errorKey.set(null);
    this.service.copyProctors(this.examId, this.copyFrom).subscribe({
      next: r => {
        this.isBusy.set(false);
        this.successParams.set({ copied: r.copied, skipped: r.skipped });
        this.successKey.set('committees.proctorsCopied');
        this.load();
      },
      error: e => {
        this.isBusy.set(false);
        this.errorKey.set(committeeErrorKey(e));
      }
    });
  }

  openSheet(committeeId: string): void {
    this.router.navigate(['/exam/exams', this.examId, 'committees', committeeId, 'attendance']);
  }

  private run(call: import('rxjs').Observable<unknown>, successKey: string, after?: () => void): void {
    this.isBusy.set(true);
    this.errorKey.set(null);
    this.successKey.set(null);
    this.successParams.set({});
    call.subscribe({
      next: () => {
        this.isBusy.set(false);
        this.successKey.set(successKey);
        after?.();
        this.load();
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
