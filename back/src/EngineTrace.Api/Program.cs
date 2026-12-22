using EngineTrace.Api;
using EngineTrace.Api.Endpoints;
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

// JSON 里的枚举用名字（"LeakRate"、"OK"、"OnHold"），不用数字：设备和人都看得懂，和数据库的存法一致
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// 异常 → HTTP 状态码，统一用 ProblemDetails 格式返回
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionHandling>();

// CORS：允许哪些来源（协议 + 域名 + 端口）的网页在浏览器里调用本 API
// 名单来自配置 Cors:AllowedOrigins：开发环境是 Blazor 前端的地址；没配置就是空名单，不允许任何跨域调用
// 只影响浏览器：设备、.http 文件、ERP 等非浏览器调用方不受 CORS 限制
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .WithMethods("GET", "POST")      // 本 API 只有这两种方法
    .WithHeaders("Content-Type")));  // POST 发 JSON 要带 Content-Type: application/json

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

app.UseHttpsRedirection();

// 要放在映射端点之前：先由 CORS 中间件处理预检请求（OPTIONS）和响应头，再进入各个接口
app.UseCors();

app.MapEngineBlockEndpoints();
app.MapWorkOrderEndpoints();

app.Run();
