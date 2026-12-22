// SPDX-License-Identifier: GPL-3.0-or-later
//
// Copyright (C) 2026 Tudor Carean
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Layout;
using NotepadDark10.Core.Shell;

namespace NotepadDark10.App.Controls;

/// <summary>A <see cref="TextArea"/> with its scroll bars, which show and move its <see cref="EditorView"/>.</summary>
public partial class TextAreaHost : Grid
{
    /// <summary>Makes the host; it shows nothing until <see cref="Attach(EditorView, IClipboard)"/>.</summary>
    public TextAreaHost()
    {
        InitializeComponent();
        Text.Updated += (_, _) => ShowRanges();
    }

    /// <summary>The text area.</summary>
    internal TextArea TextArea => Text;

    /// <summary>Shows an editor's text, once for the life of the control.</summary>
    /// <param name="editor">The editor.</param>
    /// <param name="clipboard">The clipboard the text area's keys use.</param>
    public void Attach(Editor editor, IClipboard clipboard) => Text.Attach(editor, clipboard);

    /// <summary>Shows a view of an editor's text, once for the life of the control.</summary>
    /// <param name="view">The view, which the text area lays out in its own font from now on.</param>
    /// <param name="clipboard">The clipboard the text area's keys use.</param>
    public void Attach(EditorView view, IClipboard clipboard) => Text.Attach(view, clipboard);

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new TextAreaHostAutomationPeer(this);

    /// <summary>Sets a bar to a range.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="range">The range.</param>
    /// <param name="step">What an arrow scrolls by, for the bar's own commands.</param>
    private static void Show(ScrollBar bar, ScrollRange range, double step)
    {
        bar.Maximum = range.LargestValue;
        bar.ViewportSize = range.Page;
        bar.SmallChange = step;
        bar.LargeChange = range.Page;
        bar.Value = range.Value;
        bar.IsEnabled = range.IsEnabled;
    }

    /// <summary>Takes the two ranges from the view.</summary>
    private void ShowRanges()
    {
        if (Text.View is { } view)
        {
            Show(VerticalBar, view.Vertical, 1);
            Show(HorizontalBar, view.Horizontal, view.Measurer.AverageCharWidth);
        }
    }

    /// <summary>Scrolls by what was done on the vertical bar. Its value may be a place in the file, so a step is asked of the view.</summary>
    /// <param name="sender">The bar.</param>
    /// <param name="e">What was done.</param>
    private void OnVerticalScroll(object sender, ScrollEventArgs e)
    {
        if (Text.View is not { } view)
        {
            return;
        }

        switch (e.ScrollEventType)
        {
            case ScrollEventType.SmallIncrement: view.ScrollLines(1); break;
            case ScrollEventType.SmallDecrement: view.ScrollLines(-1); break;
            case ScrollEventType.LargeIncrement: view.ScrollPages(1); break;
            case ScrollEventType.LargeDecrement: view.ScrollPages(-1); break;
            default: view.ScrollTo((long)Math.Round(e.NewValue)); break;
        }

        // The view may have gone elsewhere than the bar, or nowhere.
        ShowRanges();
    }

    /// <summary>Scrolls by what was done on the horizontal bar.</summary>
    /// <param name="sender">The bar.</param>
    /// <param name="e">What was done.</param>
    private void OnHorizontalScroll(object sender, ScrollEventArgs e)
    {
        if (Text.View is not { } view)
        {
            return;
        }

        switch (e.ScrollEventType)
        {
            case ScrollEventType.SmallIncrement: view.ScrollColumns(1); break;
            case ScrollEventType.SmallDecrement: view.ScrollColumns(-1); break;
            case ScrollEventType.LargeIncrement: view.ScrollPagesAcross(1); break;
            case ScrollEventType.LargeDecrement: view.ScrollPagesAcross(-1); break;
            default: view.ScrollAcrossTo((long)Math.Round(e.NewValue)); break;
        }

        ShowRanges();
    }

    /// <summary>
    /// What UI Automation sees of the text area with its bars: a document named as Windows names
    /// Notepad's edit control. Narrator's reading of the text is stage 20's (R-061).
    /// </summary>
    /// <param name="owner">The host.</param>
    private sealed class TextAreaHostAutomationPeer(TextAreaHost owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc/>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Document;

        /// <inheritdoc/>
        protected override string GetClassNameCore() => nameof(TextAreaHost);

        /// <inheritdoc/>
        protected override string GetNameCore() => Strings.TextAreaName;
    }
}
