// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.PropertyEditing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures a property grid with the properties the build wrote for an object: listing them, showing another object, an edit and a change the app makes.</summary>
public class PropertyGridBenchmarks
{
    /// <summary>The objects the grid shows in turn.</summary>
    private readonly Settings[] _settings = [new(), new()];

    /// <summary>The grid.</summary>
    private readonly PropertyGrid _grid = new();

    /// <summary>The switch that edits whether a sound is heard.</summary>
    private Switch _sound = new();

    /// <summary>What follows the edits.</summary>
    private IDisposable? _edits;

    /// <summary>The object shown.</summary>
    private int _shown;

    /// <summary>The edits heard.</summary>
    private int _heard;

    /// <summary>Shows the first object.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _grid.Target = _settings[0];
        _edits = _grid.Edited.SubscribeSafe(_ => _heard++);
        foreach (var child in ((IPanel)_grid.Children[0]).Children)
        {
            if (child is Switch sound)
            {
                _sound = sound;
            }
        }
    }

    /// <summary>Lets go of the grid.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _edits?.Dispose();
        _grid.Dispose();
    }

    /// <summary>Gets an object's properties, as the grid does before it makes its editors.</summary>
    /// <returns>How many there are.</returns>
    [Benchmark]
    public int ListProperties() => PropertySources.Of(_settings[0])!.Count;

    /// <summary>Makes a grid, shows an object in it and lets it go.</summary>
    /// <returns>How many properties it shows.</returns>
    [Benchmark]
    public int ShowObject()
    {
        _shown = 1 - _shown;
        using var grid = new PropertyGrid { Target = _settings[_shown] };
        return grid.Properties.Count;
    }

    /// <summary>Changes a property with its editor, which writes it to the object.</summary>
    /// <returns>How many edits were heard.</returns>
    [Benchmark]
    public int Edit()
    {
        _sound.Toggle();
        return _heard;
    }

    /// <summary>Changes a property of the object, which its editor follows.</summary>
    /// <returns>Whether the editor shows the sound as on.</returns>
    [Benchmark]
    public bool FollowTheObject()
    {
        _settings[0].Sound = !_settings[0].Sound;
        return _sound.IsOn;
    }

    /// <summary>The object, with a property for each usual editor.</summary>
    public sealed class Settings : INotifyPropertyChanged
    {
        /// <summary>The report of a change of the sound, kept so reporting allocates nothing.</summary>
        private static readonly PropertyChangedEventArgs SoundChanged = new(nameof(Sound));

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the title.</summary>
        [Category("General")]
        public string Title { get; set; } = "Guide";

        /// <summary>Gets or sets the size of the text.</summary>
        [Category("Reading")]
        [Range(1, 100)]
        public double FontSize { get; set; } = 1;

        /// <summary>Gets or sets the page.</summary>
        [Category("General")]
        public int Page { get; set; }

        /// <summary>Gets or sets the day the week starts on.</summary>
        [Category("Reading")]
        public DayOfWeek WeekStart { get; set; }

        /// <summary>Gets or sets the day the reading is due.</summary>
        [Category("General")]
        public DateOnly? Due { get; set; }

        /// <summary>Gets or sets a value indicating whether a sound is heard.</summary>
        [Category("Reading")]
        public bool Sound
        {
            get;
            set
            {
                if (field == value)
                {
                    return;
                }

                field = value;
                PropertyChanged?.Invoke(this, SoundChanged);
            }
        }
    }
}
