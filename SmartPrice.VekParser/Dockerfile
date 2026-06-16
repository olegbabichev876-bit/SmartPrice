FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["SmartPrice.VekParser/SmartPrice.VekParser.csproj", "SmartPrice.VekParser/"]
RUN dotnet restore "SmartPrice.VekParser/SmartPrice.VekParser.csproj"
COPY SmartPrice.VekParser/ SmartPrice.VekParser/
RUN dotnet publish "SmartPrice.VekParser/SmartPrice.VekParser.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SmartPrice.VekParser.dll"]
