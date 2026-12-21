import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TabsModule } from 'primeng/tabs';
import { ConfirmDialogService } from '@core/services/confirm-dialog.service';
import { NotificationService } from '@core/services/notification.service';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { DataTableColumn, DataTableComponent } from '@shared/ui/data-table/data-table.component';

interface DesignTokenRow extends Record<string, unknown> {
  token: string;
  category: string;
  value: string;
  usage: string;
}

@Component({
  selector: 'app-design-system-page',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    ButtonModule,
    InputTextModule,
    TabsModule,
    PageHeaderComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    FormFieldComponent,
    DataTableComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6">
      <app-page-header
        eyebrow="Phase 1 • Design System"
        title="UI Foundation & Component Library"
        subtitle="Reusable enterprise design tokens, accessible form primitives, feedback states, and responsive PrimeNG + Tailwind components."
      />

      <p-tabs value="0">
        <p-tablist>
          <p-tab value="0">Tokens & Typography</p-tab>
          <p-tab value="1">Feedback, Toasts & Dialogs</p-tab>
          <p-tab value="2">Loaders, States & Tables</p-tab>
        </p-tablist>

        <p-tabpanels>
          <p-tabpanel value="0">
            <div class="space-y-6 pt-2">
              <div class="grid grid-cols-2 sm:grid-cols-4 lg:grid-cols-6 gap-3">
                @for (swatch of brandSwatches; track swatch.label) {
                  <div class="surface-card p-3 space-y-2">
                    <div
                      class="h-10 rounded-md border border-[var(--border-subtle)]"
                      [style.background]="swatch.cssVar"
                    ></div>
                    <div class="text-xs font-medium text-[var(--text-primary)]">{{ swatch.label }}</div>
                    <div class="text-[11px] font-mono-code text-[var(--text-muted)]">{{ swatch.cssVar }}</div>
                  </div>
                }
              </div>

              <div class="surface-card p-6 space-y-4">
                <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">Typography & Badges</h2>
                <div class="space-y-2">
                  <div class="text-2xl font-semibold tracking-tight">Heading 2XL — Enterprise Platform</div>
                  <div class="text-base text-[var(--text-secondary)]">
                    Body Base — Balanced contrast and crisp readability across light and dark modes.
                  </div>
                  <div class="text-xs font-mono-code text-[var(--text-muted)]">
                    Monospace — correlationId: 8c71e2b0d9a14f92
                  </div>
                </div>
                <div class="flex flex-wrap gap-2 pt-2">
                  <app-status-badge label="Healthy" tone="success" />
                  <app-status-badge label="Degraded" tone="warning" />
                  <app-status-badge label="Critical" tone="danger" />
                  <app-status-badge label="Version v1" tone="info" />
                  <app-status-badge label="Neutral" tone="neutral" />
                </div>
              </div>
            </div>
          </p-tabpanel>

          <p-tabpanel value="1">
            <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-2">
              <div class="surface-card p-6 space-y-4">
                <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">
                  Toasts & Confirmation Dialogs
                </h2>
                <p class="text-xs text-[var(--text-secondary)] m-0">
                  Verify PrimeNG Toast notifications and promise-based Confirmation Dialogs.
                </p>
                <div class="flex flex-wrap gap-2">
                  <p-button label="Success Toast" size="small" severity="success" (onClick)="showToast('success')" />
                  <p-button label="Info Toast" size="small" severity="info" (onClick)="showToast('info')" />
                  <p-button label="Warn Toast" size="small" severity="warn" (onClick)="showToast('warn')" />
                  <p-button label="Error Toast" size="small" severity="danger" (onClick)="showToast('error')" />
                </div>

                <div class="pt-2 border-t border-[var(--border-subtle)] flex items-center gap-3">
                  <p-button
                    label="Open Confirmation Dialog"
                    icon="pi pi-question-circle"
                    size="small"
                    [outlined]="true"
                    (onClick)="openConfirmDemo()"
                  />
                  @if (confirmOutcome()) {
                    <span class="text-xs text-[var(--text-secondary)]">{{ confirmOutcome() }}</span>
                  }
                </div>
              </div>

              <div class="surface-card p-6 space-y-4">
                <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">
                  Accessible Form Field Wrapper
                </h2>
                <app-form-field
                  label="Sample Identifier"
                  fieldId="sampleField"
                  [required]="true"
                  hint="Min 4 characters"
                  [control]="sampleControl"
                >
                  <input
                    id="sampleField"
                    type="text"
                    pInputText
                    [formControl]="sampleControl"
                    placeholder="Type at least 4 characters..."
                    class="w-full"
                  />
                </app-form-field>
                <p-button
                  label="Touch Control to Test Validation"
                  size="small"
                  severity="secondary"
                  [outlined]="true"
                  (onClick)="sampleControl.markAsTouched()"
                />
              </div>
            </div>
          </p-tabpanel>

          <p-tabpanel value="2">
            <div class="space-y-6 pt-2">
              <app-data-table
                title="Design System Token Reference"
                subtitle="Sortable & searchable reusable DataTableComponent"
                [columns]="tokenColumns"
                [rows]="tokenRows"
                [pageSize]="5"
                searchPlaceholder="Filter tokens..."
              />

              <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
                <app-empty-state
                  title="Reusable Empty State"
                  description="Shown cleanly when filters return zero records or a module has not been populated yet."
                  actionLabel="Reset Filter"
                  (action)="notifications.info('Empty State Action', 'Reset callback invoked.')"
                />

                <app-error-state
                  title="Reusable Error State"
                  detail="Consistent ProblemDetails presentation with correlation ID and retry action."
                  correlationId="demo-corr-001"
                  (retry)="notifications.info('Retry Triggered', 'Retry callback invoked.')"
                />
              </div>

              <app-skeleton-loader preset="kpi-grid" />
            </div>
          </p-tabpanel>
        </p-tabpanels>
      </p-tabs>
    </div>
  `
})
export class DesignSystemPageComponent {
  protected readonly notifications = inject(NotificationService);
  private readonly confirmDialog = inject(ConfirmDialogService);

  protected readonly confirmOutcome = signal<string>('');
  protected readonly sampleControl = new FormControl('', [
    Validators.required,
    Validators.minLength(4)
  ]);

  protected readonly brandSwatches = [
    { label: 'Brand 500', cssVar: 'var(--brand-500)' },
    { label: 'Brand 600', cssVar: 'var(--brand-600)' },
    { label: 'Canvas', cssVar: 'var(--surface-canvas)' },
    { label: 'Card', cssVar: 'var(--surface-card)' },
    { label: 'Success', cssVar: 'var(--status-success-text)' },
    { label: 'Danger', cssVar: 'var(--status-danger-text)' }
  ];

  protected readonly tokenColumns: DataTableColumn[] = [
    { field: 'token', header: 'CSS Variable', sortable: true },
    { field: 'category', header: 'Category', sortable: true },
    { field: 'value', header: 'Default Value' },
    { field: 'usage', header: 'Usage' }
  ];

  protected readonly tokenRows: DesignTokenRow[] = [
    { token: '--surface-canvas', category: 'Color', value: '#f8fafc / #090b10', usage: 'Primary app canvas' },
    { token: '--surface-card', category: 'Color', value: '#ffffff / #121620', usage: 'Elevated cards & tables' },
    { token: '--brand-600', category: 'Brand', value: '#4f46e5', usage: 'Primary CTA & active highlights' },
    { token: '--radius-lg', category: 'Radius', value: '12px', usage: 'Cards, dialogs, panels' },
    { token: '--duration-normal', category: 'Motion', value: '200ms', usage: 'Route & drawer transitions' },
    { token: '--sidebar-width', category: 'Layout', value: '260px', usage: 'Expanded navigation rail' }
  ];

  protected showToast(severity: 'success' | 'info' | 'warn' | 'error'): void {
    this.notifications[severity](
      `${severity.toUpperCase()} Notification`,
      'Toast notification rendered via NotificationService.'
    );
  }

  protected async openConfirmDemo(): Promise<void> {
    const confirmed = await this.confirmDialog.confirm({
      header: 'Confirm Foundation Action',
      message: 'This verifies the shared promise-based ConfirmationDialog service.',
      acceptLabel: 'Proceed',
      rejectLabel: 'Cancel'
    });

    this.confirmOutcome.set(confirmed ? 'Confirmed by user' : 'Cancelled by user');
  }
}
