#if !WINDOWS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.System;
using Windows.UI.Input.Preview.Injection;
using WinUI.TableView.Extensions;

namespace WinUI.TableView.Tests;

/// <summary>
/// Datgel fork (DH-8706): the keys a ScrollViewer scrolls on move the current cell. On Uno the ScrollViewer around the rows
/// took them first, so the rows scrolled and the cell with the focus stayed behind. The keys are injected, so they go through
/// the ScrollViewer as real ones do. The WinUI counterpart is TableViewKeyboardRoutingTests.
/// </summary>
[TestClass]
public class ScrollKeysMoveTheCurrentCellTests
{
    private const int RowCount = 500;
    private const int ColumnCount = 20;

    private KeyLogTableView? _tableView;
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
    public async Task CtrlEnd_ThenCtrlHome_MoveToTheLastAndTheFirstCell()
    {
        var tableView = await CreateTableViewAsync(new TableViewCellSlot(3, 1));

        await PressAsync(VirtualKey.End, ctrl: true);
        AssertFocusedCell(tableView, new TableViewCellSlot(RowCount - 1, ColumnCount - 1));

        await PressAsync(VirtualKey.Home, ctrl: true);
        AssertFocusedCell(tableView, new TableViewCellSlot(0, 0));
    }

    [UITestMethod]
    public async Task EndAndHome_StayInTheRow()
    {
        var tableView = await CreateTableViewAsync(new TableViewCellSlot(3, 1));

        await PressAsync(VirtualKey.End);
        AssertFocusedCell(tableView, new TableViewCellSlot(3, ColumnCount - 1));

        await PressAsync(VirtualKey.Home);
        AssertFocusedCell(tableView, new TableViewCellSlot(3, 0));
    }

    [UITestMethod]
    public async Task PageDownAndPageUp_MoveTheCurrentCell()
    {
        var tableView = await CreateTableViewAsync(new TableViewCellSlot(3, 1));

        await PressAsync(VirtualKey.PageDown);
        var down = tableView.CurrentCellSlot!.Value;
        Assert.IsTrue(down.Row > 5, $"Page Down left the current cell on row {down.Row}.");
        AssertFocusedCell(tableView, new TableViewCellSlot(down.Row, 1));

        await PressAsync(VirtualKey.PageUp);
        var up = tableView.CurrentCellSlot!.Value;
        Assert.IsTrue(up.Row < down.Row, $"Page Up left the current cell on row {up.Row}.");
        AssertFocusedCell(tableView, new TableViewCellSlot(up.Row, 1));
    }

    /// <summary>
    /// An arrow key the text box has no use for, at the end of its text or up and down in one line, stays with the edit.
    /// The row host moved the focus to the next cell on it, with the editor still open.
    /// </summary>
    [UITestMethod]
    public async Task ArrowKeysDuringAnEdit_LeaveTheFocusInTheEditor()
    {
        var start = new TableViewCellSlot(3, 1);
        var tableView = await CreateTableViewAsync(start);

        await PressAsync(VirtualKey.F2);
        var editor = FocusManager.GetFocusedElement(tableView.XamlRoot!) as TextBox;
        Assert.IsNotNull(editor, "F2 did not open an editor with the focus.");

        foreach (var key in new[] { VirtualKey.Right, VirtualKey.Left, VirtualKey.Up, VirtualKey.Down })
        {
            // Twice: the first press can still move the caret or take the selection off the text.
            editor.Select(key is VirtualKey.Right ? editor.Text.Length : 0, 0);
            await PressAsync(key);
            await PressAsync(key);

            Assert.IsTrue(tableView.IsEditing, $"{key} ended the edit.");
            Assert.AreSame(editor, FocusManager.GetFocusedElement(tableView.XamlRoot!), $"{key} took the focus out of the editor.");
            Assert.AreEqual(start, tableView.CurrentCellSlot, $"{key} moved the current cell.");
        }
    }

    /// <summary>
    /// The timer that hides the scroll indicator ran on after the table was unloaded and kept the table in memory.
    /// </summary>
    [UITestMethod]
    public async Task UnloadingTheTable_StopsTheScrollIndicatorTimer()
    {
        var tableView = await CreateTableViewAsync(new TableViewCellSlot(3, 1));

        tableView.ShowHorizontalScrollIndicator();
        Assert.IsTrue(tableView.IsScrollIndicatorTimerRunning, "The indicator was not shown, so this proves nothing.");

        await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(_content!);
        _content = null;

        Assert.IsFalse(tableView.IsScrollIndicatorTimerRunning, "The timer still runs after the table was unloaded.");
    }

    /// <summary>
    /// Tab ends the edit and moves on. The cell that was edited took the focus back a moment later, so the next Shift+Tab
    /// left the table.
    /// </summary>
    [UITestMethod]
    public async Task TabAfterAnEdit_LeavesTheFocusOnTheNextCell()
    {
        var tableView = await CreateTableViewAsync(new TableViewCellSlot(3, 1));
        tableView.ContinueEditingOnNavigation = false;

        await PressAsync(VirtualKey.F2);
        Assert.IsTrue(tableView.IsEditing, "F2 did not open an editor.");

        await PressAsync(VirtualKey.Tab);
        await Task.Delay(500);

        Assert.IsFalse(tableView.IsEditing, "Tab did not end the edit.");
        AssertFocusedCell(tableView, new TableViewCellSlot(3, 2));
    }

