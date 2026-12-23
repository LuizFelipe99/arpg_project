FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY Directory.Build.props ./
COPY Arpg.Api/Arpg.Api.csproj Arpg.Api/
RUN dotnet restore Arpg.Api
COPY Arpg.Api/ Arpg.Api/
RUN dotnet publish Arpg.Api --no-restore -c Release -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Arpg.Api.dll"]
