import { ExamType } from './exam.model';

export enum ProctorType { Teacher = 1, Employee = 2 }
export enum ProctorRole { Head = 1, Proctor = 2 }
export enum ExamAttendanceStatus { Present = 1, Absent = 2, Late = 3, Excused = 4 }

export const ATTENDANCE_STATUSES = [
  { value: ExamAttendanceStatus.Present, key: 'committees.status.present', badge: 'bg-success' },
  { value: ExamAttendanceStatus.Late, key: 'committees.status.late', badge: 'bg-warning text-dark' },
  { value: ExamAttendanceStatus.Absent, key: 'committees.status.absent', badge: 'bg-danger' },
  { value: ExamAttendanceStatus.Excused, key: 'committees.status.excused', badge: 'bg-secondary' }
];

export function attendanceStatusInfo(status: ExamAttendanceStatus | null | undefined) {
  return ATTENDANCE_STATUSES.find(s => s.value === status) ?? null;
}

/** Midterm / Final / Second final: committees, seat numbers, approval before parents see results */
export function isGradeWide(type: ExamType | number | null | undefined): boolean {
  return type === ExamType.MidTerm || type === ExamType.Final || type === ExamType.SecondFinal;
}

export interface Committee {
  id: string;
  academicYearId: string;
  committeeNumber: number;
  location: string | null;
  schoolName: string;
  stageId: string | null;
  gradeId: string | null;
  studentCount: number;
  seatedCount: number;
}

export interface CommitteeStudent {
  studentId: string;
  nameAr: string;
  nameEn: string;
  gradeId: string;
  seatNumber: number | null;
}

export interface CommitteeDetails extends Committee {
  students: CommitteeStudent[];
  namesUnavailable: boolean;
}

export interface SaveCommitteeRequest {
  academicYearId: string;
  committeeNumber: number;
  location: string | null;
  /** Empty: this school's name */
  schoolName: string | null;
  stageId: string | null;
  gradeId: string | null;
}

export interface ProctorAssignment {
  id: string;
  examId: string;
  committeeId: string;
  committeeNumber: number;
  proctorType: ProctorType;
  proctorId: string;
  proctorName: string;
  role: ProctorRole;
}

export interface PersonOption {
  id: string;
  nameAr: string;
  nameEn: string;
}

export interface ExamCommitteeOverview {
  committeeId: string;
  committeeNumber: number;
  location: string | null;
  schoolName: string;
  studentCount: number;
  present: number;
  late: number;
  absent: number;
  excused: number;
  proctors: ProctorAssignment[];
}

export interface ExamCommittees {
  examId: string;
  examType: ExamType;
  subjectId: string;
  gradeId: string;
  academicYearId: string;
  examDate: string;
  startTime: string;
  endTime: string;
  isResultApproved: boolean;
  committees: ExamCommitteeOverview[];
}

export interface AttendanceRow {
  studentId: string;
  nameAr: string;
  nameEn: string;
  seatNumber: number | null;
  status: ExamAttendanceStatus | null;
  checkInTime: string | null;
  checkOutTime: string | null;
  notes: string | null;
}

export interface AttendanceSheet {
  examId: string;
  examType: ExamType;
  subjectId: string;
  gradeId: string;
  examDate: string;
  startTime: string;
  endTime: string;
  committeeId: string;
  committeeNumber: number;
  location: string | null;
  schoolName: string;
  namesUnavailable: boolean;
  proctors: ProctorAssignment[];
  students: AttendanceRow[];
}

export interface AttendanceItem {
  studentId: string;
  status: ExamAttendanceStatus;
  checkInTime: string | null;
  checkOutTime: string | null;
  notes: string | null;
}

export interface MyCommittee {
  assignmentId: string;
  examId: string;
  examType: ExamType;
  subjectId: string;
  subjectNameAr: string;
  subjectNameEn: string;
  gradeId: string;
  examDate: string;
  startTime: string;
  endTime: string;
  committeeId: string;
  committeeNumber: number;
  location: string | null;
  schoolName: string;
  role: ProctorRole;
  studentCount: number;
  recordedCount: number;
}
