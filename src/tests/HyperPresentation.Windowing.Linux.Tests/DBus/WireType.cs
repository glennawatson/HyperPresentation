// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Windowing.Tests.DBus;

/// <summary>
/// A D-Bus type the tests write a value of: its code and, for a container, its members. An array holds its item type, a structure its
/// members, a dictionary entry its key and value, and a variant the type of the value it holds, which is not part of its signature.
/// </summary>
/// <param name="Code">The type's code, such as <c>i</c>, <c>a</c> or <c>(</c>.</param>
/// <param name="Members">The types inside it; empty for a basic type.</param>
internal sealed record WireType(char Code, WireType[] Members)
{
    /// <summary>Gets the type's signature.</summary>
    /// <returns>The signature.</returns>
    internal string Signature()
    {
        var text = new StringBuilder();
        Append(text);
        return text.ToString();
    }

    /// <summary>Adds the type's signature to some text.</summary>
    /// <param name="text">The text.</param>
    private void Append(StringBuilder text)
    {
        switch (Code)
        {
            case 'a':
            {
                _ = text.Append('a');
                Members[0].Append(text);
                break;
            }

            case '(':
            {
                AppendMembers(text, '(', ')');
                break;
            }

            case '{':
            {
                AppendMembers(text, '{', '}');
                break;
            }

            default:
            {
                _ = text.Append(Code);
                break;
            }
        }
    }

    /// <summary>Adds the members between brackets.</summary>
    /// <param name="text">The text.</param>
    /// <param name="open">The opening bracket.</param>
    /// <param name="close">The closing bracket.</param>
    private void AppendMembers(StringBuilder text, char open, char close)
    {
        _ = text.Append(open);
        foreach (var member in Members)
        {
            member.Append(text);
        }

        _ = text.Append(close);
    }
}
