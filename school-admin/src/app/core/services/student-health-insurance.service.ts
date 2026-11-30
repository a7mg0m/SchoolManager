import { Injectable } from '@angular/core';
import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import { HANDLES_FORBIDDEN } from '../interceptors/handles-forbidden';
import { ApiResponse } from '../models/stage.model';
import { SaveStudentHealthInsuranceRequest, StudentHealthInsuranceResponse } from '../models/student-health-insurance.model';

const KNOWN_ERRORS = [
  'StudentNotFound', 'InsuranceNumberExists', 'InsuranceNumberTooLong', 'DuplicateAcademicYear', 'AcademicYearNotFound',
  'SaveConflict'
];

/** Translation key for a failed insurance / photo request */
export function insuranceErrorKey(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const key = error.error?.message;
    if (KNOWN_ERRORS.includes(key)) return 'studentInsurance.errors.' + key;
    if (error.status === 403) return 'studentInsurance.errors.forbidden';
    if (error.status === 503) return 'studentInsurance.errors.permissionsUnavailable';
  }
  return 'studentInsurance.errors.failed';
}

/**
 * Health insurance data of students, and the photo for the card: the student's personal image, which is changed
 * on the parent's page (staff with the permission on the Students page). The photo is private: it is read through HttpClient so the login token is sent, never with a plain link.
 */
@Injectable({
  providedIn: 'root'
})
export class StudentHealthInsuranceService {
  private readonly endpoint = environment.gatewayUrl + '/api/student-health-insurance';

  constructor(private http: HttpClient) {}

  /** GET /api/student-health-insurance/get/{studentId} (data null when there is none yet) */
  getByStudent(studentId: string): Observable<StudentHealthInsuranceResponse> {
    return this.http.get<StudentHealthInsuranceResponse>(this.endpoint + '/get/' + studentId, { context: this.context() });
  }

  /** POST /api/student-health-insurance/create: creates the data, or replaces the student's saved data */
  save(request: SaveStudentHealthInsuranceRequest): Observable<ApiResponse<null>> {
    return this.http.post<ApiResponse<null>>(this.endpoint + '/create', request, { context: this.context() });
  }

  /** GET /api/student/{id}/photo: the personal image, or null when the student has none (204) */
  getPhoto(studentId: string): Observable<Blob | null> {
    return this.http.get(environment.gatewayUrl + '/api/student/' + studentId + '/photo', {
      responseType: 'blob', observe: 'response', context: this.context()
    }).pipe(map(response => response.status === 204 ? null : response.body));
  }

  /** "Not allowed" is shown in the card, not as a separate page */
  private context(): HttpContext {
    return new HttpContext().set(HANDLES_FORBIDDEN, true);
  }
}
