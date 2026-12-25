// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Benchmarks.Generator;

/// <summary>Reads a benchmark method and its class into a model.</summary>
public static class BenchmarkModels
{
    /// <summary>The attribute that marks a benchmark.</summary>
    public static readonly string Benchmark = "BenchmarkDotNet.Attributes.BenchmarkAttribute";

    /// <summary>The start of a statement that waits for what it calls.</summary>
    public static readonly string Await = "await ";

    /// <summary>The namespace of BenchmarkDotNet's attributes.</summary>
    private const string Attributes = "BenchmarkDotNet.Attributes";

    /// <summary>The namespace of the task types.</summary>
    private const string Tasks = "System.Threading.Tasks";

    /// <summary>The name the written code gives the object of the benchmark's class.</summary>
    private const string Subject = "subject";

    /// <summary>Reads the method the attribute is on.</summary>
    /// <param name="context">The method and its attribute.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The model, or <see langword="null"/> for a class no object can be made of.</returns>
    public static BenchmarkModel? Model(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.TargetSymbol is not IMethodSymbol { ContainingType: { IsStatic: false, IsAbstract: false, IsGenericType: false } type } method)
        {
            return null;
        }

        var parameters = new List<ParameterModel>();
        var setUps = new List<string>();
        var cleanUps = new List<string>();
        var typeName = Full(type);
        foreach (var member in type.GetMembers())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (member is IMethodSymbol other)
            {
                AddMarked(other, typeName, method.Name, "GlobalSetupAttribute", setUps);
                AddMarked(other, typeName, method.Name, "GlobalCleanupAttribute", cleanUps);
                continue;
            }

