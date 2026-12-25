// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace HyperPresentation.Benchmarks.Harness;

/// <summary>Writes what the page sends the tool that opened the browser, as JSON a later reader can check a claim against.</summary>
public static class BenchmarkJson
{
    /// <summary>The reads of the clock that find its step.</summary>
    private const int ClockReads = 64;

    /// <summary>The nanoseconds in a millisecond.</summary>
    private const double MillisecondNanoseconds = 1_000_000;

    /// <summary>Writes the plan and how many benchmarks it found.</summary>
    /// <param name="count">The benchmarks found.</param>
    /// <param name="plan">The plan.</param>
    /// <returns>The JSON.</returns>
    public static string Started(int count, BenchmarkPlan plan) => Write(writer =>
    {
        writer.WriteNumber("benchmarks", count);
        writer.WriteString("filter", plan.Filter);
        writer.WriteNumber("warmupRounds", plan.WarmupRounds);
        writer.WriteNumber("rounds", plan.Rounds);
        writer.WriteNumber("roundMilliseconds", plan.RoundMilliseconds);
    });

    /// <summary>Writes one benchmark's result.</summary>
    /// <param name="result">The result.</param>
    /// <returns>The JSON.</returns>
    public static string Result(BenchmarkResult result) => Write(writer =>
    {
        writer.WriteString("name", result.Name);
        writer.WriteString("parameters", result.Parameters);
        writer.WriteNumber("meanNanoseconds", result.MeanNanoseconds);
        writer.WriteNumber("errorNanoseconds", result.ErrorNanoseconds);
        writer.WriteNumber("deviationNanoseconds", result.DeviationNanoseconds);
        writer.WriteNumber("allocatedBytes", result.AllocatedBytes);
        writer.WriteNumber("firstCallNanoseconds", result.FirstCallNanoseconds);
        writer.WriteNumber("callsEachRound", result.CallsEachRound);
        writer.WriteNumber("rounds", result.Rounds);
        writer.WriteString("problem", result.Problem);
    });

    /// <summary>Writes what the run ended with: the runtime, the step of its clock, and the memory the program and the page hold.</summary>
    /// <param name="pageFacts">What the page knows of itself, as JSON.</param>
    /// <returns>The JSON.</returns>
    public static string Finished(string pageFacts) => Write(writer =>
    {
        var memory = GC.GetGCMemoryInfo();
        writer.WriteString("runtime", RuntimeInformation.FrameworkDescription);
        writer.WriteString("architecture", RuntimeInformation.ProcessArchitecture.ToString());

        // False on a runtime that interprets the program, which is what decides the cost of everything managed.
        writer.WriteBoolean("compilesCode", RuntimeFeature.IsDynamicCodeCompiled);
        writer.WriteNumber("clockStepNanoseconds", ClockStep());
        writer.WriteNumber("managedHeapBytes", GC.GetTotalMemory(true));
        writer.WriteNumber("managedCommittedBytes", memory.TotalCommittedBytes);
        writer.WriteNumber("collectionsGen0", GC.CollectionCount(0));
        writer.WriteNumber("collectionsGen2", GC.CollectionCount(GC.MaxGeneration));
        writer.WritePropertyName("page");
        writer.WriteRawValue(pageFacts);
    });

    /// <summary>Finds the smallest step the clock takes, which bounds how short a round can be and still be timed.</summary>
    /// <returns>The step in nanoseconds.</returns>
    private static double ClockStep()
    {
        var smallest = double.MaxValue;
        var last = Stopwatch.GetTimestamp();
        for (var read = 0; read < ClockReads; read++)
        {
            long next;
            do
            {
                next = Stopwatch.GetTimestamp();
            }
            while (next == last);

            smallest = Math.Min(smallest, Stopwatch.GetElapsedTime(last, next).TotalMilliseconds * MillisecondNanoseconds);
            last = next;
        }

        return smallest;
    }

    /// <summary>Writes one JSON object.</summary>
    /// <param name="members">Writes the object's members.</param>
    /// <returns>The JSON.</returns>
    private static string Write(Action<Utf8JsonWriter> members)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            members(writer);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length);
    }
}
