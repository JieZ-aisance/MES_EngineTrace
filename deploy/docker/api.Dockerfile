# API 的镜像。在仓库根目录构建：docker build -f deploy/docker/api.Dockerfile -t enginetrace-api .

# 阶段 1：编译。用带 SDK 的镜像
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 先只复制项目文件，下载 NuGet 包：以后只改代码时，这几步直接用缓存
COPY back/src/EngineTrace.Api/EngineTrace.Api.csproj EngineTrace.Api/
COPY back/src/EngineTrace.Application/EngineTrace.Application.csproj EngineTrace.Application/
COPY back/src/EngineTrace.Persistence/EngineTrace.Persistence.csproj EngineTrace.Persistence/
COPY back/src/EngineTrace.Domain/EngineTrace.Domain.csproj EngineTrace.Domain/
RUN dotnet restore EngineTrace.Api

# 再复制源代码，编译。参数和 deploy/app/publish.sh 一致
COPY back/src/ .
RUN dotnet publish EngineTrace.Api --configuration Release --no-restore --output /app -p:UseAppHost=false \
    && rm /app/appsettings.Development.json   # 开发环境的配置里面有开发用的密码

# 阶段 2：运行。只有运行时，没有 SDK 和源代码
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# 不用 root 运行。APP_UID 是官方镜像里准备好的普通用户
USER $APP_UID
# 官方镜像默认监听 8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "EngineTrace.Api.dll"]
