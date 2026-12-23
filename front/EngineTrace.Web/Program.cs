using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using EngineTrace.Web;
using EngineTrace.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// 后端 API 的地址：wwwroot/appsettings.json 给出默认值（本机的 http://localhost:5054/），任何环境都能读到
// 部署到别的环境时，用 wwwroot/appsettings.{环境}.json（如 appsettings.Production.json）覆盖，后加载的优先
// 读不到就直接报错：比请求发到错误的地址、再报一个看不懂的网络错误要好查
// 注意：后端的 CORS 名单（Cors:AllowedOrigins）里要有本前端的地址，浏览器才允许读取响应
var apiBaseUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("缺少配置 Api:BaseUrl，请在 wwwroot/appsettings.json 中设置后端 API 地址");

// 结尾补上 "/"：相对路径 "engine-blocks/..." 才会拼在 BaseUrl 后面，而不是替换掉它的最后一段
if (!apiBaseUrl.EndsWith('/'))
    apiBaseUrl += "/";

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
builder.Services.AddScoped<EngineTraceApi>();

await builder.Build().RunAsync();
