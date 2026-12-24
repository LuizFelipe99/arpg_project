FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY rules/Directory.Build.props rules/
COPY rules/ArpgBase.Rules/ArpgBase.Rules.csproj rules/ArpgBase.Rules/
COPY server/Directory.Build.props server/
COPY server/Arpg.Api/Arpg.Api.csproj server/Arpg.Api/
RUN dotnet restore server/Arpg.Api
COPY data/ data/
COPY scripts/ scripts/
COPY rules/ArpgBase.Rules/ rules/ArpgBase.Rules/
COPY server/Arpg.Api/ server/Arpg.Api/
RUN dotnet publish server/Arpg.Api --no-restore -c Release -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Arpg.Api.dll"]