            if (ParameterOf(member, type) is { } parameter)
            {
                parameters.Add(parameter);
            }
        }

        if (Disposes(type))
        {
            cleanUps.Add($"((global::System.IDisposable){Subject}).Dispose();");
        }

        return new(
            typeName,
            $"{type.Name}.{method.Name}",
            HolderOf(type, method),
            CallOf(method, typeName),
            RefusalOf(method),
            new([.. parameters]),
            new([.. setUps]),
            new([.. cleanUps]));
    }

    /// <summary>Says why written code cannot call a method.</summary>
    /// <param name="method">The method.</param>
    /// <returns>The reason, or nothing when it can.</returns>
    public static string RefusalOf(IMethodSymbol method)
    {
        if (!method.Parameters.IsEmpty)
        {
            return "The method takes arguments, which this page does not supply.";
        }

        if (method.IsGenericMethod)
        {
            return "The method is generic, so there is no one method to call.";
        }

        return method.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal
            ? string.Empty
            : "The method is not public, so nothing outside its class can call it.";
    }

    /// <summary>Tells whether a type is a task, which a call waits for.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for a task or a value task, with or without a result.</returns>
    public static bool Awaits(ITypeSymbol type) =>
        type.Name is "Task" or "ValueTask" && type.ContainingNamespace.ToDisplayString() == Tasks;

    /// <summary>Makes the statement that calls a method once.</summary>
    /// <param name="method">The method.</param>
    /// <param name="typeName">The method's class, fully named.</param>
    /// <returns>The statement.</returns>
    private static string CallOf(IMethodSymbol method, string typeName)
    {
        var call = $"{(method.IsStatic ? typeName : Subject)}.{method.Name}();";
        if (method.ReturnsVoid)
        {
            return call;
        }

        // A value is thrown away, as a caller that never looks at it would.
        return Awaits(method.ReturnType) ? $"{Await}{call}" : $"_ = {call}";
    }

    /// <summary>Adds the call of a setup or a cleanup that applies to a benchmark.</summary>
    /// <param name="method">A method of the benchmark's class.</param>
    /// <param name="typeName">The class, fully named.</param>
    /// <param name="benchmark">The benchmark's method name.</param>
    /// <param name="mark">The attribute that marks a setup or a cleanup.</param>
    /// <param name="calls">The calls, which is added to.</param>
    private static void AddMarked(IMethodSymbol method, string typeName, string benchmark, string mark, List<string> calls)
    {
        if (Marked(method, mark) is not { } attribute)
        {
            return;
        }

        // One with targets runs for those benchmarks alone, and one with none runs for all.
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument is { Key: "Target", Value.Value: string targets } && Array.IndexOf(targets.Split(','), benchmark) < 0)
            {
                return;
            }
        }

        var call = $"{(method.IsStatic ? typeName : Subject)}.{method.Name}();";
        calls.Add(Awaits(method.ReturnType) ? $"{Await}{call}" : call);
    }

    /// <summary>Reads a member that takes each of a set of values.</summary>
    /// <param name="member">A member of the benchmark's class.</param>
    /// <param name="type">The class.</param>
    /// <returns>The parameter, or <see langword="null"/> for a member that takes none.</returns>
    private static ParameterModel? ParameterOf(ISymbol member, INamedTypeSymbol type)
    {
        var memberType = member switch
        {
            IPropertySymbol property => property.Type,
            IFieldSymbol field => field.Type,
            _ => null,
        };
        if (memberType is null)
        {
            return null;
        }

        var memberTypeName = Full(memberType);
        if (Marked(member, "ParamsAttribute") is { ConstructorArguments: { Length: 1 } listed } && listed[0].Kind == TypedConstantKind.Array)
        {
            var values = new StringBuilder("new ").Append(memberTypeName).Append("[] { ");
            foreach (var value in listed[0].Values)
            {
                _ = values.Append(Literal(value)).Append(", ");
            }

            return new(member.Name, memberTypeName, values.Append('}').ToString());
        }

        return Marked(member, "ParamsSourceAttribute") is { ConstructorArguments: { Length: > 0 } named }
            ? new(member.Name, memberTypeName, SourceOf(named[0].Value as INamedTypeSymbol ?? type, named[named.Length - 1].Value as string ?? string.Empty))
            : null;
    }

    /// <summary>Makes the expression that reads a named source of values.</summary>
    /// <param name="holder">The class the source is on.</param>
    /// <param name="name">The source's name.</param>
    /// <returns>The expression.</returns>
    private static string SourceOf(INamedTypeSymbol holder, string name)
    {
        var holderName = Full(holder);
        var sources = holder.GetMembers(name);
        if (sources.IsEmpty)
        {
            return $"{holderName}.{name}";
        }

        // BenchmarkDotNet makes an object of the class to read a source that is not static, and so does this.
        return $"{(sources[0].IsStatic ? holderName : $"new {holderName}()")}.{name}{(sources[0] is IMethodSymbol ? "()" : string.Empty)}";
    }

    /// <summary>Writes a constant of an attribute as an expression.</summary>
    /// <param name="value">The constant.</param>
    /// <returns>The expression.</returns>
    private static string Literal(TypedConstant value) =>
        value is { Kind: TypedConstantKind.Enum, Type: { } type }
            ? $"({Full(type)})({Convert.ToString(value.Value, CultureInfo.InvariantCulture)})"
            : value.ToCSharpString();

    /// <summary>Finds an attribute of BenchmarkDotNet on a member.</summary>
    /// <param name="member">The member.</param>
    /// <param name="mark">The attribute's name.</param>
    /// <returns>The attribute, or <see langword="null"/> when the member has none.</returns>
    private static AttributeData? Marked(ISymbol member, string mark)
    {
        foreach (var attribute in member.GetAttributes())
        {
            if (attribute.AttributeClass is { } found && found.Name == mark && found.ContainingNamespace.ToDisplayString() == Attributes)
            {
                return attribute;
            }
        }

        return null;
    }

    /// <summary>Tells whether a class is let go of with a call.</summary>
    /// <param name="type">The class.</param>
    /// <returns><see langword="true"/> when it is disposable.</returns>
    private static bool Disposes(INamedTypeSymbol type)
    {
        foreach (var contract in type.AllInterfaces)
        {
            if (contract.SpecialType == SpecialType.System_IDisposable)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Names the class written for a benchmark, from its class and method, so no two benchmarks share one.</summary>
    /// <param name="type">The benchmark's class.</param>
    /// <param name="method">The benchmark's method.</param>
    /// <returns>The name.</returns>
    private static string HolderOf(INamedTypeSymbol type, IMethodSymbol method)
    {
        var name = new StringBuilder(type.ToDisplayString()).Append("__").Append(method.Name);
        for (var index = 0; index < name.Length; index++)
        {
            if (!char.IsLetterOrDigit(name[index]))
            {
                name[index] = '_';
            }
        }

        return name.ToString();
    }

    /// <summary>Names a type in full, so the written code needs no using directive.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The name.</returns>
    private static string Full(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
}
