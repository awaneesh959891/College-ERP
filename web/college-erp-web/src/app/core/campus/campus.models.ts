export type BookCopyStatus = 'Available' | 'Issued' | 'Reserved' | 'Damaged' | 'Lost';
export type BookCirculationStatus = 'Issued' | 'Returned' | 'Overdue' | 'Lost';
export type BookReservationStatus = 'Active' | 'Fulfilled' | 'Cancelled' | 'Expired';

export type HostelGenderPolicy = 'CoEd' | 'Boys' | 'Girls';
export type HostelRoomType = 'Single' | 'Double' | 'Triple' | 'Dormitory';
export type HostelBedStatus = 'Available' | 'Occupied' | 'Maintenance';
export type HostelAllocationStatus = 'Active' | 'CheckedOut' | 'Cancelled';
export type HostelComplaintStatus = 'Open' | 'InProgress' | 'Resolved' | 'Dismissed';
export type HostelCheckMovementType = 'CheckIn' | 'CheckOut' | 'GateOut' | 'GateReturn';

export type VehicleStatus = 'Active' | 'InMaintenance' | 'Retired';
export type MaintenanceStatus = 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled';
export type TripDirection = 'InboundToCampus' | 'OutboundFromCampus';
export type TransportAssignmentStatus = 'Active' | 'Ended' | 'Suspended';

export interface LibraryBookCopyDto {
  id: string;
  libraryBookId: string;
  bookTitle: string;
  isbn: string;
  accessionNumber: string;
  barcode: string;
  condition: string;
  status: BookCopyStatus;
}

export interface LibraryBookDto {
  id: string;
  isbn: string;
  title: string;
  author: string;
  publisher?: string | null;
  publicationYear?: number | null;
  category: string;
  shelfLocation?: string | null;
  dailyPenaltyRate: number;
  loanPeriodDays: number;
  maxRenewalsAllowed: number;
  isActive: boolean;
  totalCopies: number;
  availableCopies: number;
  copies: LibraryBookCopyDto[];
}

export interface CreateLibraryBookRequest {
  collegeId?: string | null;
  isbn: string;
  title: string;
  author: string;
  publisher?: string | null;
  publicationYear?: number | null;
  category: string;
  shelfLocation?: string | null;
  dailyPenaltyRate: number;
  loanPeriodDays: number;
  maxRenewalsAllowed: number;
  initialCopyCount?: number;
  barcodePrefix?: string | null;
}

export interface AddBookCopyRequest {
  collegeId?: string | null;
  accessionNumber: string;
  barcode: string;
  condition?: string | null;
}

export interface LibraryBookIssueDto {
  id: string;
  issueNumber: string;
  libraryBookId: string;
  bookTitle: string;
  isbn: string;
  libraryBookCopyId: string;
  barcode: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  issuedDate: string;
  dueDate: string;
  returnedDate?: string | null;
  renewalCount: number;
  status: BookCirculationStatus;
  penaltyAmount: number;
  penaltyPaid: boolean;
  issuedBy: string;
  returnedTo?: string | null;
  remarks?: string | null;
}

export interface IssueBookRequest {
  collegeId?: string | null;
  studentId: string;
  bookCopyId?: string | null;
  barcode?: string | null;
  customDueDate?: string | null;
  remarks?: string | null;
}

export interface RenewBookIssueRequest {
  collegeId?: string | null;
  extendDays?: number | null;
}

export interface ReturnBookIssueRequest {
  collegeId?: string | null;
  returnedDate?: string | null;
  remarks?: string | null;
  waivePenalty?: boolean;
}

export interface LibraryBookReservationDto {
  id: string;
  reservationNumber: string;
  libraryBookId: string;
  bookTitle: string;
  isbn: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  reservedAtUtc: string;
  expiresOnDate: string;
  status: BookReservationStatus;
  notes?: string | null;
}

export interface CreateBookReservationRequest {
  collegeId?: string | null;
  libraryBookId: string;
  studentId?: string | null;
  expiresOnDate?: string | null;
  notes?: string | null;
}

export interface LibraryReportDto {
  collegeName: string;
  totalTitles: number;
  totalCopies: number;
  availableCopies: number;
  activeIssuesCount: number;
  overdueIssuesCount: number;
  activeReservationsCount: number;
  totalLatePenaltiesAssessed: number;
  topTitles: LibraryBookDto[];
}

export interface HostelBuildingDto {
  id: string;
  campusId?: string | null;
  code: string;
  name: string;
  genderPolicy: HostelGenderPolicy;
  totalFloors: number;
  wardenName: string;
  wardenPhone: string;
  isActive: boolean;
  roomsCount: number;
  totalBedsCount: number;
  occupiedBedsCount: number;
}

