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
/// Calls every public static method of the library's helper classes, the painters, colour helpers, tile and tab helpers, and every
/// public member of the values that can be built from their constructors, with any arguments, drawing into a real CPU frame, and
/// checks each one returns or refuses an argument outside its contract.
/// </summary>
public sealed class PublicMemberFuzzTests
{
    /// <summary>The side of the frame drawn into.</summary>
    private const int FrameSide = 48;

    /// <summary>How deep a value is built from the values of its constructor.</summary>
    private const int MostDepth = 3;

    /// <summary>Why the image members are left to their own test.</summary>
    private const string ImagePixelsTest =
        "Takes a cancellation token, and some a file path that random text would write files at; "
        + "ImagePixelsFuzzTests fuzzes each with encoded, damaged and random images in a folder of its own.";

    /// <summary>Why the hosting types are left to the element test.</summary>
    private const string HostTest =
        "Hosts elements for a window; ElementFuzzTests attaches every element to a UiWindow, sends it any input through its ElementHost, "
        + "and asks its ElementAccessibility tree what a screen reader would.";

    /// <summary>Why the rendering types are left to the sheet view test.</summary>
    private const string SheetViewTest =
        "Renders sheets on worker threads, made and fed by a sheet view; SheetViewFuzzTests drives a view of real documents through a real renderer "
        + "with any input, and checks no render thread fails.";

