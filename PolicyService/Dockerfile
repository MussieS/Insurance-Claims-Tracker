FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["PolicyService/PolicyService.csproj", "PolicyService/"]
RUN dotnet restore "PolicyService/PolicyService.csproj"

COPY PolicyService/. PolicyService/
RUN dotnet publish "PolicyService/PolicyService.csproj" \
    --configuration Release \
    --output /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

USER root
RUN mkdir -p /data && chown app:app /data
USER app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "PolicyService.dll"]
