// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>The signals a subscription receives; a part left <see langword="null"/> matches every signal.</summary>
/// <param name="Sender">The sender's bus name.</param>
/// <param name="Path">The object path the signal comes from.</param>
/// <param name="Interface">The signal's interface.</param>
/// <param name="Member">The signal's name.</param>
[System.Diagnostics.DebuggerDisplay("DBusMatchRule: {Sender} {Path} {Interface}.{Member}")]
public sealed record DBusMatchRule(string? Sender, string? Path, string? Interface, string? Member)
{
    /// <summary>Writes the rule as the bus's <c>AddMatch</c> takes it, such as <c>type='signal',member='Response'</c>.</summary>
    /// <returns>The rule's text.</returns>
    public string Text()
    {
        var text = new StringBuilder("type='signal'");
        Append(text, "sender", Sender);
        Append(text, "path", Path);
        Append(text, "interface", Interface);
        Append(text, "member", Member);
        return text.ToString();
    }

    /// <summary>
    /// Gets whether a signal fits the rule. The bus has already matched the sender, and gives it as a unique name, so a well-known
    /// sender name is not compared here; the other parts are, because every subscription on the connection receives the signals that
    /// any of them asked for.
    /// </summary>
    /// <param name="signal">The signal.</param>
    /// <returns><see langword="true"/> when it fits.</returns>
    public bool Matches(DBusMessage signal)
    {
        ArgumentNullException.ThrowIfNull(signal);
        var senderFits = Sender is null || !Sender.StartsWith(':') || Sender == signal.Sender;
        return senderFits && Fits(Path, signal.Path) && Fits(Interface, signal.Interface) && Fits(Member, signal.Member);
    }

    /// <summary>Gets whether a part of the rule fits a signal's.</summary>
    /// <param name="wanted">The rule's part, or <see langword="null"/> for any.</param>
    /// <param name="actual">The signal's.</param>
    /// <returns><see langword="true"/> when it fits.</returns>
    private static bool Fits(string? wanted, string? actual) => wanted is null || wanted == actual;

    /// <summary>Adds one part of the rule, unless it is <see langword="null"/>.</summary>
    /// <param name="text">The rule so far.</param>
    /// <param name="key">The part's key.</param>
    /// <param name="value">The part's value, which never holds a quote: bus names, paths and member names cannot.</param>
    private static void Append(StringBuilder text, string key, string? value)
    {
        if (value is null)
        {
            return;
        }

        _ = text.Append(',').Append(key).Append("='").Append(value).Append('\'');
    }
}
