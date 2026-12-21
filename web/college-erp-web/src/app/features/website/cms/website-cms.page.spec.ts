import { TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { beforeAll, describe, expect, it, vi } from 'vitest';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { NotificationService } from '@core/services/notification.service';
import { WebsiteApiService } from '@core/website/website-api.service';
import { WebsiteCmsPage } from './website-cms.page';

describe('WebsiteCmsPage', () => {
  beforeAll(() => {
    if (typeof window.ResizeObserver === 'undefined') {
      window.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      } as unknown as typeof ResizeObserver;
    }
  });

  it('renders website overview metrics, site publish controls, social/masthead editors, pages workflow, and sitemap preview', async () => {
    await TestBed.configureTestingModule({
      imports: [WebsiteCmsPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        { provide: AuthService, useValue: { hasPermission: () => true, user: () => null } },
        { provide: NotificationService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: AdminCollegeContextService,
          useValue: {
            ensureInitialized: vi.fn().mockResolvedValue(undefined),
            selectedCollegeId: vi.fn().mockReturnValue('col-1'),
            selectedCollegeName: vi.fn().mockReturnValue('Alpha Tech'),
            isPlatformScope: vi.fn().mockReturnValue(false),
            colleges: vi.fn().mockReturnValue([]),
            selectCollege: vi.fn()
          }
        },
        {
          provide: WebsiteApiService,
          useValue: {
            getOverview: () =>
              of({
                config: {
                  id: 'cfg-1',
                  collegeId: 'col-1',
                  collegeSlug: 'alpha-tech',
                  collegeName: 'Alpha Tech',
                  isPublished: true,
                  siteTitle: 'Alpha Institute of Technology',
                  tagline: 'Excellence Since 1998',
                  heroBadge: 'Admissions Open',
                  heroHeadline: 'Engineering the Future',
                  heroSubheadline: 'NAAC A+ accredited campus',
                  heroCtaText: 'Apply Now',
                  heroCtaUrl: '/admissions/portal/alpha-tech',
                  secondaryCtaText: 'Explore Courses',
                  secondaryCtaUrl: '#courses',
                  aboutSummary: 'Research led campus',
                  visionStatement: 'Global impact',
                  missionStatement: 'Student success',
                  primaryColor: '#002147',
                  secondaryColor: '#b50000',
                  accentColor: '#eab308',
                  fontFamily: 'Inter',
                  showAdmissionsBanner: true,
                  socialLinksJson: JSON.stringify({
                    social: { facebook: 'https://facebook.com/alphatech' },
                    affiliationBadges: ['NAAC A+']
                  }),
                  seoTitleTemplate: '{page} • Alpha Tech',
                  metaDescription: 'Official Alpha Tech portal',
                  metaKeywords: 'alpha tech, engineering',
                  robotsIndex: true
                },
                totalPages: 2,
                publishedPages: 1,
                pendingReviewPages: 1,
                totalContentItems: 3,
                publishedContentItems: 2,
                pendingReviewContentItems: 1,
                totalMediaItems: 4,
                totalDownloadItems: 2,
                totalDownloadHits: 18,
                openContactInquiries: 1
              }),
            getNavigation: () => of([]),
            getPages: () =>
              of([
                {
                  id: 'pg-1',
                  slug: 'accreditation',
                  title: 'NAAC Accreditation',
                  summary: 'Institutional quality metrics',
                  bodyMarkdown: 'Details',
                  templateKey: 'standard',
                  displayOrder: 1,
                  status: 'InReview'
                }
              ]),
            getContent: () => of([]),
            getMedia: () => of([]),
            getDownloads: () => of([]),
            getContacts: () => of([]),
            getSitemapPreview: () =>
              of({
                collegeSlug: 'alpha-tech',
                sitemapEndpoint: '/api/v1/public/website/alpha-tech/sitemap.xml',
                robotsIndex: true,
                entries: []
              }),
            getPublicMediaFileUrl: (s: string, id: string) => `/api/v1/public/website/${s}/media/${id}/file`,
            getSitemapXmlUrl: () => '/api/v1/public/website/alpha-tech/sitemap.xml'
          }
        }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(WebsiteCmsPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 0));
    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('College Website & Content Studio');
    expect(text).toContain('Alpha Tech');
    expect(text).toContain('NAAC Accreditation');
    expect(text).toContain('18 tracked file downloads');
    expect(text).toContain('Top Bar, Masthead Alerts');
    expect(text).toContain('Floating Social Bar, Footer & Contact Overrides');
  }, 15000);
});
