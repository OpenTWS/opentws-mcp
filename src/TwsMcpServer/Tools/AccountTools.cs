using System.ComponentModel;
using ModelContextProtocol.Server;

namespace TwsMcpServer.Tools;

[McpServerToolType]
public class AccountTools(TwsService tws)
{
    [McpServerTool(Name = "get_positions")]
    [Description("List all open positions in the connected Interactive Brokers account(s).")]
    public async Task<object> GetPositions()
    {
        var controller = await tws.GetControllerAsync();
        var positions = await controller.RequestPositions();

        return positions.Select(p => new
        {
            p.Account,
            p.Contract.Symbol,
            p.Contract.SecType,
            p.Contract.Currency,
            p.Contract.LocalSymbol,
            p.Contract.ConId,
            p.Position,
            p.AverageCost,
        }).ToList();
    }

    [McpServerTool(Name = "get_account_summary")]
    [Description("Get account values (net liquidation, buying power, margin, cash balances, etc.) for an account. The account id looks like DU1234567 (paper) or U1234567 (live); it is also returned by get_positions.")]
    public async Task<object> GetAccountSummary(
        [Description("The account id, e.g. DU1234567")] string accountId)
    {
        var controller = await tws.GetControllerAsync();
        var details = await controller.GetAccountDetailsAsync(accountId);

        return details.OrderBy(kv => kv.Key).ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    [McpServerTool(Name = "get_open_orders")]
    [Description("List all open (working) orders. Read-only: this server cannot place or cancel orders.")]
    public async Task<object> GetOpenOrders()
    {
        var controller = await tws.GetControllerAsync();
        var openOrders = await controller.RequestOpenOrders();

        return openOrders.Select(o => new
        {
            o.OrderId,
            o.Contract.Symbol,
            o.Contract.SecType,
            o.Contract.LocalSymbol,
            o.Order.Action,
            o.Order.OrderType,
            o.Order.TotalQuantity,
            o.Order.LmtPrice,
            o.Order.AuxPrice,
            o.Order.Tif,
            Status = o.OrderState?.Status,
        }).ToList();
    }

    [McpServerTool(Name = "get_executions")]
    [Description("List today's trade executions (fills).")]
    public async Task<object> GetExecutions()
    {
        var controller = await tws.GetControllerAsync();
        var executions = await controller.RequestExecutions();

        return executions.Select(e => new
        {
            e.Contract.Symbol,
            e.Contract.SecType,
            e.Contract.LocalSymbol,
            e.Execution.Side,
            e.Execution.Shares,
            e.Execution.Price,
            e.Execution.Time,
            e.Execution.Exchange,
            e.Execution.AcctNumber,
            e.Execution.ExecId,
        }).ToList();
    }

    [McpServerTool(Name = "get_pnl")]
    [Description("Get the daily, unrealized and realized PnL for an account.")]
    public async Task<object> GetPnl(
        [Description("The account id, e.g. DU1234567")] string accountId,
        [Description("Optional model code; usually leave empty")] string modelCode = "")
    {
        var controller = await tws.GetControllerAsync();
        var pnl = await controller.RequestPnL(accountId, modelCode);

        return new
        {
            pnl.DailyPnL,
            pnl.UnrealizedPnL,
            pnl.RealizedPnL,
        };
    }

    [McpServerTool(Name = "get_pnl_single")]
    [Description("Get the PnL for a single position, identified by its contract id (conId). Get the conId from get_positions or get_contract_details.")]
    public async Task<object> GetPnlSingle(
        [Description("The account id, e.g. DU1234567")] string accountId,
        [Description("The contract id (conId) of the position")] int conId,
        [Description("Optional model code; usually leave empty")] string modelCode = "")
    {
        var controller = await tws.GetControllerAsync();
        var pnl = await controller.RequestPnLSingle(accountId, modelCode, conId);

        return new
        {
            pnl.Position,
            pnl.DailyPnL,
            pnl.UnrealizedPnL,
            pnl.RealizedPnL,
            pnl.Value,
        };
    }
}
