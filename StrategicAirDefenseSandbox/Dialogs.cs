namespace StrategicAirDefenseSandbox;

public sealed class ParameterEditorDialog : Form
{
    private readonly Unit _unit;
    private readonly NumericUpDown _hp;
    private readonly NumericUpDown _sensor;
    private readonly NumericUpDown _speed;
    private readonly NumericUpDown _altitude;
    private readonly NumericUpDown _signature;
    private readonly NumericUpDown _accuracy;
    private readonly NumericUpDown _damage;
    private readonly NumericUpDown _engagementChannels;
    private readonly NumericUpDown _missilesPerTarget;
    private readonly NumericUpDown _radarTrackChannels;
    private readonly NumericUpDown _countermeasureCount;
    private readonly NumericUpDown _electronicWarfareRadius;
    private readonly NumericUpDown _electronicWarfareEffect;
    private readonly CheckBox _rwr;
    private readonly CheckBox _ecm;
    private readonly CheckBox _automatic;

    public ParameterEditorDialog(Unit unit)
    {
        _unit = unit;
        Text = $"编辑参数 · {unit.Label}";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(520, 660);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.FromArgb(25, 34, 48);
        ForeColor = Color.White;

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 2,
            RowCount = 16,
            BackColor = BackColor
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));

        _hp = Number(unit.MaxHitPoints, 1, 10000, 1, 0);
        _sensor = Number(unit.DetectionKm, 0, 2000, 5, 1);
        _speed = Number(unit.MaxSpeedKph, 0, 12000, 10, 0);
        _altitude = Number(unit.AltitudeKm, 0, 100, .1m, 1);
        _signature = Number(unit.SignatureScale, .2m, 12, .1m, 1);
        _accuracy = Number(unit.AccuracyMultiplier, .2m, 3, .05m, 2);
        _damage = Number(unit.DamageMultiplier, .2m, 5, .05m, 2);
        _engagementChannels = Number(unit.AutoEngagementChannels, 1, 32, 1, 0);
        _missilesPerTarget = Number(unit.AutoMissilesPerTarget, 1, 2, 1, 0);
        _radarTrackChannels = Number(unit.RadarTrackChannels, 0, 128, 1, 0);
        _radarTrackChannels.Enabled = unit.Definition.Kind == UnitKind.Radar;
        _countermeasureCount = Number(unit.InitialCountermeasureCount, 0, 200, 1, 0);
        _countermeasureCount.Enabled = unit.IsAirUnit;
        _electronicWarfareRadius = Number(unit.ElectronicWarfareRadiusKm, 0, 1000, 5, 0);
        _electronicWarfareRadius.Enabled = unit.Definition.Kind == UnitKind.ElectronicWarfare;
        _electronicWarfareEffect = Number(unit.ElectronicWarfareEffect, 0, .65m, .01m, 2);
        _electronicWarfareEffect.Enabled = unit.Definition.Kind == UnitKind.ElectronicWarfare;
        _rwr = Check("RWR 告警系统", unit.HasRwr);
        _ecm = Check("电子干扰系统", unit.HasEcm);
        _automatic = Check("自动交战", unit.AutoControl);

        AddRow(table, 0, "耐久上限", _hp);
        AddRow(table, 1, "探测距离（km）", _sensor);
        AddRow(table, 2, "最大速度（km/h）", _speed);
        AddRow(table, 3, "高度（km）", _altitude);
        AddRow(table, 4, "目标体积 / 特征系数", _signature);
        AddRow(table, 5, "命中率修正", _accuracy);
        AddRow(table, 6, "伤害修正", _damage);
        AddRow(table, 7, "自动并行交战通道", _engagementChannels);
        AddRow(table, 8, "自动每目标导弹数", _missilesPerTarget);
        AddRow(table, 9, "雷达并行跟踪数（仅雷达）", _radarTrackChannels);
        AddRow(table, 10, "干扰弹总数（仅飞行器）", _countermeasureCount);
        AddRow(table, 11, "电子战覆盖（km，仅电子战）", _electronicWarfareRadius);
        AddRow(table, 12, "电子战压制（仅电子战）", _electronicWarfareEffect);
        AddRow(table, 13, "", _rwr);
        AddRow(table, 14, "", _ecm);
        AddRow(table, 15, "", _automatic);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 58,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(10),
            BackColor = Color.FromArgb(18, 26, 38)
        };
        var cancel = Button("取消");
        cancel.DialogResult = DialogResult.Cancel;
        var apply = Button("应用");
        apply.Click += (_, _) => Apply();
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(apply);

        Controls.Add(table);
        Controls.Add(buttons);
        AcceptButton = apply;
        CancelButton = cancel;
    }

    private void Apply()
    {
        var oldMax = Math.Max(1, _unit.MaxHitPoints);
        var healthRatio = Math.Clamp(_unit.HitPoints / oldMax, 0, 1);
        _unit.MaxHitPoints = (double)_hp.Value;
        _unit.HitPoints = _unit.MaxHitPoints * healthRatio;
        _unit.DetectionKm = (double)_sensor.Value;
        _unit.MaxSpeedKph = (double)_speed.Value;
        _unit.AltitudeKm = (double)_altitude.Value;
        _unit.SignatureScale = (double)_signature.Value;
        _unit.AccuracyMultiplier = (double)_accuracy.Value;
        _unit.DamageMultiplier = (double)_damage.Value;
        _unit.AutoEngagementChannels = Math.Max(1, (int)_engagementChannels.Value);
        _unit.AutoMissilesPerTarget = Math.Clamp((int)_missilesPerTarget.Value, 1, 2);
        _unit.RadarTrackChannels = Math.Max(0, (int)_radarTrackChannels.Value);
        _unit.InitialCountermeasureCount = Math.Max(0, (int)_countermeasureCount.Value);
        _unit.CountermeasureCount = _unit.InitialCountermeasureCount;
        _unit.ElectronicWarfareRadiusKm = Math.Max(0, (double)_electronicWarfareRadius.Value);
        _unit.ElectronicWarfareEffect = Math.Clamp((double)_electronicWarfareEffect.Value, 0, .65);
        _unit.HasRwr = _rwr.Checked;
        SimulationWorld.EnsureRwrProfile(_unit);
        _unit.HasEcm = _ecm.Checked;
        _unit.AutoControl = _automatic.Checked;
        if (_unit.AutoControl)
        {
            _unit.ManualTargetId = null;
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private static NumericUpDown Number(double value, decimal minimum, decimal maximum, decimal increment, int decimals)
    {
        return new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = minimum,
            Maximum = maximum,
            Increment = increment,
            DecimalPlaces = decimals,
            Value = Math.Clamp((decimal)value, minimum, maximum),
            BackColor = Color.FromArgb(42, 54, 72),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
    }

    private static CheckBox Check(string text, bool value) => new()
    {
        Text = text,
        Checked = value,
        AutoSize = true,
        ForeColor = Color.White,
        Margin = new Padding(4, 6, 4, 4)
    };

    private static void AddRow(TableLayoutPanel table, int row, string label, Control control)
    {
        var labelControl = new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = Color.FromArgb(208, 220, 235)
        };
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        table.Controls.Add(labelControl, 0, row);
        table.Controls.Add(control, 1, row);
    }

    private static Button Button(string text) => new()
    {
        Text = text,
        AutoSize = true,
        BackColor = Color.FromArgb(56, 78, 106),
        ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat,
        Padding = new Padding(9, 3, 9, 3)
    };
}

