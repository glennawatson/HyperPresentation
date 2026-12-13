// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>A member of an element that a layout can set, bind or wire, described for the layout schema and reference.</summary>
/// <param name="JsonName">The member's name in a layout.</param>
/// <param name="DocumentationIds">The documentation ids its summary may be under: its own, then those of the interfaces declaring it.</param>
/// <param name="Signal">The name of the value it carries when it is a signal, or <see langword="null"/>.</param>
/// <param name="EnumNames">Its enumeration's names in the order of their values, or none.</param>
/// <param name="Shape">The name of the shared schema its values take.</param>
/// <param name="TypeName">Its type's name as C# writes it, without a nullable marker on a value type.</param>
internal sealed record LayoutMember(string JsonName, string[] DocumentationIds, string? Signal, string[] EnumNames, string Shape, string TypeName);
