// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.JavaScript;

namespace HyperPresentation.Rendering.Web;

/// <summary>
/// Loads a JavaScript module that travels inside an assembly as a resource, so a library's page code needs no file an app must serve.
/// </summary>
public static class EmbeddedModules
{
    /// <summary>What a data address of a JavaScript module starts with.</summary>
    private const string Prefix = "data:text/javascript;base64,";

    /// <summary>Writes a module's source as an address the browser imports without a request.</summary>
    /// <param name="source">The module's source as UTF-8.</param>
    /// <returns>The address.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string AddressOf(ReadOnlySpan<byte> source) => string.Concat(Prefix, Convert.ToBase64String(source));

    /// <summary>Reads a resource of an assembly.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <param name="resource">The resource's logical name.</param>
    /// <returns>The resource's bytes.</returns>
    /// <exception cref="InvalidOperationException">The assembly has no such resource.</exception>
    public static byte[] Read(Assembly assembly, string resource)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        using var stream = assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"The assembly {assembly.GetName().Name} has no resource named {resource}.");
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }

    /// <summary>Imports a module from a resource of an assembly, under the name its <see cref="JSImportAttribute"/> methods give.</summary>
    /// <param name="module">The module's name.</param>
    /// <param name="assembly">The assembly that holds the resource.</param>
    /// <param name="resource">The resource's logical name.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>A task that completes when the module's functions can be called.</returns>
    [ExcludeFromCodeCoverage] // Only a browser can import a module; the page tests run it there. What it reads and the address it gives have their own tests.
    public static async Task ImportAsync(string module, Assembly assembly, string resource, CancellationToken cancellationToken)
    {
        using var imported = await JSHost.ImportAsync(module, AddressOf(Read(assembly, resource)), cancellationToken).ConfigureAwait(false);
    }
}
