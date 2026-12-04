import { Component, OnInit, OnDestroy, signal, computed, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { DialogService } from '../../core/dialog/dialog.service';
import { AcademicContextService } from '../../core/services/academic-context.service';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, forkJoin } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { StudentFeeService } from '../../core/services/student-fee.service';
import { StudentService } from '../../core/services/student.service';
import { FeeService } from '../../core/services/fee.service';
import { GradeService } from '../../core/services/grade.service';
import { LanguageService } from '../../ThemeOptions/store/language.service';
import { Student } from '../../core/models/student.model';
import { Fee, FEE_TYPES, FeeType } from '../../core/models/fee.model';
import { StudentFee } from '../../core/models/student-fee.model';
import { Stage } from '../../core/models/stage.model';
import { Grade } from '../../core/models/grade.model';

@Component({
  selector: 'app-student-fee-assign',
  standalone: false,
  styleUrl: './student-fee-assign.component.scss',
  templateUrl: './student-fee-assign.component.html',
})
export class StudentFeeAssignComponent implements OnInit, OnDestroy {
  // Lookups
  stages = signal<Stage[]>([]);
  grades = signal<Grade[]>([]);
  students = signal<Student[]>([]);
  fees = signal<Fee[]>([]);
  existingStudentFees = signal<StudentFee[]>([]);
  currentLanguage = signal<string>('en');

  // State
  isLoading = signal(false);
  isSaving = signal(false);
  errorMessage = signal<string | null>(null);
  successMessage = signal<string | null>(null);

  // Selections
  stageId = signal('');
  gradeId = signal('');
  studentSearch = signal('');
  selectedStudentIds = signal<Set<string>>(new Set());
  selectedFeeIds = signal<Set<string>>(new Set());
  /** What was typed in the discount box, and whether it is an amount or a percentage */
  discountValue = signal<number>(0);
  discountMode = signal<'amount' | 'percent'>('amount');
  dueDate = signal<string>('');
  submitted = signal(false);

  readonly feeTypes = FEE_TYPES;

  stageGrades = computed(() =>
    this.stageId() ? this.grades().filter(g => g.stageId === this.stageId() && g.isActive) : []
  );

  /** Active students of the selected grade */
  /** Active students of the selected grade */
  allGradeStudents = computed(() =>
    this.students()
      .filter(s => s.gradeId === this.gradeId() && s.isActive !== false)
      .sort((a, b) => this.studentName(a).localeCompare(this.studentName(b)))
  );

  /** ...without those who already have every fee of the grade this year */
  gradeStudents = computed(() =>
    this.gradeFees().length === 0 ? this.allGradeStudents() : this.allGradeStudents().filter(s => this.missingFees(s.id).length > 0)
  );

  /** Students hidden because they already have every fee */
  completeStudents = computed(() => this.allGradeStudents().length - this.gradeStudents().length);

  visibleStudents = computed(() => {
    const term = this.studentSearch().trim().toLowerCase();
    const filter = this.studentFilter();
    return this.gradeStudents().filter(s =>
      this.matchesFilter(s, filter) &&
      (!term || `${s.fullNameAr} ${s.fullNameEn} ${s.nationalId}`.toLowerCase().includes(term))
    );
  });

  /** Fees defined for the selected grade, mandatory first */
  gradeFees = computed(() =>
    this.fees()
      .filter(f => f.gradeId === this.gradeId())
      // Fees of the header's academic year (and those saved without a year)
      .filter(f => !this.academic.yearId() || !f.academicYearId || f.academicYearId === this.academic.yearId())
      .sort((a, b) => Number(b.isMandatory) - Number(a.isMandatory) || a.name.localeCompare(b.name))
  );

  /** The fees at least one student still needs (the selected students; before any is chosen, the grade's) */
  availableFees = computed(() => {
    const selected = this.selectedStudentIds();
    const ids = selected.size > 0 ? [...selected] : this.gradeStudents().map(s => s.id);
    return this.gradeFees().filter(f => ids.some(id => !this.assignedFeeIds().get(id)?.has(f.id)));
  });

  selectedFees = computed(() => this.availableFees().filter(f => this.selectedFeeIds().has(f.id)));

