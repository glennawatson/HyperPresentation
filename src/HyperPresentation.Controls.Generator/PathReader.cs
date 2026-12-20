// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Resolves a binding path such as <c>SelectedTab.Title</c> against the view model and writes the observable that follows it. Each
/// step is followed in the way its member allows: an <c>IObservable&lt;T&gt;</c> member is subscribed, a property of an object that
/// implements <c>INotifyPropertyChanged</c> is followed through its change reports, and any other member is read when the step
/// before it gives a new object.
/// </summary>
internal static class PathReader
{
    /// <summary>The helper that follows a property's change reports.</summary>
    private const string Observe = "global::HyperPresentation.Controls.Binding.PropertyChanges.Observe";

    /// <summary>The helper that follows a property of whichever object the path so far gives.</summary>
    private const string FollowNext = "global::HyperPresentation.Controls.Binding.PropertyChanges.Then";

    /// <summary>The helper that follows one more step of a path.</summary>
    private const string Then = "global::HyperPresentation.Controls.Binding.BindingPaths.Then";

    /// <summary>The helper that gives one value.</summary>
    private const string Return = "new global::ReactiveUI.Primitives.Advanced.ImmediateReturnSignal";

    /// <summary>Resolves a path, reporting the first step that is not a member.</summary>
    /// <param name="context">The reading, with a view model.</param>
    /// <param name="path">The path.</param>
    /// <param name="span">The path's place in the file.</param>
    /// <returns>The plan, or <see langword="null"/> when a step is not found.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static PathPlan? Resolve(LayoutContext context, string path, TextSpan span) => Resolve(context, path, span, true);

    /// <summary>Resolves a path, reporting the first step that is not a member.</summary>
    /// <param name="context">The reading, with a view model.</param>
    /// <param name="path">The path.</param>
    /// <param name="span">The path's place in the file.</param>
    /// <param name="followLast">
    /// Whether a last step that is an <c>IObservable&lt;T&gt;</c> gives its values; otherwise it gives the member itself, as a
    /// command path needs for a ReactiveUI command, which is both a command and an observable of its results.
    /// </param>
    /// <returns>The plan, or <see langword="null"/> when a step is not found.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static PathPlan? Resolve(LayoutContext context, string path, TextSpan span, bool followLast) =>
        Resolve(context, path, span, followLast, null);

    /// <summary>
    /// Resolves a path whose value goes to something of a known type: a last step that is already of the type gives itself, such as
    /// a command that is also observable bound to a command property, and any other observable gives its values.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="path">The path.</param>
    /// <param name="span">Where it is written.</param>
    /// <param name="wanted">The type that takes the value, or <see langword="null"/> when the values are converted first.</param>
    /// <returns>The plan, or <see langword="null"/> after a problem.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static PathPlan? Resolve(LayoutContext context, string path, TextSpan span, ITypeSymbol? wanted) =>
        Resolve(context, path, span, true, wanted);

    /// <summary>Resolves a path, following observables as far as the caller and the wanted type ask.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="path">The path.</param>
    /// <param name="span">Where it is written.</param>
    /// <param name="followLast">Whether the last step, when observable, gives its values.</param>
    /// <param name="wanted">The type that takes the value, or <see langword="null"/>.</param>
    /// <returns>The plan, or <see langword="null"/> after a problem.</returns>
    private static PathPlan? Resolve(LayoutContext context, string path, TextSpan span, bool followLast, ITypeSymbol? wanted)
    {
        var steps = path.Split('.');
        ITypeSymbol owner = context.Model;
        if (Find(context, owner, steps[0], true) is not { } last)
        {
            return Missing(context, owner, steps[0], span);
        }

        var owners = string.Empty;
        var follows = steps.Length > 1 || Follows(context, last, followLast, wanted);
        var observable = Step(context, owner, last, Source(last, 0), follows, out var value);
        for (var i = 1; i < steps.Length; i++)
        {
            owner = value;
            if (Find(context, owner, steps[i], false) is not { } member)
            {
                return Missing(context, owner, steps[i], span);
            }

            owners = observable;
            follows = i < steps.Length - 1 || Follows(context, member, followLast, wanted);
            observable = Next(context, owner, member, follows, observable, Source(member, i), out value);
            last = member;
        }

        var readOnce = steps.Length == 1 && ReadsOnce(context, last, follows);
        return new(observable, value, last, owners, Names.Type(owner), readOnce);
    }

    /// <summary>Reports a step that is no member of its owner.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="owner">The step's owner type.</param>
    /// <param name="name">The step.</param>
    /// <param name="span">The path's place in the file.</param>
    /// <returns>No plan.</returns>
    private static PathPlan? Missing(LayoutContext context, ITypeSymbol owner, string name, TextSpan span)
    {
        context.Report(Diagnostics.MemberNotFound, span, name, owner.ToDisplayString());
        return null;
    }

