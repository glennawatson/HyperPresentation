// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using HyperPresentation.App.Description;
using HyperPresentation.Controls.Generator.CodeGeneration;

namespace HyperPresentation.Controls.Generator;

/// <summary>Writes the generated half of the app class an app's description names.</summary>
internal static class AppClassWriter
{
    /// <summary>The namespace of the types of a window of controls.</summary>
    private const string Hosting = "global::HyperPresentation.Controls.Hosting.";

    /// <summary>The namespace of the app's signals.</summary>
    private const string Lifecycle = "global::HyperPresentation.App.Lifecycle.";

    /// <summary>The type of the system's preferences.</summary>
    private const string PreferencesType = "global::HyperPresentation.Windowing.Windows.SystemPreferences";

    /// <summary>The type of a notice from the system.</summary>
    private const string NoticeType = "global::HyperPresentation.Windowing.Windows.SystemNotice";

    /// <summary>The class each platform project declares.</summary>
    private const string Host = "global::HyperPresentation.Platform.PlatformHost.";

    /// <summary>The start of a member anyone can use.</summary>
    private const string Public = "public ";

    /// <summary>The type of an element.</summary>
    private const string Element = "global::HyperPresentation.Controls.Elements.IElement";

    /// <summary>Writes the class.</summary>
    /// <param name="app">The description, which names a class.</param>
    /// <param name="view">The full name of the main layout's class, or empty when the user builds the content.</param>
    /// <param name="runs">Whether the project can open a window, referencing <c>HyperPresentation.App</c>.</param>
    /// <param name="hosts">Whether the project is an app head, referencing a platform project.</param>
    /// <returns>The source.</returns>
    internal static string Write(AppDescription app, string view, bool runs, bool hosts)
    {
        using var writer = new SourceWriter();
        var split = app.Class.LastIndexOf('.');
        _ = writer.FileHeader()
            .FileNamespace(split < 0 ? string.Empty : app.Class.Remove(split))
            .OpenType($"partial class {app.Class.Remove(0, split + 1)}");
        Metadata(writer, app);
        if (runs)
        {
            if (hosts)
            {
                Start(writer, app);
            }

            Content(writer, view);
        }

        return writer.CloseBlock().ToString();
    }

    /// <summary>Writes the app's names as constants and lists.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="app">The description.</param>
    private static void Metadata(SourceWriter writer, AppDescription app)
    {
        Constant(writer, "The app's id.", "Id", app.Id);
        Constant(writer, "The name people see.", "Name", app.Name);
        Constant(writer, "The version.", nameof(app.Version), app.Version);
        Constant(writer, "Who publishes the app.", "Publisher", app.Publisher);
        Constant(writer, "What the app does.", "Description", app.Description);
        Constant(writer, "The copyright line.", "Copyright", app.Copyright);
        _ = writer.Summary("Whether a second launch is handed to the running app.")
            .Append("public const bool SingleInstance = ").Append(app.SingleInstance ? "true" : "false").Line(";")
            .BlankLine();
        List(writer, "The languages, the app's own first.", "Languages", app.Languages);
        List(writer, "The link schemes the app opens.", "LinkSchemes", Array.ConvertAll(app.Links, static link => link.Scheme));
        var extensions = new System.Collections.Generic.List<string>();
        foreach (var type in app.FileTypes)
        {
            extensions.AddRange(type.Extensions);
        }

        List(writer, "The extensions of the files the app opens.", "FileExtensions", extensions.ToArray());
    }

    /// <summary>Writes the methods that open the app's window.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="app">The description.</param>
    private static void Start(SourceWriter writer, AppDescription app)
    {
        _ = writer.Summary("The folders the app's saved state goes in.")
            .Append("public static global::HyperPresentation.Core.Platform.AppFolders Folders => ").Append(Host).Line("FoldersFor(Id);")
            .BlankLine();
        AppThemeWriter.Property(writer, app.Themes);
        Signals(writer);
        _ = writer.Summary("Which render back end the window asks for: the GPU unless this is changed before the window opens.")
            .Append("public global::HyperPresentation.Windowing.Rendering.RenderBackendPreference Renderer { get; set; } = ")
            .Line("global::HyperPresentation.Windowing.Rendering.RenderBackendPreference.Gpu;")
            .BlankLine()
            .Summary("Opens the main window and runs it until it closes.")
            .Append("public void Run()").OpenBody()
            .Append("using (var window = Open())").OpenBody()
            .Line("window.Run();")
            .CloseBlock()
            .BlankLine()
            .Line("Closed();")
            .CloseBlock()
            .BlankLine()
            .Summary("Opens the main window and runs it until it closes, as a task. A system that calls the program, such as a browser, needs this one.")
            .Line("/// <param name=\"cancellationToken\">Closes the window when cancelled.</param>")
            .Line("/// <returns>A task that completes when the window has closed.</returns>")
            .Append("public async global::System.Threading.Tasks.Task RunAsync(global::System.Threading.CancellationToken cancellationToken)").OpenBody()
            .Append("await ").Append(Host).Line("PrepareAsync(cancellationToken).ConfigureAwait(true);")
            .Append("using (var window = Open())").OpenBody()
            .Line("await window.RunAsync(cancellationToken).ConfigureAwait(true);")
            .CloseBlock()
            .BlankLine()
            .Line("Closed();")
            .CloseBlock()
            .BlankLine();
        Open(writer, app);
        _ = writer.Append("partial void Starting(ref ").Append(Hosting).Line("UiWindowOptions options);")
            .BlankLine()
            .Append("partial void OpeningPlatformWindow(global::HyperPresentation.Windowing.Rendering.RenderBackendPreference preference, ")
            .Line("ref global::HyperPresentation.Windowing.Windows.AccessibleWindow? opened);")
            .BlankLine()
            .Append("partial void Opened(").Append(Hosting).Line("UiWindow window);")
            .BlankLine()
            .Line("partial void Closed();")
            .BlankLine();
    }

