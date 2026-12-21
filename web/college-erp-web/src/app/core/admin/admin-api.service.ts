import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { PagedResponse } from '@core/models/pagination.model';
import { Campus } from '@core/saas/saas.models';
import { ApiClientService } from '@core/services/api-client.service';
import {
  AcademicCalendarEvent,
  AcademicProgram,
  AcademicYear,
  AdminOverview,
  AdminPagedQuery,
  ApprovalWorkflow,
  Branch,
  Building,
  BulkImportResult,
  BulkUpsertWorkingDaysPayload,
  Classroom,
  CollegeNotice,
  Course,
  Department,
  DocumentTemplate,
  Holiday,
  Section,
  Semester,
  Subject,
  UpsertAcademicCalendarEventPayload,
  UpsertAcademicProgramPayload,
  UpsertAcademicYearPayload,
  UpsertApprovalWorkflowPayload,
  UpsertBranchPayload,
  UpsertBuildingPayload,
  UpsertClassroomPayload,
  UpsertCollegeNoticePayload,
  UpsertCoursePayload,
  UpsertDepartmentPayload,
  UpsertDocumentTemplatePayload,
  UpsertHolidayPayload,
  UpsertSectionPayload,
  UpsertSemesterPayload,
  UpsertSubjectPayload,
  WorkingDay
} from './admin.models';

