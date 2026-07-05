using AutoFinance.Broker.InteractiveBrokers;
using AutoFinance.Broker.InteractiveBrokers.Controllers;
using Microsoft.Extensions.Logging;

namespace TwsMcpServer;

/// <summary>
/// Owns the single TWS connection for the server.
/// Connects lazily on the first tool call and reconnects if the connection drops.
/// Configured through environment variables:
///   TWS_HOST             (default 127.0.0.1)
///   TWS_PORT             (default 7497 = TWS paper trading; 7496 live, 4002 IB Gateway paper, 4001 IB Gateway live)
///   TWS_CLIENT_ID        (default 148)
///   TWS_MARKET_DATA_TYPE (default 3 = delayed; 1 live, 2 frozen, 4 delayed-frozen)
/// </summary>
public sealed class TwsService(ILogger<TwsService> logger)
{
    private readonly SemaphoreSlim connectionGate = new(1, 1);
    private TwsObjectFactory? factory;

    public string Host { get; } = Environment.GetEnvironmentVariable("TWS_HOST") ?? "127.0.0.1";

    public int Port { get; } = ParseEnvInt("TWS_PORT", 7497);

    public int ClientId { get; } = ParseEnvInt("TWS_CLIENT_ID", 148);

    public int MarketDataType { get; } = ParseEnvInt("TWS_MARKET_DATA_TYPE", 3);

    public bool IsConnected => this.factory?.TwsController.Connected ?? false;

    /// <summary>
    /// Gets the connected controller, establishing the connection first if necessary.
    /// </summary>
    public async Task<ITwsController> GetControllerAsync()
    {
        await this.connectionGate.WaitAsync();
        try
        {
            this.factory ??= new TwsObjectFactory(this.Host, this.Port, this.ClientId);

            if (!this.factory.TwsController.Connected)
            {
                logger.LogInformation("Connecting to TWS at {Host}:{Port} with client id {ClientId}", this.Host, this.Port, this.ClientId);
                await this.factory.TwsController.EnsureConnectedAsync();
                this.factory.TwsController.RequestMarketDataType(this.MarketDataType);
                logger.LogInformation("Connected. Market data type set to {MarketDataType}", this.MarketDataType);
            }

            return this.factory.TwsController;
        }
        finally
        {
            this.connectionGate.Release();
        }
    }

    private static int ParseEnvInt(string name, int defaultValue)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(name), out var value) ? value : defaultValue;
    }
}
