import { ApiResponse } from './stage.model';

/** An academic year covered by the card */
export interface StudentHealthInsuranceYear {
  academicYearId: string;
  name: string;
}

/** Health insurance card data of a student (one per student) */
export interface StudentHealthInsurance {
  id: string;
  studentId: string;
  /** Text: leading zeros and separators matter. Not the national ID. */
  insuranceNumber: string | null;
  /** Oldest first */
  years: StudentHealthInsuranceYear[];
}

/** Body of POST /api/student-health-insurance/create and PUT …/update (academicYearIds replaces the saved list) */
export interface SaveStudentHealthInsuranceRequest {
  studentId: string;
  insuranceNumber: string | null;
  academicYearIds: string[];
}

export const INSURANCE_NUMBER_MAX_LENGTH = 50;

/** What is printed on the card; missing values are left blank */
export interface InsuranceCardData {
  /** Object URL of the photo, or null */
  photoUrl: string | null;
  /** Image source of the school's logo (School Info), or null; a logo that can't be shown is left out */
  logoSrc: string | null;
  studentName: string | null;
  /** Arabic names of the student's grade, class (section) and academic year, for the school ID front */
  gradeName: string | null;
  sectionName: string | null;
  academicYearName: string | null;
  years: string[];
  insuranceNumber: string | null;
  governorate: string | null;
  city: string | null;
  schoolName: string | null;
  schoolAddress: string | null;
  specialistClinic: string | null;
  hospital: string | null;
  principalName: string | null;
  insuranceBranchManager: string | null;
}

/** data is null when the student has no insurance data yet */
export type StudentHealthInsuranceResponse = ApiResponse<StudentHealthInsurance | null>;
