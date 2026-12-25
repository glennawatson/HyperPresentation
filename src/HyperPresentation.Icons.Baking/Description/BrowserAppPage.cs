// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using System.Text.Encodings.Web;
using HyperPresentation.App.Description;

namespace HyperPresentation.Icons.Description;

/// <summary>
/// Writes the page an app that runs in a browser is opened as, and the worker that keeps the app working with no network. The
/// page names the app, links its icons and manifest, shows who it is while the program downloads and starts, and starts the
/// program. A project that has its own file of either name in its <c>wwwroot</c> keeps its own.
/// </summary>
public static class BrowserAppPage
{
    /// <summary>The name of the page in the web root.</summary>
    public static readonly string PageName = "index.html";

    /// <summary>The name of the worker in the web root.</summary>
    public static readonly string WorkerName = "service-worker.js";

    /// <summary>The language a page is in when its app names none.</summary>
    private const string DefaultLanguage = "en";

    /// <summary>The icon the loading screen shows: the smaller of the two the manifest names, which is sharp at twice its shown size.</summary>
    private const int LoadingIcon = 192;

    /// <summary>
    /// The page. The loading screen is plain HTML and CSS, so it shows before any script runs. It follows the system's light or
    /// dark colours and stops moving for a person who asked for less motion. It goes when the window shows its first frame,
    /// which the window marks on the browser's performance timeline.
    /// </summary>
    private const string PageText = """
        <!DOCTYPE html>
        <html lang="{language}">
        <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1" />
            <meta name="color-scheme" content="light dark" />
            <title>{name}</title>{description}{icons}
            <link rel="manifest" href="manifest.webmanifest" />
            <link rel="modulepreload" href="_framework/dotnet.js" />
            <style>
                html, body { margin: 0; height: 100%; overflow: hidden; background: Canvas; color: CanvasText; font: 16px system-ui, sans-serif; }
                canvas { display: block; width: 100vw; height: 100vh; }
                #hyperpresentation-loading { position: fixed; inset: 0; display: grid; place-content: center; justify-items: center; gap: 16px; }
                #hyperpresentation-loading img { width: 96px; height: 96px; }
                #hyperpresentation-loading i { width: 160px; height: 3px; border-radius: 2px; overflow: hidden; background: color-mix(in srgb, CanvasText 15%, Canvas); }
                #hyperpresentation-loading i::after { content: ""; display: block; width: 40%; height: 100%; background: AccentColor; }
                #hyperpresentation-loading i::after { animation: hyperpresentation-loading 1.2s ease-in-out infinite alternate; }
                @keyframes hyperpresentation-loading { from { transform: translateX(-100%); } to { transform: translateX(250%); } }
                @media (prefers-reduced-motion: reduce) { #hyperpresentation-loading i::after { animation: none; width: 100%; } }
                #hyperpresentation-failure { position: fixed; inset: 0; margin: 0; padding: 16px; overflow: auto; white-space: pre-wrap; }
            </style>
        </head>
        <body>
            <canvas id="{id}"></canvas>
            <div id="hyperpresentation-loading" role="status">{loadingIcon}
                <span>{name}</span>
                <i></i>
            </div>
            <script type="module">
                import { dotnet } from './_framework/dotnet.js';

                const loading = document.getElementById('hyperpresentation-loading');

                // The window marks its first frame on the performance timeline, and the loading screen goes with it.
                new PerformanceObserver((list, watch) => {
                    if (list.getEntriesByName('hyperpresentation-first-frame').length > 0) {
                        loading.remove();
                        watch.disconnect();
                    }
                }).observe({ type: 'mark', buffered: true });

                // A program that cannot start says why in the page, where a person and a test can read it.
                const fail = reason => {
                    const text = document.createElement('pre');
                    text.id = 'hyperpresentation-failure';
                    text.textContent = String(reason && reason.stack ? reason.stack : reason);
                    document.body.replaceChildren(text);
                };
                window.addEventListener('error', event => fail(event.error ?? event.message));
                window.addEventListener('unhandledrejection', event => fail(event.reason));

                // The worker keeps a copy of what the page loads, so the app opens again with no network.
                navigator.serviceWorker?.register('service-worker.js').catch(() => { });
                try {
                    const { runMain } = await dotnet.create();
                    await runMain();
                } catch (reason) {
                    fail(reason);
                }
            </script>
        </body>
        </html>

        """;

    /// <summary>
    /// The worker. It asks the network first and keeps a copy of every answer from the app's own site, and gives the copy back
    /// when the network does not answer. So a person with a network always gets the app as it is now, never an old copy, and a
    /// person without one gets the app as it last loaded.
    /// </summary>
    private const string WorkerText = """
        const kept = {cache};

        self.addEventListener('install', () => self.skipWaiting());

        self.addEventListener('activate', event => event.waitUntil(self.clients.claim()));

        self.addEventListener('fetch', event => {
            const request = event.request;
            if (request.method !== 'GET' || new URL(request.url).origin !== self.location.origin) {
                return;
            }

            event.respondWith((async () => {
                const cache = await caches.open(kept);
                try {
                    const answer = await fetch(request);
                    if (answer.ok) {
                        event.waitUntil(cache.put(request, answer.clone()));
                    }

                    return answer;
                } catch (reason) {
                    // A page is asked for by its folder or by its file, with or without a query, and one copy answers them all.
                    const copy = await cache.match(request, { ignoreSearch: request.mode === 'navigate' });
                    if (copy) {
                        return copy;
                    }

                    throw reason;
                }
            })());
        });

        """;

    /// <summary>Writes the page.</summary>
    /// <param name="app">The description.</param>
    /// <returns>The file's bytes, as UTF-8 with Unix line ends.</returns>
    public static byte[] Page(AppDescription app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var html = HtmlEncoder.Default;
        var hasIcon = app.Icon.Length > 0;
        var icons = $"\n    <link rel=\"icon\" href=\"{WebIcons.Favicon}\" sizes=\"any\" />\n    <link rel=\"apple-touch-icon\" href=\"{WebIcons.AppleTouchIcon}\" />";
        var text = new StringBuilder(PageText)
            .Replace("{language}", html.Encode(app.Languages.Length > 0 ? app.Languages[0] : DefaultLanguage))
            .Replace("{name}", html.Encode(app.Name))
            .Replace("{id}", html.Encode(app.Id))
            .Replace("{description}", app.Description.Length > 0 ? $"\n    <meta name=\"description\" content=\"{html.Encode(app.Description)}\" />" : string.Empty)
            .Replace("{icons}", hasIcon ? icons : string.Empty)
            .Replace("{loadingIcon}", hasIcon ? $"\n        <img src=\"{WebIcons.NameOf(LoadingIcon)}\" alt=\"\" />" : string.Empty)
            .Replace("\r\n", "\n");
        return Encoding.UTF8.GetBytes(text.ToString());
    }

    /// <summary>Writes the worker.</summary>
    /// <param name="app">The description, whose id names the worker's copies so two apps on one site keep theirs apart.</param>
    /// <returns>The file's bytes, as UTF-8 with Unix line ends.</returns>
    public static byte[] Worker(AppDescription app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var name = $"'{JavaScriptEncoder.Default.Encode(app.Id)}'";
        return Encoding.UTF8.GetBytes(WorkerText.Replace("{cache}", name).Replace("\r\n", "\n"));
    }
}
