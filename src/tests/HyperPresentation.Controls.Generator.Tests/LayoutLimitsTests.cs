// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json.Nodes;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks what each validation and display attribute puts into the schema and the element reference.</summary>
public sealed class LayoutLimitsTests
{
    /// <summary>A class with a property for each attribute.</summary>
    private const string Marked = """
        using System;
        using System.Collections.Generic;
        using System.ComponentModel.DataAnnotations;

        namespace Sample;

        public enum Side { Left, Right }

        public sealed class Marked
        {
            [Required] public string Required { get; set; } = "";
            [Required(AllowEmptyStrings = true)] public string Empty { get; set; } = "";
            [Range(1, 9)] public int Range { get; set; }
            [Range(0.0, double.PositiveInfinity)] public double Open { get; set; }
            [Range(0.0, 1.0, MinimumIsExclusive = true, MaximumIsExclusive = true)] public double Between { get; set; }
            [Range(typeof(DateOnly), "2026-01-01", "2026-12-31")] public DateOnly Dates { get; set; }
            [StringLength(4)] public string Longest { get; set; } = "";
            [StringLength(4, MinimumLength = 2)] public string Sized { get; set; } = "";
            [MinLength(2)] public string[] Least { get; set; } = [];
            [MaxLength(3)] public List<string> Most { get; set; } = [];
            [MaxLength] public string Unbounded { get; set; } = "";
            [Length(1, 2)] public string Both { get; set; } = "";
            [AllowedValues("a", 2, true, null)] public object? Allowed { get; set; }
            [DeniedValues(Side.Right)] public Side Denied { get; set; }
            [EnumDataType(typeof(Side))] public string Named { get; set; } = "Left";
            [RegularExpression("a|b")] public string Pattern { get; set; } = "";
            [Url] public string Site { get; set; } = "";
            [EmailAddress] public string Mail { get; set; } = "";
            [Phone] public string Tel { get; set; } = "";
            [CreditCard] public string Card { get; set; } = "";
            [Base64String] public string Data { get; set; } = "";
            [FileExtensions(Extensions = "md, mp3")] public string File { get; set; } = "";
            [Compare(nameof(Mail))] public string Confirm { get; set; } = "";
            [Display(Name = "Shown", Description = "Said.")] public string Displayed { get; set; } = "";
            [DataType(DataType.Url)] [Obsolete] public string Plain { get; set; } = "";
        }
        """;

    /// <summary>Verifies the keywords and words each attribute comes to.</summary>
    /// <param name="name">The property.</param>
    /// <param name="keywords">The schema keywords added.</param>
    /// <param name="words">The words the reference adds.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Required", """{"minLength":1}""", "; required")]
    [Arguments("Empty", "{}", "; required")]
    [Arguments("Range", """{"minimum":1,"maximum":9}""", "; at least 1, at most 9")]
    [Arguments("Open", """{"minimum":0}""", "; at least 0")]
    [Arguments("Between", """{"exclusiveMinimum":0,"exclusiveMaximum":1}""", "; above 0, below 1")]
    [Arguments("Dates", "{}", "; at least 2026-01-01, at most 2026-12-31")]
    [Arguments("Longest", """{"maxLength":4}""", "; at most 4 long")]
    [Arguments("Sized", """{"minLength":2,"maxLength":4}""", "; at most 4 long, at least 2")]
    [Arguments("Least", """{"minItems":2}""", "; at least 2 long")]
    [Arguments("Most", """{"maxItems":3}""", "; at most 3 long")]
    [Arguments("Unbounded", "{}", "")]
    [Arguments("Both", """{"minLength":1,"maxLength":2}""", "; from 1 to 2 long")]
    [Arguments("Allowed", """{"anyOf":[{"enum":["a",2,true,null]},{"$ref":"#/$defs/binding"}]}""", "; one of `a`, `2`, `true`, `null`")]
    [Arguments("Denied", """{"not":{"enum":["right"]}}""", "; not `right`")]
    [Arguments("Named", """{"anyOf":[{"enum":["Left","Right"]},{"$ref":"#/$defs/binding"}]}""", "; a member of Side")]
    [Arguments("Pattern", """{"pattern":"^(?:a|b)$"}""", "; matches `a\\|b`")]
    [Arguments("Site", """{"format":"uri","pattern":"^([hH][tT][tT][pP][sS]?|[fF][tT][pP])://"}""", "; an http, https or ftp address")]
    [Arguments("Mail", """{"format":"email","pattern":"^[^@\\r\\n]+@[^@\\r\\n]+$"}""", "; an email address")]
    [Arguments("Tel", "{}", "; a phone number")]
    [Arguments("Card", "{}", "; a card number")]
    [Arguments("Data", """{"contentEncoding":"base64"}""", "; Base64 text")]
    [Arguments("File", """{"pattern":"\\.([mM][dD]|[mM][pP]3)$"}""", "; a file name ending in .md, .mp3")]
    [Arguments("Confirm", "{}", "; equal to `mail`")]
    [Arguments("Displayed", "{}", "")]
    [Arguments("Plain", "{}", "")]
    public async Task Attribute_IsWrittenOut(string name, string keywords, string words)
    {
        var property = Property(name);
        var value = new JsonObject();

        LayoutLimits.Apply(property, value);

        await Assert.That(value.ToJsonString()).IsEqualTo(JsonNode.Parse(keywords)!.ToJsonString());
        await Assert.That(LayoutLimits.Words(property)).IsEqualTo(words);
    }

    /// <summary>Verifies the display name and description, and which members are required.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisplayAndRequired_AreRead()
    {
        var shown = Property("Displayed");
        var plain = Property("Plain");

        await Assert.That(LayoutLimits.Title(shown)).IsEqualTo("Shown");
        const string Documented = "Documented.";
        await Assert.That(LayoutLimits.Description(shown, Documented)).IsEqualTo($"{Documented} Said.");
        await Assert.That(LayoutLimits.Title(plain)).IsNull();
        await Assert.That(LayoutLimits.Description(plain, Documented)).IsEqualTo(Documented);
        await Assert.That(LayoutLimits.IsRequired(Property("Required"))).IsTrue();
        await Assert.That(LayoutLimits.IsRequired(plain)).IsFalse();
    }

    /// <summary>Gets a property of the marked class.</summary>
    /// <param name="name">The property's name.</param>
    /// <returns>The property.</returns>
    private static IPropertySymbol Property(string name) =>
        (IPropertySymbol)GeneratorRun.Compile(Marked).GetTypeByMetadataName("Sample.Marked")!.GetMembers(name)[0];
}
