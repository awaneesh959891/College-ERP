import { describe, expect, it } from 'vitest';
import {
  WEBSITE_SYSTEM_ALBUMS,
  createEmptyPortalMeta,
  isSafePortalUrl,
  isSystemPortalAlbum,
  parsePortalMeta,
  serializePortalMeta
} from './website-portal-meta.util';

describe('website-portal-meta.util', () => {
  it('handles empty, array, legacy object, and malformed JSON safely', () => {
    expect(parsePortalMeta(null)).toEqual(createEmptyPortalMeta());
    expect(parsePortalMeta('[]')).toEqual(createEmptyPortalMeta());
    expect(parsePortalMeta('{invalid json')).toEqual(createEmptyPortalMeta());

    const legacyArray = parsePortalMeta(
      JSON.stringify([
        { platform: 'facebook', url: 'https://facebook.com/college' },
        { platform: 'yt', url: 'https://youtube.com/@college' },
        { platform: 'linkedin', url: 'javascript:alert(1)' }
      ])
    );
    expect(legacyArray.social.facebook).toBe('https://facebook.com/college');
    expect(legacyArray.social.youtube).toBe('https://youtube.com/@college');
    expect(legacyArray.social.linkedin).toBe('');
  });

  it('round-trips structured portal metadata and enforces 1950-char limit', () => {
    const meta = createEmptyPortalMeta();
    meta.social.instagram = 'https://instagram.com/campus';
    meta.social.whatsapp = 'https://wa.me/919999999999';
    meta.registrationAlertText = 'Registration Deadline 30 June';
    meta.feedbackPortalLabel = 'IQAC Feedback';
    meta.feedbackPortalUrl = 'https://feedback.example.edu';
    meta.affiliationBadges = ['AICTE Approved', 'NAAC A+'];
    meta.quickPills = [
      { label: 'Exam Notice', url: '#notices', accent: 'crimson' },
      { label: 'Unsafe', url: 'javascript:void(0)', accent: 'navy' }
    ];
    meta.chairmanName = 'Dr. S. K. Sharma';
    meta.chairmanTitle = 'Patron Desk';
    meta.chairmanMessage = 'X'.repeat(2500);

    const serialized = serializePortalMeta(meta);
    expect(serialized.length).toBeLessThanOrEqual(1950);

    const parsed = parsePortalMeta(serialized);
    expect(parsed.social.instagram).toBe('https://instagram.com/campus');
    expect(parsed.registrationAlertText).toBe('Registration Deadline 30 June');
    expect(parsed.affiliationBadges).toEqual(['AICTE Approved', 'NAAC A+']);
    expect(parsed.quickPills).toHaveLength(1);
    expect(parsed.quickPills[0].label).toBe('Exam Notice');
  });

  it('validates safe portal URLs and identifies system albums', () => {
    expect(isSafePortalUrl('#admissions')).toBe(true);
    expect(isSafePortalUrl('/site/northstar')).toBe(true);
    expect(isSafePortalUrl('https://northstar.edu.in')).toBe(true);
    expect(isSafePortalUrl('javascript:alert(1)')).toBe(false);

    expect(isSystemPortalAlbum(WEBSITE_SYSTEM_ALBUMS.HERO_SLIDER)).toBe(true);
    expect(isSystemPortalAlbum('hero slider')).toBe(true);
    expect(isSystemPortalAlbum('Campus Life')).toBe(false);
  });
});
