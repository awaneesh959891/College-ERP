import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { AbstractControl } from '@angular/forms';

@Component({
  selector: 'app-form-field',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex flex-col gap-1.5">
      <div class="flex items-center justify-between gap-2">
        <label
          [attr.for]="fieldId()"
          class="text-xs font-medium text-[var(--text-primary)] tracking-wide"
        >
          {{ label() }}
          @if (required()) {
            <span class="text-[var(--status-danger-text)] ml-0.5" aria-hidden="true">*</span>
          }
        </label>
        @if (hint()) {
          <span class="text-xs text-[var(--text-muted)]">{{ hint() }}</span>
        }
      </div>

      <ng-content />

      @if (resolvedError()) {
        <p class="text-xs text-[var(--status-danger-text)] m-0 flex items-center gap-1" role="alert">
          <i class="pi pi-exclamation-circle text-[11px]"></i>
          <span>{{ resolvedError() }}</span>
        </p>
      }
    </div>
  `
})
export class FormFieldComponent {
  readonly label = input.required<string>();
  readonly fieldId = input.required<string>();
  readonly required = input<boolean>(false);
  readonly hint = input<string>();
  readonly control = input<AbstractControl | null>(null);
  readonly serverError = input<string | null>(null);

  readonly resolvedError = computed(() => {
    const server = this.serverError();
    if (server) {
      return server;
    }

    const ctrl = this.control();
    if (!ctrl || !ctrl.errors || (!ctrl.touched && !ctrl.dirty)) {
      return null;
    }

    if (ctrl.errors['required']) {
      return `${this.label()} is required.`;
    }
    if (ctrl.errors['email']) {
      return 'Enter a valid email address.';
    }
    if (ctrl.errors['minlength']) {
      const req = ctrl.errors['minlength'].requiredLength;
      return `${this.label()} must be at least ${req} characters.`;
    }
    if (ctrl.errors['maxlength']) {
      const req = ctrl.errors['maxlength'].requiredLength;
      return `${this.label()} must be at most ${req} characters.`;
    }
    if (ctrl.errors['min']) {
      return `${this.label()} must be at least ${ctrl.errors['min'].min}.`;
    }
    if (ctrl.errors['max']) {
      return `${this.label()} must be at most ${ctrl.errors['max'].max}.`;
    }
    if (ctrl.errors['pattern']) {
      return `${this.label()} contains unsupported characters.`;
    }

    return `${this.label()} is invalid.`;
  });
}
