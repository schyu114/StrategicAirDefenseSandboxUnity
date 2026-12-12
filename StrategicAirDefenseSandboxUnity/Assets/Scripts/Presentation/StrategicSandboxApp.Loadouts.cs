using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace StrategicAirDefenseSandbox.Unity
{
public sealed partial class StrategicSandboxApp
{
    private AircraftLoadoutPresetLibrary _aircraftLoadoutLibrary;
    private string _loadoutRecipeName = string.Empty;
    private int _loadoutRecipeIndex;
    private bool _pendingCustomLoadoutExperimental;

    private void InitializeAircraftLoadoutLibrary(bool commandLineTest, string testStorageRoot)
    {
        _aircraftLoadoutLibrary = new AircraftLoadoutPresetLibrary(commandLineTest
            ? Path.Combine(testStorageRoot, "aircraft-loadouts.json") : AircraftLoadoutPresetLibrary.DefaultPath);
        if (!string.IsNullOrEmpty(_aircraftLoadoutLibrary.LastError))
            Debug.LogWarning(_aircraftLoadoutLibrary.LastError);
    }

    private IReadOnlyList<LoadoutPreset> GetAircraftLoadoutPresets(UnitDefinition definition)
    {
        if (definition == null) return Array.Empty<LoadoutPreset>();
        return _world != null && _aircraftLoadoutLibrary != null
            ? _aircraftLoadoutLibrary.GetPresets(_world, definition) : ActiveCatalog.GetLoadoutPresets(definition);
    }

    private bool IsExperimentalAircraftPreset(string id) => _aircraftLoadoutLibrary != null
        && _aircraftLoadoutLibrary.IsExperimental(id);

    private void ResetCustomLoadoutEditor(UnitDefinition definition)
    {
        _loadoutRecipeName = string.Empty;
        _loadoutRecipeIndex = 0;
    }

    private float DrawCustomLoadoutLibrary(Rect side, float y, UnitDefinition definition)
    {
        IReadOnlyList<LoadoutPreset> presets = GetAircraftLoadoutPresets(definition);
        _loadoutRecipeIndex = Mathf.Clamp(_loadoutRecipeIndex, 0, Math.Max(0, presets.Count - 1));
        LoadoutPreset current = presets.Count > 0 ? presets[_loadoutRecipeIndex] : null;
        if (GUI.Button(new Rect(side.x + 12f, y, side.width - 152f, 25f),
            (current == null ? "方案" : current.Name) + " ▸") && presets.Count > 0)
            _loadoutRecipeIndex = (_loadoutRecipeIndex + 1) % presets.Count;
        if (GUI.Button(new Rect(side.xMax - 132f, y, 57f, 25f), "载入") && current != null)
        {
            _loadoutDraft.Clear();
            foreach (LoadoutEntry entry in current.Entries) _loadoutDraft[entry.WeaponId] = entry.Count;
            _sandboxExperimentalLoadout = IsExperimentalAircraftPreset(current.Id);
            _loadoutRecipeName = _aircraftLoadoutLibrary != null && _aircraftLoadoutLibrary.IsUserPreset(current.Id)
                ? _aircraftLoadoutLibrary.GetUserPresetName(current.Id) : string.Empty;
            _commandStatus = "方案已载入。";
        }
        if (GUI.Button(new Rect(side.xMax - 70f, y, 57f, 25f), "刷新") && _aircraftLoadoutLibrary != null)
        {
            _commandStatus = _aircraftLoadoutLibrary.TryReload(out string reason) ? "方案已刷新。" : reason;
            _loadoutRecipeIndex = 0;
            _pendingLoadoutPresetIndex = 0;
            _technologyAircraftOrderLoadoutOptionIndex = 0;
            InvalidateTechnologyAircraftOrderPanelState();
        }
        y += 29f;
        GUI.Label(new Rect(side.x + 12f, y + 3f, 32f, 21f), "名称", _small);
        _loadoutRecipeName = GUI.TextField(new Rect(side.x + 46f, y, side.width - 202f, 25f), _loadoutRecipeName, 32);
        if (GUI.Button(new Rect(side.xMax - 148f, y, 73f, 25f), "保存方案"))
            SaveCustomAircraftLoadout(definition);
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && current != null && _aircraftLoadoutLibrary != null
            && _aircraftLoadoutLibrary.IsUserPreset(current.Id);
        if (GUI.Button(new Rect(side.xMax - 70f, y, 57f, 25f), "删除"))
        {
            _commandStatus = _aircraftLoadoutLibrary.TryDelete(definition.Id, current.Id, out string reason)
                ? "方案已删除。" : reason;
            _loadoutRecipeIndex = 0;
            _pendingLoadoutPresetIndex = 0;
            _technologyAircraftOrderLoadoutOptionIndex = 0;
            InvalidateTechnologyAircraftOrderPanelState();
        }
        GUI.enabled = enabled;
        y += 29f;
        if (definition.HasEcm)
        {
            bool epawss = string.Equals(definition.Id, "f15ex", StringComparison.OrdinalIgnoreCase);
            GUI.Label(new Rect(side.x + 12f, y, side.width - 24f, 21f), new GUIContent(
                epawss ? "内置电子自卫：EPAWSS" : "内置电子自卫",
                epawss ? "EPAWSS为内置设备，不占吊舱挂点。\nhttps://www.baesystems.com/en-us/product/eagle-passive-active-warning-survivability-system-epawss"
                    : "不占外部挂载位。"), _small);
            y += 24f;
        }
        return y;
    }

    private void SaveCustomAircraftLoadout(UnitDefinition definition)
    {
        if (_aircraftLoadoutLibrary == null)
        {
            _commandStatus = "挂载方案库未就绪。";
            return;
        }
        if (!_aircraftLoadoutLibrary.TrySave(_world, definition.Id, _loadoutRecipeName,
            BuildLoadoutDraftEntries(), _sandboxExperimentalLoadout, out string id, out string reason))
        {
            _commandStatus = reason;
            return;
        }
        IReadOnlyList<LoadoutPreset> options = GetAircraftLoadoutPresets(definition);
        int index = options.Select((preset, i) => new { preset, i }).First(item => item.preset.Id == id).i;
        _loadoutRecipeIndex = index;
        if (_editingDeploymentLoadout)
        {
            _pendingLoadoutPresetIndex = index;
            _pendingBudgetCustomLoadout = null;
            _pendingCustomLoadoutExperimental = _sandboxExperimentalLoadout;
            _editingDeploymentLoadout = false;
            _showLoadoutEditor = false;
            _showDeploymentPanel = true;
        }
        else if (_editingTechnologyAircraftOrderLoadout)
        {
            _technologyAircraftOrderLoadoutOptionIndex = index;
            _technologyAircraftOrderCustomLoadout = null;
            _editingTechnologyAircraftOrderLoadout = false;
            _showLoadoutEditor = false;
            _showTechnologyAircraftOrderPanel = true;
            InvalidateTechnologyAircraftOrderPanelState();
        }
        _commandStatus = "方案已保存。";
    }
}
}
