import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import {
  AddBookCopyRequest,
  AllocateHostelBedRequest,
  AssignStudentTransportRequest,
  CheckoutHostelAllocationRequest,
  CreateBookReservationRequest,
  CreateHostelBuildingRequest,
  CreateHostelComplaintRequest,
  CreateHostelRoomRequest,
  CreateHostelVisitorRequest,
  CreateLibraryBookRequest,
  CreateTransportDriverRequest,
  CreateTransportRouteRequest,
  CreateTransportStopRequest,
  CreateTransportTripRequest,
  CreateTransportVehicleRequest,
  CreateVehicleMaintenanceRequest,
  GpsTelemetryPingRequest,
  GpsVehicleTelemetryDto,
  HostelAllocationDto,
  HostelBedDto,
  HostelBuildingDto,
  HostelComplaintDto,
  HostelMovementLogDto,
  HostelReportDto,
  HostelRoomDto,
  HostelVisitorLogDto,
  IssueBookRequest,
  LibraryBookCopyDto,
  LibraryBookDto,
  LibraryBookIssueDto,
  LibraryBookReservationDto,
  LibraryReportDto,
  RecordHostelMovementRequest,
  RenewBookIssueRequest,
  ResolveHostelComplaintRequest,
  ReturnBookIssueRequest,
  TransportDriverDto,
  TransportReportDto,
  TransportRouteDto,
  TransportStopDto,
  TransportStudentAssignmentDto,
  TransportTripScheduleDto,
  TransportVehicleDto,
  TransportVehicleMaintenanceDto,
  UpdateMaintenanceStatusRequest
} from './campus.models';

