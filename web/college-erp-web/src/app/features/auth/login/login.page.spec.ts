import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AuthApiService } from '@core/auth/auth-api.service';
import { AuthService } from '@core/auth/auth.service';
import { LoginPageComponent } from './login.page';

describe('LoginPageComponent', () => {
  let fixture: ComponentFixture<LoginPageComponent>;

  beforeEach(async () => {
    const mockAuthApi = {
      ensureCsrfToken: vi.fn().mockReturnValue(of(undefined)),
      getBootstrapStatus: vi.fn().mockReturnValue(of({ requiresBootstrap: false })),
      getExternalProviders: vi.fn().mockReturnValue(of([]))
    };

    await TestBed.configureTestingModule({
      imports: [LoginPageComponent],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        { provide: AuthApiService, useValue: mockAuthApi },
        { provide: AuthService, useValue: { setAuthenticatedUser: vi.fn(), hasPermission: vi.fn().mockReturnValue(true) } }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(LoginPageComponent);
    fixture.detectChanges();
  });

  it('should render ERP role launcher tiles and sign-in form when bootstrap is already completed', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Sign in to CollegeERP');
    expect(text).toContain('Forgot password?');
    expect(text).toContain('Students Login');
    expect(text).toContain('Employees Login');
    expect(text).toContain('Parents Login');
    expect(text).toContain('College Admin');
    expect(text).toContain('Super Login');
    expect(text).toContain('Online Exam');
  });

  it('updates sign-in button context when selecting an ERP role tile', () => {
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
    const studentTile = buttons.find((b) => b.textContent?.includes('Students Login'));
    expect(studentTile).toBeTruthy();
    studentTile?.click();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Sign In to Students Login');
  });
});
