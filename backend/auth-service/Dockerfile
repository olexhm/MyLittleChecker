FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["MyLittleChecker.Auth.API/MyLittleChecker.Auth.API.csproj", "MyLittleChecker.Auth.API/"]
COPY ["MyLittleChecker.BLL/MyLittleChecker.BLL.csproj", "MyLittleChecker.BLL/"]
COPY ["MyLittleChecker.DAL/MyLittleChecker.DAL.csproj", "MyLittleChecker.DAL/"]
COPY ["MyLittleChecker.Shared/MyLittleChecker.Shared.csproj", "MyLittleChecker.Shared/"]
RUN dotnet restore "MyLittleChecker.Auth.API/MyLittleChecker.Auth.API.csproj"

COPY . .

RUN dotnet publish "MyLittleChecker.Auth.API/MyLittleChecker.Auth.API.csproj" \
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
ENTRYPOINT ["dotnet", "MyLittleChecker.Auth.API.dll"]
