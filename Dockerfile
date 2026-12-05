FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

# QuestPDF renders via SkiaSharp, which resolves font families through fontconfig.
# The base image ships no fonts, so FontFamily("Arial") fell back to QuestPDF's
# bundled Lato, which has no Greek glyphs - every Greek string rendered as boxes.
# Liberation Sans is metric-compatible with Arial and fontconfig aliases Arial to
# it automatically; DejaVu is kept as a broad-coverage fallback.
RUN apt-get update \
    && apt-get install -y --no-install-recommends fonts-liberation fonts-dejavu-core fontconfig \
    && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["Invoqs.API.csproj", "./"]
RUN dotnet restore "Invoqs.API.csproj"
COPY . .
# No separate build step: dotnet publish compiles on its own, and nothing ever
# consumed /app/build. Building twice doubled the compile time on the Linode box
# and pushed the deploy past the SSH action's timeout.

FROM build AS publish
RUN dotnet publish "Invoqs.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Invoqs.API.dll"]