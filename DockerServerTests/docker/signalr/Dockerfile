# SDK image already on the review machine (dotnet 11.0.100); pinned by digest.
FROM mcr.microsoft.com/dotnet/sdk:11.0@sha256:65f3c7c6a25a239ab3e6719f2896147e7b68242ff2d8818dd70498bde6ef8bea AS build
WORKDIR /src
COPY SignalRHub.csproj Program.cs ./
RUN dotnet publish SignalRHub.csproj -c Release -o /app --nologo

FROM mcr.microsoft.com/dotnet/sdk:11.0@sha256:65f3c7c6a25a239ab3e6719f2896147e7b68242ff2d8818dd70498bde6ef8bea
WORKDIR /app
COPY --from=build /app /app
ENV ASPNETCORE_URLS=http://0.0.0.0:8080 DOTNET_NOLOGO=1
EXPOSE 8080
ENTRYPOINT ["dotnet", "/app/SignalRHub.dll"]
