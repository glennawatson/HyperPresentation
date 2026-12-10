// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Calls every public static method of the library's helper classes, the painters, colour helpers, tile and tab helpers, with
/// any arguments, drawing into a real CPU frame, and checks each one returns or refuses an argument outside its contract.
/// </summary>
public sealed class StaticHelperFuzzTests
{
    /// <summary>The side of the frame drawn into.</summary>
    private const int FrameSide = 48;

    /// <summary>How deep a value is built from the values of its constructor.</summary>
    private const int MostDepth = 3;

    /// <summary>An argument the frame of each call supplies.</summary>
    private enum FrameArgument
    {
        /// <summary>The frame's pass.</summary>
        Pass = 0,

        /// <summary>The frame's shape cache.</summary>
        Shapes = 1,
    }

    /// <summary>
    /// Gets the parameter types that only an element tree supplies. A method that takes one is a step of an element's own work,
    /// so <see cref="ElementFuzzTests"/> fuzzes it through the elements that call it, with real trees, hosts and input.
    /// </summary>
    private static Type[] ElementSupplied { get; } =
    [
        typeof(IElement),
        typeof(ElementHost),
        typeof(UiWindow),
        typeof(MessageRequest),
        typeof(ITextClipboard),
    ];

    /// <summary>
    /// Gets the methods left to their own tests, each with the reason a generic call cannot reach it. Every reason names the test
    /// that fuzzes the method instead, or why it takes no input to fuzz.
    /// </summary>
    private static Dictionary<string, string> Explained { get; } = new(StringComparer.Ordinal)
    {
        ["CalendarPainter.DrawHeading"] = "Takes a span of day initials, which reflection cannot pass; ElementFuzzTests reaches it through Calendar and DatePicker, which draw their headings with it.",
        ["CancellationExtensions.ThrowWhenCancelled"] = "Generic over a signal; CancellationExtensionsFuzzTests checks it against a model.",
        ["KdeColorScheme.Read"] = "Takes a span, which reflection cannot pass; KdeColorSchemeFuzzTests fuzzes it with any bytes.",
    };

    /// <summary>Gets every public static helper class of the library.</summary>
    private static Type[] HelperTypes { get; } = [.. typeof(IElement).Assembly.GetExportedTypes()
        .Where(static type => type is { IsAbstract: true, IsSealed: true } && !type.Name.StartsWith('<'))
        .OrderBy(static type => type.FullName, StringComparer.Ordinal)];

    /// <summary>Gets every public static method of the helper classes.</summary>
    private static MethodInfo[] HelperMethods { get; } = [.. HelperTypes
        .SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
        .Where(static method => !method.IsSpecialName)
        .OrderBy(static method => $"{method.DeclaringType!.Name}.{method}", StringComparer.Ordinal)];

    /// <summary>Gets the helper methods called here: those that take no element and whose every argument can be generated.</summary>
    private static MethodInfo[] Fuzzed { get; } = [.. HelperMethods.Where(static method => !TakesAnElement(method) && Arguments(method) is not null)];

