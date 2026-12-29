using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using WinUI.TableView.Extensions;
using static WinUI.TableView.Tests.TableViewRowHostTestHelpers;

namespace WinUI.TableView.Tests;

/// <summary>
/// Tests that a table that selects rows gives the keyboard focus to the row it moves to.
/// </summary>
[TestClass]
public class TableViewRowFocusTests
{
    [UITestMethod]
    public async Task MovingToARow_FocusesIt_AndOnlyItIsATabStop()
    {
        var tableView = CreateTableView(itemCount: 50);
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await WaitForLayoutAsync(tableView);

        foreach (var index in new[] { 2, 3, 2 })
        {
            tableView.MakeSelection(new TableViewCellSlot(index, 0), shiftKey: false);
            await WaitForLayoutAsync(tableView);
            await Task.Delay(100);

            var focused = FocusManager.GetFocusedElement(tableView.XamlRoot) as TableViewRow;
            Assert.IsNotNull(focused, $"no row has the focus after moving to row {index}");
            Assert.AreEqual(index, focused.Index);
            Assert.AreEqual(index, tableView.SelectedIndex);
            CollectionAssert.AreEqual(new[] { index }, TabStops(tableView));
        }

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
    }

    [UITestMethod]
    public async Task LeavingTheTable_LeavesNoRowATabStop()
    {
        var button = new Button { Content = "Elsewhere" };
        var tableView = CreateTableView(itemCount: 50);
        var root = new StackPanel { Children = { button, tableView } };
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(root);
        await WaitForLayoutAsync(tableView);

        tableView.MakeSelection(new TableViewCellSlot(2, 0), shiftKey: false);
        await WaitForLayoutAsync(tableView);
        await Task.Delay(100);
        CollectionAssert.AreEqual(new[] { 2 }, TabStops(tableView));

        button.Focus(FocusState.Programmatic);
        await Task.Delay(100);
        Assert.AreEqual(0, TabStops(tableView).Length);

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(root);
    }

    [UITestMethod]
    public async Task AFocusedRowScrolledAway_IsNotFocusedForAnotherItem()
    {
        var tableView = CreateTableView(itemCount: 2_000);
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await WaitForLayoutAsync(tableView);
        tableView.MakeSelection(new TableViewCellSlot(2, 0), shiftKey: false);
        await WaitForLayoutAsync(tableView);
        await Task.Delay(100);
        Assert.AreEqual(2, (FocusManager.GetFocusedElement(tableView.XamlRoot) as TableViewRow)?.Index);

        await ScrollToAsync(tableView, 20_000d);
        await Task.Delay(100);

        if (FocusManager.GetFocusedElement(tableView.XamlRoot) is TableViewRow row)
        {
            Assert.AreEqual(2, row.Index, "the focus frame moved to a row nobody chose");
        }

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(tableView);
    }

    private static int[] TabStops(TableView tableView)
    {
        return [.. tableView.FindDescendants().OfType<TableViewRow>().Where(row => row.Index >= 0 && row.IsTabStop).Select(row => row.Index)];
    }

    private static TableView CreateTableView(int itemCount)
    {
        var tableView = new TableView
        {
            Width = 600,
            Height = 400,
            RowHeight = 40,
            AutoGenerateColumns = false,
            IsReadOnly = true,
            SelectionMode = ListViewSelectionMode.Extended,
            SelectionUnit = TableViewSelectionUnit.Row
        };

        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "Name",
            Width = new GridLength(200),
            Binding = new Binding { Path = new PropertyPath(nameof(HostItem.Name)) }
        });

        tableView.ItemsSource = new ObservableCollection<HostItem>(
            Enumerable.Range(0, itemCount).Select(i => new HostItem { Id = i, Name = $"Item {i}", Category = "A" }));

        return tableView;
    }
}