  /** Fee ids each student already has this year (from the fee lines of their student fees) */
  assignedFeeIds = computed(() => {
    const map = new Map<string, Set<string>>();
    const yearId = this.academic.yearId();
    for (const sf of this.existingStudentFees()) {
      if (yearId && sf.academicYearId !== yearId) continue;
      const set = map.get(sf.studentId) ?? new Set<string>();
      (sf.feeIds ?? []).forEach(id => set.add(id));
      map.set(sf.studentId, set);
    }
    return map;
  });

  /** The grade's fees a student does not have yet */
  missingFees(studentId: string): Fee[] {
    const has = this.assignedFeeIds().get(studentId);
    return this.gradeFees().filter(f => !has?.has(f.id));
  }

  /** How many of the grade's fees the student already has (shown on the student) */
  assignedOfGrade(studentId: string): number {
    return this.gradeFees().length - this.missingFees(studentId).length;
  }

  /** Each selected student's total: only the selected fees they do not have yet */
  perStudentTotals = computed(() => {
    const fees = this.selectedFees();
    return [...this.selectedStudentIds()].map(id => {
      const has = this.assignedFeeIds().get(id);
      return fees.filter(f => !has?.has(f.id)).reduce((sum, f) => sum + f.amount, 0);
    }).filter(total => total > 0);
  });

  /** Currencies of the selected fees – the API requires exactly one */
  selectedCurrencies = computed(() => [...new Set(this.selectedFees().map(f => f.currency.toUpperCase()))]);
  currency = computed(() => this.selectedCurrencies()[0] ?? '');
  hasCurrencyMismatch = computed(() => this.selectedCurrencies().length > 1);

  totalPerStudent = computed(() => this.selectedFees().reduce((sum, f) => sum + f.amount, 0));

  /** One student's discount for their own total */
  private discountFor(total: number): number {
    const value = this.discountValue() || 0;
    return this.discountMode() === 'percent' ? Math.round(total * value) / 100 : Math.min(value, total);
  }
  /** The discount per student as an amount */
  discount = computed(() => {
    const value = this.discountValue() || 0;
    return this.discountMode() === 'percent' ? Math.round(this.totalPerStudent() * value) / 100 : value;
  });
  netPerStudent = computed(() => Math.max(this.totalPerStudent() - (this.discount() || 0), 0));
  /** All the selected students together (each with their own fees and discount) */
  grandTotal = computed(() => this.perStudentTotals().reduce((sum, total) => sum + total - this.discountFor(total), 0));

  /** Students who will get a new student fee (those still missing a selected fee) */
  receivingCount = computed(() => this.perStudentTotals().length);

  /** "1,500.00 EGP" or "300.00 – 1,500.00 EGP" when the students get different fees */
  perStudentText(net = false): string {
    const totals = this.perStudentTotals().map(t => (net ? t - this.discountFor(t) : t));
    if (totals.length === 0) return this.formatAmount(net ? this.netPerStudent() : this.totalPerStudent(), this.currency());
    const min = Math.min(...totals), max = Math.max(...totals);
    return min === max ? this.formatAmount(min, this.currency()) : `${this.formatAmount(min)} – ${this.formatAmount(max, this.currency())}`;
  }

  /** How many student-fee records each student already has (to warn about duplicates) */
  existingCountByStudent = computed(() => {
    const map = new Map<string, number>();
    const yearId = this.academic.yearId();
    for (const sf of this.existingStudentFees()) {
      // Fees already assigned in the header's academic year only
      if (yearId && sf.academicYearId !== yearId) continue;
      map.set(sf.studentId, (map.get(sf.studentId) || 0) + 1);
    }
    return map;
  });

  allVisibleSelected = computed(() => {
    const visible = this.visibleStudents();
    return visible.length > 0 && visible.every(s => this.selectedStudentIds().has(s.id));
  });

  // Validation
  discountError = computed<string | null>(() => {
    const d = this.discount();
    if (d === null || d === undefined || isNaN(d)) return null;
    if (d < 0) return 'studentFees.assign.discountNegative';
    if (this.discountMode() === 'percent' && this.discountValue() > 100) return 'studentFees.assign.discountTooHigh';
    if (d > this.totalPerStudent() && this.totalPerStudent() > 0) return 'studentFees.assign.discountTooHigh';
    return null;
  });

