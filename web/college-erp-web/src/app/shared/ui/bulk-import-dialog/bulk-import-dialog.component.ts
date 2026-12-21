import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Observable, firstValueFrom } from 'rxjs';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { AdminApiService } from '@core/admin/admin-api.service';
import { BulkImportResult } from '@core/admin/admin.models';
import { parseApiError } from '@core/http/problem-details.util';
import { NotificationService } from '@core/services/notification.service';
import { ErrorStateComponent } from '../error-state/error-state.component';

@Component({
  selector: 'app-bulk-import-dialog',
  standalone: true,
  imports: [CommonModule, DialogModule, ButtonModule, ErrorStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true"
      [visible]="visible()"
      (visibleChange)="onVisibleChange($event)"
      [header]="title()"
      [modal]="true"
      [draggable]="false"
      [style]="{ width: '36rem', maxWidth: '94vw' }"
    >
      <div class="space-y-4">
        <div class="rounded-lg bg-[var(--surface-muted)] p-3.5 text-xs text-[var(--text-secondary)] space-y-2">
          <div class="flex items-center justify-between gap-2">
            <span class="font-semibold text-[var(--text-primary)]">Expected CSV Header Columns</span>
            <p-button
              label="Download Sample CSV"
              icon="pi pi-download"
              severity="secondary"
              [text]="true"
              size="small"
              (onClick)="downloadSample()"
             />
          </div>
          <p class="font-mono text-[11px] m-0 break-all text-[var(--text-primary)]">
            {{ columns().join(', ') }}
          </p>
        </div>

        <div class="space-y-1.5">
          <label for="bulk-csv-input" class="block text-sm font-medium text-[var(--text-primary)]">
            Select CSV File (UTF-8, max 5 MB)
          </label>
          <input
            id="bulk-csv-input"
            type="file"
            accept=".csv,text/csv"
            (change)="onFileSelected($event)"
            class="block w-full text-sm text-[var(--text-secondary)] file:mr-3 file:py-2 file:px-3 file:rounded-lg file:border-0 file:text-xs file:font-semibold file:bg-[var(--surface-muted)] file:text-[var(--text-primary)] hover:file:bg-[var(--surface-hover)] cursor-pointer"
          />
        </div>

        @if (errorMessage()) {
          <app-error-state title="Import failed" [detail]="errorMessage()!" [retryable]="false" />
        }

        @if (result(); as res) {
          <div class="rounded-lg border border-[var(--border-subtle)] p-4 space-y-3">
            <div class="grid grid-cols-3 gap-3 text-center">
              <div class="rounded-md bg-[var(--surface-muted)] p-2">
                <p class="text-[11px] text-[var(--text-muted)] m-0">Total Rows</p>
                <p class="text-lg font-semibold text-[var(--text-primary)] m-0">{{ res.totalRows }}</p>
              </div>
              <div class="rounded-md bg-emerald-500/10 p-2">
                <p class="text-[11px] text-emerald-700 dark:text-emerald-400 m-0">Imported</p>
                <p class="text-lg font-semibold text-emerald-700 dark:text-emerald-400 m-0">
                  {{ res.importedCount }}
                </p>
              </div>
              <div class="rounded-md bg-amber-500/10 p-2">
                <p class="text-[11px] text-amber-700 dark:text-amber-400 m-0">Skipped</p>
                <p class="text-lg font-semibold text-amber-700 dark:text-amber-400 m-0">
                  {{ res.skippedCount }}
                </p>
              </div>
            </div>

            @if (res.errors.length > 0) {
              <div class="max-h-40 overflow-y-auto space-y-1 text-xs">
                @for (err of res.errors; track $index) {
                  <div class="rounded bg-rose-500/10 px-2.5 py-1.5 text-rose-700 dark:text-rose-300">
                    Row {{ err.rowNumber }} ({{ err.identifier }}): {{ err.error }}
                  </div>
                }
              </div>
            }
          </div>
        }
      </div>

      <ng-template #footer>
        <div class="flex items-center justify-end gap-2">
          <p-button
            label="Close"
            severity="secondary"
            [outlined]="true"
            (onClick)="onVisibleChange(false)"
           />
          <p-button
            label="Upload & Import"
            icon="pi pi-upload"
            [loading]="uploading()"
            [disabled]="!selectedFile() || uploading()"
            (onClick)="submit()"
           />
        </div>
      </ng-template>
    </p-dialog>
  `
})
export class BulkImportDialogComponent {
  private readonly adminApi = inject(AdminApiService);
  private readonly notifications = inject(NotificationService);

  readonly visible = input.required<boolean>();
  readonly title = input<string>('Bulk CSV Import');
  readonly columns = input<string[]>([]);
  readonly sampleFileName = input<string>('sample-import.csv');
  readonly sampleCsvContent = input<string>('');
  readonly importHandler = input.required<(file: File) => Observable<BulkImportResult>>();

  readonly visibleChange = output<boolean>();
  readonly completed = output<BulkImportResult>();

  protected readonly selectedFile = signal<File | null>(null);
  protected readonly uploading = signal(false);
  protected readonly result = signal<BulkImportResult | null>(null);
  protected readonly errorMessage = signal<string | null>(null);

  protected onVisibleChange(next: boolean): void {
    if (!next) {
      this.selectedFile.set(null);
      this.result.set(null);
      this.errorMessage.set(null);
    }
    this.visibleChange.emit(next);
  }

  protected onFileSelected(event: Event): void {
    const inputEl = event.target as HTMLInputElement;
    const file = inputEl.files?.[0] ?? null;
    this.selectedFile.set(file);
    this.result.set(null);
    this.errorMessage.set(null);
  }

  protected downloadSample(): void {
    const csv = this.sampleCsvContent() || `${this.columns().join(',')}\n`;
    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8' });
    this.adminApi.downloadBlob(blob, this.sampleFileName());
  }

  protected async submit(): Promise<void> {
    const file = this.selectedFile();
    if (!file) return;

    this.uploading.set(true);
    this.errorMessage.set(null);
    try {
      const res = await firstValueFrom(this.importHandler()(file));
      this.result.set(res);
      this.notifications.success(
        'Import processed',
        `Imported ${res.importedCount} of ${res.totalRows} row(s).`
      );
      this.completed.emit(res);
    } catch (err) {
      this.errorMessage.set(parseApiError(err).detail);
    } finally {
      this.uploading.set(false);
    }
  }
}
