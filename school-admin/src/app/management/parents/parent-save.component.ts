import { Component, OnInit, OnDestroy, signal, computed, effect } from '@angular/core';
import { AcademicContextService } from '../../core/services/academic-context.service';
import {
  AbstractControl,
  FormArray,
  FormBuilder,
  FormGroup,
  ValidationErrors,
  ValidatorFn,
  Validators
} from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { NgbModal } from '@ng-bootstrap/ng-bootstrap';
import { TranslateService } from '@ngx-translate/core';
import { ParentService } from '../../core/services/parent.service';
import { AcademicYearService } from '../../core/services/academic-year.service';
import { GradeService } from '../../core/services/grade.service';
import { StageService } from '../../core/services/stage.service';
import { SectionService } from '../../core/services/section.service';
import {
  Parent,
  ParentStudent,
  ParentStudentDto,
  CreateParentRequest,
  UpdateParentRequest,
  ParentSingleResponse
} from '../../core/models/parent.model';
import { AcademicYear } from '../../core/models/academic-year.model';
import { Grade } from '../../core/models/grade.model';
import { Stage } from '../../core/models/stage.model';
import { Section } from '../../core/models/section.model';
import { LanguageService } from '../../ThemeOptions/store/language.service';
import {
  FAMILY_DOCUMENT_LABELS,
  FamilyDocument,
  FamilyDocumentService,
  FamilyDocumentType,
  familyDocumentErrorKey
} from '../../core/services/family-document.service';
import { Subject, firstValueFrom, forkJoin, of } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

type Gender = 'Male' | 'Female';

/** A file chosen for a parent / student that is not saved yet (nationalId: the new student's, null for the parent) */
interface WaitingFile {
  type: FamilyDocumentType;
  file: File;
  nationalId: string | null;
  ownerName: string;
}

/** confirmPassword must equal password (only checked when a password is typed) */
const passwordsMatch: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const password = group.get('password')?.value || '';
  const confirm = group.get('confirmPassword')?.value || '';
  return password && password !== confirm ? { passwordMismatch: true } : null;
};

/** Error keys returned by the API for the parent's login, with their translation */
const ACCOUNT_ERROR_KEYS: Record<string, string> = {
  LoginNameRequired: 'parents.loginNameRequired',
  LoginNameTooShort: 'parents.loginNameMinLength',
  LoginNameTooLong: 'parents.loginNameMaxLength',
  LoginNameExists: 'parents.loginNameExists',
  PasswordRequired: 'parents.passwordRequired',
  PasswordTooShort: 'parents.passwordMinLength',
  StudentLoginNameTooShort: 'parents.studentAccount.loginNameMinLength',
  StudentLoginNameTooLong: 'parents.loginNameMaxLength',
  StudentLoginNameExists: 'parents.studentAccount.loginNameExists',
  StudentPasswordRequired: 'parents.studentAccount.passwordRequired',
  StudentPasswordTooShort: 'parents.passwordMinLength'
};

/** A student's own login: a new one needs a password */
const studentPasswordNeeded: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const login = (group.get('loginName')?.value ?? '').trim();
  const had = !!group.get('hadLogin')?.value;
  return login && !had && !group.get('password')?.value ? { studentPasswordRequired: true } : null;
};

/**
 * FormArray validator: national IDs must be unique among the parent's students
 * (the backend has a unique index on Student.NationalId)
 */
function uniqueNationalIds(control: AbstractControl): ValidationErrors | null {
  const groups = (control as FormArray).controls as FormGroup[];
  const seen = new Map<string, number>();
  const duplicates: number[] = [];

  groups.forEach((group, index) => {
    const value = String(group.getRawValue().nationalId ?? '').trim().toLowerCase();
    if (!value) {
      return;
    }
    if (seen.has(value)) {
      duplicates.push(seen.get(value)!, index);
    } else {
      seen.set(value, index);
    }
  });

  return duplicates.length ? { duplicateNationalId: [...new Set(duplicates)] } : null;
}