  canSubmit = computed(() =>
    !!this.gradeId() &&
    this.selectedStudentIds().size > 0 &&
    this.selectedFees().length > 0 &&
    !this.hasCurrencyMismatch() &&
    this.totalPerStudent() > 0 &&
    !this.discountError() &&
    !!this.dueDate() &&
    !this.isSaving()
  );

  private readonly dialog = inject(DialogService);
  private readonly translate = inject(TranslateService);

  /** Students list filter: everyone, those without fees this year, those who have some */
  readonly studentFilter = signal<'all' | 'new' | 'assigned'>('all');
  readonly studentFilters = [
    { value: 'all' as const, key: 'studentFees.assign.filterAll' },
    { value: 'new' as const, key: 'studentFees.assign.filterNew' },
    { value: 'assigned' as const, key: 'studentFees.assign.filterAssigned' }
  ];

  /** Active students per grade (for the grade buttons) */
  readonly gradeStudentCount = computed(() => {
    const map = new Map<string, number>();
    for (const s of this.students()) if (s.isActive !== false) map.set(s.gradeId, (map.get(s.gradeId) || 0) + 1);
    return map;
  });

  readonly gradeName = computed(() => {
    const g = this.grades().find(x => x.id === this.gradeId());
    return g ? this.getName(g) : '';
  });

  /** Selected students who already have fees this year (a warning, and asked before saving) */
  readonly alreadyAssignedSelected = computed(() =>
    [...this.selectedStudentIds()].filter(id => this.selectedFees().some(f => this.assignedFeeIds().get(id)?.has(f.id))).length);

  /** The four steps, with what was chosen so far */
  readonly steps = computed(() => {
    const grade = !!this.gradeId();
    const students = this.selectedStudentIds().size > 0;
    const fees = this.selectedFees().length > 0 && !this.hasCurrencyMismatch();
    const details = !!this.dueDate() && !this.discountError();
    const list = [
      { key: 'studentFees.assign.stepGrade', done: grade, detail: this.gradeName() },
      { key: 'studentFees.assign.stepStudents', done: students, detail: students ? String(this.selectedStudentIds().size) : '' },
      { key: 'studentFees.assign.stepFees', done: fees, detail: fees ? this.formatAmount(this.totalPerStudent(), this.currency()) : '' },
      { key: 'studentFees.assign.stepDetails', done: grade && details, detail: this.dueDate() }
    ];
    const current = list.findIndex(s => !s.done);
    return list.map((s, i) => ({ ...s, current: i === current }));
  });

  /** What is still missing before assigning (shown under the button) */
  readonly missingStep = computed<string | null>(() => {
    if (!this.gradeId()) return 'studentFees.assign.needGrade';
    if (this.selectedStudentIds().size === 0) return 'studentFees.assign.studentsRequired';
    if (this.selectedFees().length === 0) return 'studentFees.assign.feesRequired';
    if (this.hasCurrencyMismatch()) return 'studentFees.assign.currencyMismatch';
    if (!this.dueDate()) return 'studentFees.assign.needDueDate';
    return null;
  });

  /** Quick due dates */
  readonly duePresets = [
    { key: 'studentFees.assign.dueTwoWeeks', date: () => this.isoDate(this.addDays(14)) },
    { key: 'studentFees.assign.dueMonth', date: () => this.isoDate(this.addMonths(1)) },
    { key: 'studentFees.assign.dueMonthEnd', date: () => { const d = new Date(); return this.isoDate(new Date(d.getFullYear(), d.getMonth() + 1, 0)); } }
  ];

  private destroy$ = new Subject<void>();
  /** Student pre-selected from the query string (?studentId=...) */
  private presetStudentId: string | null = null;

  constructor(
    private studentFeeService: StudentFeeService,
    private studentService: StudentService,
    private feeService: FeeService,
    private gradeService: GradeService,
    private languageService: LanguageService,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    public academic: AcademicContextService
  ) {
    this.academic.load();
  }

