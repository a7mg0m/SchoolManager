import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from './api.service';
import { ApiResponse } from '../models/stage.model';

/** 1 Complaint, 2 Suggestion */
export enum FeedbackType { Complaint = 1, Suggestion = 2 }
/** 1 New, 2 In progress, 3 Resolved, 4 Closed */
export enum FeedbackStatus { New = 1, InProgress = 2, Resolved = 3, Closed = 4 }
/** 1 Parent, 2 Teacher, 3 Driver */
export enum FeedbackSenderType { Parent = 1, Teacher = 2, Driver = 3,
  /** A student with their own login (parent app) */
  Student = 4 }

export const FEEDBACK_TYPES = [
  { value: FeedbackType.Complaint, key: 'feedback.types.complaint', badge: 'bg-danger', icon: 'pe-7s-attention' },
  { value: FeedbackType.Suggestion, key: 'feedback.types.suggestion', badge: 'bg-info', icon: 'pe-7s-light' }
];
export const FEEDBACK_STATUSES = [
  { value: FeedbackStatus.New, key: 'feedback.statuses.new', badge: 'bg-warning text-dark' },
  { value: FeedbackStatus.InProgress, key: 'feedback.statuses.inProgress', badge: 'bg-primary' },
  { value: FeedbackStatus.Resolved, key: 'feedback.statuses.resolved', badge: 'bg-success' },
  { value: FeedbackStatus.Closed, key: 'feedback.statuses.closed', badge: 'bg-secondary' }
];
export const FEEDBACK_SENDERS = [
  { value: FeedbackSenderType.Parent, key: 'feedback.senders.parent', icon: 'pe-7s-home' },
  { value: FeedbackSenderType.Teacher, key: 'feedback.senders.teacher', icon: 'pe-7s-study' },
  { value: FeedbackSenderType.Driver, key: 'feedback.senders.driver', icon: 'pe-7s-car' },
  { value: FeedbackSenderType.Student, key: 'feedback.senders.student', icon: 'pe-7s-users' }
];

/** A complaint / suggestion from an app (Notification service, api/feedback) */
export interface Feedback {
  id: string;
  type: FeedbackType;
  subject: string;
  message: string;
  senderType: FeedbackSenderType;
  senderId: string;
  senderName: string;
  studentId: string | null;
  studentName: string | null;
  status: FeedbackStatus;
  reply: string | null;
  repliedAt: string | null;
  createdOn: string;
}

@Injectable({ providedIn: 'root' })
export class FeedbackService {
  private readonly endpoint = '/api/feedback';

  constructor(private apiService: ApiService) {}

  getAll(): Observable<ApiResponse<Feedback[]>> {
    return this.apiService.get<ApiResponse<Feedback[]>>(`${this.endpoint}/get-all`);
  }

  /** Reply and / or change the status; a new reply notifies the sender in their app */
  reply(id: string, reply: string | null, status: FeedbackStatus): Observable<ApiResponse<Feedback>> {
    return this.apiService.put<ApiResponse<Feedback>>(`${this.endpoint}/reply/${id}`, { reply, status });
  }

  delete(id: string): Observable<ApiResponse<unknown>> {
    return this.apiService.delete<ApiResponse<unknown>>(`${this.endpoint}/delete/${id}`);
  }
}
