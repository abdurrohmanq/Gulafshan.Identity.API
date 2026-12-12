# Production image. Build context: repo ildizi
#   docker build -f Gulafshan.Identity.API/Dockerfile .

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
# keys/ (RSA kalit, volume) va logs/ (Serilog fayl) ilova foydalanuvchisi yoza oladigan bo'lishi kerak
RUN mkdir -p /app/keys /app/logs && chown -R $APP_UID /app/keys /app/logs
USER $APP_UID

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Avval faqat csproj fayllar: restore qatlami kod o'zgarganda keshdan olinadi
COPY ["src/Gulafshan.Identity.Domain/Gulafshan.Identity.Domain.csproj", "src/Gulafshan.Identity.Domain/"]
COPY ["src/Gulafshan.Identity.Application/Gulafshan.Identity.Application.csproj", "src/Gulafshan.Identity.Application/"]
COPY ["src/Gulafshan.Identity.Infrastructure/Gulafshan.Identity.Infrastructure.csproj", "src/Gulafshan.Identity.Infrastructure/"]
COPY ["Gulafshan.Identity.API/Gulafshan.Identity.API.csproj", "Gulafshan.Identity.API/"]
RUN dotnet restore "Gulafshan.Identity.API/Gulafshan.Identity.API.csproj"
COPY . .
RUN dotnet publish "Gulafshan.Identity.API/Gulafshan.Identity.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Gulafshan.Identity.API.dll"]