export interface CreateHostelBuildingRequest {
  collegeId?: string | null;
  campusId?: string | null;
  code: string;
  name: string;
  genderPolicy: HostelGenderPolicy;
  totalFloors: number;
  wardenName: string;
  wardenPhone: string;
}

export interface HostelBedDto {
  id: string;
  hostelBuildingId: string;
  hostelRoomId: string;
  roomNumber: string;
  bedCode: string;
  status: HostelBedStatus;
  currentStudentId?: string | null;
  currentStudentName?: string | null;
}

export interface HostelRoomDto {
  id: string;
  hostelBuildingId: string;
  buildingName: string;
  roomNumber: string;
  floorNumber: number;
  roomType: HostelRoomType;
  capacity: number;
  monthlyFeeAmount: number;
  hasAc: boolean;
  isActive: boolean;
  availableBedsCount: number;
  beds: HostelBedDto[];
}

export interface CreateHostelRoomRequest {
  collegeId?: string | null;
  hostelBuildingId: string;
  roomNumber: string;
  floorNumber: number;
  roomType: HostelRoomType;
  capacity: number;
  monthlyFeeAmount: number;
  hasAc: boolean;
}

export interface HostelAllocationDto {
  id: string;
  allocationNumber: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  hostelBuildingId: string;
  buildingName: string;
  hostelRoomId: string;
  roomNumber: string;
  hostelBedId: string;
  bedCode: string;
  checkInDate: string;
  checkOutDate?: string | null;
  monthlyFeeAmount: number;
  feeStatus: string;
  status: HostelAllocationStatus;
  remarks?: string | null;
}

export interface AllocateHostelBedRequest {
  collegeId?: string | null;
  studentId: string;
  hostelBedId: string;
  checkInDate?: string | null;
  remarks?: string | null;
}

export interface CheckoutHostelAllocationRequest {
  collegeId?: string | null;
  checkOutDate?: string | null;
  remarks?: string | null;
}

export interface HostelVisitorLogDto {
  id: string;
  hostelBuildingId: string;
  buildingName: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  visitorName: string;
  relationship: string;
  visitorPhone: string;
  purpose: string;
  checkedInAtUtc: string;
  checkedOutAtUtc?: string | null;
  recordedBy: string;
}

export interface CreateHostelVisitorRequest {
  collegeId?: string | null;
  hostelBuildingId: string;
  studentId: string;
  visitorName: string;
  relationship: string;
  visitorPhone: string;
  purpose: string;
}

export interface HostelComplaintDto {
  id: string;
  complaintNumber: string;
  hostelBuildingId: string;
  buildingName: string;
  hostelRoomId?: string | null;
  roomNumber?: string | null;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  category: string;
  title: string;
  description: string;
  status: HostelComplaintStatus;
  resolutionNotes?: string | null;
  resolvedBy?: string | null;
  resolvedAtUtc?: string | null;
}

export interface CreateHostelComplaintRequest {
  collegeId?: string | null;
  hostelBuildingId: string;
  hostelRoomId?: string | null;
  studentId?: string | null;
  category: string;
  title: string;
  description: string;
}

export interface ResolveHostelComplaintRequest {
  collegeId?: string | null;
  status: HostelComplaintStatus;
  resolutionNotes?: string | null;
}

export interface HostelMovementLogDto {
  id: string;
  hostelBuildingId: string;
  buildingName: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  movementType: HostelCheckMovementType;
  recordedAtUtc: string;
  notes?: string | null;
  recordedBy: string;
}

export interface RecordHostelMovementRequest {
  collegeId?: string | null;
  hostelBuildingId: string;
  studentId: string;
  movementType: HostelCheckMovementType;
  notes?: string | null;
}

export interface HostelReportDto {
  collegeName: string;
  totalBuildings: number;
  totalRooms: number;
  totalBeds: number;
  occupiedBeds: number;
  availableBeds: number;
  occupancyRatePercent: number;
  openComplaintsCount: number;
  activeVisitorsCount: number;
  monthlyFeeBillingTotal: number;
  buildings: HostelBuildingDto[];
}

export interface TransportDriverDto {
  id: string;
  employeeCode: string;
  fullName: string;
  phoneNumber: string;
  licenseNumber: string;
  licenseExpiryDate: string;
  isActive: boolean;
}

export interface CreateTransportDriverRequest {
  collegeId?: string | null;
  employeeCode: string;
  fullName: string;
  phoneNumber: string;
  licenseNumber: string;
  licenseExpiryDate: string;
}

