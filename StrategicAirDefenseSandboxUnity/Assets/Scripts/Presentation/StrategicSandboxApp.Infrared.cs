using System;
using System.Collections.Generic;
using UnityEngine;

namespace StrategicAirDefenseSandbox.Unity
{
public sealed partial class StrategicSandboxApp
{
    // Projection cache follows the existing radar-contact epoch; Core owns observations and expiry.
    private readonly Dictionary<int, IReadOnlyList<RadarContact>> _infraredContactCache = new Dictionary<int, IReadOnlyList<RadarContact>>();

    private IReadOnlyList<RadarContact> GetCachedIrstContacts(Unit unit)
    {
        if (unit == null || !unit.IsAlive) return Array.Empty<RadarContact>();
        if (!_infraredContactCache.TryGetValue(unit.Id, out IReadOnlyList<RadarContact> contacts))
        {
            contacts = _world.GetInfraredSearchTrackContacts(unit);
            _infraredContactCache[unit.Id] = contacts;
        }
        return contacts;
    }

    private void DrawSensorPolicyButton(Rect rect, Unit unit)
    {
        string name = unit.SensorSelectionPolicy == SensorSelectionPolicy.Adaptive ? "自动"
            : unit.SensorSelectionPolicy == SensorSelectionPolicy.PassiveIrst ? "IRST" : "手动";
        if (!GUI.Button(rect, "传感器：" + name)) return;
        SensorSelectionPolicy next = unit.SensorSelectionPolicy == SensorSelectionPolicy.Adaptive
            ? SensorSelectionPolicy.PassiveIrst : unit.SensorSelectionPolicy == SensorSelectionPolicy.PassiveIrst
            && unit.Definition.HasControllableRadarEmissionCapabilityFor(unit.DetectionKm)
            ? SensorSelectionPolicy.Manual : SensorSelectionPolicy.Adaptive;
        _commandStatus = _world.SetSensorSelectionPolicy(unit, next, out string reason) ? "传感器已切换。" : reason;
        SynchronizeCoreContacts();
    }

    private void DrawDirectIrstScope(Rect area, Unit unit)
    {
        if (Event.current.type != EventType.Repaint) return;
        Fill(area, new UnityEngine.Color(0.027f, 0.065f, 0.08f));
        GUI.Label(new Rect(area.x + 8f, area.y + 7f, area.width - 16f, 20f), "IRST · 雷达静默", _smallLight);
        IReadOnlyList<RadarContact> contacts = GetCachedIrstContacts(unit);
        int rows = Math.Max(0, (int)((area.height - 36f) / 21f));
        for (int i = 0; i < contacts.Count && i < rows; i++)
        {
            RadarContact contact = contacts[i];
            GUI.Label(new Rect(area.x + 8f, area.y + 31f + i * 21f, area.width - 16f, 20f),
                string.Format("#{0}  方位 {1:0.0}°  · {2:0.0}s", contact.UnitId, contact.BearingDegrees, contact.AgeSeconds), _smallLight);
        }
        if (contacts.Count == 0)
            GUI.Label(new Rect(area.x + 8f, area.y + 32f, area.width - 16f, 20f), "未发现红外目标", _smallLight);
    }
}
}
