using System.ComponentModel;
using ModelContextProtocol.Server;

namespace EngineTrace.Mcp;

// 预置的提示词：在 AI 客户端里选"生产报告"，AI 就按固定结构调用工具、写报告
[McpServerPromptType]
public static class ReportPrompts
{
    [McpServerPrompt(Name = "production_report")]
    [Description("生成 HR10 缸体机加工线的生产报告：产量、合格率、各工序故障率、挂起待处置、原因分析和建议")]
    public static string ProductionReport(
        [Description("报告区间：today 今天、7d 近 7 天、all 全部历史。默认 today")] string period = "today")
    {
        var range = period switch
        {
            "7d" => "近 7 天（从 6 天前的 0 点到明天 0 点，按本地时区）",
            "all" => "全部历史（不传 from / to）",
            _ => "今天（今天 0 点到明天 0 点，按本地时区）",
        };

        return $"""
            请为 HR10 缸体机加工线写一份生产报告，统计区间：{range}。

            步骤：
            1. 调用 get_production_summary 取区间内的产出和各工序统计
            2. 调用 list_work_orders 取各工单进度
            3. 调用 list_engine_blocks（status=OnHold）取挂起待处置的缸体
            4. 如果有 NG，挑 1–2 块挂起或报废的缸体调用 get_engine_block_trace，看具体是哪个检验项超差、超了多少

            报告用中文，结构：
            - 概要：一两句话说清楚今天线上怎么样
            - 产量：投入、完工下线、报废、合格率；各工单完成进度
            - 质量：NG 率最高的工序、最常超差的检验项；有没有集中在某个检验项（如同一颗螺栓、同一个泄漏点）
            - 待处置：挂起缸体的数量和 SN，提醒质检员处置
            - 建议：根据数据给出具体、可执行的建议（如检查哪台设备、哪个工位）；数据不足时直接说明，不要编造

            数字以工具返回为准，不要估算；比率保留一位小数的百分比。
            """;
    }
}
