# syntax=docker/dockerfile:1.4
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["ML_RM_Checker/ML_RM_Checker.csproj", "business-service/ML_RM_Checker/"]
COPY ["ML_RM_Checker.BLL/ML_RM_Checker.BLL.csproj", "business-service/ML_RM_Checker.BLL/"]
COPY ["ML_RM_Checker.DAL/ML_RM_Checker.DAL.csproj", "business-service/ML_RM_Checker.DAL/"]
COPY --from=auth-service ["MyLittleChecker.Shared/MyLittleChecker.Shared.csproj", "auth-service/MyLittleChecker.Shared/"]
RUN dotnet restore "business-service/ML_RM_Checker/ML_RM_Checker.csproj"

COPY . business-service/
COPY --from=auth-service MyLittleChecker.Shared/ auth-service/MyLittleChecker.Shared/

RUN dotnet publish "business-service/ML_RM_Checker/ML_RM_Checker.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "ML_RM_Checker.dll"]
