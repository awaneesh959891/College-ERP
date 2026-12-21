import {
  BOARD_NAME_DROPDOWN_OPTIONS,
  CATEGORY_DROPDOWN_OPTIONS,
  GENDER_DROPDOWN_OPTIONS,
  PREFERRED_COURSE_DROPDOWN_OPTIONS,
  STANDARD_DOCUMENT_CHECKLIST,
  SUGGESTED_DROPDOWN_PRESETS,
  isFilenameAllowedForAcceptedTypes,
  normalizeAcceptedTypesToHtmlAccept
} from './admission-form-presets';

describe('Admission Form Presets & Document Checklist', () => {
  it('defines exact suggested dropdown presets for Gender, Category, Board Name, and Preferred Course', () => {
    expect(SUGGESTED_DROPDOWN_PRESETS.map((p) => p.label)).toEqual([
      'Gender',
      'Category',
      'Board Name',
      'Preferred Course'
    ]);

    expect(GENDER_DROPDOWN_OPTIONS).toEqual(['Male', 'Female', 'Other', 'Prefer not to say']);
    expect(CATEGORY_DROPDOWN_OPTIONS).toEqual(['General', 'OBC', 'SC', 'ST', 'EWS']);
    expect(BOARD_NAME_DROPDOWN_OPTIONS).toEqual(['CBSE', 'ICSE/ISC', 'State Board', 'Other']);
    expect(PREFERRED_COURSE_DROPDOWN_OPTIONS).toEqual(['B.Tech', 'BCA', 'BBA', 'B.Com', 'B.Sc', 'BA']);
  });

  it('defines the complete 14-item standard admission document checklist (DOC_001..DOC_014)', () => {
    expect(STANDARD_DOCUMENT_CHECKLIST.length).toBe(14);
    expect(STANDARD_DOCUMENT_CHECKLIST[0]).toEqual({
      code: 'DOC_001',
      name: 'Class 10 Marksheet',
      required: true,
      acceptedTypes: 'PDF,JPG,PNG',
      maxSizeMb: 5
    });
    expect(STANDARD_DOCUMENT_CHECKLIST[2]).toEqual({
      code: 'DOC_003',
      name: 'Passport Size Photograph',
      required: true,
      acceptedTypes: 'JPG,PNG',
      maxSizeMb: 5
    });
    expect(STANDARD_DOCUMENT_CHECKLIST[10]).toEqual({
      code: 'DOC_011',
      name: 'Entrance Examination Scorecard',
      required: true,
      acceptedTypes: 'PDF,JPG,PNG',
      maxSizeMb: 5
    });
    expect(STANDARD_DOCUMENT_CHECKLIST[13]).toEqual({
      code: 'DOC_014',
      name: 'Parent/Guardian Identity Proof',
      required: false,
      acceptedTypes: 'PDF,JPG,PNG',
      maxSizeMb: 5
    });

    const requiredCount = STANDARD_DOCUMENT_CHECKLIST.filter((d) => d.required).length;
    const optionalCount = STANDARD_DOCUMENT_CHECKLIST.filter((d) => !d.required).length;
    expect(requiredCount).toBe(8);
    expect(optionalCount).toBe(6);
  });

  it('normalizes comma-separated accepted file types into HTML accept attributes and validates filenames', () => {
    expect(normalizeAcceptedTypesToHtmlAccept('PDF,JPG,PNG')).toBe('.pdf,.jpg,.jpeg,.png');
    expect(normalizeAcceptedTypesToHtmlAccept('JPG,PNG')).toBe('.jpg,.jpeg,.png');

    expect(isFilenameAllowedForAcceptedTypes('photo.jpeg', 'JPG,PNG')).toBe(true);
    expect(isFilenameAllowedForAcceptedTypes('photo.pdf', 'JPG,PNG')).toBe(false);
    expect(isFilenameAllowedForAcceptedTypes('marksheet.pdf', 'PDF,JPG,PNG')).toBe(true);
  });
});
