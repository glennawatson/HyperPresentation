// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Text.Json.Serialization;

namespace HyperPresentation.App.State;

/// <summary>The generated JSON information of the state this library keeps: window placements and recent files.</summary>
[DebuggerDisplay("AppStateJson")]
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(WindowPlacement))]
[JsonSerializable(typeof(string[]))]
public sealed partial class AppStateJson : JsonSerializerContext;
