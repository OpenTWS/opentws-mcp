using System.ComponentModel;
using IBApi;
using ModelContextProtocol.Server;

namespace TwsMcpServer.Tools;

[McpServerToolType]
public class MarketDataTools(TwsService tws)
{
    [McpServerTool(Name = "get_quote")]
    [Description("Get a market data snapshot (bid/ask/last/open/high/low/close/volume) for any instrument: stock, index, forex pair, future or a single option. Takes ~10-20 seconds because IB market data snapshots have a fixed settle time.")]
    public async Task<object> GetQuote(
        [Description("The ticker symbol, e.g. AAPL")] string symbol,
        [Description("Security type: STK, IND, CASH, FUT, OPT. Default STK")] string secType = "STK",
        [Description("Exchange, default SMART")] string exchange = "SMART",
        [Description("Currency, default USD")] string currency = "USD",
        [Description("For OPT/FUT: last trade date or contract month, format yyyyMMdd or yyyyMM")] string? lastTradeDateOrContractMonth = null,
        [Description("For OPT: strike price")] double? strike = null,
        [Description("For OPT: right, C for call or P for put")] string? right = null)
    {
        var controller = await tws.GetControllerAsync();

        var contract = new Contract
        {
            Symbol = symbol,
            SecType = secType,
            Exchange = exchange,
            Currency = currency,
        };

        if (lastTradeDateOrContractMonth != null)
        {
            contract.LastTradeDateOrContractMonth = lastTradeDateOrContractMonth;
        }

        if (strike.HasValue)
        {
            contract.Strike = strike.Value;
        }

        if (right != null)
        {
            contract.Right = right;
        }

        var snapshot = await controller.GetMarketDataSnapshotAsync(contract);
        return QuoteDto.From(snapshot);
    }

    [McpServerTool(Name = "get_historical_data")]
    [Description("Get historical price bars (OHLCV) for an instrument from Interactive Brokers.")]
    public async Task<object> GetHistoricalData(
        [Description("The ticker symbol, e.g. AAPL")] string symbol,
        [Description("Bar duration to fetch, e.g. '60 S', '30 D', '13 W', '6 M', '10 Y'. Default '1 D'")] string duration = "1 D",
        [Description("Bar size: '1 min', '5 mins', '15 mins', '1 hour', '1 day', etc. Default '1 hour'")] string barSize = "1 hour",
        [Description("What to show: TRADES, MIDPOINT, BID, ASK. Default TRADES")] string whatToShow = "TRADES",
        [Description("End date-time of the request in ISO format (e.g. 2026-07-03T16:00:00). Default: now")] string? endDateTime = null,
        [Description("Security type: STK, IND, CASH, FUT. Default STK")] string secType = "STK",
        [Description("Exchange, default SMART")] string exchange = "SMART",
        [Description("Currency, default USD")] string currency = "USD",
        [Description("Only include regular trading hours. Default true")] bool useRth = true)
    {
        var controller = await tws.GetControllerAsync();

        var contract = new Contract
        {
            Symbol = symbol,
            SecType = secType,
            Exchange = exchange,
            Currency = currency,
        };

        var end = endDateTime == null ? DateTime.Now : DateTime.Parse(endDateTime);

        var bars = await controller.GetHistoricalDataAsync(
            contract,
            end,
            duration,
            barSize,
            whatToShow,
            useRth ? 1 : 0,
            1);

        return bars.Select(b => new
        {
            b.Date,
            b.Open,
            b.High,
            b.Low,
            b.Close,
            b.Volume,
        }).ToList();
    }
}
