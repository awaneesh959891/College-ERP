import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import {
  AcademicYear,
  Branch,
  Course,
  Department,
  Section,
  Semester,
  Subject
} from '@core/admin/admin.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { OfficialDocumentService } from '@shared/documents/official-document.service';
import { StudentsApiService } from '@core/students/students-api.service';
import {
  CommunicationChannel,
  GuardianRelationship,
  RegistrationStatus,
  StudentCommunication,
  StudentCourseRegistration,
  StudentDetail,
  StudentDisciplinaryRecord,
  StudentDocument,
  StudentFeeSummary,
  StudentLibraryLoan,
  StudentLifecycleEvent,
  StudentSemesterRegistration,
  StudentStatus
} from '@core/students/students.models';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-student-profile-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TabsModule,
    TextareaModule,
    PageHeaderComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Student 360° Lifecycle"
        [title]="student() ? student()!.fullName : 'Student Profile'"
        [subtitle]="student() ? student()!.studentIdNumber + ' · ' + student()!.courseName + ' · Year ' + student()!.currentYearOfStudy : 'Loading student profile...'"
      >
        <div class="flex flex-wrap items-center gap-2">
          <a routerLink="/students/directory" class="no-underline">
            <p-button label="Back to Directory" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" size="small" />
          </a>
          @if (student()) {
            <p-button label="Promote" icon="pi pi-arrow-up-right" size="small" [outlined]="true" (onClick)="openLifecycleModal('promote')" />
            <p-button label="Branch Transfer" icon="pi pi-arrows-h" size="small" [outlined]="true" (onClick)="openLifecycleModal('branch')" />
            @if (student()!.status === 'Suspended') {
              <p-button label="Reinstate" icon="pi pi-refresh" size="small" severity="success" (onClick)="openLifecycleModal('reinstate')" />
            } @else {
              <p-button label="Suspend" icon="pi pi-ban" size="small" severity="warn" [outlined]="true" (onClick)="openLifecycleModal('suspend')" />
            }
            <p-button label="College Transfer" icon="pi pi-sign-out" size="small" severity="secondary" [outlined]="true" (onClick)="openLifecycleModal('college')" />
            <p-button label="Withdraw" icon="pi pi-times-circle" size="small" severity="danger" [outlined]="true" (onClick)="openLifecycleModal('withdraw')" />
            <p-button label="Convert Alumni" icon="pi pi-graduation-cap" size="small" (onClick)="openLifecycleModal('alumni')" />
          }
        </div>
      </app-page-header>

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadProfile()" />
      } @else if (loading() && !student()) {
        <app-skeleton-loader preset="card" [rows]="4" />
      } @else if (student(); as st) {
        <!-- Summary Strip -->
        <section class="surface-card p-5 grid grid-cols-1 md:grid-cols-4 gap-4 items-center">
          <div class="md:col-span-2 flex items-center gap-4">
            <div class="w-14 h-14 rounded-2xl flex items-center justify-center text-white text-lg font-semibold shrink-0" style="background: var(--gradient-brand);">
              {{ st.firstName.charAt(0) }}{{ st.lastName.charAt(0) }}
            </div>
            <div class="min-w-0">
              <div class="flex flex-wrap items-center gap-2">
                <span class="font-mono text-xs font-semibold text-[var(--text-brand)]">{{ st.studentIdNumber }}</span>
                <app-status-badge [label]="st.status" [tone]="statusTone(st.status)" />
                @if (st.linkedUserEmail) {
                  <app-status-badge label="Portal Linked" tone="info" [dot]="false" />
                }
              </div>
              <div class="text-sm font-semibold text-[var(--text-primary)] truncate">{{ st.email }} · {{ st.phoneNumber }}</div>
              <div class="text-xs text-[var(--text-secondary)]">
                {{ st.courseName }} @if (st.branchName) { · {{ st.branchName }} } · {{ st.academicYearName }} · Batch {{ st.batchLabel }}
              </div>
            </div>
          </div>

          <div class="rounded-xl bg-[var(--surface-muted)] p-3 text-center">
            <div class="text-[11px] uppercase text-[var(--text-muted)]">CGPA / Credits</div>
            <div class="text-lg font-semibold">{{ st.cumulativeGpa | number: '1.2-2' }} · {{ st.totalCreditsEarned }} Cr</div>
          </div>

          <div class="rounded-xl bg-[var(--surface-muted)] p-3 text-center">
            <div class="text-[11px] uppercase text-[var(--text-muted)]">Attendance</div>
            <div class="text-lg font-semibold">{{ st.attendancePercentage | number: '1.0-1' }}%</div>
          </div>
        </section>

        <!-- 360 Workspace Tabs -->
        <section class="surface-card p-5">
          <p-tabs [(value)]="activeTab">
            <p-tablist>
              <p-tab value="personal">Personal, Enrollment & Services</p-tab>
              <p-tab value="family">Guardians, Emergency & History</p-tab>
              <p-tab value="academics">Semester & Course Registration</p-tab>
              <p-tab value="docs">Documents & Digital ID Card</p-tab>
              <p-tab value="timeline">Lifecycle, Disciplinary & Comms</p-tab>
              <p-tab value="portal">Portal Items (Fees, Assignments, Library)</p-tab>
            </p-tablist>

            <p-tabpanels>
              <!-- Tab 1: Personal, Enrollment & Campus Services -->
              <p-tabpanel value="personal">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Personal Information</h3>
                    <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                      <div>
                        <label for="ed-fn" class="block text-xs font-medium mb-1">First Name</label>
                        <input id="ed-fn" pInputText [(ngModel)]="personalForm.firstName" class="w-full" />
                      </div>
                      <div>
                        <label for="ed-ln" class="block text-xs font-medium mb-1">Last Name</label>
                        <input id="ed-ln" pInputText [(ngModel)]="personalForm.lastName" class="w-full" />
                      </div>
                      <div>
                        <label for="ed-ph" class="block text-xs font-medium mb-1">Phone</label>
                        <input id="ed-ph" pInputText [(ngModel)]="personalForm.phoneNumber" class="w-full" />
                      </div>
                      <div>
                        <label for="ed-blood" class="block text-xs font-medium mb-1">Blood Group</label>
                        <input id="ed-blood" pInputText [(ngModel)]="personalForm.bloodGroup" class="w-full" />
                      </div>
                      <div class="sm:col-span-2">
                        <label for="ed-addr" class="block text-xs font-medium mb-1">Address</label>
                        <input id="ed-addr" pInputText [(ngModel)]="personalForm.addressLine1" class="w-full" />
                      </div>
                      <div>
                        <label for="ed-city" class="block text-xs font-medium mb-1">City</label>
                        <input id="ed-city" pInputText [(ngModel)]="personalForm.city" class="w-full" />
                      </div>
                      <div>
                        <label for="ed-state" class="block text-xs font-medium mb-1">State</label>
                        <input id="ed-state" pInputText [(ngModel)]="personalForm.state" class="w-full" />
                      </div>
                    </div>
                    <div class="flex justify-end">
                      <p-button label="Save Personal Info" icon="pi pi-check" size="small" [loading]="saving()" (onClick)="savePersonal()" />
                    </div>
                  </div>

                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Hostel & Transport Allocation</h3>
                    <div class="flex flex-wrap gap-6 py-1">
                      <div class="flex items-center gap-2 text-xs font-medium">
                        <p-checkbox inputId="svc-hostel" [binary]="true" [(ngModel)]="servicesForm.isHostelResident" />
                        <label for="svc-hostel" class="cursor-pointer">Hostel Resident</label>
                      </div>
                      <div class="flex items-center gap-2 text-xs font-medium">
                        <p-checkbox inputId="svc-transport" [binary]="true" [(ngModel)]="servicesForm.usesTransport" />
                        <label for="svc-transport" class="cursor-pointer">Uses Campus Transport</label>
                      </div>
                    </div>
                    @if (servicesForm.isHostelResident) {
                      <div class="grid grid-cols-2 gap-3">
                        <input pInputText [(ngModel)]="servicesForm.hostelBlockName" placeholder="Block Name (e.g. North Hall)" />
                        <input pInputText [(ngModel)]="servicesForm.hostelRoomNumber" placeholder="Room Number" />
                        <input pInputText [(ngModel)]="servicesForm.hostelWardenName" placeholder="Warden Name" />
                        <input pInputText [(ngModel)]="servicesForm.hostelWardenPhone" placeholder="Warden Phone" />
                      </div>
                    }
                    @if (servicesForm.usesTransport) {
                      <div class="grid grid-cols-2 gap-3">
                        <input pInputText [(ngModel)]="servicesForm.transportRouteName" placeholder="Route Name" />
                        <input pInputText [(ngModel)]="servicesForm.transportBusNumber" placeholder="Bus Number" />
                        <input pInputText [(ngModel)]="servicesForm.transportPickupStop" placeholder="Pickup Stop" />
                        <input pInputText [(ngModel)]="servicesForm.transportPassNumber" placeholder="Bus Pass Number" />
                      </div>
                    }
                    <div class="flex justify-end">
                      <p-button label="Save Campus Services" icon="pi pi-check" size="small" [loading]="saving()" (onClick)="saveServices()" />
                    </div>
                  </div>
                </div>
              </p-tabpanel>

              <!-- Tab 2: Guardians, Emergency Contacts & Academic History -->
              <p-tabpanel value="family">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Guardians ({{ st.guardians.length }})</h3>
                    <div class="space-y-2">
                      @for (g of st.guardians; track g.id) {
                        <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-start justify-between gap-2 text-xs">
                          <div>
                            <div class="font-semibold">{{ g.fullName }} ({{ g.relationship }})</div>
                            <div class="text-[var(--text-secondary)]">{{ g.phoneNumber }} @if (g.email) { · {{ g.email }} }</div>
                          </div>
                          <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" (onClick)="removeGuardian(g.id)" />
                        </div>
                      }
                    </div>
                    <div class="pt-2 border-t border-[var(--border-subtle)] space-y-2">
                      <input pInputText [(ngModel)]="newGuardian.fullName" placeholder="Guardian Name *" class="w-full text-xs" />
                      <div class="grid grid-cols-2 gap-2">
                        <p-select [options]="guardianRelations" [(ngModel)]="newGuardian.relationship" styleClass="w-full text-xs" />
                        <input pInputText [(ngModel)]="newGuardian.phoneNumber" placeholder="Phone *" class="w-full text-xs" />
                      </div>
                      <p-button label="Add Guardian" icon="pi pi-plus" size="small" [disabled]="!newGuardian.fullName || !newGuardian.phoneNumber" (onClick)="addGuardian()" />
                    </div>
                  </div>

                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Emergency Contacts ({{ st.emergencyContacts.length }})</h3>
                    <div class="space-y-2">
                      @for (ec of st.emergencyContacts; track ec.id) {
                        <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-start justify-between gap-2 text-xs">
                          <div>
                            <div class="font-semibold">#{{ ec.priorityOrder }} {{ ec.contactName }} ({{ ec.relationship }})</div>
                            <div class="text-[var(--text-secondary)]">{{ ec.primaryPhone }}</div>
                          </div>
                          <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" (onClick)="removeEmergencyContact(ec.id)" />
                        </div>
                      }
                    </div>
                    <div class="pt-2 border-t border-[var(--border-subtle)] space-y-2">
                      <input pInputText [(ngModel)]="newEmergency.contactName" placeholder="Contact Name *" class="w-full text-xs" />
                      <div class="grid grid-cols-2 gap-2">
                        <input pInputText [(ngModel)]="newEmergency.relationship" placeholder="Relation *" class="w-full text-xs" />
                        <input pInputText [(ngModel)]="newEmergency.primaryPhone" placeholder="Phone *" class="w-full text-xs" />
                      </div>
                      <p-button label="Add Contact" icon="pi pi-plus" size="small" [disabled]="!newEmergency.contactName || !newEmergency.primaryPhone" (onClick)="addEmergencyContact()" />
                    </div>
                  </div>

                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Academic History ({{ st.academicHistories.length }})</h3>
                    <div class="space-y-2">
                      @for (ah of st.academicHistories; track ah.id) {
                        <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-start justify-between gap-2 text-xs">
                          <div>
                            <div class="font-semibold">{{ ah.qualificationLevel }} ({{ ah.passingYear }})</div>
                            <div class="text-[var(--text-secondary)]">{{ ah.institutionName }} · {{ ah.percentageOrGpa ?? '—' }}%</div>
                          </div>
                          <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" (onClick)="removeAcademicHistory(ah.id)" />
                        </div>
                      }
                    </div>
                    <div class="pt-2 border-t border-[var(--border-subtle)] space-y-2">
                      <input pInputText [(ngModel)]="newHistory.qualificationLevel" placeholder="Qualification (e.g. Grade 12) *" class="w-full text-xs" />
                      <input pInputText [(ngModel)]="newHistory.institutionName" placeholder="Institution *" class="w-full text-xs" />
                      <div class="grid grid-cols-2 gap-2">
                        <input type="number" pInputText [(ngModel)]="newHistory.passingYear" placeholder="Year" class="w-full text-xs" />
                        <input type="number" pInputText [(ngModel)]="newHistory.percentageOrGpa" placeholder="% or GPA" class="w-full text-xs" />
                      </div>
                      <p-button label="Add Record" icon="pi pi-plus" size="small" [disabled]="!newHistory.qualificationLevel || !newHistory.institutionName" (onClick)="addAcademicHistory()" />
                    </div>
                  </div>
                </div>
              </p-tabpanel>

              <!-- Tab 3: Semester & Course Registration -->
              <p-tabpanel value="academics">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-4">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0">Semester Registrations ({{ semesterRegs().length }})</h3>
                      <p-button label="Register Semester" icon="pi pi-plus" size="small" (onClick)="registerSemester()" [disabled]="!newSemReg.semesterId" />
                    </div>
                    <div class="grid grid-cols-3 gap-2">
                      <p-select [options]="academicYears()" optionLabel="name" optionValue="id" [(ngModel)]="newSemReg.academicYearId" placeholder="Year" styleClass="w-full text-xs" />
                      <p-select [options]="semesters()" optionLabel="name" optionValue="id" [(ngModel)]="newSemReg.semesterId" placeholder="Semester" styleClass="w-full text-xs" />
                      <input type="number" min="1" max="10" pInputText [(ngModel)]="newSemReg.yearOfStudy" placeholder="Year #" class="w-full text-xs" />
                    </div>
                    @for (sr of semesterRegs(); track sr.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-center justify-between text-xs">
                        <div>
                          <div class="font-semibold">{{ sr.semesterName }} ({{ sr.academicYearName }})</div>
                          <div class="text-[var(--text-secondary)]">Year {{ sr.yearOfStudy }} · {{ sr.totalCredits }} Credits</div>
                        </div>
                        <app-status-badge [label]="sr.status" tone="success" />
                      </div>
                    }
                  </div>

                  <div class="surface-card p-4 space-y-4">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0">Course Registrations & Marks ({{ courseRegs().length }})</h3>
                      <p-button label="Add Subject" icon="pi pi-plus" size="small" (onClick)="registerCourse()" [disabled]="!newCourseReg.subjectId || !newCourseReg.semesterId" />
                    </div>
                    <div class="grid grid-cols-2 gap-2">
                      <p-select [options]="semesters()" optionLabel="name" optionValue="id" [(ngModel)]="newCourseReg.semesterId" placeholder="Semester" styleClass="w-full text-xs" />
                      <p-select [options]="subjects()" optionLabel="name" optionValue="id" [(ngModel)]="newCourseReg.subjectId" [filter]="true" placeholder="Subject" styleClass="w-full text-xs" />
                    </div>
                    @for (cr of courseRegs(); track cr.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-center justify-between gap-2 text-xs">
                        <div>
                          <div class="font-semibold">{{ cr.subjectCode }} · {{ cr.subjectName }}</div>
                          <div class="text-[var(--text-secondary)]">
                            {{ cr.semesterName }} · {{ cr.credits }} Cr · Attend: {{ cr.attendancePercentage ?? '—' }}% · Grade: {{ cr.letterGrade || '—' }}
                          </div>
                        </div>
                        <div class="flex items-center gap-1 shrink-0">
                          <p-button label="Marks" icon="pi pi-pencil" [text]="true" size="small" (onClick)="openMarksModal(cr)" />
                        </div>
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- Tab 4: Documents & Digital ID Card -->
              <p-tabpanel value="docs">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-4">
                    <h3 class="text-sm font-semibold m-0">Student Documents</h3>
                    <div class="grid grid-cols-1 sm:grid-cols-3 gap-2 items-center">
                      <input pInputText [(ngModel)]="docForm.category" placeholder="Category (ID/Transcript)" class="text-xs" />
                      <input pInputText [(ngModel)]="docForm.name" placeholder="Document Title" class="text-xs" />
                      <input type="file" (change)="uploadDocument($event)" class="text-xs" />
                    </div>
                    @if (st.documents.length === 0) {
                      <app-empty-state title="No documents uploaded" description="Upload ID proofs, transcripts, or transfer certificates." icon="pi pi-file" />
                    } @else {
                      @for (doc of st.documents; track doc.id) {
                        <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-center justify-between gap-2 text-xs">
                          <div class="min-w-0">
                            <div class="font-semibold truncate">{{ doc.documentName }} ({{ doc.documentCategory }})</div>
                            <div class="text-[var(--text-secondary)] truncate">{{ doc.fileName }}</div>
                          </div>
                          <div class="flex items-center gap-1 shrink-0">
                            <app-status-badge [label]="doc.status" [tone]="doc.status === 'Verified' ? 'success' : 'warning'" />
                            @if (doc.status !== 'Verified') {
                              <p-button label="Verify" [text]="true" size="small" (onClick)="verifyDocument(doc)" />
                            }
                            <p-button icon="pi pi-download" [text]="true" size="small" (onClick)="downloadDocument(doc)" />
                          </div>
                        </div>
                      }
                    }
                  </div>

                  <div class="surface-card p-4 space-y-4">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0">Student ID Cards</h3>
                      <p-button label="Issue / Reissue ID Card" icon="pi pi-id-card" size="small" (onClick)="issueIdCard()" />
                    </div>
                    @if (st.idCards.length === 0) {
                      <app-empty-state title="No ID cards issued" description="Issue a digital and printable Student ID card with QR verification payload." icon="pi pi-id-card" />
                    } @else {
                      @for (card of st.idCards; track card.id) {
                        <div class="rounded-xl border border-[var(--border-subtle)] p-4 bg-gradient-to-br from-indigo-500/10 to-slate-500/5 space-y-2">
                          <div class="flex items-center justify-between gap-2">
                            <span class="font-mono text-sm font-semibold text-[var(--text-brand)]">{{ card.cardNumber }}</span>
                            <div class="flex items-center gap-2">
                              <app-status-badge [label]="card.status" [tone]="card.status === 'Active' ? 'success' : 'neutral'" />
                              <p-button label="Print ID Card" icon="pi pi-print" size="small" severity="secondary" [outlined]="true" (onClick)="officialDocs.openStudentIdCard(st, card)" />
                            </div>
                          </div>
                          <div class="text-sm font-semibold">{{ st.fullName }} · {{ st.studentIdNumber }}</div>
                          <div class="text-xs text-[var(--text-secondary)]">{{ st.courseName }} · Valid {{ card.issuedOn }} to {{ card.validUntil }}</div>
                          <div class="font-mono text-[10px] text-[var(--text-muted)] break-all">{{ card.qrPayload }}</div>
                        </div>
                      }
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- Tab 5: Lifecycle Events, Disciplinary & Communications -->
              <p-tabpanel value="timeline">
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Lifecycle Audit Timeline</h3>
                    @for (ev of lifecycleEvents(); track ev.id) {
                      <div class="border-l-2 border-indigo-500 pl-3 py-1 space-y-0.5 text-xs">
                        <div class="font-semibold">{{ ev.title }}</div>
                        <div class="text-[var(--text-secondary)]">{{ ev.details }}</div>
                        <div class="text-[11px] text-[var(--text-muted)]">{{ ev.performedBy }} · {{ ev.occurredAtUtc | date: 'short' }}</div>
                      </div>
                    }
                  </div>

                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Disciplinary Records</h3>
                    @if (disciplinary().length === 0) {
                      <p class="text-xs text-[var(--text-muted)]">No disciplinary records for this student.</p>
                    } @else {
                      @for (d of disciplinary(); track d.id) {
                        <div class="rounded-lg bg-[var(--surface-muted)] p-3 text-xs space-y-1">
                          <div class="flex items-center justify-between">
                            <span class="font-semibold">{{ d.title }}</span>
                            <app-status-badge [label]="d.status" tone="warning" />
                          </div>
                          <div class="text-[var(--text-secondary)]">{{ d.description }}</div>
                        </div>
                      }
                    }
                  </div>

                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Communication Log</h3>
                    <div class="space-y-2 pb-2 border-b border-[var(--border-subtle)]">
                      <p-select [options]="commChannels" [(ngModel)]="commForm.channel" styleClass="w-full text-xs" />
                      <input pInputText [(ngModel)]="commForm.subject" placeholder="Subject *" class="w-full text-xs" />
                      <textarea pTextarea rows="2" [(ngModel)]="commForm.messageBody" placeholder="Message body *" class="w-full text-xs"></textarea>
                      <p-button label="Send Notification" icon="pi pi-send" size="small" [disabled]="!commForm.subject || !commForm.messageBody" (onClick)="sendCommunication()" />
                    </div>
                    @for (c of communications(); track c.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-2.5 text-xs">
                        <div class="font-semibold">{{ c.subject }} ({{ c.channel }})</div>
                        <div class="text-[var(--text-secondary)]">{{ c.messageBody }}</div>
                        <div class="text-[10px] text-[var(--text-muted)]">{{ c.sentAtUtc | date: 'short' }}</div>
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <!-- Tab 6: Portal Records (Fees, Payments & Library) -->
              <p-tabpanel value="portal">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Student Fee Ledger & Payments</h3>
                    <div class="grid grid-cols-3 gap-2">
                      <input pInputText [(ngModel)]="feeForm.feeCode" placeholder="Code (TUI-01)" class="text-xs" />
                      <input pInputText [(ngModel)]="feeForm.title" placeholder="Fee Title" class="text-xs" />
                      <input type="number" pInputText [(ngModel)]="feeForm.amount" placeholder="Amount" class="text-xs" />
                    </div>
                    <p-button label="Add Fee Invoice" icon="pi pi-plus" size="small" [disabled]="!feeForm.feeCode || !feeForm.title || feeForm.amount <= 0" (onClick)="createFeeItem()" />
                    @if (feeSummary(); as fs) {
                      <div class="text-xs text-[var(--text-secondary)]">
                        Billed: <strong>{{ fs.totalBilled }}</strong> · Paid: <strong class="text-emerald-600">{{ fs.totalPaid }}</strong> · Due: <strong class="text-amber-600">{{ fs.totalDue }}</strong>
                      </div>
                      @for (fi of fs.feeItems; track fi.id) {
                        <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-center justify-between gap-2 text-xs">
                          <div>
                            <div class="font-semibold">{{ fi.feeCode }} · {{ fi.title }}</div>
                            <div class="text-[var(--text-secondary)]">Balance: {{ fi.currencyCode }} {{ fi.balanceAmount }}</div>
                          </div>
                          @if (fi.balanceAmount > 0) {
                            <p-button label="Pay Full" size="small" [outlined]="true" (onClick)="recordFullPayment(fi.id, fi.balanceAmount)" />
                          } @else {
                            <app-status-badge label="Paid" tone="success" />
                          }
                        </div>
                      }
                    }
                  </div>

                  <div class="surface-card p-4 space-y-3">
                    <h3 class="text-sm font-semibold m-0">Library Book Loans ({{ libraryLoans().length }})</h3>
                    <div class="grid grid-cols-3 gap-2">
                      <input pInputText [(ngModel)]="bookForm.bookCode" placeholder="Book Code" class="text-xs" />
                      <input pInputText [(ngModel)]="bookForm.bookTitle" placeholder="Title" class="text-xs" />
                      <input pInputText [(ngModel)]="bookForm.author" placeholder="Author" class="text-xs" />
                    </div>
                    <p-button label="Issue Library Book" icon="pi pi-book" size="small" [disabled]="!bookForm.bookCode || !bookForm.bookTitle || !bookForm.author" (onClick)="issueBook()" />
                    @for (bk of libraryLoans(); track bk.id) {
                      <div class="rounded-lg bg-[var(--surface-muted)] p-3 flex items-center justify-between gap-2 text-xs">
                        <div>
                          <div class="font-semibold">{{ bk.bookTitle }} ({{ bk.bookCode }})</div>
                          <div class="text-[var(--text-secondary)]">{{ bk.author }} · Due {{ bk.dueDate }}</div>
                        </div>
                        @if (bk.status !== 'Returned') {
                          <p-button label="Return" size="small" [outlined]="true" (onClick)="returnBook(bk.id)" />
                        } @else {
                          <app-status-badge label="Returned" tone="success" />
                        }
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>
            </p-tabpanels>
          </p-tabs>
        </section>
      }

      <!-- Lifecycle Modal -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="lifecycleModalOpen" [header]="lifecycleModalTitle()" [modal]="true" [style]="{ width: '32rem', maxWidth: '94vw' }">
        <div class="space-y-4">
          @if (lifecycleMode === 'promote') {
            <p-select [options]="academicYears()" optionLabel="name" optionValue="id" [(ngModel)]="lifecycleForm.targetAcademicYearId" placeholder="Target Academic Year *" styleClass="w-full" />
            <p-select [options]="semesters()" optionLabel="name" optionValue="id" [(ngModel)]="lifecycleForm.targetSemesterId" [showClear]="true" placeholder="Target Semester" styleClass="w-full" />
            <input type="number" min="1" max="10" pInputText [(ngModel)]="lifecycleForm.targetYearOfStudy" placeholder="Target Year of Study" class="w-full" />
          }
          @if (lifecycleMode === 'branch') {
            <p-select [options]="departments()" optionLabel="name" optionValue="id" [(ngModel)]="lifecycleForm.newDepartmentId" placeholder="Target Department *" styleClass="w-full" />
            <p-select [options]="courses()" optionLabel="name" optionValue="id" [(ngModel)]="lifecycleForm.newCourseId" placeholder="Target Course *" styleClass="w-full" />
            <p-select [options]="branches()" optionLabel="name" optionValue="id" [(ngModel)]="lifecycleForm.newBranchId" [showClear]="true" placeholder="Target Branch" styleClass="w-full" />
          }
          @if (lifecycleMode === 'college') {
            <input pInputText [(ngModel)]="lifecycleForm.destinationCollegeName" placeholder="Destination College Name *" class="w-full" />
            <input type="date" pInputText [(ngModel)]="lifecycleForm.date" class="w-full" />
          }
          @if (lifecycleMode === 'withdraw') {
            <input type="date" pInputText [(ngModel)]="lifecycleForm.date" class="w-full" />
          }
          @if (lifecycleMode === 'alumni') {
            <input type="date" pInputText [(ngModel)]="lifecycleForm.date" class="w-full" />
            <input pInputText [(ngModel)]="lifecycleForm.alumniEmail" placeholder="Alumni Personal Email" class="w-full" />
            <input pInputText [(ngModel)]="lifecycleForm.currentEmployer" placeholder="Current Employer / University" class="w-full" />
          }
          <textarea pTextarea rows="3" [(ngModel)]="lifecycleForm.reason" placeholder="Reason / Official Remarks *" class="w-full"></textarea>
          <div class="flex justify-end gap-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="lifecycleModalOpen = false" />
            <p-button label="Confirm Transition" icon="pi pi-check" [loading]="saving()" (onClick)="submitLifecycleAction()" />
          </div>
        </div>
      </p-dialog>

      <!-- Course Marks Modal -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="marksModalOpen" header="Update Course Attendance & Marks" [modal]="true" [style]="{ width: '28rem', maxWidth: '94vw' }">
        <div class="space-y-3">
          <p-select [options]="['Registered', 'Approved', 'Completed', 'Dropped']" [(ngModel)]="marksForm.status" styleClass="w-full" />
          <input type="number" pInputText [(ngModel)]="marksForm.attendancePercentage" placeholder="Attendance %" class="w-full" />
          <div class="grid grid-cols-2 gap-2">
            <input type="number" pInputText [(ngModel)]="marksForm.internalMarks" placeholder="Internal Marks" class="w-full" />
            <input type="number" pInputText [(ngModel)]="marksForm.externalMarks" placeholder="External Marks" class="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-2">
            <input pInputText [(ngModel)]="marksForm.letterGrade" placeholder="Grade (A+, A, B+)" class="w-full" />
            <input type="number" pInputText [(ngModel)]="marksForm.gradePoints" placeholder="Grade Points (0-10)" class="w-full" />
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="marksModalOpen = false" />
            <p-button label="Save Grades" icon="pi pi-check" [loading]="saving()" (onClick)="saveMarks()" />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class StudentProfilePage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly studentsApi = inject(StudentsApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);
  protected readonly officialDocs = inject(OfficialDocumentService);

  private studentId = '';
  protected activeTab = 'personal';
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly student = signal<StudentDetail | null>(null);
  protected readonly semesterRegs = signal<StudentSemesterRegistration[]>([]);
  protected readonly courseRegs = signal<StudentCourseRegistration[]>([]);
  protected readonly lifecycleEvents = signal<StudentLifecycleEvent[]>([]);
  protected readonly disciplinary = signal<StudentDisciplinaryRecord[]>([]);
  protected readonly communications = signal<StudentCommunication[]>([]);
  protected readonly feeSummary = signal<StudentFeeSummary | null>(null);
  protected readonly libraryLoans = signal<StudentLibraryLoan[]>([]);

  protected readonly departments = signal<Department[]>([]);
  protected readonly courses = signal<Course[]>([]);
  protected readonly branches = signal<Branch[]>([]);
  protected readonly academicYears = signal<AcademicYear[]>([]);
  protected readonly semesters = signal<Semester[]>([]);
  protected readonly sections = signal<Section[]>([]);
  protected readonly subjects = signal<Subject[]>([]);

  protected personalForm = {
    firstName: '',
    lastName: '',
    phoneNumber: '',
    bloodGroup: '',
    addressLine1: '',
    city: '',
    state: '',
    country: ''
  };

  protected servicesForm = {
    isHostelResident: false,
    hostelBlockName: '',
    hostelRoomNumber: '',
    hostelWardenName: '',
    hostelWardenPhone: '',
    usesTransport: false,
    transportRouteName: '',
    transportBusNumber: '',
    transportPickupStop: '',
    transportPassNumber: ''
  };

  protected readonly guardianRelations: GuardianRelationship[] = [
    'Father',
    'Mother',
    'LegalGuardian',
    'Spouse',
    'Sibling',
    'Other'
  ];

  protected newGuardian: {
    fullName: string;
    relationship: GuardianRelationship;
    phoneNumber: string;
  } = { fullName: '', relationship: 'Father', phoneNumber: '' };

  protected newEmergency = { contactName: '', relationship: 'Uncle', primaryPhone: '' };
  protected newHistory = { qualificationLevel: '', institutionName: '', passingYear: 2026, percentageOrGpa: 85 };

  protected newSemReg = { academicYearId: '', semesterId: '', yearOfStudy: 1 };
  protected newCourseReg = { semesterId: '', subjectId: '' };
  protected docForm = { category: 'Identity', name: 'Government ID' };

  protected readonly commChannels: CommunicationChannel[] = [
    'PortalNotification',
    'Email',
    'Sms',
    'Phone',
    'InPerson'
  ];
  protected commForm: { channel: CommunicationChannel; subject: string; messageBody: string } = {
    channel: 'PortalNotification',
    subject: '',
    messageBody: ''
  };

  protected feeForm = { feeCode: '', title: '', amount: 500 };
  protected bookForm = { bookCode: '', bookTitle: '', author: '' };

  protected lifecycleModalOpen = false;
  protected lifecycleMode: 'promote' | 'branch' | 'college' | 'suspend' | 'reinstate' | 'withdraw' | 'alumni' = 'promote';
  protected lifecycleForm = {
    targetAcademicYearId: '',
    targetSemesterId: null as string | null,
    targetYearOfStudy: 2,
    newDepartmentId: '',
    newCourseId: '',
    newBranchId: null as string | null,
    destinationCollegeName: '',
    date: new Date().toISOString().slice(0, 10),
    alumniEmail: '',
    currentEmployer: '',
    reason: ''
  };

  protected marksModalOpen = false;
  private editingCourseRegId = '';
  protected marksForm: {
    status: RegistrationStatus;
    attendancePercentage: number | null;
    internalMarks: number | null;
    externalMarks: number | null;
    letterGrade: string;
    gradePoints: number | null;
  } = {
    status: 'Completed',
    attendancePercentage: 90,
    internalMarks: 35,
    externalMarks: 52,
    letterGrade: 'A',
    gradePoints: 9
  };

  async ngOnInit(): Promise<void> {
    this.studentId = this.route.snapshot.paramMap.get('studentId') ?? '';
    await this.context.ensureInitialized();
    await this.loadProfile();
  }

  async loadProfile(): Promise<void> {
    if (!this.studentId) return;
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();

    try {
      const detail = await firstValueFrom(this.studentsApi.getStudentDetail(this.studentId, collegeId));
      this.student.set(detail);
      const effCollegeId = detail.tenantId;

      this.personalForm = {
        firstName: detail.firstName,
        lastName: detail.lastName,
        phoneNumber: detail.phoneNumber,
        bloodGroup: detail.bloodGroup ?? '',
        addressLine1: detail.addressLine1,
        city: detail.city,
        state: detail.state,
        country: detail.country
      };
      this.servicesForm = {
        isHostelResident: detail.isHostelResident,
        hostelBlockName: detail.hostelBlockName ?? '',
        hostelRoomNumber: detail.hostelRoomNumber ?? '',
        hostelWardenName: detail.hostelWardenName ?? '',
        hostelWardenPhone: detail.hostelWardenPhone ?? '',
        usesTransport: detail.usesTransport,
        transportRouteName: detail.transportRouteName ?? '',
        transportBusNumber: detail.transportBusNumber ?? '',
        transportPickupStop: detail.transportPickupStop ?? '',
        transportPassNumber: detail.transportPassNumber ?? ''
      };

      const [semR, crsR, ev, dsc, com, fees, lib, depts, crs, br, ay, sem, sec, sub] = await Promise.all([
        firstValueFrom(this.studentsApi.getSemesterRegistrations(this.studentId, effCollegeId)),
        firstValueFrom(this.studentsApi.getCourseRegistrations(this.studentId, effCollegeId)),
        firstValueFrom(this.studentsApi.getLifecycleEvents(this.studentId, effCollegeId)),
        firstValueFrom(this.studentsApi.getDisciplinaryRecords({ collegeId: effCollegeId, studentId: this.studentId, pageSize: 50 })),
        firstValueFrom(this.studentsApi.getCommunications(this.studentId, effCollegeId)),
        firstValueFrom(this.studentsApi.getStudentFees(this.studentId, effCollegeId)),
        firstValueFrom(this.studentsApi.getStudentLibraryLoans(this.studentId, effCollegeId)),
        firstValueFrom(this.adminApi.getDepartments({ collegeId: effCollegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getCourses({ collegeId: effCollegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getBranches({ collegeId: effCollegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getAcademicYears({ collegeId: effCollegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getSemesters({ collegeId: effCollegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getSections({ collegeId: effCollegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getSubjects({ collegeId: effCollegeId, pageNumber: 1, pageSize: 100 }))
      ]);

      this.semesterRegs.set(semR);
      this.courseRegs.set(crsR);
      this.lifecycleEvents.set(ev);
      this.disciplinary.set(dsc.items);
      this.communications.set(com);
      this.feeSummary.set(fees);
      this.libraryLoans.set(lib);
      this.departments.set(depts.items);
      this.courses.set(crs.items);
      this.branches.set(br.items);
      this.academicYears.set(ay.items);
      this.semesters.set(sem.items);
      this.sections.set(sec.items);
      this.subjects.set(sub.items);

      this.newSemReg.academicYearId = detail.academicYearId;
      this.newSemReg.semesterId = sem.items[0]?.id ?? '';
      this.newSemReg.yearOfStudy = detail.currentYearOfStudy;
      this.newCourseReg.semesterId = sem.items[0]?.id ?? '';
      this.newCourseReg.subjectId = sub.items[0]?.id ?? '';
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async savePersonal(): Promise<void> {
    const st = this.student();
    if (!st) return;
    this.saving.set(true);
    try {
      await firstValueFrom(
        this.studentsApi.updatePersonalInfo(st.id, {
          collegeId: st.tenantId,
          firstName: this.personalForm.firstName,
          middleName: st.middleName,
          lastName: this.personalForm.lastName,
          phoneNumber: this.personalForm.phoneNumber,
          alternatePhone: st.alternatePhone,
          dateOfBirth: st.dateOfBirth,
          gender: st.gender,
          bloodGroup: this.personalForm.bloodGroup || null,
          nationality: st.nationality,
          reservationCategory: st.reservationCategory,
          addressLine1: this.personalForm.addressLine1,
          addressLine2: st.addressLine2,
          city: this.personalForm.city,
          state: this.personalForm.state,
          country: this.personalForm.country,
          postalCode: st.postalCode,
          photoUrl: st.photoUrl
        })
      );
      this.toast.success('Profile saved', 'Personal details updated.');
      await this.loadProfile();
    } catch (err) {
      this.toast.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async saveServices(): Promise<void> {
    const st = this.student();
    if (!st) return;
    this.saving.set(true);
    try {
      await firstValueFrom(
        this.studentsApi.updateCampusServices(st.id, {
          collegeId: st.tenantId,
          isHostelResident: this.servicesForm.isHostelResident,
          hostelBlockName: this.servicesForm.hostelBlockName || null,
          hostelRoomNumber: this.servicesForm.hostelRoomNumber || null,
          hostelWardenName: this.servicesForm.hostelWardenName || null,
          hostelWardenPhone: this.servicesForm.hostelWardenPhone || null,
          hostelFeeStatus: 'Active',
          usesTransport: this.servicesForm.usesTransport,
          transportRouteName: this.servicesForm.transportRouteName || null,
          transportBusNumber: this.servicesForm.transportBusNumber || null,
          transportPickupStop: this.servicesForm.transportPickupStop || null,
          transportPassNumber: this.servicesForm.transportPassNumber || null
        })
      );
      this.toast.success('Campus services updated', 'Hostel and transport settings saved.');
      await this.loadProfile();
    } catch (err) {
      this.toast.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async addGuardian(): Promise<void> {
    const st = this.student();
    if (!st) return;
    await firstValueFrom(
      this.studentsApi.upsertGuardian(st.id, {
        collegeId: st.tenantId,
        fullName: this.newGuardian.fullName,
        relationship: this.newGuardian.relationship,
        phoneNumber: this.newGuardian.phoneNumber,
        isPrimaryGuardian: st.guardians.length === 0,
        receivesPortalNotifications: true
      })
    );
    this.newGuardian.fullName = '';
    this.newGuardian.phoneNumber = '';
    await this.loadProfile();
  }

  async removeGuardian(id: string): Promise<void> {
    const st = this.student();
    if (!st) return;
    await firstValueFrom(this.studentsApi.deleteGuardian(st.id, id, st.tenantId));
    await this.loadProfile();
  }

  async addEmergencyContact(): Promise<void> {
    const st = this.student();
    if (!st) return;
    await firstValueFrom(
      this.studentsApi.upsertEmergencyContact(st.id, {
        collegeId: st.tenantId,
        contactName: this.newEmergency.contactName,
        relationship: this.newEmergency.relationship,
        primaryPhone: this.newEmergency.primaryPhone,
        priorityOrder: st.emergencyContacts.length + 1
      })
    );
    this.newEmergency.contactName = '';
    this.newEmergency.primaryPhone = '';
    await this.loadProfile();
  }

  async removeEmergencyContact(id: string): Promise<void> {
    const st = this.student();
    if (!st) return;
    await firstValueFrom(this.studentsApi.deleteEmergencyContact(st.id, id, st.tenantId));
    await this.loadProfile();
  }

  async addAcademicHistory(): Promise<void> {
    const st = this.student();
    if (!st) return;
    await firstValueFrom(
      this.studentsApi.upsertAcademicHistory(st.id, {
        collegeId: st.tenantId,
        qualificationLevel: this.newHistory.qualificationLevel,
        institutionName: this.newHistory.institutionName,
        passingYear: Number(this.newHistory.passingYear),
        percentageOrGpa: Number(this.newHistory.percentageOrGpa)
      })
    );
    this.newHistory.qualificationLevel = '';
    this.newHistory.institutionName = '';
    await this.loadProfile();
  }

  async removeAcademicHistory(id: string): Promise<void> {
    const st = this.student();
    if (!st) return;
    await firstValueFrom(this.studentsApi.deleteAcademicHistory(st.id, id, st.tenantId));
    await this.loadProfile();
  }

  async registerSemester(): Promise<void> {
    const st = this.student();
    if (!st) return;
    try {
      await firstValueFrom(
        this.studentsApi.registerSemester(st.id, {
          collegeId: st.tenantId,
          academicYearId: this.newSemReg.academicYearId,
          semesterId: this.newSemReg.semesterId,
          sectionId: st.sectionId,
          yearOfStudy: Number(this.newSemReg.yearOfStudy)
        })
      );
      this.toast.success('Semester registered', 'Enrollment term added.');
      await this.loadProfile();
    } catch (err) {
      this.toast.error('Registration failed', parseApiError(err).detail);
    }
  }

  async registerCourse(): Promise<void> {
    const st = this.student();
    if (!st) return;
    try {
      await firstValueFrom(
        this.studentsApi.registerCourse(st.id, {
          collegeId: st.tenantId,
          academicYearId: this.newSemReg.academicYearId || st.academicYearId,
          semesterId: this.newCourseReg.semesterId,
          subjectId: this.newCourseReg.subjectId,
          sectionId: st.sectionId,
          isRepeatAttempt: false
        })
      );
      this.toast.success('Subject registered', 'Course added to semester schedule.');
      await this.loadProfile();
    } catch (err) {
      this.toast.error('Subject registration failed', parseApiError(err).detail);
    }
  }

  openMarksModal(cr: StudentCourseRegistration): void {
    this.editingCourseRegId = cr.id;
    this.marksForm = {
      status: cr.status,
      attendancePercentage: cr.attendancePercentage ?? 90,
      internalMarks: cr.internalMarks ?? 35,
      externalMarks: cr.externalMarks ?? 52,
      letterGrade: cr.letterGrade ?? 'A',
      gradePoints: cr.gradePoints ?? 9
    };
    this.marksModalOpen = true;
  }

  async saveMarks(): Promise<void> {
    const st = this.student();
    if (!st) return;
    this.saving.set(true);
    try {
      await firstValueFrom(
        this.studentsApi.updateCourseAcademics(this.editingCourseRegId, {
          collegeId: st.tenantId,
          status: this.marksForm.status,
          attendancePercentage: this.marksForm.attendancePercentage,
          internalMarks: this.marksForm.internalMarks,
          externalMarks: this.marksForm.externalMarks,
          letterGrade: this.marksForm.letterGrade || null,
          gradePoints: this.marksForm.gradePoints
        })
      );
      this.marksModalOpen = false;
      this.toast.success('Grades saved', 'CGPA and attendance automatically recalculated.');
      await this.loadProfile();
    } catch (err) {
      this.toast.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async uploadDocument(event: Event): Promise<void> {
    const st = this.student();
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!st || !file) return;
    try {
      await firstValueFrom(
        this.studentsApi.uploadDocument(st.id, st.tenantId, this.docForm.category, this.docForm.name, file)
      );
      this.toast.success('Document uploaded', file.name);
      await this.loadProfile();
    } catch (err) {
      this.toast.error('Upload failed', parseApiError(err).detail);
    }
  }

  async verifyDocument(doc: StudentDocument): Promise<void> {
    const st = this.student();
    if (!st) return;
    await firstValueFrom(this.studentsApi.verifyDocument(doc.id, st.tenantId, 'Verified', 'Verified by office'));
    await this.loadProfile();
  }

  async downloadDocument(doc: StudentDocument): Promise<void> {
    const st = this.student();
    if (!st) return;
    const blob = await firstValueFrom(this.studentsApi.downloadDocument(doc.id, st.tenantId));
    this.adminApi.downloadBlob(blob, doc.fileName);
  }

  async issueIdCard(): Promise<void> {
    const st = this.student();
    if (!st) return;
    try {
      const card = await firstValueFrom(this.studentsApi.issueIdCard(st.id, st.tenantId));
      this.toast.success('ID Card issued', card.cardNumber);
      await this.loadProfile();
    } catch (err) {
      this.toast.error('Issue failed', parseApiError(err).detail);
    }
  }

  async sendCommunication(): Promise<void> {
    const st = this.student();
    if (!st) return;
    await firstValueFrom(
      this.studentsApi.sendCommunication(st.id, {
        collegeId: st.tenantId,
        channel: this.commForm.channel,
        subject: this.commForm.subject,
        messageBody: this.commForm.messageBody
      })
    );
    this.commForm.subject = '';
    this.commForm.messageBody = '';
    this.toast.success('Notification sent', 'Recorded in student communication log.');
    await this.loadProfile();
  }

  async createFeeItem(): Promise<void> {
    const st = this.student();
    if (!st) return;
    await firstValueFrom(
      this.studentsApi.createFeeItem(st.id, {
        collegeId: st.tenantId,
        academicYearId: st.academicYearId,
        semesterId: st.currentSemesterId,
        feeCode: this.feeForm.feeCode,
        title: this.feeForm.title,
        category: 'Tuition',
        amount: Number(this.feeForm.amount),
        dueDate: new Date().toISOString().slice(0, 10)
      })
    );
    this.feeForm = { feeCode: '', title: '', amount: 500 };
    await this.loadProfile();
  }

  async recordFullPayment(feeItemId: string, balanceAmount: number): Promise<void> {
    const st = this.student();
    if (!st) return;
    const pay = await firstValueFrom(
      this.studentsApi.recordFeePayment(st.id, {
        collegeId: st.tenantId,
        feeItemId,
        amount: balanceAmount,
        paymentMethod: 'Online',
        transactionReference: 'TXN-' + Date.now()
      })
    );
    this.toast.success('Payment posted', pay.receiptNumber);
    await this.loadProfile();
  }

  async issueBook(): Promise<void> {
    const st = this.student();
    if (!st) return;
    await firstValueFrom(
      this.studentsApi.createLibraryLoan(st.id, {
        collegeId: st.tenantId,
        bookCode: this.bookForm.bookCode,
        bookTitle: this.bookForm.bookTitle,
        author: this.bookForm.author
      })
    );
    this.bookForm = { bookCode: '', bookTitle: '', author: '' };
    await this.loadProfile();
  }

  async returnBook(loanId: string): Promise<void> {
    const st = this.student();
    if (!st) return;
    await firstValueFrom(this.studentsApi.returnLibraryLoan(loanId, { collegeId: st.tenantId, fineAmount: 0 }));
    await this.loadProfile();
  }

  openLifecycleModal(mode: typeof this.lifecycleMode): void {
    const st = this.student();
    if (!st) return;
    this.lifecycleMode = mode;
    this.lifecycleForm = {
      targetAcademicYearId: st.academicYearId,
      targetSemesterId: st.currentSemesterId ?? null,
      targetYearOfStudy: st.currentYearOfStudy + 1,
      newDepartmentId: st.departmentId ?? this.departments()[0]?.id ?? '',
      newCourseId: st.courseId,
      newBranchId: st.branchId ?? null,
      destinationCollegeName: '',
      date: new Date().toISOString().slice(0, 10),
      alumniEmail: st.email,
      currentEmployer: '',
      reason: ''
    };
    this.lifecycleModalOpen = true;
  }

  lifecycleModalTitle(): string {
    switch (this.lifecycleMode) {
      case 'promote': return 'Promote Student to Next Term';
      case 'branch': return 'Transfer Branch / Program';
      case 'college': return 'Transfer to Another College';
      case 'suspend': return 'Suspend Student Enrollment';
      case 'reinstate': return 'Reinstate Student to Active Status';
      case 'withdraw': return 'Withdraw Student';
      case 'alumni': return 'Convert Student to Alumni';
    }
  }

  async submitLifecycleAction(): Promise<void> {
    const st = this.student();
    if (!st) return;
    this.saving.set(true);
    try {
      switch (this.lifecycleMode) {
        case 'promote':
          await firstValueFrom(
            this.studentsApi.promoteStudent(st.id, {
              collegeId: st.tenantId,
              targetAcademicYearId: this.lifecycleForm.targetAcademicYearId,
              targetSemesterId: this.lifecycleForm.targetSemesterId,
              targetYearOfStudy: Number(this.lifecycleForm.targetYearOfStudy),
              remarks: this.lifecycleForm.reason || 'Promoted'
            })
          );
          break;
        case 'branch':
          await firstValueFrom(
            this.studentsApi.transferBranch(st.id, {
              collegeId: st.tenantId,
              newDepartmentId: this.lifecycleForm.newDepartmentId,
              newCourseId: this.lifecycleForm.newCourseId,
              newBranchId: this.lifecycleForm.newBranchId,
              reason: this.lifecycleForm.reason
            })
          );
          break;
        case 'college':
          await firstValueFrom(
            this.studentsApi.transferCollege(st.id, {
              collegeId: st.tenantId,
              destinationCollegeName: this.lifecycleForm.destinationCollegeName,
              transferDate: this.lifecycleForm.date,
              reason: this.lifecycleForm.reason
            })
          );
          break;
        case 'suspend':
          await firstValueFrom(
            this.studentsApi.suspendStudent(st.id, {
              collegeId: st.tenantId,
              reason: this.lifecycleForm.reason
            })
          );
          break;
        case 'reinstate':
          await firstValueFrom(
            this.studentsApi.reinstateStudent(st.id, {
              collegeId: st.tenantId,
              remarks: this.lifecycleForm.reason || 'Reinstated'
            })
          );
          break;
        case 'withdraw':
          await firstValueFrom(
            this.studentsApi.withdrawStudent(st.id, {
              collegeId: st.tenantId,
              withdrawalDate: this.lifecycleForm.date,
              reason: this.lifecycleForm.reason
            })
          );
          break;
        case 'alumni':
          await firstValueFrom(
            this.studentsApi.convertToAlumni(st.id, {
              collegeId: st.tenantId,
              graduationDate: this.lifecycleForm.date,
              alumniEmail: this.lifecycleForm.alumniEmail || null,
              currentEmployer: this.lifecycleForm.currentEmployer || null,
              remarks: this.lifecycleForm.reason || 'Graduated'
            })
          );
          break;
      }

      this.lifecycleModalOpen = false;
      this.toast.success('Lifecycle updated', 'Transition saved and audited.');
      await this.loadProfile();
    } catch (err) {
      this.toast.error('Transition failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  statusTone(status: StudentStatus): BadgeTone {
    switch (status) {
      case 'Active': return 'success';
      case 'OnLeave': return 'info';
      case 'Suspended': return 'warning';
      case 'Withdrawn':
      case 'TransferredOut': return 'danger';
      case 'Alumni': return 'neutral';
    }
  }
}
