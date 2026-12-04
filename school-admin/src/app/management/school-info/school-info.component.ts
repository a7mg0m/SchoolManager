import { Component, OnInit, OnDestroy, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { MapPoint } from './school-location-map.component';
import { SchoolInfoService } from '../../core/services/school-info.service';
import { SchoolInfo, SchoolAlbumItem, SchoolCardDetails, CreateSchoolInfoRequest, UpdateSchoolInfoRequest } from '../../core/models/school-info.model';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-school-info',
  standalone: false,
  styleUrl: './school-info.component.scss',
  templateUrl: './school-info.component.html',
})
export class SchoolInfoComponent implements OnInit, OnDestroy {
  form!: FormGroup;
  isLoading = signal(false);
  isSaving = signal(false);
  errorMessage = signal<string | null>(null);
  successMessage = signal<string | null>(null);
  isEditMode = signal(false);
  existingSchoolInfo: SchoolInfo | null = null;
  logoPreview = signal<string | null>(null);
  logoError = signal<string | null>(null);

  /** Location shown on the map (follows the latitude / longitude fields) */
  mapLatitude = signal<number | null>(null);
  mapLongitude = signal<number | null>(null);
  isLocating = signal(false);
  /** Translation key */
  locationError = signal<string | null>(null);

  /** Shown in the apps and on the insurance cards (lengths as on the server) */
  readonly placeFields: { name: 'governorate' | 'city' | 'principalName'; max: number }[] = [
    { name: 'governorate', max: 100 },
    { name: 'city', max: 100 },
    { name: 'principalName', max: 200 }
  ];

  /** Printed only on the students' insurance cards (lengths as on the server) */
  readonly cardFields: { name: keyof SchoolCardDetails; max: number }[] = [
    { name: 'specialistClinic', max: 200 },
    { name: 'hospital', max: 200 },
    { name: 'insuranceBranchManager', max: 200 }
  ];
  /** The saved card details could not be loaded: they can't be edited, and saving does not change them */
  cardDetailsFailed = signal(false);
  private savedCardDetails: SchoolCardDetails | null = null;

  private readonly maxLogoSizeBytes = 1024 * 1024; // 1 MB

  // Subject for cleanup
  private destroy$ = new Subject<void>();

  constructor(
    private formBuilder: FormBuilder,
    private schoolInfoService: SchoolInfoService
  ) {}

