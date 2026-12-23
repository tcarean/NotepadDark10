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

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace NotepadDark10.App.Interop.FileDialogs;

/// <summary>
/// Windows' <c>IFileDialogCustomize</c>: the controls a program adds to a file dialog, each known by
/// a number of the program's. Every method up to the last one called is declared, in Windows' order,
/// since each stands at its place in the table.
/// </summary>
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("E6FDD21A-163F-4975-9C8C-A69F1BA37034")]
internal partial interface IFileDialogCustomize
{
    /// <summary>Not called.</summary>
    /// <param name="control">The menu to put on the button that ends the dialog.</param>
    void EnableOpenDropDown(uint control);

    /// <summary>Not called.</summary>
    /// <param name="control">The menu.</param>
    /// <param name="label">Its text.</param>
    void AddMenu(uint control, string label);

    /// <summary>Not called.</summary>
    /// <param name="control">The button.</param>
    /// <param name="label">Its text.</param>
    void AddPushButton(uint control, string label);

    /// <summary>Adds a drop-down list, empty.</summary>
    /// <param name="control">The list.</param>
    void AddComboBox(uint control);

    /// <summary>Not called.</summary>
    /// <param name="control">The group of option buttons.</param>
    void AddRadioButtonList(uint control);

    /// <summary>Not called.</summary>
    /// <param name="control">The check box.</param>
    /// <param name="label">Its text.</param>
    /// <param name="isChecked">Not 0 when it starts checked.</param>
    void AddCheckButton(uint control, string label, int isChecked);

    /// <summary>Not called.</summary>
    /// <param name="control">The text box.</param>
    /// <param name="text">What it starts with.</param>
    void AddEditBox(uint control, string text);

    /// <summary>Not called.</summary>
    /// <param name="control">The line.</param>
    void AddSeparator(uint control);

    /// <summary>Not called.</summary>
    /// <param name="control">The text.</param>
    /// <param name="text">What it says.</param>
    void AddText(uint control, string text);

    /// <summary>Not called.</summary>
    /// <param name="control">The control.</param>
    /// <param name="label">Its new text.</param>
    void SetControlLabel(uint control, string label);

    /// <summary>Not called.</summary>
    /// <param name="control">The control.</param>
    /// <returns>Whether it shows and is enabled.</returns>
    int GetControlState(uint control);

    /// <summary>Not called.</summary>
    /// <param name="control">The control.</param>
    /// <param name="state">Whether it is to show and to be enabled.</param>
    void SetControlState(uint control, int state);

    /// <summary>Not called.</summary>
    /// <param name="control">The text box.</param>
    /// <returns>Its text.</returns>
    string GetEditBoxText(uint control);

    /// <summary>Not called.</summary>
    /// <param name="control">The text box.</param>
    /// <param name="text">Its new text.</param>
    void SetEditBoxText(uint control, string text);

    /// <summary>Not called.</summary>
    /// <param name="control">The check box.</param>
    /// <returns>Not 0 when it is checked.</returns>
    int GetCheckButtonState(uint control);

    /// <summary>Not called.</summary>
    /// <param name="control">The check box.</param>
    /// <param name="isChecked">Not 0 to check it.</param>
    void SetCheckButtonState(uint control, int isChecked);

    /// <summary>Adds an item at the end of a list.</summary>
    /// <param name="control">The list.</param>
    /// <param name="item">The item's number, which <see cref="GetSelectedControlItem"/> gives.</param>
    /// <param name="label">Its text.</param>
    void AddControlItem(uint control, uint item, string label);

    /// <summary>Not called.</summary>
    /// <param name="control">The list.</param>
    /// <param name="item">The item to take out.</param>
    void RemoveControlItem(uint control, uint item);

    /// <summary>Not called.</summary>
    /// <param name="control">The list to empty.</param>
    void RemoveAllControlItems(uint control);

    /// <summary>Not called.</summary>
    /// <param name="control">The list.</param>
    /// <param name="item">The item.</param>
    /// <returns>Whether it shows and is enabled.</returns>
    int GetControlItemState(uint control, uint item);

    /// <summary>Not called.</summary>
    /// <param name="control">The list.</param>
    /// <param name="item">The item.</param>
    /// <param name="state">Whether it is to show and to be enabled.</param>
    void SetControlItemState(uint control, uint item, int state);

    /// <summary>The item selected in a list, also once the dialog has closed.</summary>
    /// <param name="control">The list.</param>
    /// <returns>The item's number.</returns>
    uint GetSelectedControlItem(uint control);

    /// <summary>Selects an item of a list.</summary>
    /// <param name="control">The list.</param>
    /// <param name="item">The item's number.</param>
    void SetSelectedControlItem(uint control, uint item);

    /// <summary>Starts a group: the controls added until <see cref="EndVisualGroup"/> stand right of its label.</summary>
    /// <param name="control">The group.</param>
    /// <param name="label">The label, <c>&amp;</c> before its access key.</param>
    void StartVisualGroup(uint control, string label);

    /// <summary>Ends the group.</summary>
    void EndVisualGroup();
}
