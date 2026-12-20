using SingularityWorkshop.GameSystems.Railway;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Railway;

public sealed class TrainConsistTests
{
    [Fact]
    public void TryCreate_AcceptsLocomotiveAndCompatibleFreightCarsInDeclaredOrder()
    {
        var locomotive = new RailwayVehicle("loco-1", RailwayVehicleKind.Locomotive, "knuckle", "knuckle");
        var hopper = new RailwayVehicle("hopper-1", RailwayVehicleKind.FreightCar, "knuckle", "knuckle");
        var boxcar = new RailwayVehicle("boxcar-1", RailwayVehicleKind.FreightCar, "knuckle", "knuckle");

        var result = TrainConsist.TryCreate("consist-r1", [locomotive, hopper, boxcar]);

        Assert.True(result.Succeeded);
        Assert.Equal("consist-r1", result.Consist!.RevisionId);
        Assert.Equal(new[] { "loco-1", "hopper-1", "boxcar-1" }, result.Consist.Vehicles.Select(vehicle => vehicle.Id));
    }

    [Fact]
    public void TryCreate_RejectsIncompatibleAdjacentCouplers()
    {
        var locomotive = new RailwayVehicle("loco-1", RailwayVehicleKind.Locomotive, "knuckle", "knuckle");
        var car = new RailwayVehicle("car-1", RailwayVehicleKind.FreightCar, "link-and-pin", "link-and-pin");

        var result = TrainConsist.TryCreate("consist-r1", [locomotive, car]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.consist.coupler-incompatible", result.DiagnosticCode);
    }

    [Fact]
    public void TryCreate_RejectsDuplicateVehicleIdentity()
    {
        var locomotive = new RailwayVehicle("vehicle-1", RailwayVehicleKind.Locomotive, "knuckle", "knuckle");
        var car = new RailwayVehicle("vehicle-1", RailwayVehicleKind.FreightCar, "knuckle", "knuckle");

        var result = TrainConsist.TryCreate("consist-r1", [locomotive, car]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.consist.vehicle.duplicate", result.DiagnosticCode);
    }

    [Fact]
    public void TryCreate_RequiresAtLeastOneLocomotive()
    {
        var car = new RailwayVehicle("car-1", RailwayVehicleKind.FreightCar, "knuckle", "knuckle");

        var result = TrainConsist.TryCreate("consist-r1", [car]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.consist.locomotive.required", result.DiagnosticCode);
    }
}
