// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using HyperPresentation.Controls.PropertyEditing;

namespace HyperPresentation.Controls.Tests.PropertySamples;

/// <summary>Settings of a reader, which report their changes: one property of each kind a property grid edits.</summary>
public class ReaderSettings : INotifyPropertyChanged
{
    /// <summary>The heading of the settings of the text.</summary>
    internal const string Reading = "Reading";

    /// <summary>The smallest text.</summary>
    internal const double SmallestText = 6;

    /// <summary>The largest text.</summary>
    internal const double LargestText = 48;

    /// <summary>The longest title.</summary>
    internal const int LongestTitle = 12;

    /// <summary>The most stars.</summary>
    internal const int MostStars = 5;

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets the title.</summary>
    [StringLength(LongestTitle)]
    public string Title
    {
        get;
        set => Set(ref field, value);
    }

    = "Guide";

    /// <summary>Gets or sets the size of the text.</summary>
    [System.ComponentModel.Category(Reading)]
    [Description("How large the words are.")]
    [Range(SmallestText, LargestText)]
    public double FontSize
    {
        get;
        set => Set(ref field, Math.Clamp(value, SmallestText, LargestText));
    }

    = 12.5;

    /// <summary>Gets or sets a value indicating whether a ruler follows the reading.</summary>
    [System.ComponentModel.Category(Reading)]
    [System.ComponentModel.DisplayName("Reading ruler")]
    public bool Ruler
    {
        get;
        set => Set(ref field, value);
    }

    = true;

    /// <summary>Gets or sets the colours.</summary>
    [Display(Name = "Colours", GroupName = "View", Order = 1)]
    public ReaderTheme Theme
    {
        get;
        set => Set(ref field, value);
    }

    = ReaderTheme.SoftDark;

    /// <summary>Gets or sets the stars the reader gives, edited with an editor of the tests' own.</summary>
    [Editor(typeof(StarsEditor), typeof(IPropertyEditor<int>))]
    [Range(0, MostStars)]
    public int Stars
    {
        get;
        set => Set(ref field, value);
    }

    /// <summary>Gets or sets the day the reading is due, or <see langword="null"/> for none.</summary>
    public DateOnly? Due
    {
        get;
        set => Set(ref field, value);
    }

    /// <summary>Gets or sets the time of a reminder.</summary>
    public TimeOnly Reminder
    {
        get;
        set => Set(ref field, value);
    }

    /// <summary>Gets or sets the length of a break.</summary>
    public TimeSpan Break
    {
        get;
        set => Set(ref field, value);
    }

    /// <summary>Gets or sets the page stopped at, or <see langword="null"/> before the first.</summary>
    public int? StoppedAt
    {
        get;
        set => Set(ref field, value);
    }

    /// <summary>Gets or sets the language, one of a few.</summary>
    [AllowedValues("en", "fr")]
    public string Language
    {
        get;
        set => Set(ref field, value);
    }

    = "en";

    /// <summary>Gets the release, which the user can see but not change.</summary>
    public Version Release { get; } = new(5, 1);

    /// <summary>Gets or sets something kept from the user.</summary>
    [Browsable(false)]
    public int Secret { get; set; }

    /// <summary>Gets the changes of the title, which is no property to edit.</summary>
    public IObservable<string>? TitleChanged { get; }

    /// <summary>Stores a value and reports it when it changed.</summary>
    /// <typeparam name="T">The value's type.</typeparam>
    /// <param name="field">Where it is stored.</param>
    /// <param name="value">The new value.</param>
    /// <param name="name">The property's name.</param>
    protected void Set<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string name = "")
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new(name));
    }
}