export interface TransportVehicleDto {
  id: string;
  registrationNumber: string;
  vehicleCode: string;
  modelName: string;
  seatingCapacity: number;
  primaryDriverId?: string | null;
  primaryDriverName?: string | null;
  gpsDeviceId?: string | null;
  lastLatitude?: number | null;
  lastLongitude?: number | null;
  lastSpeedKmh?: number | null;
  lastGpsPingAtUtc?: string | null;
  status: VehicleStatus;
}

export interface CreateTransportVehicleRequest {
  collegeId?: string | null;
  registrationNumber: string;
  vehicleCode: string;
  modelName: string;
  seatingCapacity: number;
  primaryDriverId?: string | null;
  gpsDeviceId?: string | null;
}

export interface TransportStopDto {
  id: string;
  transportRouteId: string;
  stopName: string;
  stopOrder: number;
  morningPickupTime: string;
  eveningDropTime: string;
  routeDistanceKm?: number | null;
  overrideMonthlyFee?: number | null;
}

export interface TransportRouteDto {
  id: string;
  code: string;
  name: string;
  vehicleId?: string | null;
  vehicleCode?: string | null;
  driverId?: string | null;
  driverName?: string | null;
  startPoint: string;
  endPoint: string;
  monthlyFeeAmount: number;
  isActive: boolean;
  assignedStudentsCount: number;
  stops: TransportStopDto[];
}

export interface CreateTransportRouteRequest {
  collegeId?: string | null;
  code: string;
  name: string;
  vehicleId?: string | null;
  driverId?: string | null;
  startPoint: string;
  endPoint: string;
  monthlyFeeAmount: number;
}

export interface CreateTransportStopRequest {
  collegeId?: string | null;
  stopName: string;
  stopOrder: number;
  morningPickupTime: string;
  eveningDropTime: string;
  routeDistanceKm?: number | null;
  overrideMonthlyFee?: number | null;
}

export interface TransportStudentAssignmentDto {
  id: string;
  passNumber: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  transportRouteId: string;
  routeName: string;
  transportStopId: string;
  stopName: string;
  startDate: string;
  endDate?: string | null;
  monthlyFeeAmount: number;
  feeStatus: string;
  status: TransportAssignmentStatus;
}

export interface AssignStudentTransportRequest {
  collegeId?: string | null;
  studentId: string;
  transportRouteId: string;
  transportStopId: string;
  startDate?: string | null;
}

export interface TransportVehicleMaintenanceDto {
  id: string;
  transportVehicleId: string;
  registrationNumber: string;
  maintenanceType: string;
  serviceVendor?: string | null;
  scheduledDate: string;
  completedDate?: string | null;
  costAmount: number;
  status: MaintenanceStatus;
  notes?: string | null;
}

export interface CreateVehicleMaintenanceRequest {
  collegeId?: string | null;
  transportVehicleId: string;
  maintenanceType: string;
  serviceVendor?: string | null;
  scheduledDate: string;
  costAmount: number;
  notes?: string | null;
}

export interface UpdateMaintenanceStatusRequest {
  collegeId?: string | null;
  status: MaintenanceStatus;
  completedDate?: string | null;
  finalCost?: number | null;
  notes?: string | null;
}

export interface TransportTripScheduleDto {
  id: string;
  transportRouteId: string;
  routeName: string;
  transportVehicleId: string;
  vehicleCode: string;
  transportDriverId?: string | null;
  driverName?: string | null;
  tripCode: string;
  direction: TripDirection;
  departureTime: string;
  arrivalTime: string;
  daysOfWeekCsv: string;
  isActive: boolean;
}

export interface CreateTransportTripRequest {
  collegeId?: string | null;
  transportRouteId: string;
  transportVehicleId: string;
  transportDriverId?: string | null;
  tripCode: string;
  direction: TripDirection;
  departureTime: string;
  arrivalTime: string;
  daysOfWeekCsv?: string | null;
}

export interface GpsTelemetryPingRequest {
  collegeId?: string | null;
  transportVehicleId: string;
  latitude: number;
  longitude: number;
  speedKmh: number;
}

export interface GpsVehicleTelemetryDto {
  vehicleId: string;
  registrationNumber: string;
  vehicleCode: string;
  gpsDeviceId?: string | null;
  latitude?: number | null;
  longitude?: number | null;
  speedKmh?: number | null;
  lastPingAtUtc?: string | null;
  gatewayProvider: string;
}

export interface TransportReportDto {
  collegeName: string;
  totalVehicles: number;
  activeVehicles: number;
  totalDrivers: number;
  totalRoutes: number;
  activeStudentPasses: number;
  openMaintenanceCount: number;
  scheduledTripsCount: number;
  monthlyTransportFeeTotal: number;
  routes: TransportRouteDto[];
}
