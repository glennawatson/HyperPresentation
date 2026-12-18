// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if APPKIT_TEST_HOST
// AppKit answers only on the main thread, so the application is made here, before any test can ask for it, and its loop runs
// here while the tests run on the thread pool and end the process.
if (OperatingSystem.IsMacOS())
{
    var application = HyperPresentation.Testing.Cocoa.NSApplication.SharedApplication;

    _ = Task.Run(HyperPresentation.Platform.MacOS.Tests.MacTestRunner.RunAsync);

    application.Run();
}
else
{
    // Off a Mac there is no AppKit to load. The tests skip themselves (see RunOnSystem.cs), so they run here without it.
    await HyperPresentation.Platform.MacOS.Tests.MacTestRunner.RunAsync();
}
#endif
