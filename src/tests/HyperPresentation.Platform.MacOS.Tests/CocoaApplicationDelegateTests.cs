// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing.Cocoa;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>What the application's one delegate does when AppKit calls it, called here through the Objective-C runtime as AppKit calls it.</summary>
public sealed class CocoaApplicationDelegateTests
{
    /// <summary>The longest to wait for a notification that is passed to the main thread.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>Verifies that the delegate is made once and is the application's delegate.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Install_MakesTheOneDelegateOfTheApplication()
    {
        var made = await MainThread.RunAsync(static () =>
        {
            var application = NSApplication.SharedApplication.Object;
            var first = CocoaApplicationDelegate.Install(application);
            var second = CocoaApplicationDelegate.Install(application);
            var current = ObjectiveCMessages.Send(application, CocoaSelectors.Delegate);

            return first is not null && ReferenceEquals(first, second) && ReferenceEquals(first, CocoaApplicationDelegate.OwnerOf(current));
        });

        await Assert.That(made).IsTrue();
    }

    /// <summary>Verifies that files are told as paths and links as text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpenUrls_TellsFilesAsPathsAndLinksAsText()
    {
        var told = await MainThread.RunAsync(static () =>
        {
            var application = NSApplication.SharedApplication.Object;
            var appDelegate = CocoaApplicationDelegate.Install(application)!;
            using var file = NSUrl.CreateFileUrl("/tmp/HyperPresentation Sample.pdf");
            using var link = NSUrl.CreateLink("hyperpresentationsample:page/1");
            using var urls = NSArray.FromNSObjects(file, link);
            List<string[]> heard = [];

            using var subscription = appDelegate.Opened.Subscribe(heard.Add);
            ObjectiveCMessages.SendVoid(ObjectiveCMessages.Send(application, CocoaSelectors.Delegate), CocoaSelectors.ApplicationOpenUrls, application, urls.Object);

            return heard.Count == 1 && heard[0].SequenceEqual(["/tmp/HyperPresentation Sample.pdf", "hyperpresentationsample:page/1"]);
        });

        await Assert.That(told).IsTrue();
    }

    /// <summary>Verifies that a quit with no window open ends the application.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Quit_WithNoWindows_EndsNow()
    {
        var reply = await MainThread.RunAsync(static () =>
        {
            var application = NSApplication.SharedApplication.Object;
            _ = CocoaApplicationDelegate.Install(application);
            return Quit(application);
        });

        await Assert.That(reply).IsEqualTo(CocoaTermination.Now);
    }

    /// <summary>Verifies that a quit asks every window to close the way a person closes it, and ends once they have.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Quit_AsksEveryWindowToClose()
    {
        var asked = await MainThread.RunAsync(static () =>
        {
            var application = NSApplication.SharedApplication.Object;
            var appDelegate = CocoaApplicationDelegate.Install(application)!;
            var first = new ClosingWindow(appDelegate);
            var second = new ClosingWindow(appDelegate);
            appDelegate.AddWindow(first);
            appDelegate.AddWindow(second);

            var reply = Quit(application);
            return reply == CocoaTermination.Now && first.Asked == 1 && second.Asked == 1 && appDelegate.WindowCount == 0;
        });

        await Assert.That(asked).IsTrue();
    }

    /// <summary>Verifies that an app that refuses the ending session is not asked to close its windows, and the quit is cancelled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Quit_RefusedByTheApp_CancelsAndClosesNothing()
    {
        var cancelled = await MainThread.RunAsync(static () =>
        {
            var application = NSApplication.SharedApplication.Object;
            var appDelegate = CocoaApplicationDelegate.Install(application)!;
            var window = new ClosingWindow(appDelegate);
            appDelegate.AddWindow(window);
            using var monitor = new CocoaSystemMonitor(application, static () => { }).Watch(new ObjectiveCRuntimeHolds());
            using var subscription = monitor.Notices.Subscribe(static notice =>
            {
                if (notice.Kind == SystemNoticeKind.SessionEnding)
                {
                    notice.Cancel = true;
                }
            });

            var reply = Quit(application);
            appDelegate.RemoveWindow(window);
            return reply == CocoaTermination.Cancel && window.Asked == 0;
        });

        await Assert.That(cancelled).IsTrue();
    }

    /// <summary>Verifies that a notification posted from another thread reaches the monitor on the main thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScreenChange_FromAnotherThread_IsHandledOnTheMainThread()
    {
        var mainThread = await MainThread.RunAsync(static () => Environment.CurrentManagedThreadId);
        var ran = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var watched = await MainThread.RunAsync(() =>
            new CocoaSystemMonitor(NSApplication.SharedApplication.Object, () => ran.TrySetResult(Environment.CurrentManagedThreadId)).Watch(new ObjectiveCRuntimeHolds()));

        await Task.Run(static () => PostScreenChange());
        var handledOn = await ran.Task.WaitAsync(Patience);
        _ = await MainThread.RunAsync(() =>
        {
            watched.Dispose();
            return 0;
        });

        await Assert.That(handledOn).IsEqualTo(mainThread);
    }

    /// <summary>Sends <c>applicationShouldTerminate:</c> to the application's delegate, as AppKit does.</summary>
    /// <param name="application">The application.</param>
    /// <returns>The reply.</returns>
    private static nuint Quit(ObjectiveCObject application) =>
        (nuint)ObjectiveCMessages.Send(ObjectiveCMessages.Send(application, CocoaSelectors.Delegate), CocoaSelectors.ApplicationShouldTerminate, application).ToPointer();

    /// <summary>Posts the notification that the screens changed, from the calling thread.</summary>
    private static void PostScreenChange()
    {
        var center = ObjectiveCMessages.Send(NativeObjects.Class("NSNotificationCenter"u8), CocoaSelectors.DefaultCenter);
        using NSString name = new("NSApplicationDidChangeScreenParametersNotification");
        ObjectiveCMessages.SendVoid(center, NativeObjects.Selector("postNotificationName:object:"u8), name.Object, ObjectiveCObject.None);
    }

    /// <summary>A window that closes when asked, as an app that has nothing unsaved does.</summary>
    private sealed class ClosingWindow : ICocoaClosable
    {
        /// <summary>The delegate the window is registered with.</summary>
        private readonly CocoaApplicationDelegate _owner;

        /// <summary>Initializes a new instance of the <see cref="ClosingWindow"/> class.</summary>
        /// <param name="owner">The delegate the window is registered with.</param>
        internal ClosingWindow(CocoaApplicationDelegate owner) => _owner = owner;

        /// <summary>Gets how many times the window was asked to close.</summary>
        internal int Asked { get; private set; }

        /// <inheritdoc/>
        public void AskToClose()
        {
            Asked++;
            _owner.RemoveWindow(this);
        }
    }
}
