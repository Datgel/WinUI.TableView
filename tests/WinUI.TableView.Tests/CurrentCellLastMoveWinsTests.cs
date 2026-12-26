using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Linq;
using System.Threading.Tasks;
using WinUI.TableView.Extensions;

namespace WinUI.TableView.Tests;

/// <summary>
/// Datgel fork (DH-8706): when the current cell moves again before the table has scrolled to it, the last move wins.
/// </summary>
[TestClass]
public class CurrentCellLastMoveWinsTests
{
    private const int RowCount = 500;
    private const int ColumnCount = 20;

    private TableView? _tableView;

    [TestCleanup]
    public async Task CleanupAsync()
    {
        if (_tableView is not null)
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(_tableView);
        }
    }

#if !WINDOWS
    // Not on WinUI: there the framework carries out the first scroll after the second was asked for, so the rows still end at the
    // last one. Datgel ships the Uno desktop head, where the table does its own scrolling.
    [UITestMethod]
    public async Task GoingToTheFirstCell_RightAfterTheLastOne_StaysAtTheFirstCell()
    {
        var tableView = await CreateTableViewAsync();
        var first = new TableViewCellSlot(0, 0);
        tableView.CurrentCellSlot = new TableViewCellSlot(0, 1);
        await Task.Delay(200);

        tableView.CurrentCellSlot = new TableViewCellSlot(RowCount - 1, ColumnCount - 1);
        await Task.Delay(20);
        tableView.CurrentCellSlot = first;

        await AssertSettledAtAsync(tableView, first);
    }
#endif

    [UITestMethod]
    public async Task GoingAlongARow_AndStraightBack_StaysAtTheFirstCell()
    {
        var tableView = await CreateTableViewAsync();
        var first = new TableViewCellSlot(0, 0);
        tableView.CurrentCellSlot = new TableViewCellSlot(0, 1);
        await Task.Delay(200);

        for (var column = 2; column < ColumnCount; column++)
        {
            tableView.CurrentCellSlot = new TableViewCellSlot(0, column);
        }

        tableView.CurrentCellSlot = first;

        await AssertSettledAtAsync(tableView, first);
    }

    [UITestMethod]
    public async Task Tab_BeforeTheNextCellHasTheFocus_MovesOnInTheTable()
    {
        var tableView = await CreateTableViewAsync();
        tableView.CurrentCellSlot = new TableViewCellSlot(0, 0);
        await Task.Delay(200);
        Assert.IsTrue(tableView.IsFocusWithin(), "Precondition: the table has the focus");

        // The last column is out of view, so its cell gets the focus only after a scroll.
        var last = new TableViewCellSlot(0, ColumnCount - 1);
        tableView.CurrentCellSlot = last;
        Assert.IsFalse(tableView.GetCellFromSlot(last)?.IsFocusWithin() is true, "Precondition: the focus is still on its way");

        for (var column = 0; column < 3; column++)
        {
            Assert.IsTrue(tableView.HandleTabKey(new RoutedEventArgs(), tableView.GetCellFromSlot(tableView.CurrentCellSlot!.Value), shiftKey: false, ctrlKey: false));
            Assert.AreEqual(new TableViewCellSlot(1, column), tableView.CurrentCellSlot);
        }

        await Task.Delay(1000);

        Assert.AreEqual(new TableViewCellSlot(1, 2), (FocusManager.GetFocusedElement(tableView.XamlRoot!) as TableViewCell)?.Slot, "The focus left the table.");
    }

    private static async Task AssertSettledAtAsync(TableView tableView, TableViewCellSlot slot)
    {
        await Task.Delay(1000);

        Assert.AreEqual(slot, tableView.CurrentCellSlot);
        Assert.AreEqual(0d, tableView.HorizontalOffset, 0.5, "An earlier move scrolled the table sideways again.");
        Assert.AreEqual(0d, TableViewRowHostTestHelpers.GetScrollViewer(tableView).VerticalOffset, 0.5, "An earlier move scrolled the rows again.");

        var focused = FocusManager.GetFocusedElement(tableView.XamlRoot!);
        Assert.IsInstanceOfType<TableViewCell>(focused);
        Assert.AreEqual(slot, ((TableViewCell)focused!).Slot, "An earlier move took the focus.");
    }

    private async Task<TableView> CreateTableViewAsync()
    {
        var tableView = new TableView
        {
            Width = 400,
            Height = 300,
            AutoGenerateColumns = false,
            ItemsSource = Enumerable.Range(0, RowCount).Select(i => new Item { Name = $"Item {i}" }).ToList()
        };

        for (var i = 0; i < ColumnCount; i++)
        {
            tableView.Columns.Add(new TableViewTextColumn
            {
                Header = $"C{i}",
                Width = new GridLength(150),
                Binding = new Binding { Path = new PropertyPath(nameof(Item.Name)) }
            });
        }

        _tableView = tableView;
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await Task.Delay(200);

        return tableView;
    }

    private sealed class Item
    {
        public string Name { get; set; } = string.Empty;
    }
}
