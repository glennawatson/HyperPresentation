// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias BuildTask;

using AppDescription = BuildTask::HyperPresentation.App.Description.AppDescription;
using AppDescriptionReader = BuildTask::HyperPresentation.App.Description.AppDescriptionReader;
using AppProblem = BuildTask::HyperPresentation.App.Description.AppProblem;

namespace HyperPresentation.Icons.Tests;

/// <summary>Apps' descriptions the tests of the files made from one share.</summary>
internal static class DescribedApps
{
    /// <summary>An app that gives nothing but what it must.</summary>
    internal const string Smallest = """{ "name": "Example", "id": "org.example.app", "version": "1.2" }""";

    /// <summary>An app that gives everything the files are made from.</summary>
    internal const string Everything = """
        {
          "name": "Example",
          "id": "org.example.app",
          "version": "1.2.3.4",
          "publisher": "Example & Sons",
          "description": "Keeps <example> files",
          "copyright": "(c) Example",
          "languages": ["en-AU", "fr"],
          "fileTypes": [
            { "name": "Example file", "extensions": [".exd", ".ex_2"], "mediaType": "application/x-example", "role": "editor" },
            { "name": "Vendor file", "extensions": [".vex"], "mediaType": "application/vnd.example" },
            { "name": "PDF", "extensions": [".pdf"], "mediaType": "application/pdf" }
          ],
          "links": [{ "scheme": "example", "name": "Example link" }, { "scheme": "ex2" }],
          "singleInstance": true,
          "permissions": ["camera", "location", "microphone", "network"],
          "windows": { "name": "Example for Windows", "longPaths": false, "dpiAwareness": "system", "executionLevel": "highestAvailable" },
          "linux": { "name": "Example on Linux", "program": "/opt/ex ample/run", "categories": ["Office", "Viewer"], "keywords": ["a\\b"], "terminal": true, "license": "MIT" },
          "macos": {
            "name": "Example on Mac",
            "bundleIdentifier": "org.example.mac-app",
            "category": "public.app-category.productivity",
            "minimumSystemVersion": "27.0",
            "usageDescriptions": { "camera": "To photograph", "location": "To place", "microphone": "To hear" }
          }
        }
        """;

    /// <summary>Reads a description that has nothing wrong with it.</summary>
    /// <param name="text">The file's text.</param>
    /// <returns>The description.</returns>
    /// <exception cref="InvalidOperationException">The text has a problem.</exception>
    internal static AppDescription Read(string text)
    {
        var problems = new List<AppProblem>();
        var app = AppDescriptionReader.Read(text, problems);
        return problems.Count == 0 ? app : throw new InvalidOperationException(problems[0].Message);
    }
}