@Injectable({ providedIn: 'root' })
export class CampusApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/campus`;

  private params(collegeId?: string | null): HttpParams {
    let p = new HttpParams();
    if (collegeId) p = p.set('collegeId', collegeId);
    return p;
  }

  // ---- Library ----
  getLibraryBooks(collegeId?: string | null, search?: string): Observable<LibraryBookDto[]> {
    let p = this.params(collegeId);
    if (search) p = p.set('search', search);
    return this.http.get<LibraryBookDto[]>(`${this.baseUrl}/library/books`, { params: p });
  }

  createLibraryBook(payload: CreateLibraryBookRequest): Observable<LibraryBookDto> {
    return this.http.post<LibraryBookDto>(`${this.baseUrl}/library/books`, payload);
  }

  getCopyByBarcode(barcode: string, collegeId?: string | null): Observable<LibraryBookCopyDto> {
    return this.http.get<LibraryBookCopyDto>(
      `${this.baseUrl}/library/copies/barcode/${encodeURIComponent(barcode)}`,
      { params: this.params(collegeId) }
    );
  }

  addBookCopy(bookId: string, payload: AddBookCopyRequest): Observable<LibraryBookCopyDto> {
    return this.http.post<LibraryBookCopyDto>(`${this.baseUrl}/library/books/${bookId}/copies`, payload);
  }

  getLibraryIssues(
    collegeId?: string | null,
    studentId?: string | null,
    activeOnly = false
  ): Observable<LibraryBookIssueDto[]> {
    let p = this.params(collegeId).set('activeOnly', activeOnly);
    if (studentId) p = p.set('studentId', studentId);
    return this.http.get<LibraryBookIssueDto[]>(`${this.baseUrl}/library/issues`, { params: p });
  }

  issueBook(payload: IssueBookRequest): Observable<LibraryBookIssueDto> {
    return this.http.post<LibraryBookIssueDto>(`${this.baseUrl}/library/issues`, payload);
  }

  renewBookIssue(issueId: string, payload: RenewBookIssueRequest): Observable<LibraryBookIssueDto> {
    return this.http.post<LibraryBookIssueDto>(`${this.baseUrl}/library/issues/${issueId}/renew`, payload);
  }

  returnBookIssue(issueId: string, payload: ReturnBookIssueRequest): Observable<LibraryBookIssueDto> {
    return this.http.post<LibraryBookIssueDto>(`${this.baseUrl}/library/issues/${issueId}/return`, payload);
  }

  getLibraryReservations(collegeId?: string | null): Observable<LibraryBookReservationDto[]> {
    return this.http.get<LibraryBookReservationDto[]>(`${this.baseUrl}/library/reservations`, {
      params: this.params(collegeId)
    });
  }

  createLibraryReservation(payload: CreateBookReservationRequest): Observable<LibraryBookReservationDto> {
    return this.http.post<LibraryBookReservationDto>(`${this.baseUrl}/library/reservations`, payload);
  }

  cancelLibraryReservation(
    reservationId: string,
    collegeId?: string | null
  ): Observable<LibraryBookReservationDto> {
    return this.http.post<LibraryBookReservationDto>(
      `${this.baseUrl}/library/reservations/${reservationId}/cancel`,
      {},
      { params: this.params(collegeId) }
    );
  }

  getLibraryReport(collegeId?: string | null): Observable<LibraryReportDto> {
    return this.http.get<LibraryReportDto>(`${this.baseUrl}/library/reports`, {
      params: this.params(collegeId)
    });
  }

  exportLibraryReport(collegeId?: string | null): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/library/reports/export`, {
      params: this.params(collegeId),
      responseType: 'blob'
    });
  }

  // ---- Hostel ----
  getHostelBuildings(collegeId?: string | null): Observable<HostelBuildingDto[]> {
    return this.http.get<HostelBuildingDto[]>(`${this.baseUrl}/hostel/buildings`, {
      params: this.params(collegeId)
    });
  }

  createHostelBuilding(payload: CreateHostelBuildingRequest): Observable<HostelBuildingDto> {
    return this.http.post<HostelBuildingDto>(`${this.baseUrl}/hostel/buildings`, payload);
  }

  getHostelRooms(collegeId?: string | null, buildingId?: string | null): Observable<HostelRoomDto[]> {
    let p = this.params(collegeId);
    if (buildingId) p = p.set('buildingId', buildingId);
    return this.http.get<HostelRoomDto[]>(`${this.baseUrl}/hostel/rooms`, { params: p });
  }

  createHostelRoom(payload: CreateHostelRoomRequest): Observable<HostelRoomDto> {
    return this.http.post<HostelRoomDto>(`${this.baseUrl}/hostel/rooms`, payload);
  }

  getRoomBeds(roomId: string, collegeId?: string | null): Observable<HostelBedDto[]> {
    return this.http.get<HostelBedDto[]>(`${this.baseUrl}/hostel/rooms/${roomId}/beds`, {
      params: this.params(collegeId)
    });
  }

  getHostelAllocations(collegeId?: string | null): Observable<HostelAllocationDto[]> {
    return this.http.get<HostelAllocationDto[]>(`${this.baseUrl}/hostel/allocations`, {
      params: this.params(collegeId)
    });
  }

  allocateHostelBed(payload: AllocateHostelBedRequest): Observable<HostelAllocationDto> {
    return this.http.post<HostelAllocationDto>(`${this.baseUrl}/hostel/allocations`, payload);
  }

  checkoutHostelAllocation(
    allocationId: string,
    payload: CheckoutHostelAllocationRequest
  ): Observable<HostelAllocationDto> {
    return this.http.post<HostelAllocationDto>(
      `${this.baseUrl}/hostel/allocations/${allocationId}/checkout`,
      payload
    );
  }

  getHostelVisitors(collegeId?: string | null): Observable<HostelVisitorLogDto[]> {
    return this.http.get<HostelVisitorLogDto[]>(`${this.baseUrl}/hostel/visitors`, {
      params: this.params(collegeId)
    });
  }

  recordHostelVisitor(payload: CreateHostelVisitorRequest): Observable<HostelVisitorLogDto> {
    return this.http.post<HostelVisitorLogDto>(`${this.baseUrl}/hostel/visitors`, payload);
  }

  checkoutHostelVisitor(visitorId: string, collegeId?: string | null): Observable<HostelVisitorLogDto> {
    return this.http.post<HostelVisitorLogDto>(
      `${this.baseUrl}/hostel/visitors/${visitorId}/checkout`,
      {},
      { params: this.params(collegeId) }
    );
  }

  getHostelMovements(collegeId?: string | null, studentId?: string | null): Observable<HostelMovementLogDto[]> {
    let p = this.params(collegeId);
    if (studentId) p = p.set('studentId', studentId);
    return this.http.get<HostelMovementLogDto[]>(`${this.baseUrl}/hostel/movements`, { params: p });
  }

  recordHostelMovement(payload: RecordHostelMovementRequest): Observable<HostelMovementLogDto> {
    return this.http.post<HostelMovementLogDto>(`${this.baseUrl}/hostel/movements`, payload);
  }

  getHostelComplaints(collegeId?: string | null): Observable<HostelComplaintDto[]> {
    return this.http.get<HostelComplaintDto[]>(`${this.baseUrl}/hostel/complaints`, {
      params: this.params(collegeId)
    });
  }

  createHostelComplaint(payload: CreateHostelComplaintRequest): Observable<HostelComplaintDto> {
    return this.http.post<HostelComplaintDto>(`${this.baseUrl}/hostel/complaints`, payload);
  }

  resolveHostelComplaint(
    complaintId: string,
    payload: ResolveHostelComplaintRequest
  ): Observable<HostelComplaintDto> {
    return this.http.post<HostelComplaintDto>(
      `${this.baseUrl}/hostel/complaints/${complaintId}/resolve`,
      payload
    );
  }

  getHostelReport(collegeId?: string | null): Observable<HostelReportDto> {
    return this.http.get<HostelReportDto>(`${this.baseUrl}/hostel/reports`, {
      params: this.params(collegeId)
    });
  }

  exportHostelReport(collegeId?: string | null): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/hostel/reports/export`, {
      params: this.params(collegeId),
      responseType: 'blob'
    });
  }

  // ---- Transport ----
  getTransportDrivers(collegeId?: string | null): Observable<TransportDriverDto[]> {
    return this.http.get<TransportDriverDto[]>(`${this.baseUrl}/transport/drivers`, {
      params: this.params(collegeId)
    });
  }

  createTransportDriver(payload: CreateTransportDriverRequest): Observable<TransportDriverDto> {
    return this.http.post<TransportDriverDto>(`${this.baseUrl}/transport/drivers`, payload);
  }

  getTransportVehicles(collegeId?: string | null): Observable<TransportVehicleDto[]> {
    return this.http.get<TransportVehicleDto[]>(`${this.baseUrl}/transport/vehicles`, {
      params: this.params(collegeId)
    });
  }

  createTransportVehicle(payload: CreateTransportVehicleRequest): Observable<TransportVehicleDto> {
    return this.http.post<TransportVehicleDto>(`${this.baseUrl}/transport/vehicles`, payload);
  }

  getTransportRoutes(collegeId?: string | null): Observable<TransportRouteDto[]> {
    return this.http.get<TransportRouteDto[]>(`${this.baseUrl}/transport/routes`, {
      params: this.params(collegeId)
    });
  }

  createTransportRoute(payload: CreateTransportRouteRequest): Observable<TransportRouteDto> {
    return this.http.post<TransportRouteDto>(`${this.baseUrl}/transport/routes`, payload);
  }

  addTransportStop(routeId: string, payload: CreateTransportStopRequest): Observable<TransportStopDto> {
    return this.http.post<TransportStopDto>(`${this.baseUrl}/transport/routes/${routeId}/stops`, payload);
  }

  getTransportAssignments(collegeId?: string | null): Observable<TransportStudentAssignmentDto[]> {
    return this.http.get<TransportStudentAssignmentDto[]>(`${this.baseUrl}/transport/assignments`, {
      params: this.params(collegeId)
    });
  }

  assignStudentTransport(payload: AssignStudentTransportRequest): Observable<TransportStudentAssignmentDto> {
    return this.http.post<TransportStudentAssignmentDto>(`${this.baseUrl}/transport/assignments`, payload);
  }

  endTransportAssignment(
    assignmentId: string,
    collegeId?: string | null
  ): Observable<TransportStudentAssignmentDto> {
    return this.http.post<TransportStudentAssignmentDto>(
      `${this.baseUrl}/transport/assignments/${assignmentId}/end`,
      {},
      { params: this.params(collegeId) }
    );
  }

  getVehicleMaintenances(collegeId?: string | null): Observable<TransportVehicleMaintenanceDto[]> {
    return this.http.get<TransportVehicleMaintenanceDto[]>(`${this.baseUrl}/transport/maintenance`, {
      params: this.params(collegeId)
    });
  }

  createVehicleMaintenance(
    payload: CreateVehicleMaintenanceRequest
  ): Observable<TransportVehicleMaintenanceDto> {
    return this.http.post<TransportVehicleMaintenanceDto>(`${this.baseUrl}/transport/maintenance`, payload);
  }

  updateMaintenanceStatus(
    maintenanceId: string,
    payload: UpdateMaintenanceStatusRequest
  ): Observable<TransportVehicleMaintenanceDto> {
    return this.http.post<TransportVehicleMaintenanceDto>(
      `${this.baseUrl}/transport/maintenance/${maintenanceId}/status`,
      payload
    );
  }

  getTransportTrips(collegeId?: string | null): Observable<TransportTripScheduleDto[]> {
    return this.http.get<TransportTripScheduleDto[]>(`${this.baseUrl}/transport/trips`, {
      params: this.params(collegeId)
    });
  }

  createTransportTrip(payload: CreateTransportTripRequest): Observable<TransportTripScheduleDto> {
    return this.http.post<TransportTripScheduleDto>(`${this.baseUrl}/transport/trips`, payload);
  }

  getLiveFleetTelemetry(collegeId?: string | null): Observable<GpsVehicleTelemetryDto[]> {
    return this.http.get<GpsVehicleTelemetryDto[]>(`${this.baseUrl}/transport/gps/fleet`, {
      params: this.params(collegeId)
    });
  }

  pushGpsTelemetry(payload: GpsTelemetryPingRequest): Observable<GpsVehicleTelemetryDto> {
    return this.http.post<GpsVehicleTelemetryDto>(`${this.baseUrl}/transport/gps/ping`, payload);
  }

  getTransportReport(collegeId?: string | null): Observable<TransportReportDto> {
    return this.http.get<TransportReportDto>(`${this.baseUrl}/transport/reports`, {
      params: this.params(collegeId)
    });
  }

  exportTransportReport(collegeId?: string | null): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/transport/reports/export`, {
      params: this.params(collegeId),
      responseType: 'blob'
    });
  }
}
