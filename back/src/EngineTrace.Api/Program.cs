using EngineTrace.Api;
using EngineTrace.Api.Endpoints;
using EngineTrace.Api.Plugins;
using EngineTrace.Application;
using EngineTrace.Persistence;
using EngineTrace.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddPersistence(
    builder.Configuration.GetConnectionString("EngineTrace")
    ?? throw new InvalidOperationException("缺少连接字符串 ConnectionStrings:EngineTrace"));

builder.Services.AddApplication();

// Phase 2：从插件目录加载插件（如刀具管理），注册它们的服务和开工 / 完工钩子；没有插件目录时什么都不做
var plugins = builder.AddPlugins();

// JSON 里的枚举用名字（"LeakRate"、"OK"、"OnHold"），不用数字：设备和人都看得懂，和数据库的存法一致
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// 异常 → HTTP 状态码，统一用 ProblemDetails 格式返回
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionHandling>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // 开发环境启动时：自动执行迁移建表，再写入种子数据（已有数据则跳过）
    // 这样 docker compose up 之后直接运行 API 就能用，不用手动 dotnet ef database update
    // 正式环境不这样做：迁移要由部署流程单独执行，不能让每个启动的实例都去改表结构
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EngineTraceDbContext>();
    await db.Database.MigrateAsync();
    await DevDataSeeder.SeedAsync(db);
}

// 插件初始化（建自己的表、写演示数据），在 MES 自己的表建好之后
await app.InitializePluginsAsync(plugins);

app.UseHttpsRedirection();

app.MapEngineBlockEndpoints();
app.MapWorkOrderEndpoints();
app.MapReportEndpoints();
app.MapRoutingEndpoints();
app.MapPlugins(plugins);

app.Run();
