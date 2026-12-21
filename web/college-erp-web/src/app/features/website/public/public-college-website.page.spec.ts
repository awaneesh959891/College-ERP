import { TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { beforeAll, describe, expect, it, vi } from 'vitest';
import { NotificationService } from '@core/services/notification.service';
import { ThemeService } from '@core/services/theme.service';
import { WebsiteApiService } from '@core/website/website-api.service';
import { PublicCollegeWebsitePage } from './public-college-website.page';

describe('PublicCollegeWebsitePage', () => {
  beforeAll(() => {
    if (typeof window.ResizeObserver === 'undefined') {
      window.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      } as unknown as typeof ResizeObserver;
    }
  });

  it('renders college branding hero carousel, mega-menus, notice board, departments, courses, faculty, placements, downloads, and contact form', async () => {
    await TestBed.configureTestingModule({
      imports: [PublicCollegeWebsitePage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        {
          provide: ActivatedRoute,
          useValue: {
            paramMap: of(convertToParamMap({ slug: 'alpha-tech' })),
            snapshot: {
              paramMap: convertToParamMap({ slug: 'alpha-tech' }),
              queryParamMap: convertToParamMap({})
            }
          }
        },
        { provide: ThemeService, useValue: { isDark: () => false, toggleDarkMode: vi.fn() } },
        { provide: NotificationService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: WebsiteApiService,
          useValue: {
            getPublicWebsite: () =>
              of({
                college: {
                  collegeId: 'col-1',
                  slug: 'alpha-tech',
                  name: 'Alpha Tech University',
                  shortName: 'ATU',
                  affiliationNumber: 'AICTE-9901',
                  accreditationGrade: 'NAAC A+',
                  establishedYear: 1999,
                  city: 'Austin',
                  email: 'info@alphatech.edu',
                  phoneNumber: '+91-522-4000100',
                  hasLogo: false,
                  currentAcademicYear: '2026-2027'
                },
                config: {
                  id: 'cfg-1',
                  collegeId: 'col-1',
                  collegeSlug: 'alpha-tech',
                  collegeName: 'Alpha Tech University',
                  isPublished: true,
                  siteTitle: 'Alpha Tech University',
                  tagline: 'Innovate with purpose',
                  heroBadge: 'Fall 2027 Intake',
                  heroHeadline: 'Build Next-Gen Engineering Careers',
                  heroSubheadline: 'World-class faculty and laboratories',
                  heroCtaText: 'Apply for Admission',
                  heroCtaUrl: '/admissions/portal/alpha-tech',
                  secondaryCtaText: 'Explore Courses',
                  secondaryCtaUrl: '#courses',
                  aboutSummary: 'Premier engineering university.',
                  visionStatement: 'Global research excellence.',
                  missionStatement: 'Empower learners everywhere.',
                  primaryColor: '#002147',
                  secondaryColor: '#b50000',
                  accentColor: '#eab308',
                  fontFamily: 'Inter',
                  showAdmissionsBanner: true,
                  admissionsBannerText: 'Applications open for 2027',
                  socialLinksJson: JSON.stringify({
                    social: { linkedin: 'https://linkedin.com/school/alpha-tech' },
                    affiliationBadges: ['AICTE Approved'],
                    quickPills: [{ label: 'Exam Timetable', url: '#notices', accent: 'crimson' }]
                  }),
                  seoTitleTemplate: '{page} • ATU',
                  metaDescription: 'ATU public site',
                  metaKeywords: 'engineering, atu',
                  robotsIndex: true
                },
                headerNavigation: [
                  { id: 'n1', location: 'Header', label: 'Departments', urlOrSlug: '#departments', isExternal: false, openInNewTab: false, displayOrder: 1, isVisible: true, sectionGroup: 'Primary' },
                  { id: 'n2', location: 'Header', label: 'Mission & Vision', urlOrSlug: '#about', isExternal: false, openInNewTab: false, displayOrder: 2, isVisible: true, sectionGroup: 'Know Us' }
                ],
                footerNavigation: [
                  { id: 'n3', location: 'Footer', label: 'Apply', urlOrSlug: '/admissions/portal/alpha-tech', isExternal: false, openInNewTab: false, displayOrder: 1, isVisible: true, sectionGroup: 'Admissions' }
                ],
                departments: [{ id: 'd1', code: 'CSE', name: 'Computer Science', courseCount: 2, facultyCount: 5 }],
                courses: [{ id: 'c1', code: 'BTECH-CS', name: 'B.Tech Computer Science', programName: 'B.Tech', degreeLevel: 'Undergraduate', departmentName: 'Computer Science', durationYears: 4, totalSemesters: 8, deliveryMode: 'FullTime', intakeCapacity: 120 }],
                faculty: [{ id: 'f1', fullName: 'Dr. Elena Rostova', designation: 'Professor', specialization: 'Distributed Systems', departmentName: 'Computer Science', email: 'elena@alphatech.edu' }],
                admissionCycles: [{ id: 'a1', code: 'FALL27', title: 'Fall 2027 B.Tech Intake', announcementSummary: 'Apply before June', startDate: '2026-12-01', endDate: '2027-06-30', applicationFeeAmount: 1000, currencyCode: 'INR', defaultMinimumPercentage: 75, requiresEntranceExam: true, applyUrl: '/admissions/portal/alpha-tech' }],
                pages: [],
                news: [{ id: 'news-1', contentType: 'News', slug: 'ai-lab-launch', title: 'New AI Robotics Lab Opens', summary: 'Next-gen robotics hub live.', bodyMarkdown: 'Full details', isFeatured: true, status: 'Published' }],
                events: [],
                announcements: [{ id: 'ann-1', title: 'End-Semester Exam Datesheet', summary: 'Theory examinations begin 10 Dec.', category: 'Examination', priority: 'High', isPinned: true }],
                photoGallery: [
                  { id: 'hero-1', mediaType: 'Photo', title: 'Build Next-Gen Engineering Careers', description: 'Flagship campus laboratories', albumName: 'Hero Slider', altText: 'Campus Hero', mediaUrl: '/assets/hero1.jpg', hasStoredFile: false, fileSizeBytes: 0, displayOrder: 1, isFeatured: true, isPublished: true },
                  { id: 'pic-1', mediaType: 'Photo', title: 'Robotics Atrium', albumName: 'Campus Life', altText: 'Robotics Atrium', mediaUrl: '/assets/atrium.jpg', hasStoredFile: false, fileSizeBytes: 0, displayOrder: 2, isFeatured: false, isPublished: true }
                ],
                videoGallery: [],
                placementHighlights: {
                  approvedCompaniesCount: 14,
                  activeDrivesCount: 3,
                  totalOffersIssued: 85,
                  highestPackageCtc: 2400000,
                  averagePackageCtc: 850000,
                  currencyCode: 'INR',
                  featuredCompanies: [{ name: 'CloudScale Corp', industry: 'Software', tier: 'Dream' }],
                  alumniHighlights: []
                },
                downloads: [{ id: 'dl-1', title: 'Academic Prospectus 2027', category: 'Admissions', fileName: 'prospectus.pdf', contentType: 'application/pdf', fileSizeBytes: 1024, hasStoredFile: true, displayOrder: 1, isPublished: true, downloadCount: 42 }],
                seo: { title: 'Home • ATU', metaDescription: 'ATU public site', metaKeywords: 'engineering, atu', robotsIndex: true, sitemapPath: '/api/v1/public/website/alpha-tech/sitemap.xml' }
              }),
            getPublicLogoUrl: (s: string) => `/api/v1/public/website/${s}/logo`,
            getPublicMediaFileUrl: (s: string, id: string) => `/api/v1/public/website/${s}/media/${id}/file`,
            getPublicDownloadFileUrl: (s: string, id: string) => `/api/v1/public/website/${s}/downloads/${id}/file`,
            getSitemapXmlUrl: (s: string) => `/api/v1/public/website/${s}/sitemap.xml`
          }
        }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(PublicCollegeWebsitePage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 0));
    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Build Next-Gen Engineering Careers');
    expect(text).toContain('Know Us');
    expect(text).toContain('End-Semester Exam Datesheet');
    expect(text).toContain('Exam Timetable');
    expect(text).toContain('AICTE Approved');
    expect(text).toContain('Computer Science');
    expect(text).toContain('B.Tech Computer Science');
    expect(text).toContain('Dr. Elena Rostova');
    expect(text).toContain('CloudScale Corp');
    expect(text).toContain('Academic Prospectus 2027');
    expect(text).toContain('Robotics Atrium');
  });
});