public sealed class LoadoutEditorDialog : Form
{
	private sealed record LoadoutPresetChoice(LoadoutPreset Preset)
	{
		public override string ToString() => $"{Preset.Name} — {Preset.Id}";
	}

    private readonly Unit _unit;
    private readonly bool _sandbox;
    private readonly SimulationContentCatalog _catalog;
    private readonly ComboBox _weaponPicker;
    private readonly ComboBox _presetPicker = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _count;
    private readonly ListBox _mounted;
    private readonly CheckBox _experimental;
    private readonly Label _capacity;
    private readonly Dictionary<string, int> _entries;

    public LoadoutEditorDialog(Unit unit, bool sandbox, SimulationContentCatalog? catalog = null)
    {
        _unit = unit;
        _sandbox = sandbox;
        _catalog = catalog ?? SimulationContentCatalog.BuiltIn;
        _entries = unit.Loadout.ToDictionary(mounted => mounted.Definition.Id, mounted => mounted.RemainingCount, StringComparer.OrdinalIgnoreCase);

        Text = $"编辑挂载 · {unit.Label}";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(650, 450);
        MinimumSize = new Size(650, 450);
        BackColor = Color.FromArgb(25, 34, 48);
        ForeColor = Color.White;

        var heading = new Label
        {
            Dock = DockStyle.Top,
            Height = 57,
            Padding = new Padding(14, 10, 14, 0),
            Text = "选择武器、设置数量，再添加到当前挂载。默认只显示资料库中为该机型配置的兼容武器。",
            ForeColor = Color.FromArgb(220, 231, 242),
            BackColor = BackColor
        };

        _experimental = new CheckBox
        {
            Text = "沙盒实验挂载：显示全部武器（可能不符合真实兼容性）",
            Dock = DockStyle.Top,
            Height = 29,
            Checked = false,
            Enabled = sandbox,
            ForeColor = sandbox ? Color.FromArgb(255, 211, 104) : Color.FromArgb(125, 139, 157),
            Padding = new Padding(14, 0, 0, 0)
        };
        _experimental.CheckedChanged += (_, _) => RefreshPicker();

        var editRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 45,
            Padding = new Padding(14, 6, 14, 4),
            ColumnCount = 4,
            BackColor = BackColor
        };
        editRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        editRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14));
        editRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 11));
        editRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 11));
        _weaponPicker = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(42, 54, 72), ForeColor = Color.White };
        _count = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0, Maximum = 1000, Value = 1, BackColor = Color.FromArgb(42, 54, 72), ForeColor = Color.White };
        var set = Button("加入/更新");
        set.Dock = DockStyle.Fill;
        set.Click += (_, _) => SetEntry();
        var remove = Button("移除");
        remove.Dock = DockStyle.Fill;
        remove.Click += (_, _) => RemoveEntry();
        editRow.Controls.Add(_weaponPicker, 0, 0);
        editRow.Controls.Add(_count, 1, 0);
        editRow.Controls.Add(set, 2, 0);
        editRow.Controls.Add(remove, 3, 0);

        var presetRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 39,
            Padding = new Padding(14, 4, 14, 4),
            ColumnCount = 2,
            BackColor = BackColor
        };
        presetRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 76));
        presetRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
        _presetPicker.Name = "loadoutPresetPicker";
        _presetPicker.BackColor = Color.FromArgb(42, 54, 72);
        _presetPicker.ForeColor = Color.White;
        var loadPreset = Button("载入到编辑器");
        loadPreset.Dock = DockStyle.Fill;
        loadPreset.Name = "loadoutPresetApply";
        loadPreset.Click += (_, _) =>
        {
            if (!TryLoadSelectedPreset(out string reason))
                MessageBox.Show(this, reason, "挂载预设未载入", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        };
        presetRow.Controls.Add(_presetPicker, 0, 0);
        presetRow.Controls.Add(loadPreset, 1, 0);

        _mounted = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(16, 25, 38),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            IntegralHeight = false
        };
        _mounted.SelectedIndexChanged += (_, _) => SelectMountedItem();

        _capacity = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 31,
            Padding = new Padding(14, 5, 14, 0),
            ForeColor = Color.FromArgb(185, 211, 236),
            BackColor = BackColor
        };

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(10),
            BackColor = Color.FromArgb(18, 26, 38)
        };
        var cancel = Button("取消");
        cancel.DialogResult = DialogResult.Cancel;
        var apply = Button("应用挂载");
        apply.Click += (_, _) => Apply();
        var reset = Button("恢复资料库默认");
        reset.Click += (_, _) => RestoreDefault();
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(apply);
        buttons.Controls.Add(reset);

        Controls.Add(_mounted);
        Controls.Add(_capacity);
        Controls.Add(editRow);
        Controls.Add(presetRow);
        Controls.Add(_experimental);
        Controls.Add(heading);
        Controls.Add(buttons);
        AcceptButton = apply;
        CancelButton = cancel;
        RefreshPresetPicker();
        RefreshPicker();
        RefreshMounted();
    }

    internal bool TryLoadSelectedPreset(out string reason)
    {
        if (_presetPicker.SelectedItem is not LoadoutPresetChoice choice)
        {
            reason = "请先选择一个挂载预设。";
            return false;
        }

        var candidate = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (LoadoutEntry entry in choice.Preset.Entries)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.WeaponId) || entry.Count < 0 || entry.Count > 10_000)
            {
                reason = $"挂载预设 {choice.Preset.Id} 包含无效武器条目。";
                return false;
            }
            if (entry.Count == 0)
                continue;
            if (!_catalog.TryGetWeapon(entry.WeaponId, out _))
            {
                reason = $"当前内容目录中不存在预设武器 {entry.WeaponId}。";
                return false;
            }
            candidate[entry.WeaponId] = entry.Count;
        }

        _entries.Clear();
        foreach ((string weaponId, int count) in candidate)
            _entries.Add(weaponId, count);
        RefreshMounted();
        reason = string.Empty;
        return true;
    }

    private void RefreshPresetPicker()
    {
        _presetPicker.BeginUpdate();
        _presetPicker.Items.Clear();
        foreach (LoadoutPreset preset in _catalog.GetLoadoutPresets(_unit.Definition))
            _presetPicker.Items.Add(new LoadoutPresetChoice(preset));
        _presetPicker.EndUpdate();
        if (_presetPicker.Items.Count > 0)
            _presetPicker.SelectedIndex = 0;
    }

    private IEnumerable<WeaponDefinition> AllowedWeapons()
    {
        if (_sandbox && _experimental.Checked)
        {
            return _catalog.Weapons.Where(weapon => weapon.Role != WeaponRole.Ballistic);
        }

        return _unit.Definition.CompatibleWeaponIds
            .Select(id => _catalog.TryGetWeapon(id, out var weapon) ? weapon : null)
            .Where(weapon => weapon is not null)!;
    }

    private void RefreshPicker()
    {
        var current = (_weaponPicker.SelectedItem as WeaponDefinition)?.Id;
        _weaponPicker.BeginUpdate();
        _weaponPicker.Items.Clear();
        foreach (var weapon in AllowedWeapons().OrderBy(weapon => weapon.Name))
        {
            _weaponPicker.Items.Add(weapon);
        }
        _weaponPicker.DisplayMember = nameof(WeaponDefinition.Name);
        _weaponPicker.EndUpdate();
        var selected = _weaponPicker.Items.Cast<WeaponDefinition>().FirstOrDefault(weapon => weapon.Id == current);
        _weaponPicker.SelectedItem = selected ?? (_weaponPicker.Items.Count > 0 ? _weaponPicker.Items[0] : null);
    }

    private void SetEntry()
    {
        if (_weaponPicker.SelectedItem is not WeaponDefinition weapon)
        {
            return;
        }

        _entries[weapon.Id] = (int)_count.Value;
        if (_entries[weapon.Id] == 0)
        {
            _entries.Remove(weapon.Id);
        }
        RefreshMounted();
    }

    private void RemoveEntry()
    {
        if (_mounted.SelectedItem is LoadoutRow row)
        {
            _entries.Remove(row.Weapon.Id);
            RefreshMounted();
        }
    }

    private void SelectMountedItem()
    {
        if (_mounted.SelectedItem is not LoadoutRow row)
        {
            return;
        }

        var match = _weaponPicker.Items.Cast<WeaponDefinition>().FirstOrDefault(weapon => weapon.Id == row.Weapon.Id);
        if (match is not null)
        {
            _weaponPicker.SelectedItem = match;
        }
        _count.Value = Math.Clamp(row.Count, (int)_count.Minimum, (int)_count.Maximum);
    }

    private void RestoreDefault()
    {
        _entries.Clear();
        foreach (var entry in _unit.Definition.DefaultLoadout)
        {
            _entries[entry.WeaponId] = entry.Count;
        }
        RefreshMounted();
    }

    private void RefreshMounted()
    {
        _mounted.BeginUpdate();
        _mounted.Items.Clear();
        foreach (var entry in _entries.OrderBy(entry => entry.Key))
        {
            if (_catalog.TryGetWeapon(entry.Key, out var weapon))
            {
                _mounted.Items.Add(new LoadoutRow(weapon, entry.Value));
            }
        }
        _mounted.EndUpdate();

        var total = _entries.Values.Sum();
        var hardpointText = _unit.Definition.Hardpoints == 0
            ? "该平台以内部武器/弹药表示，不按外部硬点计数。"
            : $"资料库硬点：{_unit.Definition.Hardpoints}；当前挂载数量：{total}";
        _capacity.Text = hardpointText + (_sandbox ? "  沙盒允许超出硬点数，但会在单位详情中保留该差异。" : string.Empty);
    }

    private void Apply()
    {
        var total = _entries.Values.Sum();
        if (!_sandbox && _unit.Definition.Hardpoints > 0 && total > _unit.Definition.Hardpoints)
        {
            MessageBox.Show(this, "当前挂载数量超过资料库硬点数。自由对抗请减少数量；沙盒可开启实验挂载。", "挂载不符合部署规则", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Result = _entries.Select(entry => new LoadoutEntry(entry.Key, entry.Value)).ToArray();
        DialogResult = DialogResult.OK;
        Close();
    }

    public IReadOnlyList<LoadoutEntry> Result { get; private set; } = [];

    private sealed record LoadoutRow(WeaponDefinition Weapon, int Count)
    {
        public override string ToString() => $"{Weapon.Name} × {Count}    · {Weapon.Role} · {SimulationWorld.FormatDistance(Weapon.RangeKm)} · {Weapon.Guidance}";
    }

    private static Button Button(string text) => new()
    {
        Text = text,
        AutoSize = true,
        BackColor = Color.FromArgb(56, 78, 106),
        ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat,
        Padding = new Padding(8, 3, 8, 3)
    };
}
