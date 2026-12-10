using Npgsql;

namespace EngineTrace.Plugins.ToolManagement;

public sealed record Tool(
    string ToolCode,
    string EquipmentCode,
    string Description,
    int LifeLimit,
    int UsedCount,
    DateTimeOffset InstalledAt)
{
    public int Remaining => Math.Max(0, LifeLimit - UsedCount);
    public bool WornOut => UsedCount >= LifeLimit;
}

public sealed record ToolUsage(string ToolCode, string SerialNumber, string OperationCode, string EquipmentCode, DateTimeOffset UsedAt);

public sealed record ToolChange(string ToolCode, string EmployeeNumber, int UsedCountBefore, DateTimeOffset ChangedAt);

// 刀具数据的读写：直接写 SQL（插件很小，不值得再建一个 DbContext）
internal sealed class ToolStore(NpgsqlDataSource dataSource)
{
    public async Task EnsureSchemaAsync(CancellationToken ct)
    {
        await using var cmd = dataSource.CreateCommand("""
            CREATE SCHEMA IF NOT EXISTS tool_management;

            CREATE TABLE IF NOT EXISTS tool_management.tools (
                tool_code      varchar(30)  PRIMARY KEY,
                equipment_code varchar(30)  NOT NULL,
                description    varchar(100) NOT NULL,
                life_limit     integer      NOT NULL CHECK (life_limit > 0),
                used_count     integer      NOT NULL DEFAULT 0 CHECK (used_count >= 0),
                installed_at   timestamptz  NOT NULL
            );
            CREATE INDEX IF NOT EXISTS ix_tools_equipment_code ON tool_management.tools (equipment_code);

            -- 刀具使用记录：哪把刀、在哪台设备上、加工了哪块缸体的哪道工序
            CREATE TABLE IF NOT EXISTS tool_management.tool_usages (
                id             bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                tool_code      varchar(30) NOT NULL REFERENCES tool_management.tools (tool_code),
                serial_number  varchar(50) NOT NULL,
                operation_code varchar(20) NOT NULL,
                equipment_code varchar(30) NOT NULL,
                used_at        timestamptz NOT NULL
            );
            CREATE INDEX IF NOT EXISTS ix_tool_usages_serial_number ON tool_management.tool_usages (serial_number);
            CREATE INDEX IF NOT EXISTS ix_tool_usages_tool_code ON tool_management.tool_usages (tool_code, used_at);

            CREATE TABLE IF NOT EXISTS tool_management.tool_changes (
                id                bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                tool_code         varchar(30) NOT NULL REFERENCES tool_management.tools (tool_code),
                employee_number   varchar(20) NOT NULL,
                used_count_before integer     NOT NULL,
                changed_at        timestamptz NOT NULL
            );
            """);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    // 演示数据：OP20、OP100、OP120 三台加工中心各装几把刀。已有刀具就跳过
    // OP120 精镗刀寿命故意设得很短（20 次），跑几块缸体就能看到"寿命到了不许开工"
    public async Task SeedDemoToolsAsync(CancellationToken ct)
    {
        await using var cmd = dataSource.CreateCommand("""
            INSERT INTO tool_management.tools (tool_code, equipment_code, description, life_limit, installed_at)
            SELECT * FROM (VALUES
                ('T20-01',  'MC-20',  'Φ80 面铣刀',        500, now()),
                ('T20-02',  'MC-20',  'Φ8.5 钻头（螺栓孔）', 300, now()),
                ('T100-01', 'MC-100', 'M10 丝锥',           200, now()),
                ('T120-01', 'MC-120', '缸孔精镗刀',          20, now())
            ) AS v(tool_code, equipment_code, description, life_limit, installed_at)
            WHERE NOT EXISTS (SELECT 1 FROM tool_management.tools)
            """);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<Tool>> GetToolsAsync(string? equipmentCode, CancellationToken ct)
    {
        await using var cmd = dataSource.CreateCommand("""
            SELECT tool_code, equipment_code, description, life_limit, used_count, installed_at
            FROM tool_management.tools
            WHERE $1::varchar IS NULL OR equipment_code = $1
            ORDER BY equipment_code, tool_code
            """);
        cmd.Parameters.Add(new NpgsqlParameter<string?> { TypedValue = equipmentCode });
        return await ReadToolsAsync(cmd, ct);
    }

    public async Task<IReadOnlyList<Tool>> GetWornOutToolsAsync(string equipmentCode, CancellationToken ct)
    {
        await using var cmd = dataSource.CreateCommand("""
            SELECT tool_code, equipment_code, description, life_limit, used_count, installed_at
            FROM tool_management.tools
            WHERE equipment_code = $1 AND used_count >= life_limit
            ORDER BY tool_code
            """);
        cmd.Parameters.Add(new NpgsqlParameter<string> { TypedValue = equipmentCode });
        return await ReadToolsAsync(cmd, ct);
    }

    // 设备上每把刀计数 +1，并记录使用；在一个事务里，两边一致
    public async Task RecordUsageAsync(
        string equipmentCode, string serialNumber, string operationCode, DateTimeOffset usedAt, CancellationToken ct)
    {
        await using var cmd = dataSource.CreateCommand("""
            WITH used AS (
                UPDATE tool_management.tools SET used_count = used_count + 1
                WHERE equipment_code = $1
                RETURNING tool_code
            )
            INSERT INTO tool_management.tool_usages (tool_code, serial_number, operation_code, equipment_code, used_at)
            SELECT tool_code, $2, $3, $1, $4 FROM used
            """);
        cmd.Parameters.Add(new NpgsqlParameter<string> { TypedValue = equipmentCode });
        cmd.Parameters.Add(new NpgsqlParameter<string> { TypedValue = serialNumber });
        cmd.Parameters.Add(new NpgsqlParameter<string> { TypedValue = operationCode });
        cmd.Parameters.Add(new NpgsqlParameter<DateTimeOffset> { TypedValue = usedAt.ToUniversalTime() });
        await cmd.ExecuteNonQueryAsync(ct);
    }

    // 新装一把刀；刀号已存在返回 false
    public async Task<bool> AddToolAsync(
        string toolCode, string equipmentCode, string description, int lifeLimit, DateTimeOffset installedAt, CancellationToken ct)
    {
        await using var cmd = dataSource.CreateCommand("""
            INSERT INTO tool_management.tools (tool_code, equipment_code, description, life_limit, installed_at)
            VALUES ($1, $2, $3, $4, $5)
            ON CONFLICT (tool_code) DO NOTHING
            """);
        cmd.Parameters.Add(new NpgsqlParameter<string> { TypedValue = toolCode });
        cmd.Parameters.Add(new NpgsqlParameter<string> { TypedValue = equipmentCode });
        cmd.Parameters.Add(new NpgsqlParameter<string> { TypedValue = description });
        cmd.Parameters.Add(new NpgsqlParameter<int> { TypedValue = lifeLimit });
        cmd.Parameters.Add(new NpgsqlParameter<DateTimeOffset> { TypedValue = installedAt.ToUniversalTime() });
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }

    // 换刀：计数清零、记录换刀；刀号不存在返回 null
    public async Task<Tool?> ChangeToolAsync(string toolCode, string employeeNumber, DateTimeOffset changedAt, CancellationToken ct)
    {
        await using var cmd = dataSource.CreateCommand("""
            WITH old AS (
                SELECT tool_code, used_count FROM tool_management.tools WHERE tool_code = $1 FOR UPDATE
            ), logged AS (
                INSERT INTO tool_management.tool_changes (tool_code, employee_number, used_count_before, changed_at)
                SELECT tool_code, $2, used_count, $3 FROM old
            )
            UPDATE tool_management.tools t SET used_count = 0, installed_at = $3
            FROM old WHERE t.tool_code = old.tool_code
            RETURNING t.tool_code, t.equipment_code, t.description, t.life_limit, t.used_count, t.installed_at
            """);
        cmd.Parameters.Add(new NpgsqlParameter<string> { TypedValue = toolCode });
        cmd.Parameters.Add(new NpgsqlParameter<string> { TypedValue = employeeNumber });
        cmd.Parameters.Add(new NpgsqlParameter<DateTimeOffset> { TypedValue = changedAt.ToUniversalTime() });
        var tools = await ReadToolsAsync(cmd, ct);
        return tools.SingleOrDefault();
    }

    public async Task<IReadOnlyList<ToolChange>> GetChangesAsync(string toolCode, CancellationToken ct)
    {
        await using var cmd = dataSource.CreateCommand("""
            SELECT tool_code, employee_number, used_count_before, changed_at
            FROM tool_management.tool_changes WHERE tool_code = $1 ORDER BY changed_at DESC
            """);
        cmd.Parameters.Add(new NpgsqlParameter<string> { TypedValue = toolCode });

        var result = new List<ToolChange>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            result.Add(new ToolChange(reader.GetString(0), reader.GetString(1), reader.GetInt32(2),
                reader.GetFieldValue<DateTimeOffset>(3)));
        return result;
    }

    // 一块缸体用过哪些刀
    public Task<IReadOnlyList<ToolUsage>> GetUsagesBySerialNumberAsync(string serialNumber, CancellationToken ct) =>
        GetUsagesAsync("serial_number = $1 ORDER BY used_at, tool_code", serialNumber, ct);

    // 一把刀加工过哪些缸体（最近的在前）
    public Task<IReadOnlyList<ToolUsage>> GetUsagesByToolAsync(string toolCode, CancellationToken ct) =>
        GetUsagesAsync("tool_code = $1 ORDER BY used_at DESC", toolCode, ct);

    private async Task<IReadOnlyList<ToolUsage>> GetUsagesAsync(string whereAndOrder, string value, CancellationToken ct)
    {
        await using var cmd = dataSource.CreateCommand($"""
            SELECT tool_code, serial_number, operation_code, equipment_code, used_at
            FROM tool_management.tool_usages WHERE {whereAndOrder}
            """);
        cmd.Parameters.Add(new NpgsqlParameter<string> { TypedValue = value });

        var result = new List<ToolUsage>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            result.Add(new ToolUsage(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetFieldValue<DateTimeOffset>(4)));
        return result;
    }

    private static async Task<IReadOnlyList<Tool>> ReadToolsAsync(NpgsqlCommand cmd, CancellationToken ct)
    {
        var result = new List<Tool>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            result.Add(new Tool(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetInt32(3),
                reader.GetInt32(4), reader.GetFieldValue<DateTimeOffset>(5)));
        return result;
    }
}