  ngOnInit(): void {
    this.initializeForm();
    this.loadSchoolInfo();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  /**
   * Initialize the form with default values
   */
  private initializeForm(): void {
    this.form = this.formBuilder.group({
      nameAr: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(200)]],
      nameEn: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(200)]],
      email: ['', Validators.email],
      phone: ['', Validators.pattern(/^[+]?[(]?[0-9]{3}[)]?[-\s.]?[0-9]{3}[-\s.]?[0-9]{4,6}$/)],
      address: ['', Validators.maxLength(300)],
      governorate: ['', Validators.maxLength(100)],
      city: ['', Validators.maxLength(100)],
      principalName: ['', Validators.maxLength(200)],
      logo: [null],
      latitude: [null as number | null, [Validators.min(-90), Validators.max(90)]],
      longitude: [null as number | null, [Validators.min(-180), Validators.max(180)]],
      // Disabled until the saved values are known. A disabled group is not in form.value, so it is not sent
      // and the server keeps the saved values.
      cardDetails: this.formBuilder.group(
        Object.fromEntries(this.cardFields.map(f => [f.name, ['', Validators.maxLength(f.max)]]))
      )
    }, { validators: SchoolInfoComponent.locationComplete });

    this.form.get('cardDetails')!.disable();

    // The map follows what is typed in the coordinate fields
    this.form.valueChanges.pipe(takeUntil(this.destroy$)).subscribe(v => {
      this.mapLatitude.set(SchoolInfoComponent.toNumber(v.latitude));
      this.mapLongitude.set(SchoolInfoComponent.toNumber(v.longitude));
    });
  }

  // ----- Insurance card details -----

  loadCardDetails(): void {
    this.cardDetailsFailed.set(false);
    this.schoolInfoService.getCardDetails()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (response) => {
          if (response.status === 200) {
            this.setCardDetails(response.data);
          } else {
            this.cardDetailsFailed.set(true);
          }
        },
        error: () => this.cardDetailsFailed.set(true)
      });
  }

  /** The saved values are known: show them and allow editing */
  private setCardDetails(details: SchoolCardDetails | null): void {
    this.savedCardDetails = details;
    this.form.get('cardDetails')!.enable();
    this.resetCardDetails();
  }

  private resetCardDetails(): void {
    const saved = this.savedCardDetails;
    this.form.get('cardDetails')!.reset(
      Object.fromEntries(this.cardFields.map(f => [f.name, saved?.[f.name] ?? '']))
    );
  }

  /** What to send; undefined (left out, the server keeps its values) while the saved values are not known */
  private cardDetailsToSend(): SchoolCardDetails | undefined {
    const value = this.form.value.cardDetails;
    return value
      ? Object.fromEntries(this.cardFields.map(f => [f.name, (value[f.name] ?? '').trim() || null])) as unknown as SchoolCardDetails
      : undefined;
  }

  // ----- Location -----

  /** Both coordinates, or neither */
  private static locationComplete(group: AbstractControl): ValidationErrors | null {
    const lat = SchoolInfoComponent.toNumber(group.get('latitude')?.value);
    const lng = SchoolInfoComponent.toNumber(group.get('longitude')?.value);
    return (lat === null) === (lng === null) ? null : { locationIncomplete: true };
  }

  private static toNumber(value: unknown): number | null {
    if (value === null || value === undefined || value === '') {
      return null;
    }
    const n = Number(value);
    return Number.isFinite(n) ? n : null;
  }

  get locationIncomplete(): boolean {
    const touched = this.form.get('latitude')?.dirty || this.form.get('longitude')?.dirty;
    return !!touched && this.form.hasError('locationIncomplete');
  }

  get hasLocation(): boolean {
    return this.mapLatitude() !== null && this.mapLongitude() !== null;
  }

  /** Google Maps link to check the location */
  get mapsLink(): string {
    return `https://www.google.com/maps/search/?api=1&query=${this.mapLatitude()},${this.mapLongitude()}`;
  }

  /** Clicked on the map / dragged the pin */
  onLocationPicked(point: MapPoint): void {
    this.setLocation(point.latitude, point.longitude);
  }

  /** Location of this device (the admin is at the school) */
  useCurrentLocation(): void {
    this.locationError.set(null);
    if (!navigator.geolocation) {
      this.locationError.set('schoolInfo.location.notSupported');
      return;
    }
    this.isLocating.set(true);
    navigator.geolocation.getCurrentPosition(
      pos => {
        this.isLocating.set(false);
        const round = (v: number) => Math.round(v * 1e6) / 1e6;
        this.setLocation(round(pos.coords.latitude), round(pos.coords.longitude));
      },
      () => {
        this.isLocating.set(false);
        this.locationError.set('schoolInfo.location.denied');
      },
      { enableHighAccuracy: true, timeout: 15000 }
    );
  }

  clearLocation(): void {
    this.setLocation(null, null);
  }

  private setLocation(latitude: number | null, longitude: number | null): void {
    this.form.patchValue({ latitude, longitude });
    this.form.get('latitude')?.markAsDirty();
    this.form.get('longitude')?.markAsDirty();
  }

  /**
   * Load existing school information
   */
  private loadSchoolInfo(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.schoolInfoService.get()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (response) => {
          if (response.status === 200 && response.data) {
            this.existingSchoolInfo = response.data;
            this.isEditMode.set(true);
            this.populateForm(response.data);
            this.loadCardDetails();
          } else if (response.status === 200) {
            // No school info yet: nothing saved to load
            this.setCardDetails(null);
          }
          this.isLoading.set(false);
        },
        error: (error) => {
          console.error('Error loading school info:', error);
          this.isEditMode.set(false);
          this.isLoading.set(false);
          // Don't show error if it's a 404 (no school info exists yet)
          if (error.status !== 404) {
            this.errorMessage.set(error.error?.message || 'Failed to load school information');
          } else {
            this.setCardDetails(null);
          }
        }
      });
  }

  /**
   * Populate the form with existing school information
   */
  /** The album section uploaded or deleted images: keep the saved school info in step */
  onAlbumChange(album: SchoolAlbumItem[]): void {
    if (this.existingSchoolInfo) {
      this.existingSchoolInfo = { ...this.existingSchoolInfo, album };
    }
  }

  private populateForm(schoolInfo: SchoolInfo): void {
    this.form.patchValue({
      nameAr: schoolInfo.nameAr,
      nameEn: schoolInfo.nameEn,
      address: schoolInfo.address || '',
      phone: schoolInfo.phone || '',
      email: schoolInfo.email || '',
      logo: schoolInfo.logo || null,
      latitude: schoolInfo.latitude ?? null,
      longitude: schoolInfo.longitude ?? null,
      governorate: schoolInfo.governorate || '',
      city: schoolInfo.city || '',
      principalName: schoolInfo.principalName || ''
    });
    this.logoPreview.set(this.toImageSrc(schoolInfo.logo));
    this.logoError.set(null);
  }

  /**
   * Read the selected image file and store it as base64 (backend expects byte[])
   */
  onLogoSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    this.logoError.set(null);
    if (!file) {
      return;
    }

    if (!file.type.startsWith('image/')) {
      this.logoError.set('Please select an image file');
      input.value = '';
      return;
    }

    if (file.size > this.maxLogoSizeBytes) {
      this.logoError.set('Logo must not exceed 1 MB');
      input.value = '';
      return;
    }

    const reader = new FileReader();
    reader.onload = () => {
      const dataUrl = reader.result as string;
      // Strip the "data:image/...;base64," prefix so only the base64 payload is sent
      const base64 = dataUrl.substring(dataUrl.indexOf(',') + 1);
      this.form.patchValue({ logo: base64 });
      this.form.get('logo')?.markAsDirty();
      this.logoPreview.set(dataUrl);
    };
    reader.onerror = () => this.logoError.set('Failed to read the selected file');
    reader.readAsDataURL(file);
  }

  /**
   * Remove the current logo
   */
  removeLogo(fileInput: HTMLInputElement): void {
    fileInput.value = '';
    this.form.patchValue({ logo: null });
    this.form.get('logo')?.markAsDirty();
    this.logoPreview.set(null);
    this.logoError.set(null);
  }

  /**
   * Convert a base64 logo from the API into an <img> src
   */
  private toImageSrc(logo: string | null | undefined): string | null {
    return SchoolInfoService.toImageSrc(logo);
  }

  /**
   * Submit the form to create or update school information
   */
  onSubmit(): void {
    if (!this.form.valid) {
      this.errorMessage.set('Please fill in all required fields correctly');
      return;
    }

    this.isSaving.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    // Kept apart from the school info shown in the layout
    const cardDetails = this.cardDetailsToSend();
    const { cardDetails: _, ...schoolValue } = this.form.value;
    const formValue = {
      ...schoolValue,
      logo: this.form.value.logo || null,
      latitude: SchoolInfoComponent.toNumber(this.form.value.latitude),
      longitude: SchoolInfoComponent.toNumber(this.form.value.longitude),
      // Trimmed; empty is saved as nothing
      ...Object.fromEntries(this.placeFields.map(p => [p.name, (this.form.value[p.name] ?? '').trim() || null]))
    };

    if (this.isEditMode()) {
      // Update existing school info
      const updateRequest: UpdateSchoolInfoRequest = {
        id: this.existingSchoolInfo?.id || '',
        ...formValue,
        cardDetails
      };

      this.schoolInfoService.update(updateRequest)
        .pipe(takeUntil(this.destroy$))
        .subscribe({
          next: (response) => {
            this.isSaving.set(false);
            if (response.status === 200) {
              this.successMessage.set(response.message || 'School information updated successfully');
              if (cardDetails) this.savedCardDetails = cardDetails;
              // The form does not change the album: keep it (it is managed by the album section)
              const album = this.existingSchoolInfo?.album;
              if (response.data) {
                this.existingSchoolInfo = { ...response.data, album: response.data.album ?? album };
                this.populateForm(response.data);
              } else {
                this.existingSchoolInfo = { ...formValue, id: this.existingSchoolInfo?.id, album };
              }
              // Sidebar shows the school name
              this.schoolInfoService.setCurrent(this.existingSchoolInfo);
              setTimeout(() => this.successMessage.set(null), 3000);
            } else {
              this.errorMessage.set(response.message || 'Failed to update school information');
            }
          },
          error: (error) => {
            this.isSaving.set(false);
            console.error('Error updating school info:', error);
            this.errorMessage.set(error.error?.message || 'An error occurred while updating school information');
          }
        });
    } else {
      // Create new school info
      const createRequest: CreateSchoolInfoRequest = { ...formValue, cardDetails };

      this.schoolInfoService.create(createRequest)
        .pipe(takeUntil(this.destroy$))
        .subscribe({
          next: (response) => {
            this.isSaving.set(false);
            if (response.status === 200) {
              this.successMessage.set(response.message || 'School information created successfully');
              if (cardDetails) this.savedCardDetails = cardDetails;
              if (response.data) {
                this.existingSchoolInfo = response.data;
                this.populateForm(response.data);
              } else {
                // Create endpoint returns only the inserted id
                this.existingSchoolInfo = { ...formValue, id: response.insertedId || undefined };
              }
              // Sidebar shows the school name
              this.schoolInfoService.setCurrent(this.existingSchoolInfo);
              this.isEditMode.set(true);
              setTimeout(() => this.successMessage.set(null), 3000);
            } else {
              this.errorMessage.set(response.message || 'Failed to create school information');
            }
          },
          error: (error) => {
            this.isSaving.set(false);
            console.error('Error creating school info:', error);
            this.errorMessage.set(error.error?.message || 'An error occurred while creating school information');
          }
        });
    }
  }

  /**
   * Reset form to initial state
   */
  onReset(): void {
    if (this.isEditMode() && this.existingSchoolInfo) {
      this.populateForm(this.existingSchoolInfo);
      this.resetCardDetails();
    } else {
      this.form.reset();
      this.logoPreview.set(null);
    }
    this.logoError.set(null);
    this.errorMessage.set(null);
    this.successMessage.set(null);
  }

  /**
   * Check if a specific field has an error
   */
  hasError(fieldName: string, errorType: string): boolean {
    const field = this.form.get(fieldName);
    return field ? field.hasError(errorType) && (field.dirty || field.touched) : false;
  }
}
