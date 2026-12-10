using EngineTrace.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// EngineTrace MCP 服务器：让 Claude 等 AI 助手读取 MES 数据，实时生成生产报告（产量、合格率、故障率…）
//
// 和前端、设备模拟器一样，只通过 HTTP 调 MES API，不连数据库、不引用后端项目；所有工具都是只读的
// 传输方式是 stdio：由 AI 客户端启动这个进程，通过标准输入输出通信。所以日志必须写到 stderr，不能写 stdout
//
// 在 Claude Code 里注册（在 back/ 下，先启动 API）：
//   claude mcp add enginetrace -- dotnet run --project src/EngineTrace.Mcp
// MES API 地址默认 http://localhost:5054，可用环境变量 ENGINETRACE_API_URL 覆盖

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

var apiUrl = Environment.GetEnvironmentVariable("ENGINETRACE_API_URL") ?? "http://localhost:5054";
builder.Services.AddHttpClient<MesTools>(client => client.BaseAddress = new Uri(apiUrl));

builder.Services
    .AddMcpServer(options => options.ServerInfo = new() { Name = "enginetrace", Version = "1.0.0" })
    .WithStdioServerTransport()
    .WithToolsFromAssembly()
    .WithPromptsFromAssembly();

await builder.Build().RunAsync();