@Component({
  selector: 'app-parent-save',
  standalone: false,
  styleUrl: './parent-save.component.scss',
  templateUrl: './parent-save.component.html',
})
export class ParentSaveComponent implements OnInit, OnDestroy {
  form!: FormGroup;
  isLoading = signal(false);
  isSaving = signal(false);
  errorMessage = signal<string | null>(null);
  successMessage = signal<string | null>(null);
  isEditMode = signal(false);
  currentLanguage = signal<string>('en');
  parentId: string | null = null;
  showPassword = signal(false);

  readonly loginNameMinLength = 3;
  readonly loginNameMaxLength = 100;
  readonly passwordMinLength = 6;

  readonly genders: Gender[] = ['Male', 'Female'];
  /** Latest allowed date of birth (today), ISO yyyy-MM-dd */
  readonly maxDateOfBirth = new Date().toISOString().substring(0, 10);

  // Reference data
  academicYears = signal<AcademicYear[]>([]);
  private stages = signal<Stage[]>([]);
  private grades = signal<Grade[]>([]);
  private sections = signal<Section[]>([]);
  /** Stages/grades already used by loaded students (kept in the dropdowns even if now inactive) */
  private keptStageIds = signal<Set<string>>(new Set());
  private keptGradeIds = signal<Set<string>>(new Set());

  /** Grade lookup by ID */
  private gradeMap = computed(() => new Map(this.grades().map(g => [g.id, g])));

  /**
   * Active stages, plus stages already used by existing students
   */
  stageOptions = computed(() => {
    const keep = this.keptStageIds();
    return this.stages().filter(s => s.isActive || keep.has(s.id));
  });

  /** Usable grades (active, or already used by existing students) indexed by stage ID */
  private gradesByStage = computed(() => {
    const keep = this.keptGradeIds();
    const map = new Map<string, Grade[]>();
    for (const grade of this.grades()) {
      if (!grade.isActive && !keep.has(grade.id)) {
        continue;
      }
      if (!map.has(grade.stageId)) {
        map.set(grade.stageId, []);
      }
      map.get(grade.stageId)!.push(grade);
    }
    return map;
  });

  /** Sections indexed by grade ID */
  private sectionsByGrade = computed(() => {
    const map = new Map<string, Section[]>();
    for (const section of this.sections()) {
      if (!map.has(section.gradeId)) {
        map.set(section.gradeId, []);
      }
      map.get(section.gradeId)!.push(section);
    }
    return map;
  });

  /** Academic year for new students: the one chosen in the header (else the first active one) */
  private defaultAcademicYearId = computed(() =>
    this.academic.yearId() || this.academicYears().find(a => a.isActive)?.id || '');

  private readonly emptyGuid = '00000000-0000-0000-0000-000000000000';

  // Documents: saved owners upload straight away, files of new owners wait for the save
  readonly docTypes = FamilyDocumentType;
  documents = signal<FamilyDocument[]>([]);
  /** false while the saved documents are not known: nothing can be replaced by mistake */
  documentsReady = signal(false);
  documentsErrorKey = signal<string | null>(null);
  /** Files that could not be uploaded after the save (the parent and students are saved) */
  uploadFailures = signal<string[]>([]);
  isUploading = signal(false);
  private chosenFiles = new Map<AbstractControl, Map<FamilyDocumentType, File>>();
  private waitingFiles: WaitingFile[] = [];
  private savedParentId: string | null = null;

  // Subject for cleanup
  private destroy$ = new Subject<void>();

  constructor(
    private formBuilder: FormBuilder,
    private parentService: ParentService,
    private academicYearService: AcademicYearService,
    private gradeService: GradeService,
    private stageService: StageService,
    private sectionService: SectionService,
    private languageService: LanguageService,
    private translate: TranslateService,
    private modalService: NgbModal,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    private documentService: FamilyDocumentService,
    public academic: AcademicContextService
  ) {
    this.academic.load();
    // Students not saved yet follow the header's academic year
    effect(() => {
      const yearId = this.defaultAcademicYearId();
      if (!this.form) return;
      for (const group of this.studentsArray.controls) {
        if (!group.get('id')?.value) group.get('academicYearId')?.setValue(yearId, { emitEvent: false });
      }
    });
  }

