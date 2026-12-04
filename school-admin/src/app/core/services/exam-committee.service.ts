import { Injectable } from '@angular/core';
import { HttpClient, HttpContext, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import { HANDLES_ERRORS } from '../interceptors/handles-forbidden';
import { ApiResponse } from '../models/stage.model';
import {
  AttendanceItem, AttendanceSheet, Committee, CommitteeDetails, CommitteeStudent, ExamCommittees, MyCommittee,
  PersonOption, ProctorRole, ProctorType, SaveCommitteeRequest, ExamAttendanceStatus
} from '../models/exam-committee.model';

const KNOWN = [
  'CommitteeNumberExists', 'CommitteeNumberInvalid', 'CommitteeInUse', 'CommitteeNotFound', 'SchoolNameRequired', 'SchoolNameTooLong',
  'LocationTooLong', 'StudentsOutsideGrade', 'StudentNotInCommitteeGrade', 'StudentNotInYear', 'StudentNotActive', 'StudentNotFound',
  'StudentInAnotherCommittee', 'StudentNotInCommittee', 'SeatNumberTaken', 'SeatNumberInvalid', 'SeatRangeInvalid', 'SeatRangeTooSmall', 'DuplicateStudent', 'StudentsUnavailable',
  'ProctorAlreadyAssigned', 'ProctorTimeConflict', 'ProctorNotFound', 'PeopleUnavailable', 'ExamHasNoCommittees', 'ExamsNotSameYear',
  'CheckOutBeforeCheckIn', 'CheckInRequired', 'AbsentHasTimes', 'NotesTooLong', 'NotAllowed', 'NotAProctor', 'ResultApproved',
  'ResultAlreadyApproved', 'ResultNotApproved', 'ApprovalNotNeeded', 'SectionNotAllowed', 'PermissionCheckUnavailable'
];

/** Translation key for a failed committees / approval request */
export function committeeErrorKey(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const key = error.error?.message;
    if (KNOWN.includes(key)) return 'committees.errors.' + key;
    if (error.status === 403) return 'committees.errors.forbidden';
  }
  return 'committees.errors.failed';
}

/** "08:30" / "08:30:00" -> "08:30:00"; empty -> null */
export function toApiTime(value: string | null | undefined): string | null {
  const v = (value ?? '').trim();
  return v ? (v.length === 5 ? v + ':00' : v) : null;
}

/** Exam committees (ExamsHomework service). Refusals are shown on the page (no notification, no Not Authorized page). */
@Injectable({ providedIn: 'root' })
export class ExamCommitteeService {
  private readonly url = environment.gatewayUrl + '/api/exam-committee';

  constructor(private http: HttpClient) {}

  getByYear(academicYearId: string): Observable<Committee[]> {
    return this.fetch<Committee[]>('/year/' + academicYearId);
  }

  get(id: string): Observable<CommitteeDetails> {
    return this.fetch<CommitteeDetails>('/get/' + id);
  }

  defaultSchoolName(): Observable<string | null> {
    return this.fetch<string | null>('/default-school-name');
  }

  create(request: SaveCommitteeRequest): Observable<unknown> {
    return this.http.post(this.url + '/create', request, this.options());
  }

  update(id: string, request: SaveCommitteeRequest): Observable<unknown> {
    return this.http.put(this.url + '/update/' + id, request, this.options());
  }

  delete(id: string): Observable<unknown> {
    return this.http.delete(this.url + '/delete/' + id, this.options());
  }

  candidates(academicYearId: string, gradeId: string): Observable<CommitteeStudent[]> {
    return this.fetch<CommitteeStudent[]>('/candidates', new HttpParams().set('academicYearId', academicYearId).set('gradeId', gradeId));
  }

  addStudents(committeeId: string, studentIds: string[]): Observable<number> {
    return this.http.post<ApiResponse<number>>(this.url + '/' + committeeId + '/students', studentIds, this.options()).pipe(map(r => r.data));
  }

  removeStudent(committeeId: string, studentId: string): Observable<unknown> {
    return this.http.delete(this.url + '/' + committeeId + '/students/' + studentId, this.options());
  }

  setSeats(academicYearId: string, seats: { studentId: string; seatNumber: number | null }[]): Observable<number> {
    return this.http.put<ApiResponse<number>>(this.url + '/seats', { academicYearId, seats }, this.options()).pipe(map(r => r.data));
  }

  generateSeats(academicYearId: string, startNumber: number | null, renumberAll: boolean, endNumber: number | null = null): Observable<number> {
    return this.http.post<ApiResponse<number>>(this.url + '/seats/generate', { academicYearId, startNumber, endNumber, renumberAll }, this.options()).pipe(map(r => r.data));
  }

  examOverview(examId: string): Observable<ExamCommittees> {
    return this.fetch<ExamCommittees>('/exam/' + examId + '/overview');
  }

  proctorOptions(type: ProctorType): Observable<PersonOption[]> {
    return this.fetch<PersonOption[]>('/proctor-options', new HttpParams().set('type', String(type)));
  }

  addProctor(examId: string, committeeId: string, proctorType: ProctorType, proctorId: string, role: ProctorRole): Observable<unknown> {
    return this.http.post(this.url + '/exam/' + examId + '/proctors', { committeeId, proctorType, proctorId, role }, this.options());
  }

  removeProctor(id: string): Observable<unknown> {
    return this.http.delete(this.url + '/proctors/' + id, this.options());
  }

  copyProctors(toExamId: string, fromExamId: string): Observable<{ copied: number; skipped: number }> {
    return this.http.post<ApiResponse<{ copied: number; skipped: number }>>(
      this.url + '/exam/' + toExamId + '/proctors/copy-from/' + fromExamId, {}, this.options()).pipe(map(r => r.data));
  }

  sheet(examId: string, committeeId: string): Observable<AttendanceSheet> {
    return this.fetch<AttendanceSheet>('/exam/' + examId + '/committee/' + committeeId + '/sheet');
  }

  recordAttendance(examId: string, committeeId: string, items: AttendanceItem[]): Observable<unknown> {
    return this.http.post(this.url + '/exam/' + examId + '/committee/' + committeeId + '/attendance', items, this.options());
  }

  examAttendance(examId: string): Observable<{ studentId: string; status: ExamAttendanceStatus }[]> {
    return this.fetch<{ studentId: string; status: ExamAttendanceStatus }[]>('/exam/' + examId + '/attendance');
  }

  my(date: string): Observable<MyCommittee[]> {
    return this.fetch<MyCommittee[]>('/my', new HttpParams().set('date', date));
  }

  private fetch<T>(path: string, params?: HttpParams): Observable<T> {
    return this.http.get<ApiResponse<T>>(this.url + path, { ...this.options(), params }).pipe(map(r => r.data));
  }

  private options() {
    return { context: new HttpContext().set(HANDLES_ERRORS, true) };
  }
}
