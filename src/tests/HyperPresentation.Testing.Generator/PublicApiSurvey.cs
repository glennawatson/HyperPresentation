// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Diagnostics;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Testing.Generator;

/// <summary>What one read of a library's public API collects as it walks the members.</summary>
/// <param name="Context">What the fuzz class gives.</param>
/// <param name="Rules">What other tests cover.</param>
/// <param name="Calls">The generators of calls written so far.</param>
/// <param name="Unfuzzed">The members left unfuzzed so far.</param>
/// <param name="Names">Every member's name, as <c>Type.Member</c>.</param>
[DebuggerDisplay("PublicApiSurvey: {Calls.Count} calls")]
internal sealed record PublicApiSurvey(FuzzContext Context, PublicApiRules Rules, ArrayBuilder<string> Calls, ArrayBuilder<string> Unfuzzed, HashSet<string> Names);
