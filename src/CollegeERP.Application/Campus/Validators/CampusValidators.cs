using CollegeERP.Application.Campus.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Campus.Validators;

public sealed class CreateLibraryBookValidator : AbstractValidator<CreateLibraryBookRequest>
{
    public CreateLibraryBookValidator()
    {
        RuleFor(x => x.Isbn).NotEmpty().MinimumLength(10).MaximumLength(32);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Author).NotEmpty().MaximumLength(160);
        RuleFor(x => x.DailyPenaltyRate).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.LoanPeriodDays).InclusiveBetween(1, 90);
        RuleFor(x => x.MaxRenewalsAllowed).InclusiveBetween(0, 10);
        RuleFor(x => x.InitialCopyCount).InclusiveBetween(0, 50);
    }
}

public sealed class AddBookCopyValidator : AbstractValidator<AddBookCopyRequest>
{
    public AddBookCopyValidator()
    {
        RuleFor(x => x.AccessionNumber).NotEmpty().MaximumLength(48);
        RuleFor(x => x.Barcode).NotEmpty().MaximumLength(64);
    }
}

public sealed class IssueBookValidator : AbstractValidator<IssueBookRequest>
{
    public IssueBookValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x)
            .Must(x => x.BookCopyId.HasValue || !string.IsNullOrWhiteSpace(x.Barcode))
            .WithMessage("Either BookCopyId or Barcode is required to issue a book.");
    }
}

public sealed class CreateHostelBuildingValidator : AbstractValidator<CreateHostelBuildingRequest>
{
    public CreateHostelBuildingValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.TotalFloors).InclusiveBetween(1, 50);
        RuleFor(x => x.WardenName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.WardenPhone).NotEmpty().MaximumLength(32);
    }
}

public sealed class CreateHostelRoomValidator : AbstractValidator<CreateHostelRoomRequest>
{
    public CreateHostelRoomValidator()
    {
        RuleFor(x => x.HostelBuildingId).NotEmpty();
        RuleFor(x => x.RoomNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Capacity).InclusiveBetween(1, 20);
        RuleFor(x => x.MonthlyFeeAmount).GreaterThanOrEqualTo(0m);
    }
}

public sealed class AllocateHostelBedValidator : AbstractValidator<AllocateHostelBedRequest>
{
    public AllocateHostelBedValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.HostelBedId).NotEmpty();
    }
}

public sealed class CreateHostelComplaintValidator : AbstractValidator<CreateHostelComplaintRequest>
{
    public CreateHostelComplaintValidator()
    {
        RuleFor(x => x.HostelBuildingId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(180);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
    }
}

public sealed class CreateTransportDriverValidator : AbstractValidator<CreateTransportDriverRequest>
{
    public CreateTransportDriverValidator()
    {
        RuleFor(x => x.EmployeeCode).NotEmpty().MaximumLength(32);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(160);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.LicenseNumber).NotEmpty().MaximumLength(64);
    }
}

public sealed class CreateTransportVehicleValidator : AbstractValidator<CreateTransportVehicleRequest>
{
    public CreateTransportVehicleValidator()
    {
        RuleFor(x => x.RegistrationNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.VehicleCode).NotEmpty().MaximumLength(32);
        RuleFor(x => x.ModelName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.SeatingCapacity).InclusiveBetween(4, 120);
    }
}

public sealed class CreateTransportRouteValidator : AbstractValidator<CreateTransportRouteRequest>
{
    public CreateTransportRouteValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.StartPoint).NotEmpty().MaximumLength(120);
        RuleFor(x => x.EndPoint).NotEmpty().MaximumLength(120);
        RuleFor(x => x.MonthlyFeeAmount).GreaterThanOrEqualTo(0m);
    }
}

public sealed class GpsTelemetryPingValidator : AbstractValidator<GpsTelemetryPingRequest>
{
    public GpsTelemetryPingValidator()
    {
        RuleFor(x => x.TransportVehicleId).NotEmpty();
        RuleFor(x => x.Latitude).InclusiveBetween(-90m, 90m);
        RuleFor(x => x.Longitude).InclusiveBetween(-180m, 180m);
        RuleFor(x => x.SpeedKmh).InclusiveBetween(0m, 220m);
    }
}