  ngOnInit(): void {
    // Edit mode first: the password is required only when adding a parent
    this.parentId = this.activatedRoute.snapshot.paramMap.get('id');
    this.isEditMode.set(!!this.parentId);
    this.initializeForm();

    this.languageService.currentLanguage$
      .pipe(takeUntil(this.destroy$))
      .subscribe((language) => this.currentLanguage.set(language));

    this.loadData();
    this.loadDocuments();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  get studentsArray(): FormArray {
    return this.form.get('students') as FormArray;
  }

  studentGroup(index: number): FormGroup {
    return this.studentsArray.at(index) as FormGroup;
  }

  /**
   * Initialize the parent form (lengths mirror the backend EF configuration)
   */
  private initializeForm(): void {
    // Password: required on create, optional on edit (empty = keep the current one)
    const passwordValidators = this.isEditMode()
      ? [Validators.minLength(this.passwordMinLength)]
      : [Validators.required, Validators.minLength(this.passwordMinLength)];

    this.form = this.formBuilder.group({
      fullNameAr: ['', [Validators.required, Validators.maxLength(200)]],
      fullNameEn: ['', [Validators.required, Validators.maxLength(200)]],
      phoneNumber: ['', [Validators.required, Validators.maxLength(50)]],
      email: ['', [Validators.email, Validators.maxLength(256)]],
      address: ['', [Validators.required, Validators.maxLength(500)]],
      // Login account of the parent (created / updated in the Identity service)
      loginName: ['', [
        Validators.required,
        Validators.minLength(this.loginNameMinLength),
        Validators.maxLength(this.loginNameMaxLength)
      ]],
      password: ['', passwordValidators],
      confirmPassword: [''],
      students: this.formBuilder.array([], uniqueNationalIds)
    }, { validators: passwordsMatch });
  }

  /**
   * Build a student form group. Existing students (with an ID) keep their ID, and
   * date of birth / national ID / gender are locked because the backend does not update them.
   * Stage is UI-only (the backend stores only the grade): it is derived from the student's grade.
   */
  private createStudentGroup(student?: Partial<ParentStudent>): FormGroup {
    const gradeId = student?.gradeId ?? '';
    const stageId = gradeId ? this.gradeMap().get(gradeId)?.stageId ?? '' : '';
    const group = this.formBuilder.group({
      id: [student?.id ?? null],
      fullNameAr: [student?.fullNameAr ?? '', [Validators.required, Validators.maxLength(200)]],
      fullNameEn: [student?.fullNameEn ?? '', [Validators.required, Validators.maxLength(200)]],
      dateOfBirth: [student?.dateOfBirth ? student.dateOfBirth.substring(0, 10) : '', Validators.required],
      nationalId: [student?.nationalId ?? '', [Validators.required, Validators.maxLength(50)]],
      gender: [student?.gender ?? '', Validators.required],
      // Not asked for a student (a child); an existing student's values are kept as they are
      phoneNumber: [student?.phoneNumber ?? ''],
      email: [student?.email ?? ''],
      address: [student?.address ?? '', [Validators.required, Validators.maxLength(500)]],
      // New students: the header's academic year; saved students keep theirs (not edited here)
      academicYearId: [{ value: student?.academicYearId ?? '', disabled: true }, Validators.required],
      stageId: [stageId, Validators.required],
      gradeId: [{ value: gradeId, disabled: !stageId }, Validators.required],
      // Optional: a student can be registered before being placed in a class
      sectionId: [{ value: student?.sectionId ?? '', disabled: !gradeId }],
      // The student's own login (parent app), optional
      loginName: [student?.loginName ?? '', [Validators.minLength(this.loginNameMinLength), Validators.maxLength(this.loginNameMaxLength)]],
      password: ['', [Validators.minLength(this.passwordMinLength)]],
      hadLogin: [!!student?.loginName]
    }, { validators: studentPasswordNeeded });

    if (student?.id) {
      ['dateOfBirth', 'nationalId', 'gender'].forEach(f => group.get(f)!.disable({ emitEvent: false }));
    }

    // Stage drives the grade list: enable the grade and drop a grade from another stage
    group.get('stageId')!.valueChanges
      .pipe(takeUntil(this.destroy$))
      .subscribe((newStageId: string) => {
        const gradeControl = group.get('gradeId')!;
        if (newStageId) {
          gradeControl.enable({ emitEvent: false });
        } else {
          gradeControl.disable({ emitEvent: false });
        }
        const currentGrade = gradeControl.value;
        if (currentGrade && this.gradeMap().get(currentGrade)?.stageId !== newStageId) {
          // Emits, so the section below is reset too
          gradeControl.setValue('');
        }
      });

    // Grade drives the section list: reset the section whenever the grade changes
    group.get('gradeId')!.valueChanges
      .pipe(takeUntil(this.destroy$))
      .subscribe((newGradeId: string) => {
        const sectionControl = group.get('sectionId')!;
        sectionControl.setValue('', { emitEvent: false });
        if (newGradeId) {
          sectionControl.enable({ emitEvent: false });
        } else {
          sectionControl.disable({ emitEvent: false });
        }
      });

    return group;
  }

  /**
   * Load reference data and (in edit mode) the parent in parallel,
   * then build the form once every dropdown has its options
   */
  private loadData(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    forkJoin({
      academicYears: this.academicYearService.getAll(),
      stages: this.stageService.getAllStages(),
      grades: this.gradeService.getAllGrades(),
      sections: this.sectionService.getAll(),
      parent: this.parentId
        ? this.parentService.getById(this.parentId)
        : of<ParentSingleResponse | null>(null)
    })
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: ({ academicYears, stages, grades, sections, parent }) => {
          const ok = <T>(r: { status: number; data: T[] }) => (r.status === 200 && r.data ? r.data : []);
          this.academicYears.set(ok(academicYears));
          this.stages.set(ok(stages));
          this.grades.set(ok(grades));
          this.sections.set(ok(sections));

          if (parent) {
            if (parent.status === 200 && parent.data) {
              this.populateForm(parent.data);
            } else {
              this.errorMessage.set(
                parent.message || this.translate.instant('parents.loadParentFailed')
              );
            }
          }
          this.isLoading.set(false);
        },
        error: (error) => {
          console.error('Error loading parent form data:', error);
          this.errorMessage.set(
            this.translate.instant(this.parentId ? 'parents.loadParentFailed' : 'parents.loadLookupsFailed')
          );
          this.isLoading.set(false);
        }
      });
  }

  /**
   * Populate the form with the parent and all of its students
   */
  private populateForm(parent: Parent): void {
    const students = parent.students ?? [];
    const gradeIds = students.map(s => s.gradeId).filter(Boolean);
    this.keptGradeIds.set(new Set(gradeIds));
    this.keptStageIds.set(new Set(
      gradeIds.map(id => this.gradeMap().get(id)?.stageId).filter((id): id is string => !!id)
    ));

    this.form.patchValue({
      fullNameAr: parent.fullNameAr ?? '',
      fullNameEn: parent.fullNameEn ?? '',
      phoneNumber: parent.phoneNumber ?? '',
      email: parent.email ?? '',
      address: parent.address ?? '',
      // Parents saved before login names existed sign in with their phone number
      loginName: parent.loginName || parent.phoneNumber || ''
    });

    this.studentsArray.clear();
    students.forEach(s => this.studentsArray.push(this.createStudentGroup(s)));
  }

  /**
   * Add a new, empty student (address prefilled from the parent, default academic year selected)
   */
  addStudent(): void {
    this.studentsArray.push(this.createStudentGroup({
      address: (this.form.get('address')!.value ?? '').trim(),
      academicYearId: this.defaultAcademicYearId()
    }));
  }

  /**
   * Remove a student. Existing students are confirmed first because saving deletes them.
   */
  removeStudent(index: number, confirmContent: any): void {
    if (this.isSaving()) {
      return;
    }
    if (!this.studentGroup(index).get('id')!.value) {
      this.studentsArray.removeAt(index);
      return;
    }

    this.modalService.open(confirmContent, { centered: true }).result.then(
      (confirmed) => {
        if (confirmed) {
          this.studentsArray.removeAt(index);
        }
      },
      () => { /* dismissed */ }
    );
  }

  isExistingStudent(index: number): boolean {
    return !!this.studentGroup(index).get('id')!.value;
  }

  /**
   * Usable grades of the given stage
   */
  gradesFor(stageId: string | null | undefined): Grade[] {
    return stageId ? this.gradesByStage().get(stageId) ?? [] : [];
  }

  /**
   * Sections of the given grade
   */
  sectionsFor(gradeId: string | null | undefined): Section[] {
    return gradeId ? this.sectionsByGrade().get(gradeId) ?? [] : [];
  }

  /**
   * Title for a student card: its name in the current language, or a placeholder
   */
  studentTitle(index: number): string {
    const v = this.studentGroup(index).getRawValue();
    const name = this.currentLanguage() === 'ar' ? v.fullNameAr || v.fullNameEn : v.fullNameEn || v.fullNameAr;
    return name?.trim() || this.translate.instant('parents.newStudent');
  }

  /**
   * Submit the form
   */
  onSubmit(): void {
    if (this.isSaving()) {
      return;
    }

    if (!this.form.valid) {
      this.form.markAllAsTouched();
      this.errorMessage.set(this.translate.instant('parents.invalidForm'));
      return;
    }

    this.isSaving.set(true);
    this.errorMessage.set(null);

    const v = this.form.getRawValue();
    const loginName = v.loginName.trim();
    const body = {
      fullNameAr: v.fullNameAr.trim(),
      fullNameEn: v.fullNameEn.trim(),
      phoneNumber: v.phoneNumber.trim(),
      email: this.normalizeEmail(v.email),
      address: v.address.trim(),
      students: (this.studentsArray.controls as FormGroup[]).map(g => this.toStudentDto(g)),
      loginName
    };

    // The parent's login is created later (through Kafka), so check now that no employee,
    // teacher or other parent already uses the login name
    const students = (this.studentsArray.controls as FormGroup[])
      .map((g, index) => ({ index, id: g.get('id')!.value as string | null, login: ((g.get('loginName')!.value ?? '') as string).trim() }))
      .filter(s => s.login);
    // The same name twice on this page (the parent's or another student's)
    const names = [loginName.toLowerCase()];
    for (const s of students) {
      if (names.includes(s.login.toLowerCase())) {
        this.studentLoginTaken(s.index);
        return;
      }
      names.push(s.login.toLowerCase());
    }
    forkJoin([
      this.parentService.isLoginNameAvailable(loginName, this.parentId),
      ...students.map(s => this.parentService.isLoginNameAvailable(s.login, s.id))
    ])
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: ([parentCheck, ...studentChecks]) => {
          if (parentCheck.status === 200 && parentCheck.data === false) {
            this.loginNameTaken();
            return;
          }
          const taken = studentChecks.findIndex(r => r.status === 200 && r.data === false);
          if (taken >= 0) {
            this.studentLoginTaken(students[taken].index);
            return;
          }
          this.submit(body, v.password || null);
        },
        error: (error) => {
          console.error('Error checking the login name:', error);
          this.errorMessage.set(this.translate.instant('parents.loginNameCheckFailed'));
          this.isSaving.set(false);
        }
      });
  }

  private submit(body: Omit<CreateParentRequest, 'id' | 'password'>, password: string | null): void {
    if (this.isEditMode()) {
      const request: UpdateParentRequest = { id: this.parentId!, ...body, password };
      this.save(this.parentService.update(request), 'parents.updated', 'parents.updateFailed');
    } else {
      const request: CreateParentRequest = { id: this.emptyGuid, ...body, password: password ?? '' };
      this.save(this.parentService.create(request), 'parents.created', 'parents.createFailed');
    }
  }

  /** A student's login name is already used: on the student's field and in the page message */
  private studentLoginTaken(index: number): void {
    const control = (this.studentsArray.at(index) as FormGroup).get('loginName')!;
    control.setErrors({ ...(control.errors ?? {}), taken: true });
    control.markAsTouched();
    this.errorMessage.set(this.translate.instant('parents.studentAccount.loginNameExists'));
    this.isSaving.set(false);
  }

  /** Show "login name already used" on the field and in the page message */
  private loginNameTaken(): void {
    const control = this.form.get('loginName')!;
    control.setErrors({ ...(control.errors ?? {}), taken: true });
    control.markAsTouched();
    this.errorMessage.set(this.translate.instant('parents.loginNameExists'));
    this.isSaving.set(false);
  }

  togglePasswordVisibility(): void {
    this.showPassword.update(v => !v);
  }

  get passwordMismatch(): boolean {
    const confirm = this.form.get('confirmPassword');
    return this.form.hasError('passwordMismatch') && !!confirm && (confirm.dirty || confirm.touched);
  }

  /**
   * Map a student form group to exactly the backend ParentStudentDto shape
   */
  private toStudentDto(group: FormGroup): ParentStudentDto {
    const s = group.getRawValue();
    return {
      id: s.id || null,
      fullNameAr: s.fullNameAr.trim(),
      fullNameEn: s.fullNameEn.trim(),
      dateOfBirth: s.dateOfBirth,
      nationalId: s.nationalId.trim(),
      gender: s.gender,
      phoneNumber: (s.phoneNumber ?? '').trim(),
      email: this.normalizeEmail(s.email),
      address: s.address.trim(),
      gradeId: s.gradeId,
      sectionId: s.sectionId || null,
      academicYearId: s.academicYearId,
      loginName: (s.loginName ?? '').trim() || null,
      password: s.password || null
    };
  }

  /**
   * Trimmed email, or null when left empty (email is optional)
   */
  private normalizeEmail(value: string | null): string | null {
    const email = (value ?? '').trim();
    return email ? email : null;
  }

  /**
   * Shared create/update submission handling
   */
  private save(request$: ReturnType<ParentService['create']>, successKey: string, failKey: string): void {
    request$
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (response) => {
          if (response.status === 200) {
            this.successMessage.set(this.translate.instant(successKey));
            // isSaving stays true from here: saving again would add the parent / students twice
            this.savedParentId = this.parentId ?? response.insertedId;
            this.waitingFiles = this.collectWaitingFiles();
            void this.uploadWaitingFiles();
          } else {
            if (response.message === 'NationalIdAlreadyExists') {
              const ids = Array.isArray(response.errors) ? response.errors.join(', ') : '';
              this.errorMessage.set(this.translate.instant('parents.nationalIdExists', { ids }));
            } else if (response.message === 'LoginNameExists') {
              this.loginNameTaken();
              return;
            } else if (response.message && ACCOUNT_ERROR_KEYS[response.message]) {
              this.errorMessage.set(this.translate.instant(ACCOUNT_ERROR_KEYS[response.message], {
                min: response.message.startsWith('Password') ? this.passwordMinLength : this.loginNameMinLength,
                max: this.loginNameMaxLength
              }));
            } else {
              this.errorMessage.set(response.message || this.translate.instant(failKey));
            }
            this.isSaving.set(false);
          }
        },
        error: (error) => {
          console.error('Error saving parent:', error);
          this.errorMessage.set(this.translate.instant(failKey));
          this.isSaving.set(false);
        }
      });
  }

  // ----- Documents -----

  /** Saved documents of this parent and their students (none for a new parent) */
  loadDocuments(): void {
    this.documentsErrorKey.set(null);
    if (!this.parentId) {
      this.documentsReady.set(true);
      return;
    }
    this.documentService.getByParent(this.parentId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: documents => {
          this.documents.set(documents);
          this.documentsReady.set(true);
        },
        error: error => this.documentsErrorKey.set(familyDocumentErrorKey(error))
      });
  }

  documentOf(ownerId: string | null, type: FamilyDocumentType): FamilyDocument | null {
    return ownerId ? this.documents().find(d => d.ownerId === ownerId && d.type === type) ?? null : null;
  }

  setDocument(ownerId: string | null, type: FamilyDocumentType, saved: FamilyDocument | null): void {
    this.documents.update(list => {
      const others = list.filter(d => !(d.ownerId === ownerId && d.type === type));
      return saved ? [...others, saved] : others;
    });
  }

  /** Keeps a file chosen for a new parent (owner: the form) or a new student (owner: their group) */
  setChosenFile(owner: AbstractControl, type: FamilyDocumentType, file: File | null): void {
    const files = this.chosenFiles.get(owner) ?? new Map<FamilyDocumentType, File>();
    if (file) {
      files.set(type, file);
    } else {
      files.delete(type);
    }
    this.chosenFiles.set(owner, files);
  }

  /** Files to upload now that everyone is saved (removed students are no longer in the form, so they are skipped) */
  private collectWaitingFiles(): WaitingFile[] {
    const list: WaitingFile[] = [];
    const add = (owner: AbstractControl, nationalId: string | null, ownerName: string) =>
      this.chosenFiles.get(owner)?.forEach((file, type) => list.push({ type, file, nationalId, ownerName }));

    const v = this.form.getRawValue();
    const name = (p: { fullNameAr: string; fullNameEn: string }) => this.currentLanguage() === 'ar' ? p.fullNameAr : p.fullNameEn;
    add(this.form, null, name(v));
    this.studentsArray.controls.forEach(group => {
      const s = (group as FormGroup).getRawValue();
      add(group, s.nationalId.trim(), name(s));
    });
    return list;
  }

  /** Uploads the waiting files, then goes back to the list; failed ones stay on the page to try again */
  async uploadWaitingFiles(): Promise<void> {
    this.uploadFailures.set([]);
    this.isUploading.set(true);

    const failed: WaitingFile[] = [];
    const messages: string[] = [];
    // New students get their id from the server: find them by national ID (unique)
    let students: ParentStudent[] = [];
    if (this.savedParentId && this.waitingFiles.some(f => f.nationalId)) {
      try {
        students = (await firstValueFrom(this.parentService.getById(this.savedParentId))).data?.students ?? [];
      } catch (error) {
        console.error('Error loading the saved students:', error);
      }
    }

    for (const item of this.waitingFiles) {
      const ownerId = item.nationalId === null
        ? this.savedParentId
        : students.find(s => s.nationalId?.trim().toLowerCase() === item.nationalId!.toLowerCase())?.id ?? null;
      let errorKey: string | null = null;
      if (!ownerId) {
        errorKey = 'familyDocuments.errors.failed';
      } else {
        try {
          await firstValueFrom(this.documentService.upload(ownerId, item.type, item.file));
        } catch (error) {
          errorKey = familyDocumentErrorKey(error);
        }
      }
      if (errorKey) {
        failed.push(item);
        messages.push([
          this.translate.instant(FAMILY_DOCUMENT_LABELS[item.type]), item.ownerName, this.translate.instant(errorKey)
        ].join(' - '));
      }
    }

    this.waitingFiles = failed;
    this.uploadFailures.set(messages);
    this.isUploading.set(false);
    if (failed.length === 0) {
      setTimeout(() => this.router.navigate(['/management/parents']), 1000);
    }
  }

  /**
   * Cancel and navigate back
   */
  onCancel(): void {
    this.router.navigate(['/management/parents']);
  }

  getOptionName(item: { nameAr: string; nameEn: string }): string {
    return this.currentLanguage() === 'ar' ? item.nameAr || item.nameEn : item.nameEn || item.nameAr;
  }

  // ----- Validation helpers -----

  hasError(fieldName: string, errorType: string): boolean {
    const control = this.form.get(fieldName);
    return !!(control && control.hasError(errorType) && (control.dirty || control.touched));
  }

  isInvalid(fieldName: string): boolean {
    const control = this.form.get(fieldName);
    return !!(control && control.invalid && control.touched);
  }

  studentHasError(index: number, fieldName: string, errorType: string): boolean {
    const control = this.studentGroup(index).get(fieldName);
    return !!(control && control.hasError(errorType) && (control.dirty || control.touched));
  }

  studentInvalid(index: number, fieldName: string): boolean {
    const control = this.studentGroup(index).get(fieldName);
    if (fieldName === 'nationalId' && this.isDuplicateNationalId(index)) {
      return true;
    }
    return !!(control && control.invalid && control.touched);
  }

  isDuplicateNationalId(index: number): boolean {
    const duplicates: number[] | undefined = this.studentsArray.errors?.['duplicateNationalId'];
    return !!duplicates?.includes(index);
  }

  /**
   * Whether a student card contains any visible error (used to highlight the card)
   */
  studentHasVisibleErrors(index: number): boolean {
    const group = this.studentGroup(index);
    return (group.invalid && group.touched) || this.isDuplicateNationalId(index);
  }
}
