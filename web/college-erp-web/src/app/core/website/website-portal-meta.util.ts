export interface PortalSocialLinks {
  facebook: string;
  instagram: string;
  linkedin: string;
  youtube: string;
  twitter: string;
  whatsapp: string;
}

export interface PortalQuickPill {
  label: string;
  url: string;
  accent: 'crimson' | 'navy' | 'gold';
}

export interface PortalInstitutionalMeta {
  social: PortalSocialLinks;
  registrationAlertText: string;
  feedbackPortalLabel: string;
  feedbackPortalUrl: string;
  affiliationBadges: string[];
  quickPills: PortalQuickPill[];
  chairmanName: string;
  chairmanTitle: string;
  chairmanMessage: string;
}

export const WEBSITE_SYSTEM_ALBUMS = {
  HERO_SLIDER: 'Hero Slider',
  ACCREDITATIONS: 'Accreditations',
  RECRUITERS: 'Recruiters',
  LEADERSHIP: 'Leadership',
  POST_COVERS: 'Post Covers'
} as const;

export interface WebsiteAlbumPreset {
  label: string;
  value: string;
  hint: string;
}

export const WEBSITE_ALBUM_PRESETS: WebsiteAlbumPreset[] = [
  { label: 'Hero Slider', value: WEBSITE_SYSTEM_ALBUMS.HERO_SLIDER, hint: 'Full-width homepage carousel banners' },
  { label: 'Campus Life', value: 'Campus Life', hint: 'General campus gallery album' },
  { label: 'Accreditations', value: WEBSITE_SYSTEM_ALBUMS.ACCREDITATIONS, hint: 'NAAC / NBA / ISO header emblems' },
  { label: 'Recruiters', value: WEBSITE_SYSTEM_ALBUMS.RECRUITERS, hint: 'Placement partner logo carousel' },
  { label: 'Leadership', value: WEBSITE_SYSTEM_ALBUMS.LEADERSHIP, hint: 'Principal & Chairman portraits' },
  { label: 'Events & Fests', value: 'Events & Fests', hint: 'Convocations, seminars & fests' },
  { label: 'Labs & Campus', value: 'Labs & Campus', hint: 'Laboratories, library & infrastructure' }
];

const RESERVED_ALBUMS_LOWER = new Set<string>(
  Object.values(WEBSITE_SYSTEM_ALBUMS).map((a) => a.toLowerCase())
);

export function isSystemPortalAlbum(albumName?: string | null): boolean {
  return !!albumName && RESERVED_ALBUMS_LOWER.has(albumName.trim().toLowerCase());
}

export function createEmptyPortalMeta(): PortalInstitutionalMeta {
  return {
    social: {
      facebook: '',
      instagram: '',
      linkedin: '',
      youtube: '',
      twitter: '',
      whatsapp: ''
    },
    registrationAlertText: '',
    feedbackPortalLabel: '',
    feedbackPortalUrl: '',
    affiliationBadges: [],
    quickPills: [],
    chairmanName: '',
    chairmanTitle: '',
    chairmanMessage: ''
  };
}

export function isSafePortalUrl(url?: string | null): boolean {
  if (!url) return false;
  const trimmed = url.trim();
  if (!trimmed) return false;
  if (trimmed.startsWith('/') || trimmed.startsWith('#')) {
    return !trimmed.toLowerCase().includes('javascript:');
  }
  try {
    const parsed = new URL(trimmed);
    return parsed.protocol === 'http:' || parsed.protocol === 'https:';
  } catch {
    return false;
  }
}

function sanitizeSafeUrl(url: unknown): string {
  if (typeof url !== 'string') return '';
  const trimmed = url.trim();
  return isSafePortalUrl(trimmed) ? trimmed : '';
}

function normalizeSocialKey(rawKey: string): keyof PortalSocialLinks | null {
  const k = rawKey.trim().toLowerCase();
  if (k === 'facebook' || k === 'fb') return 'facebook';
  if (k === 'instagram' || k === 'ig') return 'instagram';
  if (k === 'linkedin') return 'linkedin';
  if (k === 'youtube' || k === 'yt') return 'youtube';
  if (k === 'twitter' || k === 'x') return 'twitter';
  if (k === 'whatsapp' || k === 'wa') return 'whatsapp';
  return null;
}

