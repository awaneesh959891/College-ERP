import {
  ChangeDetectionStrategy,
  Component,
  ContentChild,
  TemplateRef,
  computed,
  input,
  output,
  signal
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { InputTextModule } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { ApiError } from '@core/models/api-error.model';
import { SkeletonLoaderComponent } from '../skeleton-loader/skeleton-loader.component';
import { EmptyStateComponent } from '../empty-state/empty-state.component';
import { ErrorStateComponent } from '../error-state/error-state.component';

export interface DataTableColumn {
  field: string;
  header: string;
  sortable?: boolean;
  width?: string;
  align?: 'left' | 'center' | 'right';
}

export interface DataTableQueryChange {
  pageNumber: number;
  pageSize: number;
  searchTerm: string;
  sortBy?: string;
  sortDirection: 'asc' | 'desc';
}

@Component({
  selector: 'app-data-table',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    InputTextModule,
    ButtonModule,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="surface-card overflow-hidden animate-card-enter">
      <div
        class="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between px-5 py-4 border-b border-[var(--border-subtle)] bg-[var(--surface-subtle)]"
      >
        <div>
          <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">{{ title() }}</h2>
          @if (subtitle()) {
            <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">{{ subtitle() }}</p>
          }
        </div>

        <div class="flex items-center gap-2">
          @if (searchable()) {
            <span class="relative inline-flex items-center">
              <i class="pi pi-search text-xs text-[var(--text-muted)] absolute left-3 pointer-events-none"></i>
              <input
                type="search"
                pInputText
                [ngModel]="searchTerm()"
                (ngModelChange)="onSearchChange($event)"
                [placeholder]="searchPlaceholder()"
                class="pl-8 pr-3 py-1.5 text-sm w-56 sm:w-64 rounded-full"
                [attr.aria-label]="searchPlaceholder()"
              />
            </span>
          }
          <ng-content select="[table-actions]" />
        </div>
      </div>

      @if (error()) {
        <div class="p-5">
          <app-error-state
            [title]="error()!.title"
            [detail]="error()!.detail"
            [correlationId]="error()!.correlationId"
            (retry)="retry.emit()"
          />
        </div>
      } @else if (loading() && rows().length === 0) {
        <div class="p-4">
          <app-skeleton-loader preset="table" [rows]="4" />
        </div>
      } @else if (filteredRows().length === 0) {
        <div class="p-5">
          <app-empty-state
            [title]="emptyTitle()"
            [description]="emptyDescription()"
            icon="pi pi-database"
          />
        </div>
      } @else {
        <p-table
          [value]="filteredRows()"
          [paginator]="paginator()"
          [rows]="pageSize()"
          [rowsPerPageOptions]="[5, 10, 20, 50]"
          [lazy]="lazy()"
          [totalRecords]="lazy() ? totalRecords() : filteredRows().length"
          [loading]="loading()"
          [scrollable]="true"
          styleClass="p-datatable-sm"
          (onLazyLoad)="onPrimeLazyLoad($event)"
        >
          <ng-template #header>
            <tr>
              @for (col of columns(); track col.field) {
                <th
                  [pSortableColumn]="col.sortable ? col.field : undefined"
                  [style.width]="col.width"
                  [class.text-right]="col.align === 'right'"
                  [class.text-center]="col.align === 'center'"
                  class="text-xs font-semibold uppercase tracking-wider text-[var(--text-muted)] bg-[var(--surface-muted)]"
                >
                  <div class="inline-flex items-center gap-1.5">
                    <span>{{ col.header }}</span>
                    @if (col.sortable) {
                      <p-sortIcon [field]="col.field" />
                    }
                  </div>
                </th>
              }
            </tr>
          </ng-template>

          <ng-template #body let-row>
            <tr class="hover:bg-[var(--surface-hover)] transition-colors">
              @if (rowTemplate) {
                <ng-container *ngTemplateOutlet="rowTemplate; context: { $implicit: row }" />
              } @else {
                @for (col of columns(); track col.field) {
                  <td
                    [class.text-right]="col.align === 'right'"
                    [class.text-center]="col.align === 'center'"
                    class="text-sm text-[var(--text-primary)] py-3"
                  >
                    {{ row[col.field] }}
                  </td>
                }
              }
            </tr>
          </ng-template>
        </p-table>
      }
    </section>
  `
})
export class DataTableComponent<T extends Record<string, unknown>> {
  @ContentChild('rowTemplate') rowTemplate?: TemplateRef<{ $implicit: T }>;

  readonly title = input.required<string>();
  readonly subtitle = input<string>();
  readonly columns = input.required<DataTableColumn[]>();
  readonly rows = input<T[]>([]);
  readonly totalRecords = input<number>(0);
  readonly pageSize = input<number>(10);
  readonly paginator = input<boolean>(true);
  readonly lazy = input<boolean>(false);
  readonly searchable = input<boolean>(true);
  readonly searchPlaceholder = input<string>('Filter records...');
  readonly loading = input<boolean>(false);
  readonly error = input<ApiError | null>(null);
  readonly emptyTitle = input<string>('No records found');
  readonly emptyDescription = input<string>('Try adjusting your search or filter criteria.');

  readonly queryChange = output<DataTableQueryChange>();
  readonly retry = output<void>();

  protected readonly searchTerm = signal('');

  protected readonly filteredRows = computed(() => {
    const items = this.rows();
    if (this.lazy()) {
      return items;
    }

    const query = this.searchTerm().trim().toLowerCase();
    if (!query) {
      return items;
    }

    return items.filter((row) =>
      this.columns().some((col) => {
        const val = row[col.field];
        return val !== null && val !== undefined && String(val).toLowerCase().includes(query);
      })
    );
  });

  protected onSearchChange(term: string): void {
    this.searchTerm.set(term);
    if (this.lazy()) {
      this.queryChange.emit({
        pageNumber: 1,
        pageSize: this.pageSize(),
        searchTerm: term,
        sortDirection: 'asc'
      });
    }
  }

  protected onPrimeLazyLoad(event: TableLazyLoadEvent): void {
    if (!this.lazy()) {
      return;
    }

    const rows = event.rows ?? this.pageSize();
    const first = event.first ?? 0;
    const pageNumber = Math.floor(first / rows) + 1;
    const sortBy = typeof event.sortField === 'string' ? event.sortField : undefined;
    const sortDirection: 'asc' | 'desc' = event.sortOrder === -1 ? 'desc' : 'asc';

    this.queryChange.emit({
      pageNumber,
      pageSize: rows,
      searchTerm: this.searchTerm(),
      sortBy,
      sortDirection
    });
  }
}
