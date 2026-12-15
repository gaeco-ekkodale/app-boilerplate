# Build context: the repository root, so that Directory.Build.props (assembly names) is available;
# global.json, Directory.Packages.props and the solution live in Server/.
# The NuGet config comes as the build secret "nugetconfig", so feed credentials never end up in a layer.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "./"]
COPY ["Server/global.json", "Server/Directory.Packages.props", "Server/"]
COPY ["Server/Api/Api.csproj", "Server/Api/"]
WORKDIR /src/Server
RUN --mount=type=secret,id=nugetconfig \
    dotnet restore "Api/Api.csproj" --configfile /run/secrets/nugetconfig

COPY Server/Api/ Api/
RUN dotnet publish "Api/Api.csproj" -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:80
EXPOSE 80
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Gaeco.Boilerplate.Api.dll"]
