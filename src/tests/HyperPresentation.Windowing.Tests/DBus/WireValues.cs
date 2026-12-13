// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Windowing.Tests.DBus;

/// <summary>Generates D-Bus types, and writes a value of a type with a <see cref="WireBuilder"/>.</summary>
internal static class WireValues
{
    /// <summary>The codes of the basic types.</summary>
    private const string BasicCodes = "ybnqiuhxtdsog";

    /// <summary>The codes of the basic types a dictionary key may be.</summary>
    private const string KeyCodes = "yniusod";

    /// <summary>The most items an array holds.</summary>
    private const int MostItems = 3;

    /// <summary>The most members a structure holds.</summary>
    private const int MostMembers = 3;

    /// <summary>The longest string written.</summary>
    private const int LongestString = 12;

    /// <summary>The signature written for a value of type <c>g</c>.</summary>
    private const string SomeSignature = "a{sv}";

    /// <summary>Gets a generator of types nested up to a depth.</summary>
    /// <param name="depth">How deep containers may nest.</param>
    /// <returns>The generator.</returns>
    internal static Gen<WireType> Types(int depth)
    {
        var basic = Gen.Int[0, BasicCodes.Length - 1].Select(static index => new WireType(BasicCodes[index], []));
        if (depth == 0)
        {
            return basic;
        }

        var inner = Types(depth - 1);
        var key = Gen.Int[0, KeyCodes.Length - 1].Select(static index => new WireType(KeyCodes[index], []));
        return Gen.OneOf(
            basic,
            inner.Select(static item => new WireType('a', [item])),
            inner.Array[1, MostMembers].Select(static members => new WireType('(', members)),
            inner.Select(static held => new WireType('v', [held])),
            Gen.Select(key, inner, static (k, v) => new WireType('a', [new WireType('{', [k, v])])));
    }

    /// <summary>Writes a value of a type, with numbers, lengths and text taken from generated numbers.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="type">The type.</param>
    /// <param name="source">Where the value's parts come from.</param>
    internal static void Write(WireBuilder builder, WireType type, WireSource source)
    {
        switch (type.Code)
        {
            case 'y':
            {
                builder.Byte((byte)source.Next());
                break;
            }

            case 'b':
            {
                builder.UInt32((uint)(source.Next() & 1));
                break;
            }

            case 'n' or 'q':
            {
                builder.UInt16((ushort)source.Next());
                break;
            }

            case 'i' or 'u' or 'h':
            {
                builder.UInt32((uint)source.Next());
                break;
            }

            case 'x' or 't' or 'd':
            {
                builder.UInt64(source.Next());
                break;
            }

            default:
            {
                WriteVariable(builder, type, source);
                break;
            }
        }
    }

    /// <summary>Writes a value whose size is written in it.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="type">The type.</param>
    /// <param name="source">Where the value's parts come from.</param>
    private static void WriteVariable(WireBuilder builder, WireType type, WireSource source)
    {
        switch (type.Code)
        {
            case 's' or 'o':
            {
                builder.String(new('x', source.Below(LongestString)));
                break;
            }

            case 'g':
            {
                builder.Signature(SomeSignature);
                break;
            }

            case 'v':
            {
                builder.Signature(type.Members[0].Signature());
                Write(builder, type.Members[0], source);
                break;
            }

            case 'a':
            {
                WriteArray(builder, type.Members[0], source);
                break;
            }

            default:
            {
                builder.Pad(DBusProtocol.StructAlignment);
                foreach (var member in type.Members)
                {
                    Write(builder, member, source);
                }

                break;
            }
        }
    }

    /// <summary>Writes an array of a few items.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="item">The item type.</param>
    /// <param name="source">Where the items come from.</param>
    private static void WriteArray(WireBuilder builder, WireType item, WireSource source)
    {
        var start = builder.ArrayStart(Alignment(item));
        var count = source.Below(MostItems + 1);
        for (var index = 0; index < count; index++)
        {
            Write(builder, item, source);
        }

        builder.ArrayEnd(start);
    }

    /// <summary>Gets the alignment of a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The alignment.</returns>
    private static int Alignment(WireType type) => type.Code switch
    {
        'y' or 'g' or 'v' => sizeof(byte),
        'n' or 'q' => sizeof(short),
        'x' or 't' or 'd' or '(' or '{' => DBusProtocol.StructAlignment,
        _ => sizeof(int),
    };
}
