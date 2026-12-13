// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads an interaction's <c>files</c> as it streams: the file chooser's <c>title</c>, <c>multiple</c>, <c>folders</c> and <c>save</c>,
/// and its <c>filters</c>, an array of <c>{ "name", "patterns" }</c> written straight into C# as each is read.
/// </summary>
internal static class FileChooserReader
{
    /// <summary>The member that holds the chooser's kinds of file.</summary>
    private const string FiltersKey = "filters";

    /// <summary>The member that holds the chooser's title.</summary>
    private const string TitleKey = "title";

    /// <summary>The member that lets several files be chosen.</summary>
    private const string MultipleKey = "multiple";

    /// <summary>The member that chooses folders.</summary>
    private const string FoldersKey = "folders";

    /// <summary>The member that makes the chooser save.</summary>
    private const string SaveKey = "save";

    /// <summary>The member of a kind of file that names it.</summary>
    private const string NameKey = "name";

    /// <summary>The member of a kind of file that lists its patterns.</summary>
    private const string PatternsKey = "patterns";

    /// <summary>The type of a kind of file.</summary>
    private const string FileFilter = "global::HyperPresentation.Windowing.Windows.FileFilter";

    /// <summary>The settings the chooser takes.</summary>
    private static readonly string[] Keys = [FiltersKey, TitleKey, MultipleKey, FoldersKey, SaveKey];

    /// <summary>Reads the chooser's settings.</summary>
    /// <param name="json">The stream, on the settings' first token; left on their last.</param>
    /// <returns>The settings.</returns>
    internal static FileChooserOptions Read(LayoutStream json)
    {
        var options = new FileChooserOptions(json.Span, json.Token == JsonTokenType.StartObject, string.Empty, false, false, false, string.Empty);
        if (!options.IsObject)
        {
            json.Skip();
            return options;
        }

        while (json.NextMember())
        {
            options = Apply(json, options);
        }

        return options;
    }

    /// <summary>Reads one setting as it streams; any other member is passed over.</summary>
    /// <param name="json">The stream, on the member's name; left on its value's last token.</param>
    /// <param name="options">The settings so far.</param>
    /// <returns>The settings with the member read.</returns>
    private static FileChooserOptions Apply(LayoutStream json, FileChooserOptions options)
    {
        var key = json.Key(Keys);
        _ = json.Read();
        if (key == FiltersKey)
        {
            return options with { Filters = Filters(json) };
        }

        var value = json.Value();
        var set = value.Kind == JsonTokenType.True;
        return key switch
        {
            TitleKey => options with { Title = value.IsString ? value.Text : string.Empty },
            MultipleKey => options with { Multiple = set },
            FoldersKey => options with { Folders = set },
            SaveKey => options with { Save = set },
            _ => options,
        };
    }

    /// <summary>Writes the initializer of a request's kinds of file as they stream.</summary>
    /// <param name="json">The stream, on the filters' first token; left on their last.</param>
    /// <returns>C# for the initializer, or empty for none.</returns>
    private static string Filters(LayoutStream json)
    {
        if (json.Token != JsonTokenType.StartArray)
        {
            json.Skip();
            return string.Empty;
        }

        using var code = new PooledStringBuilder();
        _ = code.Append(" { Filters = new ").Append(FileFilter).Append("[] { ");
        var any = false;
        using var patterns = new PooledStringBuilder();
        while (json.NextItem())
        {
            any = true;
            Filter(json, code, patterns);
        }

        return any ? code.Append("} }").ToString() : string.Empty;
    }

    /// <summary>Writes one kind of file as it streams; its patterns are held until its name is known, which may come after them.</summary>
    /// <param name="json">The stream, on the kind's first token; left on its last.</param>
    /// <param name="code">Takes the C# for the kind, followed by a comma.</param>
    /// <param name="patterns">A builder for the patterns, emptied for each kind.</param>
    private static void Filter(LayoutStream json, PooledStringBuilder code, PooledStringBuilder patterns)
    {
        var name = string.Empty;
        patterns.Clear();
        if (json.Token != JsonTokenType.StartObject)
        {
            json.Skip();
        }
        else
        {
            while (json.NextMember())
            {
                var isName = json.Is(NameKey);
                var isPatterns = !isName && json.Is(PatternsKey);
                _ = json.Read();
                if (isPatterns && json.Token == JsonTokenType.StartArray)
                {
                    Patterns(json, patterns);
                    continue;
                }

                var value = json.Value();
                name = isName && value.IsString ? value.Text : name;
            }
        }

        _ = code.Append("new ").Append(FileFilter).Append('(').Append(Names.Literal(name)).Append(", new string[] { ").Append(patterns.ToString()).Append("}), ");
    }

    /// <summary>Writes a kind of file's patterns as they stream.</summary>
    /// <param name="json">The stream, on the array's start; left on its end.</param>
    /// <param name="patterns">Takes each pattern, followed by a comma.</param>
    private static void Patterns(LayoutStream json, PooledStringBuilder patterns)
    {
        while (json.NextItem())
        {
            _ = patterns.Append(Names.Literal(json.Value().Text)).Append(", ");
        }
    }
}
