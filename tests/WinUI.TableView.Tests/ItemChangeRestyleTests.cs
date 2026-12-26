using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace WinUI.TableView.Tests;

/// <summary>
/// Datgel DH-7271 - a changed property restyles the item's row only when that row is realised, and costs nothing for an item
/// that is off screen. Each change used to call ContainerFromItem, which searches every item and, on Uno, builds a set of the
/// panel's children: filling 4,611 rows of 42 calculated fields held Hub's UI thread for 4.2 s.
/// </summary>
[TestClass]
public class ItemChangeRestyleTests
{
    [UITestMethod]
    public async Task A_change_to_a_row_on_screen_restyles_its_cells()
    {
        var asked = new List<object?>();
        var (tableView, items) = await CreateTableViewAsync(200, asked);
        asked.Clear();

        items[1].Name = "changed";

        Assert.IsTrue(asked.Count > 0, "the cells of a row on screen were not restyled.");
        Assert.IsTrue(asked.All(i => ReferenceEquals(i, items[1])), "another row was restyled.");
        Assert.IsNotNull(tableView.ContainerFromItem(items[1]), "control: the row must be realised.");
    }

    [UITestMethod]
    public async Task A_row_changed_off_screen_is_styled_when_it_scrolls_into_view()
    {
        var asked = new List<object?>();
        var (tableView, items) = await CreateTableViewAsync(200, asked);
        Assert.IsNull(tableView.ContainerFromItem(items[150]), "control: the row must not be realised.");
        asked.Clear();

        items[150].Name = "changed";
        Assert.AreEqual(0, asked.Count, "a row that is not realised was restyled.");

        await tableView.ScrollRowIntoView(150);
        await SettleAsync();
        Assert.IsTrue(asked.Any(i => ReferenceEquals(i, items[150])), "the row was not styled when it came into view.");
    }

    [UITestMethod]
    public async Task Changes_to_rows_off_screen_allocate_next_to_nothing()
    {
        var (_, items) = await CreateTableViewAsync(2000, []);
        var args = new PropertyChangedEventArgs(nameof(Item.Name));
        items[1500].Raise(args); // the first call may compile code

        const int changes = 4000;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < changes; i++)
        {
            items[1000 + (i % 900)].Raise(args);
        }
        var perChange = (GC.GetAllocatedBytesForCurrentThread() - before) / (double)changes;

        // The collection view's own handler asks its (empty) sort and filter lists, a few small allocations; the set of the
        // panel's children that ContainerFromItem built was well over a kilobyte.
        Assert.IsTrue(perChange < 600, $"{perChange:F0} bytes were allocated for each change to a row that is off screen (DH-7271).");
    }

    private static async Task<(TableView TableView, List<Item> Items)> CreateTableViewAsync(int count, List<object?> asked)
    {
        var items = Enumerable.Range(0, count).Select(i => new Item { Name = $"n{i}" }).ToList();
        var tableView = new TableView
        {
            ItemsSource = items,
            AutoGenerateColumns = false,
            Width = 300,
            Height = 300,
            RowHeight = 40,
        };
        tableView.ConditionalCellStyles.Add(new TableViewConditionalCellStyle
        {
            Predicate = context =>
            {
                asked.Add(context.DataItem);
                return false;
            },
            Style = new Style(typeof(TableViewCell)),
        });
        tableView.Columns.Add(new TableViewTextColumn
        {
            Header = "Name",
            Binding = new Binding { Path = new PropertyPath(nameof(Item.Name)) },
            Width = new GridLength(120),
        });
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await SettleAsync();
        return (tableView, items);
    }

    private static async Task SettleAsync()
    {
        for (var i = 0; i < 6; i++)
            await Task.Delay(50);
    }

    public sealed class Item : INotifyPropertyChanged
    {
        private string? _name;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string? Name
        {
            get => _name;
            set
            {
                _name = value;
                Raise(new PropertyChangedEventArgs(nameof(Name)));
            }
        }

        public void Raise(PropertyChangedEventArgs args) => PropertyChanged?.Invoke(this, args);
    }
}
