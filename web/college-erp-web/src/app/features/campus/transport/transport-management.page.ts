import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { CampusApiService } from '@core/campus/campus-api.service';
import {
  GpsVehicleTelemetryDto,
  MaintenanceStatus,
  TransportAssignmentStatus,
  TransportDriverDto,
  TransportReportDto,
  TransportRouteDto,
  TransportStudentAssignmentDto,
  TransportTripScheduleDto,
  TransportVehicleDto,
  TransportVehicleMaintenanceDto,
  TripDirection,
  VehicleStatus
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
  selector: 'app-transport-management-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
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
        eyebrow="Campus Operations • Transport"
        title="Fleet, Routes, Student Passes & Live GPS"
        subtitle="Manage drivers, buses, multi-stop routes, student transport passes synced with dues, maintenance work orders, trip schedules, and GPS gateway telemetry."
      >
        <div class="flex flex-wrap items-center gap-2">
          @if (canReadStaff()) {
            <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportExcel()" />
          }
          @if (canManage()) {
            <p-button label="GPS Ping" icon="pi pi-map-marker" severity="secondary" [outlined]="true" size="small" (onClick)="openGpsDialog()" />
            <p-button label="Assign Pass" icon="pi pi-id-card" size="small" (onClick)="openAssignPassDialog()" />
          }
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && !report() && assignments().length === 0) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        @if (report(); as rep) {
          <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <app-metric-card
              label="Active Fleet / Total"
              [value]="rep.activeVehicles + ' / ' + rep.totalVehicles"
              [hint]="rep.totalDrivers + ' licensed drivers'"
              icon="pi pi-car"
            />
            <app-metric-card
              label="Routes &amp; Trips"
              [value]="rep.totalRoutes + ' / ' + rep.scheduledTripsCount"
              [hint]="rep.openMaintenanceCount + ' open maintenance orders'"
              icon="pi pi-directions"
            />
            <app-metric-card
              label="Active Student Passes"
              [value]="'' + rep.activeStudentPasses"
              hint="Assigned to pickup stops"
              icon="pi pi-users"
            />
            <app-metric-card
              label="Monthly Transport Billing"
              [value]="formatCurrency(rep.monthlyTransportFeeTotal)"
              hint="Active route subscriptions"
              icon="pi pi-wallet"
            />
          </div>

          @if (routeLoadBars().length > 0) {
            <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
              <h2 class="text-sm font-semibold m-0">Route Student Load</h2>
              <app-bar-chart [data]="routeLoadBars()" ariaLabel="Transport route student load" />
            </section>
          }
        }

        <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs">
          <p-tabs value="0">
            <p-tablist>
              @if (canReadStaff()) {
                <p-tab value="0">Fleet, Drivers &amp; GPS</p-tab>
                <p-tab value="1">Routes &amp; Stops ({{ routes().length }})</p-tab>
              }
              <p-tab [value]="canReadStaff() ? '2' : '0'">Student Passes ({{ assignments().length }})</p-tab>
              @if (canReadStaff()) {
                <p-tab value="3">Trips &amp; Maintenance</p-tab>
              }
            </p-tablist>

            <p-tabpanels>
              @if (canReadStaff()) {
                <p-tabpanel value="0">
                  <div class="space-y-6 pt-4">
                    <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
                      <div class="space-y-3">
                        <div class="flex items-center justify-between">
                          <h3 class="text-sm font-semibold m-0">Drivers ({{ drivers().length }})</h3>
                          @if (canManage()) {
                            <p-button label="Add Driver" icon="pi pi-plus" size="small" (onClick)="openDriverDialog()" />
                          }
                        </div>
                        @if (drivers().length === 0) {
                          <app-empty-state title="No drivers" description="Register licensed drivers to assign vehicles and trip schedules." />
                        } @else {
                          <div class="space-y-2">
                            @for (d of drivers(); track d.id) {
                              <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex items-center justify-between">
                                <div>
                                  <div class="font-medium text-sm">{{ d.fullName }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ d.employeeCode }})</span></div>
                                  <div class="text-xs text-[var(--text-muted)]">{{ d.phoneNumber }} &bull; License {{ d.licenseNumber }} (exp {{ d.licenseExpiryDate }})</div>
                                </div>
                                <app-status-badge [label]="d.isActive ? 'Active' : 'Inactive'" [tone]="d.isActive ? 'success' : 'neutral'" />
                              </div>
                            }
                          </div>
                        }
                      </div>

                      <div class="space-y-3">
                        <div class="flex items-center justify-between">
                          <h3 class="text-sm font-semibold m-0">Vehicles ({{ vehicles().length }})</h3>
                          @if (canManage()) {
                            <p-button label="Add Vehicle" icon="pi pi-plus" size="small" (onClick)="openVehicleDialog()" />
                          }
                        </div>
                        @if (vehicles().length === 0) {
                          <app-empty-state title="No vehicles" description="Register campus buses and GPS tracker device IDs." />
                        } @else {
                          <div class="space-y-2">
                            @for (v of vehicles(); track v.id) {
                              <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-2">
                                <div>
                                  <div class="font-medium text-sm">{{ v.vehicleCode }} &bull; {{ v.modelName }}</div>
                                  <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ v.registrationNumber }} &bull; Seats {{ v.seatingCapacity }} @if (v.gpsDeviceId) { &bull; GPS {{ v.gpsDeviceId }} }</div>
                                </div>
                                <app-status-badge [label]="v.status" [tone]="vehicleTone(v.status)" />
                              </div>
                            }
                          </div>
                        }
                      </div>
                    </div>

                    <div class="space-y-3">
                      <div class="flex items-center justify-between">
                        <h3 class="text-sm font-semibold m-0">Live GPS Fleet Feed</h3>
                        <div class="flex gap-2">
                          <p-button label="Refresh Telemetry" icon="pi pi-refresh" severity="secondary" [outlined]="true" size="small" (onClick)="loadTelemetry()" />
                          @if (canManage()) {
                            <p-button label="Simulate GPS Ping" icon="pi pi-map-marker" size="small" (onClick)="openGpsDialog()" />
                          }
                        </div>
                      </div>
                      @if (fleetTelemetry().length === 0) {
                        <app-empty-state title="No active GPS feeds" description="Vehicles report live coordinates, speed, and timestamps here." />
                      } @else {
                        <div class="overflow-x-auto">
                          <table class="w-full text-sm text-left border-collapse">
                            <thead>
                              <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                                <th class="py-2 pr-4">Vehicle</th>
                                <th class="py-2 pr-4">Device / Gateway</th>
                                <th class="py-2 pr-4">Coordinates</th>
                                <th class="py-2 pr-4 text-right">Speed</th>
                                <th class="py-2">Last Ping</th>
                              </tr>
                            </thead>
                            <tbody class="divide-y divide-[var(--border-subtle)]">
                              @for (t of fleetTelemetry(); track t.vehicleId) {
                                <tr>
                                  <td class="py-2.5 pr-4 font-medium">{{ t.vehicleCode }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ t.registrationNumber }})</span></td>
                                  <td class="py-2.5 pr-4 text-xs font-mono-code">{{ t.gpsDeviceId || 'Unpaired' }} &bull; {{ t.gatewayProvider }}</td>
                                  <td class="py-2.5 pr-4 font-mono-code text-xs">
                                    @if (t.latitude !== null && t.longitude !== null && t.latitude !== undefined) {
                                      {{ t.latitude }}, {{ t.longitude }}
                                    } @else {
                                      Awaiting ping
                                    }
                                  </td>
                                  <td class="py-2.5 pr-4 text-right font-mono-code">{{ t.speedKmh ?? 0 }} km/h</td>
                                  <td class="py-2.5 text-xs text-[var(--text-muted)]">{{ t.lastPingAtUtc ? (t.lastPingAtUtc | date:'short') : 'Never' }}</td>
                                </tr>
                              }
                            </tbody>
                          </table>
                        </div>
                      }
                    </div>
                  </div>
                </p-tabpanel>

                <p-tabpanel value="1">
                  <div class="space-y-4 pt-4">
                    <div class="flex justify-end">
                      @if (canManage()) {
                        <p-button label="Create Route" icon="pi pi-plus" size="small" (onClick)="openRouteDialog()" />
                      }
                    </div>
                    @if (routes().length === 0) {
                      <app-empty-state title="No transport routes configured" description="Create campus transport routes and ordered stops with pickup/drop timings." />
                    } @else {
                      <div class="space-y-4">
                        @for (r of routes(); track r.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-4 space-y-3">
                            <div class="flex flex-wrap items-center justify-between gap-2">
                              <div>
                                <div class="font-semibold">{{ r.name }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ r.code }})</span></div>
                                <div class="text-xs text-[var(--text-muted)]">{{ r.startPoint }} &rarr; {{ r.endPoint }} &bull; Monthly {{ formatCurrency(r.monthlyFeeAmount) }} &bull; {{ r.assignedStudentsCount }} students</div>
                              </div>
                              @if (canManage()) {
                                <p-button label="Add Stop" icon="pi pi-plus" size="small" severity="secondary" [outlined]="true" (onClick)="openStopDialog(r)" />
                              }
                            </div>
                            @if (r.stops.length > 0) {
                              <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-2">
                                @for (st of r.stops; track st.id) {
                                  <div class="rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-muted)]/30 p-2.5 text-xs">
                                    <div class="font-medium">#{{ st.stopOrder }} {{ st.stopName }}</div>
                                    <div class="text-[var(--text-muted)] font-mono-code">Pickup {{ st.morningPickupTime }} &bull; Drop {{ st.eveningDropTime }}</div>
                                  </div>
                                }
                              </div>
                            }
                          </div>
                        }
                      </div>
                    }
                  </div>
                </p-tabpanel>
              }

              <p-tabpanel [value]="canReadStaff() ? '2' : '0'">
                <div class="space-y-4 pt-4">
                  @if (assignments().length === 0) {
                    <app-empty-state title="No student transport passes" description="Assign a student to a route stop to issue a pass and sync monthly fees." />
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm text-left border-collapse">
                        <thead>
                          <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                            <th class="py-2 pr-4">Pass #</th>
                            <th class="py-2 pr-4">Student</th>
                            <th class="py-2 pr-4">Route &amp; Stop</th>
                            <th class="py-2 pr-4">Active Dates</th>
                            <th class="py-2 pr-4 text-right">Fee</th>
                            <th class="py-2 pr-4">Status</th>
                            <th class="py-2 text-right">Actions</th>
                          </tr>
                        </thead>
                        <tbody class="divide-y divide-[var(--border-subtle)]">
                          @for (a of assignments(); track a.id) {
                            <tr>
                              <td class="py-3 pr-4 font-mono-code text-xs">{{ a.passNumber }}</td>
                              <td class="py-3 pr-4">
                                <div class="font-medium">{{ a.studentName }}</div>
                                <div class="text-xs font-mono-code text-[var(--text-muted)]">{{ a.studentIdNumber }}</div>
                              </td>
                              <td class="py-3 pr-4 text-xs">{{ a.routeName }} &bull; {{ a.stopName }}</td>
                              <td class="py-3 pr-4 text-xs">{{ a.startDate }} @if (a.endDate) { &ndash; {{ a.endDate }} }</td>
                              <td class="py-3 pr-4 text-right font-mono-code">{{ formatCurrency(a.monthlyFeeAmount) }}</td>
                              <td class="py-3 pr-4">
                                <app-status-badge [label]="a.status" [tone]="assignmentTone(a.status)" />
                              </td>
                              <td class="py-3 text-right">
                                @if (canManage() && a.status === 'Active') {
                                  <p-button label="End Pass" size="small" severity="danger" [text]="true" [loading]="submitting()" (onClick)="endAssignment(a)" />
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
                <p-tabpanel value="3">
                  <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                    <div class="space-y-3">
                      <div class="flex items-center justify-between">
                        <h3 class="text-sm font-semibold m-0">Trip Schedules</h3>
                        @if (canManage()) {
                          <p-button label="Schedule Trip" icon="pi pi-plus" size="small" (onClick)="openTripDialog()" />
                        }
                      </div>
                      @if (trips().length === 0) {
                        <app-empty-state title="No trip schedules" description="Schedule daily inbound or outbound bus trips." />
                      } @else {
                        <div class="space-y-2">
                          @for (tr of trips(); track tr.id) {
                            <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-2">
                              <div>
                                <div class="font-medium text-sm">{{ tr.tripCode }} &bull; {{ tr.routeName }}</div>
                                <div class="text-xs text-[var(--text-muted)] font-mono-code">{{ tr.vehicleCode }} &bull; {{ tr.departureTime }} &ndash; {{ tr.arrivalTime }} &bull; {{ tr.daysOfWeekCsv }}</div>
                              </div>
                              <app-status-badge [label]="tr.direction" tone="info" />
                            </div>
                          }
                        </div>
                      }
                    </div>

                    <div class="space-y-3">
                      <div class="flex items-center justify-between">
                        <h3 class="text-sm font-semibold m-0">Vehicle Maintenance</h3>
                        @if (canManage()) {
                          <p-button label="Log Maintenance" icon="pi pi-wrench" size="small" (onClick)="openMaintenanceDialog()" />
                        }
                      </div>
                      @if (maintenances().length === 0) {
                        <app-empty-state title="No maintenance orders" description="Track scheduled vehicle servicing, inspections, and costs." />
                      } @else {
                        <div class="space-y-2">
                          @for (m of maintenances(); track m.id) {
                            <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-2">
                              <div>
                                <div class="font-medium text-sm">{{ m.registrationNumber }} &bull; {{ m.maintenanceType }}</div>
                                <div class="text-xs text-[var(--text-muted)]">{{ m.scheduledDate }} &bull; {{ formatCurrency(m.costAmount) }}</div>
                              </div>
                              <div class="flex items-center gap-2">
                                <app-status-badge [label]="m.status" [tone]="maintenanceTone(m.status)" />
                                @if (canManage() && (m.status === 'Scheduled' || m.status === 'InProgress')) {
                                  <p-button label="Complete" size="small" severity="secondary" [outlined]="true" [loading]="submitting()" (onClick)="completeMaintenance(m)" />
                                }
                              </div>
                            </div>
                          }
                        </div>
                      }
                    </div>
                  </div>
                </p-tabpanel>
              }
            </p-tabpanels>
          </p-tabs>
        </section>
      }
    </div>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Register Transport Driver" [(visible)]="showDriverDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="tdCode" class="block text-xs font-medium mb-1">Employee Code *</label>
            <input id="tdCode" pInputText class="w-full" [(ngModel)]="driverForm.employeeCode" />
          </div>
          <div>
            <label for="tdPhone" class="block text-xs font-medium mb-1">Phone *</label>
            <input id="tdPhone" pInputText class="w-full" [(ngModel)]="driverForm.phoneNumber" />
          </div>
        </div>
        <div>
          <label for="tdName" class="block text-xs font-medium mb-1">Full Name *</label>
          <input id="tdName" pInputText class="w-full" [(ngModel)]="driverForm.fullName" />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="tdLicense" class="block text-xs font-medium mb-1">License # *</label>
            <input id="tdLicense" pInputText class="w-full" [(ngModel)]="driverForm.licenseNumber" />
          </div>
          <div>
            <label for="tdExpiry" class="block text-xs font-medium mb-1">License Expiry *</label>
            <input id="tdExpiry" pInputText type="date" class="w-full" [(ngModel)]="driverForm.licenseExpiryDate" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showDriverDialog.set(false)" />
          <p-button label="Save Driver" icon="pi pi-check" [loading]="submitting()" (onClick)="submitDriver()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Register Campus Vehicle" [(visible)]="showVehicleDialog" [modal]="true" [style]="{ width: '30rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="tvReg" class="block text-xs font-medium mb-1">Registration # *</label>
            <input id="tvReg" pInputText class="w-full" [(ngModel)]="vehicleForm.registrationNumber" />
          </div>
          <div>
            <label for="tvCode" class="block text-xs font-medium mb-1">Vehicle Code *</label>
            <input id="tvCode" pInputText class="w-full" [(ngModel)]="vehicleForm.vehicleCode" placeholder="BUS-01" />
          </div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="tvModel" class="block text-xs font-medium mb-1">Model Name *</label>
            <input id="tvModel" pInputText class="w-full" [(ngModel)]="vehicleForm.modelName" />
          </div>
          <div>
            <label for="tvSeats" class="block text-xs font-medium mb-1">Seating Capacity</label>
            <input id="tvSeats" pInputText type="number" class="w-full" [(ngModel)]="vehicleForm.seatingCapacity" />
          </div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="tvDriver" class="block text-xs font-medium mb-1">Primary Driver</label>
            <p-select inputId="tvDriver" class="w-full" [options]="driverOptions()" optionLabel="label" optionValue="value" [(ngModel)]="vehicleForm.primaryDriverId" placeholder="Optional" />
          </div>
          <div>
            <label for="tvGps" class="block text-xs font-medium mb-1">GPS Device ID</label>
            <input id="tvGps" pInputText class="w-full font-mono-code" [(ngModel)]="vehicleForm.gpsDeviceId" placeholder="GPS-DEV-001" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showVehicleDialog.set(false)" />
          <p-button label="Save Vehicle" icon="pi pi-check" [loading]="submitting()" (onClick)="submitVehicle()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Create Transport Route" [(visible)]="showRouteDialog" [modal]="true" [style]="{ width: '30rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="trCode" class="block text-xs font-medium mb-1">Route Code *</label>
            <input id="trCode" pInputText class="w-full" [(ngModel)]="routeForm.code" placeholder="RT-N1" />
          </div>
          <div>
            <label for="trFee" class="block text-xs font-medium mb-1">Monthly Fee</label>
            <input id="trFee" pInputText type="number" class="w-full" [(ngModel)]="routeForm.monthlyFeeAmount" />
          </div>
        </div>
        <div>
          <label for="trName" class="block text-xs font-medium mb-1">Route Name *</label>
          <input id="trName" pInputText class="w-full" [(ngModel)]="routeForm.name" />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="trStart" class="block text-xs font-medium mb-1">Start Point *</label>
            <input id="trStart" pInputText class="w-full" [(ngModel)]="routeForm.startPoint" />
          </div>
          <div>
            <label for="trEnd" class="block text-xs font-medium mb-1">End Point *</label>
            <input id="trEnd" pInputText class="w-full" [(ngModel)]="routeForm.endPoint" />
          </div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="trVehicle" class="block text-xs font-medium mb-1">Vehicle</label>
            <p-select inputId="trVehicle" class="w-full" [options]="vehicleOptions()" optionLabel="label" optionValue="value" [(ngModel)]="routeForm.vehicleId" placeholder="Optional" />
          </div>
          <div>
            <label for="trDriver" class="block text-xs font-medium mb-1">Driver</label>
            <p-select inputId="trDriver" class="w-full" [options]="driverOptions()" optionLabel="label" optionValue="value" [(ngModel)]="routeForm.driverId" placeholder="Optional" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showRouteDialog.set(false)" />
          <p-button label="Create Route" icon="pi pi-check" [loading]="submitting()" (onClick)="submitRoute()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Add Route Stop" [(visible)]="showStopDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-3 gap-3">
          <div class="col-span-2">
            <label for="stName" class="block text-xs font-medium mb-1">Stop Name *</label>
            <input id="stName" pInputText class="w-full" [(ngModel)]="stopForm.stopName" />
          </div>
          <div>
            <label for="stOrder" class="block text-xs font-medium mb-1">Order</label>
            <input id="stOrder" pInputText type="number" class="w-full" [(ngModel)]="stopForm.stopOrder" />
          </div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="stPickup" class="block text-xs font-medium mb-1">Morning Pickup</label>
            <input id="stPickup" pInputText type="time" class="w-full" [(ngModel)]="stopForm.morningPickupTime" />
          </div>
          <div>
            <label for="stDrop" class="block text-xs font-medium mb-1">Evening Drop</label>
            <input id="stDrop" pInputText type="time" class="w-full" [(ngModel)]="stopForm.eveningDropTime" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showStopDialog.set(false)" />
          <p-button label="Add Stop" icon="pi pi-check" [loading]="submitting()" (onClick)="submitStop()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Assign Student Transport Pass" [(visible)]="showAssignPassDialog" [modal]="true" [style]="{ width: '30rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="tpStudent" class="block text-xs font-medium mb-1">Student *</label>
          <p-select inputId="tpStudent" class="w-full" [options]="studentOptions()" optionLabel="label" optionValue="value" [(ngModel)]="passForm.studentId" [filter]="true" />
        </div>
        <div>
          <label for="tpRoute" class="block text-xs font-medium mb-1">Route *</label>
          <p-select inputId="tpRoute" class="w-full" [options]="routeOptions()" optionLabel="label" optionValue="value" [(ngModel)]="passForm.transportRouteId" (ngModelChange)="passForm.transportStopId = ''" />
        </div>
        <div>
          <label for="tpStop" class="block text-xs font-medium mb-1">Pickup Stop *</label>
          <p-select inputId="tpStop" class="w-full" [options]="stopOptionsForSelectedRoute()" optionLabel="label" optionValue="value" [(ngModel)]="passForm.transportStopId" />
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showAssignPassDialog.set(false)" />
          <p-button label="Issue Pass" icon="pi pi-check" [loading]="submitting()" (onClick)="submitAssignPass()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Schedule Vehicle Trip" [(visible)]="showTripDialog" [modal]="true" [style]="{ width: '30rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="tripCode" class="block text-xs font-medium mb-1">Trip Code *</label>
            <input id="tripCode" pInputText class="w-full" [(ngModel)]="tripForm.tripCode" placeholder="AM-IN-01" />
          </div>
          <div>
            <label for="tripDir" class="block text-xs font-medium mb-1">Direction</label>
            <p-select inputId="tripDir" class="w-full" [options]="tripDirections" optionLabel="label" optionValue="value" [(ngModel)]="tripForm.direction" />
          </div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="tripRoute" class="block text-xs font-medium mb-1">Route *</label>
            <p-select inputId="tripRoute" class="w-full" [options]="routeOptions()" optionLabel="label" optionValue="value" [(ngModel)]="tripForm.transportRouteId" />
          </div>
          <div>
            <label for="tripVehicle" class="block text-xs font-medium mb-1">Vehicle *</label>
            <p-select inputId="tripVehicle" class="w-full" [options]="vehicleOptions()" optionLabel="label" optionValue="value" [(ngModel)]="tripForm.transportVehicleId" />
          </div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="tripDep" class="block text-xs font-medium mb-1">Departure</label>
            <input id="tripDep" pInputText type="time" class="w-full" [(ngModel)]="tripForm.departureTime" />
          </div>
          <div>
            <label for="tripArr" class="block text-xs font-medium mb-1">Arrival</label>
            <input id="tripArr" pInputText type="time" class="w-full" [(ngModel)]="tripForm.arrivalTime" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showTripDialog.set(false)" />
          <p-button label="Save Trip" icon="pi pi-check" [loading]="submitting()" (onClick)="submitTrip()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Schedule Vehicle Maintenance" [(visible)]="showMaintenanceDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="mntVehicle" class="block text-xs font-medium mb-1">Vehicle *</label>
          <p-select inputId="mntVehicle" class="w-full" [options]="vehicleOptions()" optionLabel="label" optionValue="value" [(ngModel)]="maintenanceForm.transportVehicleId" />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label for="mntType" class="block text-xs font-medium mb-1">Maintenance Type *</label>
            <input id="mntType" pInputText class="w-full" [(ngModel)]="maintenanceForm.maintenanceType" placeholder="Brake & Oil Service" />
          </div>
          <div>
            <label for="mntCost" class="block text-xs font-medium mb-1">Estimated Cost</label>
            <input id="mntCost" pInputText type="number" class="w-full" [(ngModel)]="maintenanceForm.costAmount" />
          </div>
        </div>
        <div>
          <label for="mntDate" class="block text-xs font-medium mb-1">Scheduled Date</label>
          <input id="mntDate" pInputText type="date" class="w-full" [(ngModel)]="maintenanceForm.scheduledDate" />
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showMaintenanceDialog.set(false)" />
          <p-button label="Create Work Order" icon="pi pi-check" [loading]="submitting()" (onClick)="submitMaintenance()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Push GPS Telemetry Ping" [(visible)]="showGpsDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div>
          <label for="gpsVehicle" class="block text-xs font-medium mb-1">Vehicle *</label>
          <p-select inputId="gpsVehicle" class="w-full" [options]="vehicleOptions()" optionLabel="label" optionValue="value" [(ngModel)]="gpsForm.transportVehicleId" />
        </div>
        <div class="grid grid-cols-3 gap-3">
          <div>
            <label for="gpsLat" class="block text-xs font-medium mb-1">Latitude</label>
            <input id="gpsLat" pInputText type="number" step="0.0001" class="w-full font-mono-code" [(ngModel)]="gpsForm.latitude" />
          </div>
          <div>
            <label for="gpsLng" class="block text-xs font-medium mb-1">Longitude</label>
            <input id="gpsLng" pInputText type="number" step="0.0001" class="w-full font-mono-code" [(ngModel)]="gpsForm.longitude" />
          </div>
          <div>
            <label for="gpsSpeed" class="block text-xs font-medium mb-1">Speed km/h</label>
            <input id="gpsSpeed" pInputText type="number" class="w-full font-mono-code" [(ngModel)]="gpsForm.speedKmh" />
          </div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showGpsDialog.set(false)" />
          <p-button label="Ingest Telemetry" icon="pi pi-send" [loading]="submitting()" (onClick)="submitGpsPing()" />
        </div>
      </div>
    </p-dialog>
  `
})
export class TransportManagementPage implements OnInit {
  private readonly api = inject(CampusApiService);
  private readonly studentsApi = inject(StudentsApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotificationService);

  protected readonly drivers = signal<TransportDriverDto[]>([]);
  protected readonly vehicles = signal<TransportVehicleDto[]>([]);
  protected readonly routes = signal<TransportRouteDto[]>([]);
  protected readonly assignments = signal<TransportStudentAssignmentDto[]>([]);
  protected readonly trips = signal<TransportTripScheduleDto[]>([]);
  protected readonly maintenances = signal<TransportVehicleMaintenanceDto[]>([]);
  protected readonly fleetTelemetry = signal<GpsVehicleTelemetryDto[]>([]);
  protected readonly report = signal<TransportReportDto | null>(null);
  protected readonly students = signal<StudentListItem[]>([]);

  protected readonly loading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly showDriverDialog = signal(false);
  protected readonly showVehicleDialog = signal(false);
  protected readonly showRouteDialog = signal(false);
  protected readonly showStopDialog = signal(false);
  protected readonly showAssignPassDialog = signal(false);
  protected readonly showTripDialog = signal(false);
  protected readonly showMaintenanceDialog = signal(false);
  protected readonly showGpsDialog = signal(false);

  protected selectedRouteForStop: TransportRouteDto | null = null;

  protected readonly tripDirections: { label: string; value: TripDirection }[] = [
    { label: 'Inbound To Campus', value: 'InboundToCampus' },
    { label: 'Outbound From Campus', value: 'OutboundFromCampus' }
  ];

  protected driverForm = { employeeCode: '', fullName: '', phoneNumber: '', licenseNumber: '', licenseExpiryDate: '' };
  protected vehicleForm = {
    registrationNumber: '',
    vehicleCode: '',
    modelName: '',
    seatingCapacity: 40,
    primaryDriverId: '',
    gpsDeviceId: ''
  };
  protected routeForm = { code: '', name: '', vehicleId: '', driverId: '', startPoint: '', endPoint: 'Main Campus', monthlyFeeAmount: 2200 };
  protected stopForm = { stopName: '', stopOrder: 1, morningPickupTime: '07:30', eveningDropTime: '17:15' };
  protected passForm = { studentId: '', transportRouteId: '', transportStopId: '' };
  protected tripForm = { tripCode: '', direction: 'InboundToCampus' as TripDirection, transportRouteId: '', transportVehicleId: '', departureTime: '07:15', arrivalTime: '08:30' };
  protected maintenanceForm = { transportVehicleId: '', maintenanceType: '', costAmount: 4500, scheduledDate: '' };
  protected gpsForm = { transportVehicleId: '', latitude: 12.9716, longitude: 77.5946, speedKmh: 38 };

  protected readonly canReadStaff = () => this.auth.hasPermission('campus.transport.read');
  protected readonly canManage = () => this.auth.hasPermission('campus.transport.manage');

  protected readonly studentOptions = computed(() =>
    this.students().map((s) => ({ label: `${s.fullName} (${s.studentIdNumber})`, value: s.id }))
  );
  protected readonly driverOptions = computed(() =>
    this.drivers().map((d) => ({ label: `${d.fullName} (${d.employeeCode})`, value: d.id }))
  );
  protected readonly vehicleOptions = computed(() =>
    this.vehicles().map((v) => ({ label: `${v.vehicleCode} (${v.registrationNumber})`, value: v.id }))
  );
  protected readonly routeOptions = computed(() =>
    this.routes().map((r) => ({ label: `${r.name} (${r.code})`, value: r.id }))
  );
  protected readonly stopOptionsForSelectedRoute = computed(() => {
    const route = this.routes().find((r) => r.id === this.passForm.transportRouteId);
    return (route?.stops ?? []).map((st) => ({ label: `#${st.stopOrder} ${st.stopName} (${st.morningPickupTime})`, value: st.id }));
  });

  protected readonly routeLoadBars = computed<BarDatum[]>(() =>
    (this.report()?.routes ?? []).map((r) => ({
      label: r.name,
      value: r.assignedStudentsCount,
      subLabel: `${r.stops.length} stops`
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
      const assignPromise = firstValueFrom(this.api.getTransportAssignments(collegeId));
      if (this.canReadStaff()) {
        const [drivers, vehicles, routes, assignments, trips, maintenances, telemetry, report, studentPage] = await Promise.all([
          firstValueFrom(this.api.getTransportDrivers(collegeId)),
          firstValueFrom(this.api.getTransportVehicles(collegeId)),
          firstValueFrom(this.api.getTransportRoutes(collegeId)),
          assignPromise,
          firstValueFrom(this.api.getTransportTrips(collegeId)),
          firstValueFrom(this.api.getVehicleMaintenances(collegeId)),
          firstValueFrom(this.api.getLiveFleetTelemetry(collegeId)),
          firstValueFrom(this.api.getTransportReport(collegeId)),
          firstValueFrom(this.studentsApi.getStudents({ collegeId, pageNumber: 1, pageSize: 50 })).catch(() => ({
            items: [] as StudentListItem[]
          }))
        ]);
        this.drivers.set(drivers);
        this.vehicles.set(vehicles);
        this.routes.set(routes);
        this.assignments.set(assignments);
        this.trips.set(trips);
        this.maintenances.set(maintenances);
        this.fleetTelemetry.set(telemetry);
        this.report.set(report);
        this.students.set(studentPage.items);
      } else {
        this.assignments.set(await assignPromise);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async loadTelemetry(): Promise<void> {
    try {
      const telemetry = await firstValueFrom(this.api.getLiveFleetTelemetry(this.context.selectedCollegeId()));
      this.fleetTelemetry.set(telemetry);
      this.notify.success('Telemetry refreshed');
    } catch (err) {
      this.notify.error('Telemetry refresh failed', parseApiError(err).detail);
    }
  }

  openDriverDialog(): void {
    this.driverForm = { employeeCode: '', fullName: '', phoneNumber: '', licenseNumber: '', licenseExpiryDate: '2028-12-31' };
    this.showDriverDialog.set(true);
  }

  async submitDriver(): Promise<void> {
    if (!this.driverForm.employeeCode.trim() || !this.driverForm.fullName.trim() || !this.driverForm.licenseNumber.trim()) {
      this.notify.warn('Missing details', 'Employee code, name, and license number are required.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createTransportDriver({
          collegeId: this.context.selectedCollegeId(),
          employeeCode: this.driverForm.employeeCode.trim(),
          fullName: this.driverForm.fullName.trim(),
          phoneNumber: this.driverForm.phoneNumber.trim(),
          licenseNumber: this.driverForm.licenseNumber.trim(),
          licenseExpiryDate: this.driverForm.licenseExpiryDate
        })
      );
      this.showDriverDialog.set(false);
      this.notify.success('Driver registered');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not save driver', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openVehicleDialog(): void {
    this.vehicleForm = { registrationNumber: '', vehicleCode: '', modelName: '', seatingCapacity: 40, primaryDriverId: '', gpsDeviceId: '' };
    this.showVehicleDialog.set(true);
  }

  async submitVehicle(): Promise<void> {
    if (!this.vehicleForm.registrationNumber.trim() || !this.vehicleForm.vehicleCode.trim() || !this.vehicleForm.modelName.trim()) {
      this.notify.warn('Missing details', 'Registration, vehicle code, and model are required.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createTransportVehicle({
          collegeId: this.context.selectedCollegeId(),
          registrationNumber: this.vehicleForm.registrationNumber.trim(),
          vehicleCode: this.vehicleForm.vehicleCode.trim(),
          modelName: this.vehicleForm.modelName.trim(),
          seatingCapacity: Number(this.vehicleForm.seatingCapacity),
          primaryDriverId: this.vehicleForm.primaryDriverId || null,
          gpsDeviceId: this.vehicleForm.gpsDeviceId.trim() || null
        })
      );
      this.showVehicleDialog.set(false);
      this.notify.success('Vehicle registered');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not save vehicle', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openRouteDialog(): void {
    this.routeForm = { code: '', name: '', vehicleId: '', driverId: '', startPoint: '', endPoint: 'Main Campus', monthlyFeeAmount: 2200 };
    this.showRouteDialog.set(true);
  }

  async submitRoute(): Promise<void> {
    if (!this.routeForm.code.trim() || !this.routeForm.name.trim() || !this.routeForm.startPoint.trim()) {
      this.notify.warn('Missing details', 'Code, name, and start point are required.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createTransportRoute({
          collegeId: this.context.selectedCollegeId(),
          code: this.routeForm.code.trim(),
          name: this.routeForm.name.trim(),
          vehicleId: this.routeForm.vehicleId || null,
          driverId: this.routeForm.driverId || null,
          startPoint: this.routeForm.startPoint.trim(),
          endPoint: this.routeForm.endPoint.trim() || 'Main Campus',
          monthlyFeeAmount: Number(this.routeForm.monthlyFeeAmount)
        })
      );
      this.showRouteDialog.set(false);
      this.notify.success('Route created');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not create route', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openStopDialog(route: TransportRouteDto): void {
    this.selectedRouteForStop = route;
    this.stopForm = { stopName: '', stopOrder: route.stops.length + 1, morningPickupTime: '07:30', eveningDropTime: '17:15' };
    this.showStopDialog.set(true);
  }

  async submitStop(): Promise<void> {
    if (!this.selectedRouteForStop || !this.stopForm.stopName.trim()) {
      this.notify.warn('Missing stop name', 'Stop name is required.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.addTransportStop(this.selectedRouteForStop.id, {
          collegeId: this.context.selectedCollegeId(),
          stopName: this.stopForm.stopName.trim(),
          stopOrder: Number(this.stopForm.stopOrder),
          morningPickupTime: this.toTimeOnlyString(this.stopForm.morningPickupTime),
          eveningDropTime: this.toTimeOnlyString(this.stopForm.eveningDropTime),
          routeDistanceKm: null,
          overrideMonthlyFee: null
        })
      );
      this.showStopDialog.set(false);
      this.notify.success('Stop added to route');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not add stop', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openAssignPassDialog(): void {
    this.passForm = { studentId: '', transportRouteId: this.routes()[0]?.id ?? '', transportStopId: '' };
    this.showAssignPassDialog.set(true);
  }

  async submitAssignPass(): Promise<void> {
    if (!this.passForm.studentId || !this.passForm.transportRouteId || !this.passForm.transportStopId) {
      this.notify.warn('Missing selection', 'Select student, route, and stop.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.assignStudentTransport({
          collegeId: this.context.selectedCollegeId(),
          studentId: this.passForm.studentId,
          transportRouteId: this.passForm.transportRouteId,
          transportStopId: this.passForm.transportStopId,
          startDate: null
        })
      );
      this.showAssignPassDialog.set(false);
      this.notify.success('Transport pass assigned');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Assignment failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async endAssignment(a: TransportStudentAssignmentDto): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(this.api.endTransportAssignment(a.id, this.context.selectedCollegeId()));
      this.notify.success('Transport pass ended');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not end pass', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openTripDialog(): void {
    this.tripForm = {
      tripCode: '',
      direction: 'InboundToCampus',
      transportRouteId: this.routes()[0]?.id ?? '',
      transportVehicleId: this.vehicles()[0]?.id ?? '',
      departureTime: '07:15',
      arrivalTime: '08:30'
    };
    this.showTripDialog.set(true);
  }

  async submitTrip(): Promise<void> {
    if (!this.tripForm.tripCode.trim() || !this.tripForm.transportRouteId || !this.tripForm.transportVehicleId) {
      this.notify.warn('Missing details', 'Trip code, route, and vehicle are required.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createTransportTrip({
          collegeId: this.context.selectedCollegeId(),
          transportRouteId: this.tripForm.transportRouteId,
          transportVehicleId: this.tripForm.transportVehicleId,
          transportDriverId: null,
          tripCode: this.tripForm.tripCode.trim(),
          direction: this.tripForm.direction,
          departureTime: this.toTimeOnlyString(this.tripForm.departureTime),
          arrivalTime: this.toTimeOnlyString(this.tripForm.arrivalTime),
          daysOfWeekCsv: 'Mon,Tue,Wed,Thu,Fri,Sat'
        })
      );
      this.showTripDialog.set(false);
      this.notify.success('Trip scheduled');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not schedule trip', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openMaintenanceDialog(): void {
    this.maintenanceForm = {
      transportVehicleId: this.vehicles()[0]?.id ?? '',
      maintenanceType: '',
      costAmount: 4500,
      scheduledDate: new Date().toISOString().slice(0, 10)
    };
    this.showMaintenanceDialog.set(true);
  }

  async submitMaintenance(): Promise<void> {
    if (!this.maintenanceForm.transportVehicleId || !this.maintenanceForm.maintenanceType.trim()) {
      this.notify.warn('Missing details', 'Vehicle and maintenance type are required.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createVehicleMaintenance({
          collegeId: this.context.selectedCollegeId(),
          transportVehicleId: this.maintenanceForm.transportVehicleId,
          maintenanceType: this.maintenanceForm.maintenanceType.trim(),
          serviceVendor: null,
          scheduledDate: this.maintenanceForm.scheduledDate,
          costAmount: Number(this.maintenanceForm.costAmount),
          notes: null
        })
      );
      this.showMaintenanceDialog.set(false);
      this.notify.success('Maintenance scheduled');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not schedule maintenance', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async completeMaintenance(m: TransportVehicleMaintenanceDto): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.updateMaintenanceStatus(m.id, {
          collegeId: this.context.selectedCollegeId(),
          status: 'Completed',
          completedDate: new Date().toISOString().slice(0, 10),
          finalCost: m.costAmount,
          notes: 'Completed via Transport Console'
        })
      );
      this.notify.success('Maintenance marked completed');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Update failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openGpsDialog(): void {
    this.gpsForm = { transportVehicleId: this.vehicles()[0]?.id ?? '', latitude: 12.9716, longitude: 77.5946, speedKmh: 38 };
    this.showGpsDialog.set(true);
  }

  async submitGpsPing(): Promise<void> {
    if (!this.gpsForm.transportVehicleId) {
      this.notify.warn('Select vehicle', 'Choose a vehicle for GPS telemetry ingestion.');
      return;
    }
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.pushGpsTelemetry({
          collegeId: this.context.selectedCollegeId(),
          transportVehicleId: this.gpsForm.transportVehicleId,
          latitude: Number(this.gpsForm.latitude),
          longitude: Number(this.gpsForm.longitude),
          speedKmh: Number(this.gpsForm.speedKmh)
        })
      );
      this.showGpsDialog.set(false);
      this.notify.success('GPS ping ingested');
      await this.loadTelemetry();
    } catch (err) {
      this.notify.error('GPS ping failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async exportExcel(): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.exportTransportReport(this.context.selectedCollegeId()));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'transport-operations-report.xlsx';
      a.click();
      URL.revokeObjectURL(url);
      this.notify.success('Transport report exported');
    } catch (err) {
      this.notify.error('Export failed', parseApiError(err).detail);
    }
  }

  private toTimeOnlyString(hhmm: string): string {
    return hhmm.length === 5 ? `${hhmm}:00` : hhmm;
  }

  protected vehicleTone(status: VehicleStatus): BadgeTone {
    switch (status) {
      case 'Active':
        return 'success';
      case 'InMaintenance':
        return 'warning';
      case 'Retired':
        return 'neutral';
    }
  }

  protected assignmentTone(status: TransportAssignmentStatus): BadgeTone {
    switch (status) {
      case 'Active':
        return 'success';
      case 'Ended':
        return 'neutral';
      case 'Suspended':
        return 'danger';
    }
  }

  protected maintenanceTone(status: MaintenanceStatus): BadgeTone {
    switch (status) {
      case 'Scheduled':
        return 'info';
      case 'InProgress':
        return 'warning';
      case 'Completed':
        return 'success';
      case 'Cancelled':
        return 'neutral';
    }
  }

  protected formatCurrency(amount: number): string {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(
      amount || 0
    );
  }
}
