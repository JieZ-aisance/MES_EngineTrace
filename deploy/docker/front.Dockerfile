# 前端的镜像。在仓库根目录构建：docker build -f deploy/docker/front.Dockerfile -t enginetrace-front .

# 阶段 1：编译
## mcr.microsoft.com/dotnet/sdk:10.0是微软提供的 .NET 开发工具镜像的完整地址
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 先只复制项目文件，下载 NuGet 包
COPY front/src/EngineTrace.Web/EngineTrace.Web.csproj EngineTrace.Web/
COPY front/src/EngineTrace.UI/EngineTrace.UI.csproj EngineTrace.UI/
 # 这时还没有 .razor 文件，所以要说明需要 Blazor 的脚本（blazor.web.js）
RUN dotnet restore EngineTrace.Web -p:RequiresAspNetWebAssets=true

# 再复制源代码，编译
COPY front/src/ .
RUN dotnet publish EngineTrace.Web --configuration Release --no-restore --output /app -p:UseAppHost=false

# 阶段 2：运行
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "EngineTrace.Web.dll"]
