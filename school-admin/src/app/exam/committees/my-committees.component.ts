import { Component, OnDestroy, OnInit, signal } from '@angular/core';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { ExamCommitteeService, committeeErrorKey } from '../../core/services/exam-committee.service';
import { LanguageService } from '../../ThemeOptions/store/language.service';
import { MyCommittee, ProctorRole } from '../../core/models/exam-committee.model';
import { EXAM_TYPES } from '../../core/models/exam.model';

/** The committees the logged-in employee supervises on a day (today by default) */
@Component({
  selector: 'app-my-committees',
  standalone: false,
  templateUrl: './my-committees.component.html'
})
export class MyCommitteesComponent implements OnInit, OnDestroy {
  readonly roles = ProctorRole;
  readonly committees = signal<MyCommittee[]>([]);
  readonly isLoading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly lang = signal('ar');
  date = MyCommitteesComponent.today();
  private destroy$ = new Subject<void>();

  constructor(private service: ExamCommitteeService, languageService: LanguageService) {
    languageService.currentLanguage$.pipe(takeUntil(this.destroy$)).subscribe(l => this.lang.set(l));
  }

  static today(): string {
    const d = new Date();
    return d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0');
  }

  ngOnInit(): void {
    this.load();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  load(): void {
    this.isLoading.set(true);
    this.errorKey.set(null);
    this.service.my(this.date || MyCommitteesComponent.today()).subscribe({
      next: list => {
        this.committees.set(list);
        this.isLoading.set(false);
      },
      error: e => {
        this.committees.set([]);
        this.errorKey.set(committeeErrorKey(e));
        this.isLoading.set(false);
      }
    });
  }

  subject(c: MyCommittee): string {
    return this.lang() === 'ar' ? c.subjectNameAr || c.subjectNameEn : c.subjectNameEn || c.subjectNameAr;
  }

  typeKey(type: number): string {
    return EXAM_TYPES.find(t => t.value === type)?.key ?? '';
  }

  time(value: string): string {
    return (value ?? '').substring(0, 5);
  }
}
