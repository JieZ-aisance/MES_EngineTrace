using EngineTrace.Api;
using EngineTrace.Api.Endpoints;
using EngineTrace.Application;
using EngineTrace.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddPersistence(
    builder.Configuration.GetConnectionString("EngineTrace")
    ?? throw new InvalidOperationException("缺少连接字符串 ConnectionStrings:EngineTrace"));

builder.Services.AddApplication();

// 异常 → HTTP 状态码，统一用 ProblemDetails 格式返回
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionHandling>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapEngineBlockEndpoints();

app.Run();
