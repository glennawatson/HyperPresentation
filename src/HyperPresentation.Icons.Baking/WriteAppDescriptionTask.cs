// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Text;
using HyperPresentation.App.Description;
using HyperPresentation.Icons.Description;
using Microsoft.Build.Framework;
using BuildTask = Microsoft.Build.Utilities.Task;

namespace HyperPresentation.Icons;

/// <summary>
/// The MSBuild task that reads a project's <c>app.ui.json</c>, gives the build the app's names and version, and writes the files each
/// end point's system takes. It derives from the MSBuild <see cref="BuildTask"/> because MSBuild runs tasks by that type.
/// </summary>
[DebuggerDisplay("WriteAppDescriptionTask: {DescriptionFile}")]
public sealed class WriteAppDescriptionTask : BuildTask
{
    /// <summary>Gets or sets the path of the <c>app.ui.json</c> file.</summary>
    [Required]
    public string DescriptionFile { get; set; } = string.Empty;

    /// <summary>Gets or sets the end points the project is built as, separated by semicolons: Linux, Windows, MacOS or Browser.</summary>
    public string Platforms { get; set; } = string.Empty;

    /// <summary>Gets or sets the folder the files are written in.</summary>
    [Required]
    public string OutputDirectory { get; set; } = string.Empty;

    /// <summary>Gets or sets the built program's name, without an ending.</summary>
    [Required]
    public string AssemblyName { get; set; } = string.Empty;

    /// <summary>Gets or sets the build's version, which the app takes when its description names none.</summary>
    public string BuildVersion { get; set; } = "1.0.0";

    /// <summary>Gets or sets the app's id.</summary>
    [Output]
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets the name people see.</summary>
    [Output]
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the version the system files say.</summary>
    [Output]
    public string Version { get; set; } = string.Empty;

    /// <summary>Gets or sets the version the description names, or empty.</summary>
    [Output]
    public string DescribedVersion { get; set; } = string.Empty;

    /// <summary>Gets or sets who publishes the app.</summary>
    [Output]
    public string Publisher { get; set; } = string.Empty;

    /// <summary>Gets or sets what the app does.</summary>
    [Output]
    public string Summary { get; set; } = string.Empty;

    /// <summary>Gets or sets the copyright line.</summary>
    [Output]
    public string Copyright { get; set; } = string.Empty;

    /// <summary>Gets or sets the full path of the icon's source, or empty.</summary>
    [Output]
    public string Icon { get; set; } = string.Empty;

    /// <summary>Gets or sets the program a desktop entry starts.</summary>
    [Output]
    public string Program { get; set; } = string.Empty;

    /// <summary>Gets or sets the name of the app bundle on macOS.</summary>
    [Output]
    public string MacName { get; set; } = string.Empty;

    /// <summary>Gets or sets the bundle identifier on macOS.</summary>
    [Output]
    public string BundleIdentifier { get; set; } = string.Empty;

    /// <summary>Gets or sets the Windows application manifest, or empty.</summary>
    [Output]
    public string Manifest { get; set; } = string.Empty;

    /// <summary>Gets or sets the Windows registry file, or empty.</summary>
    [Output]
    public string Registration { get; set; } = string.Empty;

    /// <summary>Gets or sets the macOS property list of what the description adds, or empty.</summary>
    [Output]
    public string PropertyList { get; set; } = string.Empty;

    /// <summary>Gets or sets the folder whose files go in a page's web root, or empty.</summary>
    [Output]
    public string WebDirectory { get; set; } = string.Empty;

    /// <summary>Gets or sets the folder whose Linux files go beside the built program, or empty.</summary>
    [Output]
    public string InstallDirectory { get; set; } = string.Empty;

    /// <inheritdoc/>
    public override bool Execute()
    {
        try
        {
            var text = File.ReadAllText(DescriptionFile);
            var problems = new List<AppProblem>();
            var app = AppDescriptionReader.Read(text, problems);
            if (Report(text, problems))
            {
                return false;
            }

            DescribedVersion = app.Version;
            if (app.Version.Length == 0)
            {
                app = app with { Version = AppRules.NumericVersion(BuildVersion) };
            }

            Describe(app);
            foreach (var platform in Platforms.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                Write(app, platform);
            }

            return true;
        }
        catch (Exception problem) when (problem is ArgumentException or IOException or UnauthorizedAccessException)
        {
            Log.LogError("{0}: {1}", DescriptionFile, problem.Message);
            return false;
        }
    }

