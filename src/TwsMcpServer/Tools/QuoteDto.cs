using AutoFinance.Broker.InteractiveBrokers.Models;

namespace TwsMcpServer.Tools;

/// <summary>
/// A compact, LLM-friendly view of a market data snapshot.
/// </summary>
public record QuoteDto(
    bool IsComplete,
    double? Bid,
    double? Ask,
    double? Last,
    double? Open,
    double? High,
    double? Low,
    double? Close,
    int? BidSize,
    int? AskSize,
    int? LastSize,
    int? Volume,
    GreeksDto? Greeks)
{
    public static QuoteDto From(MarketDataSnapshot snapshot)
    {
        // Prefer the model-based computation; fall back to last/bid/ask computations
        var greeks = snapshot.ModelGreeks ?? snapshot.LastGreeks ?? snapshot.BidGreeks ?? snapshot.AskGreeks;

        return new QuoteDto(
            snapshot.IsComplete,
            snapshot.BidPrice,
            snapshot.AskPrice,
            snapshot.LastPrice,
            snapshot.OpenPrice,
            snapshot.HighPrice,
            snapshot.LowPrice,
            snapshot.ClosePrice,
            snapshot.BidSize,
            snapshot.AskSize,
            snapshot.LastSize,
            snapshot.Volume,
            greeks == null ? null : GreeksDto.From(greeks));
    }
}

/// <summary>
/// Option greeks as reported by the TWS option model.
/// </summary>
public record GreeksDto(
    double ImpliedVolatility,
    double Delta,
    double Gamma,
    double Vega,
    double Theta,
    double OptionPrice,
    double UnderlyingPrice)
{
    public static GreeksDto From(OptionGreeks greeks)
    {
        return new GreeksDto(
            greeks.ImpliedVolatility,
            greeks.Delta,
            greeks.Gamma,
            greeks.Vega,
            greeks.Theta,
            greeks.OptionPrice,
            greeks.UnderlyingPrice);
    }
}
