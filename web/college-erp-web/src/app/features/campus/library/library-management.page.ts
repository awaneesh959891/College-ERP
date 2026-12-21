import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { CampusApiService } from '@core/campus/campus-api.service';
import {
  BookCirculationStatus,
  BookReservationStatus,
  LibraryBookCopyDto,
  LibraryBookDto,
  LibraryBookIssueDto,
  LibraryBookReservationDto,
  LibraryReportDto
} from '@core/campus/campus.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { StudentsApiService } from '@core/students/students-api.service';
import { StudentListItem } from '@core/students/students.models';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-library-management-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TabsModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    MetricCardComponent,
    StatusBadgeComponent,
    BarChartComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Campus Operations • Library"
        title="Library Catalog, Circulation & Reservations"
        subtitle="Manage ISBN catalog titles, barcoded book copies, issue/renewal/return workflows, late penalties synced to student dues, and member reservations."
      >
        <div class="flex flex-wrap items-center gap-2">
          @if (canReadStaff()) {
            <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportExcel()" />
          }
          @if (canManage()) {
            <p-button label="Add Book" icon="pi pi-plus" severity="secondary" [outlined]="true" size="small" (onClick)="openCreateBook()" />
            <p-button label="Issue Book" icon="pi pi-book" size="small" (onClick)="openIssueBook()" />
          }
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && !report() && books().length === 0) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        @if (report(); as rep) {
          <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <app-metric-card
              label="Total Catalog Titles"
              [value]="'' + rep.totalTitles"
              [hint]="rep.collegeName"
              icon="pi pi-book"
            />
            <app-metric-card
              label="Available / Total Copies"
              [value]="rep.availableCopies + ' / ' + rep.totalCopies"
              hint="Barcoded holdings across shelves"
              icon="pi pi-copy"
            />
            <app-metric-card
              label="Active / Overdue Loans"
              [value]="rep.activeIssuesCount + ' / ' + rep.overdueIssuesCount"
              [hint]="rep.activeReservationsCount + ' active holds'"
              icon="pi pi-clock"
            />
            <app-metric-card
              label="Late Penalties Assessed"
              [value]="formatCurrency(rep.totalLatePenaltiesAssessed)"
              hint="Synced with Student Fee Ledger"
              icon="pi pi-wallet"
            />
          </div>

          @if (topTitleBars().length > 0) {
            <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
              <h2 class="text-sm font-semibold m-0">Top Holdings & Copy Availability</h2>
              <app-bar-chart [data]="topTitleBars()" ariaLabel="Top library holdings availability" />
            </section>
          }
        }

        <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs">
          <p-tabs value="0">
            <p-tablist>
              @if (canReadStaff()) {
                <p-tab value="0">Book Catalog &amp; Barcodes</p-tab>
                <p-tab value="1">Circulation ({{ issues().length }})</p-tab>
              }
              <p-tab [value]="canReadStaff() ? '2' : '0'">Reservations ({{ reservations().length }})</p-tab>
            </p-tablist>

            <p-tabpanels>
              @if (canReadStaff()) {
                <p-tabpanel value="0">
                  <div class="space-y-4 pt-4">
                    <div class="grid grid-cols-1 lg:grid-cols-2 gap-4 items-end">
                      <div class="flex gap-2 items-end">
                        <div class="flex-1">
                          <label for="libSearch" class="block text-xs font-medium text-[var(--text-muted)] mb-1">Search ISBN, Title, or Author</label>
                          <input id="libSearch" pInputText class="w-full" [(ngModel)]="searchTerm" placeholder="e.g. 978-0132350884 or Clean Code" (keyup.enter)="loadBooks()" />
                        </div>
                        <p-button label="Search" icon="pi pi-search" size="small" (onClick)="loadBooks()" />
                      </div>

                      <div class="flex gap-2 items-end">
                        <div class="flex-1">
                          <label for="libBarcodeLookup" class="block text-xs font-medium text-[var(--text-muted)] mb-1">Barcode Quick Scan</label>
                          <input id="libBarcodeLookup" pInputText class="w-full font-mono-code" [(ngModel)]="barcodeLookupQuery" placeholder="Scan or enter barcode e.g. LIB-001" (keyup.enter)="lookupBarcode()" />
                        </div>
                        <p-button label="Lookup" icon="pi pi-barcode" severity="secondary" [outlined]="true" size="small" [loading]="submitting()" (onClick)="lookupBarcode()" />
                      </div>
                    </div>

                    @if (scannedCopy(); as copy) {
                      <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-muted)]/40 p-3 flex flex-wrap items-center justify-between gap-3">
                        <div class="text-sm">
                          <span class="font-mono-code font-semibold">{{ copy.barcode }}</span>
                          <span class="mx-2 text-[var(--text-muted)]">&bull;</span>
                          <span class="font-medium">{{ copy.bookTitle }}</span>
                          <span class="ml-2 text-xs text-[var(--text-muted)]">(ISBN {{ copy.isbn }}, Accession {{ copy.accessionNumber }})</span>
                        </div>
                        <div class="flex items-center gap-2">
                          <app-status-badge [label]="copy.status" [tone]="copy.status === 'Available' ? 'success' : 'warning'" />
                          @if (canManage() && copy.status === 'Available') {
                            <p-button label="Issue This Copy" size="small" (onClick)="openIssueBookWithBarcode(copy.barcode)" />
                          }
                        </div>
                      </div>
                    }

                    @if (books().length === 0) {
                      <app-empty-state title="No books in catalog" description="Add your first ISBN title and barcoded copies to start library circulation." />
                    } @else {
                      <div class="overflow-x-auto">
                        <table class="w-full text-sm text-left border-collapse">
                          <thead>
                            <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                              <th class="py-2 pr-4">Title / Author</th>
                              <th class="py-2 pr-4">ISBN</th>
                              <th class="py-2 pr-4">Category / Shelf</th>
                              <th class="py-2 pr-4 text-right">Available</th>
                              <th class="py-2 pr-4 text-right">Daily Fine</th>
                              <th class="py-2 text-right">Actions</th>
                            </tr>
                          </thead>
                          <tbody class="divide-y divide-[var(--border-subtle)]">
                            @for (book of books(); track book.id) {
                              <tr>
                                <td class="py-3 pr-4">
                                  <div class="font-medium">{{ book.title }}</div>
                                  <div class="text-xs text-[var(--text-muted)]">{{ book.author }} &bull; Loan {{ book.loanPeriodDays }}d (max {{ book.maxRenewalsAllowed }} renewals)</div>
                                </td>
                                <td class="py-3 pr-4 font-mono-code text-xs">{{ book.isbn }}</td>
                                <td class="py-3 pr-4 text-xs">{{ book.category }} @if (book.shelfLocation) { &bull; {{ book.shelfLocation }} }</td>
                                <td class="py-3 pr-4 text-right font-mono-code">{{ book.availableCopies }} / {{ book.totalCopies }}</td>
                                <td class="py-3 pr-4 text-right font-mono-code">{{ formatCurrency(book.dailyPenaltyRate) }}</td>
                                <td class="py-3 text-right">
                                  <div class="flex justify-end gap-1.5">
                                    @if (canManage()) {
                                      <p-button label="Add Copy" icon="pi pi-plus" size="small" severity="secondary" [text]="true" (onClick)="openAddCopy(book)" />
                                    }
                                    <p-button label="Reserve" icon="pi pi-bookmark" size="small" severity="secondary" [text]="true" (onClick)="openReserveBook(book)" />
                                  </div>
                                </td>
                              </tr>
                            }
                          </tbody>
                        </table>
                      </div>
                    }
                  </div>
                </p-tabpanel>

                <p-tabpanel value="1">
                  <div class="space-y-4 pt-4">
                    <div class="flex flex-wrap items-center justify-between gap-3">
                      <div class="flex items-center gap-2">
                        <p-checkbox inputId="libActiveOnly" [(ngModel)]="activeIssuesOnly" [binary]="true" (ngModelChange)="loadIssues()" />
                        <label for="libActiveOnly" class="text-sm font-medium cursor-pointer">Show Active &amp; Overdue Loans Only</label>
                      </div>
                      @if (canManage()) {
                        <p-button label="New Issue" icon="pi pi-plus" size="small" (onClick)="openIssueBook()" />
                      }
                    </div>

                    @if (issues().length === 0) {
                      <app-empty-state title="No book issues found" description="Issue a barcoded copy to a student to track due dates, renewals, and returns." />
                    } @else {
                      <div class="overflow-x-auto">
                        <table class="w-full text-sm text-left border-collapse">
                          <thead>
                            <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                              <th class="py-2 pr-4">Issue #</th>
                              <th class="py-2 pr-4">Student</th>
                              <th class="py-2 pr-4">Book &amp; Barcode</th>
                              <th class="py-2 pr-4">Dates</th>
                              <th class="py-2 pr-4">Status</th>
                              <th class="py-2 pr-4 text-right">Penalty</th>
                              <th class="py-2 text-right">Actions</th>
                            </tr>
                          </thead>
                          <tbody class="divide-y divide-[var(--border-subtle)]">
                            @for (iss of issues(); track iss.id) {
                              <tr>
                                <td class="py-3 pr-4 font-mono-code text-xs">{{ iss.issueNumber }}</td>
                                <td class="py-3 pr-4">
                                  <div class="font-medium">{{ iss.studentName }}</div>
                                  <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ iss.studentIdNumber }}</div>
                                </td>
                                <td class="py-3 pr-4">
                                  <div class="font-medium">{{ iss.bookTitle }}</div>
                                  <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ iss.barcode }} &bull; Renewed {{ iss.renewalCount }}x</div>
                                </td>
                                <td class="py-3 pr-4 text-xs">
                                  <div>Issued: {{ iss.issuedDate }}</div>
                                  <div>Due: {{ iss.dueDate }}</div>
                                  @if (iss.returnedDate) {
                                    <div class="text-emerald-600 dark:text-emerald-400">Returned: {{ iss.returnedDate }}</div>
                                  }
                                </td>
                                <td class="py-3 pr-4">
                                  <app-status-badge [label]="iss.status" [tone]="issueTone(iss.status)" />
                                </td>
                                <td class="py-3 pr-4 text-right font-mono-code">{{ formatCurrency(iss.penaltyAmount) }}</td>
                                <td class="py-3 text-right">
                                  @if (canManage() && (iss.status === 'Issued' || iss.status === 'Overdue')) {
                                    <div class="flex justify-end gap-1.5">
                                      <p-button label="Renew" size="small" severity="secondary" [outlined]="true" [loading]="submitting()" (onClick)="renewIssue(iss)" />
                                      <p-button label="Return" size="small" (onClick)="openReturnIssue(iss)" />
                                    </div>
                                  }
                                </td>
                              </tr>
                            }
                          </tbody>
                        </table>
                      </div>
                    }
                  </div>
                </p-tabpanel>
              }

              <p-tabpanel [value]="canReadStaff() ? '2' : '0'">
                <div class="space-y-4 pt-4">
                  <div class="flex justify-end">
                    <p-button label="New Reservation" icon="pi pi-bookmark" size="small" (onClick)="openReserveBook(null)" />
                  </div>

                  @if (reservations().length === 0) {
                    <app-empty-state title="No reservations yet" description="Create a hold reservation on any catalog book." />
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm text-left border-collapse">
                        <thead>
                          <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                            <th class="py-2 pr-4">Reservation #</th>
                            <th class="py-2 pr-4">Book Title</th>
                            <th class="py-2 pr-4">Student</th>
                            <th class="py-2 pr-4">Expires</th>
                            <th class="py-2 pr-4">Status</th>
                            <th class="py-2 text-right">Actions</th>
                          </tr>
                        </thead>
                        <tbody class="divide-y divide-[var(--border-subtle)]">
                          @for (res of reservations(); track res.id) {
                            <tr>
                              <td class="py-3 pr-4 font-mono-code text-xs">{{ res.reservationNumber }}</td>
                              <td class="py-3 pr-4">
                                <div class="font-medium">{{ res.bookTitle }}</div>
                                <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ res.isbn }}</div>
                              </td>
                              <td class="py-3 pr-4">
                                <div class="font-medium">{{ res.studentName }}</div>
                                <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ res.studentIdNumber }}</div>
                              </td>
                              <td class="py-3 pr-4 text-xs">{{ res.expiresOnDate }}</td>
                              <td class="py-3 pr-4">
                                <app-status-badge [label]="res.status" [tone]="reservationTone(res.status)" />
                              </td>
                              <td class="py-3 text-right">
                                @if (res.status === 'Active') {
                                  <p-button label="Cancel" size="small" severity="danger" [text]="true" [loading]="submitting()" (onClick)="cancelReservation(res)" />
                                }
                              </td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    </div>
                  }
                </div>
              </p-tabpanel>
            </p-tabpanels>
          </p-tabs>
        </section>
      }
    </div>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Add Book to Catalog" [(visible)]="showCreateBookDialog" [modal]="true" [style]="{ width: '34rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label for="bookIsbn" class="block text-xs font-medium mb-1">ISBN *</label>
            <input id="bookIsbn" pInputText class="w-full" [(ngModel)]="bookForm.isbn" placeholder="978-0132350884" />
          </div>
          <div>
            <label for="bookCategory" class="block text-xs font-medium mb-1">Category *</label>
            <input id="bookCategory" pInputText class="w-full" [(ngModel)]="bookForm.category" placeholder="Computer Science" />
          </div>
        </div>
        <div>
          <label for="bookTitle" class="block text-xs font-medium mb-1">Book Title *</label>
          <input id="bookTitle" pInputText class="w-full" [(ngModel)]="bookForm.title" placeholder="Clean Architecture" />
        </div>
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label for="bookAuthor" class="block text-xs font-medium mb-1">Author *</label>
            <input id="bookAuthor" pInputText class="w-full" [(ngModel)]="bookForm.author" placeholder="Robert C. Martin" />
          </div>
          <div>
            <label for="bookShelf" class="block text-xs font-medium mb-1">Shelf Location</label>
            <input id="bookShelf" pInputText class="w-full" [(ngModel)]="bookForm.shelfLocation" placeholder="A-12" />
          </div>
        </div>
        <div class="grid grid-cols-2 sm:grid-cols-4 gap-3">
          <div>
            <label for="bookPenalty" class="block text-xs font-medium mb-1">Daily Fine</label>
            <input id="bookPenalty" pInputText type="number" class="w-full" [(ngModel)]="bookForm.dailyPenaltyRate" />
          </div>
          <div>
            <label for="bookDays" class="block text-xs font-medium mb-1">Loan Days</label>
            <input id="bookDays" pInputText type="number" class="w-full" [(ngModel)]="bookForm.loanPeriodDays" />
          </div>
          <div>
            <label for="bookRenewals" class="block text-xs font-medium mb-1">Max Renewals</label>
            <input id="bookRenewals" pInputText type="number" class="w-full" [(ngModel)]="bookForm.maxRenewalsAllowed" />
          </div>
          <div>
            <label for="bookCopies" class="block text-xs font-medium mb-1">Copies</label>
            <input id="bookCopies" pInputText type="number" class="w-full" [(ngModel)]="bookForm.initialCopyCount" />
          </div>
        </div>
        <div>
          <label for="bookBarcodePrefix" class="block text-xs font-medium mb-1">Barcode Prefix</label>
          <input id="bookBarcodePrefix" pInputText class="w-full font-mono-code" [(ngModel)]="bookForm.barcodePrefix" placeholder="Optional e.g. CS-CA" />
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showCreateBookDialog.set(false)" />
          <p-button label="Save Book" icon="pi pi-check" [loading]="submitting()" (onClick)="submitCreateBook()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Add Physical Barcoded Copy" [(visible)]="showAddCopyDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="copyAccession" class="block text-xs font-medium mb-1">Accession Number *</label>
          <input id="copyAccession" pInputText class="w-full font-mono-code" [(ngModel)]="copyForm.accessionNumber" placeholder="ACC-2026-101" />
        </div>
        <div>
          <label for="copyBarcode" class="block text-xs font-medium mb-1">Barcode *</label>
          <input id="copyBarcode" pInputText class="w-full font-mono-code" [(ngModel)]="copyForm.barcode" placeholder="LIB-2026-101" />
        </div>
        <div>
          <label for="copyCondition" class="block text-xs font-medium mb-1">Condition</label>
          <input id="copyCondition" pInputText class="w-full" [(ngModel)]="copyForm.condition" placeholder="Good" />
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showAddCopyDialog.set(false)" />
          <p-button label="Add Copy" icon="pi pi-check" [loading]="submitting()" (onClick)="submitAddCopy()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Issue Library Book" [(visible)]="showIssueDialog" [modal]="true" [style]="{ width: '30rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="issueStudent" class="block text-xs font-medium mb-1">Student *</label>
          <p-select
            inputId="issueStudent"
            class="w-full"
            [options]="studentOptions()"
            optionLabel="label"
            optionValue="value"
            [(ngModel)]="issueForm.studentId"
            placeholder="Select student"
            [filter]="true"
          />
        </div>
        <div>
          <label for="issueBarcode" class="block text-xs font-medium mb-1">Copy Barcode *</label>
          <input id="issueBarcode" pInputText class="w-full font-mono-code" [(ngModel)]="issueForm.barcode" placeholder="Enter barcoded copy ID" />
        </div>
        <div>
          <label for="issueDueDate" class="block text-xs font-medium mb-1">Custom Due Date (optional)</label>
          <input id="issueDueDate" pInputText type="date" class="w-full" [(ngModel)]="issueForm.customDueDate" />
        </div>
        <div>
          <label for="issueRemarks" class="block text-xs font-medium mb-1">Remarks</label>
          <input id="issueRemarks" pInputText class="w-full" [(ngModel)]="issueForm.remarks" />
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showIssueDialog.set(false)" />
          <p-button label="Issue Copy" icon="pi pi-check" [loading]="submitting()" (onClick)="submitIssueBook()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Return Issued Book" [(visible)]="showReturnDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="returnDate" class="block text-xs font-medium mb-1">Return Date</label>
          <input id="returnDate" pInputText type="date" class="w-full" [(ngModel)]="returnForm.returnedDate" />
        </div>
        <div class="flex items-center gap-2">
          <p-checkbox inputId="waivePenalty" [(ngModel)]="returnForm.waivePenalty" [binary]="true" />
          <label for="waivePenalty" class="text-sm cursor-pointer">Waive overdue penalty</label>
        </div>
        <div>
          <label for="returnRemarks" class="block text-xs font-medium mb-1">Remarks</label>
          <input id="returnRemarks" pInputText class="w-full" [(ngModel)]="returnForm.remarks" />
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showReturnDialog.set(false)" />
          <p-button label="Complete Return" icon="pi pi-check" [loading]="submitting()" (onClick)="submitReturnIssue()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Create Book Reservation" [(visible)]="showReserveDialog" [modal]="true" [style]="{ width: '30rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="resBook" class="block text-xs font-medium mb-1">Catalog Book *</label>
          <p-select
            inputId="resBook"
            class="w-full"
            [options]="bookOptions()"
            optionLabel="label"
            optionValue="value"
            [(ngModel)]="reserveForm.libraryBookId"
            placeholder="Select book"
          />
        </div>
        @if (canManage()) {
          <div>
            <label for="resStudent" class="block text-xs font-medium mb-1">Student</label>
            <p-select
              inputId="resStudent"
              class="w-full"
              [options]="studentOptions()"
              optionLabel="label"
              optionValue="value"
              [(ngModel)]="reserveForm.studentId"
              placeholder="Select student"
              [filter]="true"
            />
          </div>
        }
        <div>
          <label for="resNotes" class="block text-xs font-medium mb-1">Notes</label>
          <input id="resNotes" pInputText class="w-full" [(ngModel)]="reserveForm.notes" />
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showReserveDialog.set(false)" />
          <p-button label="Place Reservation" icon="pi pi-bookmark" [loading]="submitting()" (onClick)="submitReservation()" />
        </div>
      </div>
    </p-dialog>
  `
})
export class LibraryManagementPage implements OnInit {
  private readonly api = inject(CampusApiService);
  private readonly studentsApi = inject(StudentsApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotificationService);

  protected readonly books = signal<LibraryBookDto[]>([]);
  protected readonly issues = signal<LibraryBookIssueDto[]>([]);
  protected readonly reservations = signal<LibraryBookReservationDto[]>([]);
  protected readonly report = signal<LibraryReportDto | null>(null);
  protected readonly students = signal<StudentListItem[]>([]);
  protected readonly scannedCopy = signal<LibraryBookCopyDto | null>(null);
  protected readonly loading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected searchTerm = '';
  protected barcodeLookupQuery = '';
  protected activeIssuesOnly = true;

  protected readonly showCreateBookDialog = signal(false);
  protected readonly showAddCopyDialog = signal(false);
  protected readonly showIssueDialog = signal(false);
  protected readonly showReturnDialog = signal(false);
  protected readonly showReserveDialog = signal(false);

  protected selectedBookForCopy: LibraryBookDto | null = null;
  protected selectedIssueForReturn: LibraryBookIssueDto | null = null;

  protected bookForm = {
    isbn: '',
    title: '',
    author: '',
    publisher: '',
    category: 'General',
    shelfLocation: '',
    dailyPenaltyRate: 10,
    loanPeriodDays: 14,
    maxRenewalsAllowed: 2,
    initialCopyCount: 2,
    barcodePrefix: ''
  };

  protected copyForm = { accessionNumber: '', barcode: '', condition: 'Good' };
  protected issueForm = { studentId: '', barcode: '', customDueDate: '', remarks: '' };
  protected returnForm = { returnedDate: '', waivePenalty: false, remarks: '' };
  protected reserveForm = { libraryBookId: '', studentId: '', notes: '' };

  protected readonly canReadStaff = () => this.auth.hasPermission('campus.library.read');
  protected readonly canManage = () => this.auth.hasPermission('campus.library.manage');

  protected readonly studentOptions = computed(() =>
    this.students().map((s) => ({
      label: `${s.fullName} (${s.studentIdNumber})`,
      value: s.id
    }))
  );

  protected readonly bookOptions = computed(() =>
    this.books().map((b) => ({
      label: `${b.title} (${b.isbn})`,
      value: b.id
    }))
  );

  protected readonly topTitleBars = computed<BarDatum[]>(() =>
    (this.report()?.topTitles ?? []).map((b) => ({
      label: b.title,
      value: b.totalCopies,
      subLabel: `${b.availableCopies} available`
    }))
  );

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();
    try {
      const resPromise = firstValueFrom(this.api.getLibraryReservations(collegeId));
      if (this.canReadStaff()) {
        const [books, issues, report, reservations, studentPage] = await Promise.all([
          firstValueFrom(this.api.getLibraryBooks(collegeId, this.searchTerm || undefined)),
          firstValueFrom(this.api.getLibraryIssues(collegeId, null, this.activeIssuesOnly)),
          firstValueFrom(this.api.getLibraryReport(collegeId)),
          resPromise,
          firstValueFrom(this.studentsApi.getStudents({ collegeId, pageNumber: 1, pageSize: 50 })).catch(() => ({
            items: [] as StudentListItem[]
          }))
        ]);
        this.books.set(books);
        this.issues.set(issues);
        this.report.set(report);
        this.reservations.set(reservations);
        this.students.set(studentPage.items);
      } else {
        this.reservations.set(await resPromise);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async loadBooks(): Promise<void> {
    try {
      const books = await firstValueFrom(
        this.api.getLibraryBooks(this.context.selectedCollegeId(), this.searchTerm || undefined)
      );
      this.books.set(books);
    } catch (err) {
      this.notify.error('Search failed', parseApiError(err).detail);
    }
  }

  async loadIssues(): Promise<void> {
    try {
      const issues = await firstValueFrom(
        this.api.getLibraryIssues(this.context.selectedCollegeId(), null, this.activeIssuesOnly)
      );
      this.issues.set(issues);
    } catch (err) {
      this.notify.error('Failed to reload issues', parseApiError(err).detail);
    }
  }

  async lookupBarcode(): Promise<void> {
    if (!this.barcodeLookupQuery.trim()) return;
    this.submitting.set(true);
    try {
      const copy = await firstValueFrom(
        this.api.getCopyByBarcode(this.barcodeLookupQuery.trim(), this.context.selectedCollegeId())
      );
      this.scannedCopy.set(copy);
    } catch (err) {
      this.scannedCopy.set(null);
      this.notify.error('Barcode not found', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openCreateBook(): void {
    this.bookForm = {
      isbn: '',
      title: '',
      author: '',
      publisher: '',
      category: 'General',
      shelfLocation: '',
      dailyPenaltyRate: 10,
      loanPeriodDays: 14,
      maxRenewalsAllowed: 2,
      initialCopyCount: 2,
      barcodePrefix: ''
    };
    this.showCreateBookDialog.set(true);
  }

  async submitCreateBook(): Promise<void> {
    if (!this.bookForm.isbn.trim() || !this.bookForm.title.trim() || !this.bookForm.author.trim()) {
      this.notify.warn('Missing required fields', 'ISBN, title, and author are required.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createLibraryBook({
          collegeId: this.context.selectedCollegeId(),
          isbn: this.bookForm.isbn.trim(),
          title: this.bookForm.title.trim(),
          author: this.bookForm.author.trim(),
          publisher: this.bookForm.publisher.trim() || null,
          publicationYear: null,
          category: this.bookForm.category.trim() || 'General',
          shelfLocation: this.bookForm.shelfLocation.trim() || null,
          dailyPenaltyRate: Number(this.bookForm.dailyPenaltyRate),
          loanPeriodDays: Number(this.bookForm.loanPeriodDays),
          maxRenewalsAllowed: Number(this.bookForm.maxRenewalsAllowed),
          initialCopyCount: Number(this.bookForm.initialCopyCount),
          barcodePrefix: this.bookForm.barcodePrefix.trim() || null
        })
      );
      this.showCreateBookDialog.set(false);
      this.notify.success('Book cataloged');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not save book', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openAddCopy(book: LibraryBookDto): void {
    this.selectedBookForCopy = book;
    this.copyForm = { accessionNumber: '', barcode: '', condition: 'Good' };
    this.showAddCopyDialog.set(true);
  }

  async submitAddCopy(): Promise<void> {
    if (!this.selectedBookForCopy || !this.copyForm.accessionNumber.trim() || !this.copyForm.barcode.trim()) {
      this.notify.warn('Missing details', 'Accession number and barcode are required.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.addBookCopy(this.selectedBookForCopy.id, {
          collegeId: this.context.selectedCollegeId(),
          accessionNumber: this.copyForm.accessionNumber.trim(),
          barcode: this.copyForm.barcode.trim(),
          condition: this.copyForm.condition.trim() || 'Good'
        })
      );
      this.showAddCopyDialog.set(false);
      this.notify.success('Book copy added');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not add copy', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openIssueBook(): void {
    this.issueForm = { studentId: '', barcode: '', customDueDate: '', remarks: '' };
    this.showIssueDialog.set(true);
  }

  openIssueBookWithBarcode(barcode: string): void {
    this.issueForm = { studentId: '', barcode, customDueDate: '', remarks: '' };
    this.showIssueDialog.set(true);
  }

  async submitIssueBook(): Promise<void> {
    if (!this.issueForm.studentId || !this.issueForm.barcode.trim()) {
      this.notify.warn('Missing selection', 'Select a student and provide a book barcode.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.issueBook({
          collegeId: this.context.selectedCollegeId(),
          studentId: this.issueForm.studentId,
          bookCopyId: null,
          barcode: this.issueForm.barcode.trim(),
          customDueDate: this.issueForm.customDueDate || null,
          remarks: this.issueForm.remarks.trim() || null
        })
      );
      this.showIssueDialog.set(false);
      this.scannedCopy.set(null);
      this.notify.success('Book issued to student');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Issue failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async renewIssue(iss: LibraryBookIssueDto): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.renewBookIssue(iss.id, {
          collegeId: this.context.selectedCollegeId(),
          extendDays: null
        })
      );
      this.notify.success('Loan renewed');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Renewal blocked', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openReturnIssue(iss: LibraryBookIssueDto): void {
    this.selectedIssueForReturn = iss;
    this.returnForm = { returnedDate: new Date().toISOString().slice(0, 10), waivePenalty: false, remarks: '' };
    this.showReturnDialog.set(true);
  }

  async submitReturnIssue(): Promise<void> {
    if (!this.selectedIssueForReturn) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.returnBookIssue(this.selectedIssueForReturn.id, {
          collegeId: this.context.selectedCollegeId(),
          returnedDate: this.returnForm.returnedDate || null,
          waivePenalty: this.returnForm.waivePenalty,
          remarks: this.returnForm.remarks.trim() || null
        })
      );
      this.showReturnDialog.set(false);
      this.notify.success('Book return recorded');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Return failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openReserveBook(book: LibraryBookDto | null): void {
    this.reserveForm = { libraryBookId: book?.id ?? '', studentId: '', notes: '' };
    this.showReserveDialog.set(true);
  }

  async submitReservation(): Promise<void> {
    if (!this.reserveForm.libraryBookId) {
      this.notify.warn('Select a book', 'Please pick a catalog book to reserve.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createLibraryReservation({
          collegeId: this.context.selectedCollegeId(),
          libraryBookId: this.reserveForm.libraryBookId,
          studentId: this.reserveForm.studentId || null,
          expiresOnDate: null,
          notes: this.reserveForm.notes.trim() || null
        })
      );
      this.showReserveDialog.set(false);
      this.notify.success('Reservation placed');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Reservation failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async cancelReservation(res: LibraryBookReservationDto): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(this.api.cancelLibraryReservation(res.id, this.context.selectedCollegeId()));
      this.notify.success('Reservation cancelled');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Cancel failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async exportExcel(): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.exportLibraryReport(this.context.selectedCollegeId()));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'library-operations-report.xlsx';
      a.click();
      URL.revokeObjectURL(url);
      this.notify.success('Library report exported');
    } catch (err) {
      this.notify.error('Export failed', parseApiError(err).detail);
    }
  }

  protected issueTone(status: BookCirculationStatus): BadgeTone {
    switch (status) {
      case 'Returned':
        return 'success';
      case 'Issued':
        return 'info';
      case 'Overdue':
        return 'warning';
      case 'Lost':
        return 'danger';
    }
  }

  protected reservationTone(status: BookReservationStatus): BadgeTone {
    switch (status) {
      case 'Active':
        return 'info';
      case 'Fulfilled':
        return 'success';
      case 'Cancelled':
      case 'Expired':
        return 'neutral';
    }
  }

  protected formatCurrency(amount: number): string {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(
      amount || 0
    );
  }
}
