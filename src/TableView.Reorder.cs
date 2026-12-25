using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;

namespace WinUI.TableView;

partial class TableView
{
    /// <summary>
    /// Occurs when a sort has put the items in another order without a reset (Datgel DH-8602): the rows on screen kept their
    /// place and took their new items, and <see cref="CollectionView"/> raised no <c>VectorChanged</c>.
    /// </summary>
    public event EventHandler? ItemsReordered;

#if !WINDOWS
    /// <summary>
    /// Gives each realised row the item now at its index. Returns false, having changed nothing, when a reset is needed: a
    /// selection or an open editor belongs to an item and must follow it, and a row whose item is of another type (a host's
    /// group header) may need other content.
    /// </summary>
    private bool TryReorderRealizedRows(IReadOnlyList<object?> shown)
    {
        if (IsEditing || SelectedItems.Count > 0 || SelectedCellRanges.Count > 0 || ItemsPanelRoot is not Panel panel)
        {
            return false;
        }

        var changed = new List<(TableViewRow Row, object Item)>();

        foreach (var child in panel.Children)
        {
            if (child is not TableViewRow row || IndexFromContainer(row) is var index && (index < 0 || index >= shown.Count)
                || !ReferenceEquals(row.Content, shown[index]))
            {
                return false;
            }

            var item = _collectionView[index];

            if (ReferenceEquals(item, row.Content)) continue;
            if (item.GetType() != row.Content.GetType()) return false;

            changed.Add((row, item));
        }

        foreach (var (row, item) in changed)
        {
            PrepareContainerForItemOverride(row, item);
        }

        ItemsReordered?.Invoke(this, EventArgs.Empty);
        return true;
    }
#endif
}
