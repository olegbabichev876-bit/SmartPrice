FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["SmartPrice.OnlinerParser/SmartPrice.OnlinerParser.csproj", "SmartPrice.OnlinerParser/"]
RUN dotnet restore "SmartPrice.OnlinerParser/SmartPrice.OnlinerParser.csproj"
COPY SmartPrice.OnlinerParser/ SmartPrice.OnlinerParser/
RUN dotnet publish "SmartPrice.OnlinerParser/SmartPrice.OnlinerParser.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SmartPrice.OnlinerParser.dll"]
