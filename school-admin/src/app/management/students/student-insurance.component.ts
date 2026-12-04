import { Component, OnDestroy, computed, effect, input, signal, untracked, viewChild } from '@angular/core';
import { Subscription, firstValueFrom, forkJoin } from 'rxjs';
import { AcademicYear } from '../../core/models/academic-year.model';
import {
  INSURANCE_NUMBER_MAX_LENGTH,
  StudentHealthInsurance
} from '../../core/models/student-health-insurance.model';
import { Student } from '../../core/models/student.model';
import { SchoolInfoService } from '../../core/services/school-info.service';
import { StudentHealthInsuranceService, insuranceErrorKey } from '../../core/services/student-health-insurance.service';
import { InsuranceCardComponent } from './insurance-card.component';

/**
 * Health insurance card of a student: insurance number and covered academic years, with printing. The photo is the
 * student's personal image (changed on the parent's page).
 * Buttons follow the permissions on the Students page; the server checks them again.
 */
@Component({
  selector: 'app-student-insurance',
  standalone: false,
  templateUrl: './student-insurance.component.html',
  styleUrl: './student-insurance.component.scss'
})
export class StudentInsuranceComponent implements OnDestroy {
  readonly student = input.required<Student>();
  readonly academicYears = input<AcademicYear[]>([]);
  /** Arabic names for the school ID side of the card */
  readonly gradeName = input<string | null>(null);
  readonly sectionName = input<string | null>(null);

  readonly maxNumberLength = INSURANCE_NUMBER_MAX_LENGTH;

  // Data
  readonly insurance = signal<StudentHealthInsurance | null>(null);
  readonly isLoading = signal(true);
  readonly loadErrorKey = signal<string | null>(null);
  readonly successKey = signal<string | null>(null);
  readonly isEmpty = computed(() => !this.insurance()?.insuranceNumber && !this.insurance()?.years.length);

  // Editing
  readonly isEditing = signal(false);
  readonly isSaving = signal(false);
  readonly saveErrorKey = signal<string | null>(null);
  readonly numberValue = signal('');
  readonly selectedYears = signal<ReadonlySet<string>>(new Set());

  /** Years to choose from, newest first; a saved year stays in the list even if the years could not be loaded */
  readonly yearOptions = computed(() => {
    const years = [...this.academicYears()]
      .sort((a, b) => b.startDate.localeCompare(a.startDate))
      .map(y => ({ id: y.id, name: y.name }));
    const known = new Set(years.map(y => y.id));
    const missing = (this.insurance()?.years ?? [])
      .filter(y => !known.has(y.academicYearId))
      .map(y => ({ id: y.academicYearId, name: y.name }));
    return [...years, ...missing];
  });

  // Photo (the personal image)
  readonly photoUrl = signal<string | null>(null);
  readonly isPhotoBusy = signal(false);
  readonly photoErrorKey = signal<string | null>(null);

  // Printing
  readonly isPrinting = signal(false);
  readonly printErrorKey = signal<string | null>(null);
  private readonly card = viewChild.required(InsuranceCardComponent);

  private readonly studentId = computed(() => this.student().id);
  private loadRequest?: Subscription;
  private photoRequest?: Subscription;
  private printPhotoUrl: string | null = null;
  private destroyed = false;

