// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Shapes;

namespace HyperPresentation.Controls.Icons;

/// <summary>
/// The icons one end point's window has loaded, by name. A screen's icons are loaded when the screen is opened with <see cref="Open"/> and
/// let go, with every surface made from them, when its lease is disposed. An icon two screens share is loaded once and let go with the
/// last of them. The set belongs to its window: nothing is kept outside it, and a new window has its own.
/// </summary>
[DebuggerDisplay("IconSet: {Count} icons, {AssetCount} assets")]
public sealed class IconSet : IDisposable
{
    /// <summary>Guards the tables.</summary>
    private readonly Lock _gate = new();

    /// <summary>The loaded icons by name.</summary>
    private readonly Dictionary<string, Held> _names = [with(StringComparer.Ordinal)];

    /// <summary>How many names hold each identity of pixels.</summary>
    private readonly Dictionary<long, int> _ids = [];

    /// <summary>The table published while nothing is loaded, so leaving the last screen makes no new one.</summary>
    private readonly Dictionary<string, IconImage> _none = [with(StringComparer.Ordinal)];

    /// <summary>
    /// The loaded icons as a table no one changes once it is published, so a frame finds an icon without the lock. Each change to
    /// <see cref="_names"/> publishes a new table.
    /// </summary>
    private Dictionary<string, IconImage> _view;

    /// <summary>The window's cached surfaces, where surfaces of the icons are let go from.</summary>
    private ShapeCache? _shapes;

    /// <summary>Whether the set was disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="IconSet"/> class.</summary>
    /// <param name="target">The end point that owns the set, whose baked format it reads.</param>
    public IconSet(BakeTarget target)
    {
        Target = target;
        _view = _none;
    }

    /// <summary>Initializes a new instance of the <see cref="IconSet"/> class that lets surfaces go from a cache.</summary>
    /// <param name="target">The end point that owns the set, whose baked format it reads.</param>
    /// <param name="shapes">The cache the icons' surfaces are in.</param>
    /// <exception cref="ArgumentNullException"><paramref name="shapes"/> is <see langword="null"/>.</exception>
    public IconSet(BakeTarget target, ShapeCache shapes)
        : this(target) => _shapes = shapes ?? throw new ArgumentNullException(nameof(shapes));

    /// <summary>Gets the end point that owns the set.</summary>
    public BakeTarget Target { get; }

