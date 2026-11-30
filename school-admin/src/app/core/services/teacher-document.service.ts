import { Injectable } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import { HANDLES_FORBIDDEN } from '../interceptors/handles-forbidden';
import { ApiResponse } from '../models/stage.model';
import { DocumentSource, StoredDocument } from './family-document.service';

/** One national ID per teacher; any number of certificates, each with a title */
export enum TeacherDocumentType { NationalId = 1, Certificate = 2 }

export const TEACHER_DOCUMENT_MAX_TITLE = 200;

export interface TeacherDocument extends StoredDocument {
  type: TeacherDocumentType;
  title: string | null;
}

/**
 * Teachers' national IDs and certificates (Management service, staff only). Files are private: they are read
 * through HttpClient so the login token is sent, never with a plain link.
 */
@Injectable({ providedIn: 'root' })
export class TeacherDocumentService implements DocumentSource {
  private readonly url = environment.gatewayUrl + '/api/teacher-document';

  constructor(private http: HttpClient) {}

  getByTeacher(teacherId: string): Observable<TeacherDocument[]> {
    return this.http.get<ApiResponse<TeacherDocument[]>>(this.url + '/teacher/' + teacherId, { context: this.context() })
      .pipe(map(r => r.data ?? []));
  }

  getFile(id: string): Observable<Blob> {
    return this.http.get(this.url + '/' + id + '/file', { responseType: 'blob', context: this.context() });
  }

  /** National ID: adds or replaces it. Certificate: adds one (title is required). */
  upload(teacherId: string, type: TeacherDocumentType, file: File, title?: string): Observable<TeacherDocument> {
    const form = new FormData();
    form.append('teacherId', teacherId);
    form.append('type', String(type));
    if (title) form.append('title', title);
    form.append('file', file, file.name);
    return this.http.post<ApiResponse<TeacherDocument>>(this.url + '/upload', form, { context: this.context() })
      .pipe(map(r => r.data));
  }

  delete(id: string): Observable<unknown> {
    return this.http.delete(this.url + '/delete/' + id, { context: this.context() });
  }

  private context(): HttpContext {
    return new HttpContext().set(HANDLES_FORBIDDEN, true);
  }
}
