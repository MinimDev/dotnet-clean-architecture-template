# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy MSBuild central props & NuGet config FIRST so `TargetFramework` and Central Package Management
# are available during `dotnet restore` (fixes layer-cached restore).
COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]
COPY ["nuget.config", "./"]
COPY ["CleanArchitecture.sln", "./"]

# Copy project files
COPY ["src/Core/CleanArchitecture.Domain/CleanArchitecture.Domain.csproj", "src/Core/CleanArchitecture.Domain/"]
COPY ["src/Core/CleanArchitecture.Application/CleanArchitecture.Application.csproj", "src/Core/CleanArchitecture.Application/"]
COPY ["src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/CleanArchitecture.Infrastructure.Persistence.csproj", "src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/"]
COPY ["src/Infrastructure/CleanArchitecture.Infrastructure.Identity/CleanArchitecture.Infrastructure.Identity.csproj", "src/Infrastructure/CleanArchitecture.Infrastructure.Identity/"]
COPY ["src/Infrastructure/CleanArchitecture.Infrastructure.Shared/CleanArchitecture.Infrastructure.Shared.csproj", "src/Infrastructure/CleanArchitecture.Infrastructure.Shared/"]
#+#if (UseMessaging)
COPY ["src/Infrastructure/CleanArchitecture.Infrastructure.Messaging/CleanArchitecture.Infrastructure.Messaging.csproj", "src/Infrastructure/CleanArchitecture.Infrastructure.Messaging/"]
#+#endif
COPY ["src/Presentation/CleanArchitecture.WebAPI/CleanArchitecture.WebAPI.csproj", "src/Presentation/CleanArchitecture.WebAPI/"]

# Restore dependencies
RUN dotnet restore "src/Presentation/CleanArchitecture.WebAPI/CleanArchitecture.WebAPI.csproj"

# Copy everything else
COPY . .

# Publish
WORKDIR "/src/src/Presentation/CleanArchitecture.WebAPI"
RUN dotnet publish "CleanArchitecture.WebAPI.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage (non-root user)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "CleanArchitecture.WebAPI.dll"]
