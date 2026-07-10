# opentws-mcp

A **read-only** [MCP](https://modelcontextprotocol.io/) server for Interactive Brokers TWS / IB Gateway, built on the
[OpenTWS .NET library](https://github.com/OpenTWS/opentws-dotnet). It lets MCP clients
(Claude Desktop, Claude Code, MCP Inspector, ...) query options chains, option prices with greeks, quotes,
historical data, positions, account values, open orders, executions and PnL.

**This server cannot trade.** No order placement, modification, cancellation or liquidation tools are exposed.

## Tools

| Tool | Description | TWS API used |
|---|---|---|
| `get_connection_status` | Connection state + settings | `eConnect` |
| `get_contract_details` | Contract lookup incl. conId | `reqContractDetails` |
| `get_options_chain` | Expirations + strikes per exchange/trading class for a ticker | `reqContractDetails` + `reqSecDefOptParams` |
| `get_option_quotes` | Bid/ask/last + greeks & IV for a set of strikes | `reqMktData` (snapshot) |
| `get_quote` | Snapshot quote for any instrument | `reqMktData` (snapshot) |
| `get_historical_data` | OHLCV bars | `reqHistoricalData` |
| `get_positions` | Open positions | `reqPositions` |
| `get_account_summary` | Account values (NLV, buying power, ...) | `reqAccountUpdates` |
| `get_open_orders` | Working orders (view only) | `reqAllOpenOrders` |
| `get_executions` | Today's fills | `reqExecutions` |
| `get_pnl` / `get_pnl_single` | Account / per-position PnL | `reqPnL` / `reqPnLSingle` |

### Typical options flow

1. `get_options_chain(symbol: "AAPL")` → expirations and strikes (SMART exchange by default)
2. `get_option_quotes(symbol: "AAPL", expiration: "20260918", strikes: [200, 210], right: "C")` → bid/ask/last + delta/gamma/vega/theta/IV per strike

Quotes use IB *snapshot* market data, which takes ~10–20 seconds to settle. Up to 40 strikes per call,
fetched 20 at a time; failures are reported per strike instead of failing the whole call.

## Prerequisites

- .NET 8+ SDK
- TWS or IB Gateway running with API connections enabled
  (Configure → API → Settings → *Enable ActiveX and Socket Clients*; add `127.0.0.1` to trusted IPs)

## Building

```sh
dotnet build src/TwsMcpServer/TwsMcpServer.csproj
```

### Docker

A multi-arch container image (`linux/amd64` and `linux/arm64`, including Apple Silicon) is built and published
to GHCR (`ghcr.io/opentws/opentws-mcp`) on every push to `main` and on version tags (`v*.*.*`) by
[.github/workflows/docker.yml](.github/workflows/docker.yml).

To build it locally:

```sh
docker build -t opentws-mcp .
```

## Configuration (environment variables)

| Variable | Default | Meaning |
|---|---|---|
| `TWS_HOST` | `127.0.0.1` | TWS / IB Gateway host |
| `TWS_PORT` | `7497` | 7497 TWS paper, 7496 TWS live, 4002 Gateway paper, 4001 Gateway live |
| `TWS_CLIENT_ID` | `148` | API client id (must be unique per connected client) |
| `TWS_MARKET_DATA_TYPE` | `3` | 1 live, 2 frozen, 3 delayed, 4 delayed-frozen. Delayed works without market data subscriptions |

## Registering with a client

The server speaks MCP over stdio, so any client just needs a command that launches it and keeps stdin/stdout
attached. Below are examples running from source with `dotnet run` and from the Docker image.

TWS/IB Gateway must be reachable from wherever the server process runs. When running the server in Docker on
macOS/Windows, use `host.docker.internal` as `TWS_HOST` to reach TWS on the host; on Linux, either add
`--network host` to `docker run` (and keep `TWS_HOST=127.0.0.1`) or use the host's LAN IP.

### Claude Code

From source:

```sh
claude mcp add opentws -- dotnet run --project /path/to/opentws-mcp/src/TwsMcpServer
```

From the Docker image:

```sh
claude mcp add opentws -- docker run -i --rm -e TWS_HOST=host.docker.internal -e TWS_PORT=7497 ghcr.io/opentws/opentws-mcp:main
```

### Claude Desktop (`claude_desktop_config.json`)

From source:

```json
{
  "mcpServers": {
    "opentws": {
      "command": "dotnet",
      "args": ["run", "--project", "/path/to/opentws-mcp/src/TwsMcpServer"],
      "env": { "TWS_PORT": "7497", "TWS_MARKET_DATA_TYPE": "3" }
    }
  }
}
```

From the Docker image:

```json
{
  "mcpServers": {
    "opentws": {
      "command": "docker",
      "args": [
        "run", "-i", "--rm",
        "-e", "TWS_HOST=host.docker.internal",
        "-e", "TWS_PORT=7497",
        "-e", "TWS_MARKET_DATA_TYPE=3",
        "ghcr.io/opentws/opentws-mcp:main"
      ]
    }
  }
}
```

### MCP Inspector

```sh
npx @modelcontextprotocol/inspector dotnet run --project src/TwsMcpServer
```

Or against the Docker image:

```sh
npx @modelcontextprotocol/inspector docker run -i --rm -e TWS_HOST=host.docker.internal ghcr.io/opentws/opentws-mcp:main
```

## Notes

- Logging goes to stderr only; stdout is reserved for the MCP protocol.
- The first tool call connects to TWS and waits ~5 seconds for the socket to settle (a TWS quirk handled by the OpenTWS library).
- Future candidates (not implemented): `search_symbols` (`reqMatchingSymbols`), `get_news_providers`, `reqAccountSummary`-based summaries, market depth, scanners, fundamental data.

## The OpenTWS project

| Repository | Description | Distribution |
|---|---|---|
| [opentws-dotnet](https://github.com/OpenTWS/opentws-dotnet) | Async .NET client library for the TWS API | [`OpenTws`](https://www.nuget.org/packages/OpenTws/) on NuGet |
| [opentws-mcp](https://github.com/OpenTWS/opentws-mcp) | Read-only MCP server exposing TWS data to AI clients like Claude (this repository) | [`ghcr.io/opentws/opentws-mcp`](https://github.com/OpenTWS/opentws-mcp/pkgs/container/opentws-mcp) |
| [ib-api-dotnet](https://github.com/OpenTWS/ib-api-dotnet) | Interactive Brokers' official C# client, repackaged for modern .NET | [`OpenTws.IbApi`](https://www.nuget.org/packages/OpenTws.IbApi/) on NuGet |

## Disclaimer

OpenTWS is an unofficial, community-maintained project and is not affiliated with or endorsed by Interactive Brokers.
