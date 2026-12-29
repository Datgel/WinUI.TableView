using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Linq;
using System.Threading.Tasks;
using Windows.Foundation;

namespace WinUI.TableView.Tests;

/// <summary>
/// Datgel fork (DH-8706): a cell's menu stays open when the app makes that cell the current one as the menu opens. The table
/// moved the focus to the new current cell a moment later, which closed the menu, if the focus was outside the table before.
/// </summary>
[TestClass]
public class ContextFlyoutFocusTests
{
    private FrameworkElement? _content;

    [TestCleanup]
    public async Task CleanupAsync()
    {
        if (_content is not null)
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(_content);
        }
    }

    [UITestMethod]
    public Task CellMenu_StaysOpen_WhenTheFocusWasOutsideTheTable() => CellMenuStaysOpen(focusStartsInTheTable: false);

    [UITestMethod]
    public Task CellMenu_StaysOpen_WhenTheFocusWasInTheTable() => CellMenuStaysOpen(focusStartsInTheTable: true);

    private async Task CellMenuStaysOpen(bool focusStartsInTheTable)
    {
        var flyout = new MenuFlyout { Items = { new MenuFlyoutItem { Text = "Item" } } };
        var tableView = new TableView
        {
            Width = 400,
            Height = 300,
            AutoGenerateColumns = false,
            SelectionUnit = TableViewSelectionUnit.Cell,
            ItemsSource = Enumerable.Range(0, 50).Select(i => $"Item {i}").ToList(),
            CellContextFlyout = flyout
        };
        tableView.Columns.Add(new TableViewTextColumn { Header = "A", Width = new GridLength(150), Binding = new Binding() });
        tableView.Columns.Add(new TableViewTextColumn { Header = "B", Width = new GridLength(150), Binding = new Binding() });
        tableView.CellContextFlyoutOpening += (_, e) => tableView.CurrentCellSlot = e.Slot;

        var before = new TextBox();
        _content = new StackPanel { Children = { before, tableView } };
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(_content);
        await Task.Delay(500);

        if (focusStartsInTheTable)
        {
            tableView.CurrentCellSlot = new TableViewCellSlot(0, 0);
            await Task.Delay(500);
        }
        else if (!before.Focus(FocusState.Programmatic))
        {
            Assert.Inconclusive("The test window cannot take keyboard focus here.");
        }

        var slot = new TableViewCellSlot(3, 1);
        var closed = false;
        flyout.Closed += (_, _) => closed = true;
        Assert.IsTrue(tableView.GetCellFromSlot(slot)!.RequestContext(new Point(5, 5)));

        await Task.Delay(1500);

        Assert.AreEqual(slot, tableView.CurrentCellSlot);
        Assert.IsTrue(flyout.IsOpen && !closed, "The menu closed again.");
        flyout.Hide();
        await Task.Delay(300);
    }
}