    /// <summary>Verifies that any helper method called with any arguments, drawing into a frame, returns or refuses the arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnyHelperCall_ReturnsOrRefuses()
    {
        var checkedCases = 0;
        Gen.OneOf(Fuzzed).SelectMany(static method => Arguments(method)!.Select(arguments => (method, arguments))).Sample(
            call =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(FrameSide, FrameSide);
                using var pass = frame.Backend.BeginFrame();
                var arguments = call.arguments.Select(argument => Resolve(argument, frame, pass)).ToArray();
                Refusals.Allow(() => call.method.Invoke(null, arguments));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that every helper method is fuzzed here, through the elements, or by a test its entry names, so none is left out by accident.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryHelperMethod_IsFuzzed()
    {
        var left = HelperMethods
            .Where(static method => !TakesAnElement(method) && !Fuzzed.Contains(method) && !Explained.ContainsKey($"{method.DeclaringType!.Name}.{method.Name}"))
            .Select(static method => $"{method.DeclaringType!.Name}.{method}")
            .ToArray();
        var stale = Explained.Keys.Where(static name => !Array.Exists(HelperMethods, method => $"{method.DeclaringType!.Name}.{method.Name}" == name)).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(left).IsEmpty();
            await Assert.That(stale).IsEmpty();
            await Assert.That(Fuzzed.Length).IsGreaterThan(HelperTypes.Length);
        }
    }

    /// <summary>Tells whether a method takes a value only an element tree supplies.</summary>
    /// <param name="method">The method.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool TakesAnElement(MethodInfo method) => method.GetParameters()
        .Select(static parameter => Plain(parameter.ParameterType))
        .Any(static type => Array.Exists(ElementSupplied, type.IsAssignableTo));

    /// <summary>Gets a generator of a method's arguments.</summary>
    /// <param name="method">The method.</param>
    /// <returns>The generator, or <see langword="null"/> when an argument cannot be generated.</returns>
    private static Gen<object?[]>? Arguments(MethodInfo method)
    {
        if (method.IsGenericMethodDefinition)
        {
            return null;
        }

        var arguments = Gen.Const(Array.Empty<object?>());
        foreach (var parameter in method.GetParameters())
        {
            // An out argument is only written to, so it starts empty.
            var value = parameter.IsOut ? Gen.Const((object?)null) : For(Plain(parameter.ParameterType), MostDepth);
            if (value is null)
            {
                return null;
            }

            arguments = arguments.SelectMany(sofar => value.Select(next => (object?[])[.. sofar, next]));
        }

        return arguments;
    }

    /// <summary>Gets a generator of a type's values: the shared values, a placeholder for what the frame supplies, or a value built from its constructor.</summary>
    /// <param name="type">The type.</param>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The generator, or <see langword="null"/> when the type cannot be generated.</returns>
    private static Gen<object?>? For(Type type, int depth)
    {
        if (type == typeof(IFramePass))
        {
            return Gen.Const((object?)FrameArgument.Pass);
        }

        if (type == typeof(ShapeCache))
        {
            return Gen.Const((object?)FrameArgument.Shapes);
        }

        if (type == typeof(ControlLook))
        {
            return Gen.Select(Palettes(depth), Gen.Bool, static (palette, still) => (object?)new LookArgument(palette, still));
        }

        if (type == typeof(System.Text.Rune))
        {
            return Gen.Int[0, char.MaxValue].Select(static value => (object?)(System.Text.Rune.IsValid(value) ? new System.Text.Rune(value) : System.Text.Rune.ReplacementChar));
        }

        return PropertyValues.For(type) ?? Constructed(type, depth);
    }

    /// <summary>Gets palettes: the shipped ones and any built from their colours.</summary>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The generator.</returns>
    private static Gen<ControlPalette> Palettes(int depth)
    {
        var shipped = Gen.OneOf(SoftPalettes.Light, SoftPalettes.Dark, BreezePalettes.Light, BreezePalettes.Dark);
        return Constructed(typeof(ControlPalette), depth) is { } built
            ? Gen.Frequency((FuzzCounts.Common, shipped), (FuzzCounts.Rare, built.Select(static palette => (ControlPalette)palette!)))
            : shipped;
    }

    /// <summary>Gets values of a type built from its widest public constructor, whose every parameter can be generated.</summary>
    /// <param name="type">The type.</param>
    /// <param name="depth">How many more constructors deep values may be built.</param>
    /// <returns>The generator, or <see langword="null"/> when no constructor can be called.</returns>
    private static Gen<object?>? Constructed(Type type, int depth)
    {
        if (depth == 0 || type.IsInterface || type.IsAbstract || type.IsGenericTypeDefinition || (type.Assembly != typeof(IElement).Assembly && type.Assembly != typeof(Text.TextStyle).Assembly))
        {
            return null;
        }

        var constructor = type.GetConstructors().MaxBy(static candidate => candidate.GetParameters().Length);
        if (constructor is null)
        {
            return null;
        }

        var arguments = Gen.Const(Array.Empty<object?>());
        foreach (var parameter in constructor.GetParameters())
        {
            if (For(Plain(parameter.ParameterType), depth - 1) is not { } value)
            {
                return null;
            }

            arguments = arguments.SelectMany(sofar => value.Select(next => (object?[])[.. sofar, next]));
        }

        return arguments.Select(values => Construct(constructor, values));
    }

    /// <summary>Calls a constructor, giving <see langword="null"/> where it refuses the values.</summary>
    /// <param name="constructor">The constructor.</param>
    /// <param name="values">Its arguments.</param>
    /// <returns>The value, or <see langword="null"/> when the constructor refused them.</returns>
    private static object? Construct(ConstructorInfo constructor, object?[] values)
    {
        object? made = null;
        Refusals.Allow(() => made = constructor.Invoke(values));
        return made;
    }

    /// <summary>Gives the type a by-reference parameter refers to.</summary>
    /// <param name="type">The parameter type.</param>
    /// <returns>The type itself, or the type it refers to.</returns>
    private static Type Plain(Type type) => type.IsByRef ? type.GetElementType()! : type;

    /// <summary>Fills in an argument the frame supplies.</summary>
    /// <param name="argument">The generated argument.</param>
    /// <param name="frame">The frame of this call.</param>
    /// <param name="pass">The frame's pass.</param>
    /// <returns>The argument to pass.</returns>
    private static object? Resolve(object? argument, CpuFrame frame, IFramePass pass) => argument switch
    {
        FrameArgument.Pass => pass,
        FrameArgument.Shapes => frame.Shapes,
        LookArgument look => new ControlLook(look.Palette, ControlMetrics.Default, frame.Shapes, new BlockTextPainter()) { ReduceMotion = look.HoldStill },
        _ => argument,
    };

    /// <summary>A look to build around the frame of the call.</summary>
    /// <param name="Palette">The colours.</param>
    /// <param name="HoldStill">Whether moving pictures hold still.</param>
    private sealed record LookArgument(ControlPalette Palette, bool HoldStill);
}