export function parsePortalMeta(rawJson?: string | null): PortalInstitutionalMeta {
  const result = createEmptyPortalMeta();
  if (!rawJson || !rawJson.trim()) {
    return result;
  }

  let parsed: unknown;
  try {
    parsed = JSON.parse(rawJson);
  } catch {
    return result;
  }

  if (Array.isArray(parsed)) {
    for (const entry of parsed) {
      if (entry && typeof entry === 'object') {
        const rec = entry as Record<string, unknown>;
        const platform = typeof rec['platform'] === 'string' ? rec['platform'] : typeof rec['name'] === 'string' ? rec['name'] : '';
        const key = normalizeSocialKey(platform);
        const safeUrl = sanitizeSafeUrl(rec['url'] ?? rec['href']);
        if (key && safeUrl) {
          result.social[key] = safeUrl;
        }
      }
    }
    return result;
  }

  if (!parsed || typeof parsed !== 'object') {
    return result;
  }

  const obj = parsed as Record<string, unknown>;

  // Structured social object or flat legacy social keys
  const socialSource = obj['social'] && typeof obj['social'] === 'object' ? (obj['social'] as Record<string, unknown>) : obj;
  for (const [k, v] of Object.entries(socialSource)) {
    const key = normalizeSocialKey(k);
    const safeUrl = sanitizeSafeUrl(v);
    if (key && safeUrl) {
      result.social[key] = safeUrl;
    }
  }

  if (typeof obj['registrationAlertText'] === 'string') {
    result.registrationAlertText = obj['registrationAlertText'].trim();
  }
  if (typeof obj['feedbackPortalLabel'] === 'string') {
    result.feedbackPortalLabel = obj['feedbackPortalLabel'].trim();
  }
  result.feedbackPortalUrl = sanitizeSafeUrl(obj['feedbackPortalUrl']);

  if (Array.isArray(obj['affiliationBadges'])) {
    result.affiliationBadges = obj['affiliationBadges']
      .filter((x): x is string => typeof x === 'string' && x.trim().length > 0)
      .map((x) => x.trim())
      .slice(0, 8);
  }

  if (Array.isArray(obj['quickPills'])) {
    result.quickPills = obj['quickPills']
      .filter((x): x is Record<string, unknown> => !!x && typeof x === 'object')
      .map((pill): PortalQuickPill => {
        const rawAccent = typeof pill['accent'] === 'string' ? pill['accent'].trim().toLowerCase() : 'crimson';
        const accent: 'crimson' | 'navy' | 'gold' =
          rawAccent === 'navy' || rawAccent === 'gold' ? rawAccent : 'crimson';
        return {
          label: typeof pill['label'] === 'string' ? pill['label'].trim() : '',
          url: sanitizeSafeUrl(pill['url']),
          accent
        };
      })
      .filter((p) => p.label.length > 0 && p.url.length > 0)
      .slice(0, 8);
  }

  if (typeof obj['chairmanName'] === 'string') {
    result.chairmanName = obj['chairmanName'].trim();
  }
  if (typeof obj['chairmanTitle'] === 'string') {
    result.chairmanTitle = obj['chairmanTitle'].trim();
  }
  if (typeof obj['chairmanMessage'] === 'string') {
    result.chairmanMessage = obj['chairmanMessage'].trim();
  }

  return result;
}

const MAX_SOCIAL_LINKS_JSON_LENGTH = 1950;

export function serializePortalMeta(meta: PortalInstitutionalMeta): string {
  const social: Partial<PortalSocialLinks> = {};
  (Object.keys(meta.social) as (keyof PortalSocialLinks)[]).forEach((k) => {
    const safeUrl = sanitizeSafeUrl(meta.social[k]);
    if (safeUrl) {
      social[k] = safeUrl;
    }
  });

  const payload: Record<string, unknown> = {};
  if (Object.keys(social).length > 0) {
    payload['social'] = social;
  }

  const registrationAlertText = meta.registrationAlertText.trim();
  if (registrationAlertText) {
    payload['registrationAlertText'] = registrationAlertText.slice(0, 180);
  }

  const feedbackPortalUrl = sanitizeSafeUrl(meta.feedbackPortalUrl);
  const feedbackPortalLabel = meta.feedbackPortalLabel.trim();
  if (feedbackPortalUrl) {
    payload['feedbackPortalUrl'] = feedbackPortalUrl.slice(0, 220);
    if (feedbackPortalLabel) {
      payload['feedbackPortalLabel'] = feedbackPortalLabel.slice(0, 60);
    }
  }

  const affiliationBadges = meta.affiliationBadges
    .map((b) => b.trim())
    .filter((b) => b.length > 0)
    .slice(0, 6);
  if (affiliationBadges.length > 0) {
    payload['affiliationBadges'] = affiliationBadges;
  }

  const quickPills = meta.quickPills
    .map((p) => ({
      label: p.label.trim().slice(0, 48),
      url: sanitizeSafeUrl(p.url).slice(0, 200),
      accent: p.accent === 'navy' || p.accent === 'gold' ? p.accent : ('crimson' as const)
    }))
    .filter((p) => p.label.length > 0 && p.url.length > 0)
    .slice(0, 6);
  if (quickPills.length > 0) {
    payload['quickPills'] = quickPills;
  }

  if (meta.chairmanName.trim()) {
    payload['chairmanName'] = meta.chairmanName.trim().slice(0, 100);
  }
  if (meta.chairmanTitle.trim()) {
    payload['chairmanTitle'] = meta.chairmanTitle.trim().slice(0, 80);
  }
  if (meta.chairmanMessage.trim()) {
    payload['chairmanMessage'] = meta.chairmanMessage.trim().slice(0, 650);
  }

  if (Object.keys(payload).length === 0) {
    return '[]';
  }

  let json = JSON.stringify(payload);
  if (json.length > MAX_SOCIAL_LINKS_JSON_LENGTH && typeof payload['chairmanMessage'] === 'string') {
    const excess = json.length - MAX_SOCIAL_LINKS_JSON_LENGTH;
    const truncated = payload['chairmanMessage'].slice(0, Math.max(0, payload['chairmanMessage'].length - excess - 10));
    if (truncated) {
      payload['chairmanMessage'] = truncated;
    } else {
      delete payload['chairmanMessage'];
    }
    json = JSON.stringify(payload);
  }

  if (json.length > MAX_SOCIAL_LINKS_JSON_LENGTH) {
    delete payload['quickPills'];
    json = JSON.stringify(payload);
  }

  if (json.length > MAX_SOCIAL_LINKS_JSON_LENGTH) {
    return Object.keys(social).length > 0 ? JSON.stringify({ social }) : '[]';
  }

  return json;
}
