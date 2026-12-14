// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks that a number box, which holds a <see langword="double"/>, binds two ways to every number type.</summary>
public sealed class NumberConversionTests
{
    /// <summary>Verifies each number type converts through <c>System.Convert</c>, or passes as it is, and the code compiles.</summary>
    /// <param name="type">The view model property's type.</param>
    /// <param name="written">How the view model is written.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("sbyte", "viewModel.Value = global::System.Convert.ToSByte(value)")]
    [Arguments("byte", "viewModel.Value = global::System.Convert.ToByte(value)")]
    [Arguments("short", "viewModel.Value = global::System.Convert.ToInt16(value)")]
    [Arguments("ushort", "viewModel.Value = global::System.Convert.ToUInt16(value)")]
    [Arguments("int", "viewModel.Value = global::System.Convert.ToInt32(value)")]
    [Arguments("uint", "viewModel.Value = global::System.Convert.ToUInt32(value)")]
    [Arguments("long", "viewModel.Value = global::System.Convert.ToInt64(value)")]
    [Arguments("ulong", "viewModel.Value = global::System.Convert.ToUInt64(value)")]
    [Arguments("float", "viewModel.Value = global::System.Convert.ToSingle(value)")]
    [Arguments("double", "viewModel.Value = value")]
    [Arguments("decimal", "viewModel.Value = global::System.Convert.ToDecimal(value)")]
    public async Task NumberType_BindsBothWays(string type, string written)
    {
        var source = $$"""
            namespace Sample;

            public sealed class Model
            {
                public {{type}} Value { get; set; }
            }
            """;

        var outcome = await GeneratorRun.Run(GeneratorRun.Layout("""{ "type": "NumberBox", "value": { "bind": "Value", "mode": "twoWay" } }"""), source);

        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains(written);
    }
}
