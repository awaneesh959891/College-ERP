import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { MultiSelectModule } from 'primeng/multiselect';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { SaasApiService } from '@core/saas/saas-api.service';
import { SaasFeatureDefinition, SubscriptionPlan } from '@core/saas/saas.models';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { InrCurrencyPipe } from '@shared/pipes/inr-currency.pipe';

@Component({
  selector: 'app-subscriptions-page',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    InputNumberModule,
    InputTextModule,
    MultiSelectModule,
    PageHeaderComponent,
    FormFieldComponent,
    StatusBadgeComponent,
    InrCurrencyPipe
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Monetization & Quotas"
        title="Subscription Plans"
        subtitle="Configure SaaS pricing tiers, tenant resource quotas, trial periods, and bundled feature entitlements."
      >
        @if (canManage()) {
          <p-button label="New Plan" icon="pi pi-plus" size="small" (onClick)="openDialog()" />
        }
      </app-page-header>

      <section class="grid grid-cols-1 md:grid-cols-3 gap-5">
        @for (plan of plans(); track plan.id) {
          <article class="surface-card p-6 flex flex-col justify-between gap-5">
            <div class="space-y-3">
              <div class="flex items-start justify-between gap-2">
                <div>
                  <span class="text-[11px] font-mono-code text-[var(--text-muted)]">{{ plan.code }}</span>
                  <h2 class="text-lg font-semibold text-[var(--text-primary)] m-0">{{ plan.name }}</h2>
                </div>
                <app-status-badge [label]="plan.isActive ? 'Active' : 'Archived'" [tone]="plan.isActive ? 'success' : 'neutral'" />
              </div>

              <div class="flex items-baseline gap-1">
                <span class="text-3xl font-bold text-[var(--text-primary)]">
                  {{ plan.monthlyPrice | inr:plan.currencyCode:0 }}
                </span>
                <span class="text-xs text-[var(--text-muted)]">/ month · {{ plan.annualPrice | inr:plan.currencyCode:0 }}/yr</span>
              </div>

              <p class="text-xs text-[var(--text-secondary)] m-0">{{ plan.description }}</p>

              <div class="grid grid-cols-2 gap-2 pt-2 border-t border-[var(--border-subtle)] text-xs text-[var(--text-secondary)]">
                <div><strong class="text-[var(--text-primary)]">{{ plan.maxCampuses }}</strong> Campuses</div>
                <div><strong class="text-[var(--text-primary)]">{{ plan.maxUsers }}</strong> Users</div>
                <div><strong class="text-[var(--text-primary)]">{{ plan.maxStudents }}</strong> Students</div>
                <div><strong class="text-[var(--text-primary)]">{{ plan.maxStorageMb }} MB</strong> Storage</div>
              </div>

              <div class="pt-2 border-t border-[var(--border-subtle)]">
                <div class="text-[11px] uppercase tracking-wider text-[var(--text-muted)] mb-1.5">
                  {{ plan.features.length }} Bundled Features · {{ plan.activeCollegeCount }} Colleges
                </div>
                <div class="flex flex-wrap gap-1">
                  @for (f of plan.features; track f) {
                    <span class="text-[10px] font-mono-code px-1.5 py-0.5 rounded bg-[var(--surface-muted)] text-[var(--text-secondary)]">{{ f }}</span>
                  }
                </div>
              </div>
            </div>

            @if (canManage()) {
              <p-button label="Edit Plan & Quotas" icon="pi pi-pencil" severity="secondary" [outlined]="true" size="small" styleClass="w-full" (onClick)="openDialog(plan)" />
            }
          </article>
        }
      </section>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true"
        [header]="editing() ? 'Edit Subscription Plan' : 'Create Subscription Plan'"
        [visible]="dialogOpen()"
        (visibleChange)="dialogOpen.set($event)"
        [modal]="true"
        [style]="{ width: '620px', maxWidth: '95vw' }"
      >
        <form [formGroup]="form" (ngSubmit)="save()" class="space-y-3 pt-2">
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            @if (!editing()) {
              <app-form-field label="Plan Code" fieldId="plCode" [required]="true" [control]="form.controls.code">
                <input id="plCode" type="text" pInputText formControlName="code" class="w-full uppercase font-mono-code" />
              </app-form-field>
            }
            <app-form-field label="Plan Name" fieldId="plName" [required]="true" [control]="form.controls.name">
              <input id="plName" type="text" pInputText formControlName="name" class="w-full" />
            </app-form-field>
          </div>

          <app-form-field label="Description" fieldId="plDesc" [required]="true" [control]="form.controls.description">
            <input id="plDesc" type="text" pInputText formControlName="description" class="w-full" />
          </app-form-field>

          <div class="grid grid-cols-2 sm:grid-cols-4 gap-3">
            <app-form-field label="Monthly $" fieldId="plMo" [control]="form.controls.monthlyPrice">
              <p-inputnumber inputId="plMo" formControlName="monthlyPrice" [min]="0" styleClass="w-full" />
            </app-form-field>
            <app-form-field label="Annual $" fieldId="plYr" [control]="form.controls.annualPrice">
              <p-inputnumber inputId="plYr" formControlName="annualPrice" [min]="0" styleClass="w-full" />
            </app-form-field>
            <app-form-field label="Trial Days" fieldId="plTr" [control]="form.controls.trialDays">
              <p-inputnumber inputId="plTr" formControlName="trialDays" [min]="0" styleClass="w-full" />
            </app-form-field>
            <app-form-field label="Sort Order" fieldId="plSort" [control]="form.controls.sortOrder">
              <p-inputnumber inputId="plSort" formControlName="sortOrder" [min]="0" styleClass="w-full" />
            </app-form-field>
          </div>

          <div class="grid grid-cols-2 sm:grid-cols-5 gap-3">
            <app-form-field label="Campuses" fieldId="plCamp" [control]="form.controls.maxCampuses">
              <p-inputnumber inputId="plCamp" formControlName="maxCampuses" [min]="1" styleClass="w-full" />
            </app-form-field>
            <app-form-field label="Users" fieldId="plUsr" [control]="form.controls.maxUsers">
              <p-inputnumber inputId="plUsr" formControlName="maxUsers" [min]="1" styleClass="w-full" />
            </app-form-field>
            <app-form-field label="Students" fieldId="plStd" [control]="form.controls.maxStudents">
              <p-inputnumber inputId="plStd" formControlName="maxStudents" [min]="1" styleClass="w-full" />
            </app-form-field>
            <app-form-field label="Faculty" fieldId="plFac" [control]="form.controls.maxFaculty">
              <p-inputnumber inputId="plFac" formControlName="maxFaculty" [min]="1" styleClass="w-full" />
            </app-form-field>
            <app-form-field label="Storage MB" fieldId="plStg" [control]="form.controls.maxStorageMb">
              <p-inputnumber inputId="plStg" formControlName="maxStorageMb" [min]="100" styleClass="w-full" />
            </app-form-field>
          </div>

          <app-form-field label="Included Features" fieldId="plFeat" [control]="form.controls.features">
            <p-multiselect
              inputId="plFeat"
              formControlName="features"
              [options]="features()"
              optionLabel="name"
              optionValue="key"
              display="chip"
              styleClass="w-full"
            />
          </app-form-field>

          <div class="flex items-center gap-4 text-xs pt-1">
            <div class="flex items-center gap-2">
              <p-checkbox inputId="plPub" formControlName="isPublic" [binary]="true" />
              <label for="plPub" class="cursor-pointer">Publicly selectable in registration</label>
            </div>
            <div class="flex items-center gap-2">
              <p-checkbox inputId="plAct" formControlName="isActive" [binary]="true" />
              <label for="plAct" class="cursor-pointer">Plan active</label>
            </div>
          </div>

          <div class="flex justify-end gap-2 pt-2">
            <p-button type="button" label="Cancel" severity="secondary" [outlined]="true" size="small" (onClick)="dialogOpen.set(false)" />
            <p-button type="submit" label="Save Plan" icon="pi pi-check" size="small" [loading]="saving()" />
          </div>
        </form>
      </p-dialog>
    </div>
  `
})
export class SubscriptionsPageComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly saasApi = inject(SaasApiService);
  private readonly auth = inject(AuthService);
  private readonly messages = inject(MessageService);

  protected readonly plans = signal<SubscriptionPlan[]>([]);
  protected readonly features = signal<SaasFeatureDefinition[]>([]);
  protected readonly dialogOpen = signal(false);
  protected readonly editing = signal<SubscriptionPlan | null>(null);
  protected readonly saving = signal(false);

  protected readonly canManage = computed(() => this.auth.hasPermission('subscriptions.manage'));

  protected readonly form = this.fb.nonNullable.group({
    code: ['', Validators.required],
    name: ['', Validators.required],
    description: ['', Validators.required],
    monthlyPrice: [14999],
    annualPrice: [149990],
    currencyCode: ['INR'],
    trialDays: [14],
    sortOrder: [1],
    maxCampuses: [1],
    maxUsers: [50],
    maxStudents: [1000],
    maxFaculty: [100],
    maxStorageMb: [2048],
    isPublic: [true],
    isActive: [true],
    features: [[] as string[]]
  });

  ngOnInit(): void {
    this.load();
    this.saasApi.getFeatureCatalog().subscribe({ next: (f) => this.features.set(f) });
  }

  load(): void {
    this.saasApi.getPlans().subscribe({ next: (p) => this.plans.set(p) });
  }

  openDialog(plan?: SubscriptionPlan): void {
    this.editing.set(plan ?? null);
    this.form.reset({
      code: plan?.code ?? '',
      name: plan?.name ?? '',
      description: plan?.description ?? '',
      monthlyPrice: plan?.monthlyPrice ?? 14999,
      annualPrice: plan?.annualPrice ?? 149990,
      currencyCode: plan?.currencyCode ?? 'INR',
      trialDays: plan?.trialDays ?? 14,
      sortOrder: plan?.sortOrder ?? 1,
      maxCampuses: plan?.maxCampuses ?? 1,
      maxUsers: plan?.maxUsers ?? 50,
      maxStudents: plan?.maxStudents ?? 1000,
      maxFaculty: plan?.maxFaculty ?? 100,
      maxStorageMb: plan?.maxStorageMb ?? 2048,
      isPublic: plan?.isPublic ?? true,
      isActive: plan?.isActive ?? true,
      features: plan?.features ?? []
    });
    this.dialogOpen.set(true);
  }

  save(): void {
    if (this.form.invalid) return;
    this.saving.set(true);
    const v = this.form.getRawValue();
    const current = this.editing();

    const obs = current
      ? this.saasApi.updatePlan(current.id, {
          name: v.name,
          description: v.description,
          monthlyPrice: v.monthlyPrice,
          annualPrice: v.annualPrice,
          currencyCode: v.currencyCode,
          trialDays: v.trialDays,
          isPublic: v.isPublic,
          isActive: v.isActive,
          sortOrder: v.sortOrder,
          maxCampuses: v.maxCampuses,
          maxUsers: v.maxUsers,
          maxStudents: v.maxStudents,
          maxFaculty: v.maxFaculty,
          maxStorageMb: v.maxStorageMb,
          features: v.features
        })
      : this.saasApi.createPlan(v);

    obs.subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogOpen.set(false);
        this.load();
        this.messages.add({ severity: 'success', summary: 'Plan Saved', detail: `${v.name} updated.` });
      },
      error: (err) => {
        this.saving.set(false);
        this.messages.add({ severity: 'error', summary: 'Save Failed', detail: parseApiError(err).detail });
      }
    });
  }
}
