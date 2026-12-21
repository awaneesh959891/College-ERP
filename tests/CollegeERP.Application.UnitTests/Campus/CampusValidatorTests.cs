using CollegeERP.Application.Campus.Dtos;
using CollegeERP.Application.Campus.Validators;
using CollegeERP.Domain.Campus;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests.Campus;

public sealed class CampusValidatorTests
{
    [Fact]
    public void CreateLibraryBookValidator_RejectsShortIsbnOrNegativePenalty()
    {
        var validator = new CreateLibraryBookValidator();
        var invalid = validator.Validate(new CreateLibraryBookRequest(
            null, "123", "Title", "Author", null, null, "CS", null, -1m, 14, 2, 1, null));
        invalid.IsValid.ShouldBeFalse();

        var valid = validator.Validate(new CreateLibraryBookRequest(
            null, "978-0132350884", "Clean Code", "Robert C. Martin", null, 2008, "CS", "A1", 10m, 14, 2, 2, "LIB"));
        valid.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void IssueBookValidator_RequiresCopyIdOrBarcode()
    {
        var validator = new IssueBookValidator();
        validator.Validate(new IssueBookRequest(null, Guid.NewGuid(), null, null, null, null)).IsValid.ShouldBeFalse();
        validator.Validate(new IssueBookRequest(null, Guid.NewGuid(), null, "LIB-001", null, null)).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void HostelValidators_ValidateBuildingAndRoomConstraints()
    {
        var buildingValidator = new CreateHostelBuildingValidator();
        buildingValidator.Validate(new CreateHostelBuildingRequest(null, null, "", "North", HostelGenderPolicy.Boys, 3, "Warden", "555"))
            .IsValid.ShouldBeFalse();
        buildingValidator.Validate(new CreateHostelBuildingRequest(null, null, "HB1", "North Block", HostelGenderPolicy.Boys, 4, "Warden", "555-1234"))
            .IsValid.ShouldBeTrue();

        var roomValidator = new CreateHostelRoomValidator();
        roomValidator.Validate(new CreateHostelRoomRequest(null, Guid.NewGuid(), "101", 1, HostelRoomType.Double, 0, 5000m, true))
            .IsValid.ShouldBeFalse();
        roomValidator.Validate(new CreateHostelRoomRequest(null, Guid.NewGuid(), "101", 1, HostelRoomType.Double, 2, 5000m, true))
            .IsValid.ShouldBeTrue();
    }

    [Fact]
    public void TransportValidators_ValidateDriverVehicleRouteAndGpsRanges()
    {
        var driverValidator = new CreateTransportDriverValidator();
        driverValidator.Validate(new CreateTransportDriverRequest(null, "D1", "Raj", "555", "DL-123", new DateOnly(2028, 12, 31)))
            .IsValid.ShouldBeTrue();

        var vehicleValidator = new CreateTransportVehicleValidator();
        vehicleValidator.Validate(new CreateTransportVehicleRequest(null, "KA01", "BUS1", "Volvo", 2, null, null))
            .IsValid.ShouldBeFalse();

        var routeValidator = new CreateTransportRouteValidator();
        routeValidator.Validate(new CreateTransportRouteRequest(null, "R1", "North Route", null, null, "Hub", "Campus", 2000m))
            .IsValid.ShouldBeTrue();

        var gpsValidator = new GpsTelemetryPingValidator();
        gpsValidator.Validate(new GpsTelemetryPingRequest(null, Guid.NewGuid(), 95m, 77m, 40m)).IsValid.ShouldBeFalse();
        gpsValidator.Validate(new GpsTelemetryPingRequest(null, Guid.NewGuid(), 12.97m, 77.59m, 42m)).IsValid.ShouldBeTrue();
    }
}
