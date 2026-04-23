using Faruq.ViewModels.Connection;
using Faruq.ViewModels.Panels;
using Faruq.ViewModels.Transfer;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace Dalu.App.Views;

public static class MainView
{
    public static IRenderable Render(ConnectionViewModel connection, DualPanelViewModel dualPanel, TransferManagerViewModel transferManager, int panelHeight)
    {
        var items = new List<IRenderable>();

        items.Add(RenderTopBar(connection));

        var panelColumns = new Columns(
            PanelView.Render(dualPanel.LeftPanel, panelHeight),
            PanelView.Render(dualPanel.RightPanel, panelHeight));
        items.Add(panelColumns);

        if (transferManager.ActiveTransfers.Count > 0)
        {
            var transferItems = new List<IRenderable>();
            foreach (var transfer in transferManager.ActiveTransfers)
            {
                transferItems.Add(TransferBarView.Render(transfer));
            }
            items.Add(new Panel(new Rows(transferItems)).Header("[bold]Transfers[/]"));
        }

        items.Add(StatusBarView.RenderFunctionKeys());

        return new Rows(items);
    }

    private static IRenderable RenderTopBar(ConnectionViewModel connection)
    {
        var statusIcon = connection.ConnectionStatus switch
        {
            ConnectionStatus.Connected => "[green]\u25CF[/]",
            ConnectionStatus.Connecting => "[yellow]\u25CB[/]",
            ConnectionStatus.Reconnecting => "[yellow]\u25CB[/]",
            ConnectionStatus.Failed => "[red]\u25CF[/]",
            _ => "[dim]\u25CB[/]"
        };

        var statusText = connection.ConnectionStatus switch
        {
            ConnectionStatus.Connected => "Connected",
            ConnectionStatus.Connecting => "Connecting",
            ConnectionStatus.Reconnecting => "Reconnecting",
            ConnectionStatus.Failed => "Failed",
            _ => "Disconnected"
        };

        var hubName = connection.HubUrl;
        var latency = connection.Latency.HasValue ? $" | {connection.Latency.Value.TotalMilliseconds:0}ms" : "";
        var sessionId = connection.SessionId != Guid.Empty ? $" | Session: {connection.SessionId:N8}" : "";

        return new Panel(new Markup($"{statusIcon} [bold]{statusText}[/] | [blue]{hubName}[/]{latency}{sessionId}"))
            .Border(BoxBorder.None);
    }
}