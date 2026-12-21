import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { NotificationCenterApiService } from '@core/notifications/notification-center-api.service';
import { NotificationCenterService } from '@core/notifications/notification-center.service';
import { NotificationService } from '@core/services/notification.service';
import { NotificationCenterPage } from './notification-center.page';

describe('NotificationCenterPage', () => {
  let fixture: ComponentFixture<NotificationCenterPage>;

  beforeAll(() => {
    if (typeof window.ResizeObserver === 'undefined') {
      window.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      } as unknown as typeof ResizeObserver;
    }
  });

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [NotificationCenterPage],
      providers: [
        provideRouter([]),
        {
          provide: NotificationCenterApiService,
          useValue: {
            getInbox: vi.fn().mockReturnValue(of([])),
            getPreferences: vi.fn().mockReturnValue(of([])),
            getTemplates: vi.fn().mockReturnValue(of([])),
            getChannels: vi.fn().mockReturnValue(of([])),
            getHistory: vi.fn().mockReturnValue(of([])),
            getDeadLetters: vi.fn().mockReturnValue(of([])),
            getAutomationJobs: vi.fn().mockReturnValue(of([])),
            getAnalytics: vi.fn().mockReturnValue(
              of({
                collegeName: 'Alpha University',
                totalMessages: 54,
                deliveredCount: 50,
                queuedOrScheduledCount: 2,
                retryingCount: 1,
                deadLetterCount: 1,
                unreadInAppCount: 4,
                activeAutomationJobsCount: 3,
                byChannel: []
              })
            )
          }
        },
        {
          provide: NotificationCenterService,
          useValue: { markAsRead: vi.fn(), markAllAsRead: vi.fn() }
        },
        {
          provide: AdminCollegeContextService,
          useValue: {
            ensureInitialized: vi.fn().mockResolvedValue(undefined),
            selectedCollegeId: vi.fn().mockReturnValue(null),
            selectedCollegeName: vi.fn().mockReturnValue('Alpha University'),
            isPlatformScope: vi.fn().mockReturnValue(false),
            colleges: vi.fn().mockReturnValue([]),
            selectCollege: vi.fn()
          }
        },
        {
          provide: AuthService,
          useValue: { hasPermission: vi.fn().mockReturnValue(true) }
        },
        {
          provide: NotificationService,
          useValue: { success: vi.fn(), error: vi.fn(), warn: vi.fn() }
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(NotificationCenterPage);
    fixture.detectChanges();
    await new Promise((r) => setTimeout(r, 20));
    fixture.detectChanges();
  });

  it('renders notification analytics cards, inbox, and channel/DLQ sections', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Notification Center, Channels, Templates & Dead-Letter Queue');
    expect(text).toContain('50 / 54');
    expect(text).toContain('1 / 1');
  });
});
