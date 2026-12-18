// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// An element that always takes the keyboard, so Tab can focus it and keys reach it. An element declares it here instead of being
/// listed elsewhere, so a new keyboard control can never be left out. Elements that take the keyboard only in some states, such as
/// a canvas that is focusable or a tag that is removable, answer by their own settings.
/// </summary>
public interface IKeyboardElement : IElement;
