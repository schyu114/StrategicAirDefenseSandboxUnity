using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.Profiling;
using UnityEditorInternal;

namespace StrategicAirDefenseSandbox.Unity.Editor
{
    /// <summary>Headless offline inspection for Unity Player Profiler .raw captures.</summary>
    public static class ProfilerRawAudit
    {
        public static void Analyze()
        {
            var rawPath = ReadArgument("-profileInput");
            var csvPath = ReadArgument("-profileCsvOutput");
            var summaryPath = ReadArgument("-profileSummaryOutput");
            var hotspotCsvPath = ReadArgument("-profileHotspotsOutput");
            var callstackCsvPath = ReadArgument("-profileCallstackHotspotsOutput");
            var callstackResolutionCsvPath = ReadArgument("-profileCallstackResolutionOutput");
            var managedCallstackCsvPath = ReadArgument("-profileManagedCallstackHotspotsOutput");
            var timingCsvPath = ReadArgument("-profileTimingOutput");
            if (string.IsNullOrWhiteSpace(rawPath) || !File.Exists(rawPath))
                throw new InvalidOperationException("缺少有效的 -profileInput .raw 文件路径。");
            if (string.IsNullOrWhiteSpace(csvPath) || string.IsNullOrWhiteSpace(summaryPath))
                throw new InvalidOperationException("需要 -profileCsvOutput 与 -profileSummaryOutput 输出路径。");

            if (!ProfilerDriver.LoadProfile(rawPath, false))
                throw new InvalidOperationException("Unity Profiler 无法载入指定 .raw 文件。");

            var firstFrame = ProfilerDriver.firstFrameIndex;
            var lastFrame = ProfilerDriver.lastFrameIndex;
            if (firstFrame < 0 || lastFrame < firstFrame)
                throw new InvalidOperationException($"Profiler 文件未提供有效帧索引（first={firstFrame}, last={lastFrame}）。");
            var timingStartFrame = firstFrame;
            var timingStartArgument = ReadArgument("-profileTimingStartFrame");
            if (!string.IsNullOrWhiteSpace(timingStartArgument)
                && (!int.TryParse(timingStartArgument, NumberStyles.Integer, CultureInfo.InvariantCulture, out timingStartFrame)
                    || timingStartFrame < firstFrame
                    || timingStartFrame > lastFrame))
                throw new InvalidOperationException($"Profiler timing 起始帧必须在 {firstFrame}..{lastFrame} 范围内。");
            var managedCallstackStartFrame = firstFrame;
            var managedCallstackStartArgument = ReadArgument("-profileManagedCallstackStartFrame");
            if (!string.IsNullOrWhiteSpace(managedCallstackStartArgument)
                && (!int.TryParse(managedCallstackStartArgument, NumberStyles.Integer, CultureInfo.InvariantCulture, out managedCallstackStartFrame)
                    || managedCallstackStartFrame < firstFrame
                    || managedCallstackStartFrame > lastFrame))
                throw new InvalidOperationException($"Profiler managed-callstack 起始帧必须在 {firstFrame}..{lastFrame} 范围内。");
            var managedCallstackEndFrame = lastFrame;
            var managedCallstackEndArgument = ReadArgument("-profileManagedCallstackEndFrame");
            if (!string.IsNullOrWhiteSpace(managedCallstackEndArgument)
                && (!int.TryParse(managedCallstackEndArgument, NumberStyles.Integer, CultureInfo.InvariantCulture, out managedCallstackEndFrame)
                    || managedCallstackEndFrame < firstFrame
                    || managedCallstackEndFrame > lastFrame))
                throw new InvalidOperationException($"Profiler managed-callstack 结束帧必须在 {firstFrame}..{lastFrame} 范围内。");
            if (managedCallstackStartFrame > managedCallstackEndFrame)
                throw new InvalidOperationException("Profiler managed-callstack 帧范围的起始帧不能晚于结束帧。");

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(csvPath))!);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(summaryPath))!);
            if (!string.IsNullOrWhiteSpace(hotspotCsvPath))
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(hotspotCsvPath))!);
            if (!string.IsNullOrWhiteSpace(callstackCsvPath))
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(callstackCsvPath))!);
            if (!string.IsNullOrWhiteSpace(callstackResolutionCsvPath))
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(callstackResolutionCsvPath))!);
            if (!string.IsNullOrWhiteSpace(managedCallstackCsvPath))
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(managedCallstackCsvPath))!);
            if (!string.IsNullOrWhiteSpace(timingCsvPath))
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(timingCsvPath))!);
            var frameCount = 0;
            var validThreadCount = 0;
            long totalSamples = 0;
            long gcAllocationMarkers = 0;
            long gcAllocationBytes = 0;
            long hotspotAllocationMarkers = 0;
            long hotspotAllocationBytes = 0;
            long allocationPathOverflowMarkers = 0;
            long callstackAllocationMarkers = 0;
            long callstackAllocationBytes = 0;
            long callstackPathOverflowMarkers = 0;
            long allocationsWithoutCallstack = 0;
            long callstackInstructionPointerCount = 0;
            long resolvedCallstackInstructionPointerCount = 0;
            long unresolvedCallstackInstructionPointerCount = 0;
            long resolvedCallstackFramesAfterFirstEight = 0;
            long callstackSamplesWithResolvedFrame = 0;
            var maximumCallstackDepth = 0;
            var callstackResolutionByDepth = new SortedDictionary<int, CallstackResolutionStats>();
            var managedCallstackPaths = new Dictionary<string, ManagedCallstackStats>(StringComparer.Ordinal);
            long managedCallstackAllocationMarkers = 0;
            long managedCallstackAllocationBytes = 0;
            long managedCallstackEligibleMarkers = 0;
            long managedCallstackEligibleBytes = 0;
            long managedCallstackPathOverflowMarkers = 0;
            long managedCallstackPathOverflowBytes = 0;
            var threadNames = new HashSet<string>(StringComparer.Ordinal);
            var mainThreadFrameMilliseconds = new List<float>();
            var timingByThreadAndSample = string.IsNullOrWhiteSpace(timingCsvPath)
                ? null
                : new Dictionary<(int ThreadIndex, string Group, string Thread, string Marker), TimingStats>();

            using var hotspotWriter = string.IsNullOrWhiteSpace(hotspotCsvPath)
                ? null
                : new StreamWriter(hotspotCsvPath, false, new UTF8Encoding(false));
            hotspotWriter?.WriteLine("frame,threadIndex,threadGroup,threadName,rank,allocationMarkers,allocatedBytes,parentPath");
            using var callstackWriter = string.IsNullOrWhiteSpace(callstackCsvPath)
                ? null
                : new StreamWriter(callstackCsvPath, false, new UTF8Encoding(false));
            callstackWriter?.WriteLine("frame,threadIndex,threadGroup,threadName,rank,allocationMarkers,allocatedBytes,stack0,stack1,stack2,stack3,stack4,stack5,stack6,stack7");
            using var callstackResolutionWriter = string.IsNullOrWhiteSpace(callstackResolutionCsvPath)
                ? null
                : new StreamWriter(callstackResolutionCsvPath, false, new UTF8Encoding(false));
            using var managedCallstackWriter = string.IsNullOrWhiteSpace(managedCallstackCsvPath)
                ? null
                : new StreamWriter(managedCallstackCsvPath, false, new UTF8Encoding(false));
            managedCallstackWriter?.WriteLine("rank,allocationMarkers,allocatedBytes,resolvedFrameCountTotal,managedCallstack");
            using var timingWriter = string.IsNullOrWhiteSpace(timingCsvPath)
                ? null
                : new StreamWriter(timingCsvPath, false, new UTF8Encoding(false));
            var resolvedMethods = new Dictionary<ulong, string>();

            using (var writer = new StreamWriter(csvPath, false, new UTF8Encoding(false)))
            {
                writer.WriteLine("frame,threadIndex,threadGroup,threadName,frameTimeMs,fps,sampleCount,gcAllocMarkers,gcAllocBytes");
                var frame = firstFrame;
                for (var guard = 0; guard < 100_000; guard++)
                {
                    frameCount++;
                    var foundThread = false;
                    for (var threadIndex = 0; threadIndex < 256; threadIndex++)
                    {
                        using var data = ProfilerDriver.GetRawFrameDataView(frame, threadIndex);
                        if (data == null || !data.valid)
                            break;

                        foundThread = true;
                        validThreadCount++;
                        totalSamples += data.sampleCount;
                        var group = data.threadGroupName ?? string.Empty;
                        var name = data.threadName ?? string.Empty;
                        threadNames.Add(group + "/" + name);
                        var frameGcMarkers = 0;
                        long frameGcBytes = 0;
                        var gcAllocMarkerId = data.GetMarkerId("GC.Alloc");
                        var allocationPaths = hotspotWriter == null
                            ? null
                            : new Dictionary<(int Parent0, int Parent1, int Parent2), AllocationStats>();
                        var sampleParents = hotspotWriter == null && timingWriter == null ? null : new List<SampleParent>(64);
                        var callstackPaths = callstackWriter == null
                            ? null
                            : new Dictionary<(ulong Frame0, ulong Frame1, ulong Frame2, ulong Frame3, ulong Frame4, ulong Frame5, ulong Frame6, ulong Frame7), AllocationStats>();
                        var callstack = callstackWriter == null && managedCallstackWriter == null
                            ? null
                            : new List<ulong>(32);
                        long frameHotspotOverflowMarkers = 0;
                        long frameHotspotOverflowBytes = 0;
                        long frameCallstackOverflowMarkers = 0;
                        long frameCallstackOverflowBytes = 0;
                        long frameAllocationsWithoutCallstack = 0;
                        var collectSampleTiming = timingWriter != null && frame >= timingStartFrame;
                        for (var sampleIndex = 0; sampleIndex < data.sampleCount; sampleIndex++)
                        {
                            while (sampleParents != null
                                && sampleParents.Count > 0
                                && sampleParents[sampleParents.Count - 1].RemainingChildren == 0)
                            {
                                var completed = sampleParents[sampleParents.Count - 1];
                                sampleParents.RemoveAt(sampleParents.Count - 1);
                                if (collectSampleTiming)
                                    AddSampleSelfTime(timingByThreadAndSample!, threadIndex, group, name, completed.MarkerName,
                                        completed.InclusiveTimeMs, completed.DirectChildrenTimeMs);
                            }

                            var sampleMarkerId = data.GetSampleMarkerId(sampleIndex);
                            if (gcAllocMarkerId != FrameDataView.invalidMarkerId && sampleMarkerId == gcAllocMarkerId)
                            {
                                frameGcMarkers++;
                                var allocationBytes = data.GetSampleMetadataCount(sampleIndex) > 0
                                    ? data.GetSampleMetadataAsLong(sampleIndex, 0)
                                    : 0L;
                                frameGcBytes += allocationBytes;

                                if (allocationPaths != null && sampleParents != null)
                                {
                                    hotspotAllocationMarkers++;
                                    hotspotAllocationBytes += allocationBytes;
                                    var path = GetParentPath(sampleParents);
                                    if (allocationPaths.TryGetValue(path, out var stats))
                                    {
                                        stats.MarkerCount++;
                                        stats.Bytes += allocationBytes;
                                        allocationPaths[path] = stats;
                                    }
                                    else if (allocationPaths.Count < MaximumAllocationPathsPerThreadFrame)
                                    {
                                        allocationPaths.Add(path, new AllocationStats { MarkerCount = 1, Bytes = allocationBytes });
                                    }
                                    else
                                    {
                                        frameHotspotOverflowMarkers++;
                                        frameHotspotOverflowBytes += allocationBytes;
                                    }
                                }

                                if (callstack != null && (callstackPaths != null || managedCallstackWriter != null))
                                {
                                    callstack.Clear();
                                    data.GetSampleCallstack(sampleIndex, callstack);
                                    if (callstack.Count == 0)
                                    {
                                        if (callstackWriter != null || managedCallstackWriter != null)
                                            frameAllocationsWithoutCallstack++;
                                    }
                                    else
                                    {
                                        callstackAllocationMarkers++;
                                        callstackAllocationBytes += allocationBytes;
                                        var sampleHasResolvedFrame = false;
                                        var collectManagedCallstack = managedCallstackWriter != null
                                            && frame >= managedCallstackStartFrame
                                            && frame <= managedCallstackEndFrame;
                                        var managedFrames = collectManagedCallstack ? new List<string>(MaximumManagedCallstackFrames) : null;
                                        maximumCallstackDepth = Math.Max(maximumCallstackDepth, callstack.Count);
                                        for (var depth = 0; depth < callstack.Count; depth++)
                                        {
                                            var method = ResolveMethod(data, callstack[depth], resolvedMethods);
                                            var resolved = !string.IsNullOrEmpty(method)
                                                && !method.StartsWith("<unresolved:", StringComparison.Ordinal);
                                            callstackInstructionPointerCount++;
                                            if (resolved)
                                            {
                                                resolvedCallstackInstructionPointerCount++;
                                                sampleHasResolvedFrame = true;
                                                if (depth >= 8)
                                                    resolvedCallstackFramesAfterFirstEight++;
                                                if (managedFrames != null && managedFrames.Count < MaximumManagedCallstackFrames)
                                                    managedFrames.Add(method);
                                            }
                                            else
                                            {
                                                unresolvedCallstackInstructionPointerCount++;
                                            }

                                            callstackResolutionByDepth.TryGetValue(depth, out var depthStats);
                                            depthStats.SampleCount++;
                                            if (resolved)
                                                depthStats.ResolvedFrameCount++;
                                            else
                                                depthStats.UnresolvedFrameCount++;
                                            callstackResolutionByDepth[depth] = depthStats;
                                        }
                                        if (sampleHasResolvedFrame)
                                            callstackSamplesWithResolvedFrame++;
                                        if (collectManagedCallstack)
                                        {
                                            managedCallstackEligibleMarkers++;
                                            managedCallstackEligibleBytes += allocationBytes;
                                            managedCallstackAllocationMarkers++;
                                            managedCallstackAllocationBytes += allocationBytes;
                                            var managedStack = managedFrames!.Count == 0
                                                ? "<no resolved methods>"
                                                : string.Join(" -> ", managedFrames);
                                            if (managedCallstackPaths.TryGetValue(managedStack, out var managedStats))
                                            {
                                                managedStats.MarkerCount++;
                                                managedStats.Bytes += allocationBytes;
                                                managedStats.ResolvedFrameCountTotal += managedFrames.Count;
                                                managedCallstackPaths[managedStack] = managedStats;
                                            }
                                            else if (managedCallstackPaths.Count < MaximumManagedCallstackPaths - 1)
                                            {
                                                managedCallstackPaths.Add(managedStack, new ManagedCallstackStats
                                                {
                                                    MarkerCount = 1,
                                                    Bytes = allocationBytes,
                                                    ResolvedFrameCountTotal = managedFrames.Count
                                                });
                                            }
                                            else
                                            {
                                                managedCallstackPathOverflowMarkers++;
                                                managedCallstackPathOverflowBytes += allocationBytes;
                                            }
                                        }

                                        if (callstackPaths != null)
                                        {
                                            var stack = GetCallstackKey(callstack);
                                            if (callstackPaths.TryGetValue(stack, out var stackStats))
                                            {
                                                stackStats.MarkerCount++;
                                                stackStats.Bytes += allocationBytes;
                                                callstackPaths[stack] = stackStats;
                                            }
                                            else if (callstackPaths.Count < MaximumAllocationPathsPerThreadFrame)
                                            {
                                                callstackPaths.Add(stack, new AllocationStats { MarkerCount = 1, Bytes = allocationBytes });
                                            }
                                            else
                                            {
                                                frameCallstackOverflowMarkers++;
                                                frameCallstackOverflowBytes += allocationBytes;
                                            }
                                        }
                                    }
                                }
                            }

                            if (sampleParents != null)
                            {
                                var childCount = data.GetSampleChildrenCount(sampleIndex);
                                if (childCount < 0)
                                    throw new InvalidOperationException($"Profiler 样本包含负子节点计数（frame={frame}, thread={threadIndex}, sample={sampleIndex}, children={childCount}）。");
                                var sampleTimeMs = collectSampleTiming ? data.GetSampleTimeMs(sampleIndex) : 0.0;

                                if (sampleParents.Count > 0)
                                {
                                    var parentIndex = sampleParents.Count - 1;
                                    var parent = sampleParents[parentIndex];
                                    if (parent.RemainingChildren <= 0)
                                        throw new InvalidOperationException($"Profiler 原始样本层级失配（frame={frame}, thread={threadIndex}, sample={sampleIndex}）。");
                                    parent.RemainingChildren--;
                                    if (collectSampleTiming)
                                        parent.DirectChildrenTimeMs += sampleTimeMs;
                                    sampleParents[parentIndex] = parent;
                                }

                                var sampleName = timingWriter == null ? string.Empty : data.GetSampleName(sampleIndex);
                                if (childCount > 0)
                                    sampleParents.Add(new SampleParent(sampleMarkerId, childCount, sampleName, sampleTimeMs));
                                else if (collectSampleTiming)
                                    AddSampleSelfTime(timingByThreadAndSample!, threadIndex, group, name, sampleName, sampleTimeMs, 0.0);
                            }
                        }

                        if (sampleParents != null)
                        {
                            while (sampleParents.Count > 0 && sampleParents[sampleParents.Count - 1].RemainingChildren == 0)
                            {
                                var completed = sampleParents[sampleParents.Count - 1];
                                sampleParents.RemoveAt(sampleParents.Count - 1);
                                if (collectSampleTiming)
                                    AddSampleSelfTime(timingByThreadAndSample!, threadIndex, group, name, completed.MarkerName,
                                        completed.InclusiveTimeMs, completed.DirectChildrenTimeMs);
                            }
                            if (sampleParents.Count > 0)
                                throw new InvalidOperationException($"Profiler 原始样本树在帧/线程结束时仍有未读取子节点（frame={frame}, thread={threadIndex}）。");
                            if (hotspotWriter != null)
                            {
                                WriteAllocationPathRows(hotspotWriter, data, frame, threadIndex, group, name, allocationPaths!);
                                if (frameHotspotOverflowMarkers > 0)
                                {
                                    WriteAllocationPathRow(hotspotWriter, frame, threadIndex, group, name,
                                        allocationPaths!.Count + 1, frameHotspotOverflowMarkers, frameHotspotOverflowBytes,
                                        "<allocation path bucket cap>");
                                }
                                allocationPathOverflowMarkers += frameHotspotOverflowMarkers;
                            }
                        }
                        if (callstackWriter != null || managedCallstackWriter != null)
                        {
                            if (callstackPaths != null)
                            {
                                WriteCallstackRows(callstackWriter!, data, frame, threadIndex, group, name, callstackPaths, resolvedMethods);
                                if (frameCallstackOverflowMarkers > 0)
                                {
                                    WriteCallstackRow(callstackWriter!, frame, threadIndex, group, name,
                                        callstackPaths.Count + 1, frameCallstackOverflowMarkers, frameCallstackOverflowBytes,
                                        string.Empty, "<path bucket cap>", string.Empty, string.Empty,
                                        string.Empty, string.Empty, string.Empty, string.Empty);
                                }
                                callstackPathOverflowMarkers += frameCallstackOverflowMarkers;
                            }
                            allocationsWithoutCallstack += frameAllocationsWithoutCallstack;
                        }

                        gcAllocationMarkers += frameGcMarkers;
                        gcAllocationBytes += frameGcBytes;
                        if (group.IndexOf("Main", StringComparison.OrdinalIgnoreCase) >= 0
                            || name.IndexOf("Main Thread", StringComparison.OrdinalIgnoreCase) >= 0)
                            mainThreadFrameMilliseconds.Add(data.frameTimeMs);

                        writer.Write(frame.ToString(CultureInfo.InvariantCulture));
                        writer.Write(',');
                        writer.Write(threadIndex.ToString(CultureInfo.InvariantCulture));
                        writer.Write(',');
                        WriteCsv(writer, group);
                        writer.Write(',');
                        WriteCsv(writer, name);
                        writer.Write(',');
                        writer.Write(data.frameTimeMs.ToString("R", CultureInfo.InvariantCulture));
                        writer.Write(',');
                        writer.Write(data.frameFps.ToString("R", CultureInfo.InvariantCulture));
                        writer.Write(',');
                        writer.Write(data.sampleCount.ToString(CultureInfo.InvariantCulture));
                        writer.Write(',');
                        writer.Write(frameGcMarkers.ToString(CultureInfo.InvariantCulture));
                        writer.Write(',');
                        writer.WriteLine(frameGcBytes.ToString(CultureInfo.InvariantCulture));
                    }

                    if (!foundThread || frame >= lastFrame)
                        break;
                    var nextFrame = ProfilerDriver.GetNextFrameIndex(frame);
                    if (nextFrame <= frame || nextFrame > lastFrame)
                        break;
                    frame = nextFrame;
                }
            }

            if (frameCount <= 0 || validThreadCount <= 0 || totalSamples <= 0)
                throw new InvalidOperationException($"Profiler .raw 文件没有可读线程样本（frames={frameCount}, threads={validThreadCount}, samples={totalSamples}）。");
            if (hotspotWriter != null
                && (hotspotAllocationMarkers != gcAllocationMarkers || hotspotAllocationBytes != gcAllocationBytes))
            {
                throw new InvalidOperationException($"GC.Alloc 路径汇总未守恒：原始={gcAllocationMarkers}/{gcAllocationBytes}，路径={hotspotAllocationMarkers}/{hotspotAllocationBytes}。");
            }
            if (managedCallstackWriter != null
                && (managedCallstackAllocationMarkers != managedCallstackEligibleMarkers
                    || managedCallstackAllocationBytes != managedCallstackEligibleBytes))
            {
                throw new InvalidOperationException($"托管调用栈分组未守恒：符合帧范围={managedCallstackEligibleMarkers}/{managedCallstackEligibleBytes}，分组={managedCallstackAllocationMarkers}/{managedCallstackAllocationBytes}。");
            }
            if (timingWriter != null)
                WriteTimingRows(timingWriter, timingByThreadAndSample!);
            if (callstackResolutionWriter != null)
                WriteCallstackResolutionRows(callstackResolutionWriter, callstackResolutionByDepth);
            if (managedCallstackWriter != null)
                WriteManagedCallstackRows(managedCallstackWriter, managedCallstackPaths, managedCallstackPathOverflowMarkers, managedCallstackPathOverflowBytes);

            var mainAverage = mainThreadFrameMilliseconds.Count == 0
                ? double.NaN
                : Average(mainThreadFrameMilliseconds);
            var mainMaximum = mainThreadFrameMilliseconds.Count == 0
                ? double.NaN
                : Maximum(mainThreadFrameMilliseconds);
            var summary = string.Join(Environment.NewLine, new[]
            {
                "UNITY PROFILER RAW AUDIT PASSED",
                "input=" + Path.GetFullPath(rawPath),
                "frameCsv=" + Path.GetFullPath(csvPath),
                "firstFrame=" + firstFrame.ToString(CultureInfo.InvariantCulture),
                "lastFrame=" + lastFrame.ToString(CultureInfo.InvariantCulture),
                "framesRead=" + frameCount.ToString(CultureInfo.InvariantCulture),
                "validThreadFrameRecords=" + validThreadCount.ToString(CultureInfo.InvariantCulture),
                "distinctThreads=" + threadNames.Count.ToString(CultureInfo.InvariantCulture),
                "totalSamples=" + totalSamples.ToString(CultureInfo.InvariantCulture),
                "gcAllocMarkerCount=" + gcAllocationMarkers.ToString(CultureInfo.InvariantCulture),
                "gcAllocBytes=" + gcAllocationBytes.ToString(CultureInfo.InvariantCulture),
                "gcAllocMiB=" + (gcAllocationBytes / 1048576d).ToString("0.###", CultureInfo.InvariantCulture),
                "allocationPathCsv=" + (hotspotWriter == null ? "disabled" : Path.GetFullPath(hotspotCsvPath)),
                "allocationPathMarkers=" + hotspotAllocationMarkers.ToString(CultureInfo.InvariantCulture),
                "allocationPathBytes=" + hotspotAllocationBytes.ToString(CultureInfo.InvariantCulture),
                "allocationPathOverflowMarkers=" + allocationPathOverflowMarkers.ToString(CultureInfo.InvariantCulture),
                "callstackPathCsv=" + (callstackWriter == null ? "disabled" : Path.GetFullPath(callstackCsvPath)),
                "callstackAllocationMarkers=" + callstackAllocationMarkers.ToString(CultureInfo.InvariantCulture),
                "callstackAllocationBytes=" + callstackAllocationBytes.ToString(CultureInfo.InvariantCulture),
                "callstackPathOverflowMarkers=" + callstackPathOverflowMarkers.ToString(CultureInfo.InvariantCulture),
                "allocationsWithoutCallstack=" + allocationsWithoutCallstack.ToString(CultureInfo.InvariantCulture),
                "callstackInstructionPointerCount=" + callstackInstructionPointerCount.ToString(CultureInfo.InvariantCulture),
                "resolvedCallstackInstructionPointerCount=" + resolvedCallstackInstructionPointerCount.ToString(CultureInfo.InvariantCulture),
                "unresolvedCallstackInstructionPointerCount=" + unresolvedCallstackInstructionPointerCount.ToString(CultureInfo.InvariantCulture),
                "resolvedCallstackFramesAfterFirstEight=" + resolvedCallstackFramesAfterFirstEight.ToString(CultureInfo.InvariantCulture),
                "callstackSamplesWithResolvedFrame=" + callstackSamplesWithResolvedFrame.ToString(CultureInfo.InvariantCulture),
                "maximumCallstackDepth=" + maximumCallstackDepth.ToString(CultureInfo.InvariantCulture),
                "callstackResolutionCsv=" + (callstackResolutionWriter == null ? "disabled" : Path.GetFullPath(callstackResolutionCsvPath)),
                "managedCallstackCsv=" + (managedCallstackWriter == null ? "disabled" : Path.GetFullPath(managedCallstackCsvPath)),
                "managedCallstackStartFrame=" + (managedCallstackWriter == null ? "disabled" : managedCallstackStartFrame.ToString(CultureInfo.InvariantCulture)),
                "managedCallstackEndFrame=" + (managedCallstackWriter == null ? "disabled" : managedCallstackEndFrame.ToString(CultureInfo.InvariantCulture)),
                "managedCallstackEligibleMarkers=" + managedCallstackEligibleMarkers.ToString(CultureInfo.InvariantCulture),
                "managedCallstackEligibleBytes=" + managedCallstackEligibleBytes.ToString(CultureInfo.InvariantCulture),
                "managedCallstackAllocationMarkers=" + managedCallstackAllocationMarkers.ToString(CultureInfo.InvariantCulture),
                "managedCallstackAllocationBytes=" + managedCallstackAllocationBytes.ToString(CultureInfo.InvariantCulture),
                "managedCallstackPathCount=" + (managedCallstackWriter == null ? "disabled" : managedCallstackPaths.Count.ToString(CultureInfo.InvariantCulture)),
                "managedCallstackPathOverflowMarkers=" + managedCallstackPathOverflowMarkers.ToString(CultureInfo.InvariantCulture),
                "timingCsv=" + (timingWriter == null ? "disabled" : Path.GetFullPath(timingCsvPath)),
                "timingStartFrame=" + (timingWriter == null ? "disabled" : timingStartFrame.ToString(CultureInfo.InvariantCulture)),
                "timingThreadMarkerPairs=" + (timingByThreadAndSample?.Count.ToString(CultureInfo.InvariantCulture) ?? "disabled"),
                "timingTotalSelfMs=" + (timingByThreadAndSample == null ? "disabled" : timingByThreadAndSample.Values.Sum(value => value.TotalSelfTimeMs).ToString("0.###", CultureInfo.InvariantCulture)),
                "mainThreadFrameRecords=" + mainThreadFrameMilliseconds.Count.ToString(CultureInfo.InvariantCulture),
                "mainThreadMeanFrameMs=" + mainAverage.ToString("0.###", CultureInfo.InvariantCulture),
                "mainThreadMaxFrameMs=" + mainMaximum.ToString("0.###", CultureInfo.InvariantCulture),
                "threadNames=" + string.Join(";", threadNames)
            });
            File.WriteAllText(summaryPath, summary + Environment.NewLine, new UTF8Encoding(false));
            UnityEngine.Debug.Log(summary);
        }

        private const int MaximumAllocationPathsPerThreadFrame = 20000;
        private const int MaximumReportedAllocationPathsPerThreadFrame = 32;
        private const int MaximumManagedCallstackFrames = 8;
        private const int MaximumManagedCallstackPaths = 50000;

        private struct SampleParent
        {
            public SampleParent(int markerId, int remainingChildren, string markerName, double inclusiveTimeMs)
            {
                MarkerId = markerId;
                RemainingChildren = remainingChildren;
                MarkerName = markerName;
                InclusiveTimeMs = inclusiveTimeMs;
                DirectChildrenTimeMs = 0.0;
            }

            public int MarkerId;
            public int RemainingChildren;
            public string MarkerName;
            public double InclusiveTimeMs;
            public double DirectChildrenTimeMs;
        }

        private struct AllocationStats
        {
            public long MarkerCount;
            public long Bytes;
        }

        private struct CallstackResolutionStats
        {
            public long SampleCount;
            public long ResolvedFrameCount;
            public long UnresolvedFrameCount;
        }

        private struct ManagedCallstackStats
        {
            public long MarkerCount;
            public long Bytes;
            public long ResolvedFrameCountTotal;
        }

        private struct TimingStats
        {
            public long SampleCount;
            public double TotalInclusiveTimeMs;
            public double MaxInclusiveTimeMs;
            public double TotalSelfTimeMs;
            public double MaxSelfTimeMs;
        }

        private static void AddSampleSelfTime(
            Dictionary<(int ThreadIndex, string Group, string Thread, string Marker), TimingStats> timingByThreadAndSample,
            int threadIndex,
            string threadGroup,
            string threadName,
            string sampleName,
            double inclusiveTimeMs,
            double directChildrenTimeMs)
        {
            if (string.IsNullOrEmpty(sampleName))
                return;
            var selfTimeMs = Math.Max(0.0, inclusiveTimeMs - directChildrenTimeMs);
            var key = (threadIndex, threadGroup, threadName, sampleName);
            timingByThreadAndSample.TryGetValue(key, out var stats);
            stats.SampleCount++;
            stats.TotalInclusiveTimeMs += inclusiveTimeMs;
            stats.MaxInclusiveTimeMs = Math.Max(stats.MaxInclusiveTimeMs, inclusiveTimeMs);
            stats.TotalSelfTimeMs += selfTimeMs;
            stats.MaxSelfTimeMs = Math.Max(stats.MaxSelfTimeMs, selfTimeMs);
            timingByThreadAndSample[key] = stats;
        }

        private static void WriteCallstackResolutionRows(
            TextWriter writer,
            SortedDictionary<int, CallstackResolutionStats> statsByDepth)
        {
            writer.WriteLine("depth,sampleCount,resolvedFrameCount,unresolvedFrameCount");
            foreach (var pair in statsByDepth)
            {
                writer.Write(pair.Key.ToString(CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.Write(pair.Value.SampleCount.ToString(CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.Write(pair.Value.ResolvedFrameCount.ToString(CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.WriteLine(pair.Value.UnresolvedFrameCount.ToString(CultureInfo.InvariantCulture));
            }
        }

        private static void WriteTimingRows(
            TextWriter writer,
            Dictionary<(int ThreadIndex, string Group, string Thread, string Marker), TimingStats> timingByThreadAndSample)
        {
            writer.WriteLine("rank,threadIndex,threadGroup,threadName,sampleName,sampleCount,totalInclusiveTimeMs,maxInclusiveTimeMs,totalSelfTimeMs,maxSelfTimeMs");
            var rows = new List<KeyValuePair<(int ThreadIndex, string Group, string Thread, string Marker), TimingStats>>(timingByThreadAndSample);
            rows.Sort((left, right) => right.Value.TotalSelfTimeMs.CompareTo(left.Value.TotalSelfTimeMs));
            for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                writer.Write((rowIndex + 1).ToString(CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.Write(rows[rowIndex].Key.ThreadIndex.ToString(CultureInfo.InvariantCulture));
                writer.Write(',');
                WriteCsv(writer, rows[rowIndex].Key.Group);
                writer.Write(',');
                WriteCsv(writer, rows[rowIndex].Key.Thread);
                writer.Write(',');
                WriteCsv(writer, rows[rowIndex].Key.Marker);
                writer.Write(',');
                writer.Write(rows[rowIndex].Value.SampleCount.ToString(CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.Write(rows[rowIndex].Value.TotalInclusiveTimeMs.ToString("0.######", CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.Write(rows[rowIndex].Value.MaxInclusiveTimeMs.ToString("0.######", CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.Write(rows[rowIndex].Value.TotalSelfTimeMs.ToString("0.######", CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.WriteLine(rows[rowIndex].Value.MaxSelfTimeMs.ToString("0.######", CultureInfo.InvariantCulture));
            }
        }

        private static (int Parent0, int Parent1, int Parent2) GetParentPath(List<SampleParent> sampleParents)
        {
            var count = sampleParents.Count;
            return (
                count > 0 ? sampleParents[count - 1].MarkerId : FrameDataView.invalidMarkerId,
                count > 1 ? sampleParents[count - 2].MarkerId : FrameDataView.invalidMarkerId,
                count > 2 ? sampleParents[count - 3].MarkerId : FrameDataView.invalidMarkerId);
        }

        private static (ulong Frame0, ulong Frame1, ulong Frame2, ulong Frame3, ulong Frame4, ulong Frame5, ulong Frame6, ulong Frame7) GetCallstackKey(List<ulong> callstack)
        {
            return (
                callstack.Count > 0 ? callstack[0] : 0UL,
                callstack.Count > 1 ? callstack[1] : 0UL,
                callstack.Count > 2 ? callstack[2] : 0UL,
                callstack.Count > 3 ? callstack[3] : 0UL,
                callstack.Count > 4 ? callstack[4] : 0UL,
                callstack.Count > 5 ? callstack[5] : 0UL,
                callstack.Count > 6 ? callstack[6] : 0UL,
                callstack.Count > 7 ? callstack[7] : 0UL);
        }

        private static void WriteCallstackRows(
            TextWriter writer,
            FrameDataView data,
            int frame,
            int threadIndex,
            string group,
            string threadName,
            Dictionary<(ulong Frame0, ulong Frame1, ulong Frame2, ulong Frame3, ulong Frame4, ulong Frame5, ulong Frame6, ulong Frame7), AllocationStats> callstackPaths,
            Dictionary<ulong, string> resolvedMethods)
        {
            var rows = new List<KeyValuePair<(ulong Frame0, ulong Frame1, ulong Frame2, ulong Frame3, ulong Frame4, ulong Frame5, ulong Frame6, ulong Frame7), AllocationStats>>(callstackPaths);
            rows.Sort((left, right) => right.Value.Bytes.CompareTo(left.Value.Bytes));
            var count = Math.Min(rows.Count, MaximumReportedAllocationPathsPerThreadFrame);
            for (var rowIndex = 0; rowIndex < count; rowIndex++)
            {
                var key = rows[rowIndex].Key;
                WriteCallstackRow(writer, frame, threadIndex, group, threadName,
                    rowIndex + 1, rows[rowIndex].Value.MarkerCount, rows[rowIndex].Value.Bytes,
                    ResolveMethod(data, key.Frame0, resolvedMethods),
                    ResolveMethod(data, key.Frame1, resolvedMethods),
                    ResolveMethod(data, key.Frame2, resolvedMethods),
                    ResolveMethod(data, key.Frame3, resolvedMethods),
                    ResolveMethod(data, key.Frame4, resolvedMethods),
                    ResolveMethod(data, key.Frame5, resolvedMethods),
                    ResolveMethod(data, key.Frame6, resolvedMethods),
                    ResolveMethod(data, key.Frame7, resolvedMethods));
            }
        }

        private static void WriteManagedCallstackRows(
            TextWriter writer,
            Dictionary<string, ManagedCallstackStats> managedCallstackPaths,
            long overflowMarkers,
            long overflowBytes)
        {
            var rows = new List<KeyValuePair<string, ManagedCallstackStats>>(managedCallstackPaths);
            rows.Sort((left, right) => right.Value.Bytes.CompareTo(left.Value.Bytes));
            for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                writer.Write((rowIndex + 1).ToString(CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.Write(rows[rowIndex].Value.MarkerCount.ToString(CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.Write(rows[rowIndex].Value.Bytes.ToString(CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.Write(rows[rowIndex].Value.ResolvedFrameCountTotal.ToString(CultureInfo.InvariantCulture));
                writer.Write(',');
                WriteCsv(writer, rows[rowIndex].Key);
                writer.WriteLine();
            }
            if (overflowMarkers > 0)
            {
                writer.Write((rows.Count + 1).ToString(CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.Write(overflowMarkers.ToString(CultureInfo.InvariantCulture));
                writer.Write(',');
                writer.Write(overflowBytes.ToString(CultureInfo.InvariantCulture));
                writer.Write(",0,");
                WriteCsv(writer, "<managed callstack path bucket cap>");
                writer.WriteLine();
            }
        }

        private static string ResolveMethod(FrameDataView data, ulong address, Dictionary<ulong, string> resolvedMethods)
        {
            if (address == 0)
                return string.Empty;
            if (resolvedMethods.TryGetValue(address, out var method))
                return method;
            var info = data.ResolveMethodInfo(address);
            var location = string.IsNullOrEmpty(info.sourceFileName)
                ? string.Empty
                : " (" + info.sourceFileName + ":" + info.sourceFileLine.ToString(CultureInfo.InvariantCulture) + ")";
            method = string.IsNullOrEmpty(info.methodName) ? "<unresolved:0x" + address.ToString("X", CultureInfo.InvariantCulture) + ">" : info.methodName + location;
            resolvedMethods.Add(address, method);
            return method;
        }

        private static void WriteCallstackRow(
            TextWriter writer,
            int frame,
            int threadIndex,
            string group,
            string threadName,
            int rank,
            long markerCount,
            long bytes,
            string frame0,
            string frame1,
            string frame2,
            string frame3,
            string frame4,
            string frame5,
            string frame6,
            string frame7)
        {
            writer.Write(frame.ToString(CultureInfo.InvariantCulture));
            writer.Write(',');
            writer.Write(threadIndex.ToString(CultureInfo.InvariantCulture));
            writer.Write(',');
            WriteCsv(writer, group);
            writer.Write(',');
            WriteCsv(writer, threadName);
            writer.Write(',');
            writer.Write(rank.ToString(CultureInfo.InvariantCulture));
            writer.Write(',');
            writer.Write(markerCount.ToString(CultureInfo.InvariantCulture));
            writer.Write(',');
            writer.Write(bytes.ToString(CultureInfo.InvariantCulture));
            writer.Write(',');
            WriteCsv(writer, frame0);
            writer.Write(',');
            WriteCsv(writer, frame1);
            writer.Write(',');
            WriteCsv(writer, frame2);
            writer.Write(',');
            WriteCsv(writer, frame3);
            writer.Write(',');
            WriteCsv(writer, frame4);
            writer.Write(',');
            WriteCsv(writer, frame5);
            writer.Write(',');
            WriteCsv(writer, frame6);
            writer.Write(',');
            WriteCsv(writer, frame7);
            writer.WriteLine();
        }

        private static void WriteAllocationPathRows(
            TextWriter writer,
            FrameDataView data,
            int frame,
            int threadIndex,
            string group,
            string threadName,
            Dictionary<(int Parent0, int Parent1, int Parent2), AllocationStats> allocationPaths)
        {
            var rows = new List<KeyValuePair<(int Parent0, int Parent1, int Parent2), AllocationStats>>(allocationPaths);
            rows.Sort((left, right) => right.Value.Bytes.CompareTo(left.Value.Bytes));
            var count = Math.Min(rows.Count, MaximumReportedAllocationPathsPerThreadFrame);
            for (var rowIndex = 0; rowIndex < count; rowIndex++)
            {
                var key = rows[rowIndex].Key;
                var path = string.Join(" > ", new[]
                {
                    FormatMarkerName(data, key.Parent2),
                    FormatMarkerName(data, key.Parent1),
                    FormatMarkerName(data, key.Parent0),
                    "GC.Alloc"
                }.Where(value => !string.IsNullOrEmpty(value)));
                WriteAllocationPathRow(writer, frame, threadIndex, group, threadName,
                    rowIndex + 1, rows[rowIndex].Value.MarkerCount, rows[rowIndex].Value.Bytes, path);
            }
        }

        private static string FormatMarkerName(FrameDataView data, int markerId)
        {
            return markerId == FrameDataView.invalidMarkerId ? string.Empty : data.GetMarkerName(markerId) ?? string.Empty;
        }

        private static void WriteAllocationPathRow(
            TextWriter writer,
            int frame,
            int threadIndex,
            string group,
            string threadName,
            int rank,
            long markerCount,
            long bytes,
            string parentPath)
        {
            writer.Write(frame.ToString(CultureInfo.InvariantCulture));
            writer.Write(',');
            writer.Write(threadIndex.ToString(CultureInfo.InvariantCulture));
            writer.Write(',');
            WriteCsv(writer, group);
            writer.Write(',');
            WriteCsv(writer, threadName);
            writer.Write(',');
            writer.Write(rank.ToString(CultureInfo.InvariantCulture));
            writer.Write(',');
            writer.Write(markerCount.ToString(CultureInfo.InvariantCulture));
            writer.Write(',');
            writer.Write(bytes.ToString(CultureInfo.InvariantCulture));
            writer.Write(',');
            WriteCsv(writer, parentPath);
            writer.WriteLine();
        }

        private static double Average(List<float> values)
        {
            double sum = 0.0;
            for (var index = 0; index < values.Count; index++)
                sum += values[index];
            return sum / values.Count;
        }

        private static double Maximum(List<float> values)
        {
            var maximum = double.NegativeInfinity;
            for (var index = 0; index < values.Count; index++)
                maximum = Math.Max(maximum, values[index]);
            return maximum;
        }

        private static string ReadArgument(string name)
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length - 1; index++)
            {
                if (string.Equals(arguments[index], name, StringComparison.OrdinalIgnoreCase))
                    return arguments[index + 1];
            }
            return string.Empty;
        }

        private static void WriteCsv(TextWriter writer, string value)
        {
            writer.Write('"');
            writer.Write(value.Replace("\"", "\"\""));
            writer.Write('"');
        }
    }
}
