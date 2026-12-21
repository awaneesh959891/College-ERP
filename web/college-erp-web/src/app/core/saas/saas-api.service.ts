import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { PagedResponse } from '@core/models/pagination.model';
import {
  AcademicSystemType,
  BillingCycle,
  Campus,
  CollegeDetail,
  CollegeFeatureOverride,
  CollegeListItem,
  CollegeSetting,
  CollegeStatus,
  CollegeSubscription,
  CreateCollegePayload,
  GradingScaleType,
  RegisterCollegePayload,
  SaasAuditLog,
  SaasDashboard,
  SaasFeatureDefinition,
  SubscriptionPlan,
  TenantDataExport,
  TenantEntitlements
} from './saas.models';

@Injectable({ providedIn: 'root' })
export class SaasApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getDashboard(): Observable<SaasDashboard> {
    return this.http.get<SaasDashboard>(`${this.baseUrl}/saas/dashboard`);
  }

  getColleges(query: {
    pageNumber: number;
    pageSize: number;
    searchTerm?: string;
    status?: CollegeStatus | null;
    subscriptionPlanId?: string | null;
    sortBy?: string;
    sortDirection?: string;
  }): Observable<PagedResponse<CollegeListItem>> {
    let params = new HttpParams()
      .set('pageNumber', query.pageNumber)
      .set('pageSize', query.pageSize);
    if (query.searchTerm) params = params.set('searchTerm', query.searchTerm);
    if (query.status) params = params.set('status', query.status);
    if (query.subscriptionPlanId) params = params.set('subscriptionPlanId', query.subscriptionPlanId);
    if (query.sortBy) params = params.set('sortBy', query.sortBy);
    if (query.sortDirection) params = params.set('sortDirection', query.sortDirection);
    return this.http.get<PagedResponse<CollegeListItem>>(`${this.baseUrl}/colleges`, { params });
  }

  getCollegeById(collegeId: string): Observable<CollegeDetail> {
    return this.http.get<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}`);
  }

  getCurrentCollege(): Observable<CollegeDetail> {
    return this.http.get<CollegeDetail>(`${this.baseUrl}/colleges/current`);
  }

  registerCollege(payload: RegisterCollegePayload): Observable<CollegeDetail> {
    return this.http.post<CollegeDetail>(`${this.baseUrl}/colleges/register`, payload);
  }

  createCollege(payload: CreateCollegePayload): Observable<CollegeDetail> {
    return this.http.post<CollegeDetail>(`${this.baseUrl}/colleges`, payload);
  }

  approveCollege(collegeId: string, activateImmediately = true): Observable<CollegeDetail> {
    return this.http.post<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/approve`, {
      activateImmediately
    });
  }

  rejectCollege(collegeId: string, reason: string): Observable<CollegeDetail> {
    return this.http.post<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/reject`, { reason });
  }

  activateCollege(collegeId: string): Observable<CollegeDetail> {
    return this.http.post<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/activate`, {});
  }

  deactivateCollege(collegeId: string): Observable<CollegeDetail> {
    return this.http.post<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/deactivate`, {});
  }

  suspendCollege(collegeId: string, reason: string): Observable<CollegeDetail> {
    return this.http.post<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/suspend`, { reason });
  }

  resumeCollege(collegeId: string): Observable<CollegeDetail> {
    return this.http.post<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/resume`, {});
  }

  updateProfile(
    collegeId: string,
    payload: {
      name: string;
      shortName?: string | null;
      affiliationNumber?: string | null;
      accreditationGrade?: string | null;
      establishedYear?: number | null;
      websiteUrl?: string | null;
    }
  ): Observable<CollegeDetail> {
    return this.http.put<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/profile`, payload);
  }

  updateContact(
    collegeId: string,
    payload: {
      primaryContactName: string;
      primaryEmail: string;
      supportEmail?: string | null;
      phoneNumber?: string | null;
      addressLine1?: string | null;
      addressLine2?: string | null;
      city?: string | null;
      state?: string | null;
      country?: string | null;
      postalCode?: string | null;
    }
  ): Observable<CollegeDetail> {
    return this.http.put<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/contact`, payload);
  }

  updateBranding(
    collegeId: string,
    payload: {
      primaryColor: string;
      secondaryColor: string;
      accentColor: string;
      themeMode: string;
      customDomain?: string | null;
      customCssNotes?: string | null;
    }
  ): Observable<CollegeDetail> {
    return this.http.put<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/branding`, payload);
  }

  uploadLogo(collegeId: string, file: File): Observable<CollegeDetail> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/logo`, formData);
  }

  getLogoUrl(collegeId: string, cacheBust?: string | number): string {
    const base = `${this.baseUrl}/colleges/${collegeId}/logo`;
    return cacheBust !== undefined ? `${base}?v=${cacheBust}` : base;
  }

  updateAcademicConfig(
    collegeId: string,
    payload: {
      academicYearStartMonth: string;
      currentAcademicYear: string;
      academicSystem: AcademicSystemType;
      gradingScale: GradingScaleType;
      minimumAttendancePercentage: number;
      timeZone: string;
      currencyCode: string;
      locale: string;
    }
  ): Observable<CollegeDetail> {
    return this.http.put<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/academic-config`, payload);
  }

  updateOnboarding(collegeId: string, step: number, markActive = false): Observable<CollegeDetail> {
    return this.http.put<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/onboarding`, {
      step,
      markActive
    });
  }

  assignCollegeAdmin(
    collegeId: string,
    payload: { email: string; firstName: string; lastName: string; assignAsOwner: boolean }
  ): Observable<CollegeDetail> {
    return this.http.post<CollegeDetail>(`${this.baseUrl}/colleges/${collegeId}/assign-admin`, payload);
  }

  createCampus(
    collegeId: string,
    payload: {
      code: string;
      name: string;
      addressLine1?: string | null;
      city?: string | null;
      state?: string | null;
      country?: string | null;
      postalCode?: string | null;
      phoneNumber?: string | null;
      email?: string | null;
      studentCapacity?: number | null;
      isMainCampus: boolean;
    }
  ): Observable<Campus> {
    return this.http.post<Campus>(`${this.baseUrl}/colleges/${collegeId}/campuses`, payload);
  }

  updateCampus(
    collegeId: string,
    campusId: string,
    payload: {
      name: string;
      addressLine1?: string | null;
      city?: string | null;
      state?: string | null;
      country?: string | null;
      postalCode?: string | null;
      phoneNumber?: string | null;
      email?: string | null;
      studentCapacity?: number | null;
      isMainCampus: boolean;
      isActive: boolean;
    }
  ): Observable<Campus> {
    return this.http.put<Campus>(`${this.baseUrl}/colleges/${collegeId}/campuses/${campusId}`, payload);
  }

  deleteCampus(collegeId: string, campusId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/colleges/${collegeId}/campuses/${campusId}`);
  }

  getSettings(collegeId: string): Observable<CollegeSetting[]> {
    return this.http.get<CollegeSetting[]>(`${this.baseUrl}/colleges/${collegeId}/settings`);
  }

  upsertSetting(
    collegeId: string,
    payload: {
      category: string;
      key: string;
      value: string;
      valueType: string;
      description?: string | null;
      isSecret: boolean;
    }
  ): Observable<CollegeSetting> {
    return this.http.put<CollegeSetting>(`${this.baseUrl}/colleges/${collegeId}/settings`, payload);
  }

  deleteSetting(collegeId: string, settingId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/colleges/${collegeId}/settings/${settingId}`);
  }

  getTenantAuditLogs(
    collegeId: string,
    query: { pageNumber: number; pageSize: number; searchTerm?: string; sortDirection?: string }
  ): Observable<PagedResponse<SaasAuditLog>> {
    let params = new HttpParams()
      .set('pageNumber', query.pageNumber)
      .set('pageSize', query.pageSize);
    if (query.searchTerm) params = params.set('searchTerm', query.searchTerm);
    if (query.sortDirection) params = params.set('sortDirection', query.sortDirection);
    return this.http.get<PagedResponse<SaasAuditLog>>(`${this.baseUrl}/colleges/${collegeId}/audit-logs`, { params });
  }

  getExports(collegeId: string): Observable<TenantDataExport[]> {
    return this.http.get<TenantDataExport[]>(`${this.baseUrl}/colleges/${collegeId}/exports`);
  }

  requestExport(collegeId: string, includeSectionsCsv = 'all'): Observable<TenantDataExport> {
    return this.http.post<TenantDataExport>(`${this.baseUrl}/colleges/${collegeId}/exports`, {
      includeSectionsCsv
    });
  }

  downloadExport(collegeId: string, exportId: string): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/colleges/${collegeId}/exports/${exportId}/download`, {
      responseType: 'blob'
    });
  }

  getPublicPlans(): Observable<SubscriptionPlan[]> {
    return this.http.get<SubscriptionPlan[]>(`${this.baseUrl}/subscriptions/plans/public`);
  }

  getPlans(): Observable<SubscriptionPlan[]> {
    return this.http.get<SubscriptionPlan[]>(`${this.baseUrl}/subscriptions/plans`);
  }

  createPlan(payload: Omit<SubscriptionPlan, 'id' | 'activeCollegeCount'>): Observable<SubscriptionPlan> {
    return this.http.post<SubscriptionPlan>(`${this.baseUrl}/subscriptions/plans`, payload);
  }

  updatePlan(
    planId: string,
    payload: Omit<SubscriptionPlan, 'id' | 'code' | 'activeCollegeCount'>
  ): Observable<SubscriptionPlan> {
    return this.http.put<SubscriptionPlan>(`${this.baseUrl}/subscriptions/plans/${planId}`, payload);
  }

  getFeatureCatalog(): Observable<SaasFeatureDefinition[]> {
    return this.http.get<SaasFeatureDefinition[]>(`${this.baseUrl}/subscriptions/features`);
  }

  getEffectiveEntitlements(collegeId?: string | null): Observable<TenantEntitlements> {
    let params = new HttpParams();
    if (collegeId) {
      params = params.set('collegeId', collegeId);
    }
    return this.http.get<TenantEntitlements>(`${this.baseUrl}/subscriptions/entitlements`, { params });
  }

  assignOrChangePlan(
    collegeId: string,
    payload: {
      subscriptionPlanId: string;
      billingCycle: BillingCycle;
      autoRenew: boolean;
      customMaxCampuses?: number | null;
      customMaxUsers?: number | null;
      customMaxStudents?: number | null;
      customMaxFaculty?: number | null;
      customMaxStorageMb?: number | null;
      notes?: string | null;
    }
  ): Observable<CollegeSubscription> {
    return this.http.put<CollegeSubscription>(`${this.baseUrl}/subscriptions/colleges/${collegeId}/plan`, payload);
  }

  transitionSubscriptionLifecycle(
    collegeId: string,
    payload: { action: string; extraTrialDays?: number | null; notes?: string | null }
  ): Observable<CollegeSubscription> {
    return this.http.post<CollegeSubscription>(`${this.baseUrl}/subscriptions/colleges/${collegeId}/lifecycle`, payload);
  }

  getFeatureOverrides(collegeId: string): Observable<CollegeFeatureOverride[]> {
    return this.http.get<CollegeFeatureOverride[]>(`${this.baseUrl}/subscriptions/colleges/${collegeId}/features`);
  }

  setFeatureOverrides(
    collegeId: string,
    overrides: { featureKey: string; isEnabled: boolean; reason?: string | null }[]
  ): Observable<CollegeFeatureOverride[]> {
    return this.http.put<CollegeFeatureOverride[]>(
      `${this.baseUrl}/subscriptions/colleges/${collegeId}/features`,
      { overrides }
    );
  }
}
