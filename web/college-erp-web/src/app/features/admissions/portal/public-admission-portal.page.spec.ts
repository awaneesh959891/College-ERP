import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdmissionsApiService } from '@core/admissions/admissions-api.service';
import { AuthApiService } from '@core/auth/auth-api.service';
import { NotificationService } from '@core/services/notification.service';
import { ThemeService } from '@core/services/theme.service';
import { PublicAdmissionPortalPage } from './public-admission-portal.page';

describe('PublicAdmissionPortalPage', () => {
  const mockAdmissionsApi = {
    getPublicAnnouncements: () =>
      of([
        {
          collegeId: 'col-1',
          slug: 'northbridge',
          name: 'Northbridge Institute',
          shortName: 'NBI',
          city: 'Boston',
          country: 'USA',
          primaryColor: '#4f46e5',
          openCycleCount: 1,
          openCycleTitles: ['Fall 2026 Admissions']
        }
      ])
  };

  it('should render public college admission announcements on portal home', async () => {
    await TestBed.configureTestingModule({
      imports: [PublicAdmissionPortalPage],
      providers: [
        provideRouter([]),
        MessageService,
        { provide: AuthApiService, useValue: { ensureCsrfToken: () => of(undefined) } },
        { provide: AdmissionsApiService, useValue: mockAdmissionsApi },
        { provide: NotificationService, useValue: { success: () => undefined, error: () => undefined, warn: () => undefined } },
        { provide: ThemeService, useValue: { isDark: () => false, toggleDarkMode: () => undefined } }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(PublicAdmissionPortalPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 15));
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Discover Open College Admission Cycles');
    expect(text).toContain('Northbridge Institute');
    expect(text).toContain('Fall 2026 Admissions');
  });
});