    /// <summary>Writes the method that opens the main window.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="app">The description.</param>
    private static void Open(SourceWriter writer, AppDescription app)
    {
        _ = writer.Summary("Opens the main window.")
            .Append(Public).Append(Hosting).Line("UiWindow Open() => Open(null);")
            .BlankLine()
            .Summary("Opens the main window in a platform window the caller opened, such as the window of a test that drives the app. With none, the system opens one.")
            .Append(Public).Append(Hosting).Append("UiWindow Open(global::HyperPresentation.Windowing.Windows.AccessibleWindow? platformWindow)").OpenBody()
            .Append("var options = new ").Append(Hosting).Append("UiWindowOptions(Name, ").Append(app.Window.Width).Append(", ").Append(app.Window.Height).Append(')');
        AppThemeWriter.Options(writer, app);
        _ = writer.Line(";")
            .Line("Starting(ref options);")
            .Line("var preference = Renderer;")
            .Line("var opened = platformWindow;")
            .Line("OpeningPlatformWindow(preference, ref opened);")
            .Line("var content = CreateContent();")
            .Append("var shown = options with { Media = options.Media ?? ").Append(Host).Line("CreateMedia() };")
            .Line("var window = global::HyperPresentation.App.UiApp.Attach(")
            .Indent()
            .Append("opened ?? ").Append(Host).Line("OpenWindow(Id, preference, shown.Logger), content, shown);")
            .Outdent()
            .Line("_signals.Watch(window);")
            .Line("Opened(window);")
            .Line("return window;")
            .CloseBlock()
            .BlankLine();
    }

    /// <summary>Writes what the app hears about its window and the system.</summary>
    /// <param name="writer">The writer.</param>
    private static void Signals(SourceWriter writer)
    {
        _ = writer.Append("private readonly ").Append(Lifecycle).Line("AppSignals _signals = new();").BlankLine();
        Signal(writer, "A signal of the window becoming hidden, as when it is minimized, and being seen again.", "bool", "HiddenChanged");
        Signal(writer, "A signal of a display being added, removed or rearranged.", "global::ReactiveUI.Primitives.RxVoid", "DisplaysChanged");
        Signal(writer, "A signal of the theme, contrast, motion, text size, language or power saving changing.", PreferencesType, "PreferencesChanged");
        Signal(writer, "A signal that the computer is about to sleep.", NoticeType, "Suspending");
        Signal(writer, "A signal that the computer woke.", "global::ReactiveUI.Primitives.RxVoid", "Resumed");
        Signal(writer, "A signal of a log out, shut down or quit event, which can ask the session not to end.", NoticeType, "SessionEnding");
        _ = writer.Summary("The system preferences as last heard.")
            .Append(Public).Append(PreferencesType).Line(" Preferences => _signals.Preferences;")
            .BlankLine();
    }

    /// <summary>Writes one signal of the app.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="summary">What it signals.</param>
    /// <param name="type">What it carries.</param>
    /// <param name="name">Its name.</param>
    private static void Signal(SourceWriter writer, string summary, string type, string name) =>
        _ = writer.Summary(summary)
            .Append("public global::System.IObservable<").Append(type).Append("> ").Append(name).Append(" => _signals.").Append(name).Line(";")
            .BlankLine();

    /// <summary>Writes the content's factory: the main layout's, or the one the user must write.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="view">The main layout's class, or empty.</param>
    private static void Content(SourceWriter writer, string view) =>
        _ = view.Length == 0
            ? writer.Append("private partial ").Append(Element).Line(" CreateContent();")
            : writer.Append("private ").Append(Element).Append(" CreateContent()").OpenBody()
                .Append("var view = new global::").Append(view).Line("();")
                .Line("ViewCreated(view);")
                .Return("view.Content")
                .CloseBlock()
                .BlankLine()
                .Append("partial void ViewCreated(global::").Append(view).Line(" view);");

    /// <summary>Writes a text constant.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="summary">What it is.</param>
    /// <param name="name">Its name.</param>
    /// <param name="value">Its value.</param>
    private static void Constant(SourceWriter writer, string summary, string name, string value) =>
        _ = writer.Summary(summary)
            .Append("public const string ").Assign(name, Names.Literal(value))
            .BlankLine();

    /// <summary>Writes a list of texts.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="summary">What it is.</param>
    /// <param name="name">Its name.</param>
    /// <param name="values">The texts.</param>
    private static void List(SourceWriter writer, string summary, string name, string[] values) =>
        _ = writer.Summary(summary)
            .Append("public static global::System.Collections.Generic.IReadOnlyList<string> ").Append(name).Append(" { get; } = new string[] { ")
            .AppendJoined(", ", Array.ConvertAll(values, Names.Literal)).Line(" };")
            .BlankLine();
}
