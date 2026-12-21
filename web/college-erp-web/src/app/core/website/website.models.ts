export type WebsitePublishStatus = 'Draft' | 'InReview' | 'Published' | 'Archived';
export type WebsiteContentType = 'News' | 'Event' | 'Announcement';
export type WebsiteMediaType = 'Photo' | 'Video';
export type WebsiteNavLocation = 'Header' | 'Footer';
export type ContactInquiryStatus = 'New' | 'InProgress' | 'Resolved' | 'Spam';

export interface WebsiteSiteConfigDto {
  id: string;
  collegeId: string;
  collegeSlug: string;
  collegeName: string;
  isPublished: boolean;
  siteTitle: string;
  tagline: string;
  heroBadge: string;
  heroHeadline: string;
  heroSubheadline: string;
  heroCtaText: string;
  heroCtaUrl: string;
  secondaryCtaText: string;
  secondaryCtaUrl: string;
  heroImageUrl?: string | null;
  aboutSummary: string;
  visionStatement: string;
  missionStatement: string;
  principalMessage?: string | null;
  principalName?: string | null;
  primaryColor: string;
  secondaryColor: string;
  accentColor: string;
  fontFamily: string;
  showAdmissionsBanner: boolean;
  admissionsBannerText?: string | null;
  footerAboutText?: string | null;
  contactAddressOverride?: string | null;
  contactEmailOverride?: string | null;
  contactPhoneOverride?: string | null;
  socialLinksJson: string;
  seoTitleTemplate: string;
  metaDescription: string;
  metaKeywords: string;
  ogImageUrl?: string | null;
  canonicalBaseUrl?: string | null;
  robotsIndex: boolean;
  publishedAtUtc?: string | null;
  publishedBy?: string | null;
  updatedAtUtc?: string | null;
}

export interface UpdateWebsiteSiteConfigRequest {
  collegeId?: string | null;
  siteTitle: string;
  tagline: string;
  heroBadge: string;
  heroHeadline: string;
  heroSubheadline: string;
  heroCtaText: string;
  heroCtaUrl: string;
  secondaryCtaText: string;
  secondaryCtaUrl: string;
  heroImageUrl?: string | null;
  aboutSummary: string;
  visionStatement: string;
  missionStatement: string;
  principalMessage?: string | null;
  principalName?: string | null;
  primaryColor: string;
  secondaryColor: string;
  accentColor: string;
  fontFamily: string;
  showAdmissionsBanner: boolean;
  admissionsBannerText?: string | null;
  footerAboutText?: string | null;
  contactAddressOverride?: string | null;
  contactEmailOverride?: string | null;
  contactPhoneOverride?: string | null;
  socialLinksJson: string;
  seoTitleTemplate: string;
  metaDescription: string;
  metaKeywords: string;
  ogImageUrl?: string | null;
  canonicalBaseUrl?: string | null;
  robotsIndex: boolean;
}

export interface WebsiteNavigationItemDto {
  id: string;
  location: WebsiteNavLocation;
  label: string;
  urlOrSlug: string;
  isExternal: boolean;
  openInNewTab: boolean;
  displayOrder: number;
  isVisible: boolean;
  sectionGroup?: string | null;
}

export interface UpsertWebsiteNavigationRequest {
  collegeId?: string | null;
  location: WebsiteNavLocation;
  label: string;
  urlOrSlug: string;
  isExternal: boolean;
  openInNewTab: boolean;
  displayOrder: number;
  isVisible: boolean;
  sectionGroup?: string | null;
}

export interface WebsitePageDto {
  id: string;
  slug: string;
  title: string;
  summary: string;
  bodyMarkdown: string;
  heroImageUrl?: string | null;
  templateKey: string;
  displayOrder: number;
  status: WebsitePublishStatus;
  metaTitle?: string | null;
  metaDescription?: string | null;
  metaKeywords?: string | null;
  publishedAtUtc?: string | null;
  publishedBy?: string | null;
  reviewedBy?: string | null;
  reviewNotes?: string | null;
  updatedAtUtc?: string | null;
}

export interface UpsertWebsitePageRequest {
  collegeId?: string | null;
  slug: string;
  title: string;
  summary: string;
  bodyMarkdown: string;
  heroImageUrl?: string | null;
  templateKey: string;
  displayOrder: number;
  metaTitle?: string | null;
  metaDescription?: string | null;
  metaKeywords?: string | null;
}

