using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Linq;
using System.Threading.Tasks;

namespace WinUI.TableView.Tests;

/// <summary>
/// Datgel DH-7749 - a burst of selection changes scrolls the table at most once, to the row selected when it settles, and not
/// at all when several rows end up selected. Each change that passed through "one row selected" used to queue its own scroll,
/// so re-selecting two far-apart rows again and again bounced the list between them (Hub UI runs 48932385780, 48934285018).
/// </summary>
[TestClass]
public class SelectionScrollTests
{
    [UITestMethod]
    public async Task Reselecting_two_far_rows_again_and_again_starts_no_scroll()
    {
        var tableView = await CreateTableViewAsync();

        for (var i = 0; i < 13; i++)
        {
            tableView.SelectedItems.Clear();
            tableView.SelectedItems.Add(tableView.Items[30]);
            tableView.SelectedItems.Add(tableView.Items[170]);
        }
        await SettleAsync();

        Assert.AreEqual(2, tableView.SelectedItems.Count, "control: two rows must be selected.");
        Assert.AreEqual(0, tableView.SelectionScrollCount, "a selection of two rows scrolled the table (DH-7749).");
    }

    [UITestMethod]
    public async Task A_burst_that_ends_on_one_row_scrolls_once_to_that_row()
    {
        var tableView = await CreateTableViewAsync();

        foreach (var index in new[] { 30, 170, 60, 170, 120 })
        {
            tableView.SelectedItems.Clear();
            tableView.SelectedItems.Add(tableView.Items[index]);
        }
        await SettleAsync();

        Assert.AreEqual(1, tableView.SelectionScrollCount, "one burst must start one scroll (DH-7749).");
        Assert.IsNotNull(tableView.ContainerFromIndex(120), "the row selected last was not brought into view.");
    }

    /// <summary>Control: a later, separate selection still scrolls.</summary>
    [UITestMethod]
    public async Task Each_settled_selection_of_one_row_is_brought_into_view()
    {
        var tableView = await CreateTableViewAsync();

        tableView.SelectedItem = tableView.Items[150];
        await SettleAsync();
        Assert.IsNotNull(tableView.ContainerFromIndex(150), "the first selected row was not brought into view.");

        tableView.SelectedItem = tableView.Items[20];
        await SettleAsync();
        Assert.IsNotNull(tableView.ContainerFromIndex(20), "the second selected row was not brought into view.");
        Assert.AreEqual(2, tableView.SelectionScrollCount);
    }

    private static async Task<TableView> CreateTableViewAsync()
    {
        var tableView = new TableView
        {
            ItemsSource = Enumerable.Range(0, 200).Select(i => new Item { Name = $"n{i}" }).ToList(),
            AutoGenerateColumns = false,
            SelectionUnit = TableViewSelectionUnit.Row,
            SelectionMode = ListViewSelectionMode.Extended,
            Width = 300,
            Height = 300,
            RowHeight = 40,
        };
        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "Name",
            Binding = new Binding { Path = new PropertyPath(nameof(Item.Name)) },
            Width = new GridLength(120),
        });
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await SettleAsync();
        return tableView;
    }

    private static async Task SettleAsync()
    {
        for (var i = 0; i < 6; i++)
            await Task.Delay(50);
    }

    public sealed class Item
    {
        public string? Name { get; set; }
    }
}
