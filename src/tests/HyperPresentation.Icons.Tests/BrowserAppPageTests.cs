// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias BuildTask;

using System.Text;
using BrowserAppPage = BuildTask::HyperPresentation.Icons.Description.BrowserAppPage;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the page and the worker the build writes for an app that runs in a browser.</summary>
public sealed class BrowserAppPageTests
{
    /// <summary>A description with an icon and an id.</summary>
    private const string Pictured = """{ "name": "E", "id": "org.e", "version": "1.0", "icon": "mark.svg" }""";

    /// <summary>A description whose name and id hold what HTML and JavaScript read as more than text.</summary>
    private const string Awkward = """{ "name": "A<b>&\"c", "id": "org.e", "version": "1.0" }""";

    /// <summary>Verifies the page names the app, its description and language, links its manifest and starts the program.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Page_SaysWhatTheDescriptionSays()
    {
        var full = Encoding.UTF8.GetString(BrowserAppPage.Page(DescribedApps.Read(DescribedApps.Everything)));
        var small = Encoding.UTF8.GetString(BrowserAppPage.Page(DescribedApps.Read(DescribedApps.Smallest)));

        using (Assert.Multiple())
        {
            await Assert.That(full).StartsWith("<!DOCTYPE html>\n<html lang=\"en-AU\">");
            await Assert.That(full).Contains("<meta name=\"description\" content=\"Keeps &lt;example&gt; files\" />");
            await Assert.That(full).Contains("<link rel=\"manifest\" href=\"manifest.webmanifest\" />");
            await Assert.That(full).Contains("import { dotnet } from './_framework/dotnet.js';");
            await Assert.That(full).Contains("navigator.serviceWorker?.register('service-worker.js')");
            await Assert.That(full).Contains("getEntriesByName('hyperpresentation-first-frame')");
            await Assert.That(full).Contains("<div id=\"hyperpresentation-loading\" role=\"status\">");
            await Assert.That(small).Contains("<html lang=\"en\">");
            await Assert.That(small).DoesNotContain("name=\"description\"");
        }
    }

    /// <summary>Verifies the icons are linked and shown while loading only for an app that has one, and the canvas has the app's id.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Page_LinksTheIconsOfAnAppThatHasOne()
    {
        var pictured = Encoding.UTF8.GetString(BrowserAppPage.Page(DescribedApps.Read(Pictured)));
        var plain = Encoding.UTF8.GetString(BrowserAppPage.Page(DescribedApps.Read(DescribedApps.Smallest)));

        using (Assert.Multiple())
        {
            await Assert.That(pictured).Contains("<title>E</title>");
            await Assert.That(pictured).Contains("<canvas id=\"org.e\"></canvas>");
            await Assert.That(pictured).Contains("<link rel=\"icon\" href=\"favicon.ico\" sizes=\"any\" />");
            await Assert.That(pictured).Contains("<link rel=\"apple-touch-icon\" href=\"apple-touch-icon.png\" />");
            await Assert.That(pictured).Contains("<img src=\"icons/icon-192.png\" alt=\"\" />");
            await Assert.That(plain).DoesNotContain("rel=\"icon\"");
            await Assert.That(plain).DoesNotContain("<img");
        }
    }

    /// <summary>Verifies a name and an id are written as text, whatever they hold, and the files are plain UTF-8 with Unix line ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PageAndWorker_WriteNamesAsText()
    {
        // A description that is read has its id checked, so an id no reader lets through is set afterwards.
        var app = DescribedApps.Read(Awkward) with { Id = "it's" };
        var pageBytes = BrowserAppPage.Page(app);
        var page = Encoding.UTF8.GetString(pageBytes);
        var worker = Encoding.UTF8.GetString(BrowserAppPage.Worker(app));

        using (Assert.Multiple())
        {
            await Assert.That(pageBytes[0]).IsEqualTo((byte)'<');
            await Assert.That(page).DoesNotContain("\r");
            await Assert.That(page).DoesNotContain("A<b>");
            await Assert.That(page).Contains("<title>A&lt;b&gt;&amp;&quot;c</title>");
            await Assert.That(page).Contains("<canvas id=\"it&#x27;s\"></canvas>");
            await Assert.That(page).DoesNotContain("{name}");
            await Assert.That(worker).DoesNotContain("\r");
            await Assert.That(worker).StartsWith("const kept = 'it\\u0027s';\n");
            await Assert.That(worker).Contains("self.addEventListener('fetch'");
        }
    }

    /// <summary>Verifies the worker keeps its copies under the app's id, and that no description is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Worker_KeepsItsCopiesUnderTheAppsId()
    {
        var worker = Encoding.UTF8.GetString(BrowserAppPage.Worker(DescribedApps.Read(Pictured)));

        using (Assert.Multiple())
        {
            await Assert.That(worker).StartsWith("const kept = 'org.e';\n");
            await Assert.That(worker).Contains("await fetch(request)");
            await Assert.That(worker).Contains("cache.match(request, { ignoreSearch: request.mode === 'navigate' })");
            await Assert.That(static () => BrowserAppPage.Page(null!)).Throws<ArgumentNullException>();
            await Assert.That(static () => BrowserAppPage.Worker(null!)).Throws<ArgumentNullException>();
        }
    }
}
