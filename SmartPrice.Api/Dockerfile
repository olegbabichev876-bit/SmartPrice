FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["SmartPrice.Api/SmartPrice.Api.csproj", "SmartPrice.Api/"]
RUN dotnet restore "SmartPrice.Api/SmartPrice.Api.csproj"
COPY SmartPrice.Api/ SmartPrice.Api/
RUN dotnet publish "SmartPrice.Api/SmartPrice.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SmartPrice.Api.dll"]
