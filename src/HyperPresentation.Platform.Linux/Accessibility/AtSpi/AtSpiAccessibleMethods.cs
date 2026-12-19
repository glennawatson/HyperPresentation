// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>Answers the methods and properties of <c>org.a11y.atspi.Accessible</c>, which every element has.</summary>
public static class AtSpiAccessibleMethods
{
    /// <summary>The number of the relation from a label to what it names.</summary>
    private const uint LabelFor = 1;

    /// <summary>The number of the relation from an element to the label that names it.</summary>
    private const uint LabelledBy = 2;

    /// <summary>The shape of the answer to a relation set request.</summary>
    private const string RelationSetSignature = "a(ua(so))";

    /// <summary>Gets the methods by name.</summary>
    public static Dictionary<string, AtSpiMethod> Methods { get; } = new(StringComparer.Ordinal)
    {
        ["GetRole"] = static (in AtSpiCall call, ref DBusMessageReader reader) => call.ReplyUInt32(AtSpiRoles.NumberOf(call.Node)),
        ["GetRoleName"] = static (in AtSpiCall call, ref DBusMessageReader reader) => call.ReplyString(AtSpiRoles.RoleNameOf(call.Node)),
        ["GetLocalizedRoleName"] = static (in AtSpiCall call, ref DBusMessageReader reader) => call.ReplyString(AtSpiRoles.RoleNameOf(call.Node)),
        ["GetState"] = static (in AtSpiCall call, ref DBusMessageReader reader) => ReplyState(call),
        ["GetAttributes"] = static (in AtSpiCall call, ref DBusMessageReader reader) => call.ReplyStringMap(AtSpiAttributes.For(call.Node)),
        ["GetApplication"] = static (in AtSpiCall call, ref DBusMessageReader reader) => call.ReplyReference(call.Session.RootId),
        ["GetChildAtIndex"] = static (in AtSpiCall call, ref DBusMessageReader reader) => ReplyChildAt(call, reader.ReadInt32()),
        ["GetChildren"] = static (in AtSpiCall call, ref DBusMessageReader reader) => ReplyChildren(call),
        ["GetIndexInParent"] = static (in AtSpiCall call, ref DBusMessageReader reader) => call.ReplyInt32(IndexInParent(call)),
        ["GetRelationSet"] = static (in AtSpiCall call, ref DBusMessageReader reader) => ReplyRelations(call),
        ["GetInterfaces"] = static (in AtSpiCall call, ref DBusMessageReader reader) => ReplyInterfaces(call),
    };

