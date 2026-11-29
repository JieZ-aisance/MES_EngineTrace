namespace EngineTrace.Domain.Tests;

public class WorkOrderTests
{
    private static readonly Guid RoutingId = Guid.NewGuid();

    [Fact]
    public void CreateEngineBlock_InheritsWorkOrderAndRouting_AndCounts()
    {
        var order = new WorkOrder("WO-001", "HR10", 2, RoutingId);

        var block = order.CreateEngineBlock("SN-001", "CAST-01");

        Assert.Equal(order.Id, block.WorkOrderId);
        Assert.Equal(RoutingId, block.RoutingId);
        Assert.Equal(EngineBlockStatus.InProduction, block.Status);
        Assert.Equal(1, order.ReleasedQuantity);
        Assert.Equal(1, order.RemainingQuantity);
        Assert.False(order.IsFulfilled);
    }

    [Fact]
    public void CreateEngineBlock_BeyondPlannedQuantity_IsRejected()
    {
        var order = new WorkOrder("WO-002", "HR10", 2, RoutingId);
        order.CreateEngineBlock("SN-001", "CAST-01");
        order.CreateEngineBlock("SN-002", "CAST-01");

        Assert.True(order.IsFulfilled);
        Assert.Throws<DomainException>(() => order.CreateEngineBlock("SN-003", "CAST-01"));
        Assert.Equal(2, order.ReleasedQuantity);
    }

    [Fact]
    public void CreateEngineBlock_WithInvalidInput_DoesNotConsumeQuota()
    {
        var order = new WorkOrder("WO-003", "HR10", 1, RoutingId);

        Assert.Throws<ArgumentException>(() => order.CreateEngineBlock(" ", "CAST-01"));
        Assert.Equal(0, order.ReleasedQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PlannedQuantity_MustBePositive(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorkOrder("WO-004", "HR10", quantity, RoutingId));
    }
}
