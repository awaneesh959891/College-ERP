using CollegeERP.Domain.Common;
using CollegeERP.Domain.Platform;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests;

public sealed class PlatformEntityTests
{
    private sealed record DummyDomainEvent(Guid EventId, DateTimeOffset OccurredAtUtc) : IDomainEvent;

    private sealed class DummyAggregate(Guid id) : AggregateRoot<Guid>(id)
    {
        public void TriggerEvent() => RaiseDomainEvent(new DummyDomainEvent(Guid.NewGuid(), DateTimeOffset.UtcNow));
    }

    [Fact]
    public void EntityEquality_ShouldCompareByTypeAndId()
    {
        var id = Guid.NewGuid();
        var left = new DummyAggregate(id);
        var right = new DummyAggregate(id);
        var different = new DummyAggregate(Guid.NewGuid());

        (left == right).ShouldBeTrue();
        (left != different).ShouldBeTrue();
    }

    [Fact]
    public void AggregateRoot_ShouldTrackAndClearDomainEvents()
    {
        var aggregate = new DummyAggregate(Guid.NewGuid());
        aggregate.TriggerEvent();

        aggregate.DomainEvents.Count.ShouldBe(1);
        aggregate.ClearDomainEvents();
        aggregate.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void OutboxMessage_ShouldTrackProcessingAndFailureRetries()
    {
        var now = DateTimeOffset.UtcNow;
        var message = OutboxMessage.Create(null, "platform.ping", "{\"ok\":true}", now);

        message.ProcessedAtUtc.ShouldBeNull();
        message.RetryCount.ShouldBe(0);

        message.MarkFailed("Transient SQL error");
        message.RetryCount.ShouldBe(1);
        message.Error.ShouldBe("Transient SQL error");

        message.MarkProcessed(now.AddSeconds(5));
        message.ProcessedAtUtc.ShouldNotBeNull();
        message.Error.ShouldBeNull();
    }

    [Fact]
    public void AuditLog_ShouldTrimRequiredFields()
    {
        var log = AuditLog.Create(
            null,
            "  system-admin ",
            "  PROBE ",
            " System ",
            " 123 ",
            " corr-1 ",
            null,
            DateTimeOffset.UtcNow);

        log.ActorId.ShouldBe("system-admin");
        log.Action.ShouldBe("PROBE");
        log.EntityName.ShouldBe("System");
        log.EntityId.ShouldBe("123");
        log.CorrelationId.ShouldBe("corr-1");
    }
}
