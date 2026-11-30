import { Injectable } from '@angular/core';
import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import { HANDLES_FORBIDDEN } from '../interceptors/handles-forbidden';
import { ApiResponse } from '../models/stage.model';

/** The parent's national ID belongs to the parent; the other two belong to a student */
export enum FamilyDocumentType { ParentNationalId = 1, BirthCertificate = 2, PersonalImage = 3 }

/** A private document as <app-document-slot> shows it (the file is read with getFile) */
export interface StoredDocument {
  id: string;
  ownerId: string;
  type: number;
  contentType: string;
  size: number;
  uploadedOn: string;
}

/** Where <app-document-slot> reads and saves its document */
export interface DocumentSource {
  getFile(id: string): Observable<Blob>;
  upload(ownerId: string, type: number, file: File): Observable<StoredDocument>;
  delete(id: string): Observable<unknown>;
}

/** A document of a parent or a student */
export interface FamilyDocument extends StoredDocument {
  type: FamilyDocumentType;
}

export const FAMILY_DOCUMENT_MAX_BYTES = 10 * 1024 * 1024;

/** Translation key of each document's name */
export const FAMILY_DOCUMENT_LABELS: Record<FamilyDocumentType, string> = {
  [FamilyDocumentType.ParentNationalId]: 'familyDocuments.parentNationalId',
  [FamilyDocumentType.BirthCertificate]: 'familyDocuments.birthCertificate',
  [FamilyDocumentType.PersonalImage]: 'familyDocuments.personalImage'
};

/** Translation key for a failed documents request */
export function familyDocumentErrorKey(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 403) return 'familyDocuments.errors.forbidden';
    if (error.status === 413) return 'familyDocuments.errors.FileTooLarge';
    const key = error.error?.message;
    if (['FileTooLarge', 'FileTypeNotAllowed', 'FileRequired', 'OwnerNotFound', 'TitleRequired', 'TitleTooLong'].includes(key)) {
      return 'familyDocuments.errors.' + key;
    }
  }
  return 'familyDocuments.errors.failed';
}

/**
 * Parent national IDs, birth certificates and personal images (Management service, staff only).
 * Files are private: they are read through HttpClient so the login token is sent, never with a plain link.
 */
@Injectable({ providedIn: 'root' })
export class FamilyDocumentService implements DocumentSource {
  private readonly url = environment.gatewayUrl + '/api/family-document';

  constructor(private http: HttpClient) {}

  /** Documents of the parent and all their students */
  getByParent(parentId: string): Observable<FamilyDocument[]> {
    return this.http.get<ApiResponse<FamilyDocument[]>>(this.url + '/parent/' + parentId, { context: this.context() })
      .pipe(map(r => r.data ?? []));
  }

  getFile(id: string): Observable<Blob> {
    return this.http.get(this.url + '/' + id + '/file', { responseType: 'blob', context: this.context() });
  }

  /** Adds the document, or replaces the owner's document of the same type */
  upload(ownerId: string, type: FamilyDocumentType, file: File): Observable<FamilyDocument> {
    const form = new FormData();
    form.append('ownerId', ownerId);
    form.append('type', String(type));
    form.append('file', file, file.name);
    return this.http.post<ApiResponse<FamilyDocument>>(this.url + '/upload', form, { context: this.context() })
      .pipe(map(r => r.data));
  }

  delete(id: string): Observable<unknown> {
    return this.http.delete(this.url + '/delete/' + id, { context: this.context() });
  }

  private context(): HttpContext {
    return new HttpContext().set(HANDLES_FORBIDDEN, true);
  }
}
