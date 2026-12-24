using EngineTrace.Web;
using EngineTrace.Web.Models;
using EngineTrace.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Blazor Server：组件在服务器上运行，浏览器只负责显示和转发操作
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// 后端 API 的地址：appsettings.json 给出默认值（本机的 http://localhost:5054/）
// 部署到别的环境时，用 appsettings.{环境}.json 或环境变量 Api__BaseUrl 覆盖
// 读不到就直接报错：比请求发到错误的地址、再报一个看不懂的网络错误要好查
// 请求由本服务器发出，不经过浏览器，所以不受后端 CORS 名单限制
var apiBaseUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("缺少配置 Api:BaseUrl，请在 appsettings.json 中设置后端 API 地址");

// 结尾补上 "/"：相对路径 "engine-blocks/..." 才会拼在 BaseUrl 后面，而不是替换掉它的最后一段
if (!apiBaseUrl.EndsWith('/'))
    apiBaseUrl += "/";

builder.Services.AddHttpClient<EngineTraceApi>(http =>
{
    http.BaseAddress = new Uri(apiBaseUrl);
    http.Timeout = TimeSpan.FromSeconds(15);   // 默认 100 秒，用户等不了这么久
});

// 工厂时区：页面在服务器上生成，不能用"本机时区"（服务器常设为 UTC），要明确指定
// 名称不存在时 FindSystemTimeZoneById 会抛异常，启动就失败，不会悄悄显示错误的时间
DisplayText.FactoryTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
    builder.Configuration["Factory:TimeZone"]
    ?? throw new InvalidOperationException("缺少配置 Factory:TimeZone，请在 appsettings.json 中设置工厂时区，如 Europe/Paris"));

var app = builder.Build();

// 地址不匹配任何页面时，显示 Pages/NotFound.razor（状态码仍是 404）
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseHttpsRedirection();

app.UseAntiforgery();   // MapRazorComponents 要求有这个中间件

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
