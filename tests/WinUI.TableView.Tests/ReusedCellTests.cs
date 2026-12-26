using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Linq;
using System.Threading.Tasks;
using WinUI.TableView.AutomationPeers;

namespace WinUI.TableView.Tests;

/// <summary>
/// Datgel DH-8706 - what an application's own columns need from a table that reuses a row's cells between columns: a way
/// to keep the element, a cell that stays for a column that decides the row's height, a cell on demand, and its own
/// automation peers.
/// </summary>
[TestClass]
public class ReusedCellTests
{
    private const int ColumnCount = 40;

    [UITestMethod]
    public async Task A_column_that_takes_over_generates_no_element_while_tabbing_across_the_table()
    {
        var counter = new Counter();
        var tableView = await CreateTableViewAsync(counter, takesOver: true);

        var generated = await TabAcrossAsync(tableView, counter);

        // Only cells a row did not have yet may need an element: the current cell stays when its column leaves.
        Assert.IsTrue(counter.TakenOver > ColumnCount, $"control: cells must have changed column ({counter.TakenOver}).");
        Assert.IsTrue(generated < counter.TakenOver / 4, $"{generated} elements were generated beside {counter.TakenOver} taken over.");
        AssertShowsItsColumns(tableView);
    }

    /// <summary>Control: the same run without the takeover generates an element for each cell that changes column.</summary>
    [UITestMethod]
    public async Task A_column_that_does_not_take_over_generates_an_element_for_each_cell()
    {
        var counter = new Counter();
        var tableView = await CreateTableViewAsync(counter, takesOver: false);

        var generated = await TabAcrossAsync(tableView, counter);

        Assert.AreEqual(0, counter.TakenOver);
        Assert.IsTrue(generated > ColumnCount, $"only {generated} elements were generated.");
        AssertShowsItsColumns(tableView);
    }

    [UITestMethod]
    public async Task An_editor_is_never_offered_for_takeover()
    {
        var counter = new Counter();
        var tableView = await CreateTableViewAsync(counter, takesOver: true);

        Assert.IsTrue(await tableView.BeginEditAsync(new TableViewCellSlot(0, 0)));
        Assert.IsInstanceOfType<TextBox>(tableView.GetCellFromSlot(new TableViewCellSlot(0, 0))!.Content);
        Assert.IsTrue(tableView.CommitEdit());
        await SettleAsync();

        Assert.IsFalse(counter.WasOfferedEditor);
        Assert.IsInstanceOfType<TextBlock>(tableView.GetCellFromSlot(new TableViewCellSlot(0, 0))!.Content);
    }

    [UITestMethod]
    public async Task An_always_realized_column_keeps_its_cell_and_the_rows_height_when_scrolled_away()
    {
        var tableView = await CreateTableViewAsync(new Counter(), takesOver: true, memo: true);
        var row = (TableViewRow)tableView.ContainerFromIndex(0)!;
        var height = row.ActualHeight;
        var memo = tableView.Columns[0];
        Assert.IsTrue(height > 100, $"control: the memo must make the row tall ({height}).");

        tableView.SetValue(TableView.HorizontalOffsetProperty, 2000d);
        await SettleAsync();

        Assert.IsFalse(row.Cells.Any(c => c.Column == tableView.Columns[1]), "control: an ordinary column out of view has no cell.");
        Assert.IsTrue(row.Cells.Any(c => c.Column == memo), "the memo column lost its cell.");
        Assert.AreEqual(height, row.ActualHeight, 0.5, "the row changed height on a sideways scroll (DH-2231).");

        memo.AlwaysRealizeElement = false;
        await SettleAsync();
        Assert.IsFalse(row.Cells.Any(c => c.Column == memo), "a column no longer always realized kept its cell.");
    }

    [UITestMethod]
    public async Task A_row_gives_a_cell_on_demand_for_a_column_out_of_view()
    {
        var tableView = await CreateTableViewAsync(new Counter(), takesOver: true);
        var row = (TableViewRow)tableView.ContainerFromIndex(1)!;
        var column = tableView.Columns[ColumnCount - 1];
        Assert.IsFalse(row.Cells.Any(c => c.Column == column), "control: the column must be out of view.");

        var cell = row.RealizeCell(column);

        Assert.IsNotNull(cell);
        Assert.AreSame(column, cell.Column);
        Assert.AreEqual(new TableViewCellSlot(1, ColumnCount - 1), cell.Slot);
        column.Visibility = Visibility.Collapsed;
        Assert.IsNull(row.RealizeCell(column));
    }

