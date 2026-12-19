// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.App.Lifecycle;

/// <summary>Tells links and files apart in what started the app.</summary>
internal static class ActivationArguments
{
    /// <summary>Tells whether an argument is a link of a claimed scheme.</summary>
    /// <param name="argument">The argument.</param>
    /// <param name="schemes">The schemes.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsLink(string argument, IReadOnlyList<string> schemes)
    {
        for (var i = 0; i < schemes.Count; i++)
        {
            var scheme = schemes[i];
            if (argument.Length > scheme.Length && argument[scheme.Length] == ':' && argument.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the file an argument names.</summary>
    /// <param name="argument">The argument.</param>
    /// <param name="workingDirectory">The folder relative paths are from.</param>
    /// <returns>The full path, or <see langword="null"/> when it names no file.</returns>
    internal static string? FileOf(string argument, string workingDirectory)
    {
        if (argument.Length == 0 || argument[0] == '-')
        {
            return null;
        }

        if (argument.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            return Uri.TryCreate(argument, UriKind.Absolute, out var uri) ? uri.LocalPath : null;
        }

        return argument.Contains('\0', StringComparison.Ordinal) ? null : Path.GetFullPath(argument, workingDirectory);
    }
}
