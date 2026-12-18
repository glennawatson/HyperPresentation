// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Win32;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the data object and drop source a drag of files out of a window hands to the system.</summary>
public sealed class Win32DragTests
{
    /// <summary>The file a test drags.</summary>
    private const string DraggedFile = @"C:\Temp\a.pdf";

    /// <summary>The size of a FORMATETC and of a STGMEDIUM on a 64 bit system.</summary>
    private const int StructureSize = 32;

    /// <summary>The result that says two formats give the same data.</summary>
    private const int SameFormat = 0x00040130;

    /// <summary>The offset of the aspect in a FORMATETC.</summary>
    private const int AspectOffset = 16;

    /// <summary>The offset of the medium kind in a FORMATETC.</summary>
    private const int TymedOffset = 24;

    /// <summary>The offset of the handle in a STGMEDIUM.</summary>
    private const int HandleOffset = 8;

    /// <summary>The key state bit of the left button.</summary>
    private const uint LeftButton = 1;

    /// <summary>Verifies the drag goes on while the button is down, drops when it is let go and is cancelled by Escape.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DropSource_DropsOnReleaseAndCancelsOnEscape()
    {
        var source = new Win32DropSource();

        await Assert.That(source.QueryContinueDrag(0, LeftButton)).IsEqualTo(0);
        await Assert.That(source.QueryContinueDrag(0, 0)).IsEqualTo(Win32DropSource.Drop);
        await Assert.That(source.QueryContinueDrag(1, LeftButton)).IsEqualTo(Win32DropSource.Cancel);
        await Assert.That(source.GiveFeedback(1)).IsGreaterThan(0);
    }

    /// <summary>Verifies the data object gives the file list in the CF_HDROP format and no other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [SupportedOSPlatform("windows")]
    public async Task DataObject_GivesOnlyTheFileList()
    {
        var files = Win32DropFiles.Build([DraggedFile]);
        var data = new Win32DragDataObject(files);
        var format = Marshal.AllocHGlobal(StructureSize);
        var medium = Marshal.AllocHGlobal(StructureSize);
        try
        {
            Marshal.WriteInt64(format, Win32DropFiles.Format);
            Marshal.WriteInt32(format, AspectOffset, 1);
            Marshal.WriteInt32(format, TymedOffset, 1);
            var found = data.QueryGetData(format);
            var given = data.GetData(format, medium);
            var bytes = Win32GlobalMemory.Read(Marshal.ReadIntPtr(medium, HandleOffset));
            _ = Win32GlobalMemory.Free(Marshal.ReadIntPtr(medium, HandleOffset));
            var listed = data.EnumFormatEtc(1, out var enumerator);
            _ = Marshal.Release(enumerator);
            Marshal.WriteInt16(format, 1);
            var refused = data.GetData(format, medium);

            await Assert.That(found).IsEqualTo(0);
            await Assert.That(given).IsEqualTo(0);
            await Assert.That(bytes.AsSpan(0, files.Length).SequenceEqual(files)).IsTrue();
            await Assert.That(listed).IsEqualTo(0);
            await Assert.That(refused).IsLessThan(0);
            await Assert.That(data.SetData(format, medium, 0)).IsLessThan(0);
            await Assert.That(data.DAdvise(format, 0, 0, out _)).IsLessThan(0);
        }
        finally
        {
            Marshal.FreeHGlobal(format);
            Marshal.FreeHGlobal(medium);
        }
    }

    /// <summary>Verifies the canonical format the data object writes is the one asked about, naming no device.</summary>
    [Test]
    [SupportedOSPlatform("windows")]
    public void DataObject_WritesACanonicalFormatWithNoDevice()
    {
        var data = new Win32DragDataObject(Win32DropFiles.Build([DraggedFile]));
        Gen.Long.Array[StructureSize / sizeof(long)].Sample(words => Canonical(data, words), threads: 1);
    }

    /// <summary>Verifies that a canonical format asked for without both structures writes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [SupportedOSPlatform("windows")]
    public async Task DataObject_WithoutBothFormats_WritesNothing()
    {
        var data = new Win32DragDataObject(Win32DropFiles.Build([DraggedFile]));
        var given = Marshal.AllocHGlobal(StructureSize);
        try
        {
            await Assert.That(data.GetCanonicalFormatEtc(0, given)).IsEqualTo(SameFormat);
            await Assert.That(data.GetCanonicalFormatEtc(given, 0)).IsEqualTo(SameFormat);
        }
        finally
        {
            Marshal.FreeHGlobal(given);
        }
    }

    /// <summary>Asks for the canonical form of a format and checks every word of it.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="words">The format asked about.</param>
    /// <returns><see langword="true"/> when the answer is the format with no device.</returns>
    [SupportedOSPlatform("windows")]
    private static bool Canonical(Win32DragDataObject data, long[] words)
    {
        const int deviceWord = 1;
        var format = Marshal.AllocHGlobal(StructureSize);
        var result = Marshal.AllocHGlobal(StructureSize);
        try
        {
            Marshal.Copy(words, 0, format, words.Length);
            var answer = data.GetCanonicalFormatEtc(format, result);
            var written = new long[words.Length];
            Marshal.Copy(result, written, 0, written.Length);

            return answer == SameFormat && written[deviceWord] == 0 && written.Index().All(word => word.Index == deviceWord || word.Item == words[word.Index]);
        }
        finally
        {
            Marshal.FreeHGlobal(format);
            Marshal.FreeHGlobal(result);
        }
    }
}
