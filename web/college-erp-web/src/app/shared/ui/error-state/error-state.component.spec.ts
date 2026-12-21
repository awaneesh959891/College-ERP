import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ErrorStateComponent } from './error-state.component';

describe('ErrorStateComponent', () => {
  let fixture: ComponentFixture<ErrorStateComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ErrorStateComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(ErrorStateComponent);
    fixture.componentRef.setInput('title', 'Service Unavailable');
    fixture.componentRef.setInput('detail', 'Database timeout.');
    fixture.componentRef.setInput('correlationId', 'corr-xyz');
    fixture.detectChanges();
  });

  it('should render error details and correlationId', () => {
    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Service Unavailable');
    expect(text).toContain('Database timeout.');
    expect(text).toContain('corr-xyz');
  });
});
