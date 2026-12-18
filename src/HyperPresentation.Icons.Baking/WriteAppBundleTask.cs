// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using BuildTask = Microsoft.Build.Utilities.Task;

namespace HyperPresentation.Icons;

/// <summary>
/// The MSBuild task that writes a macOS app bundle around a built program. It derives from the MSBuild <see cref="BuildTask"/> because MSBuild runs tasks by that type.
/// </summary>
[DebuggerDisplay("WriteAppBundleTask: {ApplicationName}")]
public sealed class WriteAppBundleTask : BuildTask
{
    /// <summary>Gets or sets the path of the <c>.icns</c> file, or empty for an app without an icon.</summary>
    public string IconFile { get; set; } = string.Empty;

    /// <summary>Gets or sets the app's id.</summary>
    public string ApplicationId { get; set; } = string.Empty;

    /// <summary>Gets or sets the name people see.</summary>
    public string ApplicationName { get; set; } = string.Empty;

    /// <summary>Gets or sets the file name of the program.</summary>
    public string Executable { get; set; } = string.Empty;

    /// <summary>Gets or sets the app's version.</summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>Gets or sets the folder of the built program, where the bundle is written.</summary>
    public string ProgramDirectory { get; set; } = string.Empty;

    /// <summary>Gets or sets the property list of what the app's description adds to the bundle's, or empty.</summary>
    public string PropertyListFile { get; set; } = string.Empty;

    /// <summary>Gets the folder of the bundle written.</summary>
    [Microsoft.Build.Framework.Output]
    public string Bundle { get; private set; } = string.Empty;

    /// <inheritdoc/>
    public override bool Execute()
    {
        try
        {
            Bundle = AppBundle.Write(new(ApplicationId, ApplicationName, Executable, Version, IconFile, ProgramDirectory) { PropertyListFile = PropertyListFile }, CancellationToken.None);

            return true;
        }
        catch (Exception problem) when (problem is ArgumentException or IOException or UnauthorizedAccessException or System.Xml.XmlException or InvalidDataException)
        {
            Log.LogError("The macOS app bundle of {0}: {1}", ApplicationName, problem.Message);
            return false;
        }
    }
}