export interface WebsiteContentItemDto {
  id: string;
  contentType: WebsiteContentType;
  slug: string;
  title: string;
  summary: string;
  bodyMarkdown: string;
  categoryTag?: string | null;
  coverImageUrl?: string | null;
  eventStartUtc?: string | null;
  eventEndUtc?: string | null;
  eventLocation?: string | null;
  isFeatured: boolean;
  status: WebsitePublishStatus;
  metaTitle?: string | null;
  metaDescription?: string | null;
  publishedAtUtc?: string | null;
  publishedBy?: string | null;
  reviewedBy?: string | null;
  reviewNotes?: string | null;
  updatedAtUtc?: string | null;
}

export interface UpsertWebsiteContentRequest {
  collegeId?: string | null;
  contentType: WebsiteContentType;
  slug: string;
  title: string;
  summary: string;
  bodyMarkdown: string;
  categoryTag?: string | null;
  coverImageUrl?: string | null;
  eventStartUtc?: string | null;
  eventEndUtc?: string | null;
  eventLocation?: string | null;
  isFeatured: boolean;
  metaTitle?: string | null;
  metaDescription?: string | null;
}

export interface ContentWorkflowTransitionRequest {
  collegeId?: string | null;
  action: 'SubmitForReview' | 'Publish' | 'RejectToDraft' | 'Archive';
  notes?: string | null;
}

export interface WebsiteMediaItemDto {
  id: string;
  mediaType: WebsiteMediaType;
  title: string;
  description?: string | null;
  albumName: string;
  altText: string;
  mediaUrl?: string | null;
  thumbnailUrl?: string | null;
  hasStoredFile: boolean;
  fileName?: string | null;
  contentType?: string | null;
  fileSizeBytes: number;
  displayOrder: number;
  isFeatured: boolean;
  isPublished: boolean;
  publishedAtUtc?: string | null;
}

export interface UpsertWebsiteMediaRequest {
  collegeId?: string | null;
  mediaType: WebsiteMediaType;
  title: string;
  description?: string | null;
  albumName: string;
  altText: string;
  mediaUrl?: string | null;
  thumbnailUrl?: string | null;
  displayOrder: number;
  isFeatured: boolean;
  isPublished: boolean;
}

export interface WebsiteDownloadItemDto {
  id: string;
  title: string;
  category: string;
  description?: string | null;
  fileName: string;
  contentType: string;
  fileSizeBytes: number;
  hasStoredFile: boolean;
  externalUrl?: string | null;
  displayOrder: number;
  isPublished: boolean;
  downloadCount: number;
  publishedAtUtc?: string | null;
}

export interface UpsertWebsiteDownloadRequest {
  collegeId?: string | null;
  title: string;
  category: string;
  description?: string | null;
  fileName?: string | null;
  externalUrl?: string | null;
  displayOrder: number;
  isPublished: boolean;
}

export interface WebsiteContactSubmissionDto {
  id: string;
  fullName: string;
  email: string;
  phoneNumber?: string | null;
  subject: string;
  departmentInterest?: string | null;
  message: string;
  status: ContactInquiryStatus;
  assignedToEmail?: string | null;
  responseNotes?: string | null;
  createdAtUtc: string;
  resolvedAtUtc?: string | null;
}

export interface UpdateContactSubmissionRequest {
  collegeId?: string | null;
  status: ContactInquiryStatus;
  assignedToEmail?: string | null;
  responseNotes?: string | null;
}

export interface SitemapUrlEntryDto {
  loc: string;
  changeFreq: string;
  priority: string;
  lastModifiedUtc?: string | null;
}

export interface WebsiteSitemapPreviewDto {
  collegeSlug: string;
  sitemapEndpoint: string;
  robotsIndex: boolean;
  entries: SitemapUrlEntryDto[];
}

export interface WebsiteCmsOverviewDto {
  config: WebsiteSiteConfigDto;
  totalPages: number;
  publishedPages: number;
  pendingReviewPages: number;
  totalContentItems: number;
  publishedContentItems: number;
  pendingReviewContentItems: number;
  totalMediaItems: number;
  totalDownloadItems: number;
  totalDownloadHits: number;
  openContactInquiries: number;
}

