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
/// Datgel DH-7749 - a current row that changes height is scrolled into view only when the change left it less visible than
/// it can be, one scroll at a time. Before, every height change of the current row asked <see cref="TableView.ScrollRowIntoView(int)"/>,
/// whose native ScrollIntoView recycles every realised row. A row taller than the viewer is never WHOLE, so each re-measure
/// asked again: Hub's report picker, resized through 0 px wide after a multi-row selection (rows capped at 344 DIP in a
/// 328 DIP viewer), kept its UI thread busy for 25-50 s with a UI Automation client attached (Hub UI runs 48716198822,
/// 48726453930). <c>TableView.KeepInViewScrollCount</c> counts the size-driven scrolls.
/// </summary>
[TestClass]
public class KeepRowInViewAfterResizeTests
{
    [TestMethod]
    public void A_whole_row_needs_no_scroll()
    {
        Assert.IsFalse(TableView.KeepsRowInViewAfterResize(viewportHeight: 300, rowTopInViewer: 0, rowHeight: 40));
        Assert.IsFalse(TableView.KeepsRowInViewAfterResize(300, 260, 40), "a row ending exactly at the viewer's bottom");
        Assert.IsFalse(TableView.KeepsRowInViewAfterResize(300, -0.3, 40), "a rounding hair above the top");
    }

    [TestMethod]
    public void A_row_taller_than_the_viewer_whose_top_shows_needs_no_scroll()
    {
        // The DH-7749 case: 344 DIP rows in a 328 DIP viewer. No scroll can make the row whole.
        Assert.IsFalse(TableView.KeepsRowInViewAfterResize(328, 0, 344));
        Assert.IsFalse(TableView.KeepsRowInViewAfterResize(328, 120, 344), "its top still shows lower down");
    }

    [TestMethod]
    public void A_row_pushed_out_or_cut_is_still_scrolled()
    {
        Assert.IsTrue(TableView.KeepsRowInViewAfterResize(300, 280, 40), "its bottom grew below the viewer");
        Assert.IsTrue(TableView.KeepsRowInViewAfterResize(300, 320, 40), "pushed wholly below the viewer");
        Assert.IsTrue(TableView.KeepsRowInViewAfterResize(300, -20, 40), "its top is above the viewer");
        Assert.IsTrue(TableView.KeepsRowInViewAfterResize(328, -20, 344), "a tall row whose top is hidden");
    }

    [TestMethod]
    public void A_table_that_is_not_laid_out_keeps_nothing_in_view()
    {
        Assert.IsFalse(TableView.KeepsRowInViewAfterResize(0, 0, 344));
        Assert.IsFalse(TableView.KeepsRowInViewAfterResize(double.NaN, 0, 40));
        Assert.IsFalse(TableView.KeepsRowInViewAfterResize(300, 0, 0));
    }

    /// <summary>The pin: growing the current top row past the viewer's height, again and again, starts no scroll.</summary>
    [UITestMethod]
    public async Task Growing_the_current_top_row_taller_than_the_viewer_starts_no_scroll()
    {
        var tableView = await CreateTableViewAsync();
        var sv = ScrollViewerOf(tableView);
        tableView.CurrentRowIndex = 0;
        var before = tableView.KeepInViewScrollCount;

        for (var i = 0; i < 4; i++)
        {
            tableView.RowHeight = sv.ViewportHeight + 200;
            await SettleAsync();
            tableView.RowHeight = 40;
            await SettleAsync();
        }

        Assert.AreEqual(before, tableView.KeepInViewScrollCount, "a size change of a row already in view started a scroll (DH-7749).");
        Assert.AreEqual(0d, sv.VerticalOffset, 0.5, "the table scrolled.");
    }

    /// <summary>The 0 px transient a window resize passes through: nothing is on screen, so nothing is scrolled.</summary>
    [UITestMethod]
    public async Task A_table_squeezed_to_no_width_starts_no_scroll()
    {
        var tableView = await CreateTableViewAsync();
        tableView.CurrentRowIndex = 0;
        var before = tableView.KeepInViewScrollCount;

        tableView.Width = 0;
        await SettleAsync();
        tableView.Width = 300;
        await SettleAsync();

        Assert.AreEqual(before, tableView.KeepInViewScrollCount, "a 0 px wide table scrolled its current row (DH-7749).");
    }

    /// <summary>Negative control on the same table: a current row the change pushes below the viewer IS brought back.</summary>
    [UITestMethod]
    public async Task A_current_row_pushed_below_the_viewer_is_scrolled_back_into_view()
    {
        var tableView = await CreateTableViewAsync();
        var sv = ScrollViewerOf(tableView);
        const int current = 3;
        tableView.CurrentRowIndex = current;
        var before = tableView.KeepInViewScrollCount;

        tableView.RowHeight = sv.ViewportHeight / 2;
        await SettleAsync();

        Assert.IsTrue(tableView.KeepInViewScrollCount > before, "control: the pushed row started no scroll.");
        var row = (TableViewRow)tableView.ContainerFromIndex(current);
        var top = row.TransformToVisual(sv).TransformPoint(new Point(0, 0)).Y;
        Assert.IsTrue(top >= -0.5 && top < sv.ViewportHeight, $"row {current}'s top is not in the viewer ({top}).");
    }

    private static async Task<TableView> CreateTableViewAsync()
    {
        var items = Enumerable.Range(0, 60).Select(i => new Item { Name = $"n{i}" }).ToList();
        var tableView = new TableView
        {
            ItemsSource = items,
            AutoGenerateColumns = false,
            SelectionUnit = TableViewSelectionUnit.Row,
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

    private static ScrollViewer ScrollViewerOf(TableView tableView) =>
        (ScrollViewer)typeof(TableView).GetField("_scrollViewer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(tableView)!;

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