    /// <summary>Gets the number of names loaded.</summary>
    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _names.Count;
            }
        }
    }

    /// <summary>Gets the number of distinct pixels loaded: names that share an icon count once.</summary>
    public int AssetCount
    {
        get
        {
            lock (_gate)
            {
                return _ids.Count;
            }
        }
    }

    /// <summary>Gets the bytes the set holds: the tables of what is loaded, and the surfaces made from them.</summary>
    public long HeldBytes
    {
        get
        {
            lock (_gate)
            {
                var bytes = _shapes?.IconBytes ?? 0;
                foreach (var held in _names.Values)
                {
                    bytes += held.Image.HeldBytes;
                }

                return bytes;
            }
        }
    }

    /// <summary>Gets the number of surfaces made from the icons that are alive.</summary>
    public int SurfaceCount
    {
        get
        {
            lock (_gate)
            {
                return _shapes?.IconCount ?? 0;
            }
        }
    }

    /// <summary>Points the set at a new cache of surfaces, as when the window's render backend changed and the old cache was let go.</summary>
    /// <param name="shapes">The new cache.</param>
    public void UseShapes(ShapeCache shapes)
    {
        ArgumentNullException.ThrowIfNull(shapes);
        lock (_gate)
        {
            _shapes = shapes;
        }
    }

    /// <summary>Finds a loaded icon.</summary>
    /// <param name="name">The name; an empty one finds nothing.</param>
    /// <param name="image">Receives the icon.</param>
    /// <returns><see langword="true"/> when a screen that is open has the icon.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGet(string name, [NotNullWhen(true)] out IconImage? image) => Volatile.Read(ref _view).TryGetValue(name, out image);

    /// <summary>Loads the icons of a screen.</summary>
    /// <param name="screen">The screen.</param>
    /// <returns>The lease; dispose it when the screen goes, which lets go of whatever no other open screen needs.</returns>
    /// <exception cref="InvalidDataException">
    /// The screen's icons are baked for another end point, are not exactly what the loader accepts, or give a name another open screen
    /// already uses for other pixels.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The set was disposed.</exception>
    public IconLease Open(BakedScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var baked = screen.For(Target)
                ?? throw new InvalidDataException($"The screen {screen.Screen} is baked for {screen.Target}, which {Target} does not read.");

            // The lease keeps its own copy, so what it lets go of is what it took however the screen's array is used afterwards.
            string[] names = [.. baked.Names];
            var taken = 0;
            try
            {
                for (; taken < names.Length; taken++)
                {
                    Take(baked, taken);
                }
            }
            catch (InvalidDataException)
            {
                Let(names, taken);
                throw;
            }

            Publish();
            return new(this, names);
        }
    }

    /// <summary>Lets go of the names a lease took.</summary>
    /// <param name="names">The names.</param>
    public void Release(IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        lock (_gate)
        {
            Let(names, names.Count);
            Publish();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _names.Clear();
            _ids.Clear();
            _shapes = null;
            Publish();
        }
    }

    /// <summary>Publishes a new table of the loaded icons for the lock-free reads. Call it with the lock held.</summary>
    private void Publish()
    {
        if (_names.Count == 0)
        {
            Volatile.Write(ref _view, _none);
            return;
        }

        Dictionary<string, IconImage> view = [with(_names.Count, StringComparer.Ordinal)];
        foreach (var (name, held) in _names)
        {
            view.Add(name, held.Image);
        }

        Volatile.Write(ref _view, view);
    }

    /// <summary>Takes one icon of a screen: loads it, or shares what an open screen already loaded.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="index">Which of its icons.</param>
    /// <exception cref="InvalidDataException">The icon is not exactly what the loader accepts, or an open screen gives its name other pixels.</exception>
    private void Take(BakedScreen screen, int index)
    {
        var name = screen.Names[index];
        var tone = index < screen.Tones.Length ? screen.Tones[index] : string.Empty;
        var image = IconImage.Open(name, Target, screen.Source, index, tone);
        if (_names.TryGetValue(name, out var held))
        {
            if (held.Image.Id != image.Id)
            {
                throw new InvalidDataException($"The screen {screen.Screen} gives the icon \"{name}\" other pixels than a screen that is open.");
            }

            held.Count++;
            return;
        }

        _names.Add(name, new(image));
        _ids[image.Id] = _ids.TryGetValue(image.Id, out var sharing) ? sharing + 1 : 1;
    }

    /// <summary>Lets go of names, and of the surfaces of pixels no name holds any more.</summary>
    /// <param name="names">The names.</param>
    /// <param name="count">How many of the names, from the first, to let go of.</param>
    private void Let(IReadOnlyList<string> names, int count)
    {
        for (var i = 0; i < count; i++)
        {
            if (!_names.TryGetValue(names[i], out var held))
            {
                continue;
            }

            held.Count--;
            if (held.Count > 0)
            {
                continue;
            }

            _ = _names.Remove(names[i]);
            var sharing = _ids[held.Image.Id] - 1;
            if (sharing > 0)
            {
                _ids[held.Image.Id] = sharing;
                continue;
            }

            _ = _ids.Remove(held.Image.Id);
            _shapes?.EvictIcon(held.Image.Id);
        }
    }

    /// <summary>A loaded icon and the number of open screens that use it.</summary>
    /// <param name="image">The icon.</param>
    private sealed class Held(IconImage image)
    {
        /// <summary>Gets the icon.</summary>
        internal IconImage Image { get; } = image;

        /// <summary>Gets or sets the number of leases that hold the icon.</summary>
        internal int Count { get; set; } = 1;
    }
}