export interface PublicWebsiteDirectoryItemDto {
  collegeId: string;
  slug: string;
  name: string;
  shortName?: string | null;
  tagline: string;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  accreditationGrade?: string | null;
  establishedYear?: number | null;
  primaryColor: string;
  secondaryColor: string;
  hasLogo: boolean;
  openAdmissionCyclesCount: number;
  departmentCount: number;
  courseCount: number;
}

export interface PublicCollegeBrandDto {
  collegeId: string;
  slug: string;
  name: string;
  shortName?: string | null;
  affiliationNumber?: string | null;
  accreditationGrade?: string | null;
  establishedYear?: number | null;
  address?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
  postalCode?: string | null;
  email?: string | null;
  supportEmail?: string | null;
  phoneNumber?: string | null;
  hasLogo: boolean;
  currentAcademicYear: string;
}

export interface PublicDepartmentDto {
  id: string;
  code: string;
  name: string;
  shortName?: string | null;
  headOfDepartmentName?: string | null;
  email?: string | null;
  description?: string | null;
  courseCount: number;
  facultyCount: number;
}

export interface PublicCourseDto {
  id: string;
  code: string;
  name: string;
  description?: string | null;
  programName: string;
  degreeLevel: string;
  departmentName: string;
  durationYears: number;
  totalSemesters: number;
  deliveryMode: string;
  intakeCapacity: number;
}

export interface PublicFacultyDto {
  id: string;
  fullName: string;
  designation: string;
  specialization?: string | null;
  departmentName?: string | null;
  officeLocation?: string | null;
  email: string;
  photoUrl?: string | null;
}

export interface PublicAdmissionCycleDto {
  id: string;
  code: string;
  title: string;
  announcementSummary: string;
  startDate: string;
  endDate: string;
  applicationFeeAmount: number;
  currencyCode: string;
  defaultMinimumPercentage: number;
  requiresEntranceExam: boolean;
  applyUrl: string;
}

export interface PublicAnnouncementDto {
  id: string;
  title: string;
  summary: string;
  category: string;
  priority: string;
  isPinned: boolean;
  publishedAtUtc?: string | null;
  slug?: string | null;
}

export interface PublicPlacementCompanyDto {
  name: string;
  industry: string;
  tier: string;
  headquartersCity?: string | null;
  websiteUrl?: string | null;
}

export interface PublicAlumniHighlightDto {
  graduationYear: number;
  companyName: string;
  jobTitle: string;
  location?: string | null;
  annualPackage?: number | null;
  currencyCode: string;
}

export interface PublicPlacementHighlightsDto {
  approvedCompaniesCount: number;
  activeDrivesCount: number;
  totalOffersIssued: number;
  highestPackageCtc: number;
  averagePackageCtc: number;
  currencyCode: string;
  featuredCompanies: PublicPlacementCompanyDto[];
  alumniHighlights: PublicAlumniHighlightDto[];
}

export interface PublicSeoDto {
  title: string;
  metaDescription: string;
  metaKeywords: string;
  ogImageUrl?: string | null;
  canonicalUrl?: string | null;
  robotsIndex: boolean;
  sitemapPath: string;
}

export interface PublicCollegeWebsiteDto {
  college: PublicCollegeBrandDto;
  config: WebsiteSiteConfigDto;
  headerNavigation: WebsiteNavigationItemDto[];
  footerNavigation: WebsiteNavigationItemDto[];
  departments: PublicDepartmentDto[];
  courses: PublicCourseDto[];
  faculty: PublicFacultyDto[];
  admissionCycles: PublicAdmissionCycleDto[];
  pages: WebsitePageDto[];
  news: WebsiteContentItemDto[];
  events: WebsiteContentItemDto[];
  announcements: PublicAnnouncementDto[];
  photoGallery: WebsiteMediaItemDto[];
  videoGallery: WebsiteMediaItemDto[];
  placementHighlights: PublicPlacementHighlightsDto;
  downloads: WebsiteDownloadItemDto[];
  seo: PublicSeoDto;
}

export interface SubmitContactFormRequest {
  fullName: string;
  email: string;
  phoneNumber?: string | null;
  subject: string;
  departmentInterest?: string | null;
  message: string;
}