  ngOnInit(): void {
    this.languageService.currentLanguage$
      .pipe(takeUntil(this.destroy$))
      .subscribe(language => this.currentLanguage.set(language));

    this.presetStudentId = this.activatedRoute.snapshot.queryParamMap.get('studentId');
    this.dueDate.set(this.defaultDueDate());
    this.loadData();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private loadData(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    forkJoin({
      stages: this.gradeService.getActiveStages(),
      grades: this.gradeService.getAllGrades(),
      students: this.studentService.getAll(),
      fees: this.feeService.getAll(),
      studentFees: this.studentFeeService.getAll()
    })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (res) => {
          this.stages.set(res.stages.data || []);
          this.grades.set(res.grades.data || []);
          this.students.set(res.students.data || []);
          this.fees.set(res.fees.data || []);
          this.existingStudentFees.set(res.studentFees.data || []);
          this.applyPresetStudent();
          this.isLoading.set(false);
        },
        error: (error) => {
          console.error('Error loading assign data:', error);
          this.errorMessage.set('Failed to load students and fees. Please try again.');
          this.isLoading.set(false);
        }
      });
  }

  /** Coming from a student's fee page: select their stage, grade and the student */
  private applyPresetStudent(): void {
    const student = this.presetStudentId ? this.students().find(s => s.id === this.presetStudentId) : undefined;
    if (!student) {
      // From the fees page: ?gradeId= chooses the grade (and its stage)
      const gradeId = this.activatedRoute.snapshot.queryParamMap.get('gradeId');
      const grade = gradeId ? this.grades().find(g => g.id === gradeId) : undefined;
      if (grade) {
        this.stageId.set(grade.stageId);
        this.selectGrade(grade.id);
      }
      return;
    }
    const grade = this.grades().find(g => g.id === student.gradeId);
    this.stageId.set(student.stageId || grade?.stageId || '');
    this.selectGrade(student.gradeId);
    this.selectedStudentIds.set(new Set([student.id]));
  }

  // ---------------------------------------------------------------------------
  // Selection handlers
  // ---------------------------------------------------------------------------

  onStageChange(event: Event): void {
    this.stageId.set((event.target as HTMLSelectElement).value);
    this.selectGrade('');
  }

  onGradeChange(event: Event): void {
    this.selectGrade((event.target as HTMLSelectElement).value);
  }

  /** Changing grade resets students and pre-selects the grade's mandatory fees */
  private selectGrade(gradeId: string): void {
    this.gradeId.set(gradeId);
    this.studentSearch.set('');
    this.selectedStudentIds.set(new Set());
    this.selectedFeeIds.set(new Set(this.gradeFees().filter(f => f.isMandatory).map(f => f.id)));
    this.discountValue.set(0);
  }

  selectGradeButton(gradeId: string): void {
    if (gradeId !== this.gradeId()) this.selectGrade(gradeId);
  }

  filterCount(filter: 'all' | 'new' | 'assigned'): number {
    return this.gradeStudents().filter(s => this.matchesFilter(s, filter)).length;
  }

  private matchesFilter(s: Student, filter: 'all' | 'new' | 'assigned'): boolean {
    const has = this.existingCountByStudent().has(s.id);
    return filter === 'all' || (filter === 'new' ? !has : has);
  }

  selectMandatoryFees(): void {
    this.selectedFeeIds.set(new Set(this.gradeFees().filter(f => f.isMandatory).map(f => f.id)));
  }

  selectAllFees(): void {
    this.selectedFeeIds.set(new Set(this.gradeFees().map(f => f.id)));
  }

  setDiscountMode(mode: 'amount' | 'percent'): void {
    if (mode === this.discountMode()) return;
    this.discountMode.set(mode);
    this.discountValue.set(0);
  }

  onStudentSearch(event: Event): void {
    this.studentSearch.set((event.target as HTMLInputElement).value);
  }

  toggleStudent(id: string): void {
    this.selectedStudentIds.update(set => {
      const next = new Set(set);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
  }

  toggleAllVisible(): void {
    // (students who already have every fee are not listed)
    const visibleIds = this.visibleStudents().map(s => s.id);
    const selectAll = !this.allVisibleSelected();
    this.selectedStudentIds.update(set => {
      const next = new Set(set);
      visibleIds.forEach(id => (selectAll ? next.add(id) : next.delete(id)));
      return next;
    });
  }

  toggleFee(id: string): void {
    this.selectedFeeIds.update(set => {
      const next = new Set(set);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
  }

  onDiscountChange(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.discountValue.set(value === '' ? 0 : Number(value));
  }

  onDueDateChange(event: Event): void {
    this.dueDate.set((event.target as HTMLInputElement).value);
  }

  // ---------------------------------------------------------------------------
  // Submit
  // ---------------------------------------------------------------------------

  async onSubmit(): Promise<void> {
    this.submitted.set(true);
    if (!this.canSubmit()) return;
    

    this.isSaving.set(true);
    this.errorMessage.set(null);

    this.studentFeeService
      .assign({
        studentIds: [...this.selectedStudentIds()],
        feeIds: this.selectedFees().map(f => f.id),
        discountAmount: this.discountMode() === 'amount' ? this.discount() || 0 : 0,
        discountPercent: this.discountMode() === 'percent' ? this.discountValue() || 0 : null,
        dueDate: `${this.dueDate()}T00:00:00`,
        academicYearId: this.academic.yearId() || null
      })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (response) => {
          if (response.status === 200) {
            this.successMessage.set(response.message || 'Fees assigned successfully');
            this.isSaving.set(false);
            setTimeout(() => this.navigateBack(), 1000);
          } else {
            // Domain validation errors come back as status 400 with a message
            this.errorMessage.set(response.message || 'Failed to assign fees');
            this.isSaving.set(false);
          }
        },
        error: (error) => {
          console.error('Error assigning fees:', error);
          this.errorMessage.set('Failed to assign fees. Please try again.');
          this.isSaving.set(false);
        }
      });
  }

  navigateBack(): void {
    if (this.presetStudentId) {
      this.router.navigate(['/financial/student-fees/student', this.presetStudentId]);
    } else {
      this.router.navigate(['/financial/student-fees']);
    }
  }

  navigateToFees(): void {
    this.router.navigate(['/financial/fees/save'], { queryParams: { gradeId: this.gradeId() } });
  }

  // ---------------------------------------------------------------------------
  // Display helpers
  // ---------------------------------------------------------------------------

  getName(item: { nameAr?: string; nameEn?: string }): string {
    return this.currentLanguage() === 'ar' ? (item.nameAr || item.nameEn) : (item.nameEn || item.nameAr);
  }

  studentName(s: Student): string {
    return this.currentLanguage() === 'ar' ? (s.fullNameAr || s.fullNameEn) : (s.fullNameEn || s.fullNameAr);
  }

  initials(s: Student): string {
    const words = this.studentName(s).trim().split(/\s+/).filter(Boolean);
    return words.slice(0, 2).map(w => w.charAt(0)).join(' ');
  }

  feeIcon(fee: Fee): string {
    switch (fee.type) {
      case FeeType.Tuition: return 'pe-7s-study';
      case FeeType.Transportation: return 'pe-7s-car';
      case FeeType.Books: return 'pe-7s-notebook';
      case FeeType.Uniform: return 'pe-7s-shopbag';
      case FeeType.Activity: return 'pe-7s-ball';
      case FeeType.Registration: return 'pe-7s-id';
      default: return 'pe-7s-cash';
    }
  }

  private addDays(days: number): Date {
    const d = new Date();
    d.setDate(d.getDate() + days);
    return d;
  }

  private addMonths(months: number): Date {
    const d = new Date();
    d.setMonth(d.getMonth() + months);
    return d;
  }

  private isoDate(d: Date): string {
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  }

  typeKey(fee: Fee): string {
    return this.feeTypes.find(t => t.value === fee.type)?.key ?? 'fees.types.other';
  }

  formatAmount(amount: number, currency?: string): string {
    const formatted = (amount ?? 0).toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    return currency ? `${formatted} ${currency}` : formatted;
  }

  /** Default due date: one month from today */
  private defaultDueDate(): string {
    const d = new Date();
    d.setMonth(d.getMonth() + 1);
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  }
}