  constructor(
    private service: StudentHealthInsuranceService,
    private schoolInfoService: SchoolInfoService
  ) {
    // Another student: start again (a new copy of the same student changes nothing)
    effect(() => {
      this.studentId();
      untracked(() => this.start());
    });
  }

  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadRequest?.unsubscribe();
    this.photoRequest?.unsubscribe();
    this.setPhotoUrl(null);
    this.setPrintPhotoUrl(null);
  }

  private start(): void {
    this.isEditing.set(false);
    this.successKey.set(null);
    this.saveErrorKey.set(null);
    this.printErrorKey.set(null);
    this.load();
    this.loadPhoto();
  }

  // ----- Data -----

  load(): void {
    this.loadRequest?.unsubscribe();
    this.insurance.set(null);
    this.loadErrorKey.set(null);
    this.isLoading.set(true);
    this.loadRequest = this.service.getByStudent(this.studentId()).subscribe({
      next: response => {
        this.insurance.set(response.data);
        this.isLoading.set(false);
      },
      error: error => {
        this.loadErrorKey.set(insuranceErrorKey(error));
        this.isLoading.set(false);
      }
    });
  }

  edit(): void {
    this.numberValue.set(this.insurance()?.insuranceNumber ?? '');
    this.selectedYears.set(new Set((this.insurance()?.years ?? []).map(y => y.academicYearId)));
    this.saveErrorKey.set(null);
    this.successKey.set(null);
    this.isEditing.set(true);
  }

  toggleYear(id: string): void {
    this.selectedYears.update(selected => {
      const next = new Set(selected);
      if (!next.delete(id)) next.add(id);
      return next;
    });
  }

  save(event: Event): void {
    event.preventDefault();
    if (this.isSaving()) return;

    const studentId = this.studentId();
    this.isSaving.set(true);
    this.saveErrorKey.set(null);
    this.service.save({
      studentId,
      insuranceNumber: this.numberValue().trim() || null,
      academicYearIds: [...this.selectedYears()]
    }).subscribe({
      next: () => {
        this.isSaving.set(false);
        if (this.destroyed || studentId !== this.studentId()) return;
        this.isEditing.set(false);
        this.successKey.set('studentInsurance.saved');
        this.load();
      },
      error: error => {
        this.isSaving.set(false);
        if (studentId === this.studentId()) this.saveErrorKey.set(insuranceErrorKey(error));
      }
    });
  }

  // ----- Photo -----

  loadPhoto(): void {
    this.photoRequest?.unsubscribe();
    this.setPhotoUrl(null);
    this.photoErrorKey.set(null);
    this.isPhotoBusy.set(true);
    this.photoRequest = this.service.getPhoto(this.studentId()).subscribe({
      next: photo => {
        this.setPhotoUrl(photo);
        this.isPhotoBusy.set(false);
      },
      error: error => {
        this.isPhotoBusy.set(false);
        this.photoErrorKey.set(insuranceErrorKey(error));
      }
    });
  }

  private setPhotoUrl(photo: Blob | null): void {
    const old = this.photoUrl();
    if (old) URL.revokeObjectURL(old);
    this.photoUrl.set(photo ? URL.createObjectURL(photo) : null);
  }

  // ----- Printing -----

  /** Prints the saved data, read again now. Nothing is printed when a part of it can't be loaded. */
  async print(): Promise<void> {
    if (this.isPrinting()) return;
    const student = this.student();
    this.isPrinting.set(true);
    this.printErrorKey.set(null);
    try {
      const { insurance, school, details, photo } = await firstValueFrom(forkJoin({
        insurance: this.service.getByStudent(student.id),
        school: this.schoolInfoService.get(),
        details: this.schoolInfoService.getCardDetails(),
        photo: this.service.getPhoto(student.id)
      }));
      if (this.destroyed || student.id !== this.studentId()) return;

      this.setPrintPhotoUrl(photo);
      await this.card().print({
        photoUrl: this.printPhotoUrl,
        logoSrc: SchoolInfoService.toImageSrc(school.data?.logo),
        studentName: student.fullNameAr || null,
        gradeName: this.gradeName() || null,
        sectionName: this.sectionName() || null,
        academicYearName: this.academicYears().find(y => y.id === student.academicYearId)?.name
          ?? this.academicYears().find(y => y.isActive)?.name ?? null,
        years: (insurance.data?.years ?? []).map(y => y.name),
        insuranceNumber: insurance.data?.insuranceNumber ?? null,
        governorate: school.data?.governorate || null,
        city: school.data?.city || null,
        schoolName: school.data?.nameAr || null,
        schoolAddress: school.data?.address || null,
        specialistClinic: details.data?.specialistClinic ?? null,
        hospital: details.data?.hospital ?? null,
        principalName: school.data?.principalName || null,
        insuranceBranchManager: details.data?.insuranceBranchManager ?? null
      });
    } catch {
      this.printErrorKey.set('studentInsurance.errors.printFailed');
    } finally {
      this.setPrintPhotoUrl(null);
      this.isPrinting.set(false);
    }
  }

  private setPrintPhotoUrl(photo: Blob | null): void {
    if (this.printPhotoUrl) URL.revokeObjectURL(this.printPhotoUrl);
    this.printPhotoUrl = photo ? URL.createObjectURL(photo) : null;
  }
}