    [UITestMethod]
    public async Task A_detached_table_keeps_its_rows_and_ignores_the_source()
    {
        var items = new System.Collections.ObjectModel.ObservableCollection<Item>(Enumerable.Range(0, 5).Select(i => new Item { Text = $"t{i}" }));
        var tableView = await CreateTableViewAsync(new Counter(), takesOver: true);
        tableView.ItemsSource = items;
        await SettleAsync();

        tableView.DetachItemsSource();
        items.Clear();
        await SettleAsync();

        Assert.AreEqual(5, tableView.Items.Count);
        Assert.IsNotNull(tableView.ContainerFromIndex(4));
    }

    private static async Task<TableViewRow> DbgRow()
    {
        var tableView = new PeerTableView { AutoGenerateColumns = false, ItemsSource = new[] { new Item { Text = "t" } } };
        tableView.Columns.Add(new TableViewTextColumn { Header = "H", Binding = new Binding { Path = new PropertyPath(nameof(Item.Text)) } });
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await SettleAsync();
        return (TableViewRow)tableView.ContainerFromIndex(0)!;
    }

    [UITestMethod]
    public async Task Dbg_a_shown() => Assert.IsNotNull(await DbgRow());

    [UITestMethod]
    public async Task Dbg_b_rowpeer() => Assert.IsNotNull(FrameworkElementAutomationPeer.CreatePeerForElement(await DbgRow()));

    [UITestMethod]
    public async Task Dbg_c_rowpattern() => Assert.IsNull(FrameworkElementAutomationPeer.CreatePeerForElement(await DbgRow()).GetPattern(PatternInterface.SelectionItem));

    [UITestMethod]
    public async Task Dbg_d_cellname() => Assert.AreEqual("my cell", FrameworkElementAutomationPeer.CreatePeerForElement((await DbgRow()).Cells[0]).GetName());

    [UITestMethod]
    public async Task The_application_may_supply_the_peers_of_rows_and_cells()
    {
        var tableView = new PeerTableView { AutoGenerateColumns = false, ItemsSource = new[] { new Item { Text = "t" } } };
        tableView.Columns.Add(new TableViewTextColumn { Header = "H", Binding = new Binding { Path = new PropertyPath(nameof(Item.Text)) } });
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await SettleAsync();
        var row = (TableViewRow)tableView.ContainerFromIndex(0)!;

        var rowPeer = FrameworkElementAutomationPeer.CreatePeerForElement(row);

        Assert.IsInstanceOfType<QuietRowPeer>(rowPeer);
        Assert.IsNull(rowPeer.GetPattern(PatternInterface.SelectionItem));
        Assert.AreEqual("my cell", FrameworkElementAutomationPeer.CreatePeerForElement(row.Cells[0]).GetName());
    }

    [UITestMethod]
    public async Task The_application_is_told_of_every_row_that_starts_or_stops_showing_an_item()
    {
        var items = Enumerable.Range(0, 200).Select(i => new Item { Text = $"t{i}" }).ToList();
        var tableView = new PeerTableView { AutoGenerateColumns = false, Height = 300, RowHeight = 40, ItemsSource = items };
        tableView.Columns.Add(new TableViewTextColumn { Header = "H", Binding = new Binding { Path = new PropertyPath(nameof(Item.Text)) } });
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(tableView);
        await SettleAsync();
        AssertShownRowsAreTagged(tableView);

        await tableView.ScrollRowIntoView(199);
        await SettleAsync();

        AssertShownRowsAreTagged(tableView);
        Assert.IsTrue(tableView.Cleared > 0, "no row was reported as leaving.");
        Assert.IsNotNull(tableView.ContainerFromIndex(199));

        static void AssertShownRowsAreTagged(TableView tableView)
        {
            foreach (var row in tableView.Rows.Where(r => r.Index >= 0))
                Assert.AreSame(row.Content, row.Tag, $"row {row.Index} was reused without being told of.");
        }
    }

    [UITestMethod]
    public void A_header_built_from_elements_is_never_named_by_its_type()
    {
        var header = new Grid();
        var column = new TableViewTextColumn { Header = header };
        Assert.AreEqual(string.Empty, TableViewRowAutomationPeer.GetColumnHeaderText(column));

        AutomationProperties.SetName(header, "Depth (m)");
        Assert.AreEqual("Depth (m)", TableViewRowAutomationPeer.GetColumnHeaderText(column));
    }

