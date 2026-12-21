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
import { TextareaModule } from 'primeng/textarea';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { CampusApiService } from '@core/campus/campus-api.service';
import {
  HostelAllocationDto,
  HostelAllocationStatus,
  HostelBuildingDto,
  HostelCheckMovementType,
  HostelComplaintDto,
  HostelComplaintStatus,
  HostelGenderPolicy,
  HostelMovementLogDto,
  HostelReportDto,
  HostelRoomDto,
  HostelRoomType,
  HostelVisitorLogDto
} from '@core/campus/campus.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { ChartSlice } from '@core/saas/saas.models';
import { NotificationService } from '@core/services/notification.service';
import { StudentsApiService } from '@core/students/students-api.service';
import { StudentListItem } from '@core/students/students.models';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { DonutChartComponent } from '@shared/ui/charts/donut-chart.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-hostel-management-page',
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
    TextareaModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    MetricCardComponent,
    StatusBadgeComponent,
    DonutChartComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Campus Operations • Hostel"
        title="Hostel Buildings, Bed Allocations & Resident Safety"
        subtitle="Manage residence halls, rooms and beds, check-in/check-out synced to student dues, visitor logs, gate movements, and maintenance complaints."
      >
        <div class="flex flex-wrap items-center gap-2">
          @if (canReadStaff()) {
            <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportExcel()" />
          }
          @if (canManage()) {
            <p-button label="New Building" icon="pi pi-building" severity="secondary" [outlined]="true" size="small" (onClick)="openBuildingDialog()" />
            <p-button label="Allocate Bed" icon="pi pi-home" size="small" (onClick)="openAllocateDialog()" />
          }
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && !report() && allocations().length === 0) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        @if (report(); as rep) {
          <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <app-metric-card
              label="Buildings & Rooms"
              [value]="rep.totalBuildings + ' / ' + rep.totalRooms"
              [hint]="rep.occupiedBeds + ' of ' + rep.totalBeds + ' beds occupied'"
              icon="pi pi-building"
            />
            <app-metric-card
              label="Bed Occupancy"
              [value]="rep.occupancyRatePercent + '%'"
              [hint]="rep.availableBeds + ' beds available'"
              icon="pi pi-chart-pie"
            />
            <app-metric-card
              label="Complaints & Visitors"
              [value]="rep.openComplaintsCount + ' open'"
              [hint]="rep.activeVisitorsCount + ' visitors on campus'"
              icon="pi pi-exclamation-circle"
            />
            <app-metric-card
              label="Monthly Hostel Billing"
              [value]="formatCurrency(rep.monthlyFeeBillingTotal)"
              hint="Active resident room fees"
              icon="pi pi-wallet"
            />
          </div>

          @if (occupancySlices().length > 0) {
            <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
              <h2 class="text-sm font-semibold m-0">Occupancy Breakdown</h2>
              <app-donut-chart [slices]="occupancySlices()" ariaLabel="Hostel bed occupancy breakdown" />
            </section>
          }
        }

        <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs">
          <p-tabs value="0">
            <p-tablist>
              @if (canReadStaff()) {
                <p-tab value="0">Buildings &amp; Rooms</p-tab>
              }
              <p-tab [value]="canReadStaff() ? '1' : '0'">Bed Allocations ({{ allocations().length }})</p-tab>
              @if (canReadStaff()) {
                <p-tab value="2">Visitors &amp; Gate Logs</p-tab>
              }
              <p-tab [value]="canReadStaff() ? '3' : '1'">Complaints ({{ complaints().length }})</p-tab>
            </p-tablist>

            <p-tabpanels>
              @if (canReadStaff()) {
                <p-tabpanel value="0">
                  <div class="space-y-6 pt-4">
                    <div class="flex flex-wrap items-center justify-between gap-2">
                      <h3 class="text-sm font-semibold m-0">Hostel Buildings</h3>
                      @if (canManage()) {
                        <div class="flex gap-2">
                          <p-button label="Add Building" icon="pi pi-plus" severity="secondary" [outlined]="true" size="small" (onClick)="openBuildingDialog()" />
                          <p-button label="Add Room" icon="pi pi-plus" size="small" (onClick)="openRoomDialog()" />
                        </div>
                      }
                    </div>

                    @if (buildings().length === 0) {
                      <app-empty-state title="No hostel buildings yet" description="Create a hostel building and add rooms to generate allocatable beds." />
                    } @else {
                      <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
                        @for (b of buildings(); track b.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-4 space-y-2">
                            <div class="flex items-start justify-between gap-2">
                              <div>
                                <div class="font-semibold">{{ b.name }}</div>
                                <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ b.code }} &bull; {{ b.totalFloors }} floors</div>
                              </div>
                              <app-status-badge [label]="b.genderPolicy" tone="info" />
                            </div>
                            <div class="text-xs text-[var(--text-muted)]">Warden: {{ b.wardenName }} ({{ b.wardenPhone }})</div>
                            <div class="text-xs font-mono-code">{{ b.roomsCount }} rooms &bull; {{ b.occupiedBedsCount }} / {{ b.totalBedsCount }} occupied</div>
                          </div>
                        }
                      </div>
                    }

                    @if (rooms().length > 0) {
                      <div class="overflow-x-auto">
                        <table class="w-full text-sm text-left border-collapse">
                          <thead>
                            <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                              <th class="py-2 pr-4">Building &amp; Room</th>
                              <th class="py-2 pr-4">Type</th>
                              <th class="py-2 pr-4 text-right">Monthly Fee</th>
                              <th class="py-2 pr-4 text-right">Available</th>
                              <th class="py-2">Beds Status</th>
                            </tr>
                          </thead>
                          <tbody class="divide-y divide-[var(--border-subtle)]">
                            @for (r of rooms(); track r.id) {
                              <tr>
                                <td class="py-3 pr-4">
                                  <div class="font-medium">{{ r.buildingName }} &bull; Room {{ r.roomNumber }}</div>
                                  <div class="text-xs text-[var(--text-muted)]">Floor {{ r.floorNumber }} @if (r.hasAc) { &bull; AC }</div>
                                </td>
                                <td class="py-3 pr-4 text-xs">{{ r.roomType }} ({{ r.capacity }})</td>
                                <td class="py-3 pr-4 text-right font-mono-code">{{ formatCurrency(r.monthlyFeeAmount) }}</td>
                                <td class="py-3 pr-4 text-right font-mono-code">{{ r.availableBedsCount }} / {{ r.capacity }}</td>
                                <td class="py-3">
                                  <div class="flex flex-wrap gap-1.5">
                                    @for (bed of r.beds; track bed.id) {
                                      <app-status-badge
                                        [label]="bed.bedCode + ': ' + bed.status"
                                        [tone]="bed.status === 'Available' ? 'success' : bed.status === 'Occupied' ? 'info' : 'warning'"
                                      />
                                    }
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
              }

              <p-tabpanel [value]="canReadStaff() ? '1' : '0'">
                <div class="space-y-4 pt-4">
                  @if (allocations().length === 0) {
                    <app-empty-state title="No bed allocations" description="Allocate an available room bed to check in a resident student." />
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm text-left border-collapse">
                        <thead>
                          <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                            <th class="py-2 pr-4">Allocation #</th>
                            <th class="py-2 pr-4">Student</th>
                            <th class="py-2 pr-4">Room &amp; Bed</th>
                            <th class="py-2 pr-4">Dates</th>
                            <th class="py-2 pr-4 text-right">Fee</th>
                            <th class="py-2 pr-4">Status</th>
                            <th class="py-2 text-right">Actions</th>
                          </tr>
                        </thead>
                        <tbody class="divide-y divide-[var(--border-subtle)]">
                          @for (alloc of allocations(); track alloc.id) {
                            <tr>
                              <td class="py-3 pr-4 font-mono-code text-xs">{{ alloc.allocationNumber }}</td>
                              <td class="py-3 pr-4">
                                <div class="font-medium">{{ alloc.studentName }}</div>
                                <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ alloc.studentIdNumber }}</div>
                              </td>
                              <td class="py-3 pr-4 text-xs">{{ alloc.buildingName }} &bull; Room {{ alloc.roomNumber }} / {{ alloc.bedCode }}</td>
                              <td class="py-3 pr-4 text-xs">In: {{ alloc.checkInDate }} @if (alloc.checkOutDate) { &bull; Out: {{ alloc.checkOutDate }} }</td>
                              <td class="py-3 pr-4 text-right font-mono-code">{{ formatCurrency(alloc.monthlyFeeAmount) }}</td>
                              <td class="py-3 pr-4">
                                <app-status-badge [label]="alloc.status" [tone]="allocationTone(alloc.status)" />
                              </td>
                              <td class="py-3 text-right">
                                @if (canManage() && alloc.status === 'Active') {
                                  <p-button label="Check Out" size="small" severity="secondary" [outlined]="true" [loading]="submitting()" (onClick)="checkoutAllocation(alloc)" />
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

              @if (canReadStaff()) {
                <p-tabpanel value="2">
                  <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                    <div class="space-y-3">
                      <div class="flex items-center justify-between">
                        <h3 class="text-sm font-semibold m-0">Visitor Register</h3>
                        @if (canManage()) {
                          <p-button label="Log Visitor" icon="pi pi-plus" size="small" (onClick)="openVisitorDialog()" />
                        }
                      </div>
                      @if (visitors().length === 0) {
                        <app-empty-state title="No visitors logged" description="Log guest visits for hostel residents with entry and departure timestamps." />
                      } @else {
                        <div class="space-y-2">
                          @for (v of visitors(); track v.id) {
                            <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-2">
                              <div class="text-sm">
                                <div class="font-medium">{{ v.visitorName }} <span class="text-xs text-[var(--text-muted)]">({{ v.relationship }})</span></div>
                                <div class="text-xs text-[var(--text-muted)]">Visiting {{ v.studentName }} &bull; {{ v.buildingName }} &bull; {{ v.purpose }}</div>
                              </div>
                              @if (!v.checkedOutAtUtc && canManage()) {
                                <p-button label="Check Out" size="small" severity="secondary" [outlined]="true" [loading]="submitting()" (onClick)="checkoutVisitor(v)" />
                              } @else {
                                <app-status-badge label="Checked Out" tone="neutral" />
                              }
                            </div>
                          }
                        </div>
                      }
                    </div>

                    <div class="space-y-3">
                      <div class="flex items-center justify-between">
                        <h3 class="text-sm font-semibold m-0">Resident Check-In / Gate Movements</h3>
                        @if (canManage()) {
                          <p-button label="Record Movement" icon="pi pi-arrows-h" size="small" (onClick)="openMovementDialog()" />
                        }
                      </div>
                      @if (movements().length === 0) {
                        <app-empty-state title="No gate movements logged" description="Record resident check-ins, check-outs, or gate passes here." />
                      } @else {
                        <div class="space-y-2">
                          @for (m of movements(); track m.id) {
                            <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-2">
                              <div class="text-sm">
                                <div class="font-medium">{{ m.studentName }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ m.studentIdNumber }})</span></div>
                                <div class="text-xs text-[var(--text-muted)]">{{ m.buildingName }} &bull; {{ m.recordedAtUtc | date:'short' }} @if (m.notes) { &bull; {{ m.notes }} }</div>
                              </div>
                              <app-status-badge [label]="m.movementType" tone="info" />
                            </div>
                          }
                        </div>
                      }
                    </div>
                  </div>
                </p-tabpanel>
              }

              <p-tabpanel [value]="canReadStaff() ? '3' : '1'">
                <div class="space-y-4 pt-4">
                  <div class="flex justify-end">
                    <p-button label="File Complaint" icon="pi pi-plus" size="small" (onClick)="openComplaintDialog()" />
                  </div>
                  @if (complaints().length === 0) {
                    <app-empty-state title="No complaints" description="Hostel maintenance or service complaints appear here." />
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm text-left border-collapse">
                        <thead>
                          <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                            <th class="py-2 pr-4">Complaint #</th>
                            <th class="py-2 pr-4">Resident</th>
                            <th class="py-2 pr-4">Issue</th>
                            <th class="py-2 pr-4">Status</th>
                            <th class="py-2 text-right">Actions</th>
                          </tr>
                        </thead>
                        <tbody class="divide-y divide-[var(--border-subtle)]">
                          @for (c of complaints(); track c.id) {
                            <tr>
                              <td class="py-3 pr-4 font-mono-code text-xs">{{ c.complaintNumber }}</td>
                              <td class="py-3 pr-4 text-xs">{{ c.studentName }} &bull; {{ c.buildingName }}</td>
                              <td class="py-3 pr-4">
                                <div class="font-medium">{{ c.title }}</div>
                                <div class="text-xs text-[var(--text-muted)]">{{ c.category }} &bull; {{ c.description }}</div>
                              </td>
                              <td class="py-3 pr-4">
                                <app-status-badge [label]="c.status" [tone]="complaintTone(c.status)" />
                              </td>
                              <td class="py-3 text-right">
                                @if (canManage() && c.status !== 'Resolved' && c.status !== 'Dismissed') {
                                  <p-button label="Resolve" size="small" (onClick)="openResolveComplaint(c)" />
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

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Create Hostel Building" [(visible)]="showBuildingDialog" [modal]="true" [style]="{ width: '30rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="hbCode" class="block text-xs font-medium mb-1">Building Code *</label>
            <input id="hbCode" pInputText class="w-full" [(ngModel)]="buildingForm.code" placeholder="HB-N1" />
          </div>
          <div>
            <label for="hbPolicy" class="block text-xs font-medium mb-1">Gender Policy</label>
            <p-select inputId="hbPolicy" class="w-full" [options]="genderPolicies" optionLabel="label" optionValue="value" [(ngModel)]="buildingForm.genderPolicy" />
          </div>
        </div>
        <div>
          <label for="hbName" class="block text-xs font-medium mb-1">Building Name *</label>
          <input id="hbName" pInputText class="w-full" [(ngModel)]="buildingForm.name" placeholder="North Block Residence" />
        </div>
        <div class="grid grid-cols-3 gap-3">
          <div>
            <label for="hbFloors" class="block text-xs font-medium mb-1">Floors</label>
            <input id="hbFloors" pInputText type="number" class="w-full" [(ngModel)]="buildingForm.totalFloors" />
          </div>
          <div>
            <label for="hbWarden" class="block text-xs font-medium mb-1">Warden Name *</label>
            <input id="hbWarden" pInputText class="w-full" [(ngModel)]="buildingForm.wardenName" />
          </div>
          <div>
            <label for="hbPhone" class="block text-xs font-medium mb-1">Warden Phone *</label>
            <input id="hbPhone" pInputText class="w-full" [(ngModel)]="buildingForm.wardenPhone" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showBuildingDialog.set(false)" />
          <p-button label="Create Building" icon="pi pi-check" [loading]="submitting()" (onClick)="submitBuilding()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Create Hostel Room &amp; Beds" [(visible)]="showRoomDialog" [modal]="true" [style]="{ width: '30rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="hrBuilding" class="block text-xs font-medium mb-1">Building *</label>
          <p-select inputId="hrBuilding" class="w-full" [options]="buildingOptions()" optionLabel="label" optionValue="value" [(ngModel)]="roomForm.hostelBuildingId" placeholder="Select building" />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="hrNumber" class="block text-xs font-medium mb-1">Room Number *</label>
            <input id="hrNumber" pInputText class="w-full" [(ngModel)]="roomForm.roomNumber" placeholder="101" />
          </div>
          <div>
            <label for="hrType" class="block text-xs font-medium mb-1">Room Type</label>
            <p-select inputId="hrType" class="w-full" [options]="roomTypes" optionLabel="label" optionValue="value" [(ngModel)]="roomForm.roomType" />
          </div>
        </div>
        <div class="grid grid-cols-3 gap-3">
          <div>
            <label for="hrFloor" class="block text-xs font-medium mb-1">Floor</label>
            <input id="hrFloor" pInputText type="number" class="w-full" [(ngModel)]="roomForm.floorNumber" />
          </div>
          <div>
            <label for="hrCapacity" class="block text-xs font-medium mb-1">Beds Capacity</label>
            <input id="hrCapacity" pInputText type="number" class="w-full" [(ngModel)]="roomForm.capacity" />
          </div>
          <div>
            <label for="hrFee" class="block text-xs font-medium mb-1">Monthly Fee</label>
            <input id="hrFee" pInputText type="number" class="w-full" [(ngModel)]="roomForm.monthlyFeeAmount" />
          </div>
        </div>
        <div class="flex items-center gap-2">
          <p-checkbox inputId="hrAc" [(ngModel)]="roomForm.hasAc" [binary]="true" />
          <label for="hrAc" class="text-sm cursor-pointer">Air-conditioned room</label>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showRoomDialog.set(false)" />
          <p-button label="Create Room" icon="pi pi-check" [loading]="submitting()" (onClick)="submitRoom()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Allocate Hostel Bed" [(visible)]="showAllocateDialog" [modal]="true" [style]="{ width: '30rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="allocStudent" class="block text-xs font-medium mb-1">Student *</label>
          <p-select inputId="allocStudent" class="w-full" [options]="studentOptions()" optionLabel="label" optionValue="value" [(ngModel)]="allocateForm.studentId" [filter]="true" placeholder="Select student" />
        </div>
        <div>
          <label for="allocBed" class="block text-xs font-medium mb-1">Available Bed *</label>
          <p-select inputId="allocBed" class="w-full" [options]="availableBedOptions()" optionLabel="label" optionValue="value" [(ngModel)]="allocateForm.hostelBedId" [filter]="true" placeholder="Select bed" />
        </div>
        <div>
          <label for="allocRemarks" class="block text-xs font-medium mb-1">Remarks</label>
          <input id="allocRemarks" pInputText class="w-full" [(ngModel)]="allocateForm.remarks" />
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showAllocateDialog.set(false)" />
          <p-button label="Allocate Bed" icon="pi pi-check" [loading]="submitting()" (onClick)="submitAllocate()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Record Hostel Visitor" [(visible)]="showVisitorDialog" [modal]="true" [style]="{ width: '30rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="visBuilding" class="block text-xs font-medium mb-1">Building *</label>
            <p-select inputId="visBuilding" class="w-full" [options]="buildingOptions()" optionLabel="label" optionValue="value" [(ngModel)]="visitorForm.hostelBuildingId" />
          </div>
          <div>
            <label for="visStudent" class="block text-xs font-medium mb-1">Resident *</label>
            <p-select inputId="visStudent" class="w-full" [options]="studentOptions()" optionLabel="label" optionValue="value" [(ngModel)]="visitorForm.studentId" [filter]="true" />
          </div>
        </div>
        <div>
          <label for="visName" class="block text-xs font-medium mb-1">Visitor Name *</label>
          <input id="visName" pInputText class="w-full" [(ngModel)]="visitorForm.visitorName" />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="visRel" class="block text-xs font-medium mb-1">Relationship *</label>
            <input id="visRel" pInputText class="w-full" [(ngModel)]="visitorForm.relationship" placeholder="Parent" />
          </div>
          <div>
            <label for="visPhone" class="block text-xs font-medium mb-1">Phone *</label>
            <input id="visPhone" pInputText class="w-full" [(ngModel)]="visitorForm.visitorPhone" />
          </div>
        </div>
        <div>
          <label for="visPurpose" class="block text-xs font-medium mb-1">Purpose *</label>
          <input id="visPurpose" pInputText class="w-full" [(ngModel)]="visitorForm.purpose" />
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showVisitorDialog.set(false)" />
          <p-button label="Check In Visitor" icon="pi pi-check" [loading]="submitting()" (onClick)="submitVisitor()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Record Resident Gate Movement" [(visible)]="showMovementDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="mvBuilding" class="block text-xs font-medium mb-1">Building *</label>
          <p-select inputId="mvBuilding" class="w-full" [options]="buildingOptions()" optionLabel="label" optionValue="value" [(ngModel)]="movementForm.hostelBuildingId" />
        </div>
        <div>
          <label for="mvStudent" class="block text-xs font-medium mb-1">Student *</label>
          <p-select inputId="mvStudent" class="w-full" [options]="studentOptions()" optionLabel="label" optionValue="value" [(ngModel)]="movementForm.studentId" [filter]="true" />
        </div>
        <div>
          <label for="mvType" class="block text-xs font-medium mb-1">Movement Type</label>
          <p-select inputId="mvType" class="w-full" [options]="movementTypes" optionLabel="label" optionValue="value" [(ngModel)]="movementForm.movementType" />
        </div>
        <div>
          <label for="mvNotes" class="block text-xs font-medium mb-1">Notes</label>
          <input id="mvNotes" pInputText class="w-full" [(ngModel)]="movementForm.notes" />
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showMovementDialog.set(false)" />
          <p-button label="Record" icon="pi pi-check" [loading]="submitting()" (onClick)="submitMovement()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="File Hostel Complaint" [(visible)]="showComplaintDialog" [modal]="true" [style]="{ width: '30rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="hcBuilding" class="block text-xs font-medium mb-1">Building *</label>
          <p-select inputId="hcBuilding" class="w-full" [options]="buildingOptions()" optionLabel="label" optionValue="value" [(ngModel)]="complaintForm.hostelBuildingId" />
        </div>
        @if (canManage()) {
          <div>
            <label for="hcStudent" class="block text-xs font-medium mb-1">Resident</label>
            <p-select inputId="hcStudent" class="w-full" [options]="studentOptions()" optionLabel="label" optionValue="value" [(ngModel)]="complaintForm.studentId" [filter]="true" />
          </div>
        }
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="hcCategory" class="block text-xs font-medium mb-1">Category *</label>
            <input id="hcCategory" pInputText class="w-full" [(ngModel)]="complaintForm.category" placeholder="Plumbing / Electrical" />
          </div>
          <div>
            <label for="hcTitle" class="block text-xs font-medium mb-1">Title *</label>
            <input id="hcTitle" pInputText class="w-full" [(ngModel)]="complaintForm.title" />
          </div>
        </div>
        <div>
          <label for="hcDesc" class="block text-xs font-medium mb-1">Description *</label>
          <textarea id="hcDesc" pTextarea class="w-full" rows="3" [(ngModel)]="complaintForm.description"></textarea>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showComplaintDialog.set(false)" />
          <p-button label="Submit Complaint" icon="pi pi-check" [loading]="submitting()" (onClick)="submitComplaint()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Resolve Hostel Complaint" [(visible)]="showResolveDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="resStatus" class="block text-xs font-medium mb-1">Resolution Status</label>
          <p-select inputId="resStatus" class="w-full" [options]="complaintResolutionStatuses" optionLabel="label" optionValue="value" [(ngModel)]="resolveForm.status" />
        </div>
        <div>
          <label for="resNotes" class="block text-xs font-medium mb-1">Resolution Notes</label>
          <textarea id="resNotes" pTextarea class="w-full" rows="3" [(ngModel)]="resolveForm.resolutionNotes"></textarea>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showResolveDialog.set(false)" />
          <p-button label="Save Resolution" icon="pi pi-check" [loading]="submitting()" (onClick)="submitResolveComplaint()" />
        </div>
      </div>
    </p-dialog>
  `
})
export class HostelManagementPage implements OnInit {
  private readonly api = inject(CampusApiService);
  private readonly studentsApi = inject(StudentsApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotificationService);

  protected readonly buildings = signal<HostelBuildingDto[]>([]);
  protected readonly rooms = signal<HostelRoomDto[]>([]);
  protected readonly allocations = signal<HostelAllocationDto[]>([]);
  protected readonly visitors = signal<HostelVisitorLogDto[]>([]);
  protected readonly movements = signal<HostelMovementLogDto[]>([]);
  protected readonly complaints = signal<HostelComplaintDto[]>([]);
  protected readonly report = signal<HostelReportDto | null>(null);
  protected readonly students = signal<StudentListItem[]>([]);

  protected readonly loading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly showBuildingDialog = signal(false);
  protected readonly showRoomDialog = signal(false);
  protected readonly showAllocateDialog = signal(false);
  protected readonly showVisitorDialog = signal(false);
  protected readonly showMovementDialog = signal(false);
  protected readonly showComplaintDialog = signal(false);
  protected readonly showResolveDialog = signal(false);

  protected selectedComplaint: HostelComplaintDto | null = null;

  protected readonly genderPolicies: { label: string; value: HostelGenderPolicy }[] = [
    { label: 'Boys Hostel', value: 'Boys' },
    { label: 'Girls Hostel', value: 'Girls' },
    { label: 'Co-Ed Hostel', value: 'CoEd' }
  ];

  protected readonly roomTypes: { label: string; value: HostelRoomType }[] = [
    { label: 'Single', value: 'Single' },
    { label: 'Double', value: 'Double' },
    { label: 'Triple', value: 'Triple' },
    { label: 'Dormitory', value: 'Dormitory' }
  ];

  protected readonly movementTypes: { label: string; value: HostelCheckMovementType }[] = [
    { label: 'Check In', value: 'CheckIn' },
    { label: 'Check Out', value: 'CheckOut' },
    { label: 'Gate Out', value: 'GateOut' },
    { label: 'Gate Return', value: 'GateReturn' }
  ];

  protected readonly complaintResolutionStatuses: { label: string; value: HostelComplaintStatus }[] = [
    { label: 'In Progress', value: 'InProgress' },
    { label: 'Resolved', value: 'Resolved' },
    { label: 'Dismissed', value: 'Dismissed' }
  ];

  protected buildingForm = {
    code: '',
    name: '',
    genderPolicy: 'Boys' as HostelGenderPolicy,
    totalFloors: 3,
    wardenName: '',
    wardenPhone: ''
  };
  protected roomForm = {
    hostelBuildingId: '',
    roomNumber: '',
    floorNumber: 1,
    roomType: 'Double' as HostelRoomType,
    capacity: 2,
    monthlyFeeAmount: 5500,
    hasAc: false
  };
  protected allocateForm = { studentId: '', hostelBedId: '', remarks: '' };
  protected visitorForm = {
    hostelBuildingId: '',
    studentId: '',
    visitorName: '',
    relationship: 'Parent',
    visitorPhone: '',
    purpose: ''
  };
  protected movementForm = {
    hostelBuildingId: '',
    studentId: '',
    movementType: 'GateOut' as HostelCheckMovementType,
    notes: ''
  };
  protected complaintForm = {
    hostelBuildingId: '',
    studentId: '',
    category: 'Maintenance',
    title: '',
    description: ''
  };
  protected resolveForm = {
    status: 'Resolved' as HostelComplaintStatus,
    resolutionNotes: ''
  };

  protected readonly canReadStaff = () => this.auth.hasPermission('campus.hostel.read');
  protected readonly canManage = () => this.auth.hasPermission('campus.hostel.manage');

  protected readonly studentOptions = computed(() =>
    this.students().map((s) => ({ label: `${s.fullName} (${s.studentIdNumber})`, value: s.id }))
  );

  protected readonly buildingOptions = computed(() =>
    this.buildings().map((b) => ({ label: `${b.name} (${b.code})`, value: b.id }))
  );

  protected readonly availableBedOptions = computed(() =>
    this.rooms().flatMap((r) =>
      r.beds
        .filter((bed) => bed.status === 'Available')
        .map((bed) => ({
          label: `${r.buildingName} • Room ${r.roomNumber} • Bed ${bed.bedCode}`,
          value: bed.id
        }))
    )
  );

  protected readonly occupancySlices = computed<ChartSlice[]>(() => {
    const rep = this.report();
    if (!rep || rep.totalBeds === 0) return [];
    return [
      { label: 'Occupied Beds', count: rep.occupiedBeds, colorToken: '#4f46e5' },
      { label: 'Available Beds', count: rep.availableBeds, colorToken: '#10b981' }
    ];
  });

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();
    try {
      const allocPromise = firstValueFrom(this.api.getHostelAllocations(collegeId));
      const complaintsPromise = firstValueFrom(this.api.getHostelComplaints(collegeId));
      if (this.canReadStaff()) {
        const [buildings, rooms, allocations, visitors, movements, complaints, report, studentPage] = await Promise.all([
          firstValueFrom(this.api.getHostelBuildings(collegeId)),
          firstValueFrom(this.api.getHostelRooms(collegeId)),
          allocPromise,
          firstValueFrom(this.api.getHostelVisitors(collegeId)),
          firstValueFrom(this.api.getHostelMovements(collegeId)),
          complaintsPromise,
          firstValueFrom(this.api.getHostelReport(collegeId)),
          firstValueFrom(this.studentsApi.getStudents({ collegeId, pageNumber: 1, pageSize: 50 })).catch(() => ({
            items: [] as StudentListItem[]
          }))
        ]);
        this.buildings.set(buildings);
        this.rooms.set(rooms);
        this.allocations.set(allocations);
        this.visitors.set(visitors);
        this.movements.set(movements);
        this.complaints.set(complaints);
        this.report.set(report);
        this.students.set(studentPage.items);
      } else {
        const [allocations, complaints] = await Promise.all([allocPromise, complaintsPromise]);
        this.allocations.set(allocations);
        this.complaints.set(complaints);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  openBuildingDialog(): void {
    this.buildingForm = { code: '', name: '', genderPolicy: 'Boys', totalFloors: 3, wardenName: '', wardenPhone: '' };
    this.showBuildingDialog.set(true);
  }

  async submitBuilding(): Promise<void> {
    if (!this.buildingForm.code.trim() || !this.buildingForm.name.trim() || !this.buildingForm.wardenName.trim()) {
      this.notify.warn('Missing details', 'Building code, name, and warden name are required.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createHostelBuilding({
          collegeId: this.context.selectedCollegeId(),
          campusId: null,
          code: this.buildingForm.code.trim(),
          name: this.buildingForm.name.trim(),
          genderPolicy: this.buildingForm.genderPolicy,
          totalFloors: Number(this.buildingForm.totalFloors),
          wardenName: this.buildingForm.wardenName.trim(),
          wardenPhone: this.buildingForm.wardenPhone.trim()
        })
      );
      this.showBuildingDialog.set(false);
      this.notify.success('Hostel building created');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not create building', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openRoomDialog(): void {
    this.roomForm = {
      hostelBuildingId: this.buildings()[0]?.id ?? '',
      roomNumber: '',
      floorNumber: 1,
      roomType: 'Double',
      capacity: 2,
      monthlyFeeAmount: 5500,
      hasAc: false
    };
    this.showRoomDialog.set(true);
  }

  async submitRoom(): Promise<void> {
    if (!this.roomForm.hostelBuildingId || !this.roomForm.roomNumber.trim()) {
      this.notify.warn('Missing details', 'Select a building and enter a room number.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createHostelRoom({
          collegeId: this.context.selectedCollegeId(),
          hostelBuildingId: this.roomForm.hostelBuildingId,
          roomNumber: this.roomForm.roomNumber.trim(),
          floorNumber: Number(this.roomForm.floorNumber),
          roomType: this.roomForm.roomType,
          capacity: Number(this.roomForm.capacity),
          monthlyFeeAmount: Number(this.roomForm.monthlyFeeAmount),
          hasAc: this.roomForm.hasAc
        })
      );
      this.showRoomDialog.set(false);
      this.notify.success('Room & beds created');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not create room', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openAllocateDialog(): void {
    this.allocateForm = { studentId: '', hostelBedId: '', remarks: '' };
    this.showAllocateDialog.set(true);
  }

  async submitAllocate(): Promise<void> {
    if (!this.allocateForm.studentId || !this.allocateForm.hostelBedId) {
      this.notify.warn('Missing selection', 'Select both a student and an available bed.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.allocateHostelBed({
          collegeId: this.context.selectedCollegeId(),
          studentId: this.allocateForm.studentId,
          hostelBedId: this.allocateForm.hostelBedId,
          checkInDate: null,
          remarks: this.allocateForm.remarks.trim() || null
        })
      );
      this.showAllocateDialog.set(false);
      this.notify.success('Hostel bed allocated');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Allocation failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async checkoutAllocation(alloc: HostelAllocationDto): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.checkoutHostelAllocation(alloc.id, {
          collegeId: this.context.selectedCollegeId(),
          checkOutDate: null,
          remarks: 'Checked out from Hostel Console'
        })
      );
      this.notify.success('Resident checked out');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Checkout failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openVisitorDialog(): void {
    this.visitorForm = {
      hostelBuildingId: this.buildings()[0]?.id ?? '',
      studentId: '',
      visitorName: '',
      relationship: 'Parent',
      visitorPhone: '',
      purpose: ''
    };
    this.showVisitorDialog.set(true);
  }

  async submitVisitor(): Promise<void> {
    if (!this.visitorForm.hostelBuildingId || !this.visitorForm.studentId || !this.visitorForm.visitorName.trim()) {
      this.notify.warn('Missing details', 'Building, resident, and visitor name are required.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.recordHostelVisitor({
          collegeId: this.context.selectedCollegeId(),
          hostelBuildingId: this.visitorForm.hostelBuildingId,
          studentId: this.visitorForm.studentId,
          visitorName: this.visitorForm.visitorName.trim(),
          relationship: this.visitorForm.relationship.trim() || 'Guest',
          visitorPhone: this.visitorForm.visitorPhone.trim(),
          purpose: this.visitorForm.purpose.trim() || 'Visit'
        })
      );
      this.showVisitorDialog.set(false);
      this.notify.success('Visitor checked in');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Visitor check-in failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async checkoutVisitor(v: HostelVisitorLogDto): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(this.api.checkoutHostelVisitor(v.id, this.context.selectedCollegeId()));
      this.notify.success('Visitor checked out');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Visitor checkout failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openMovementDialog(): void {
    this.movementForm = {
      hostelBuildingId: this.buildings()[0]?.id ?? '',
      studentId: '',
      movementType: 'GateOut',
      notes: ''
    };
    this.showMovementDialog.set(true);
  }

  async submitMovement(): Promise<void> {
    if (!this.movementForm.hostelBuildingId || !this.movementForm.studentId) {
      this.notify.warn('Missing details', 'Select building and resident student.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.recordHostelMovement({
          collegeId: this.context.selectedCollegeId(),
          hostelBuildingId: this.movementForm.hostelBuildingId,
          studentId: this.movementForm.studentId,
          movementType: this.movementForm.movementType,
          notes: this.movementForm.notes.trim() || null
        })
      );
      this.showMovementDialog.set(false);
      this.notify.success('Gate movement logged');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Failed to log movement', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openComplaintDialog(): void {
    this.complaintForm = {
      hostelBuildingId: this.buildings()[0]?.id ?? this.allocations()[0]?.hostelBuildingId ?? '',
      studentId: '',
      category: 'Maintenance',
      title: '',
      description: ''
    };
    this.showComplaintDialog.set(true);
  }

  async submitComplaint(): Promise<void> {
    if (!this.complaintForm.hostelBuildingId || !this.complaintForm.title.trim() || !this.complaintForm.description.trim()) {
      this.notify.warn('Missing details', 'Building, title, and description are required.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createHostelComplaint({
          collegeId: this.context.selectedCollegeId(),
          hostelBuildingId: this.complaintForm.hostelBuildingId,
          hostelRoomId: null,
          studentId: this.complaintForm.studentId || null,
          category: this.complaintForm.category.trim() || 'Maintenance',
          title: this.complaintForm.title.trim(),
          description: this.complaintForm.description.trim()
        })
      );
      this.showComplaintDialog.set(false);
      this.notify.success('Complaint submitted');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Complaint submission failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openResolveComplaint(c: HostelComplaintDto): void {
    this.selectedComplaint = c;
    this.resolveForm = { status: 'Resolved', resolutionNotes: '' };
    this.showResolveDialog.set(true);
  }

  async submitResolveComplaint(): Promise<void> {
    if (!this.selectedComplaint) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.resolveHostelComplaint(this.selectedComplaint.id, {
          collegeId: this.context.selectedCollegeId(),
          status: this.resolveForm.status,
          resolutionNotes: this.resolveForm.resolutionNotes.trim() || null
        })
      );
      this.showResolveDialog.set(false);
      this.notify.success('Complaint updated');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Update failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async exportExcel(): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.exportHostelReport(this.context.selectedCollegeId()));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'hostel-operations-report.xlsx';
      a.click();
      URL.revokeObjectURL(url);
      this.notify.success('Hostel report exported');
    } catch (err) {
      this.notify.error('Export failed', parseApiError(err).detail);
    }
  }

  protected allocationTone(status: HostelAllocationStatus): BadgeTone {
    switch (status) {
      case 'Active':
        return 'success';
      case 'CheckedOut':
        return 'neutral';
      case 'Cancelled':
        return 'danger';
    }
  }

  protected complaintTone(status: HostelComplaintStatus): BadgeTone {
    switch (status) {
      case 'Open':
        return 'warning';
      case 'InProgress':
        return 'info';
      case 'Resolved':
        return 'success';
      case 'Dismissed':
        return 'neutral';
    }
  }

  protected formatCurrency(amount: number): string {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(
      amount || 0
    );
  }
}