    /// <summary>Finds a step's member: an instance member of its owner, or for the first step a static member of the view model.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="owner">The step's owner type.</param>
    /// <param name="name">The step.</param>
    /// <param name="first">Whether it is the path's first step.</param>
    /// <returns>The member, or <see langword="null"/>.</returns>
    private static ISymbol? Find(LayoutContext context, ITypeSymbol owner, string name, bool first) =>
        ViewModelMembers.ValueOf(context, owner, name) ?? (first ? ViewModelMembers.StaticValue(context, name) : null);

    /// <summary>Gets whether a last step that is observable gives its values.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="member">The step's member.</param>
    /// <param name="followLast">Whether the caller takes values.</param>
    /// <param name="wanted">The type that takes the value, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> unless the member itself is what is wanted.</returns>
    private static bool Follows(LayoutContext context, ISymbol member, bool followLast, ITypeSymbol? wanted) =>
        followLast
        && (wanted is null || wanted.SpecialType == SpecialType.System_Object || !context.Symbols.Converts(ViewModelMembers.TypeOf(member), wanted));

    /// <summary>Writes the C# that names a step's owner: the view model, the previous step's value, or a static member's declaring type.</summary>
    /// <param name="member">The step's member.</param>
    /// <param name="index">The step's place in the path.</param>
    /// <returns>The C#.</returns>
    private static string Source(ISymbol member, int index)
    {
        if (member.IsStatic)
        {
            return Names.Type(member.ContainingType);
        }

        return index == 0 ? "viewModel" : "o";
    }

    /// <summary>Gets whether a one-step path gives one value only: a static member, or a member of a view model that reports no changes and is no observable followed.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="last">The step's member.</param>
    /// <param name="followLast">Whether an observable member gives its values.</param>
    /// <returns><see langword="true"/> when it reads once.</returns>
    private static bool ReadsOnce(LayoutContext context, ISymbol last, bool followLast)
    {
        if (last.IsStatic)
        {
            return true;
        }

        return (!followLast || context.Symbols.ObservedBy(ViewModelMembers.TypeOf(last)) is null) && !context.Symbols.Notifies(context.Model);
    }

    /// <summary>Writes the observable of one more step of a path.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="owner">The type of the objects the path so far gives.</param>
    /// <param name="member">The step's member.</param>
    /// <param name="follow">Whether a member that is an <c>IObservable&lt;T&gt;</c> gives its values rather than itself.</param>
    /// <param name="owners">C# for the path so far.</param>
    /// <param name="source">The C# that names one object.</param>
    /// <param name="value">The type of the step's values.</param>
    /// <returns>C# for an observable of the step's values.</returns>
    private static string Next(LayoutContext context, ITypeSymbol owner, ISymbol member, bool follow, string owners, string source, out ITypeSymbol value)
    {
        value = ViewModelMembers.TypeOf(member);
        if (!FollowsChanges(context, owner, member, follow))
        {
            var step = Step(context, owner, member, source, follow, out value);
            return $"{Then}<{Names.Type(owner)}, {Names.Annotated(value)}>({owners}, static o => {step}, default({Names.Type(value)})!)";
        }

        var read = ViewModelMembers.Access(member, "s");
        return $"{FollowNext}<{Names.Type(owner)}, {Names.Annotated(value)}>({owners}, {Names.Literal(member.Name)}, static s => {read}, default({Names.Type(value)})!)";
    }

    /// <summary>Gets whether a step is a property followed through the change reports of the object that has it. A static member has no such object.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="owner">The object's type.</param>
    /// <param name="member">The step's member.</param>
    /// <param name="follow">Whether a member that is an <c>IObservable&lt;T&gt;</c> gives its values rather than itself.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool FollowsChanges(LayoutContext context, ITypeSymbol owner, ISymbol member, bool follow) =>
        !member.IsStatic && context.Symbols.Notifies(owner) && !(follow && context.Symbols.ObservedBy(ViewModelMembers.TypeOf(member)) is not null);

    /// <summary>Writes the observable of one step from an object.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="owner">The object's type.</param>
    /// <param name="member">The step's member.</param>
    /// <param name="source">The C# that names the object.</param>
    /// <param name="follow">Whether a member that is an <c>IObservable&lt;T&gt;</c> gives its values rather than itself.</param>
    /// <param name="value">The type of the step's values.</param>
    /// <returns>C# for an observable of the step's values.</returns>
    private static string Step(LayoutContext context, ITypeSymbol owner, ISymbol member, string source, bool follow, out ITypeSymbol value)
    {
        var type = ViewModelMembers.TypeOf(member);
        if (follow && context.Symbols.ObservedBy(type) is { } observed)
        {
            value = observed;
            return ViewModelMembers.Access(member, source);
        }

        value = type;

        return FollowsChanges(context, owner, member, follow)
            ? $"{Observe}<{Names.Type(owner)}, {Names.Annotated(type)}>({source}, {Names.Literal(member.Name)}, static s => {ViewModelMembers.Access(member, "s")})"
            : $"{Return}<{Names.Annotated(type)}>({ViewModelMembers.Access(member, source)})";
    }
}
