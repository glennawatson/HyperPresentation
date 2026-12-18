// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Pipes;
using CsCheck;
using HyperPresentation.App.Lifecycle;

using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.App.Tests;

/// <summary>Checks what a launch asks of an app, and the hand over from a second launch.</summary>
public sealed class LaunchTests
{
    /// <summary>The app's id.</summary>
    private const string Id = "org.example.app";

    /// <summary>A file a launch names.</summary>
    private const string Document = "a.txt";

    /// <summary>The most arguments of a fuzzed launch.</summary>
    private const int MostArguments = 5;

    /// <summary>The longest fuzzed argument.</summary>
    private const int LongestArgument = 20;

    /// <summary>An argument longer than one launch may hand over.</summary>
    private const int TooLong = 70_000;

    /// <summary>What a test's own folder starts with.</summary>
    private const string FolderPrefix = "hpinstance";

    /// <summary>The longest a hand over may take before a test fails.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    /// <summary>Verifies links, files and options are told apart.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parse_TellsLinksFilesAndOptionsApart()
    {
        var folder = Path.GetFullPath("work");
        var uri = new Uri(Path.Combine(folder, "b c.txt")).AbsoluteUri;

        var activation = Activation.Parse(["--quiet", Document, uri, "Sample:page/1", "file://[", string.Empty, "bad\0name", "other:x"], ["sample"], folder, false);

        await Assert.That(activation.Links).IsEquivalentTo(["Sample:page/1"]);
        await Assert.That(activation.Files).IsEquivalentTo([Path.Combine(folder, Document), Path.Combine(folder, "b c.txt"), Path.GetFullPath("other:x", folder)]);
        await Assert.That(activation.Arguments).Count().IsEqualTo(activation.Arguments.Count);
        await Assert.That(activation.IsSecondLaunch).IsFalse();
    }

    /// <summary>Fuzzes the parser with any arguments: it never throws, and every link is one of the arguments.</summary>
    [Test]
    [Category("Fuzz")]
    public void Parse_AnyArguments_NeverThrows() =>
        Gen.String[0, LongestArgument].Array[0, MostArguments].Sample(
            static arguments =>
            {
                var activation = Activation.Parse(arguments, ["a"], Path.GetTempPath(), true);
                if (activation.Links.Any(link => !arguments.Contains(link)))
                {
                    throw new InvalidOperationException("a link that was not given");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies bytes that are not arguments are dropped and the next launch is still heard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAsync_AfterBytesThatAreNotArguments_StillHears()
    {
        var folder = Directory.CreateTempSubdirectory(FolderPrefix).FullName;
        using var limit = new CancellationTokenSource(Limit);
        var first = await SingleInstance.StartAsync(Id, [], folder, limit.Token);
        var handed = new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var watching = first!.Launches.SubscribeSafe(arguments => handed.TrySetResult(arguments));

        var pipe = new NamedPipeClientStream(".", SingleInstance.PipeNameOf(folder, Id), PipeDirection.Out, PipeOptions.CurrentUserOnly);
        await using (pipe)
        {
            await pipe.ConnectAsync(limit.Token);
            await pipe.WriteAsync("{"u8.ToArray(), limit.Token);
        }

        _ = await SingleInstance.StartAsync(Id, [Document], folder, limit.Token);

        await Assert.That(await handed.Task.WaitAsync(limit.Token)).IsEquivalentTo([Document]);
        await first.DisposeAsync();
        Directory.Delete(folder, true);
    }

    /// <summary>Verifies a launch that fails with an I/O error part way is dropped, and the next one is still heard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAsync_AfterAHandOverThatFails_StillHears()
    {
        var folder = Directory.CreateTempSubdirectory(FolderPrefix).FullName;
        using var limit = new CancellationTokenSource(Limit);
        var first = await SingleInstance.StartAsync(Id, [], folder, limit.Token);
        var handed = new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var launches = 0;
        using var watching = first!.Launches.Subscribe(arguments =>
        {
            if (Interlocked.Increment(ref launches) == 1)
            {
                throw new IOException("The other launch ended part way.");
            }

            _ = handed.TrySetResult(arguments);
        });

        _ = await SingleInstance.StartAsync(Id, [], folder, limit.Token);
        _ = await SingleInstance.StartAsync(Id, [Document], folder, limit.Token);

        await Assert.That(await handed.Task.WaitAsync(limit.Token)).IsEquivalentTo([Document]);
        await first.DisposeAsync();
        Directory.Delete(folder, true);
    }

    /// <summary>Verifies an instance ended by the launch it is hearing of stops listening.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposeAsync_WhileHearingALaunch_Ends()
    {
        var folder = Directory.CreateTempSubdirectory(FolderPrefix).FullName;
        using var limit = new CancellationTokenSource(Limit);
        var first = await SingleInstance.StartAsync(Id, [], folder, limit.Token);
        var ending = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var watching = first!.Launches.SubscribeSafe(_ => ending.TrySetResult(first.DisposeAsync().AsTask()));

        _ = await SingleInstance.StartAsync(Id, [Document], folder, limit.Token);
        await (await ending.Task.WaitAsync(limit.Token)).WaitAsync(limit.Token);

        var after = await SingleInstance.StartAsync(Id, [], folder, limit.Token);
        await Assert.That(after).IsNotNull();
        await after!.DisposeAsync();
        Directory.Delete(folder, true);
    }

    /// <summary>Verifies a second launch hands its arguments to the first, and a launch after the first ended takes its place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartAsync_ASecondLaunch_HandsItsArgumentsOver()
    {
        var folder = Directory.CreateTempSubdirectory(FolderPrefix).FullName;
        using var limit = new CancellationTokenSource(Limit);
        var first = await SingleInstance.StartAsync(Id, [], folder, limit.Token);
        var handed = new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var watching = first!.Launches.SubscribeSafe(arguments => handed.TrySetResult(arguments));

        try
        {
            _ = await SingleInstance.StartAsync(Id, [new string('x', TooLong)], folder, limit.Token);
        }
        catch (IOException)
        {
            // The running launch stops reading what is too long.
        }

        var second = await SingleInstance.StartAsync(Id, [Document, "b"], folder, limit.Token);
        var received = await handed.Task.WaitAsync(limit.Token);
        await first.DisposeAsync();
        var after = await SingleInstance.StartAsync(Id, [], folder, limit.Token);

        await Assert.That(second).IsNull();
        await Assert.That(received).IsEquivalentTo([Document, "b"]);
        await Assert.That(after).IsNotNull();
        await after!.DisposeAsync();
        Directory.Delete(folder, true);
    }
}
