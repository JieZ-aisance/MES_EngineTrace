namespace EngineTrace.Domain;

// F1：工单 = 型号 + 计划数量 + 工艺路线，由 ERP 下达（Phase 1 用种子数据或"导入工单"接口模拟）
// 聚合根：缸体只能通过工单生成，工单负责"生成的 SN 不超过计划数量"
public class WorkOrder : Entity
{
    // 文本字段的最大长度：领域层据此校验（超长 → 400），Persistence 用同一个常量定义列长度，保证两边一致
    public const int OrderNumberMaxLength = 50;
    public const int ProductModelMaxLength = 50;

    // 工单号：来自 ERP 的业务编号，如 "WO-20261129-001"，创建后不可修改
    public string OrderNumber { get; private set; } = null!;

    // 型号：如 "HR10"。Phase 1 只有 1 种型号，先用字符串，多型号时再考虑建模
    public string ProductModel { get; private set; } = null!;

    // 计划数量：这张工单要生产多少件缸体
    public int PlannedQuantity { get; private set; }

    // 工艺路线：这张工单下的所有缸体都走这条路线
    public Guid RoutingId { get; private set; }

    // 已生成 SN 的数量：每在 OP10 生成一块缸体加 1；报废件也计入，不退回名额
    public int ReleasedQuantity { get; private set; }

    public int RemainingQuantity => PlannedQuantity - ReleasedQuantity;

    public bool IsFulfilled => ReleasedQuantity >= PlannedQuantity;

    // 给 EF Core 以后从数据库重建对象用，业务代码不调用
    private WorkOrder() { }

    public WorkOrder(string orderNumber, string productModel, int plannedQuantity, Guid routingId)
    {
        if (plannedQuantity <= 0)
            throw new ValidationException(Error.Kind.OutOfRange, $"计划数量必须大于 0，收到 {plannedQuantity}");

        OrderNumber = Error.NotEmpty(orderNumber, OrderNumberMaxLength, nameof(orderNumber));
        ProductModel = Error.NotEmpty(productModel, ProductModelMaxLength, nameof(productModel));
        PlannedQuantity = plannedQuantity;
        RoutingId = Error.NotEmpty(routingId, nameof(routingId));
    }

    // F2：OP10 生成 SN，绑定毛坯批次。缸体的工单和路线都从这里来，不会和工单不一致
    // SN 在全厂唯一需要查数据库，由 Application 层在调用前检查
    public EngineBlock CreateEngineBlock(string serialNumber, string castingBatchNumber)
    {
        if (IsFulfilled)
            throw new DomainException(
                $"工单 {OrderNumber} 已达到计划数量 {PlannedQuantity}，不能再生成 SN");

        var block = new EngineBlock(serialNumber, castingBatchNumber, Id, RoutingId);
        ReleasedQuantity++;
        return block;
    }
}
