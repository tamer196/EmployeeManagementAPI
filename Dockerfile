# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0.405-noble AS build
WORKDIR /src
# Dependency layer first: only the project files, so source edits do not invalidate the restore.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY EmployeeManagementAPI/EmployeeManagementAPI.csproj EmployeeManagementAPI/
COPY EmployeeManagement.DataAccess/EmployeeManagement.DataAccess.csproj EmployeeManagement.DataAccess/
COPY EmployeeManagement.Models/EmployeeManagement.Models.csproj EmployeeManagement.Models/
RUN dotnet restore EmployeeManagementAPI/EmployeeManagementAPI.csproj
COPY EmployeeManagementAPI/ EmployeeManagementAPI/
COPY EmployeeManagement.DataAccess/ EmployeeManagement.DataAccess/
COPY EmployeeManagement.Models/ EmployeeManagement.Models/
RUN dotnet publish EmployeeManagementAPI/EmployeeManagementAPI.csproj \
    --configuration Release --no-restore --output /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble AS runtime
WORKDIR /app
COPY --from=build /app ./
# The base image ships a non-root "app" user; listen on 8080 (no privileged port needed).
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=3 \
    CMD ["dotnet", "EmployeeManagementAPI.dll", "--healthcheck"]
ENTRYPOINT ["dotnet", "EmployeeManagementAPI.dll"]