    /// <summary>
    /// The rows can take the columns now in view before the new cell has the focus, as on a page that is slow to lay out. A row
    /// then hid the cell that still had it, Uno gave the focus to the next control on the page, and the table took that for the
    /// user's choice.
    /// </summary>
    [UITestMethod]
    public async Task ColumnsInViewChangeBeforeTheNewCellHasTheFocus_KeepsTheFocusInTheTable()
    {
        var tableView = await CreateTableViewAsync(new TableViewCellSlot(0, 0), mixedKinds: true, rowCount: 1);
        var last = new TableViewCellSlot(0, ColumnCount - 1);

        tableView.CurrentCellSlot = last;
        tableView.SetValue(TableView.HorizontalOffsetProperty, 2000d);
        tableView.CompleteColumnJump();

        Assert.IsTrue(tableView.IsFocusWithin(), "The focus left the table while the current cell was moving.");

        await Task.Delay(1000);
        AssertFocusedCell(tableView, last);
    }

    [UITestMethod]
    public async Task EndAndHome_InTheOnlyRow_KeepTheFocusInTheTable()
    {
        var tableView = await CreateTableViewAsync(new TableViewCellSlot(0, 0), mixedKinds: true, rowCount: 1);

        await PressAsync(VirtualKey.End);
        AssertFocusedCell(tableView, new TableViewCellSlot(0, ColumnCount - 1));

        await PressAsync(VirtualKey.Home);
        AssertFocusedCell(tableView, new TableViewCellSlot(0, 0));
    }

    [UITestMethod]
    public async Task CtrlEnd_BetweenColumnsOfDifferentKinds_KeepsTheFocusInTheTable()
    {
        var tableView = await CreateTableViewAsync(new TableViewCellSlot(3, 1), mixedKinds: true);

        for (var round = 0; round < 3; round++)
        {
            await PressAsync(VirtualKey.End, ctrl: true);
            AssertFocusedCell(tableView, new TableViewCellSlot(RowCount - 1, ColumnCount - 1));

            await PressAsync(VirtualKey.Home, ctrl: true);
            AssertFocusedCell(tableView, new TableViewCellSlot(0, 0));
        }
    }

    [UITestMethod]
    public async Task EndThenDownAtOnce_KeepsTheFocusInTheTable()
    {
        var tableView = await CreateTableViewAsync(new TableViewCellSlot(3, 1), mixedKinds: true);

        await PressAsync(VirtualKey.End, delay: 0);
        await PressAsync(VirtualKey.Down);

        AssertFocusedCell(tableView, new TableViewCellSlot(4, ColumnCount - 1));
    }

    [UITestMethod]
    public async Task ADerivedTable_SeesEachKeyOnce()
    {
        var tableView = await CreateTableViewAsync(new TableViewCellSlot(3, 1));

        await PressAsync(VirtualKey.End);
        await PressAsync(VirtualKey.Down);
        await PressAsync(VirtualKey.Escape);

        CollectionAssert.AreEqual(new[] { VirtualKey.End, VirtualKey.Down, VirtualKey.Escape }, tableView.Keys);
    }

    private static void AssertFocusedCell(TableView tableView, TableViewCellSlot slot)
    {
        Assert.AreEqual(slot, tableView.CurrentCellSlot);
        var focused = FocusManager.GetFocusedElement(tableView.XamlRoot!) as DependencyObject;
        var focusedCell = focused as TableViewCell ?? focused?.FindAscendant<TableViewCell>(); // a check box takes the focus in its cell
        Assert.AreEqual(slot, focusedCell?.Slot, "The focus is not on the current cell.");
    }

    private static async Task PressAsync(VirtualKey key, bool ctrl = false, int delay = 1000)
    {
        var injector = InputInjector.TryCreate();
        Assert.IsNotNull(injector);

        var keys = new List<InjectedInputKeyboardInfo> { Key(key), Key(key, up: true) };

        if (ctrl)
        {
            keys.Insert(0, Key(VirtualKey.Control));
            keys.Add(Key(VirtualKey.Control, up: true));
        }

        injector.InjectKeyboardInput(keys);

        await Task.Delay(delay);
    }

    private static InjectedInputKeyboardInfo Key(VirtualKey key, bool up = false)
    {
        return new() { VirtualKey = (ushort)key, KeyOptions = up ? InjectedInputKeyOptions.KeyUp : InjectedInputKeyOptions.None };
    }

    private async Task<KeyLogTableView> CreateTableViewAsync(TableViewCellSlot start, bool mixedKinds = false, int rowCount = RowCount)
    {
        var tableView = new KeyLogTableView
        {
            Width = 400,
            Height = 300,
            AutoGenerateColumns = false,
            ItemsSource = Enumerable.Range(0, rowCount).Select(i => new Item { Name = $"Item {i}" }).ToList()
        };

        for (var i = 0; i < ColumnCount; i++)
        {
            TableViewBoundColumn column = mixedKinds && i >= ColumnCount / 2 ? new TableViewCheckBoxColumn() : new TableViewTextColumn();
            column.Header = $"C{i}";
            column.Width = new GridLength(150);
            column.Binding = new Binding { Path = new PropertyPath(column is TableViewCheckBoxColumn ? nameof(Item.IsDone) : nameof(Item.Name)) };
            tableView.Columns.Add(column);
        }

        _tableView = tableView;
        // The button is where the focus goes when the table loses it.
        _content = new StackPanel { Children = { tableView, new Button { Content = "After" } } };
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(_content);
        await Task.Delay(200);
        tableView.CurrentCellSlot = start;
        await Task.Delay(500);
        AssertFocusedCell(tableView, start);

        return tableView;
    }

    private sealed partial class KeyLogTableView : TableView
    {
        public List<VirtualKey> Keys { get; } = [];

        protected override void OnKeyDown(KeyRoutedEventArgs e)
        {
            Keys.Add(e.Key);
            base.OnKeyDown(e);
        }
    }

    private sealed class Item
    {
        public string Name { get; set; } = string.Empty;
        public bool IsDone { get; set; }
    }
}
#endif
