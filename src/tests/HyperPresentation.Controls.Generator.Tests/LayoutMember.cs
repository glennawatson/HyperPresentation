// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>One member a layout writes on an element.</summary>
/// <param name="Name">Its name in a layout.</param>
/// <param name="Property">The property.</param>
/// <param name="Signal">The values a signal carries, or <see langword="null"/> for a property a layout sets.</param>
internal sealed record LayoutMember(string Name, IPropertySymbol Property, ITypeSymbol? Signal);