    /// <summary>Why the layout members are left to their own test.</summary>
    private const string SheetLayoutTest = "Takes a sheet source; SheetLayoutFuzzTests lays out sheets of any sizes and arrangements through it and checks the result.";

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
        ["ImagePixels.Decode"] = ImagePixelsTest,
        ["ImagePixels.DecodeFrame"] = ImagePixelsTest,
        ["ImagePixels.FromDecoded"] = ImagePixelsTest,
        ["ImagePixels.LoadAsync"] = ImagePixelsTest,
        ["ImagePixels.LoadSvgAsync"] = ImagePixelsTest,
        ["ImagePixels.RenderSvg"] = ImagePixelsTest,
        ["ImagePixels.SaveAsync"] = ImagePixelsTest,
        ["KdeColorScheme.Read"] = "Takes a span, which reflection cannot pass; KdeColorSchemeFuzzTests fuzzes it with any bytes.",
        ["SheetLayout.Arrange"] = SheetLayoutTest,
        ["SheetLayout.Matches"] = SheetLayoutTest,
        ["SheetLayout.Measure"] = SheetLayoutTest,
        ["SheetTone.Apply"] = "Takes a span or a render target, which reflection cannot pass; SheetToneFuzzTests checks every path of it against a plain loop.",
    };

    /// <summary>Gets the public types other tests fuzz, each with the test that does and how.</summary>
    private static Dictionary<Type, string> FuzzedElsewhere { get; } = new()
    {
        [typeof(ElementAccessibility)] = HostTest,
        [typeof(ElementHost)] = HostTest,
        [typeof(UiWindow)] = HostTest,
        [typeof(ShapeCache)] = "ShapeCacheFuzzTests looks up any corners, glyphs and shadows and trims, and every painter call here draws through a real cache.",
        [typeof(Sheets.TileCache)] = "TileCacheFuzzTests runs any adds, lookups, removals and budget changes against the cache's promises.",
        [typeof(Sheets.NeighbourPagePreparer)] = SheetViewTest,
        [typeof(Sheets.RenderRequest)] = SheetViewTest,
        [typeof(Sheets.RenderScheduler)] = SheetViewTest,
        [typeof(Sheets.RenderedTile)] = SheetViewTest,
        [typeof(Sheets.SheetFrame)] = SheetViewTest,
        [typeof(Sheets.SheetRenderer)] = SheetViewTest,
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

    /// <summary>
    /// Gets the public types, other than static classes and elements, that hold no resources and can be built from their
    /// constructors: the records and values the painters and layouts trade in.
    /// </summary>
    private static Type[] ValueTypes { get; } = [.. typeof(IElement).Assembly.GetExportedTypes()
        .Where(static type => !type.IsAbstract && !type.IsEnum && !type.IsInterface && !type.IsGenericTypeDefinition
            && !type.IsSubclassOf(typeof(Delegate)) && !type.IsSubclassOf(typeof(Attribute))
            && !type.IsAssignableTo(typeof(IElement)) && !type.IsAssignableTo(typeof(IDisposable))
            && For(type, MostDepth) is not null)
        .OrderBy(static type => type.FullName, StringComparer.Ordinal)];

    /// <summary>Gets the public members those values declare: their methods and the getters of the properties they work out.</summary>
    private static MethodInfo[] ValueMembers { get; } = [.. ValueTypes
        .SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
        .Where(static method => !method.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute))
            && (!method.IsSpecialName || method.Name.StartsWith("get_", StringComparison.Ordinal))
            && method.Name is not (nameof(Equals) or nameof(GetHashCode) or nameof(ToString)))
        .OrderBy(static method => $"{method.DeclaringType!.Name}.{method}", StringComparer.Ordinal)];

    /// <summary>Gets every member this test is responsible for.</summary>
    private static MethodInfo[] Members { get; } = [.. HelperMethods, .. ValueMembers];

    /// <summary>Gets the members called here: those that take no element and whose every argument, and value, can be generated.</summary>
    private static MethodInfo[] Fuzzed { get; } = [.. Members.Where(static method => !TakesAnElement(method) && Arguments(method) is not null)];

    /// <summary>Verifies that any member called on any value with any arguments, drawing into a frame, returns or refuses the arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnyCall_ReturnsOrRefuses()
    {
        var checkedCases = 0;
        Gen.OneOf(Fuzzed).SelectMany(static method => Gen.Select(Receiver(method), Arguments(method)!, (receiver, arguments) => (method, receiver, arguments))).Sample(
            call =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(FrameSide, FrameSide);
                using var pass = frame.Backend.BeginFrame();
                var receiver = Resolve(call.receiver, frame, pass);
                var arguments = call.arguments.Select(argument => Resolve(argument, frame, pass)).ToArray();

                // A value whose constructor refused its arguments has nothing to call.
                if (call.method.IsStatic || receiver is not null)
                {
                    Refusals.Allow(() => call.method.Invoke(receiver, arguments));
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that every member is fuzzed here, through the elements, or by a test its entry names, so none is left out by accident.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryMember_IsFuzzed()
    {
        var left = Members
            .Where(static method => !TakesAnElement(method) && !Fuzzed.Contains(method) && !Explained.ContainsKey($"{method.DeclaringType!.Name}.{method.Name}"))
            .Select(static method => $"{method.DeclaringType!.Name}.{method}")
            .ToArray();
        var stale = Explained.Keys.Where(static name => !Array.Exists(Members, method => $"{method.DeclaringType!.Name}.{method.Name}" == name)).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(left).IsEmpty();
            await Assert.That(stale).IsEmpty();
            await Assert.That(Fuzzed.Length).IsGreaterThan(HelperTypes.Length + ValueTypes.Length);
        }
    }

    /// <summary>
    /// Verifies that every public type of the library is fuzzed: an element by <see cref="ElementFuzzTests"/>, a static helper or a
    /// value by this test, any other type by the test its entry names, or else has no code of its own to fuzz, as an enum, an
    /// interface, a delegate or an attribute that marks code for the source generators.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryPublicType_IsFuzzedOrHasNoCode()
    {
        var left = typeof(IElement).Assembly.GetExportedTypes()
            .Where(static type => !type.Name.StartsWith('<')
                && !type.IsEnum && !type.IsInterface && !type.IsSubclassOf(typeof(Delegate)) && !type.IsSubclassOf(typeof(Attribute))
                && !type.IsAssignableTo(typeof(IElement))
                && !HelperTypes.Contains(type) && !ValueTypes.Contains(type) && !FuzzedElsewhere.ContainsKey(type))
            .Select(static type => type.FullName)
            .Order(StringComparer.Ordinal)
            .ToArray();

        await Assert.That(left).IsEmpty();
    }

    /// <summary>Gets a generator of the value a member is called on.</summary>
    /// <param name="method">The member.</param>
    /// <returns>The generator, which gives <see langword="null"/> for a static member.</returns>
    private static Gen<object?> Receiver(MethodInfo method) => method.IsStatic ? Gen.Const((object?)null) : For(method.DeclaringType!, MostDepth)!;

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
