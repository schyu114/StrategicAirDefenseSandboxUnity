namespace StrategicAirDefenseSandbox;

public sealed class BattlefieldSizeDialog : Form
{
    private readonly NumericUpDown _width;
    private readonly NumericUpDown _height;
    private readonly ComboBox _presets;

    public BattlefieldSizeDialog(SimulationWorld world)
    {
        Text = "战场大小";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 255);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.FromArgb(25, 34, 48);
        ForeColor = Color.White;

        var intro = new Label
        {
            Dock = DockStyle.Top,
            Height = 50,
            Padding = new Padding(14, 10, 14, 0),
            Text = "设置战略地图物理尺寸。地图缩放会自动重新适配；已部署单位超出边界时会被收拢到边界内。",
            ForeColor = Color.FromArgb(214, 228, 241),
            BackColor = BackColor
        };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 4, 14, 8),
            ColumnCount = 2,
            RowCount = 3,
            BackColor = BackColor
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));

        _presets = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(42, 54, 72), ForeColor = Color.White };
        _width = Number(world.MapWidthKm, SimulationWorld.MinimumMapWidthKm, SimulationWorld.MaximumMapWidthKm);
        _height = Number(world.MapHeightKm, SimulationWorld.MinimumMapHeightKm, SimulationWorld.MaximumMapHeightKm);
        _presets.Items.AddRange(
        [
            new MapPreset("小型 · 500 × 350 km", 500, 350),
            new MapPreset("标准 · 1000 × 700 km", 1000, 700),
            new MapPreset("大型 · 1600 × 1120 km", 1600, 1120),
            new MapPreset("超大 · 2500 × 1750 km", 2500, 1750)
        ]);
        _presets.SelectedIndexChanged += (_, _) =>
        {
            if (_presets.SelectedItem is MapPreset preset)
            {
                _width.Value = (decimal)preset.WidthKm;
                _height.Value = (decimal)preset.HeightKm;
            }
        };

        AddRow(table, 0, "预设", _presets);
        AddRow(table, 1, "宽度（km）", _width);
        AddRow(table, 2, "高度（km）", _height);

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
        var apply = Button("应用战场大小");
        apply.Click += (_, _) =>
        {
            WidthKm = (double)_width.Value;
            HeightKm = (double)_height.Value;
            DialogResult = DialogResult.OK;
            Close();
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(apply);

        Controls.Add(table);
        Controls.Add(intro);
        Controls.Add(buttons);
        AcceptButton = apply;
        CancelButton = cancel;
    }

    public double WidthKm { get; private set; }
    public double HeightKm { get; private set; }

    private static NumericUpDown Number(double value, double minimum, double maximum) => new()
    {
        Dock = DockStyle.Fill,
        Minimum = (decimal)minimum,
        Maximum = (decimal)maximum,
        Increment = 50,
        DecimalPlaces = 0,
        Value = Math.Clamp((decimal)value, (decimal)minimum, (decimal)maximum),
        BackColor = Color.FromArgb(42, 54, 72),
        ForeColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle
    };

    private static void AddRow(TableLayoutPanel table, int row, string label, Control control)
    {
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        table.Controls.Add(new Label { Text = label, ForeColor = Color.FromArgb(208, 220, 235), Anchor = AnchorStyles.Left, AutoSize = true }, 0, row);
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

    private sealed record MapPreset(string Label, double WidthKm, double HeightKm)
    {
        public override string ToString() => Label;
    }
}
