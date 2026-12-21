import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Observable, firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { TabsModule } from 'primeng/tabs';
import { DrawerModule } from 'primeng/drawer';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { TextareaModule } from 'primeng/textarea';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import {
  Building,
  BuildingBlockType,
  BulkImportResult,
  Classroom,
  ClassroomType
} from '@core/admin/admin.models';
import { SaasApiService } from '@core/saas/saas-api.service';
import { Campus } from '@core/saas/saas.models';
import { SAAS_FEATURES, SubscriptionEntitlementService } from '@core/saas/subscription-entitlement.service';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { AuthService } from '@core/auth/auth.service';
import { NotificationService } from '@core/services/notification.service';
import { ConfirmDialogService } from '@core/services/confirm-dialog.service';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import {
  DataTableColumn,
  DataTableComponent,
  DataTableQueryChange
} from '@shared/ui/data-table/data-table.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { BulkImportDialogComponent } from '@shared/ui/bulk-import-dialog/bulk-import-dialog.component';

type FacilityTab = 'campuses' | 'buildings' | 'classrooms';

@Component({
  selector: 'app-facilities-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    TabsModule,
    DrawerModule,
    InputTextModule,
    InputNumberModule,
    SelectModule,
    CheckboxModule,
    TextareaModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    DataTableComponent,
    StatusBadgeComponent,
    BulkImportDialogComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        title="Campuses & Facilities Management"
        subtitle="Administer college campuses, academic/administrative buildings, lecture halls, and laboratories."
      />

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      <p-tabs [value]="activeTab()" (valueChange)="onTabChange($event)">
        <p-tablist>
          <p-tab value="campuses">Campuses</p-tab>
          <p-tab value="buildings">Buildings / Blocks</p-tab>
          <p-tab value="classrooms">Classrooms & Labs</p-tab>
        </p-tablist>

        <p-tabpanels>
          <!-- Campuses -->
          <p-tabpanel value="campuses">
            <div class="pt-4">
              <app-data-table
                title="Campuses"
                subtitle="Institutional campus locations for the active college"
                [columns]="campusColumns"
                [rows]="asRecordRows(campuses())"
                [loading]="campusLoading()"
                [error]="campusError()"
                searchPlaceholder="Filter campuses..."
                (retry)="loadCampuses()"
              >
                <div table-actions>
                  @if (canManageFacilities() && (campuses().length === 0 || entitlements.hasFeature(features.MULTI_CAMPUS))) {
                    <p-button
                      label="New Campus"
                      icon="pi pi-plus"
                      size="small"
                      (onClick)="openCampusDrawer()"
                     />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td class="font-medium">{{ row.name }}</td>
                  <td>{{ row.city || '—' }}</td>
                  <td>{{ row.studentCapacity || '—' }}</td>
                  <td>
                    <app-status-badge
                      [label]="row.isMainCampus ? 'Main' : 'Branch'"
                      [tone]="row.isMainCampus ? 'info' : 'neutral'"
                    />
                  </td>
                  <td>
                    <app-status-badge
                      [label]="row.isActive ? 'Active' : 'Inactive'"
                      [tone]="row.isActive ? 'success' : 'neutral'"
                    />
                  </td>
                  <td class="text-right">
                    @if (canManageFacilities()) {
                      <div class="inline-flex items-center gap-1">
                        <p-button
                          icon="pi pi-pencil"
                          severity="secondary"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Edit ' + row.name"
                          (onClick)="openCampusDrawer(row)"
                         />
                        <p-button
                          icon="pi pi-trash"
                          severity="danger"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Delete ' + row.name"
                          (onClick)="deleteCampus(row)"
                         />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Buildings -->
          <p-tabpanel value="buildings">
            <div class="pt-4">
              <app-data-table
                title="Buildings & Blocks"
                subtitle="Structures mapped to campuses"
                [columns]="buildingColumns"
                [rows]="asRecordRows(buildings())"
                [totalRecords]="buildingTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="buildingLoading()"
                [error]="buildingError()"
                searchPlaceholder="Search buildings..."
                (queryChange)="loadBuildings($event)"
                (retry)="loadBuildings()"
              >
                <div table-actions class="flex flex-wrap items-center gap-2">
                  <p-button
                    label="Export Excel"
                    icon="pi pi-file-excel"
                    severity="secondary"
                    [outlined]="true"
                    size="small"
                    (onClick)="exportBuildings()"
                   />
                  @if (canManageFacilities()) {
                    <p-button
                      label="Import CSV"
                      icon="pi pi-upload"
                      severity="secondary"
                      [outlined]="true"
                      size="small"
                      (onClick)="openImport('buildings')"
                     />
                    <p-button
                      label="New Building"
                      icon="pi pi-plus"
                      size="small"
                      (onClick)="openBuildingDrawer()"
                     />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td class="font-medium">{{ row.name }}</td>
                  <td>{{ row.campusName }}</td>
                  <td><app-status-badge [label]="row.blockType" tone="info" /></td>
                  <td>{{ row.floorsCount }} floors ({{ row.classroomCount }} rooms)</td>
                  <td>
                    <app-status-badge
                      [label]="row.isActive ? 'Active' : 'Inactive'"
                      [tone]="row.isActive ? 'success' : 'neutral'"
                    />
                  </td>
                  <td class="text-right">
                    @if (canManageFacilities()) {
                      <div class="inline-flex items-center gap-1">
                        <p-button
                          icon="pi pi-pencil"
                          severity="secondary"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Edit ' + row.name"
                          (onClick)="openBuildingDrawer(row)"
                         />
                        <p-button
                          icon="pi pi-trash"
                          severity="danger"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Delete ' + row.name"
                          (onClick)="deleteBuilding(row)"
                         />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Classrooms -->
          <p-tabpanel value="classrooms">
            <div class="pt-4">
              <app-data-table
                title="Classrooms & Laboratories"
                subtitle="Teaching spaces, seating capacity, and AV readiness"
                [columns]="classroomColumns"
                [rows]="asRecordRows(classrooms())"
                [totalRecords]="roomTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="roomLoading()"
                [error]="roomError()"
                searchPlaceholder="Search rooms..."
                (queryChange)="loadClassrooms($event)"
                (retry)="loadClassrooms()"
              >
                <div table-actions class="flex flex-wrap items-center gap-2">
                  <p-button
                    label="Export Excel"
                    icon="pi pi-file-excel"
                    severity="secondary"
                    [outlined]="true"
                    size="small"
                    (onClick)="exportClassrooms()"
                   />
                  @if (canManageFacilities()) {
                    <p-button
                      label="Import CSV"
                      icon="pi pi-upload"
                      severity="secondary"
                      [outlined]="true"
                      size="small"
                      (onClick)="openImport('classrooms')"
                     />
                    <p-button
                      label="New Classroom"
                      icon="pi pi-plus"
                      size="small"
                      (onClick)="openClassroomDrawer()"
                     />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.roomNumber }}</td>
                  <td class="font-medium">{{ row.name }}</td>
                  <td>{{ row.buildingName }} (Fl {{ row.floorNumber }})</td>
                  <td><app-status-badge [label]="row.roomType" tone="info" /></td>
                  <td>{{ row.seatingCapacity }} seats</td>
                  <td class="text-xs text-[var(--text-secondary)]">
                    {{ formatEquip(row) }}
                  </td>
                  <td>
                    <app-status-badge
                      [label]="row.isActive ? 'Active' : 'Inactive'"
                      [tone]="row.isActive ? 'success' : 'neutral'"
                    />
                  </td>
                  <td class="text-right">
                    @if (canManageFacilities()) {
                      <div class="inline-flex items-center gap-1">
                        <p-button
                          icon="pi pi-pencil"
                          severity="secondary"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Edit ' + row.name"
                          (onClick)="openClassroomDrawer(row)"
                         />
                        <p-button
                          icon="pi pi-trash"
                          severity="danger"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Delete ' + row.name"
                          (onClick)="deleteClassroom(row)"
                         />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>
        </p-tabpanels>
      </p-tabs>

      <!-- Campus Drawer -->
      <p-drawer
        appendTo="body"
        [visible]="campusDrawerOpen()"
        (visibleChange)="campusDrawerOpen.set($event)"
        position="right"
        [header]="editingCampusId() ? 'Edit Campus' : 'Create Campus'"
        styleClass="w-full sm:w-[30rem]"
      >
        <div class="space-y-4">
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="camp-code" class="block text-sm font-medium">Code</label>
              <input id="camp-code" type="text" pInputText [(ngModel)]="campusForm.code" [disabled]="!!editingCampusId()" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="camp-cap" class="block text-sm font-medium">Student Capacity</label>
              <p-inputNumber inputId="camp-cap" [(ngModel)]="campusForm.studentCapacity" [min]="1" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="camp-name" class="block text-sm font-medium">Campus Name</label>
            <input id="camp-name" type="text" pInputText [(ngModel)]="campusForm.name" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="camp-addr" class="block text-sm font-medium">Address Line 1</label>
            <input id="camp-addr" type="text" pInputText [(ngModel)]="campusForm.addressLine1" class="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="camp-city" class="block text-sm font-medium">City</label>
              <input id="camp-city" type="text" pInputText [(ngModel)]="campusForm.city" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="camp-country" class="block text-sm font-medium">Country</label>
              <input id="camp-country" type="text" pInputText [(ngModel)]="campusForm.country" class="w-full" />
            </div>
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="camp-email" class="block text-sm font-medium">Email</label>
              <input id="camp-email" type="email" pInputText [(ngModel)]="campusForm.email" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="camp-phone" class="block text-sm font-medium">Phone</label>
              <input id="camp-phone" type="text" pInputText [(ngModel)]="campusForm.phoneNumber" class="w-full" />
            </div>
          </div>
          <div class="flex flex-wrap gap-6">
            <div class="flex items-center gap-2">
              <p-checkbox inputId="camp-main" [(ngModel)]="campusForm.isMainCampus" [binary]="true" />
              <label for="camp-main" class="text-sm font-medium">Main campus</label>
            </div>
            <div class="flex items-center gap-2">
              <p-checkbox inputId="camp-active" [(ngModel)]="campusForm.isActive" [binary]="true" />
              <label for="camp-active" class="text-sm font-medium">Active</label>
            </div>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="campusDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveCampus()" />
          </div>
        </div>
      </p-drawer>

      <!-- Building Drawer -->
      <p-drawer
        appendTo="body"
        [visible]="buildingDrawerOpen()"
        (visibleChange)="buildingDrawerOpen.set($event)"
        position="right"
        [header]="editingBuildingId() ? 'Edit Building' : 'Create Building'"
        styleClass="w-full sm:w-[30rem]"
      >
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="bld-campus" class="block text-sm font-medium">Campus</label>
            <p-select
              inputId="bld-campus"
              [options]="campuses()"
              optionLabel="name"
              optionValue="id"
              [(ngModel)]="buildingForm.campusId"
              styleClass="w-full"
            />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="bld-code" class="block text-sm font-medium">Code</label>
              <input id="bld-code" type="text" pInputText [(ngModel)]="buildingForm.code" [disabled]="!!editingBuildingId()" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="bld-type" class="block text-sm font-medium">Block Type</label>
              <p-select inputId="bld-type" [options]="blockTypes" [(ngModel)]="buildingForm.blockType" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="bld-name" class="block text-sm font-medium">Building Name</label>
            <input id="bld-name" type="text" pInputText [(ngModel)]="buildingForm.name" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="bld-floors" class="block text-sm font-medium">Floors Count</label>
            <p-inputNumber inputId="bld-floors" [(ngModel)]="buildingForm.floorsCount" [min]="1" [max]="80" styleClass="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="bld-notes" class="block text-sm font-medium">Location Notes</label>
            <textarea id="bld-notes" pTextarea rows="2" [(ngModel)]="buildingForm.locationNotes" class="w-full"></textarea>
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox inputId="bld-active" [(ngModel)]="buildingForm.isActive" [binary]="true" />
            <label for="bld-active" class="text-sm font-medium">Building is active</label>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="buildingDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveBuilding()" />
          </div>
        </div>
      </p-drawer>

      <!-- Classroom Drawer -->
      <p-drawer
        appendTo="body"
        [visible]="roomDrawerOpen()"
        (visibleChange)="roomDrawerOpen.set($event)"
        position="right"
        [header]="editingRoomId() ? 'Edit Classroom' : 'Create Classroom'"
        styleClass="w-full sm:w-[30rem]"
      >
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="room-building" class="block text-sm font-medium">Building</label>
            <p-select
              inputId="room-building"
              [options]="allBuildings()"
              optionLabel="name"
              optionValue="id"
              [(ngModel)]="roomForm.buildingId"
              styleClass="w-full"
            />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="room-num" class="block text-sm font-medium">Room Number</label>
              <input id="room-num" type="text" pInputText [(ngModel)]="roomForm.roomNumber" [disabled]="!!editingRoomId()" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="room-type" class="block text-sm font-medium">Room Type</label>
              <p-select inputId="room-type" [options]="roomTypes" [(ngModel)]="roomForm.roomType" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="room-name" class="block text-sm font-medium">Display Name</label>
            <input id="room-name" type="text" pInputText [(ngModel)]="roomForm.name" class="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="room-floor" class="block text-sm font-medium">Floor</label>
              <p-inputNumber inputId="room-floor" [(ngModel)]="roomForm.floorNumber" [min]="0" [max]="80" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="room-cap" class="block text-sm font-medium">Seating Capacity</label>
              <p-inputNumber inputId="room-cap" [(ngModel)]="roomForm.seatingCapacity" [min]="1" [max]="2000" styleClass="w-full" />
            </div>
          </div>
          <div class="grid grid-cols-2 gap-3 pt-1">
            <div class="flex items-center gap-2">
              <p-checkbox inputId="room-proj" [(ngModel)]="roomForm.hasProjector" [binary]="true" />
              <label for="room-proj" class="text-sm">Projector</label>
            </div>
            <div class="flex items-center gap-2">
              <p-checkbox inputId="room-smart" [(ngModel)]="roomForm.hasSmartBoard" [binary]="true" />
              <label for="room-smart" class="text-sm">Smart Board</label>
            </div>
            <div class="flex items-center gap-2">
              <p-checkbox inputId="room-ac" [(ngModel)]="roomForm.hasAirConditioning" [binary]="true" />
              <label for="room-ac" class="text-sm">Air Conditioning</label>
            </div>
            <div class="flex items-center gap-2">
              <p-checkbox inputId="room-active" [(ngModel)]="roomForm.isActive" [binary]="true" />
              <label for="room-active" class="text-sm">Active</label>
            </div>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="roomDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveClassroom()" />
          </div>
        </div>
      </p-drawer>

      <app-bulk-import-dialog
        [visible]="importDialogOpen()"
        (visibleChange)="importDialogOpen.set($event)"
        [title]="importTitle()"
        [columns]="importColumns()"
        [sampleFileName]="importSampleFile()"
        [sampleCsvContent]="importSampleCsv()"
        [importHandler]="importHandler()"
        (completed)="onCollegeChanged()"
      />
    </div>
  `
})
export class FacilitiesPage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly saasApi = inject(SaasApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  protected readonly entitlements = inject(SubscriptionEntitlementService);
  protected readonly features = SAAS_FEATURES;
  private readonly notifications = inject(NotificationService);
  private readonly confirm = inject(ConfirmDialogService);

  protected readonly activeTab = signal<FacilityTab>('campuses');
  protected readonly saving = signal(false);

  protected readonly campuses = signal<Campus[]>([]);
  protected readonly campusLoading = signal(false);
  protected readonly campusError = signal<ApiError | null>(null);

  protected readonly allBuildings = signal<Building[]>([]);
  protected readonly buildings = signal<Building[]>([]);
  protected readonly buildingTotal = signal(0);
  protected readonly buildingLoading = signal(false);
  protected readonly buildingError = signal<ApiError | null>(null);
  private buildingQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  protected readonly classrooms = signal<Classroom[]>([]);
  protected readonly roomTotal = signal(0);
  protected readonly roomLoading = signal(false);
  protected readonly roomError = signal<ApiError | null>(null);
  private roomQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  protected readonly campusDrawerOpen = signal(false);
  protected readonly editingCampusId = signal<string | null>(null);
  protected campusForm = {
    code: '',
    name: '',
    addressLine1: '',
    city: '',
    country: '',
    email: '',
    phoneNumber: '',
    studentCapacity: 1000,
    isMainCampus: false,
    isActive: true
  };

  protected readonly buildingDrawerOpen = signal(false);
  protected readonly editingBuildingId = signal<string | null>(null);
  protected buildingForm = {
    campusId: '',
    code: '',
    name: '',
    floorsCount: 4,
    blockType: 'Academic' as BuildingBlockType,
    locationNotes: '',
    isActive: true
  };

  protected readonly roomDrawerOpen = signal(false);
  protected readonly editingRoomId = signal<string | null>(null);
  protected roomForm = {
    buildingId: '',
    roomNumber: '',
    name: '',
    floorNumber: 1,
    roomType: 'LectureHall' as ClassroomType,
    seatingCapacity: 60,
    hasProjector: true,
    hasSmartBoard: false,
    hasAirConditioning: true,
    isActive: true
  };

  protected readonly importDialogOpen = signal(false);
  protected readonly importTitle = signal('Bulk Import');
  protected readonly importColumns = signal<string[]>([]);
  protected readonly importSampleFile = signal('buildings.csv');
  protected readonly importSampleCsv = signal('');
  protected readonly importHandler = signal<(file: File) => Observable<BulkImportResult>>((f) =>
    this.adminApi.importBuildings(f)
  );

  protected readonly blockTypes: BuildingBlockType[] = [
    'Academic',
    'Administrative',
    'Laboratory',
    'Library',
    'Hostel',
    'Auditorium',
    'Mixed'
  ];
  protected readonly roomTypes: ClassroomType[] = [
    'LectureHall',
    'Laboratory',
    'SeminarRoom',
    'ComputerLab',
    'SmartClass',
    'Auditorium',
    'Studio'
  ];

  protected readonly campusColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code', sortable: true },
    { field: 'name', header: 'Campus Name', sortable: true },
    { field: 'city', header: 'City' },
    { field: 'studentCapacity', header: 'Capacity' },
    { field: 'isMainCampus', header: 'Primary' },
    { field: 'isActive', header: 'Status' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly buildingColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code', sortable: true },
    { field: 'name', header: 'Building', sortable: true },
    { field: 'campusName', header: 'Campus' },
    { field: 'blockType', header: 'Type' },
    { field: 'floorsCount', header: 'Floors & Rooms' },
    { field: 'isActive', header: 'Status' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly classroomColumns: DataTableColumn[] = [
    { field: 'roomNumber', header: 'Room #', sortable: true },
    { field: 'name', header: 'Classroom', sortable: true },
    { field: 'buildingName', header: 'Building' },
    { field: 'roomType', header: 'Type' },
    { field: 'seatingCapacity', header: 'Seats', sortable: true },
    { field: 'hasProjector', header: 'Amenities' },
    { field: 'isActive', header: 'Status' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  ngOnInit(): void {
    void this.context.ensureInitialized().then(() => this.onCollegeChanged());
  }

  protected canManageFacilities(): boolean {
    return (
      this.auth.hasPermission('admin.facilities.manage') ||
      this.auth.hasPermission('tenant.profile.manage')
    );
  }

  protected asRecordRows<T>(items: T[]): Record<string, unknown>[] {
    return items as unknown as Record<string, unknown>[];
  }

  protected formatEquip(row: Classroom): string {
    const items: string[] = [];
    if (row.hasProjector) items.push('Projector');
    if (row.hasSmartBoard) items.push('SmartBoard');
    if (row.hasAirConditioning) items.push('AC');
    return items.length > 0 ? items.join(' · ') : 'Standard';
  }

  protected onTabChange(val: string | number | undefined): void {
    if (val) this.activeTab.set(String(val) as FacilityTab);
  }

  onCollegeChanged(): void {
    void Promise.all([this.loadCampuses(), this.loadBuildings(), this.loadClassrooms()]);
  }

  async loadCampuses(): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    if (!collegeId) return;
    this.campusLoading.set(true);
    this.campusError.set(null);
    try {
      this.campuses.set(await firstValueFrom(this.adminApi.getCampuses(collegeId)));
    } catch (err) {
      this.campusError.set(parseApiError(err));
    } finally {
      this.campusLoading.set(false);
    }
  }

  async loadBuildings(change?: DataTableQueryChange): Promise<void> {
    if (change) this.buildingQuery = change;
    this.buildingLoading.set(true);
    this.buildingError.set(null);
    const collegeId = this.context.selectedCollegeId();
    try {
      const [paged, lookup] = await Promise.all([
        firstValueFrom(this.adminApi.getBuildings({ ...this.buildingQuery, collegeId })),
        firstValueFrom(this.adminApi.getBuildings({ pageNumber: 1, pageSize: 100, collegeId }))
      ]);
      this.buildings.set(paged.items);
      this.buildingTotal.set(paged.totalCount);
      this.allBuildings.set(lookup.items);
    } catch (err) {
      this.buildingError.set(parseApiError(err));
    } finally {
      this.buildingLoading.set(false);
    }
  }

  async loadClassrooms(change?: DataTableQueryChange): Promise<void> {
    if (change) this.roomQuery = change;
    this.roomLoading.set(true);
    this.roomError.set(null);
    try {
      const res = await firstValueFrom(
        this.adminApi.getClassrooms({ ...this.roomQuery, collegeId: this.context.selectedCollegeId() })
      );
      this.classrooms.set(res.items);
      this.roomTotal.set(res.totalCount);
    } catch (err) {
      this.roomError.set(parseApiError(err));
    } finally {
      this.roomLoading.set(false);
    }
  }

  openCampusDrawer(item?: Campus): void {
    this.editingCampusId.set(item?.id ?? null);
    this.campusForm = {
      code: item?.code ?? '',
      name: item?.name ?? '',
      addressLine1: item?.addressLine1 ?? '',
      city: item?.city ?? '',
      country: item?.country ?? '',
      email: item?.email ?? '',
      phoneNumber: item?.phoneNumber ?? '',
      studentCapacity: item?.studentCapacity ?? 1000,
      isMainCampus: item?.isMainCampus ?? false,
      isActive: item?.isActive ?? true
    };
    this.campusDrawerOpen.set(true);
  }

  async saveCampus(): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    if (!collegeId) return;
    this.saving.set(true);
    try {
      const id = this.editingCampusId();
      if (id) {
        await firstValueFrom(this.saasApi.updateCampus(collegeId, id, this.campusForm));
        this.notifications.success('Campus updated');
      } else {
        await firstValueFrom(this.saasApi.createCampus(collegeId, this.campusForm));
        this.notifications.success('Campus created');
      }
      this.campusDrawerOpen.set(false);
      await this.loadCampuses();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteCampus(item: Campus): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    if (!collegeId) return;
    const ok = await this.confirm.confirm({
      header: 'Delete Campus',
      message: `Remove campus "${item.name}"?`,
      severity: 'danger',
      acceptLabel: 'Delete'
    });
    if (!ok) return;
    try {
      await firstValueFrom(this.saasApi.deleteCampus(collegeId, item.id));
      this.notifications.success('Campus removed');
      await this.loadCampuses();
    } catch (err) {
      this.notifications.error('Delete failed', parseApiError(err).detail);
    }
  }

  openBuildingDrawer(item?: Building): void {
    this.editingBuildingId.set(item?.id ?? null);
    this.buildingForm = {
      campusId: item?.campusId ?? this.campuses()[0]?.id ?? '',
      code: item?.code ?? '',
      name: item?.name ?? '',
      floorsCount: item?.floorsCount ?? 4,
      blockType: item?.blockType ?? 'Academic',
      locationNotes: item?.locationNotes ?? '',
      isActive: item?.isActive ?? true
    };
    this.buildingDrawerOpen.set(true);
  }

  async saveBuilding(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.buildingForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingBuildingId();
      if (id) {
        await firstValueFrom(this.adminApi.updateBuilding(id, payload));
        this.notifications.success('Building updated');
      } else {
        await firstValueFrom(this.adminApi.createBuilding(payload));
        this.notifications.success('Building created');
      }
      this.buildingDrawerOpen.set(false);
      await this.loadBuildings();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteBuilding(item: Building): Promise<void> {
    const ok = await this.confirm.confirm({
      header: 'Delete Building',
      message: `Remove building "${item.name}"?`,
      severity: 'danger',
      acceptLabel: 'Delete'
    });
    if (!ok) return;
    try {
      await firstValueFrom(this.adminApi.deleteBuilding(item.id, this.context.selectedCollegeId()));
      this.notifications.success('Building removed');
      await this.loadBuildings();
    } catch (err) {
      this.notifications.error('Delete failed', parseApiError(err).detail);
    }
  }

  openClassroomDrawer(item?: Classroom): void {
    this.editingRoomId.set(item?.id ?? null);
    this.roomForm = {
      buildingId: item?.buildingId ?? this.allBuildings()[0]?.id ?? '',
      roomNumber: item?.roomNumber ?? '',
      name: item?.name ?? '',
      floorNumber: item?.floorNumber ?? 1,
      roomType: item?.roomType ?? 'LectureHall',
      seatingCapacity: item?.seatingCapacity ?? 60,
      hasProjector: item?.hasProjector ?? true,
      hasSmartBoard: item?.hasSmartBoard ?? false,
      hasAirConditioning: item?.hasAirConditioning ?? true,
      isActive: item?.isActive ?? true
    };
    this.roomDrawerOpen.set(true);
  }

  async saveClassroom(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.roomForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingRoomId();
      if (id) {
        await firstValueFrom(this.adminApi.updateClassroom(id, payload));
        this.notifications.success('Classroom updated');
      } else {
        await firstValueFrom(this.adminApi.createClassroom(payload));
        this.notifications.success('Classroom created');
      }
      this.roomDrawerOpen.set(false);
      await Promise.all([this.loadClassrooms(), this.loadBuildings()]);
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteClassroom(item: Classroom): Promise<void> {
    const ok = await this.confirm.confirm({
      header: 'Delete Classroom',
      message: `Remove classroom "${item.name}" (${item.roomNumber})?`,
      severity: 'danger',
      acceptLabel: 'Delete'
    });
    if (!ok) return;
    try {
      await firstValueFrom(this.adminApi.deleteClassroom(item.id, this.context.selectedCollegeId()));
      this.notifications.success('Classroom removed');
      await Promise.all([this.loadClassrooms(), this.loadBuildings()]);
    } catch (err) {
      this.notifications.error('Delete failed', parseApiError(err).detail);
    }
  }

  openImport(target: 'buildings' | 'classrooms'): void {
    const collegeId = this.context.selectedCollegeId();
    if (target === 'buildings') {
      this.importTitle.set('Bulk Import Buildings');
      this.importColumns.set(['Code', 'Name', 'CampusCode', 'FloorsCount', 'BlockType', 'LocationNotes', 'IsActive']);
      this.importSampleFile.set('buildings-sample.csv');
      this.importSampleCsv.set(
        'Code,Name,CampusCode,FloorsCount,BlockType,LocationNotes,IsActive\nBLK-A,Engineering Block A,MAIN,5,Academic,North Quadrangle,true\n'
      );
      this.importHandler.set((f) => this.adminApi.importBuildings(f, collegeId));
    } else {
      this.importTitle.set('Bulk Import Classrooms');
      this.importColumns.set([
        'BuildingCode',
        'RoomNumber',
        'Name',
        'FloorNumber',
        'RoomType',
        'SeatingCapacity',
        'HasProjector',
        'HasSmartBoard',
        'HasAirConditioning',
        'IsActive'
      ]);
      this.importSampleFile.set('classrooms-sample.csv');
      this.importSampleCsv.set(
        'BuildingCode,RoomNumber,Name,FloorNumber,RoomType,SeatingCapacity,HasProjector,HasSmartBoard,HasAirConditioning,IsActive\nBLK-A,101,Lecture Hall 101,1,LectureHall,70,true,true,true,true\n'
      );
      this.importHandler.set((f) => this.adminApi.importClassrooms(f, collegeId));
    }
    this.importDialogOpen.set(true);
  }

  async exportBuildings(): Promise<void> {
    try {
      const blob = await firstValueFrom(
        this.adminApi.exportBuildings({ ...this.buildingQuery, collegeId: this.context.selectedCollegeId() })
      );
      this.adminApi.downloadBlob(blob, 'buildings.xlsx');
    } catch (err) {
      this.notifications.error('Export failed', parseApiError(err).detail);
    }
  }

  async exportClassrooms(): Promise<void> {
    try {
      const blob = await firstValueFrom(
        this.adminApi.exportClassrooms({ ...this.roomQuery, collegeId: this.context.selectedCollegeId() })
      );
      this.adminApi.downloadBlob(blob, 'classrooms.xlsx');
    } catch (err) {
      this.notifications.error('Export failed', parseApiError(err).detail);
    }
  }
}