@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private readonly api = inject(ApiClientService);
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getOverview(collegeId?: string | null): Observable<AdminOverview> {
    return this.api.get<AdminOverview>('/admin/overview', {
      params: collegeId ? { collegeId } : undefined
    });
  }

  getCampuses(collegeId: string): Observable<Campus[]> {
    return this.api.get<Campus[]>(`/colleges/${collegeId}/campuses`);
  }

  // Departments
  getDepartments(query: AdminPagedQuery): Observable<PagedResponse<Department>> {
    return this.api.getPaged<Department>('/admin/structure/departments', query, {
      params: this.extraParams(query)
    });
  }

  createDepartment(payload: UpsertDepartmentPayload): Observable<Department> {
    return this.api.post<Department, UpsertDepartmentPayload>('/admin/structure/departments', payload);
  }

  updateDepartment(id: string, payload: UpsertDepartmentPayload): Observable<Department> {
    return this.api.put<Department, UpsertDepartmentPayload>(`/admin/structure/departments/${id}`, payload);
  }

  deleteDepartment(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/structure/departments/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  importDepartments(file: File, collegeId?: string | null): Observable<BulkImportResult> {
    return this.postCsv('/admin/structure/departments/import', file, collegeId);
  }

  exportDepartments(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/structure/departments/export', query);
  }

  // Programs
  getPrograms(query: AdminPagedQuery): Observable<PagedResponse<AcademicProgram>> {
    return this.api.getPaged<AcademicProgram>('/admin/structure/programs', query, {
      params: this.extraParams(query)
    });
  }

  createProgram(payload: UpsertAcademicProgramPayload): Observable<AcademicProgram> {
    return this.api.post<AcademicProgram, UpsertAcademicProgramPayload>('/admin/structure/programs', payload);
  }

  updateProgram(id: string, payload: UpsertAcademicProgramPayload): Observable<AcademicProgram> {
    return this.api.put<AcademicProgram, UpsertAcademicProgramPayload>(
      `/admin/structure/programs/${id}`,
      payload
    );
  }

  deleteProgram(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/structure/programs/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  importPrograms(file: File, collegeId?: string | null): Observable<BulkImportResult> {
    return this.postCsv('/admin/structure/programs/import', file, collegeId);
  }

  exportPrograms(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/structure/programs/export', query);
  }

  // Courses
  getCourses(query: AdminPagedQuery): Observable<PagedResponse<Course>> {
    return this.api.getPaged<Course>('/admin/structure/courses', query, {
      params: this.extraParams(query)
    });
  }

  createCourse(payload: UpsertCoursePayload): Observable<Course> {
    return this.api.post<Course, UpsertCoursePayload>('/admin/structure/courses', payload);
  }

  updateCourse(id: string, payload: UpsertCoursePayload): Observable<Course> {
    return this.api.put<Course, UpsertCoursePayload>(`/admin/structure/courses/${id}`, payload);
  }

  deleteCourse(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/structure/courses/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  importCourses(file: File, collegeId?: string | null): Observable<BulkImportResult> {
    return this.postCsv('/admin/structure/courses/import', file, collegeId);
  }

  exportCourses(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/structure/courses/export', query);
  }

  // Branches
  getBranches(query: AdminPagedQuery): Observable<PagedResponse<Branch>> {
    return this.api.getPaged<Branch>('/admin/structure/branches', query, {
      params: this.extraParams(query)
    });
  }

  createBranch(payload: UpsertBranchPayload): Observable<Branch> {
    return this.api.post<Branch, UpsertBranchPayload>('/admin/structure/branches', payload);
  }

  updateBranch(id: string, payload: UpsertBranchPayload): Observable<Branch> {
    return this.api.put<Branch, UpsertBranchPayload>(`/admin/structure/branches/${id}`, payload);
  }

  deleteBranch(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/structure/branches/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  importBranches(file: File, collegeId?: string | null): Observable<BulkImportResult> {
    return this.postCsv('/admin/structure/branches/import', file, collegeId);
  }

  exportBranches(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/structure/branches/export', query);
  }

  // Subjects
  getSubjects(query: AdminPagedQuery): Observable<PagedResponse<Subject>> {
    return this.api.getPaged<Subject>('/admin/structure/subjects', query, {
      params: this.extraParams(query)
    });
  }

  createSubject(payload: UpsertSubjectPayload): Observable<Subject> {
    return this.api.post<Subject, UpsertSubjectPayload>('/admin/structure/subjects', payload);
  }

  updateSubject(id: string, payload: UpsertSubjectPayload): Observable<Subject> {
    return this.api.put<Subject, UpsertSubjectPayload>(`/admin/structure/subjects/${id}`, payload);
  }

  deleteSubject(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/structure/subjects/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  importSubjects(file: File, collegeId?: string | null): Observable<BulkImportResult> {
    return this.postCsv('/admin/structure/subjects/import', file, collegeId);
  }

  exportSubjects(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/structure/subjects/export', query);
  }

  // Sections
  getSections(query: AdminPagedQuery): Observable<PagedResponse<Section>> {
    return this.api.getPaged<Section>('/admin/structure/sections', query, {
      params: this.extraParams(query)
    });
  }

  createSection(payload: UpsertSectionPayload): Observable<Section> {
    return this.api.post<Section, UpsertSectionPayload>('/admin/structure/sections', payload);
  }

  updateSection(id: string, payload: UpsertSectionPayload): Observable<Section> {
    return this.api.put<Section, UpsertSectionPayload>(`/admin/structure/sections/${id}`, payload);
  }

  deleteSection(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/structure/sections/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  exportSections(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/structure/sections/export', query);
  }

  // Buildings
  getBuildings(query: AdminPagedQuery): Observable<PagedResponse<Building>> {
    return this.api.getPaged<Building>('/admin/buildings', query, {
      params: this.extraParams(query)
    });
  }

  createBuilding(payload: UpsertBuildingPayload): Observable<Building> {
    return this.api.post<Building, UpsertBuildingPayload>('/admin/buildings', payload);
  }

  updateBuilding(id: string, payload: UpsertBuildingPayload): Observable<Building> {
    return this.api.put<Building, UpsertBuildingPayload>(`/admin/buildings/${id}`, payload);
  }

  deleteBuilding(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/buildings/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  importBuildings(file: File, collegeId?: string | null): Observable<BulkImportResult> {
    return this.postCsv('/admin/buildings/import', file, collegeId);
  }

  exportBuildings(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/buildings/export', query);
  }

  // Classrooms
  getClassrooms(query: AdminPagedQuery): Observable<PagedResponse<Classroom>> {
    return this.api.getPaged<Classroom>('/admin/classrooms', query, {
      params: this.extraParams(query)
    });
  }

  createClassroom(payload: UpsertClassroomPayload): Observable<Classroom> {
    return this.api.post<Classroom, UpsertClassroomPayload>('/admin/classrooms', payload);
  }

  updateClassroom(id: string, payload: UpsertClassroomPayload): Observable<Classroom> {
    return this.api.put<Classroom, UpsertClassroomPayload>(`/admin/classrooms/${id}`, payload);
  }

  deleteClassroom(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/classrooms/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  importClassrooms(file: File, collegeId?: string | null): Observable<BulkImportResult> {
    return this.postCsv('/admin/classrooms/import', file, collegeId);
  }

  exportClassrooms(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/classrooms/export', query);
  }

  // Academic Years
  getAcademicYears(query: AdminPagedQuery): Observable<PagedResponse<AcademicYear>> {
    return this.api.getPaged<AcademicYear>('/admin/academic-years', query, {
      params: this.extraParams(query)
    });
  }

  createAcademicYear(payload: UpsertAcademicYearPayload): Observable<AcademicYear> {
    return this.api.post<AcademicYear, UpsertAcademicYearPayload>('/admin/academic-years', payload);
  }

  updateAcademicYear(id: string, payload: UpsertAcademicYearPayload): Observable<AcademicYear> {
    return this.api.put<AcademicYear, UpsertAcademicYearPayload>(`/admin/academic-years/${id}`, payload);
  }

  deleteAcademicYear(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/academic-years/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  exportAcademicYears(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/academic-years/export', query);
  }

  // Semesters
  getSemesters(query: AdminPagedQuery): Observable<PagedResponse<Semester>> {
    return this.api.getPaged<Semester>('/admin/semesters', query, {
      params: this.extraParams(query)
    });
  }

  createSemester(payload: UpsertSemesterPayload): Observable<Semester> {
    return this.api.post<Semester, UpsertSemesterPayload>('/admin/semesters', payload);
  }

  updateSemester(id: string, payload: UpsertSemesterPayload): Observable<Semester> {
    return this.api.put<Semester, UpsertSemesterPayload>(`/admin/semesters/${id}`, payload);
  }

  deleteSemester(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/semesters/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  exportSemesters(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/semesters/export', query);
  }

  // Holidays
  getHolidays(query: AdminPagedQuery): Observable<PagedResponse<Holiday>> {
    return this.api.getPaged<Holiday>('/admin/holidays', query, {
      params: this.extraParams(query)
    });
  }

  createHoliday(payload: UpsertHolidayPayload): Observable<Holiday> {
    return this.api.post<Holiday, UpsertHolidayPayload>('/admin/holidays', payload);
  }

  updateHoliday(id: string, payload: UpsertHolidayPayload): Observable<Holiday> {
    return this.api.put<Holiday, UpsertHolidayPayload>(`/admin/holidays/${id}`, payload);
  }

  deleteHoliday(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/holidays/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  importHolidays(file: File, collegeId?: string | null): Observable<BulkImportResult> {
    return this.postCsv('/admin/holidays/import', file, collegeId);
  }

  exportHolidays(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/holidays/export', query);
  }

  // Working Days
  getWorkingDays(collegeId?: string | null, campusId?: string | null): Observable<WorkingDay[]> {
    return this.api.get<WorkingDay[]>('/admin/working-days', {
      params: {
        collegeId: collegeId ?? undefined,
        campusId: campusId ?? undefined
      }
    });
  }

  upsertWorkingDays(payload: BulkUpsertWorkingDaysPayload): Observable<WorkingDay[]> {
    return this.api.put<WorkingDay[], BulkUpsertWorkingDaysPayload>('/admin/working-days', payload);
  }

  // Calendar Events
  getCalendarEvents(query: AdminPagedQuery): Observable<PagedResponse<AcademicCalendarEvent>> {
    return this.api.getPaged<AcademicCalendarEvent>('/admin/calendar-events', query, {
      params: this.extraParams(query)
    });
  }

  createCalendarEvent(payload: UpsertAcademicCalendarEventPayload): Observable<AcademicCalendarEvent> {
    return this.api.post<AcademicCalendarEvent, UpsertAcademicCalendarEventPayload>(
      '/admin/calendar-events',
      payload
    );
  }

  updateCalendarEvent(
    id: string,
    payload: UpsertAcademicCalendarEventPayload
  ): Observable<AcademicCalendarEvent> {
    return this.api.put<AcademicCalendarEvent, UpsertAcademicCalendarEventPayload>(
      `/admin/calendar-events/${id}`,
      payload
    );
  }

  deleteCalendarEvent(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/calendar-events/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  importCalendarEvents(file: File, collegeId?: string | null): Observable<BulkImportResult> {
    return this.postCsv('/admin/calendar-events/import', file, collegeId);
  }

  exportCalendarEvents(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/calendar-events/export', query);
  }

  // Notices
  getNotices(query: AdminPagedQuery): Observable<PagedResponse<CollegeNotice>> {
    return this.api.getPaged<CollegeNotice>('/admin/notices', query, {
      params: this.extraParams(query)
    });
  }

  createNotice(payload: UpsertCollegeNoticePayload): Observable<CollegeNotice> {
    return this.api.post<CollegeNotice, UpsertCollegeNoticePayload>('/admin/notices', payload);
  }

  updateNotice(id: string, payload: UpsertCollegeNoticePayload): Observable<CollegeNotice> {
    return this.api.put<CollegeNotice, UpsertCollegeNoticePayload>(`/admin/notices/${id}`, payload);
  }

  deleteNotice(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/notices/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  exportNotices(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/notices/export', query);
  }

  // Document Templates
  getDocumentTemplates(query: AdminPagedQuery): Observable<PagedResponse<DocumentTemplate>> {
    return this.api.getPaged<DocumentTemplate>('/admin/document-templates', query, {
      params: this.extraParams(query)
    });
  }

  createDocumentTemplate(payload: UpsertDocumentTemplatePayload): Observable<DocumentTemplate> {
    return this.api.post<DocumentTemplate, UpsertDocumentTemplatePayload>(
      '/admin/document-templates',
      payload
    );
  }

  updateDocumentTemplate(id: string, payload: UpsertDocumentTemplatePayload): Observable<DocumentTemplate> {
    return this.api.put<DocumentTemplate, UpsertDocumentTemplatePayload>(
      `/admin/document-templates/${id}`,
      payload
    );
  }

  deleteDocumentTemplate(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/document-templates/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  exportDocumentTemplates(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/document-templates/export', query);
  }

  // Approval Workflows
  getApprovalWorkflows(query: AdminPagedQuery): Observable<PagedResponse<ApprovalWorkflow>> {
    return this.api.getPaged<ApprovalWorkflow>('/admin/approval-workflows', query, {
      params: this.extraParams(query)
    });
  }

  createApprovalWorkflow(payload: UpsertApprovalWorkflowPayload): Observable<ApprovalWorkflow> {
    return this.api.post<ApprovalWorkflow, UpsertApprovalWorkflowPayload>(
      '/admin/approval-workflows',
      payload
    );
  }

  updateApprovalWorkflow(id: string, payload: UpsertApprovalWorkflowPayload): Observable<ApprovalWorkflow> {
    return this.api.put<ApprovalWorkflow, UpsertApprovalWorkflowPayload>(
      `/admin/approval-workflows/${id}`,
      payload
    );
  }

  deleteApprovalWorkflow(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete<void>(`/admin/approval-workflows/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  exportApprovalWorkflows(query: AdminPagedQuery): Observable<Blob> {
    return this.getBlob('/admin/approval-workflows/export', query);
  }

  downloadBlob(blob: Blob, filename: string): void {
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    link.click();
    URL.revokeObjectURL(url);
  }

  private postCsv(endpoint: string, file: File, collegeId?: string | null): Observable<BulkImportResult> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    let params = new HttpParams();
    if (collegeId) {
      params = params.set('collegeId', collegeId);
    }
    return this.http.post<BulkImportResult>(`${this.baseUrl}${endpoint}`, formData, { params });
  }

  private getBlob(endpoint: string, query: AdminPagedQuery): Observable<Blob> {
    let params = new HttpParams()
      .set('pageNumber', query.pageNumber)
      .set('pageSize', query.pageSize);
    if (query.searchTerm?.trim()) params = params.set('searchTerm', query.searchTerm.trim());
    if (query.sortBy) params = params.set('sortBy', query.sortBy);
    if (query.sortDirection) params = params.set('sortDirection', query.sortDirection);
    if (query.collegeId) params = params.set('collegeId', query.collegeId);
    if (query.isActive !== undefined && query.isActive !== null) {
      params = params.set('isActive', String(query.isActive));
    }
    if (query.parentId) params = params.set('parentId', query.parentId);
    if (query.secondaryParentId) params = params.set('secondaryParentId', query.secondaryParentId);
    if (query.category) params = params.set('category', query.category);
    if (query.status) params = params.set('status', query.status);

    return this.http.get(`${this.baseUrl}${endpoint}`, { params, responseType: 'blob' });
  }

  private extraParams(query: AdminPagedQuery): Record<string, string | boolean | undefined> {
    return {
      collegeId: query.collegeId ?? undefined,
      isActive: query.isActive ?? undefined,
      parentId: query.parentId ?? undefined,
      secondaryParentId: query.secondaryParentId ?? undefined,
      category: query.category ?? undefined,
      status: query.status ?? undefined
    };
  }
}
