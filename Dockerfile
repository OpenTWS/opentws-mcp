FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG TARGETARCH
WORKDIR /src

COPY src/TwsMcpServer/TwsMcpServer.csproj src/TwsMcpServer/
RUN dotnet restore src/TwsMcpServer/TwsMcpServer.csproj -a $TARGETARCH

COPY src/TwsMcpServer/ src/TwsMcpServer/
RUN dotnet publish src/TwsMcpServer/TwsMcpServer.csproj -c Release -a $TARGETARCH -o /app --no-restore

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app
COPY --from=build /app .

ENV TWS_HOST=127.0.0.1 \
    TWS_PORT=7497 \
    TWS_CLIENT_ID=148 \
    TWS_MARKET_DATA_TYPE=3

ENTRYPOINT ["dotnet", "TwsMcpServer.dll"]
