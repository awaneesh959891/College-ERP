import { AdmissionRequiredDocumentSpec } from './admissions.models';

export interface SuggestedDropdownPreset {
  id: 'gender' | 'category' | 'board_name' | 'preferred_course';
  label: string;
  key: string;
  placeholder: string;
  options: readonly string[];
}

export const GENDER_DROPDOWN_OPTIONS: readonly string[] = [
  'Male',
  'Female',
  'Other',
  'Prefer not to say'
];

export const CATEGORY_DROPDOWN_OPTIONS: readonly string[] = [
  'General',
  'OBC',
  'SC',
  'ST',
  'EWS'
];

export const BOARD_NAME_DROPDOWN_OPTIONS: readonly string[] = [
  'CBSE',
  'ICSE/ISC',
  'State Board',
  'Other'
];

export const PREFERRED_COURSE_DROPDOWN_OPTIONS: readonly string[] = [
  'B.Tech',
  'BCA',
  'BBA',
  'B.Com',
  'B.Sc',
  'BA'
];

export const SUGGESTED_DROPDOWN_PRESETS: readonly SuggestedDropdownPreset[] = [
  {
    id: 'gender',
    label: 'Gender',
    key: 'gender_preference',
    placeholder: 'Select gender',
    options: GENDER_DROPDOWN_OPTIONS
  },
  {
    id: 'category',
    label: 'Category',
    key: 'category_preference',
    placeholder: 'Select category',
    options: CATEGORY_DROPDOWN_OPTIONS
  },
  {
    id: 'board_name',
    label: 'Board Name',
    key: 'board_name',
    placeholder: 'Select qualifying board',
    options: BOARD_NAME_DROPDOWN_OPTIONS
  },
  {
    id: 'preferred_course',
    label: 'Preferred Course',
    key: 'preferred_course_interest',
    placeholder: 'Select preferred course',
    options: PREFERRED_COURSE_DROPDOWN_OPTIONS
  }
];

export const ACCEPTED_FILE_TYPE_PRESETS: readonly string[] = [
  'PDF,JPG,PNG',
  'JPG,PNG',
  'PDF',
  'PDF,JPG,PNG,WEBP'
];

export const STANDARD_DOCUMENT_CHECKLIST: readonly AdmissionRequiredDocumentSpec[] = [
  { code: 'DOC_001', name: 'Class 10 Marksheet', required: true, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_002', name: 'Class 12 Marksheet', required: true, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_003', name: 'Passport Size Photograph', required: true, acceptedTypes: 'JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_004', name: 'Applicant Signature', required: true, acceptedTypes: 'JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_005', name: 'Government Identity Proof', required: true, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_006', name: 'Transfer Certificate', required: true, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_007', name: 'Character Certificate', required: true, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_008', name: 'Migration Certificate', required: false, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_009', name: 'Caste Certificate', required: false, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_010', name: 'Income Certificate', required: false, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_011', name: 'Entrance Examination Scorecard', required: true, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_012', name: 'Domicile Certificate', required: false, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_013', name: 'Disability Certificate', required: false, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 },
  { code: 'DOC_014', name: 'Parent/Guardian Identity Proof', required: false, acceptedTypes: 'PDF,JPG,PNG', maxSizeMb: 5 }
];

/**
 * Normalizes human-friendly extension lists like "PDF,JPG,PNG" or ".pdf,.jpg,.png"
 * into an HTML file input `accept` string (including `.jpeg` whenever `jpg` is allowed).
 */
export function normalizeAcceptedTypesToHtmlAccept(acceptedTypes?: string | null): string {
  if (!acceptedTypes || !acceptedTypes.trim()) {
    return '.pdf,.jpg,.jpeg,.png';
  }

  const tokens = acceptedTypes
    .split(/[,\s;/]+/)
    .map((t) => t.trim().replace(/^\./, '').toLowerCase())
    .filter(Boolean);

  if (tokens.length === 0) {
    return '.pdf,.jpg,.jpeg,.png';
  }

  const expanded = new Set<string>();
  for (const token of tokens) {
    expanded.add(`.${token}`);
    if (token === 'jpg') {
      expanded.add('.jpeg');
    }
  }
  return Array.from(expanded).join(',');
}

export function isFilenameAllowedForAcceptedTypes(fileName: string, acceptedTypes?: string | null): boolean {
  const acceptStr = normalizeAcceptedTypesToHtmlAccept(acceptedTypes);
  const allowedExts = acceptStr.split(',').map((e) => e.trim().toLowerCase()).filter(Boolean);
  const dotIdx = fileName.lastIndexOf('.');
  if (dotIdx < 0) return false;
  const ext = fileName.slice(dotIdx).toLowerCase();
  return allowedExts.includes(ext);
}
