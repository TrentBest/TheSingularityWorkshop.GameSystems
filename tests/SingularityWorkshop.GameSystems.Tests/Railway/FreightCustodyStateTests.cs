using SingularityWorkshop.GameSystems.Railway;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Railway;

public sealed class FreightCustodyStateTests
{
    [Fact]
    public void TryTransfer_RecordsLoadingFromFacilityToFreightCar()
    {
        var facility = new FreightCustodian(FreightCustodianKind.Facility, "grain-silo");
        var car = new FreightCustodian(FreightCustodianKind.FreightCar, "hopper-1");
        var original = CreateState(facility);

        var result = original.TryTransfer("cargo-1", facility, car, "load-event-1");

        Assert.True(result.Succeeded);
        Assert.Empty(original.Evidence);
        Assert.Equal(car, Assert.Single(result.State.Entries).Custodian);
        Assert.Equal("load-event-1", result.Evidence!.EvidenceId);
    }

    [Fact]
    public void TryTransfer_RejectsUnexpectedCurrentCustodianWithoutChangingState()
    {
        var facility = new FreightCustodian(FreightCustodianKind.Facility, "grain-silo");
        var wrongFacility = new FreightCustodian(FreightCustodianKind.Facility, "coal-dock");
        var car = new FreightCustodian(FreightCustodianKind.FreightCar, "hopper-1");
        var original = CreateState(facility);

        var result = original.TryTransfer("cargo-1", wrongFacility, car, "load-event-1");

        Assert.False(result.Succeeded);
        Assert.Equal("railway.freight.custody-mismatch", result.DiagnosticCode);
        Assert.Same(original, result.State);
        Assert.Empty(original.Evidence);
    }

    [Fact]
    public void TryTransfer_RejectsReusedEvidenceIdentity()
    {
        var facility = new FreightCustodian(FreightCustodianKind.Facility, "grain-silo");
        var car = new FreightCustodian(FreightCustodianKind.FreightCar, "hopper-1");
        var secondFacility = new FreightCustodian(FreightCustodianKind.Facility, "mill");
        var loaded = CreateState(facility).TryTransfer("cargo-1", facility, car, "event-1").State;

        var result = loaded.TryTransfer("cargo-1", car, secondFacility, "event-1");

        Assert.False(result.Succeeded);
        Assert.Equal("railway.freight.evidence.duplicate", result.DiagnosticCode);
        Assert.Same(loaded, result.State);
    }

    [Fact]
    public void TryTransfer_CanRecordDeliveryAsAnExplicitCustodyTransition()
    {
        var facility = new FreightCustodian(FreightCustodianKind.Facility, "grain-silo");
        var car = new FreightCustodian(FreightCustodianKind.FreightCar, "hopper-1");
        var delivered = new FreightCustodian(FreightCustodianKind.Delivered, "mill");
        var loaded = CreateState(facility).TryTransfer("cargo-1", facility, car, "load-event").State;

        var result = loaded.TryTransfer("cargo-1", car, delivered, "delivery-event");

        Assert.True(result.Succeeded);
        Assert.Equal(delivered, Assert.Single(result.State.Entries).Custodian);
        Assert.Equal(2, result.State.Evidence.Count);
    }

    [Fact]
    public void Create_RequiresExactlyOneCustodianForEveryCargoLot()
    {
        var lot = new FreightCargoLot("cargo-1", "commodity.grain", 4, "grain-silo", "mill");

        Assert.Throws<ArgumentException>(() => FreightCustodyState.Create([lot], []));
    }

    [Fact]
    public void TryTransfer_RejectsDeliveryToTheWrongDestination()
    {
        var facility = new FreightCustodian(FreightCustodianKind.Facility, "grain-silo");
        var car = new FreightCustodian(FreightCustodianKind.FreightCar, "hopper-1");
        var wrongDestination = new FreightCustodian(FreightCustodianKind.Delivered, "another-mill");
        var loaded = CreateState(facility).TryTransfer("cargo-1", facility, car, "load-event").State;

        var result = loaded.TryTransfer("cargo-1", car, wrongDestination, "wrong-delivery-event");

        Assert.False(result.Succeeded);
        Assert.Equal("railway.freight.destination.invalid", result.DiagnosticCode);
        Assert.Same(loaded, result.State);
    }

    [Fact]
    public void TryTransfer_RejectsFurtherCustodyChangesAfterDelivery()
    {
        var facility = new FreightCustodian(FreightCustodianKind.Facility, "grain-silo");
        var car = new FreightCustodian(FreightCustodianKind.FreightCar, "hopper-1");
        var delivered = new FreightCustodian(FreightCustodianKind.Delivered, "mill");
        var state = CreateState(facility)
            .TryTransfer("cargo-1", facility, car, "load-event").State
            .TryTransfer("cargo-1", car, delivered, "delivery-event").State;

        var result = state.TryTransfer("cargo-1", delivered, facility, "return-event");

        Assert.False(result.Succeeded);
        Assert.Equal("railway.freight.already-delivered", result.DiagnosticCode);
        Assert.Same(state, result.State);
    }

    private static FreightCustodyState CreateState(FreightCustodian custodian)
    {
        var lot = new FreightCargoLot("cargo-1", "commodity.grain", 4, "grain-silo", "mill");
        return FreightCustodyState.Create([lot], [new FreightCustodyEntry("cargo-1", custodian)]);
    }
}
