namespace EngineTrace.Simulator;

// 连续模拟生产：导入一张工单 → 逐件生成 SN、走完 OP10–OP180 → 合格的放行，NG 挂起的由质检员报废
// 结束后打印工单进度（就是 MES 回报给 ERP 的完工、报废数量）
public sealed class ProductionRun(ApiClient api, Device device, Random random, TextWriter output)
{
    private const int BlocksPerRack = 20;   // 一个料架放 20 块缸体

    public async Task<bool> RunAsync(int count, double ngRate, int delayMs, bool scrapHeld, string? workOrderNumber)
    {
        var runId = DateTime.Now.ToString("yyMMddHHmmss");

        if (workOrderNumber is null)
        {
            workOrderNumber = $"WO-SIM-{runId}";
            var import = await api.ImportWorkOrderAsync(workOrderNumber, count, Line.RoutingCode);
            if (import.Status != 201)
            {
                output.WriteLine($"导入工单失败：{import}");
                return false;
            }
            output.WriteLine($"已导入工单 {workOrderNumber}，计划 {count} 件");
        }

        output.WriteLine($"每道可判定工序的 NG 概率 {ngRate:P1}，工序间隔 {delayMs} ms\n");

        int released = 0, scrapped = 0, held = 0, errors = 0;

        for (var i = 1; i <= count; i++)
        {
            var sn = $"SN-{runId}-{i:000}";
            var create = await api.CreateEngineBlockAsync(workOrderNumber, sn, $"CB-{DateTime.Now:yyyyMMdd}-{(char)('A' + (i - 1) / 26 % 26)}");
            if (!create.IsSuccess)
            {
                output.WriteLine($"{sn}  生成 SN 失败：{create}");
                errors++;
                if (create.Status == 422) break;   // 工单名额用完
                continue;
            }

            OperationRun? last = null;
            foreach (var station in Line.Stations)
            {
                var makeNg = Device.CanBeNg(station) && random.NextDouble() < ngRate;
                last = await device.RunAsync(sn, station, makeNg);
                if (delayMs > 0) await Task.Delay(delayMs);
                if (!last.Succeeded || last.Result == "NG") break;
            }

            if (last is null || !last.Succeeded)
            {
                output.WriteLine($"{sn}  出错：{last}");
                errors++;
                continue;
            }

            if (last.Result == "NG")
            {
                var ngValues = string.Join("，", last.Reported.Select(v => $"{v.Name}={v.Value?.ToString() ?? v.TextValue}"));
                if (scrapHeld)
                {
                    var scrap = await api.ScrapAsync(sn, Line.Inspector);
                    output.WriteLine($"{sn}  {last.OperationCode} NG → 挂起 → 报废（{scrap.Status}）  {ngValues}");
                    scrapped++;
                }
                else
                {
                    output.WriteLine($"{sn}  {last.OperationCode} NG → 挂起，等待质检员处置  {ngValues}");
                    held++;
                }
                continue;
            }

            var rack = $"RK-{runId}-{(released / BlocksPerRack) + 1:00}";
            var release = await api.ReleaseAsync(sn, rack);
            if (release.IsSuccess) { released++; output.WriteLine($"{sn}  全部合格 → 放行，料架 {rack}"); }
            else { errors++; output.WriteLine($"{sn}  放行失败：{release}"); }
        }

        output.WriteLine($"\n放行 {released}，报废 {scrapped}，挂起 {held}，出错 {errors}");

        var progress = await api.GetWorkOrderAsync(workOrderNumber);
        if (progress.IsSuccess)
            output.WriteLine($"工单 {workOrderNumber} 进度（回报 ERP）：计划 {progress["plannedQuantity"]}，" +
                             $"已生成 {progress["releasedQuantity"]}，完工 {progress["completed"]}，" +
                             $"报废 {progress["scrapped"]}，挂起 {progress["onHold"]}，生产中 {progress["inProduction"]}");

        return errors == 0;
    }
}
