// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons.Tests;

/// <summary>
/// Checks that the Windows icon generator, fed layouts of every shape and bakes that are good, failed or not icons at all, reports only the
/// rules of the icon pipeline at places inside the layout, and writes source that compiles whenever it reports nothing.
/// </summary>
public sealed class WindowsIconGeneratorFuzzTests
{
    /// <summary>Fuzzes the generator: any layout members and any bake of the icon give only the rules of the pipeline, and what compiles when no rule is broken.</summary>
    [Test]
    [Category("Fuzz")]
    public void Initialize_AnyLayoutAndBake_ReportsOnlyTheRulesAndWritesWhatCompiles() => OwnGeneratorFuzz.AnyLayoutAndBake();
}
