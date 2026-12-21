import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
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
  ApprovalWorkflow,
  ApprovalWorkflowStep,
  CollegeNotice,
  Department,
  DocumentTemplate,
  DocumentTemplateCategory,
  NoticeAudience,
  NoticeCategory,
  NoticePriority,
  WorkflowModule
} from '@core/admin/admin.models';
import { SaasApiService } from '@core/saas/saas-api.service';
import { Campus, CollegeSetting } from '@core/saas/saas.models';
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
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';

type GovernanceTab = 'notices' | 'templates' | 'workflows' | 'settings';

@Component({
  selector: 'app-governance-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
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
    EmptyStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        title="Notices, Templates, Workflows & Settings"
        subtitle="Manage college-wide notices, versioned document templates, multi-step approval workflows, and tenant configuration settings."
      />

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      <p-tabs [value]="activeTab()" (valueChange)="onTabChange($event)">
        <p-tablist>
          <p-tab value="notices">College Notices</p-tab>
          <p-tab value="templates">Document Templates</p-tab>
          <p-tab value="workflows">Approval Workflows</p-tab>
          <p-tab value="settings">Configuration Settings</p-tab>
        </p-tablist>

        <p-tabpanels>
          <!-- Notices -->
          <p-tabpanel value="notices">
            <div class="pt-4">
              <app-data-table
                title="College Notices"
                subtitle="Official announcements targeted by audience, campus, or department"
                [columns]="noticeColumns"
                [rows]="asRecordRows(notices())"
                [totalRecords]="noticeTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="noticeLoading()"
                [error]="noticeError()"
                searchPlaceholder="Search notices..."
                (queryChange)="loadNotices($event)"
                (retry)="loadNotices()"
              >
                <div table-actions class="flex items-center gap-2">
                  <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportNotices()" />
                  @if (canManageComms()) {
                    <p-button label="New Notice" icon="pi pi-plus" size="small" (onClick)="openNoticeDrawer()" />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td>
                    <div class="flex items-center gap-1.5">
                      @if (row.isPinned) {
                        <i class="pi pi-thumbtack text-xs text-amber-500"></i>
                      }
                      <span class="font-medium">{{ row.title }}</span>
                    </div>
                  </td>
                  <td><app-status-badge [label]="row.category" tone="info" /></td>
                  <td>
                    <app-status-badge
                      [label]="row.priority"
                      [tone]="row.priority === 'Urgent' || row.priority === 'High' ? 'danger' : 'neutral'"
                    />
                  </td>
                  <td>{{ row.targetAudience }}</td>
                  <td>
                    <app-status-badge
                      [label]="row.isPublished ? 'Published' : 'Draft'"
                      [tone]="row.isPublished ? 'success' : 'neutral'"
                    />
                  </td>
                  <td class="text-right">
                    @if (canManageComms()) {
                      <div class="inline-flex items-center gap-1">
                        <p-button icon="pi pi-pencil" severity="secondary" [text]="true" size="small" [ariaLabel]="'Edit ' + row.title" (onClick)="openNoticeDrawer(row)" />
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" [ariaLabel]="'Delete ' + row.title" (onClick)="deleteNotice(row)" />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Document Templates -->
          <p-tabpanel value="templates">
            <div class="pt-4">
              <app-data-table
                title="Document Templates"
                subtitle="Version-controlled certificate, letter, transcript, and receipt templates"
                [columns]="templateColumns"
                [rows]="asRecordRows(templates())"
                [totalRecords]="templateTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="templateLoading()"
                [error]="templateError()"
                searchPlaceholder="Search templates..."
                (queryChange)="loadTemplates($event)"
                (retry)="loadTemplates()"
              >
                <div table-actions class="flex items-center gap-2">
                  <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportTemplates()" />
                  @if (canManageComms()) {
                    <p-button label="New Template" icon="pi pi-plus" size="small" (onClick)="openTemplateDrawer()" />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td class="font-medium">{{ row.name }}</td>
                  <td><app-status-badge [label]="row.category" tone="info" /></td>
                  <td>v{{ row.version }}</td>
                  <td>
                    <app-status-badge [label]="row.isActive ? 'Active' : 'Inactive'" [tone]="row.isActive ? 'success' : 'neutral'" />
                  </td>
                  <td class="text-right">
                    @if (canManageComms()) {
                      <div class="inline-flex items-center gap-1">
                        <p-button icon="pi pi-pencil" severity="secondary" [text]="true" size="small" [ariaLabel]="'Edit ' + row.name" (onClick)="openTemplateDrawer(row)" />
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" [ariaLabel]="'Delete ' + row.name" (onClick)="deleteTemplate(row)" />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Approval Workflows -->
          <p-tabpanel value="workflows">
            <div class="pt-4">
              <app-data-table
                title="Approval Workflows"
                subtitle="Sequential role-based approval pipelines with SLAs"
                [columns]="workflowColumns"
                [rows]="asRecordRows(workflows())"
                [totalRecords]="workflowTotal()"
                [pageSize]="10"
                [lazy]="true"
                [loading]="workflowLoading()"
                [error]="workflowError()"
                searchPlaceholder="Search workflows..."
                (queryChange)="loadWorkflows($event)"
                (retry)="loadWorkflows()"
              >
                <div table-actions class="flex items-center gap-2">
                  <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportWorkflows()" />
                  @if (canManageComms()) {
                    <p-button label="New Workflow" icon="pi pi-plus" size="small" (onClick)="openWorkflowDrawer()" />
                  }
                </div>

                <ng-template #rowTemplate let-row>
                  <td class="font-mono-code text-xs font-semibold">{{ row.code }}</td>
                  <td class="font-medium">{{ row.name }}</td>
                  <td><app-status-badge [label]="row.module" tone="info" /></td>
                  <td>{{ row.steps.length }} step(s)</td>
                  <td>
                    <app-status-badge [label]="row.isActive ? 'Active' : 'Inactive'" [tone]="row.isActive ? 'success' : 'neutral'" />
                  </td>
                  <td class="text-right">
                    @if (canManageComms()) {
                      <div class="inline-flex items-center gap-1">
                        <p-button icon="pi pi-pencil" severity="secondary" [text]="true" size="small" [ariaLabel]="'Edit ' + row.name" (onClick)="openWorkflowDrawer(row)" />
                        <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small" [ariaLabel]="'Delete ' + row.name" (onClick)="deleteWorkflow(row)" />
                      </div>
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <!-- Configuration Settings -->
          <p-tabpanel value="settings">
            <div class="pt-4 space-y-6">
              <div class="surface-card p-5 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
                <div>
                  <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">
                    College Profile, Academic Rules & Custom Settings
                  </h2>
                  <p class="text-xs text-[var(--text-secondary)] mt-1 mb-0">
                    Tenant-level key-value configuration settings for attendance rules, notifications, and integrations.
                  </p>
                </div>
                @if (context.selectedCollegeId()) {
                  <a
                    [routerLink]="context.isPlatformScope() ? ['/saas/colleges', context.selectedCollegeId()] : ['/college/workspace']"
                    class="no-underline"
                  >
                    <p-button
                      label="Open Full College Profile"
                      icon="pi pi-id-card"
                      severity="secondary"
                      [outlined]="true"
                      size="small"
                     />
                  </a>
                }
              </div>

              <section class="surface-card p-5 space-y-4">
                <div class="flex items-center justify-between">
                  <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">College Configuration Entries</h3>
                  <p-button
                    label="Add / Update Setting"
                    icon="pi pi-plus"
                    size="small"
                    (onClick)="settingDrawerOpen.set(true)"
                   />
                </div>

                @if (settings().length === 0) {
                  <app-empty-state
                    title="No custom settings defined"
                    description="Add college-specific key-value parameters such as grading thresholds or library fines."
                    icon="pi pi-sliders-h"
                  />
                } @else {
                  <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
                    @for (s of settings(); track s.id) {
                      <div class="rounded-lg border border-[var(--border-subtle)] p-4 flex items-start justify-between gap-3">
                        <div class="min-w-0">
                          <div class="flex items-center gap-2">
                            <app-status-badge [label]="s.category" tone="info" />
                            <span class="font-mono-code text-xs font-semibold text-[var(--text-primary)]">{{ s.key }}</span>
                          </div>
                          <p class="text-sm font-medium text-[var(--text-primary)] mt-1.5 mb-0 break-all">
                            {{ s.isSecret ? '••••••••' : s.value }}
                          </p>
                          @if (s.description) {
                            <p class="text-xs text-[var(--text-muted)] mt-1 mb-0">{{ s.description }}</p>
                          }
                        </div>
                        <p-button
                          icon="pi pi-trash"
                          severity="danger"
                          [text]="true"
                          size="small"
                          [ariaLabel]="'Delete setting ' + s.key"
                          (onClick)="deleteSetting(s)"
                         />
                      </div>
                    }
                  </div>
                }
              </section>
            </div>
          </p-tabpanel>
        </p-tabpanels>
      </p-tabs>

      <!-- Notice Drawer -->
      <p-drawer appendTo="body" [visible]="noticeDrawerOpen()" (visibleChange)="noticeDrawerOpen.set($event)" position="right" [header]="editingNoticeId() ? 'Edit Notice' : 'Create Notice'" styleClass="w-full sm:w-[32rem]">
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="not-title" class="block text-sm font-medium">Title</label>
            <input id="not-title" type="text" pInputText [(ngModel)]="noticeForm.title" class="w-full" />
          </div>
          <div class="grid grid-cols-3 gap-2">
            <div class="space-y-1.5">
              <label for="not-cat" class="block text-xs font-medium">Category</label>
              <p-select inputId="not-cat" [options]="noticeCategories" [(ngModel)]="noticeForm.category" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="not-pri" class="block text-xs font-medium">Priority</label>
              <p-select inputId="not-pri" [options]="noticePriorities" [(ngModel)]="noticeForm.priority" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="not-aud" class="block text-xs font-medium">Audience</label>
              <p-select inputId="not-aud" [options]="noticeAudiences" [(ngModel)]="noticeForm.targetAudience" styleClass="w-full" />
            </div>
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="not-campus" class="block text-sm font-medium">Campus Scope</label>
              <p-select inputId="not-campus" [options]="campuses()" optionLabel="name" optionValue="id" [(ngModel)]="noticeForm.campusId" [showClear]="true" placeholder="All Campuses" styleClass="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="not-dept" class="block text-sm font-medium">Department Scope</label>
              <p-select inputId="not-dept" [options]="departments()" optionLabel="name" optionValue="id" [(ngModel)]="noticeForm.departmentId" [showClear]="true" placeholder="All Departments" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="not-content" class="block text-sm font-medium">Notice Content</label>
            <textarea id="not-content" pTextarea rows="5" [(ngModel)]="noticeForm.content" class="w-full"></textarea>
          </div>
          <div class="flex flex-wrap gap-6">
            <div class="flex items-center gap-2">
              <p-checkbox inputId="not-pinned" [(ngModel)]="noticeForm.isPinned" [binary]="true" />
              <label for="not-pinned" class="text-sm">Pin to top</label>
            </div>
            <div class="flex items-center gap-2">
              <p-checkbox inputId="not-published" [(ngModel)]="noticeForm.isPublished" [binary]="true" />
              <label for="not-published" class="text-sm">Publish immediately</label>
            </div>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="noticeDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveNotice()" />
          </div>
        </div>
      </p-drawer>

      <!-- Document Template Drawer -->
      <p-drawer appendTo="body" [visible]="templateDrawerOpen()" (visibleChange)="templateDrawerOpen.set($event)" position="right" [header]="editingTemplateId() ? 'Edit Document Template' : 'Create Document Template'" styleClass="w-full sm:w-[34rem]">
        <div class="space-y-4">
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="tpl-code" class="block text-sm font-medium">Code</label>
              <input id="tpl-code" type="text" pInputText [(ngModel)]="templateForm.code" [disabled]="!!editingTemplateId()" placeholder="BONAFIDE-CERT" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="tpl-cat" class="block text-sm font-medium">Category</label>
              <p-select inputId="tpl-cat" [options]="templateCategories" [(ngModel)]="templateForm.category" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="tpl-name" class="block text-sm font-medium">Template Name</label>
            <input id="tpl-name" type="text" pInputText [(ngModel)]="templateForm.name" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="tpl-subj" class="block text-sm font-medium">Subject Line</label>
            <input id="tpl-subj" type="text" pInputText [(ngModel)]="templateForm.subjectLine" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="tpl-placeholders" class="block text-sm font-medium">Placeholders (comma-separated)</label>
            <input id="tpl-placeholders" type="text" pInputText [(ngModel)]="templateForm.placeholdersCsv" placeholder="StudentName,RollNumber,ProgramName,IssueDate" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="tpl-body" class="block text-sm font-medium">Template Body</label>
            <textarea id="tpl-body" pTextarea rows="6" [(ngModel)]="templateForm.bodyTemplate" class="w-full font-mono-code text-xs"></textarea>
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox inputId="tpl-active" [(ngModel)]="templateForm.isActive" [binary]="true" />
            <label for="tpl-active" class="text-sm font-medium">Template is active</label>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="templateDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveTemplate()" />
          </div>
        </div>
      </p-drawer>

      <!-- Approval Workflow Drawer -->
      <p-drawer appendTo="body" [visible]="workflowDrawerOpen()" (visibleChange)="workflowDrawerOpen.set($event)" position="right" [header]="editingWorkflowId() ? 'Edit Approval Workflow' : 'Create Approval Workflow'" styleClass="w-full sm:w-[36rem]">
        <div class="space-y-4">
          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label for="wf-code" class="block text-sm font-medium">Code</label>
              <input id="wf-code" type="text" pInputText [(ngModel)]="workflowForm.code" [disabled]="!!editingWorkflowId()" placeholder="WF-LEAVE" class="w-full" />
            </div>
            <div class="space-y-1.5">
              <label for="wf-mod" class="block text-sm font-medium">Module</label>
              <p-select inputId="wf-mod" [options]="workflowModules" [(ngModel)]="workflowForm.module" styleClass="w-full" />
            </div>
          </div>
          <div class="space-y-1.5">
            <label for="wf-name" class="block text-sm font-medium">Workflow Name</label>
            <input id="wf-name" type="text" pInputText [(ngModel)]="workflowForm.name" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="wf-desc" class="block text-sm font-medium">Description</label>
            <textarea id="wf-desc" pTextarea rows="2" [(ngModel)]="workflowForm.description" class="w-full"></textarea>
          </div>

          <div class="space-y-2">
            <div class="flex items-center justify-between">
              <span class="text-sm font-medium">Approval Steps</span>
              <p-button label="Add Step" icon="pi pi-plus" size="small" [text]="true" (onClick)="addWorkflowStep()" />
            </div>
            @for (step of workflowForm.steps; track $index) {
              <div class="rounded-lg border border-[var(--border-subtle)] p-3 space-y-2">
                <div class="flex items-center justify-between">
                  <span class="text-xs font-semibold">Step {{ step.stepOrder }}</span>
                  @if (workflowForm.steps.length > 1) {
                    <p-button icon="pi pi-times" severity="danger" [text]="true" size="small" [ariaLabel]="'Remove step ' + step.stepOrder" (onClick)="removeWorkflowStep($index)" />
                  }
                </div>
                <div class="grid grid-cols-3 gap-2">
                  <div>
                    <label [for]="'wf-step-name-' + $index" class="block text-[11px] font-medium">Step Name</label>
                    <input [id]="'wf-step-name-' + $index" type="text" pInputText [(ngModel)]="step.stepName" class="w-full text-xs" />
                  </div>
                  <div>
                    <label [for]="'wf-step-role-' + $index" class="block text-[11px] font-medium">Approver Role</label>
                    <input [id]="'wf-step-role-' + $index" type="text" pInputText [(ngModel)]="step.approverRole" class="w-full text-xs" />
                  </div>
                  <div>
                    <label [for]="'wf-step-sla-' + $index" class="block text-[11px] font-medium">SLA (hrs)</label>
                    <p-inputNumber [inputId]="'wf-step-sla-' + $index" [(ngModel)]="step.slaHours" [min]="1" [max]="720" styleClass="w-full text-xs" />
                  </div>
                </div>
              </div>
            }
          </div>

          <div class="flex items-center gap-2">
            <p-checkbox inputId="wf-active" [(ngModel)]="workflowForm.isActive" [binary]="true" />
            <label for="wf-active" class="text-sm font-medium">Workflow is active</label>
          </div>

          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="workflowDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveWorkflow()" />
          </div>
        </div>
      </p-drawer>

      <!-- Setting Drawer -->
      <p-drawer appendTo="body" [visible]="settingDrawerOpen()" (visibleChange)="settingDrawerOpen.set($event)" position="right" header="Upsert Configuration Setting" styleClass="w-full sm:w-[28rem]">
        <div class="space-y-4">
          <div class="space-y-1.5">
            <label for="set-cat" class="block text-sm font-medium">Category</label>
            <input id="set-cat" type="text" pInputText [(ngModel)]="settingForm.category" placeholder="Academic" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="set-key" class="block text-sm font-medium">Key</label>
            <input id="set-key" type="text" pInputText [(ngModel)]="settingForm.key" placeholder="Attendance.GraceMinutes" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="set-val" class="block text-sm font-medium">Value</label>
            <input id="set-val" type="text" pInputText [(ngModel)]="settingForm.value" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="set-type" class="block text-sm font-medium">Value Type</label>
            <input id="set-type" type="text" pInputText [(ngModel)]="settingForm.valueType" placeholder="number" class="w-full" />
          </div>
          <div class="space-y-1.5">
            <label for="set-desc" class="block text-sm font-medium">Description</label>
            <textarea id="set-desc" pTextarea rows="2" [(ngModel)]="settingForm.description" class="w-full"></textarea>
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox inputId="set-secret" [(ngModel)]="settingForm.isSecret" [binary]="true" />
            <label for="set-secret" class="text-sm font-medium">Mask value as secret</label>
          </div>
          <div class="flex justify-end gap-2 pt-4 border-t border-[var(--border-subtle)]">
            <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="settingDrawerOpen.set(false)" />
            <p-button label="Save" [loading]="saving()" (onClick)="saveSetting()" />
          </div>
        </div>
      </p-drawer>
    </div>
  `
})
export class GovernancePage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly saasApi = inject(SaasApiService);
  protected readonly context = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly confirm = inject(ConfirmDialogService);

  protected readonly activeTab = signal<GovernanceTab>('notices');
  protected readonly saving = signal(false);

  protected readonly campuses = signal<Campus[]>([]);
  protected readonly departments = signal<Department[]>([]);
  protected readonly settings = signal<CollegeSetting[]>([]);

  protected readonly notices = signal<CollegeNotice[]>([]);
  protected readonly noticeTotal = signal(0);
  protected readonly noticeLoading = signal(false);
  protected readonly noticeError = signal<ApiError | null>(null);
  private noticeQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'desc' };

  protected readonly templates = signal<DocumentTemplate[]>([]);
  protected readonly templateTotal = signal(0);
  protected readonly templateLoading = signal(false);
  protected readonly templateError = signal<ApiError | null>(null);
  private templateQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  protected readonly workflows = signal<ApprovalWorkflow[]>([]);
  protected readonly workflowTotal = signal(0);
  protected readonly workflowLoading = signal(false);
  protected readonly workflowError = signal<ApiError | null>(null);
  private workflowQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 10, searchTerm: '', sortDirection: 'asc' };

  protected readonly noticeDrawerOpen = signal(false);
  protected readonly editingNoticeId = signal<string | null>(null);
  protected noticeForm = {
    campusId: null as string | null,
    departmentId: null as string | null,
    title: '',
    content: '',
    category: 'General' as NoticeCategory,
    priority: 'Normal' as NoticePriority,
    targetAudience: 'All' as NoticeAudience,
    isPinned: false,
    isPublished: true
  };

  protected readonly templateDrawerOpen = signal(false);
  protected readonly editingTemplateId = signal<string | null>(null);
  protected templateForm = {
    code: '',
    name: '',
    category: 'Certificate' as DocumentTemplateCategory,
    subjectLine: '',
    bodyTemplate: '',
    placeholdersCsv: 'StudentName,RollNumber,ProgramName,IssueDate',
    isActive: true
  };

  protected readonly workflowDrawerOpen = signal(false);
  protected readonly editingWorkflowId = signal<string | null>(null);
  protected workflowForm = {
    code: '',
    name: '',
    module: 'Leave' as WorkflowModule,
    description: '',
    steps: [{ stepOrder: 1, stepName: 'Department Review', approverRole: 'HOD', slaHours: 24, isMandatory: true }] as ApprovalWorkflowStep[],
    isActive: true
  };

  protected readonly settingDrawerOpen = signal(false);
  protected settingForm = {
    category: 'Academic',
    key: '',
    value: '',
    valueType: 'string',
    description: '',
    isSecret: false
  };

  protected readonly noticeCategories: NoticeCategory[] = ['General', 'Academic', 'Examination', 'Events', 'Emergency', 'Administrative'];
  protected readonly noticePriorities: NoticePriority[] = ['Low', 'Normal', 'High', 'Urgent'];
  protected readonly noticeAudiences: NoticeAudience[] = ['All', 'Students', 'Faculty', 'Staff', 'Parents', 'Department'];
  protected readonly templateCategories: DocumentTemplateCategory[] = ['Certificate', 'Letter', 'Notice', 'IdCard', 'Transcript', 'Receipt', 'Offer'];
  protected readonly workflowModules: WorkflowModule[] = ['Admissions', 'Leave', 'FeeWaiver', 'TransferCertificate', 'NoticePublish', 'DocumentIssue', 'Custom'];

  protected readonly noticeColumns: DataTableColumn[] = [
    { field: 'title', header: 'Notice Title', sortable: true },
    { field: 'category', header: 'Category' },
    { field: 'priority', header: 'Priority', sortable: true },
    { field: 'targetAudience', header: 'Audience' },
    { field: 'isPublished', header: 'State' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly templateColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code', sortable: true },
    { field: 'name', header: 'Template', sortable: true },
    { field: 'category', header: 'Category' },
    { field: 'version', header: 'Version' },
    { field: 'isActive', header: 'Status' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly workflowColumns: DataTableColumn[] = [
    { field: 'code', header: 'Code', sortable: true },
    { field: 'name', header: 'Workflow', sortable: true },
    { field: 'module', header: 'Module' },
    { field: 'id', header: 'Steps' },
    { field: 'isActive', header: 'Status' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  ngOnInit(): void {
    void this.context.ensureInitialized().then(() => this.onCollegeChanged());
  }

  protected canManageComms(): boolean {
    return this.auth.hasPermission('admin.communications.manage');
  }

  protected asRecordRows<T>(items: T[]): Record<string, unknown>[] {
    return items as unknown as Record<string, unknown>[];
  }

  protected onTabChange(val: string | number | undefined): void {
    if (val) this.activeTab.set(String(val) as GovernanceTab);
  }

  onCollegeChanged(): void {
    void Promise.all([
      this.loadLookups(),
      this.loadNotices(),
      this.loadTemplates(),
      this.loadWorkflows(),
      this.loadSettings()
    ]);
  }

  private async loadLookups(): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    if (!collegeId) return;
    try {
      const [campusList, deptsRes] = await Promise.all([
        firstValueFrom(this.adminApi.getCampuses(collegeId)),
        firstValueFrom(this.adminApi.getDepartments({ pageNumber: 1, pageSize: 100, collegeId }))
      ]);
      this.campuses.set(campusList);
      this.departments.set(deptsRes.items);
    } catch {
      // Surfacing occurs on primary tabs
    }
  }

  async loadNotices(change?: DataTableQueryChange): Promise<void> {
    if (change) this.noticeQuery = change;
    this.noticeLoading.set(true);
    this.noticeError.set(null);
    try {
      const res = await firstValueFrom(this.adminApi.getNotices({ ...this.noticeQuery, collegeId: this.context.selectedCollegeId() }));
      this.notices.set(res.items);
      this.noticeTotal.set(res.totalCount);
    } catch (err) {
      this.noticeError.set(parseApiError(err));
    } finally {
      this.noticeLoading.set(false);
    }
  }

  async loadTemplates(change?: DataTableQueryChange): Promise<void> {
    if (change) this.templateQuery = change;
    this.templateLoading.set(true);
    this.templateError.set(null);
    try {
      const res = await firstValueFrom(this.adminApi.getDocumentTemplates({ ...this.templateQuery, collegeId: this.context.selectedCollegeId() }));
      this.templates.set(res.items);
      this.templateTotal.set(res.totalCount);
    } catch (err) {
      this.templateError.set(parseApiError(err));
    } finally {
      this.templateLoading.set(false);
    }
  }

  async loadWorkflows(change?: DataTableQueryChange): Promise<void> {
    if (change) this.workflowQuery = change;
    this.workflowLoading.set(true);
    this.workflowError.set(null);
    try {
      const res = await firstValueFrom(this.adminApi.getApprovalWorkflows({ ...this.workflowQuery, collegeId: this.context.selectedCollegeId() }));
      this.workflows.set(res.items);
      this.workflowTotal.set(res.totalCount);
    } catch (err) {
      this.workflowError.set(parseApiError(err));
    } finally {
      this.workflowLoading.set(false);
    }
  }

  async loadSettings(): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    if (!collegeId) return;
    try {
      this.settings.set(await firstValueFrom(this.saasApi.getSettings(collegeId)));
    } catch {
      this.settings.set([]);
    }
  }

  openNoticeDrawer(item?: CollegeNotice): void {
    this.editingNoticeId.set(item?.id ?? null);
    this.noticeForm = {
      campusId: item?.campusId ?? null,
      departmentId: item?.departmentId ?? null,
      title: item?.title ?? '',
      content: item?.content ?? '',
      category: item?.category ?? 'General',
      priority: item?.priority ?? 'Normal',
      targetAudience: item?.targetAudience ?? 'All',
      isPinned: item?.isPinned ?? false,
      isPublished: item?.isPublished ?? true
    };
    this.noticeDrawerOpen.set(true);
  }

  async saveNotice(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.noticeForm, expiresAtUtc: null, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingNoticeId();
      if (id) {
        await firstValueFrom(this.adminApi.updateNotice(id, payload));
        this.notifications.success('Notice updated');
      } else {
        await firstValueFrom(this.adminApi.createNotice(payload));
        this.notifications.success('Notice created');
      }
      this.noticeDrawerOpen.set(false);
      await this.loadNotices();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteNotice(item: CollegeNotice): Promise<void> {
    const ok = await this.confirm.confirm({ header: 'Delete Notice', message: `Remove notice "${item.title}"?`, severity: 'danger', acceptLabel: 'Delete' });
    if (!ok) return;
    await firstValueFrom(this.adminApi.deleteNotice(item.id, this.context.selectedCollegeId()));
    this.notifications.success('Notice removed');
    await this.loadNotices();
  }

  openTemplateDrawer(item?: DocumentTemplate): void {
    this.editingTemplateId.set(item?.id ?? null);
    this.templateForm = {
      code: item?.code ?? '',
      name: item?.name ?? '',
      category: item?.category ?? 'Certificate',
      subjectLine: item?.subjectLine ?? '',
      bodyTemplate: item?.bodyTemplate ?? '',
      placeholdersCsv: item?.placeholdersCsv ?? 'StudentName,RollNumber,ProgramName,IssueDate',
      isActive: item?.isActive ?? true
    };
    this.templateDrawerOpen.set(true);
  }

  async saveTemplate(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.templateForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingTemplateId();
      if (id) {
        await firstValueFrom(this.adminApi.updateDocumentTemplate(id, payload));
        this.notifications.success('Template saved (version incremented)');
      } else {
        await firstValueFrom(this.adminApi.createDocumentTemplate(payload));
        this.notifications.success('Template created');
      }
      this.templateDrawerOpen.set(false);
      await this.loadTemplates();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteTemplate(item: DocumentTemplate): Promise<void> {
    const ok = await this.confirm.confirm({ header: 'Delete Template', message: `Remove "${item.name}"?`, severity: 'danger', acceptLabel: 'Delete' });
    if (!ok) return;
    await firstValueFrom(this.adminApi.deleteDocumentTemplate(item.id, this.context.selectedCollegeId()));
    this.notifications.success('Template removed');
    await this.loadTemplates();
  }

  openWorkflowDrawer(item?: ApprovalWorkflow): void {
    this.editingWorkflowId.set(item?.id ?? null);
    this.workflowForm = {
      code: item?.code ?? '',
      name: item?.name ?? '',
      module: item?.module ?? 'Leave',
      description: item?.description ?? '',
      steps: item?.steps.map((s) => ({ ...s })) ?? [
        { stepOrder: 1, stepName: 'Department Review', approverRole: 'HOD', slaHours: 24, isMandatory: true }
      ],
      isActive: item?.isActive ?? true
    };
    this.workflowDrawerOpen.set(true);
  }

  addWorkflowStep(): void {
    const nextOrder = this.workflowForm.steps.length + 1;
    this.workflowForm.steps.push({
      stepOrder: nextOrder,
      stepName: `Approval Stage ${nextOrder}`,
      approverRole: 'Principal',
      slaHours: 48,
      isMandatory: true
    });
  }

  removeWorkflowStep(index: number): void {
    this.workflowForm.steps.splice(index, 1);
    this.workflowForm.steps.forEach((s, i) => {
      s.stepOrder = i + 1;
    });
  }

  async saveWorkflow(): Promise<void> {
    this.saving.set(true);
    const payload = { ...this.workflowForm, collegeId: this.context.selectedCollegeId() };
    try {
      const id = this.editingWorkflowId();
      if (id) {
        await firstValueFrom(this.adminApi.updateApprovalWorkflow(id, payload));
        this.notifications.success('Workflow updated');
      } else {
        await firstValueFrom(this.adminApi.createApprovalWorkflow(payload));
        this.notifications.success('Workflow created');
      }
      this.workflowDrawerOpen.set(false);
      await this.loadWorkflows();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteWorkflow(item: ApprovalWorkflow): Promise<void> {
    const ok = await this.confirm.confirm({ header: 'Delete Workflow', message: `Remove "${item.name}"?`, severity: 'danger', acceptLabel: 'Delete' });
    if (!ok) return;
    await firstValueFrom(this.adminApi.deleteApprovalWorkflow(item.id, this.context.selectedCollegeId()));
    this.notifications.success('Workflow removed');
    await this.loadWorkflows();
  }

  async saveSetting(): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    if (!collegeId) return;
    this.saving.set(true);
    try {
      await firstValueFrom(this.saasApi.upsertSetting(collegeId, this.settingForm));
      this.notifications.success('Setting saved');
      this.settingDrawerOpen.set(false);
      this.settingForm = { category: 'Academic', key: '', value: '', valueType: 'string', description: '', isSecret: false };
      await this.loadSettings();
    } catch (err) {
      this.notifications.error('Save failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async deleteSetting(setting: CollegeSetting): Promise<void> {
    const collegeId = this.context.selectedCollegeId();
    if (!collegeId) return;
    const ok = await this.confirm.confirm({ header: 'Delete Setting', message: `Remove "${setting.key}"?`, severity: 'danger', acceptLabel: 'Delete' });
    if (!ok) return;
    await firstValueFrom(this.saasApi.deleteSetting(collegeId, setting.id));
    this.notifications.success('Setting removed');
    await this.loadSettings();
  }

  async exportNotices(): Promise<void> {
    const blob = await firstValueFrom(this.adminApi.exportNotices({ ...this.noticeQuery, collegeId: this.context.selectedCollegeId() }));
    this.adminApi.downloadBlob(blob, 'college-notices.xlsx');
  }

  async exportTemplates(): Promise<void> {
    const blob = await firstValueFrom(this.adminApi.exportDocumentTemplates({ ...this.templateQuery, collegeId: this.context.selectedCollegeId() }));
    this.adminApi.downloadBlob(blob, 'document-templates.xlsx');
  }

  async exportWorkflows(): Promise<void> {
    const blob = await firstValueFrom(this.adminApi.exportApprovalWorkflows({ ...this.workflowQuery, collegeId: this.context.selectedCollegeId() }));
    this.adminApi.downloadBlob(blob, 'approval-workflows.xlsx');
  }
}
