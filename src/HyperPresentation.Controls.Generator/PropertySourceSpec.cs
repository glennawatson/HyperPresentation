// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>The properties of one type of object a property grid shows, as C#; text compares by value, which keeps the build's cache right.</summary>
/// <param name="Type">The object's type.</param>
/// <param name="Items">The items of its properties.</param>
[DebuggerDisplay("PropertySourceSpec: {Type}")]
internal readonly record struct PropertySourceSpec(string Type, string Items);
