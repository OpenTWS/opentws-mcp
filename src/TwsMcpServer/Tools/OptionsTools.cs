using System.ComponentModel;
using AutoFinance.Broker.InteractiveBrokers.Models;
using IBApi;
using ModelContextProtocol.Server;

namespace TwsMcpServer.Tools;

[McpServerToolType]
public class OptionsTools(TwsService tws)
{
    private const int MaxStrikesPerCall = 40;
    private const int MaxConcurrentSnapshots = 20;
    private const int PerContractTimeoutMs = 25_000;

    [McpServerTool(Name = "get_options_chain")]
    [Description("List the options chain (expirations and strikes) for an underlying ticker. Returns one entry per exchange/trading class. Use get_option_quotes afterwards to fetch prices for specific strikes.")]
    public async Task<object> GetOptionsChain(
        [Description("The underlying ticker symbol, e.g. AAPL")] string symbol,
        [Description("Filter results to a single exchange, e.g. SMART. Empty string returns all exchanges. Default SMART")] string exchange = "SMART",
        [Description("The underlying security type, default STK")] string underlyingSecType = "STK",
        [Description("Currency of the underlying, default USD")] string currency = "USD")
    {
        var controller = await tws.GetControllerAsync();

        // Resolve the underlying conId first; reqSecDefOptParams requires it
        var underlying = new Contract
        {
            Symbol = symbol,
            SecType = underlyingSecType,
            Exchange = "SMART",
            Currency = currency,
        };

        var underlyingDetails = await controller.GetContractAsync(underlying);
        if (underlyingDetails.Count == 0)
        {
            throw new InvalidOperationException($"No contract found for {symbol} ({underlyingSecType}, {currency})");
        }

        var conId = underlyingDetails[0].Contract.ConId;

        // Note: TWS returns all exchanges when the exchange argument is empty
        var chains = await controller.RequestSecurityDefinitionOptionParameters(symbol, string.Empty, underlyingSecType, conId);

        var filtered = string.IsNullOrEmpty(exchange)
            ? chains
            : chains.Where(c => string.Equals(c.Exchange, exchange, StringComparison.OrdinalIgnoreCase)).ToList();

        return new
        {
            Underlying = new
            {
                Symbol = symbol,
                ConId = conId,
                underlyingDetails[0].LongName,
            },
            Chains = filtered.Select(c => new
            {
                c.Exchange,
                c.TradingClass,
                c.Multiplier,
                Expirations = c.Expirations.OrderBy(e => e).ToList(),
                Strikes = c.Strikes.OrderBy(s => s).ToList(),
            }).ToList(),
        };
    }

    [McpServerTool(Name = "get_option_quotes")]
    [Description("Get price quotes (bid/ask/last plus greeks and implied volatility) for one or more option contracts of the same underlying, expiration and right. Get valid expirations and strikes from get_options_chain first. Quotes take ~10-20 seconds because IB market data snapshots have a fixed settle time.")]
    public async Task<object> GetOptionQuotes(
        [Description("The underlying ticker symbol, e.g. AAPL")] string symbol,
        [Description("The expiration date, format yyyyMMdd, e.g. 20260918")] string expiration,
        [Description("The strike prices to quote, e.g. [200, 210, 220]. Max 40 per call")] double[] strikes,
        [Description("C for calls, P for puts")] string right,
        [Description("Exchange, default SMART")] string exchange = "SMART",
        [Description("Currency, default USD")] string currency = "USD",
        [Description("Optional trading class to disambiguate (e.g. SPX vs SPXW weeklies)")] string? tradingClass = null)
    {
        if (strikes.Length == 0)
        {
            throw new ArgumentException("Provide at least one strike price");
        }

        if (strikes.Length > MaxStrikesPerCall)
        {
            throw new ArgumentException($"Too many strikes ({strikes.Length}); max {MaxStrikesPerCall} per call");
        }

        var controller = await tws.GetControllerAsync();

        using var throttle = new SemaphoreSlim(MaxConcurrentSnapshots, MaxConcurrentSnapshots);

        var tasks = strikes.Select(async strike =>
        {
            await throttle.WaitAsync();
            try
            {
                var contract = new Contract
                {
                    Symbol = symbol,
                    SecType = "OPT",
                    Exchange = exchange,
                    Currency = currency,
                    LastTradeDateOrContractMonth = expiration,
                    Strike = strike,
                    Right = right,
                };

                if (tradingClass != null)
                {
                    contract.TradingClass = tradingClass;
                }

                using var timeout = new CancellationTokenSource(PerContractTimeoutMs);
                var snapshot = await controller.GetMarketDataSnapshotAsync(contract, string.Empty, false, null, timeout.Token);
                return (Strike: strike, Snapshot: (MarketDataSnapshot?)snapshot, Error: (string?)null);
            }
            catch (Exception ex)
            {
                return (Strike: strike, Snapshot: null, Error: ex.Message);
            }
            finally
            {
                throttle.Release();
            }
        }).ToList();

        var results = await Task.WhenAll(tasks);

        return new
        {
            Symbol = symbol,
            Expiration = expiration,
            Right = right,
            Quotes = results.Select(r => new
            {
                r.Strike,
                Quote = r.Snapshot == null ? null : QuoteDto.From(r.Snapshot),
                r.Error,
            }).ToList(),
        };
    }
}
