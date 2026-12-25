#if !WINDOWS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Windows.Foundation.Collections;

namespace WinUI.TableView.Tests;

/// <summary>
/// Datgel DH-8602 - a sort gives the rows on screen their new items where they are. As a reset it took every row out of the
/// tree and put it back, which held Hub's UI thread for 1.5-2.7 s a click. Uno only: a WinUI list resets as before.
/// </summary>
[TestClass]
public class SortInPlaceTests
{
    [UITestMethod]
    public async Task A_sort_shows_the_new_order_in_the_same_rows_and_takes_none_out_of_the_tree()
    {
        var (tableView, items) = await CreateTableViewAsync();
        var before = Rows(tableView);
        Assert.IsTrue(before.Count > 3, "control: rows must be realised.");
        var unloaded = 0;
        foreach (var row in before.Values) row.Unloaded += (_, _) => unloaded++;
        var (resets, reordered) = Listen(tableView);

        Sort(tableView, SortDirection.Descending);
        await SettleAsync();

        AssertShows(tableView, items.OrderByDescending(i => i.Value).ToList());
        Assert.AreEqual(0, unloaded, "rows left the tree on a sort (DH-8602).");
        foreach (var (index, row) in before)
            Assert.AreSame(row, tableView.ContainerFromIndex(index), $"row {index} was replaced on a sort (DH-8602).");
        Assert.AreEqual(0, resets[0]);
        Assert.AreEqual(1, reordered[0], "a host that follows the sort must be told once.");
    }

    [UITestMethod]
    public async Task Clearing_the_sort_and_a_second_sort_key_are_shown_in_place_too()
    {
        var (tableView, items) = await CreateTableViewAsync();
        var (resets, reordered) = Listen(tableView);

        Sort(tableView, SortDirection.Descending);
        tableView.SortDescriptions.Insert(0, new SortDescription(nameof(Item.Even), SortDirection.Ascending));
        await SettleAsync();
        AssertShows(tableView, items.OrderBy(i => i.Even).ThenByDescending(i => i.Value).ToList());

        tableView.ClearAllSorting();
        await SettleAsync();
        AssertShows(tableView, [.. items]);
        Assert.AreEqual(0, resets[0]);
        Assert.AreEqual(3, reordered[0]);
    }

    [UITestMethod]
    public async Task Rows_scrolled_into_view_after_a_sort_show_the_new_order()
    {
        var (tableView, items) = await CreateTableViewAsync();
        Sort(tableView, SortDirection.Descending);
        await SettleAsync();

        await tableView.ScrollRowIntoView(150);
        await SettleAsync();

        AssertShows(tableView, items.OrderByDescending(i => i.Value).ToList());
        Assert.IsNotNull(tableView.ContainerFromIndex(150), "control: the grid must have scrolled.");
    }

    [UITestMethod]
    public async Task A_sort_with_a_row_selected_resets_as_before()
    {
        var (tableView, items) = await CreateTableViewAsync();
        tableView.SelectedItem = items[1];
        var (resets, reordered) = Listen(tableView);

        Sort(tableView, SortDirection.Descending);
        await SettleAsync();

        AssertShows(tableView, items.OrderByDescending(i => i.Value).ToList());
        Assert.AreEqual(1, resets[0]);
        Assert.AreEqual(0, reordered[0]);
    }

    [UITestMethod]
    public async Task A_sort_and_a_source_change_made_together_reset_the_view()
    {
        var (tableView, items) = await CreateTableViewAsync();
        var (resets, reordered) = Listen(tableView);

        using (((CollectionView)tableView.CollectionView).DeferRefresh())
        {
            Sort(tableView, SortDirection.Descending);
            items.RemoveAt(3);
        }
        await SettleAsync();

        AssertShows(tableView, items.OrderByDescending(i => i.Value).ToList());
        Assert.AreEqual(1, resets[0]);
        Assert.AreEqual(0, reordered[0]);
    }

    [UITestMethod]
    public async Task An_edit_and_a_delete_after_a_sort_reach_the_right_row()
    {
        var (tableView, items) = await CreateTableViewAsync();
        Sort(tableView, SortDirection.Descending);
        await SettleAsync();

        items.Remove(items.OrderByDescending(i => i.Value).ElementAt(1));
        await SettleAsync();

        AssertShows(tableView, items.OrderByDescending(i => i.Value).ToList());
    }

    private static void Sort(TableView tableView, SortDirection direction) =>
        tableView.SortDescriptions.Add(new SortDescription(nameof(Item.Value), direction));

    private static (int[] Resets, int[] Reordered) Listen(TableView tableView)
    {
        int[] resets = [0], reordered = [0];
        tableView.CollectionView.VectorChanged += (_, e) => resets[0] += e.CollectionChange is CollectionChange.Reset ? 1 : 0;
        tableView.ItemsReordered += (_, _) => reordered[0]++;
        return (resets, reordered);
    }

    private static Dictionary<int, TableViewRow> Rows(TableView tableView) =>
        Enumerable.Range(0, tableView.Items.Count)
                  .Select(i => (Index: i, Row: tableView.ContainerFromIndex(i) as TableViewRow))
                  .Where(x => x.Row is not null)
                  .ToDictionary(x => x.Index, x => x.Row!);

    /// <summary>The list, each realised row and the text its cell draws are all in <paramref name="expected"/>'s order.</summary>
    private static void AssertShows(TableView tableView, List<Item> expected)
    {
        CollectionAssert.AreEqual(expected, tableView.Items.ToList());
        var rows = Rows(tableView);
        Assert.IsTrue(rows.Count > 3, "control: rows must be realised.");
        foreach (var (index, row) in rows)
        {
            Assert.AreSame(expected[index], row.Content, $"row {index}");
            Assert.AreEqual(expected[index].Name, (row.Cells[0].Content as TextBlock)?.Text, $"the cell of row {index}");
        }
    }

    private static async Task<(TableView TableView, ObservableCollection<Item> Items)> CreateTableViewAsync()
    {
        // 7919 is prime, so the values are distinct and in no order.
        var items = new ObservableCollection<Item>(Enumerable.Range(0, 200).Select(i => new Item($"n{i}", (i + 1) * 7919 % 1009)));
        var tableView = new TableView
        {
            ItemsSource = items,
            AutoGenerateColumns = false,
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
        return (tableView, items);
    }

    private static async Task SettleAsync()
    {
        for (var i = 0; i < 6; i++)
            await Task.Delay(50);
    }

    public sealed record Item(string Name, int Value)
    {
        public bool Even => Value % 2 == 0;
    }
}
#endif
