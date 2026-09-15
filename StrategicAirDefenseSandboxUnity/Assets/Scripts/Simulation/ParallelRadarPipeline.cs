using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace StrategicAirDefenseSandbox.Unity
{

/// <summary>
/// Unity 版雷达计算的第一层数据管线。
/// 每帧先把单位状态写成只读快照，工作线程并行评估回波，随后才由主仿真阶段
/// 合并航迹、弹药与交战状态。这样既可利用多核，也不会让多个线程同时改同一单位。
/// </summary>
public sealed class ParallelRadarPipeline : MonoBehaviour
{
    private NativeArray<RadarObservationInput> _inputs;
    private NativeArray<RadarObservationResult> _results;
    private JobHandle _pendingWork;
    private bool _isScheduled;

    public int WorkerBatchSize { get; private set; } = 32;

    private void OnDestroy()
    {
        if (_isScheduled)
            _pendingWork.Complete();

        if (_inputs.IsCreated)
            _inputs.Dispose();
        if (_results.IsCreated)
            _results.Dispose();
    }

    /// <summary>安排只读雷达评估；调用方须在下一次写回单位状态前调用 Complete。</summary>
    public void Schedule(NativeArray<RadarObservationInput> observations)
    {
        Complete();

        Resize(observations.Length);
        WorkerBatchSize = Mathf.Clamp(observations.Length / Mathf.Max(1, SystemInfo.processorCount * 2), 1, 32);
        NativeArray<RadarObservationInput>.Copy(observations, _inputs);
        _pendingWork = new RadarReturnJob
        {
            Inputs = _inputs,
            Results = _results
        }.Schedule(_inputs.Length, WorkerBatchSize);
        _isScheduled = true;
    }

    /// <summary>取得已完成的只读结果。航迹的创建/更新应由主仿真器顺序执行。</summary>
    public NativeArray<RadarObservationResult> Complete()
    {
        if (_isScheduled)
        {
            _pendingWork.Complete();
            _isScheduled = false;
        }

        return _results;
    }

    private void Resize(int count)
    {
        if (_inputs.IsCreated && _inputs.Length == count)
            return;

        if (_inputs.IsCreated)
            _inputs.Dispose();
        if (_results.IsCreated)
            _results.Dispose();

        _inputs = new NativeArray<RadarObservationInput>(count, Allocator.Persistent);
        _results = new NativeArray<RadarObservationResult>(count, Allocator.Persistent);
    }

    public struct RadarObservationInput
    {
        public float RangeKm;
        public float TargetAltitudeKm;
        public float TerrainElevationKm;
        public float Rain;
        public float ForestDensity;
        public float WaterCoverage;
        public float PrimaryBeamGain;
        public float SidelobeGain;
        public float TargetSignature;
        public byte IsInsidePrimaryBeam;
    }

    public struct RadarObservationResult
    {
        public float ReturnStrength;
        public float ClutterStrength;
        public float SidelobeStrength;
        public byte IsDetectable;
    }

    private struct RadarReturnJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<RadarObservationInput> Inputs;
        [WriteOnly] public NativeArray<RadarObservationResult> Results;

        public void Execute(int index)
        {
            var input = Inputs[index];
            var distanceLoss = 1f / (1f + input.RangeKm * input.RangeKm / 50000f);
            var altitudeMask = Mathf.Clamp01((input.TargetAltitudeKm - input.TerrainElevationKm + .15f) / .75f);
            var clutter = Mathf.Clamp01(input.Rain * .35f + input.ForestDensity * .28f + input.WaterCoverage * .18f);
            var mainGain = input.IsInsidePrimaryBeam != 0 ? input.PrimaryBeamGain : 0f;
            var sidelobe = input.IsInsidePrimaryBeam == 0 ? input.SidelobeGain * distanceLoss : input.SidelobeGain * .25f * distanceLoss;
            var signal = Mathf.Clamp01((mainGain + sidelobe) * input.TargetSignature * distanceLoss * altitudeMask);

            Results[index] = new RadarObservationResult
            {
                ReturnStrength = signal,
                ClutterStrength = clutter,
                SidelobeStrength = sidelobe,
                IsDetectable = (byte)(signal > .08f + clutter * .22f ? 1 : 0)
            };
        }
    }
}
}
