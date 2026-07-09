using System.ComponentModel;
using IBApi;
using ModelContextProtocol.Server;

namespace TwsMcpServer.Tools;

[McpServerToolType]
public class ContractTools(TwsService tws)
{
    [McpServerTool(Name = "get_connection_status")]
    [Description("Get the status of the connection to TWS / IB Gateway, and the connection settings in use. Connects if not already connected.")]
    public async Task<object> GetConnectionStatus()
    {
        string? error = null;
        try
        {
            await tws.GetControllerAsync();
        }
        catch (Exception ex)
        {
            error = ex.Message;
        }

        return new
        {
            Connected = tws.IsConnected,
            tws.Host,
            tws.Port,
            tws.ClientId,
            MarketDataType = tws.MarketDataType switch
            {
                1 => "1 (live)",
                2 => "2 (frozen)",
                3 => "3 (delayed)",
                4 => "4 (delayed-frozen)",
                var other => other.ToString(),
            },
            Error = error,
        };
    }

    [McpServerTool(Name = "get_contract_details")]
    [Description("Look up contract details (including the conId) for an instrument from Interactive Brokers. Works for stocks, options, futures, forex and more.")]
    public async Task<object> GetContractDetails(
        [Description("The ticker symbol, e.g. AAPL")] string symbol,
        [Description("Security type: STK, OPT, FUT, CASH, IND, etc. Default STK")] string secType = "STK",
        [Description("Exchange, default SMART")] string exchange = "SMART",
        [Description("Currency, default USD")] string currency = "USD",
        [Description("For OPT/FUT: last trade date or contract month, format yyyyMMdd or yyyyMM")] string? lastTradeDateOrContractMonth = null,
        [Description("For OPT: strike price")] double? strike = null,
        [Description("For OPT: right, C for call or P for put")] string? right = null,
        [Description("For OPT/FUT: trading class to disambiguate contracts, e.g. pin to the standard option class (usually equal to the symbol) instead of an adjusted/special class such as 2MSFT. Without this, an expiry/strike that only exists in an adjusted class can silently resolve to the wrong contract.")] string? tradingClass = null)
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

        if (tradingClass != null)
        {
            contract.TradingClass = tradingClass;
        }

        var details = await controller.GetContractAsync(contract);

        return details.Select(d => new
        {
            d.Contract.ConId,
            d.Contract.Symbol,
            d.Contract.SecType,
            d.Contract.Exchange,
            d.Contract.PrimaryExch,
            d.Contract.Currency,
            d.Contract.LocalSymbol,
            d.Contract.TradingClass,
            d.Contract.LastTradeDateOrContractMonth,
            d.Contract.Strike,
            d.Contract.Right,
            d.Contract.Multiplier,
            d.LongName,
            d.Industry,
            d.Category,
            d.MinTick,
            d.TimeZoneId,
        }).ToList();
    }
}
