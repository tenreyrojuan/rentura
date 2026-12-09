using Rentura.SharedKernel;

namespace Rentura.Domain.UnitTests;

public sealed class EntityAndAggregateRootTests
{
    [Fact]
    public void EntityEquality_WithSameIdAndType_ShouldBeEqual()
    {
        var id = TestId.New();
        var first = new TestEntity(id);
        var second = new TestEntity(id);

        Assert.True(first.Equals(second));
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void EntityEquality_WithDifferentTypesAndSameId_ShouldNotBeEqual()
    {
        var id = TestId.New();
        var first = new TestEntity(id);
        var other = new AnotherTestEntity(id);

        Assert.False(first.Equals(other));
        Assert.False(first == other);
    }

    [Fact]
    public void EntityEquality_WithDefaultId_ShouldNotBeEqual()
    {
        var first = new TestEntity(default);
        var second = new TestEntity(default);

        Assert.False(first.Equals(second));
        Assert.False(first == second);
    }

    [Fact]
    public void EntityEquality_WithBothNull_ShouldBeEqual()
    {
        TestEntity? first = null;
        TestEntity? second = null;

        Assert.True(first == second);
        Assert.False(first != second);
    }

    [Fact]
    public void AggregateRoot_ShouldRaiseAndClearDomainEvents()
    {
        var aggregate = new TestAggregate(TestId.New());

        aggregate.TriggerEvent("evento");

        Assert.Single(aggregate.DomainEvents);

        aggregate.ClearDomainEvents();

        Assert.Empty(aggregate.DomainEvents);
    }

    private readonly record struct TestId(Guid Value) : IStronglyTypedId<TestId>
    {
        public static implicit operator Guid(TestId id) => id.Value;

        public static TestId New() => new(Guid.CreateVersion7());

        public static TestId From(Guid value) => new(value);
    }

    private sealed class TestEntity : Entity<TestId>
    {
        public TestEntity(TestId id)
            : base(id)
        {
        }
    }

    private sealed class AnotherTestEntity : Entity<TestId>
    {
        public AnotherTestEntity(TestId id)
            : base(id)
        {
        }
    }

    private sealed class TestAggregate : AggregateRoot<TestId>
    {
        public TestAggregate(TestId id)
            : base(id)
        {
        }

        public void TriggerEvent(string name)
        {
            Raise(new TestDomainEvent(name));
        }
    }

    private sealed record TestDomainEvent(string Name) : IDomainEvent;
}
