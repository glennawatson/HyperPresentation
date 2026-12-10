// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>How many cases the fuzz tests of every test project run, and how often they pick the rare choice.</summary>
internal static class FuzzCounts
{
    /// <summary>The number of cases each cheap property runs.</summary>
    internal const int Iterations = 2_000;

    /// <summary>The number of cases each property that decodes, renders or touches files runs.</summary>
    internal const int CostlyIterations = 200;

    /// <summary>The weight of the common, realistic choice in a weighted generator.</summary>
    internal const int Common = 8;

    /// <summary>The weight of the rare, hostile choice in a weighted generator.</summary>
    internal const int Rare = 1;
}