    /// <summary>Logs each problem at its place.</summary>
    /// <param name="text">The file's text.</param>
    /// <param name="problems">The problems.</param>
    /// <returns><see langword="true"/> when one is an error.</returns>
    private bool Report(string text, List<AppProblem> problems)
    {
        var failed = false;
        foreach (var problem in problems)
        {
            var before = text.AsSpan(0, Math.Min(problem.Start, text.Length));
            var line = before.Count('\n') + 1;
            var column = before.Length - before.LastIndexOf('\n');
            if (problem.IsWarning)
            {
                Log.LogWarning(null, null, null, DescriptionFile, line, column, 0, 0, "{0}", problem.Message);
                continue;
            }

            failed = true;
            Log.LogError(null, null, null, DescriptionFile, line, column, 0, 0, "{0}", problem.Message);
        }

        return failed;
    }

    /// <summary>Gives the build the app's names.</summary>
    /// <param name="app">The description.</param>
    private void Describe(AppDescription app)
    {
        Id = app.Id;
        Name = app.Name;
        Version = app.Version;
        Publisher = app.Publisher;
        Summary = app.Description;
        Copyright = app.Copyright;
        Icon = app.Icon.Length == 0 ? string.Empty : Path.GetFullPath(app.Icon, Path.GetDirectoryName(Path.GetFullPath(DescriptionFile))!);
        Program = app.Linux.Program.Length > 0 ? app.Linux.Program : AssemblyName;
        MacName = app.MacOS.Name.Length > 0 ? app.MacOS.Name : app.Name;
        BundleIdentifier = MacAppFiles.Identifier(app);
    }

    /// <summary>Writes one end point's files.</summary>
    /// <param name="app">The description.</param>
    /// <param name="endPoint">The end point's name.</param>
    /// <exception cref="ArgumentException">The name is not an end point's.</exception>
    private void Write(AppDescription app, string endPoint)
    {
        var target = EndPoints.TargetOf(endPoint);
        if (target == Controls.Icons.BakeTarget.None)
        {
            throw new ArgumentException($"\"{endPoint}\" is not an end point.", nameof(endPoint));
        }

        // A browser shares the format of its layout icons with Linux, but a page has a manifest of its own and no desktop files.
        if (EndPoints.IsBrowser(endPoint))
        {
            WebDirectory = Path.GetFullPath(Path.Combine(OutputDirectory, EndPoints.Browser, "web"));
            AppDescriptionFiles.Save(Path.Combine(WebDirectory, BrowserAppFiles.ManifestName), BrowserAppFiles.Manifest(app));
            AppDescriptionFiles.Save(Path.Combine(WebDirectory, BrowserAppPage.PageName), BrowserAppPage.Page(app));
            AppDescriptionFiles.Save(Path.Combine(WebDirectory, BrowserAppPage.WorkerName), BrowserAppPage.Worker(app));
            return;
        }

        var name = EndPoints.NameOf(target);
        var folder = Path.GetFullPath(Path.Combine(OutputDirectory, name));
        if (name == EndPoints.Windows)
        {
            WriteWindows(app, folder);
        }
        else if (name == EndPoints.Apple)
        {
            PropertyList = Path.Combine(folder, "description.plist");
            AppDescriptionFiles.Save(PropertyList, MacAppFiles.Plist(app));
        }
        else
        {
            WriteLinux(app, folder);
        }
    }

    /// <summary>Writes the manifest, and the registry file of an app that opens files or links.</summary>
    /// <param name="app">The description.</param>
    /// <param name="folder">The end point's folder.</param>
    private void WriteWindows(AppDescription app, string folder)
    {
        Manifest = Path.Combine(folder, "app.manifest");
        AppDescriptionFiles.Save(Manifest, WindowsAppFiles.Manifest(app));
        var registration = WindowsAppFiles.Registration(app, $"{AssemblyName}.exe");
        if (registration.Length == 0)
        {
            return;
        }

        Registration = Path.Combine(folder, "install", $"{app.Id}.reg");
        AppDescriptionFiles.Save(Registration, [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(registration)]);
    }

    /// <summary>Writes the files a Linux desktop reads, laid out as they are installed.</summary>
    /// <param name="app">The description.</param>
    /// <param name="folder">The end point's folder.</param>
    private void WriteLinux(AppDescription app, string folder)
    {
        InstallDirectory = Path.Combine(folder, "install");
        foreach (var file in LinuxAppFiles.Write(app, Program))
        {
            AppDescriptionFiles.Save(Path.Combine(InstallDirectory, file.Path), file.Bytes);
        }
    }
}
