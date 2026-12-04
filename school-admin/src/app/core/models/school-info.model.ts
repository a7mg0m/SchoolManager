/**
 * School Info Model
 * Represents school information and settings with bilingual support
 */
export interface SchoolInfo {
  id?: string;
  nameAr: string;
  nameEn: string;
  address?: string;
  phone?: string;
  email?: string;
  logo?: string | null;
  /** School location on the map (WGS84 degrees); both set or both null */
  latitude?: number | null;
  longitude?: number | null;
  /** Where the school is and who runs it (shown in the apps and on the insurance cards) */
  governorate?: string | null;
  city?: string | null;
  principalName?: string | null;
  /** School album (returned by the API; managed with the album upload / delete endpoints) */
  album?: SchoolAlbumItem[];
}

/**
 * School details printed only on the students' health insurance cards
 * (GET /api/school-info/card-details: staff only, not part of SchoolInfo)
 */
export interface SchoolCardDetails {
  specialistClinic: string | null;
  hospital: string | null;
  insuranceBranchManager: string | null;
}

/**
 * A file of the school album (backend SchoolAlbumItemDto).
 * url is a path on the server, e.g. "/upload/school-album/3f2a….jpg" (served through the gateway).
 */
export interface SchoolAlbumItem {
  id: string;
  url: string;
  fileName: string;
  contentType: string;
  /** "image" or "video" */
  mediaType?: 'image' | 'video';
  /** Bytes */
  size: number;
  uploadedOn: string;
}

/**
 * Request model for creating a new school info
 */
export interface CreateSchoolInfoRequest {
  nameAr: string;
  nameEn: string;
  address?: string;
  phone?: string;
  email?: string;
  logo?: string | null;
  /** School location on the map (WGS84 degrees); both set or both null */
  latitude?: number | null;
  longitude?: number | null;
  /** Where the school is and who runs it (shown in the apps and on the insurance cards) */
  governorate?: string | null;
  city?: string | null;
  principalName?: string | null;
  cardDetails?: SchoolCardDetails;
}

/**
 * Request model for updating school info
 */
export interface UpdateSchoolInfoRequest {
  id: string;
  nameAr: string;
  nameEn: string;
  address?: string;
  phone?: string;
  email?: string;
  logo?: string | null;
  /** School location on the map (WGS84 degrees); both set or both null */
  latitude?: number | null;
  longitude?: number | null;
  /** Where the school is and who runs it (shown in the apps and on the insurance cards) */
  governorate?: string | null;
  city?: string | null;
  principalName?: string | null;
  /** Replaces all five values; left out: the saved ones are kept */
  cardDetails?: SchoolCardDetails;
}

/**
 * API Response wrapper returned by the backend
 */
export interface SchoolInfoApiResponse<T> {
  status: number;
  insertedId: string | null;
  message: string;
  data: T | null;
  errors: any;
}

/**
 * API Response for single school info
 */
export type SchoolInfoResponse = SchoolInfoApiResponse<SchoolInfo>;

/**
 * API Response for school info operations
 */
export type SchoolInfoSingleResponse = SchoolInfoApiResponse<SchoolInfo>;
