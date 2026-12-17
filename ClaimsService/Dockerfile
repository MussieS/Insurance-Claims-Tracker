FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["ClaimsService/ClaimsService.csproj", "ClaimsService/"]
RUN dotnet restore "ClaimsService/ClaimsService.csproj"

COPY ClaimsService/. ClaimsService/
RUN dotnet publish "ClaimsService/ClaimsService.csproj" \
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

ENTRYPOINT ["dotnet", "ClaimsService.dll"]
