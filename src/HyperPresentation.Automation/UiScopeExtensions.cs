// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Automation;

/// <summary>The ways to find elements on a page or below a locator, as a person or a screen reader would name them.</summary>
public static class UiScopeExtensions
{
    /// <summary>The ways to find elements in one place.</summary>
    /// <param name="scope">Where to look.</param>
    extension(IUiScope scope)
    {
        /// <summary>Finds every element of a role.</summary>
        /// <param name="role">The role, such as a button.</param>
        /// <returns>The locator.</returns>
        public UiLocator GetByRole(AccessibleRole role)
        {
            ArgumentNullException.ThrowIfNull(scope);
            return scope.Locate(UiQuery.ByRole(role));
        }

        /// <summary>Finds the elements of a role whose name has some words, in any capitals.</summary>
        /// <param name="role">The role, such as a button.</param>
        /// <param name="name">The words in the name a screen reader speaks.</param>
        /// <returns>The locator.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UiLocator GetByRole(AccessibleRole role, string name) => scope.GetByRole(role, name, false);

        /// <summary>Finds the elements of a role by name.</summary>
        /// <param name="role">The role, such as a button.</param>
        /// <param name="name">The name a screen reader speaks.</param>
        /// <param name="exact">Whether the name must match whole and in the same capitals.</param>
        /// <returns>The locator.</returns>
        public UiLocator GetByRole(AccessibleRole role, string name, bool exact)
        {
            ArgumentNullException.ThrowIfNull(scope);
            return scope.Locate(UiQuery.ByRole(role, name, exact));
        }

        /// <summary>Finds the elements that show some words themselves, in any capitals.</summary>
        /// <param name="text">The words.</param>
        /// <returns>The locator.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UiLocator GetByText(string text) => scope.GetByText(text, false);

        /// <summary>Finds the elements that show some words themselves.</summary>
        /// <param name="text">The words.</param>
        /// <param name="exact">Whether the words must match whole and in the same capitals.</param>
        /// <returns>The locator.</returns>
        public UiLocator GetByText(string text, bool exact)
        {
            ArgumentNullException.ThrowIfNull(scope);
            return scope.Locate(UiQuery.ByText(text, exact));
        }

        /// <summary>Finds the elements named by a label with some words, in any capitals, such as the field after the label.</summary>
        /// <param name="text">The label's words.</param>
        /// <returns>The locator.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UiLocator GetByLabel(string text) => scope.GetByLabel(text, false);

        /// <summary>Finds the elements named by a label, such as the field after the label.</summary>
        /// <param name="text">The label's words.</param>
        /// <param name="exact">Whether the words must match whole and in the same capitals.</param>
        /// <returns>The locator.</returns>
        public UiLocator GetByLabel(string text, bool exact)
        {
            ArgumentNullException.ThrowIfNull(scope);
            return scope.Locate(UiQuery.ByLabel(text, exact));
        }

        /// <summary>Finds the element with an identifier, which is the element's <c>name</c> in a layout.</summary>
        /// <param name="identifier">The identifier.</param>
        /// <returns>The locator.</returns>
        public UiLocator GetById(string identifier)
        {
            ArgumentNullException.ThrowIfNull(scope);
            return scope.Locate(UiQuery.ById(identifier));
        }
    }
}
