using System.Globalization;
using EngineTrace.Web.Components;
using EngineTrace.Web.Services;

// 界面是中文：数字、日期统一按 zh-CN 显示（88.89%），不随服务器的区域设置变成 88,89%
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("zh-CN");

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// 前端只通过 HTTP 调 MES API（和设备模拟器一样是 API 的使用者），不直接引用 Application 层
// 地址在 appsettings.json 的 MesApi:BaseUrl
builder.Services.AddHttpClient<MesApiClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["MesApi:BaseUrl"]
        ?? throw new InvalidOperationException("缺少配置 MesApi:BaseUrl")));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
