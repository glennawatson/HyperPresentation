// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;

namespace HyperPresentation.Windowing.Vulkan.Tests;

/// <summary>Says what a process that cannot hash holds, for a failure that shows only on some machines.</summary>
internal static class CryptographyFailureReport
{
    /// <summary>The parts of the names of the libraries that bear on hashing under Vulkan.</summary>
    private static readonly string[] Libraries = ["crypto", "ssl", "vulkan", "VkLayer", "gallium", "LLVM", "OpenSslNative"];

    /// <summary>Describes why hashing fails, and which of the libraries that bear on it are loaded.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The description.</returns>
    internal static async Task<string> DescribeAsync(CancellationToken cancellationToken)
    {
        var hashing = "SHA-256 works now";
        try
        {
            _ = SHA256.HashData([]);
        }
        catch (Exception error) when (error is CryptographicException or InvalidOperationException or TypeInitializationException)
        {
            hashing = error.ToString();
        }

        const string Maps = "/proc/self/maps";
        if (!File.Exists(Maps))
        {
            return hashing;
        }

        var loaded = (await File.ReadAllLinesAsync(Maps, cancellationToken).ConfigureAwait(false))
            .Select(static line => line[(line.LastIndexOf(' ') + 1)..])
            .Where(static path => Array.Exists(Libraries, part => path.Contains(part, StringComparison.Ordinal)))
            .Distinct(StringComparer.Ordinal);
        var settings = Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(static name => name.StartsWith("OPENSSL", StringComparison.Ordinal));
        return $"{hashing}{Environment.NewLine}settings: {string.Join(' ', settings)}{Environment.NewLine}{string.Join(Environment.NewLine, loaded)}";
    }
}