    private static async Task<int> TabAcrossAsync(TableView tableView, Counter counter)
    {
        tableView.MakeSelection(new TableViewCellSlot(0, 0), false);
        await SettleAsync();
        counter.Generated = counter.TakenOver = 0;

        for (var i = 1; i < ColumnCount; i++)
        {
            Assert.IsTrue(tableView.NavigateFromCurrentCell(Windows.System.VirtualKey.Tab));
            await Task.Delay(60);
        }

        await SettleAsync();
        Assert.AreEqual(new TableViewCellSlot(0, ColumnCount - 1), tableView.CurrentCellSlot);
        return counter.Generated;
    }

    /// <summary>Every cell shows its own column's text, whichever column the element was made for.</summary>
    private static void AssertShowsItsColumns(TableView tableView)
    {
        foreach (var cell in tableView.Rows.Where(r => r.Index >= 0).SelectMany(r => r.Cells))
        {
            var column = (CountingColumn)cell.Column!;
            Assert.AreEqual($"{column.Header}", (cell.Content as TextBlock)?.Tag as string, "the element of another column was shown.");
        }
    }

    private static async Task<TableView> CreateTableViewAsync(Counter counter, bool takesOver, bool memo = false)
    {
        var tableView = new TableView
        {
            Width = 600,
            Height = 300,
            AutoGenerateColumns = false,
            SelectionUnit = TableViewSelectionUnit.Cell,
        };

        for (var i = 0; i < ColumnCount; i++)
        {
            tableView.Columns.Add(new CountingColumn(counter, takesOver)
            {
                Header = $"C{i}",
                Width = new GridLength(100),
                Binding = new Binding { Path = new PropertyPath(nameof(Item.Text)), Mode = BindingMode.TwoWay },
                IsTall = memo && i == 0,
                AlwaysRealizeElement = memo && i == 0,
            });
        }

        tableView.ItemsSource = Enumerable.Range(0, 5).Select(i => new Item { Text = $"t{i}" }).ToList();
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
        public string Text { get; set; } = string.Empty;
    }

    private sealed class Counter
    {
        public int Generated { get; set; }
        public int TakenOver { get; set; }
        public bool WasOfferedEditor { get; set; }
    }

    private sealed partial class CountingColumn(Counter counter, bool takesOver) : TableViewTextColumn
    {
        public bool IsTall { get; set; }

        public override FrameworkElement GenerateElement(TableViewCell cell, object? dataItem)
        {
            counter.Generated++;
            var element = base.GenerateElement(cell, dataItem);
            element.Tag = $"{Header}";
            element.Height = IsTall ? 150 : double.NaN;
            return element;
        }

        protected internal override bool TryTakeOverElement(TableViewCell cell, FrameworkElement element, TableViewColumn previousColumn, object? dataItem)
        {
            counter.WasOfferedEditor |= element is TextBox;

            if (!takesOver || element is not TextBlock text || previousColumn is not CountingColumn)
            {
                return false;
            }

            counter.TakenOver++;
            text.SetBinding(TextBlock.TextProperty, Binding);
            text.Tag = $"{Header}";
            text.Height = IsTall ? 150 : double.NaN;
            return true;
        }
    }

    private sealed partial class PeerTableView : TableView
    {
        public int Cleared { get; private set; }

        protected override void OnRowPrepared(TableViewRow row) => row.Tag = row.Content;

        protected override void OnRowCleared(TableViewRow row) => Cleared++;

        protected internal override AutomationPeer CreateRowAutomationPeer(TableViewRow row) => new QuietRowPeer(row);

        protected internal override AutomationPeer CreateCellAutomationPeer(TableViewCell cell) => new NamedCellPeer(cell);
    }

    private sealed partial class QuietRowPeer(TableViewRow owner) : TableViewRowAutomationPeer(owner)
    {
        protected override object? GetPatternCore(PatternInterface patternInterface) =>
            patternInterface is PatternInterface.SelectionItem ? null : base.GetPatternCore(patternInterface);
    }

    private sealed partial class NamedCellPeer(TableViewCell owner) : TableViewCellAutomationPeer(owner)
    {
        protected override string GetNameCore() => "my cell";
    }
}
