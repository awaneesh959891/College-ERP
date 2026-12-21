using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CollegeERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCampusOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "campus");

            migrationBuilder.CreateTable(
                name: "HostelBuildings",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampusId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    GenderPolicy = table.Column<int>(type: "int", nullable: false),
                    TotalFloors = table.Column<int>(type: "int", nullable: false),
                    WardenName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    WardenPhone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelBuildings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LibraryBooks",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Isbn = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Author = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Publisher = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    PublicationYear = table.Column<int>(type: "int", nullable: true),
                    Category = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ShelfLocation = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    DailyPenaltyRate = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    LoanPeriodDays = table.Column<int>(type: "int", nullable: false),
                    MaxRenewalsAllowed = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryBooks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TransportDrivers",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    LicenseNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    LicenseExpiryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransportDrivers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HostelComplaints",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostelBuildingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostelRoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ComplaintNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ResolutionNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ResolvedBy = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    ResolvedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelComplaints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HostelComplaints_HostelBuildings_HostelBuildingId",
                        column: x => x.HostelBuildingId,
                        principalSchema: "campus",
                        principalTable: "HostelBuildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HostelMovementLogs",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostelBuildingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MovementType = table.Column<int>(type: "int", nullable: false),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelMovementLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HostelMovementLogs_HostelBuildings_HostelBuildingId",
                        column: x => x.HostelBuildingId,
                        principalSchema: "campus",
                        principalTable: "HostelBuildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HostelRooms",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostelBuildingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoomNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    FloorNumber = table.Column<int>(type: "int", nullable: false),
                    RoomType = table.Column<int>(type: "int", nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    MonthlyFeeAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    HasAc = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelRooms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HostelRooms_HostelBuildings_HostelBuildingId",
                        column: x => x.HostelBuildingId,
                        principalSchema: "campus",
                        principalTable: "HostelBuildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HostelVisitorLogs",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostelBuildingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitorName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Relationship = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    VisitorPhone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    CheckedInAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CheckedOutAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelVisitorLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HostelVisitorLogs_HostelBuildings_HostelBuildingId",
                        column: x => x.HostelBuildingId,
                        principalSchema: "campus",
                        principalTable: "HostelBuildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LibraryBookCopies",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LibraryBookId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccessionNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    Barcode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Condition = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryBookCopies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LibraryBookCopies_LibraryBooks_LibraryBookId",
                        column: x => x.LibraryBookId,
                        principalSchema: "campus",
                        principalTable: "LibraryBooks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LibraryBookReservations",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LibraryBookId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReservationNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    ReservedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresOnDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryBookReservations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LibraryBookReservations_LibraryBooks_LibraryBookId",
                        column: x => x.LibraryBookId,
                        principalSchema: "campus",
                        principalTable: "LibraryBooks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransportVehicles",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RegistrationNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    VehicleCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ModelName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SeatingCapacity = table.Column<int>(type: "int", nullable: false),
                    PrimaryDriverId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GpsDeviceId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    LastLatitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    LastLongitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    LastSpeedKmh = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                    LastGpsPingAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransportVehicles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransportVehicles_TransportDrivers_PrimaryDriverId",
                        column: x => x.PrimaryDriverId,
                        principalSchema: "campus",
                        principalTable: "TransportDrivers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HostelBeds",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostelBuildingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostelRoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BedCode = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CurrentStudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelBeds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HostelBeds_HostelBuildings_HostelBuildingId",
                        column: x => x.HostelBuildingId,
                        principalSchema: "campus",
                        principalTable: "HostelBuildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelBeds_HostelRooms_HostelRoomId",
                        column: x => x.HostelRoomId,
                        principalSchema: "campus",
                        principalTable: "HostelRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LibraryBookIssues",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LibraryBookId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LibraryBookCopyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IssueNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    IssuedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ReturnedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    RenewalCount = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    PenaltyAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PenaltyPaid = table.Column<bool>(type: "bit", nullable: false),
                    IssuedBy = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    ReturnedTo = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    SyncedStudentLibraryLoanId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryBookIssues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LibraryBookIssues_LibraryBookCopies_LibraryBookCopyId",
                        column: x => x.LibraryBookCopyId,
                        principalSchema: "campus",
                        principalTable: "LibraryBookCopies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LibraryBookIssues_LibraryBooks_LibraryBookId",
                        column: x => x.LibraryBookId,
                        principalSchema: "campus",
                        principalTable: "LibraryBooks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransportRoutes",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    VehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DriverId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StartPoint = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    EndPoint = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    MonthlyFeeAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransportRoutes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransportRoutes_TransportDrivers_DriverId",
                        column: x => x.DriverId,
                        principalSchema: "campus",
                        principalTable: "TransportDrivers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransportRoutes_TransportVehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalSchema: "campus",
                        principalTable: "TransportVehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransportVehicleMaintenances",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransportVehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaintenanceType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ServiceVendor = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    ScheduledDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CompletedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CostAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransportVehicleMaintenances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransportVehicleMaintenances_TransportVehicles_TransportVehicleId",
                        column: x => x.TransportVehicleId,
                        principalSchema: "campus",
                        principalTable: "TransportVehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HostelAllocations",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostelBuildingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostelRoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostelBedId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AllocationNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    CheckInDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CheckOutDate = table.Column<DateOnly>(type: "date", nullable: true),
                    MonthlyFeeAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FeeStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    SyncedStudentFeeItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostelAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HostelAllocations_HostelBeds_HostelBedId",
                        column: x => x.HostelBedId,
                        principalSchema: "campus",
                        principalTable: "HostelBeds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelAllocations_HostelBuildings_HostelBuildingId",
                        column: x => x.HostelBuildingId,
                        principalSchema: "campus",
                        principalTable: "HostelBuildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HostelAllocations_HostelRooms_HostelRoomId",
                        column: x => x.HostelRoomId,
                        principalSchema: "campus",
                        principalTable: "HostelRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransportStops",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransportRouteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StopName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    StopOrder = table.Column<int>(type: "int", nullable: false),
                    MorningPickupTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EveningDropTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    RouteDistanceKm = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: true),
                    OverrideMonthlyFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransportStops", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransportStops_TransportRoutes_TransportRouteId",
                        column: x => x.TransportRouteId,
                        principalSchema: "campus",
                        principalTable: "TransportRoutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransportTripSchedules",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransportRouteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransportVehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransportDriverId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TripCode = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    Direction = table.Column<int>(type: "int", nullable: false),
                    DepartureTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    ArrivalTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    DaysOfWeekCsv = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransportTripSchedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransportTripSchedules_TransportDrivers_TransportDriverId",
                        column: x => x.TransportDriverId,
                        principalSchema: "campus",
                        principalTable: "TransportDrivers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransportTripSchedules_TransportRoutes_TransportRouteId",
                        column: x => x.TransportRouteId,
                        principalSchema: "campus",
                        principalTable: "TransportRoutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransportTripSchedules_TransportVehicles_TransportVehicleId",
                        column: x => x.TransportVehicleId,
                        principalSchema: "campus",
                        principalTable: "TransportVehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransportStudentAssignments",
                schema: "campus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransportRouteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransportStopId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PassNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    MonthlyFeeAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FeeStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    SyncedStudentFeeItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransportStudentAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransportStudentAssignments_TransportRoutes_TransportRouteId",
                        column: x => x.TransportRouteId,
                        principalSchema: "campus",
                        principalTable: "TransportRoutes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransportStudentAssignments_TransportStops_TransportStopId",
                        column: x => x.TransportStopId,
                        principalSchema: "campus",
                        principalTable: "TransportStops",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HostelAllocations_HostelBedId",
                schema: "campus",
                table: "HostelAllocations",
                column: "HostelBedId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelAllocations_HostelBuildingId",
                schema: "campus",
                table: "HostelAllocations",
                column: "HostelBuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelAllocations_HostelRoomId",
                schema: "campus",
                table: "HostelAllocations",
                column: "HostelRoomId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelAllocations_TenantId_AllocationNumber",
                schema: "campus",
                table: "HostelAllocations",
                columns: new[] { "TenantId", "AllocationNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HostelBeds_HostelBuildingId",
                schema: "campus",
                table: "HostelBeds",
                column: "HostelBuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelBeds_HostelRoomId",
                schema: "campus",
                table: "HostelBeds",
                column: "HostelRoomId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelBeds_TenantId_HostelRoomId_BedCode",
                schema: "campus",
                table: "HostelBeds",
                columns: new[] { "TenantId", "HostelRoomId", "BedCode" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HostelBuildings_TenantId_Code",
                schema: "campus",
                table: "HostelBuildings",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HostelComplaints_HostelBuildingId",
                schema: "campus",
                table: "HostelComplaints",
                column: "HostelBuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelComplaints_TenantId_ComplaintNumber",
                schema: "campus",
                table: "HostelComplaints",
                columns: new[] { "TenantId", "ComplaintNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HostelMovementLogs_HostelBuildingId",
                schema: "campus",
                table: "HostelMovementLogs",
                column: "HostelBuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelMovementLogs_TenantId_HostelBuildingId_RecordedAtUtc",
                schema: "campus",
                table: "HostelMovementLogs",
                columns: new[] { "TenantId", "HostelBuildingId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_HostelRooms_HostelBuildingId",
                schema: "campus",
                table: "HostelRooms",
                column: "HostelBuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelRooms_TenantId_HostelBuildingId_RoomNumber",
                schema: "campus",
                table: "HostelRooms",
                columns: new[] { "TenantId", "HostelBuildingId", "RoomNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_HostelVisitorLogs_HostelBuildingId",
                schema: "campus",
                table: "HostelVisitorLogs",
                column: "HostelBuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_HostelVisitorLogs_TenantId_HostelBuildingId_CheckedInAtUtc",
                schema: "campus",
                table: "HostelVisitorLogs",
                columns: new[] { "TenantId", "HostelBuildingId", "CheckedInAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBookCopies_LibraryBookId",
                schema: "campus",
                table: "LibraryBookCopies",
                column: "LibraryBookId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBookCopies_TenantId_Barcode",
                schema: "campus",
                table: "LibraryBookCopies",
                columns: new[] { "TenantId", "Barcode" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBookIssues_LibraryBookCopyId",
                schema: "campus",
                table: "LibraryBookIssues",
                column: "LibraryBookCopyId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBookIssues_LibraryBookId",
                schema: "campus",
                table: "LibraryBookIssues",
                column: "LibraryBookId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBookIssues_TenantId_IssueNumber",
                schema: "campus",
                table: "LibraryBookIssues",
                columns: new[] { "TenantId", "IssueNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBookReservations_LibraryBookId",
                schema: "campus",
                table: "LibraryBookReservations",
                column: "LibraryBookId");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBookReservations_TenantId_ReservationNumber",
                schema: "campus",
                table: "LibraryBookReservations",
                columns: new[] { "TenantId", "ReservationNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryBooks_TenantId_Isbn",
                schema: "campus",
                table: "LibraryBooks",
                columns: new[] { "TenantId", "Isbn" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_TransportDrivers_TenantId_EmployeeCode",
                schema: "campus",
                table: "TransportDrivers",
                columns: new[] { "TenantId", "EmployeeCode" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_TransportRoutes_DriverId",
                schema: "campus",
                table: "TransportRoutes",
                column: "DriverId");

            migrationBuilder.CreateIndex(
                name: "IX_TransportRoutes_TenantId_Code",
                schema: "campus",
                table: "TransportRoutes",
                columns: new[] { "TenantId", "Code" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_TransportRoutes_VehicleId",
                schema: "campus",
                table: "TransportRoutes",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_TransportStops_TenantId_TransportRouteId_StopOrder",
                schema: "campus",
                table: "TransportStops",
                columns: new[] { "TenantId", "TransportRouteId", "StopOrder" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_TransportStops_TransportRouteId",
                schema: "campus",
                table: "TransportStops",
                column: "TransportRouteId");

            migrationBuilder.CreateIndex(
                name: "IX_TransportStudentAssignments_TenantId_PassNumber",
                schema: "campus",
                table: "TransportStudentAssignments",
                columns: new[] { "TenantId", "PassNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_TransportStudentAssignments_TransportRouteId",
                schema: "campus",
                table: "TransportStudentAssignments",
                column: "TransportRouteId");

            migrationBuilder.CreateIndex(
                name: "IX_TransportStudentAssignments_TransportStopId",
                schema: "campus",
                table: "TransportStudentAssignments",
                column: "TransportStopId");

            migrationBuilder.CreateIndex(
                name: "IX_TransportTripSchedules_TenantId_TripCode",
                schema: "campus",
                table: "TransportTripSchedules",
                columns: new[] { "TenantId", "TripCode" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_TransportTripSchedules_TransportDriverId",
                schema: "campus",
                table: "TransportTripSchedules",
                column: "TransportDriverId");

            migrationBuilder.CreateIndex(
                name: "IX_TransportTripSchedules_TransportRouteId",
                schema: "campus",
                table: "TransportTripSchedules",
                column: "TransportRouteId");

            migrationBuilder.CreateIndex(
                name: "IX_TransportTripSchedules_TransportVehicleId",
                schema: "campus",
                table: "TransportTripSchedules",
                column: "TransportVehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_TransportVehicleMaintenances_TenantId_TransportVehicleId_ScheduledDate",
                schema: "campus",
                table: "TransportVehicleMaintenances",
                columns: new[] { "TenantId", "TransportVehicleId", "ScheduledDate" });

            migrationBuilder.CreateIndex(
                name: "IX_TransportVehicleMaintenances_TransportVehicleId",
                schema: "campus",
                table: "TransportVehicleMaintenances",
                column: "TransportVehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_TransportVehicles_PrimaryDriverId",
                schema: "campus",
                table: "TransportVehicles",
                column: "PrimaryDriverId");

            migrationBuilder.CreateIndex(
                name: "IX_TransportVehicles_TenantId_RegistrationNumber",
                schema: "campus",
                table: "TransportVehicles",
                columns: new[] { "TenantId", "RegistrationNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HostelAllocations",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "HostelComplaints",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "HostelMovementLogs",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "HostelVisitorLogs",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "LibraryBookIssues",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "LibraryBookReservations",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "TransportStudentAssignments",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "TransportTripSchedules",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "TransportVehicleMaintenances",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "HostelBeds",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "LibraryBookCopies",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "TransportStops",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "HostelRooms",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "LibraryBooks",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "TransportRoutes",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "HostelBuildings",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "TransportVehicles",
                schema: "campus");

            migrationBuilder.DropTable(
                name: "TransportDrivers",
                schema: "campus");
        }
    }
}
