using System;
using System.Collections.Generic;
using Windows.Foundation.Collections;

namespace WinUI.TableView;

/// <summary>
/// Datgel DH-8602 - a sort shows the SAME items in another order. Announced as a reset it takes every realised row out of the
/// tree and puts it back, which held Hub's UI thread for 1.5-2.7 s a click, on 27 rows as on 906.
/// </summary>
partial class CollectionView
{
    private bool _sortingChanged;
    private bool _changedWhileDeferred;

    /// <summary>
    /// Shows this view's new order without a reset, given the items as they were shown. Returns false, having changed nothing,
    /// when it cannot; the view is then reset as before. Null (the default) always resets.
    /// </summary>
    internal Func<IReadOnlyList<object?>, bool>? ReorderInPlace { get; set; }

    /// <summary>The items as shown now, if only the sorting has changed since they were announced; otherwise null.</summary>
    private object?[]? GetItemsShownBeforeSorting() =>
        ReorderInPlace is not null && _sortingChanged && !_changedWhileDeferred && _deferCounter == 0 ? [.. _view] : null;

    /// <summary>Announces a rebuilt view: in place when it holds the items of <paramref name="shown"/>, else as a reset.</summary>
    private void OnViewRebuilt(object?[]? shown)
    {
        if (_deferCounter == 0)
        {
            _sortingChanged = false;
            _changedWhileDeferred = false;
        }

        if (shown is null || !HoldsTheItemsOf(shown) || ReorderInPlace?.Invoke(shown) is not true)
        {
            OnVectorChanged(new VectorChangedEventArgs(CollectionChange.Reset));
        }
    }

    /// <summary>Whether the view holds exactly the items of <paramref name="shown"/>, each once, in any order.</summary>
    private bool HoldsTheItemsOf(object?[] shown)
    {
        if (shown.Length != _view.Count) return false;

        var items = new HashSet<object>(shown.Length, ItemIdentityComparer.Instance!);

        foreach (var item in shown)
        {
            if (item is null || !items.Add(item)) return false;
        }

        foreach (var item in _view)
        {
            if (item is null || !items.Remove(item)) return false;
        }

        return true;
    }
}
