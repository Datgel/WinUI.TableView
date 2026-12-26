using Microsoft.UI.Xaml.Automation.Peers;
using WinUI.TableView.AutomationPeers;

namespace WinUI.TableView;

/// <summary>
/// Partial class for TableView that provides UI Automation support.
/// </summary>
public partial class TableView
{
    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TableViewAutomationPeer(this);
    }

    /// <summary>
    /// Creates the UI Automation peer of a row. An application overrides this to describe its rows itself
    /// (Datgel DH-1450): one whose table selects cells may withhold a row's <c>SelectionItem</c> pattern.
    /// </summary>
    protected internal virtual AutomationPeer CreateRowAutomationPeer(TableViewRow row)
    {
        return new TableViewRowAutomationPeer(row);
    }

    /// <summary>
    /// Creates the UI Automation peer of a cell. An application overrides this to describe its cells itself.
    /// </summary>
    protected internal virtual AutomationPeer CreateCellAutomationPeer(TableViewCell cell)
    {
        return new TableViewCellAutomationPeer(cell);
    }
}
