import { ComponentFixture, TestBed } from '@angular/core/testing';
import { EmptyStateComponent } from './empty-state.component';

describe('EmptyStateComponent', () => {
  let fixture: ComponentFixture<EmptyStateComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EmptyStateComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(EmptyStateComponent);
    fixture.componentRef.setInput('title', 'No Records');
    fixture.componentRef.setInput('description', 'Nothing matched your filter.');
    fixture.componentRef.setInput('actionLabel', 'Reset');
    fixture.detectChanges();
  });

  it('should render title, description, and action button', () => {
    const text = fixture.nativeElement.textContent;
    expect(text).toContain('No Records');
    expect(text).toContain('Nothing matched your filter.');
    expect(text).toContain('Reset');
  });
});