    /// <summary>Gets the properties by name.</summary>
    public static Dictionary<string, AtSpiProperty> Properties { get; } = new(StringComparer.Ordinal)
    {
        ["Name"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantString(call.Node.Name),
        ["Description"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantString(call.Node.Description),
        ["Parent"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => WriteParent(call, ref writer),
        ["ChildCount"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantInt32(call.Node.Children.Length),
        ["Locale"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantString(string.Empty),
        ["AccessibleId"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantString(IdentifierOf(call.Node)),
        ["HelpText"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantString(call.Node.Hint),
    };

    /// <summary>Lists the interfaces an element offers.</summary>
    /// <param name="node">The element.</param>
    /// <param name="rootId">The number of the application element.</param>
    /// <returns>The interface names.</returns>
    public static List<string> InterfacesOf(AccessibleNode node, int rootId)
    {
        var interfaces = new List<string> { AtSpiNames.AccessibleInterface, AtSpiNames.ComponentInterface };
        if (node.Id == rootId)
        {
            interfaces.Add(AtSpiNames.ApplicationInterface);
        }

        if (node.Actions.Length > 0)
        {
            interfaces.Add(AtSpiNames.ActionInterface);
        }

        if (AtSpiTextMethods.TextOf(node) is not null)
        {
            interfaces.Add(AtSpiNames.TextInterface);
        }

        if (node.Value is { IsRange: true })
        {
            interfaces.Add(AtSpiNames.ValueInterface);
        }

        if (node.Role == AccessibleRole.Document)
        {
            interfaces.Add(AtSpiNames.DocumentInterface);
        }

        return interfaces;
    }

    /// <summary>Writes an element's parent: the registry's desktop for the application, else the element above it.</summary>
    /// <param name="call">The request.</param>
    /// <param name="writer">The reply.</param>
    private static void WriteParent(in AtSpiCall call, ref DBusMessageWriter writer)
    {
        if (call.Node.Id != call.Session.RootId || call.Session.Desktop is not { } desktop)
        {
            AtSpiWire.WriteReferenceVariant(ref writer, call.Session, call.Node.ParentId);
            return;
        }

        writer.WriteSignature("(so)");
        writer.WriteStructureStart();
        writer.WriteString(desktop.BusName);
        writer.WriteObjectPath(desktop.Path);
    }

    /// <summary>Replies with the element's state set.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyState(in AtSpiCall call)
    {
        using var writer = call.Request.CreateReplyWriter("au");
        writer.WriteUInt32Array(AtSpiStateMap.Split(AtSpiStateMap.ToMask(call.Node.States, call.Node.Role)));
        call.Request.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with one child.</summary>
    /// <param name="call">The request.</param>
    /// <param name="index">The child's index.</param>
    private static void ReplyChildAt(in AtSpiCall call, int index)
    {
        if (index < 0 || index >= call.Node.Children.Length)
        {
            call.Request.ReplyError("org.freedesktop.DBus.Error.InvalidArgs", "There is no child at that index.");
            return;
        }

        call.ReplyReference(call.Node.Children[index]);
    }

    /// <summary>Replies with all the children.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyChildren(in AtSpiCall call)
    {
        var writer = call.Request.CreateReplyWriter("a(so)");
        try
        {
            var start = writer.WriteArrayStart(DBusProtocol.StructAlignment);
            foreach (var child in call.Node.Children)
            {
                AtSpiWire.WriteReference(ref writer, call.Session, child);
            }

            writer.WriteArrayEnd(start);
            call.Request.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Finds the element's index among its parent's children.</summary>
    /// <param name="call">The request.</param>
    /// <returns>The index, or -1 for the application.</returns>
    private static int IndexInParent(in AtSpiCall call)
    {
        var parent = call.Session.Tree.Get(call.Node.ParentId);
        if (parent is null)
        {
            return -1;
        }

        for (var index = 0; index < parent.Children.Length; index++)
        {
            if (parent.Children[index] == call.Node.Id)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Gets the name tools find an element by: the one code gives it, else its number.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The name.</returns>
    private static string IdentifierOf(AccessibleNode node) =>
        node.Identifier.Length > 0 ? node.Identifier : node.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Replies with the label that names the element, or the element it names.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyRelations(in AtSpiCall call)
    {
        var writer = call.Request.CreateReplyWriter(RelationSetSignature);
        try
        {
            var start = writer.WriteArrayStart(DBusProtocol.StructAlignment);
            WriteRelation(ref writer, call.Session, LabelFor, call.Node.LabelFor);
            WriteRelation(ref writer, call.Session, LabelledBy, call.Node.LabelledBy);
            writer.WriteArrayEnd(start);
            call.Request.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Writes a relation to one element, when there is one.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="session">The server.</param>
    /// <param name="relation">The relation's number.</param>
    /// <param name="target">The element's number, or a negative number for none.</param>
    private static void WriteRelation(ref DBusMessageWriter writer, AtSpiSession session, uint relation, int target)
    {
        if (target < 0)
        {
            return;
        }

        writer.WriteStructureStart();
        writer.WriteUInt32(relation);
        var targets = writer.WriteArrayStart(DBusProtocol.StructAlignment);
        AtSpiWire.WriteReference(ref writer, session, target);
        writer.WriteArrayEnd(targets);
    }

    /// <summary>Replies with the interface names.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyInterfaces(in AtSpiCall call)
    {
        using var writer = call.Request.CreateReplyWriter("as");
        writer.WriteStringArray(InterfacesOf(call.Node, call.Session.RootId));
        call.Request.Reply(writer.CreateMessage());
    }
}
