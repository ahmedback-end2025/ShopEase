# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ShopEase/ShopEase.csproj ShopEase/
RUN dotnet restore ShopEase/ShopEase.csproj
COPY . .
RUN dotnet publish ShopEase/ShopEase.csproj -c Release -o /app/publish --no-restore

# ---------- run ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# folders the app writes to (email outbox, login-cookie keys); owned by the non-root "app" user
RUN mkdir -p /app/App_Data/outbox /app/keys && chown -R app:app /app/App_Data /app/keys

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "ShopEase.dll"]
