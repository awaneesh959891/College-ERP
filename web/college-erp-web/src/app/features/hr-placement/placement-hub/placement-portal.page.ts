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
import { HrPlacementApiService } from '@core/hr-placement/hr-placement-api.service';
import {
  AlumniPlacementRecordDto,
  CompanyTier,
  InterviewMode,
  InterviewOutcome,
  OfferLetterStatus,
  OpportunityType,
  PlacementApplicationDto,
  PlacementApplicationStatus,
  PlacementCompanyDto,
  PlacementDriveDto,
  PlacementInterviewScheduleDto,
  PlacementOfferLetterDto,
  PlacementStatisticsDto,
  StudentInternshipDto,
  StudentResumeDto
} from '@core/hr-placement/hr-placement.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { OfficialDocumentService } from '@shared/documents/official-document.service';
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
  selector: 'app-placement-portal-page',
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
        eyebrow="Career Services • Placement Cell"
        title="Companies, Placement Drives, Offers, Internships & Alumni"
        subtitle="Manage corporate recruiters, CGPA & backlog eligibility rules, student resume vaults, interview schedules, offer acceptance, internships, and alumni career tracking."
      >
        <div class="flex flex-wrap items-center gap-2">
          @if (canReadStaff()) {
            <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportExcel()" />
          }
          @if (canManage()) {
            <p-button label="Register Company" icon="pi pi-building" severity="secondary" [outlined]="true" size="small" (onClick)="openCompanyDialog()" />
            <p-button label="Launch Drive" icon="pi pi-briefcase" size="small" (onClick)="openDriveDialog()" />
          }
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && !stats() && drives().length === 0) {
        <app-skeleton-loader [rows]="5" />
      } @else {
        @if (stats(); as st) {
          <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <app-metric-card
              label="Placement Rate"
              [value]="st.placementRatePercent + '%'"
              [hint]="st.offersAcceptedCount + ' accepted of ' + st.offersIssuedCount + ' offers'"
              icon="pi pi-chart-line"
            />
            <app-metric-card
              label="Active Companies &amp; Drives"
              [value]="st.totalCompanies + ' / ' + st.openDrivesCount"
              [hint]="st.totalApplications + ' total applications'"
              icon="pi pi-building"
            />
            <app-metric-card
              label="Avg / Highest CTC"
              [value]="st.averagePackageCtc + ' / ' + st.highestPackageCtc"
              [hint]="st.collegeName"
              icon="pi pi-wallet"
            />
            <app-metric-card
              label="Internships &amp; Alumni"
              [value]="st.activeInternshipsCount + ' / ' + st.alumniRecordsCount"
              hint="Active interns · tracked alumni"
              icon="pi pi-graduation-cap"
            />
          </div>

          @if (companyOfferBars().length > 0) {
            <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
              <h2 class="text-sm font-semibold m-0">Hiring Activity by Company</h2>
              <app-bar-chart [data]="companyOfferBars()" ariaLabel="Placement offers by company" />
            </section>
          }
        }

        <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs">
          <p-tabs value="0">
            <p-tablist>
              <p-tab value="0">Drives &amp; Applications ({{ drives().length }})</p-tab>
              @if (canReadStaff()) {
                <p-tab value="1">Companies &amp; Recruiters ({{ companies().length }})</p-tab>
              }
              <p-tab [value]="canReadStaff() ? '2' : '1'">Resumes &amp; Interviews</p-tab>
              <p-tab [value]="canReadStaff() ? '3' : '2'">Offers ({{ offers().length }})</p-tab>
              <p-tab [value]="canReadStaff() ? '4' : '3'">Internships &amp; Alumni</p-tab>
            </p-tablist>

            <p-tabpanels>
              <p-tabpanel value="0">
                <div class="space-y-6 pt-4">
                  @if (drives().length === 0) {
                    <app-empty-state title="No placement drives open" description="Launch a campus drive with minimum CGPA and backlog eligibility criteria." />
                  } @else {
                    <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                      @for (d of drives(); track d.id) {
                        <div class="rounded-xl border border-[var(--border-subtle)] p-4 space-y-2">
                          <div class="flex items-start justify-between gap-2">
                            <div>
                              <div class="font-semibold">{{ d.title }}</div>
                              <div class="text-xs text-[var(--text-muted)]">{{ d.companyName }} &bull; {{ d.jobRole }} &bull; {{ d.location }}</div>
                            </div>
                            <app-status-badge [label]="d.status" tone="info" />
                          </div>
                          <div class="text-xs font-mono-code">CTC {{ d.packageCtcMin }}&ndash;{{ d.packageCtcMax }} {{ d.currencyCode }} &bull; Min CGPA {{ d.minimumCgpa }} &bull; Max Backlogs {{ d.maxActiveBacklogs }}</div>
                          <div class="flex items-center justify-between pt-1">
                            <span class="text-xs text-[var(--text-muted)]">{{ d.applicationsCount }} applications &bull; {{ d.offersIssuedCount }} offers</span>
                            <p-button label="Apply" icon="pi pi-send" size="small" (onClick)="openApplyDialog(d)" />
                          </div>
                        </div>
                      }
                    </div>
                  }

                  @if (applications().length > 0) {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm text-left border-collapse">
                        <thead>
                          <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                            <th class="py-2 pr-4">Application #</th>
                            <th class="py-2 pr-4">Candidate</th>
                            <th class="py-2 pr-4">Drive &amp; Company</th>
                            <th class="py-2 pr-4">Stage / Status</th>
                            <th class="py-2 text-right">Actions</th>
                          </tr>
                        </thead>
                        <tbody class="divide-y divide-[var(--border-subtle)]">
                          @for (a of applications(); track a.id) {
                            <tr>
                              <td class="py-3 pr-4 font-mono-code text-xs">{{ a.applicationNumber }}</td>
                              <td class="py-3 pr-4">
                                <div class="font-medium">{{ a.studentName }}</div>
                                <div class="text-xs font-mono-code text-[var(--text-muted)]">CGPA {{ a.studentCgpaSnapshot }} &bull; Backlogs {{ a.activeBacklogsSnapshot }}</div>
                              </td>
                              <td class="py-3 pr-4 text-xs">{{ a.driveTitle }} &bull; {{ a.companyName }}</td>
                              <td class="py-3 pr-4"><app-status-badge [label]="a.currentStage + ' · ' + a.status" [tone]="appTone(a.status)" /></td>
                              <td class="py-3 text-right">
                                @if (canManage() && a.status !== 'Rejected' && a.status !== 'Withdrawn') {
                                  <div class="flex justify-end gap-1.5">
                                    <p-button label="Shortlist" size="small" severity="secondary" [outlined]="true" (onClick)="shortlistApp(a)" />
                                    <p-button label="Schedule Round" size="small" severity="secondary" [outlined]="true" (onClick)="openInterviewDialog(a)" />
                                    <p-button label="Issue Offer" size="small" (onClick)="openOfferDialog(a)" />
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

              @if (canReadStaff()) {
                <p-tabpanel value="1">
                  <div class="space-y-4 pt-4">
                    @if (companies().length === 0) {
                      <app-empty-state title="No corporate partners registered" description="Register hiring companies and recruiter points of contact." />
                    } @else {
                      <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                        @for (c of companies(); track c.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-4 space-y-2">
                            <div class="flex items-start justify-between">
                              <div>
                                <div class="font-semibold">{{ c.name }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ c.code }})</span></div>
                                <div class="text-xs text-[var(--text-muted)]">{{ c.industry }} &bull; {{ c.headquartersCity || 'Global' }}</div>
                              </div>
                              <app-status-badge [label]="c.tier" tone="info" />
                            </div>
                            <div class="text-xs text-[var(--text-muted)]">{{ c.recruiters.length }} recruiter(s)</div>
                            @if (canManage()) {
                              <p-button label="Add Recruiter" icon="pi pi-user-plus" size="small" severity="secondary" [outlined]="true" (onClick)="openRecruiterDialog(c)" />
                            }
                          </div>
                        }
                      </div>
                    }
                  </div>
                </p-tabpanel>
              }

              <p-tabpanel [value]="canReadStaff() ? '2' : '1'">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                  <div class="space-y-3">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0">Student Resumes ({{ resumes().length }})</h3>
                      <p-button label="Upload Resume" icon="pi pi-upload" size="small" (onClick)="openResumeDialog()" />
                    </div>
                    @if (resumes().length === 0) {
                      <app-empty-state title="No resumes uploaded" description="Upload PDF resumes for placement applications." />
                    } @else {
                      <div class="space-y-2">
                        @for (r of resumes(); track r.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-2 text-xs">
                            <div>
                              <div class="font-medium text-sm">{{ r.title }} &bull; {{ r.studentName }}</div>
                              <div class="font-mono-code text-[var(--text-muted)]">{{ r.fileName }} @if (r.skillsCsv) { &bull; {{ r.skillsCsv }} }</div>
                            </div>
                            <p-button label="Download" icon="pi pi-download" size="small" severity="secondary" [text]="true" (onClick)="downloadResume(r)" />
                          </div>
                        }
                      </div>
                    }
                  </div>

                  <div class="space-y-3">
                    <h3 class="text-sm font-semibold m-0">Interview Schedules ({{ interviews().length }})</h3>
                    @if (interviews().length === 0) {
                      <app-empty-state title="No interviews scheduled" description="Schedule candidate interview rounds from any submitted application." />
                    } @else {
                      <div class="space-y-2">
                        @for (iv of interviews(); track iv.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-2">
                            <div class="text-xs">
                              <div class="font-medium text-sm">{{ iv.studentName }} &bull; {{ iv.roundName }} (Round {{ iv.roundNumber }})</div>
                              <div class="text-[var(--text-muted)]">{{ iv.driveTitle }} &bull; {{ iv.scheduledStartUtc | date:'short' }} &bull; {{ iv.mode }}</div>
                            </div>
                            <div class="flex items-center gap-1.5">
                              <app-status-badge [label]="iv.outcome" [tone]="iv.outcome === 'Passed' ? 'success' : iv.outcome === 'Failed' ? 'danger' : 'info'" />
                              @if (canManage() && iv.outcome === 'Pending') {
                                <p-button label="Pass" size="small" (onClick)="markInterviewPassed(iv)" />
                              }
                            </div>
                          </div>
                        }
                      </div>
                    }
                  </div>
                </div>
              </p-tabpanel>

              <p-tabpanel [value]="canReadStaff() ? '3' : '2'">
                <div class="space-y-4 pt-4">
                  @if (offers().length === 0) {
                    <app-empty-state title="No offer letters issued" description="Issue formal offer letters to selected candidates for online acceptance tracking." />
                  } @else {
                    <div class="overflow-x-auto">
                      <table class="w-full text-sm text-left border-collapse">
                        <thead>
                          <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                            <th class="py-2 pr-4">Offer #</th>
                            <th class="py-2 pr-4">Student &amp; Company</th>
                            <th class="py-2 pr-4 text-right">Package CTC</th>
                            <th class="py-2 pr-4">Status</th>
                            <th class="py-2 text-right">Response</th>
                          </tr>
                        </thead>
                        <tbody class="divide-y divide-[var(--border-subtle)]">
                          @for (o of offers(); track o.id) {
                            <tr>
                              <td class="py-3 pr-4 font-mono-code text-xs">{{ o.offerNumber }}</td>
                              <td class="py-3 pr-4">
                                <div class="font-medium">{{ o.studentName }} &rarr; {{ o.companyName }}</div>
                                <div class="text-xs text-[var(--text-muted)]">{{ o.jobTitle }}</div>
                              </td>
                              <td class="py-3 pr-4 text-right font-mono-code">{{ o.annualPackageCtc }} {{ o.currencyCode }}</td>
                              <td class="py-3 pr-4"><app-status-badge [label]="o.status" [tone]="offerTone(o.status)" /></td>
                              <td class="py-3 text-right">
                                <div class="flex justify-end gap-1.5">
                                  <p-button label="Offer Letter" icon="pi pi-file-pdf" size="small" severity="secondary" [outlined]="true" (onClick)="officialDocs.openPlacementOfferLetter(o)" />
                                  @if (o.status === 'Issued') {
                                    <p-button label="Accept" size="small" [loading]="submitting()" (onClick)="respondOffer(o, true)" />
                                    <p-button label="Decline" size="small" severity="danger" [text]="true" [loading]="submitting()" (onClick)="respondOffer(o, false)" />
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

              <p-tabpanel [value]="canReadStaff() ? '4' : '3'">
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                  <div class="space-y-3">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0">Internships ({{ internships().length }})</h3>
                      @if (canManage()) {
                        <p-button label="Add Internship" icon="pi pi-plus" size="small" (onClick)="openInternshipDialog()" />
                      }
                    </div>
                    @if (internships().length === 0) {
                      <app-empty-state title="No internships tracked" description="Track active student internships and stipend stipends." />
                    } @else {
                      <div class="space-y-2">
                        @for (inRec of internships(); track inRec.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-2 text-xs">
                            <div>
                              <div class="font-medium text-sm">{{ inRec.studentName }} &bull; {{ inRec.companyName }}</div>
                              <div class="text-[var(--text-muted)]">{{ inRec.roleTitle }} &bull; {{ inRec.monthlyStipend }} {{ inRec.currencyCode }}/mo</div>
                            </div>
                            <app-status-badge [label]="inRec.status" [tone]="inRec.status === 'ConvertedToFullTime' ? 'success' : 'info'" />
                          </div>
                        }
                      </div>
                    }
                  </div>

                  <div class="space-y-3">
                    <div class="flex items-center justify-between">
                      <h3 class="text-sm font-semibold m-0">Alumni Career Tracking ({{ alumniRecords().length }})</h3>
                      @if (canManage()) {
                        <p-button label="Record Alumni" icon="pi pi-plus" size="small" (onClick)="openAlumniDialog()" />
                      }
                    </div>
                    @if (alumniRecords().length === 0) {
                      <app-empty-state title="No alumni placements recorded" description="Record graduate placements or higher studies admissions." />
                    } @else {
                      <div class="space-y-2">
                        @for (al of alumniRecords(); track al.id) {
                          <div class="rounded-xl border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-2 text-xs">
                            <div>
                              <div class="font-medium text-sm">{{ al.studentName }} ({{ al.graduationYear }})</div>
                              <div class="text-[var(--text-muted)]">{{ al.companyName }} &bull; {{ al.jobTitle }}</div>
                            </div>
                            <app-status-badge [label]="al.isHigherStudies ? 'Higher Studies' : 'Employed'" tone="success" />
                          </div>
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
    </div>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Register Company" [(visible)]="showCompanyDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div><label for="coCode" class="block text-xs font-medium mb-1">Code *</label><input id="coCode" pInputText class="w-full" [(ngModel)]="companyForm.code" placeholder="ACME-TECH" /></div>
          <div><label for="coTier" class="block text-xs font-medium mb-1">Tier</label><p-select inputId="coTier" class="w-full" [options]="companyTiers" optionLabel="label" optionValue="value" [(ngModel)]="companyForm.tier" /></div>
        </div>
        <div><label for="coName" class="block text-xs font-medium mb-1">Company Name *</label><input id="coName" pInputText class="w-full" [(ngModel)]="companyForm.name" /></div>
        <div class="grid grid-cols-2 gap-3">
          <div><label for="coInd" class="block text-xs font-medium mb-1">Industry *</label><input id="coInd" pInputText class="w-full" [(ngModel)]="companyForm.industry" /></div>
          <div><label for="coCity" class="block text-xs font-medium mb-1">HQ City</label><input id="coCity" pInputText class="w-full" [(ngModel)]="companyForm.headquartersCity" /></div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showCompanyDialog.set(false)" />
          <p-button label="Save Company" icon="pi pi-check" [loading]="submitting()" (onClick)="submitCompany()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Add Corporate Recruiter" [(visible)]="showRecruiterDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div><label for="recName" class="block text-xs font-medium mb-1">Full Name *</label><input id="recName" pInputText class="w-full" [(ngModel)]="recruiterForm.fullName" /></div>
        <div class="grid grid-cols-2 gap-3">
          <div><label for="recEmail" class="block text-xs font-medium mb-1">Email *</label><input id="recEmail" pInputText class="w-full" [(ngModel)]="recruiterForm.email" /></div>
          <div><label for="recPhone" class="block text-xs font-medium mb-1">Phone *</label><input id="recPhone" pInputText class="w-full" [(ngModel)]="recruiterForm.phoneNumber" /></div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showRecruiterDialog.set(false)" />
          <p-button label="Add Recruiter" icon="pi pi-check" [loading]="submitting()" (onClick)="submitRecruiter()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Launch Placement Drive" [(visible)]="showDriveDialog" [modal]="true" [style]="{ width: '34rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div><label for="drCode" class="block text-xs font-medium mb-1">Drive Code *</label><input id="drCode" pInputText class="w-full" [(ngModel)]="driveForm.driveCode" placeholder="DRV-2026-SWE" /></div>
          <div><label for="drComp" class="block text-xs font-medium mb-1">Company *</label><p-select inputId="drComp" class="w-full" [options]="companyOptions()" optionLabel="label" optionValue="value" [(ngModel)]="driveForm.companyId" /></div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div><label for="drTitle" class="block text-xs font-medium mb-1">Title *</label><input id="drTitle" pInputText class="w-full" [(ngModel)]="driveForm.title" /></div>
          <div><label for="drRole" class="block text-xs font-medium mb-1">Job Role *</label><input id="drRole" pInputText class="w-full" [(ngModel)]="driveForm.jobRole" /></div>
        </div>
        <div class="grid grid-cols-4 gap-3">
          <div><label for="drMinCtc" class="block text-xs font-medium mb-1">Min CTC</label><input id="drMinCtc" pInputText type="number" class="w-full" [(ngModel)]="driveForm.packageCtcMin" /></div>
          <div><label for="drMaxCtc" class="block text-xs font-medium mb-1">Max CTC</label><input id="drMaxCtc" pInputText type="number" class="w-full" [(ngModel)]="driveForm.packageCtcMax" /></div>
          <div><label for="drCgpa" class="block text-xs font-medium mb-1">Min CGPA</label><input id="drCgpa" pInputText type="number" step="0.1" class="w-full" [(ngModel)]="driveForm.minimumCgpa" /></div>
          <div><label for="drBacklogs" class="block text-xs font-medium mb-1">Max Backlogs</label><input id="drBacklogs" pInputText type="number" class="w-full" [(ngModel)]="driveForm.maxActiveBacklogs" /></div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showDriveDialog.set(false)" />
          <p-button label="Launch Drive" icon="pi pi-check" [loading]="submitting()" (onClick)="submitDrive()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Apply to Placement Drive" [(visible)]="showApplyDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        @if (canManage()) {
          <div>
            <label for="apStu" class="block text-xs font-medium mb-1">Student *</label>
            <p-select inputId="apStu" class="w-full" [options]="studentOptions()" optionLabel="label" optionValue="value" [(ngModel)]="applyForm.studentId" [filter]="true" />
          </div>
        }
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showApplyDialog.set(false)" />
          <p-button label="Submit Application" icon="pi pi-send" [loading]="submitting()" (onClick)="submitApply()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Upload Student Resume" [(visible)]="showResumeDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        @if (canManage()) {
          <div><label for="rsStu" class="block text-xs font-medium mb-1">Student *</label><p-select inputId="rsStu" class="w-full" [options]="studentOptions()" optionLabel="label" optionValue="value" [(ngModel)]="resumeForm.studentId" [filter]="true" /></div>
        }
        <div><label for="rsTitle" class="block text-xs font-medium mb-1">Resume Title *</label><input id="rsTitle" pInputText class="w-full" [(ngModel)]="resumeForm.title" placeholder="SWE Backend Resume 2026" /></div>
        <div><label for="rsSkills" class="block text-xs font-medium mb-1">Skills CSV</label><input id="rsSkills" pInputText class="w-full" [(ngModel)]="resumeForm.skillsCsv" placeholder=".NET, Angular, SQL Server" /></div>
        <div><label for="rsFile" class="block text-xs font-medium mb-1">PDF File *</label><input id="rsFile" type="file" class="block w-full text-xs" (change)="onResumeFile($event)" /></div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showResumeDialog.set(false)" />
          <p-button label="Upload Resume" icon="pi pi-upload" [loading]="submitting()" (onClick)="submitResume()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Schedule Interview Round" [(visible)]="showInterviewDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div class="grid grid-cols-2 gap-3">
          <div><label for="ivRound" class="block text-xs font-medium mb-1">Round Name *</label><input id="ivRound" pInputText class="w-full" [(ngModel)]="interviewForm.roundName" placeholder="Technical Round 1" /></div>
          <div><label for="ivMode" class="block text-xs font-medium mb-1">Mode</label><p-select inputId="ivMode" class="w-full" [options]="interviewModes" optionLabel="label" optionValue="value" [(ngModel)]="interviewForm.mode" /></div>
        </div>
        <div><label for="ivLoc" class="block text-xs font-medium mb-1">Room / Meeting URL *</label><input id="ivLoc" pInputText class="w-full" [(ngModel)]="interviewForm.locationOrMeetingLink" /></div>
        <div><label for="ivPanel" class="block text-xs font-medium mb-1">Panel Members *</label><input id="ivPanel" pInputText class="w-full" [(ngModel)]="interviewForm.panelMembers" /></div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showInterviewDialog.set(false)" />
          <p-button label="Schedule" icon="pi pi-check" [loading]="submitting()" (onClick)="submitInterview()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Issue Offer Letter" [(visible)]="showOfferDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div><label for="ofTitle" class="block text-xs font-medium mb-1">Job Title *</label><input id="ofTitle" pInputText class="w-full" [(ngModel)]="offerForm.jobTitle" /></div>
        <div class="grid grid-cols-2 gap-3">
          <div><label for="ofCtc" class="block text-xs font-medium mb-1">Annual CTC</label><input id="ofCtc" pInputText type="number" class="w-full" [(ngModel)]="offerForm.annualPackageCtc" /></div>
          <div><label for="ofCurr" class="block text-xs font-medium mb-1">Currency</label><input id="ofCurr" pInputText class="w-full" [(ngModel)]="offerForm.currencyCode" /></div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showOfferDialog.set(false)" />
          <p-button label="Issue Offer" icon="pi pi-check" [loading]="submitting()" (onClick)="submitOffer()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Add Student Internship" [(visible)]="showInternshipDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div><label for="inStu" class="block text-xs font-medium mb-1">Student *</label><p-select inputId="inStu" class="w-full" [options]="studentOptions()" optionLabel="label" optionValue="value" [(ngModel)]="internshipForm.studentId" [filter]="true" /></div>
        <div class="grid grid-cols-2 gap-3">
          <div><label for="inCo" class="block text-xs font-medium mb-1">Company *</label><input id="inCo" pInputText class="w-full" [(ngModel)]="internshipForm.companyName" /></div>
          <div><label for="inRole" class="block text-xs font-medium mb-1">Role *</label><input id="inRole" pInputText class="w-full" [(ngModel)]="internshipForm.roleTitle" /></div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div><label for="inStart" class="block text-xs font-medium mb-1">Start Date</label><input id="inStart" pInputText type="date" class="w-full" [(ngModel)]="internshipForm.startDate" /></div>
          <div><label for="inStipend" class="block text-xs font-medium mb-1">Monthly Stipend</label><input id="inStipend" pInputText type="number" class="w-full" [(ngModel)]="internshipForm.monthlyStipend" /></div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showInternshipDialog.set(false)" />
          <p-button label="Save Internship" icon="pi pi-check" [loading]="submitting()" (onClick)="submitInternship()" />
        </div>
      </div>
    </p-dialog>

    <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Record Alumni Placement" [(visible)]="showAlumniDialog" [modal]="true" [style]="{ width: '28rem' }">
      <div class="space-y-4 pt-2">
        <div><label for="alStu" class="block text-xs font-medium mb-1">Student / Alumni *</label><p-select inputId="alStu" class="w-full" [options]="studentOptions()" optionLabel="label" optionValue="value" [(ngModel)]="alumniForm.studentId" [filter]="true" /></div>
        <div class="grid grid-cols-2 gap-3">
          <div><label for="alCo" class="block text-xs font-medium mb-1">Company / Org *</label><input id="alCo" pInputText class="w-full" [(ngModel)]="alumniForm.companyName" /></div>
          <div><label for="alRole" class="block text-xs font-medium mb-1">Job Title *</label><input id="alRole" pInputText class="w-full" [(ngModel)]="alumniForm.jobTitle" /></div>
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div><label for="alYear" class="block text-xs font-medium mb-1">Graduation Year</label><input id="alYear" pInputText type="number" class="w-full" [(ngModel)]="alumniForm.graduationYear" /></div>
          <div><label for="alPkg" class="block text-xs font-medium mb-1">Annual Package</label><input id="alPkg" pInputText type="number" class="w-full" [(ngModel)]="alumniForm.annualPackage" /></div>
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="showAlumniDialog.set(false)" />
          <p-button label="Record Alumni" icon="pi pi-check" [loading]="submitting()" (onClick)="submitAlumni()" />
        </div>
      </div>
    </p-dialog>
  `
})
export class PlacementPortalPage implements OnInit {
  private readonly api = inject(HrPlacementApiService);
  private readonly studentsApi = inject(StudentsApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotificationService);
  protected readonly officialDocs = inject(OfficialDocumentService);

  protected readonly companies = signal<PlacementCompanyDto[]>([]);
  protected readonly drives = signal<PlacementDriveDto[]>([]);
  protected readonly resumes = signal<StudentResumeDto[]>([]);
  protected readonly applications = signal<PlacementApplicationDto[]>([]);
  protected readonly interviews = signal<PlacementInterviewScheduleDto[]>([]);
  protected readonly offers = signal<PlacementOfferLetterDto[]>([]);
  protected readonly internships = signal<StudentInternshipDto[]>([]);
  protected readonly alumniRecords = signal<AlumniPlacementRecordDto[]>([]);
  protected readonly stats = signal<PlacementStatisticsDto | null>(null);
  protected readonly students = signal<StudentListItem[]>([]);

  protected readonly loading = signal(false);
  protected readonly submitting = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly showCompanyDialog = signal(false);
  protected readonly showRecruiterDialog = signal(false);
  protected readonly showDriveDialog = signal(false);
  protected readonly showApplyDialog = signal(false);
  protected readonly showResumeDialog = signal(false);
  protected readonly showInterviewDialog = signal(false);
  protected readonly showOfferDialog = signal(false);
  protected readonly showInternshipDialog = signal(false);
  protected readonly showAlumniDialog = signal(false);

  protected selectedCompanyForRecruiter: PlacementCompanyDto | null = null;
  protected selectedDriveForApply: PlacementDriveDto | null = null;
  protected selectedAppForAction: PlacementApplicationDto | null = null;
  protected resumeFile: File | null = null;

  protected readonly companyTiers: { label: string; value: CompanyTier }[] = [
    { label: 'Dream', value: 'Dream' },
    { label: 'Tier 1', value: 'Tier1' },
    { label: 'Tier 2', value: 'Tier2' },
    { label: 'Startup', value: 'Startup' }
  ];
  protected readonly interviewModes: { label: string; value: InterviewMode }[] = [
    { label: 'Video Call', value: 'VideoCall' },
    { label: 'In Person', value: 'InPerson' },
    { label: 'Technical Assessment', value: 'TechnicalAssessment' }
  ];

  protected companyForm = { code: '', name: '', industry: 'Technology', headquartersCity: '', tier: 'Tier1' as CompanyTier };
  protected recruiterForm = { fullName: '', designation: 'Campus Recruiter', email: '', phoneNumber: '' };
  protected driveForm = { driveCode: '', companyId: '', title: '', jobRole: '', packageCtcMin: 90000, packageCtcMax: 120000, minimumCgpa: 7.0, maxActiveBacklogs: 0 };
  protected applyForm = { studentId: '' };
  protected resumeForm = { studentId: '', title: '', skillsCsv: '' };
  protected interviewForm = { roundName: 'Technical Round 1', mode: 'VideoCall' as InterviewMode, locationOrMeetingLink: 'https://meet.example/round1', panelMembers: 'Lead Architect' };
  protected offerForm = { jobTitle: 'Software Engineer', annualPackageCtc: 850000, currencyCode: 'INR' };
  protected internshipForm = { studentId: '', companyName: '', roleTitle: '', startDate: new Date().toISOString().slice(0, 10), monthlyStipend: 1500 };
  protected alumniForm = { studentId: '', companyName: '', jobTitle: '', graduationYear: new Date().getFullYear(), annualPackage: 110000 };

  protected readonly canReadStaff = () => this.auth.hasPermission('placement.read');
  protected readonly canManage = () => this.auth.hasPermission('placement.manage');

  protected readonly companyOptions = computed(() => this.companies().map((c) => ({ label: `${c.name} (${c.code})`, value: c.id })));
  protected readonly studentOptions = computed(() => this.students().map((s) => ({ label: `${s.fullName} (${s.studentIdNumber})`, value: s.id })));
  protected readonly companyOfferBars = computed<BarDatum[]>(() =>
    (this.stats()?.byCompany ?? []).map((c) => ({ label: c.companyName, value: c.offersCount, subLabel: `${c.applicationsCount} apps` }))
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
      const drivesP = firstValueFrom(this.api.getDrives(collegeId));
      const resumesP = firstValueFrom(this.api.getResumes(collegeId));
      const appsP = firstValueFrom(this.api.getApplications(collegeId));
      const ivsP = firstValueFrom(this.api.getInterviews(collegeId));
      const offersP = firstValueFrom(this.api.getOfferLetters(collegeId));
      const internsP = firstValueFrom(this.api.getInternships(collegeId));

      if (this.canReadStaff()) {
        const [cos, drvs, res, apps, ivs, ofs, ints, alms, stats, stuPage] = await Promise.all([
          firstValueFrom(this.api.getCompanies(collegeId)),
          drivesP,
          resumesP,
          appsP,
          ivsP,
          offersP,
          internsP,
          firstValueFrom(this.api.getAlumniPlacements(collegeId)),
          firstValueFrom(this.api.getPlacementStatistics(collegeId)),
          firstValueFrom(this.studentsApi.getStudents({ collegeId, pageNumber: 1, pageSize: 50 })).catch(() => ({
            items: [] as StudentListItem[]
          }))
        ]);
        this.companies.set(cos);
        this.drives.set(drvs);
        this.resumes.set(res);
        this.applications.set(apps);
        this.interviews.set(ivs);
        this.offers.set(ofs);
        this.internships.set(ints);
        this.alumniRecords.set(alms);
        this.stats.set(stats);
        this.students.set(stuPage.items);
      } else {
        const [drvs, res, apps, ivs, ofs, ints] = await Promise.all([drivesP, resumesP, appsP, ivsP, offersP, internsP]);
        this.drives.set(drvs);
        this.resumes.set(res);
        this.applications.set(apps);
        this.interviews.set(ivs);
        this.offers.set(ofs);
        this.internships.set(ints);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  openCompanyDialog(): void {
    this.companyForm = { code: '', name: '', industry: 'Technology', headquartersCity: '', tier: 'Tier1' };
    this.showCompanyDialog.set(true);
  }

  async submitCompany(): Promise<void> {
    if (!this.companyForm.code.trim() || !this.companyForm.name.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createCompany({
          collegeId: this.context.selectedCollegeId(),
          code: this.companyForm.code.trim(),
          name: this.companyForm.name.trim(),
          industry: this.companyForm.industry.trim() || 'Technology',
          websiteUrl: null,
          headquartersCity: this.companyForm.headquartersCity.trim() || null,
          tier: this.companyForm.tier,
          description: null
        })
      );
      this.showCompanyDialog.set(false);
      this.notify.success('Company registered');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Save failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openRecruiterDialog(c: PlacementCompanyDto): void {
    this.selectedCompanyForRecruiter = c;
    this.recruiterForm = { fullName: '', designation: 'Campus Recruiter', email: '', phoneNumber: '' };
    this.showRecruiterDialog.set(true);
  }

  async submitRecruiter(): Promise<void> {
    if (!this.selectedCompanyForRecruiter || !this.recruiterForm.fullName.trim() || !this.recruiterForm.email.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.addRecruiter(this.selectedCompanyForRecruiter.id, {
          collegeId: this.context.selectedCollegeId(),
          fullName: this.recruiterForm.fullName.trim(),
          designation: this.recruiterForm.designation.trim(),
          email: this.recruiterForm.email.trim(),
          phoneNumber: this.recruiterForm.phoneNumber.trim() || '555-0000',
          isPrimaryContact: true
        })
      );
      this.showRecruiterDialog.set(false);
      this.notify.success('Recruiter added');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Failed to add recruiter', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openDriveDialog(): void {
    this.driveForm = {
      driveCode: '',
      companyId: this.companies()[0]?.id ?? '',
      title: '',
      jobRole: '',
      packageCtcMin: 90000,
      packageCtcMax: 120000,
      minimumCgpa: 7.0,
      maxActiveBacklogs: 0
    };
    this.showDriveDialog.set(true);
  }

  async submitDrive(): Promise<void> {
    if (!this.driveForm.driveCode.trim() || !this.driveForm.companyId || !this.driveForm.title.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createDrive({
          collegeId: this.context.selectedCollegeId(),
          driveCode: this.driveForm.driveCode.trim(),
          companyId: this.driveForm.companyId,
          recruiterId: null,
          academicYearId: null,
          title: this.driveForm.title.trim(),
          jobRole: this.driveForm.jobRole.trim() || 'Software Engineer',
          opportunityType: 'FullTime' as OpportunityType,
          location: 'Campus / Hybrid',
          packageCtcMin: Number(this.driveForm.packageCtcMin),
          packageCtcMax: Number(this.driveForm.packageCtcMax),
          currencyCode: 'INR',
          applicationDeadlineUtc: new Date(Date.now() + 30 * 86400_000).toISOString(),
          driveDateUtc: null,
          selectionStagesCsv: 'Resume Screening,Technical Interview,HR Interview',
          minimumCgpa: Number(this.driveForm.minimumCgpa),
          maxActiveBacklogs: Number(this.driveForm.maxActiveBacklogs),
          allowedBranchIdsCsv: null,
          minimumYearOfStudy: null,
          allowAlumni: false,
          description: null
        })
      );
      this.showDriveDialog.set(false);
      this.notify.success('Placement drive launched');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Could not launch drive', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openApplyDialog(d: PlacementDriveDto): void {
    this.selectedDriveForApply = d;
    this.applyForm = { studentId: this.students()[0]?.id ?? '' };
    this.showApplyDialog.set(true);
  }

  async submitApply(): Promise<void> {
    if (!this.selectedDriveForApply) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.submitApplication(this.selectedDriveForApply.id, this.applyForm.studentId || null, null, this.context.selectedCollegeId())
      );
      this.showApplyDialog.set(false);
      this.notify.success('Application submitted');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Application blocked', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async shortlistApp(a: PlacementApplicationDto): Promise<void> {
    try {
      await firstValueFrom(this.api.advanceApplicationStage(a.id, 'Technical Round', 'Shortlisted', 'Shortlisted for interview', this.context.selectedCollegeId()));
      this.notify.success('Candidate shortlisted');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Stage update failed', parseApiError(err).detail);
    }
  }

  openResumeDialog(): void {
    this.resumeForm = { studentId: this.students()[0]?.id ?? '', title: '', skillsCsv: '' };
    this.resumeFile = null;
    this.showResumeDialog.set(true);
  }

  onResumeFile(ev: Event): void {
    this.resumeFile = (ev.target as HTMLInputElement).files?.[0] ?? null;
  }

  async submitResume(): Promise<void> {
    if (!this.resumeForm.title.trim() || !this.resumeFile) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.uploadResume(this.context.selectedCollegeId(), this.resumeForm.studentId || null, this.resumeForm.title.trim(), this.resumeForm.skillsCsv.trim() || null, true, this.resumeFile)
      );
      this.showResumeDialog.set(false);
      this.notify.success('Resume uploaded');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Upload failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async downloadResume(r: StudentResumeDto): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.downloadResume(r.id, this.context.selectedCollegeId()));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = r.fileName;
      a.click();
      URL.revokeObjectURL(url);
    } catch (err) {
      this.notify.error('Download failed', parseApiError(err).detail);
    }
  }

  openInterviewDialog(a: PlacementApplicationDto): void {
    this.selectedAppForAction = a;
    this.showInterviewDialog.set(true);
  }

  async submitInterview(): Promise<void> {
    if (!this.selectedAppForAction) return;
    this.submitting.set(true);
    try {
      const start = new Date(Date.now() + 86400_000);
      const end = new Date(start.getTime() + 3600_000);
      await firstValueFrom(
        this.api.scheduleInterview({
          collegeId: this.context.selectedCollegeId(),
          placementDriveId: this.selectedAppForAction.placementDriveId,
          placementApplicationId: this.selectedAppForAction.id,
          roundName: this.interviewForm.roundName.trim(),
          roundNumber: 1,
          scheduledStartUtc: start.toISOString(),
          scheduledEndUtc: end.toISOString(),
          mode: this.interviewForm.mode,
          locationOrMeetingLink: this.interviewForm.locationOrMeetingLink.trim(),
          panelMembers: this.interviewForm.panelMembers.trim()
        })
      );
      this.showInterviewDialog.set(false);
      this.notify.success('Interview scheduled');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Scheduling failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async markInterviewPassed(iv: PlacementInterviewScheduleDto): Promise<void> {
    try {
      await firstValueFrom(this.api.recordInterviewOutcome(iv.id, 'Passed' as InterviewOutcome, 92, 'Strong technical depth', this.context.selectedCollegeId()));
      this.notify.success('Interview passed');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Update failed', parseApiError(err).detail);
    }
  }

  openOfferDialog(a: PlacementApplicationDto): void {
    this.selectedAppForAction = a;
    this.offerForm = { jobTitle: 'Software Engineer', annualPackageCtc: 850000, currencyCode: 'INR' };
    this.showOfferDialog.set(true);
  }

  async submitOffer(): Promise<void> {
    if (!this.selectedAppForAction) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.issueOfferLetter({
          collegeId: this.context.selectedCollegeId(),
          placementApplicationId: this.selectedAppForAction.id,
          jobTitle: this.offerForm.jobTitle.trim(),
          annualPackageCtc: Number(this.offerForm.annualPackageCtc),
          currencyCode: this.offerForm.currencyCode.trim() || 'INR'
        })
      );
      this.showOfferDialog.set(false);
      this.notify.success('Offer letter issued');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Offer failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async respondOffer(o: PlacementOfferLetterDto, accept: boolean): Promise<void> {
    this.submitting.set(true);
    try {
      await firstValueFrom(this.api.respondOfferLetter(o.id, accept, accept ? 'Excited to join!' : 'Declined', this.context.selectedCollegeId()));
      this.notify.success(accept ? 'Offer accepted' : 'Offer declined');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Response failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openInternshipDialog(): void {
    this.internshipForm = { studentId: this.students()[0]?.id ?? '', companyName: '', roleTitle: '', startDate: new Date().toISOString().slice(0, 10), monthlyStipend: 1500 };
    this.showInternshipDialog.set(true);
  }

  async submitInternship(): Promise<void> {
    if (!this.internshipForm.studentId || !this.internshipForm.companyName.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createInternship({
          collegeId: this.context.selectedCollegeId(),
          studentId: this.internshipForm.studentId,
          companyName: this.internshipForm.companyName.trim(),
          roleTitle: this.internshipForm.roleTitle.trim() || 'Intern',
          startDate: this.internshipForm.startDate,
          monthlyStipend: Number(this.internshipForm.monthlyStipend),
          currencyCode: 'INR'
        })
      );
      this.showInternshipDialog.set(false);
      this.notify.success('Internship saved');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Save failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  openAlumniDialog(): void {
    this.alumniForm = { studentId: this.students()[0]?.id ?? '', companyName: '', jobTitle: '', graduationYear: new Date().getFullYear(), annualPackage: 110000 };
    this.showAlumniDialog.set(true);
  }

  async submitAlumni(): Promise<void> {
    if (!this.alumniForm.studentId || !this.alumniForm.companyName.trim()) return;
    this.submitting.set(true);
    try {
      await firstValueFrom(
        this.api.createAlumniPlacement({
          collegeId: this.context.selectedCollegeId(),
          studentId: this.alumniForm.studentId,
          graduationYear: Number(this.alumniForm.graduationYear),
          companyName: this.alumniForm.companyName.trim(),
          jobTitle: this.alumniForm.jobTitle.trim() || 'Engineer',
          annualPackage: Number(this.alumniForm.annualPackage),
          currencyCode: 'INR',
          employmentStartDate: new Date().toISOString().slice(0, 10),
          isCurrentRole: true,
          isHigherStudies: false
        })
      );
      this.showAlumniDialog.set(false);
      this.notify.success('Alumni placement saved');
      await this.loadAll();
    } catch (err) {
      this.notify.error('Save failed', parseApiError(err).detail);
    } finally {
      this.submitting.set(false);
    }
  }

  async exportExcel(): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.exportPlacementStatistics(this.context.selectedCollegeId()));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'placement-statistics-report.xlsx';
      a.click();
      URL.revokeObjectURL(url);
      this.notify.success('Placement statistics exported');
    } catch (err) {
      this.notify.error('Export failed', parseApiError(err).detail);
    }
  }

  protected appTone(s: PlacementApplicationStatus): BadgeTone {
    switch (s) {
      case 'Selected': return 'success';
      case 'Shortlisted':
      case 'Interviewing': return 'info';
      case 'Applied': return 'warning';
      case 'Rejected': return 'danger';
      case 'Withdrawn': return 'neutral';
    }
  }

  protected offerTone(s: OfferLetterStatus): BadgeTone {
    switch (s) {
      case 'Accepted': return 'success';
      case 'Issued': return 'info';
      case 'Declined':
      case 'Revoked': return 'danger';
      case 'Expired': return 'neutral';
    }
  }
}
