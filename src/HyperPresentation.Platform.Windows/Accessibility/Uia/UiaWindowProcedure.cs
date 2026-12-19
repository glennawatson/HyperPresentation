// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Core.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Platform.Windows.Accessibility.Uia;

/// <summary>Answers a window's accessibility messages.</summary>
internal static class UiaWindowProcedure
{
    /// <summary>The message a window gets when something asks for its accessible object.</summary>
    private const uint GetObjectMessage = 0x003D;

    /// <summary>The message a window gets as it is destroyed, last of all.</summary>
    private const uint NcDestroyMessage = 0x0082;

    /// <summary>The object identifier UI Automation sends to ask for the root provider (<c>UiaRootObjectId</c>).</summary>
    private const int UiaRootObjectId = -25;

    /// <summary>Gets the logger of the hook a subclass call carries, or one that writes nothing when the hook is gone.</summary>
    /// <param name="referenceData">The hook's handle.</param>
    /// <returns>The logger.</returns>
    /// <remarks>Internal: it trusts a raw native handle value that only the hook's own subclass callback holds.</remarks>
    internal static ILogger LoggerOf(nuint referenceData) =>
        referenceData != 0 && GCHandle.FromIntPtr((nint)referenceData).Target is UiaWindowHook hook ? hook.Elements.Logger : NullLogger.Instance;

    /// <summary>Handles a message this hook cares about.</summary>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <param name="referenceData">The hook's handle.</param>
    /// <returns>The result when the hook answered, or 0 to leave the message to the window's own procedure.</returns>
    /// <remarks>Internal: it trusts a raw native handle value that only the hook's own subclass callback holds.</remarks>
    internal static nint Handle(uint message, nuint wordParameter, nint longParameter, nuint referenceData)
    {
        if (GCHandle.FromIntPtr((nint)referenceData).Target is not UiaWindowHook hook)
        {
            return 0;
        }

        if (message == NcDestroyMessage)
        {
            hook.Forget();
            return 0;
        }

        return message == GetObjectMessage && (int)longParameter == UiaRootObjectId ? hook.Answer(wordParameter, longParameter) : 0;
    }

    /// <summary>The window procedure that sees each message before the window's own.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <param name="referenceData">The hook's handle.</param>
    /// <returns>The result of the message.</returns>
    /// <remarks>Internal so the native layer in <see cref="UiaSubclassCallbacks"/>, which Windows calls with the raw message, can reach it.</remarks>
    internal static nint SubclassProcedure(nint window, uint message, nuint wordParameter, nint longParameter, nuint referenceData)
    {
        try
        {
            var answer = Handle(message, wordParameter, longParameter, referenceData);
            if (answer != 0)
            {
                return answer;
            }
        }
        catch (Exception ex)
        {
            // A failure must not escape into Windows; the window's own procedure answers instead.
            LogMessages.Failed(LoggerOf(referenceData), ex, "Answering UI Automation for a window");
        }

        return NativeMethods.DefSubclassProc(window, message, wordParameter, longParameter);
    }
}
