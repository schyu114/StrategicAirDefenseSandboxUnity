using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;

namespace StrategicAirDefenseSandbox;

internal static class DesktopPresentationSelfTest
{
    public static int Run()
    {
        try
        {
            VerifyDeploymentCatalogPresentation();
            VerifyDeploymentCatalogControls();
            VerifyLoadoutPresetEditor();
            VerifyFogOfWarTargetLabels();
            VerifyGeoreferencedRadarScopeRangeFallback();
            VerifyGeoreferencedRangeRingProjection();
            VerifyRadarConsoleControllerInvalidation();
            VerifyLogisticsControlPresentation();
            VerifyMixedLogisticsManifestPresentation();
            VerifyDirectPowerMapPresentation();
            VerifyNoInGameTerrainEditingControls();
            Console.WriteLine("DESKTOP PRESENTATION SELF-TEST PASSED: deployable catalogue data, live ListBox population, type filtering, authorable loadout preset application, row text, control layout, radar-console invalidation, finite logistics setup, mixed-manifest dispatch, direct power map relations and no-in-game terrain editing verified without showing a window.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("DESKTOP PRESENTATION SELF-TEST FAILED: " + exception.Message);
            return 1;
        }
    }

    private static void VerifyDeploymentCatalogPresentation()
    {
        var errors = new List<string>();
        var deployable = DataCatalog.GetDeployableUnits();
        var deployableIds = deployable.Select(definition => definition.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var visible = Form1.GetCatalogDefinitions("全部类型");
        var visibleIds = visible.Select(definition => definition.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!visibleIds.SetEquals(deployableIds))
        {
            errors.Add($"全部类型过滤和权威可部署目录不一致：visible={visibleIds.Count}; deployable={deployableIds.Count}");
        }

        foreach (var category in Form1.GetCatalogCategories())
        {
            var categoryRows = Form1.GetCatalogDefinitions(category);
            if (categoryRows.Length == 0)
            {
                errors.Add($"类型筛选“{category}”没有任何可部署单位，会显示空目录");
            }
            if (categoryRows.Any(definition => DataCatalog.DisplayKind(definition.Kind) != category))
            {
                errors.Add($"类型筛选“{category}”混入其它类别单位");
            }
        }

        foreach (var definition in deployable)
        {
            var displayText = Form1.FormatCatalogRowText(definition);
            if (displayText.Contains('\r') || displayText.Contains('\n'))
            {
                errors.Add($"目录固定行高项目包含换行，型号名称可能被裁掉：{definition.Id}");
            }
            if (!displayText.StartsWith(definition.Name, StringComparison.Ordinal))
            {
                errors.Add($"目录行首没有展示型号名称：{definition.Id} → {displayText}");
            }
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException("部署目录投影验证失败：" + string.Join("；", errors));
        }
    }

    private static void VerifyDeploymentCatalogControls()
    {
        using var form = new Form1(startSimulationTimer: false);
        Control[] controls = DescendantsAndSelf(form).ToArray();
        int expectedAllCount = DataCatalog.GetDeployableUnits().Count;
        ListBox catalog = controls.OfType<ListBox>()
            .SingleOrDefault(list => list.Items.Count == expectedAllCount)
            ?? throw new InvalidOperationException($"Form1 构造后的真实目录 ListBox 未填充：expected={expectedAllCount}。");
        ComboBox categoryPicker = controls.OfType<ComboBox>()
            .SingleOrDefault(combo => combo.Items.Cast<object>().Any(item => item?.ToString() == "全部类型"))
            ?? throw new InvalidOperationException("Form1 没有部署单位类型筛选 ComboBox。");
        Control catalogLayout = catalog.Parent
            ?? throw new InvalidOperationException("部署 ListBox 没有所属布局容器。");
        Control catalogPanel = catalogLayout.Parent
            ?? throw new InvalidOperationException("部署目录布局没有所属面板。");
        Label catalogHeader = catalogPanel.Controls.OfType<Label>()
            .SingleOrDefault(label => label.Text == "部署目录")
            ?? throw new InvalidOperationException("部署目录标题控件缺失。");

        Size[] windowSizes = [new Size(1510, 900), new Size(1180, 720)];
        string[] categories = Form1.GetCatalogCategories();
        foreach (Size windowSize in windowSizes)
        {
            form.ClientSize = windowSize;
            PerformLayoutTree(form);

            if (catalog.ClientSize.Width < 170 || catalog.ClientSize.Height < 100)
            {
                throw new InvalidOperationException(
                    $"部署目录在 {windowSize.Width}×{windowSize.Height} 客户区被压到不可用尺寸：{catalog.ClientSize.Width}×{catalog.ClientSize.Height}。");
            }
            if (catalogLayout.Bounds.IntersectsWith(catalogHeader.Bounds))
            {
                throw new InvalidOperationException(
                    $"部署目录列表容器在 {windowSize.Width}×{windowSize.Height} 与标题重叠：layout={catalogLayout.Bounds}; header={catalogHeader.Bounds}。");
            }
            foreach (Control sibling in catalogLayout.Parent.Controls)
            {
                if (sibling != catalogLayout && catalogLayout.Bounds.IntersectsWith(sibling.Bounds))
                {
                    throw new InvalidOperationException(
                        $"部署目录内容在 {windowSize.Width}×{windowSize.Height} 与同级控件重叠：layout={catalogLayout.Bounds}; sibling={sibling.Name}/{sibling.Bounds}。");
                }
            }

            for (int categoryIndex = 0; categoryIndex <= categories.Length; categoryIndex++)
            {
                categoryPicker.SelectedIndex = categoryIndex;
                PerformLayoutTree(catalogLayout);
                string category = categoryIndex == 0 ? "全部类型" : categories[categoryIndex - 1];
                UnitDefinition[] expected = Form1.GetCatalogDefinitions(category);
                string[] actualRows = catalog.Items.Cast<object>()
                    .Select(item => item.ToString() ?? string.Empty)
                    .ToArray();
                string[] expectedRows = expected.Select(Form1.FormatCatalogRowText).ToArray();
                if (!actualRows.SequenceEqual(expectedRows, StringComparer.Ordinal)
                    || (expectedRows.Length > 0 && catalog.SelectedItem is null))
                {
                    string actualFirst = actualRows.FirstOrDefault() ?? string.Empty;
                    string expectedFirst = expectedRows.FirstOrDefault() ?? string.Empty;
                    throw new InvalidOperationException(
                        $"真实部署列表在 {windowSize.Width}×{windowSize.Height} 的“{category}”筛选与目录源不一致：visible={actualRows.Length}; expected={expectedRows.Length}; first='{actualFirst}'; expectedFirst='{expectedFirst}'。");
                }
            }
        }
    }

    private static void VerifyLoadoutPresetEditor()
    {
        const string presetId = "r785_ui_authored_preset";
        const string weaponId = "agm65b";
        UnitDefinition template = DataCatalog.GetUnit("a10c");
        if (!template.CompatibleWeaponIds.Contains(weaponId, StringComparer.OrdinalIgnoreCase)
            || template.DefaultLoadout.Any(entry => string.Equals(entry.WeaponId, weaponId, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("The UI preset regression requires a compatible A-10 store absent from the default loadout.");
        }

        LoadoutPreset preset = new(presetId, "R785 UI Regression", "Synthetic hidden-window regression; not an operational loadout claim.",
            [new LoadoutEntry(weaponId, 1)]);
        UnitDefinition authoredDefinition = template with
        {
            Id = "r785-ui-test:a10c",
            Name = "R785 UI Preset Test A-10",
            LoadoutPresets = [preset]
        };
        var world = new SimulationWorld(seed: 785, catalog: SimulationContentCatalog.BuiltIn);
        world.SetBattlefieldSize(200.0, 200.0);
        Unit aircraft = world.Deploy(authoredDefinition, Faction.Defender, 100.0, 100.0, out string deployReason)
            ?? throw new InvalidOperationException("Could not create the hidden-window loadout preset test aircraft: " + deployReason);

        using var dialog = new LoadoutEditorDialog(aircraft, sandbox: true, world.Catalog);
        dialog.CreateControl();
        ComboBox picker = GetPrivateField<ComboBox>(dialog, "_presetPicker");
        object? selectedPreset = picker.Items.Cast<object>().FirstOrDefault(item =>
            item.ToString()?.Contains(presetId, StringComparison.OrdinalIgnoreCase) == true);
        if (selectedPreset is null)
        {
            throw new InvalidOperationException("The production loadout editor did not list the authored Core preset from the active catalog.");
		}

		picker.SelectedItem = selectedPreset;
		if (!dialog.TryLoadSelectedPreset(out string loadReason))
			throw new InvalidOperationException("The production loadout editor could not load the selected preset into its draft: " + loadReason);
		Dictionary<string, int> draftEntries = GetPrivateField<Dictionary<string, int>>(dialog, "_entries");
        if (draftEntries.Count != 1 || draftEntries.GetValueOrDefault(weaponId) != 1
            || aircraft.Loadout.Any(mounted => string.Equals(mounted.Definition.Id, weaponId, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("Selecting an authored preset must update only the real dialog draft, leaving the battlefield unit unchanged until Apply.");
        }

        Console.WriteLine($"DESKTOP-LOADOUT-PRESET-EDITOR preset={presetId} listed=true loadedIntoDraft=true liveUnitUnchanged=true");
    }

    private static void VerifyFogOfWarTargetLabels()
    {
        using var form = new Form1(startSimulationTimer: false);
        SimulationWorld world = GetPrivateField<SimulationWorld>(form, "_world");
        world.Mode = GameMode.FreeBattle;
        world.PlayerFaction = Faction.Defender;
        _ = world.Deploy(DataCatalog.GetUnit("hq"), Faction.Defender, 80, 350, out string hqReason)
            ?? throw new InvalidOperationException("Privacy regression could not deploy the defender headquarters: " + hqReason);
        Unit radar = world.Deploy(DataCatalog.GetUnit("container"), Faction.Defender, 100, 350, out string radarReason)
            ?? throw new InvalidOperationException("Privacy regression could not deploy the track-only HF radar: " + radarReason);
        Unit target = world.Deploy(DataCatalog.GetUnit("f16c"), Faction.Attacker, 430, 350, out string targetReason)
            ?? throw new InvalidOperationException("Privacy regression could not deploy the hostile aircraft: " + targetReason);
        Unit airport = world.Deploy(DataCatalog.GetUnit("airport"), Faction.Attacker, 520, 350, out string airportReason)
            ?? throw new InvalidOperationException("Privacy regression could not deploy the hostile airport: " + airportReason);
        if (!world.AddAirportLaunchOrder(airport, DataCatalog.GetUnit("f16c"), 5, out _, out string launchReason))
        {
            throw new InvalidOperationException("Privacy regression could not schedule the hostile sortie: " + launchReason);
        }
        target.HasEcm = false;
        target.AltitudeKm = 9;

        // Reproduce the real UI lifecycle: an enemy may be selected in the
        // deployment phase, then StartOrPause starts fog-of-war combat without
        // replacing that stale presentation reference.
        SetPrivateField(form, "_selectedUnit", target);
        MethodInfo startOrPause = typeof(Form1).GetMethod("StartOrPause", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Production Form1 start/pause handler was not found.");
        startOrPause.Invoke(form, null);
        if (!world.BattleStarted)
        {
            throw new InvalidOperationException("Privacy regression could not start Free Battle through the production Form1 command.");
        }

        var errors = new List<string>();
        RichTextBox details = GetPrivateField<RichTextBox>(form, "_details");
        if (details.Text.Contains(target.Definition.Name, StringComparison.Ordinal)
            || details.Text.Contains(target.Label, StringComparison.Ordinal))
        {
            errors.Add("开战前残留的敌方选择在自由对抗详情面板泄露真实单位信息：" + details.Text.Split('\n').FirstOrDefault());
        }

        ToolStripButton autoManual = GetPrivateField<ToolStripButton>(form, "_autoManual");
        bool autoControlBeforeUnauthorizedToggle = target.AutoControl;
        MethodInfo toggleAutoManual = typeof(Form1).GetMethod("ToggleAutoManual", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Production Form1 automatic/manual handler was not found.");
        toggleAutoManual.Invoke(form, null);
        if (autoManual.Enabled || target.AutoControl != autoControlBeforeUnauthorizedToggle)
        {
            errors.Add($"开战前残留的敌方选择仍可使用自动/手动按钮控制敌方单位（enabled={autoManual.Enabled}, automatic={autoControlBeforeUnauthorizedToggle}->{target.AutoControl}）。");
        }

        world.RefreshSensorTracksNow();

        RadarContact contact = world.GetPlayerUnitContact(target)
            ?? throw new InvalidOperationException("Track-only radar did not create a player-authorized contact.");
        if (contact.Detail != RadarContactDetail.Track || !contact.HasPrecisePosition
            || contact.Label.Contains(target.Definition.Name, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Privacy regression requires a precise but unclassified contact; detail={contact.Detail}, position={contact.HasPrecisePosition}, label={contact.Label}.");
        }

        MethodInfo handleMapClick = typeof(Form1).GetMethod("HandleMapClick", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Production Form1 map-click handler was not found.");
        ToolStripStatusLabel status = GetPrivateField<ToolStripStatusLabel>(form, "_status");
        handleMapClick.Invoke(form, [MouseButtons.Left, new PointF((float)target.X, (float)target.Y)]);
        string statusText = status.Text ?? string.Empty;
        if (!statusText.Contains(contact.Label, StringComparison.Ordinal)
            || statusText.Contains(target.Definition.Name, StringComparison.Ordinal))
        {
            errors.Add("敌方未知航迹的左键提示未沿用授权 contact label：" + statusText);
        }

        SetPrivateField(form, "_selectedUnit", radar);
        handleMapClick.Invoke(form, [MouseButtons.Right, new PointF((float)target.X, (float)target.Y)]);
        statusText = status.Text ?? string.Empty;
        if (!statusText.Contains(contact.Label, StringComparison.Ordinal)
            || statusText.Contains(target.Definition.Name, StringComparison.Ordinal))
        {
            errors.Add("手动目标状态栏通过实体类型泄露未知目标型号：" + statusText);
        }

        if (!details.Text.Contains(contact.Label, StringComparison.Ordinal)
            || details.Text.Contains(target.Label, StringComparison.Ordinal))
        {
            errors.Add("己方单位详情中的手动目标字段绕过授权航迹泄露真实型号：" + details.Text.Split('\n').FirstOrDefault());
        }
        string expectedMapCoordinates = $"地图坐标（map-km）：X={SimulationWorld.FormatMapCoordinateKm(radar.X)}, Y={SimulationWorld.FormatMapCoordinateKm(radar.Y)}";
        if (!details.Text.Contains(expectedMapCoordinates, StringComparison.Ordinal)
            || details.Text.Contains("坐标：100 km, 350 km", StringComparison.Ordinal))
        {
            errors.Add("单位状态把地图坐标当成地表距离显示，而不是标明 map-km 坐标：" + details.Text.Split('\n').FirstOrDefault());
        }
        if (SimulationWorld.FormatMapCoordinateLabelKm(250.125) != "250.125 map-km"
            || SimulationWorld.FormatMapExtentKm(800.5, 350.25) != "800.5 × 350.25 map-km")
        {
            errors.Add("桌面地图网格/范围标签把投影坐标误标成物理 km。");
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join("；", errors));
        }

        ListBox events = GetPrivateField<ListBox>(form, "_events");
        events.Items.Clear();
        world.Update(5.1);
        string[] visibleEvents = events.Items.Cast<object>()
            .Select(item => item?.ToString() ?? string.Empty)
            .ToArray();
        if (visibleEvents.Any(message => message.Contains("机场起飞", StringComparison.Ordinal)
            || message.Contains(target.Definition.Name, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException(
                "自由对抗中的事件日志泄露了未探测机场出动：" + string.Join(" | ", visibleEvents));
        }
    }

    private static void VerifyRadarConsoleControllerInvalidation()
    {
        var world = new SimulationWorld(seed: 529) { Mode = GameMode.Sandbox, IsPaused = true };
        Unit controller = world.Deploy(DataCatalog.GetUnit("patriot_mpq65"), Faction.Defender, 100, 350, out string controllerReason)
            ?? throw new InvalidOperationException("Radar-console lifecycle regression could not deploy its radar controller: " + controllerReason);
        _ = world.Deploy(DataCatalog.GetUnit("f16c"), Faction.Attacker, 150, 350, out string targetReason)
            ?? throw new InvalidOperationException("Radar-console lifecycle regression could not deploy its target: " + targetReason);
        world.RefreshSensorTracksNow();

        using var dialog = new RadarControlDialog(world, controller);
        ListBox tracks = GetPrivateField<ListBox>(dialog, "_tracks");
        if (tracks.Items.Count == 0)
        {
            throw new InvalidOperationException("Radar-console lifecycle regression did not produce a live enemy track before controller loss.");
        }

        tracks.SelectedIndex = 0;
        MethodInfo refreshTracks = typeof(RadarControlDialog).GetMethod("RefreshTracks", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Production radar-console refresh handler was not found.");
        refreshTracks.Invoke(dialog, null);
        Button fire = GetPrivateField<Button>(dialog, "_fire");
        if (!fire.Enabled)
        {
            throw new InvalidOperationException("Radar-console lifecycle regression did not enable the fire control for a selected live track.");
        }

        if (!world.RemoveUnit(controller, out string removeReason))
        {
            throw new InvalidOperationException("Radar-console lifecycle regression could not remove the active controller: " + removeReason);
        }

        refreshTracks.Invoke(dialog, null);
        RadarScopeControl scope = GetPrivateField<RadarScopeControl>(dialog, "_scope");
        ComboBox radarMode = GetPrivateField<ComboBox>(dialog, "_radarMode");
        Button[] enabledButtons = DescendantsAndSelf(dialog).OfType<Button>().Where(button => button.Enabled).ToArray();
        var errors = new List<string>();
        if (tracks.Items.Count != 0 || tracks.SelectedItem is not null || scope.Contacts.Count != 0 || scope.SelectedKey is not null)
        {
            errors.Add($"控制单位移除后雷达屏仍保留航迹/选择：rows={tracks.Items.Count}; scopeContacts={scope.Contacts.Count}; selected={tracks.SelectedItem is not null || scope.SelectedKey is not null}。");
        }
        if (enabledButtons.Length != 0 || radarMode.Enabled || scope.Enabled || tracks.Enabled)
        {
            errors.Add($"控制单位移除后仍有雷达操作控件启用：buttons={string.Join(',', enabledButtons.Select(button => button.Text))}; mode={radarMode.Enabled}; scope={scope.Enabled}; list={tracks.Enabled}。");
        }

        GetPrivateField<System.Windows.Forms.Timer>(dialog, "_refreshTimer").Stop();
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join("；", errors));
        }
    }

    private static void VerifyGeoreferencedRadarScopeRangeFallback()
    {
        var world = new SimulationWorld(seed: 654) { Mode = GameMode.Sandbox, IsPaused = true };
        BattlefieldPreset preset = DataCatalog.BattlefieldPresets.Single(candidate =>
            string.Equals(candidate.TerrainProfileId, "russia_ukraine_theater", StringComparison.OrdinalIgnoreCase));
        if (!world.ApplyBattlefieldPreset(preset, out string presetReason))
        {
            throw new InvalidOperationException("雷达圆屏距离回退回归无法应用俄乌地理图：" + presetReason);
        }

        double y = preset.HeightKm * 0.94;
        Unit controller = world.Deploy(DataCatalog.GetUnit("patriot_mpq65"), Faction.Defender,
            preset.WidthKm * 0.18, y, out string deployReason)
            ?? throw new InvalidOperationException("雷达圆屏距离回退回归无法部署控制单位：" + deployReason);
        double targetX = preset.WidthKm * 0.82;
        const double targetAltitudeKm = 0.0;
        double physicalRangeKm = world.MeasureDistance3DKm(
            controller.X, controller.Y, controller.AltitudeKm,
            targetX, y, targetAltitudeKm);
        double oldProjectedRangeKm = SimulationWorld.Distance(
            controller.X, controller.Y, targetX, y);
        if (!double.IsFinite(physicalRangeKm) || Math.Abs(physicalRangeKm - oldProjectedRangeKm) < 0.5)
        {
            throw new InvalidOperationException(
                $"俄乌高纬夹具没有区分地理斜距与 map-km：physical={physicalRangeKm:R} km, map={oldProjectedRangeKm:R} km。");
        }

        var contact = new RadarContact("known-position-no-range", "已知位置航迹", Faction.Attacker,
            targetX, y, targetAltitudeKm, double.NaN,
            world.MeasureInitialGameHeadingDegrees(controller.X, controller.Y, targetX, y),
            999, null, IsBallistic: false, RadarContactDetail.Identified, "测试航迹",
            RadarBand.None, IsNetworkTrack: false, IsPassiveRwr: false);
        if (!contact.HasPrecisePosition || contact.HasPreciseRange)
        {
            throw new InvalidOperationException("雷达圆屏回退夹具必须是精确位置、无精确测距航迹。");
        }

        using var scope = new RadarScopeControl { Controller = controller, World = world, Contacts = [contact] };
        const float radius = 200f;
        const double maximumRangeKm = 1500.0;
        var center = new PointF(300f, 300f);
        MethodInfo project = typeof(RadarScopeControl).GetMethod("ToScreen", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("雷达圆屏生产坐标投影函数不可用。");
        var point = (PointF)(project.Invoke(scope, [contact, center, radius, maximumRangeKm])
            ?? throw new InvalidOperationException("雷达圆屏没有返回目标位置。"));
        double renderedRangeKm = Math.Sqrt(
            Math.Pow(point.X - center.X, 2) + Math.Pow(point.Y - center.Y, 2))
            / radius * maximumRangeKm;
        if (Math.Abs(renderedRangeKm - physicalRangeKm) > 1E-3)
        {
            throw new InvalidOperationException(
                $"雷达圆屏无精确测距的定位航迹必须回退到共享地理斜距，而不能使用 map-km；rendered={renderedRangeKm:R} km, physical={physicalRangeKm:R} km, oldMap={oldProjectedRangeKm:R} km。");
        }

        scope.World = null;
        point = (PointF)(project.Invoke(scope, [contact, center, radius, maximumRangeKm])
            ?? throw new InvalidOperationException("缺少共享空间度量时雷达圆屏没有返回 bearing-only 提示。"));
        double unavailableMetricRadius = Math.Sqrt(
            Math.Pow(point.X - center.X, 2) + Math.Pow(point.Y - center.Y, 2));
        if (Math.Abs(unavailableMetricRadius - radius * 0.92) > 0.01)
        {
            throw new InvalidOperationException(
                $"精确测距、共享度量或高度不可用时应退回 bearing-only 外圈，禁止使用投影坐标生成距离：radius={unavailableMetricRadius:R}px。");
        }
    }

    private static void VerifyGeoreferencedRangeRingProjection()
    {
        var world = new SimulationWorld(seed: 674) { Mode = GameMode.Sandbox, IsPaused = true };
        BattlefieldPreset preset = DataCatalog.BattlefieldPresets.Single(candidate =>
            string.Equals(candidate.TerrainProfileId, "russia_ukraine_theater", StringComparison.OrdinalIgnoreCase));
        if (!world.ApplyBattlefieldPreset(preset, out string presetReason))
        {
            throw new InvalidOperationException("地理范围圈回归无法应用俄乌战区：" + presetReason);
        }

        const double rangeKm = 25.0;
        double centerXKm = preset.WidthKm * 0.5;
        double northEdgeYKm = preset.HeightKm;
        double legacyEastRangeKm = world.MeasureSurfaceDistanceKm(
            centerXKm, northEdgeYKm, centerXKm + rangeKm, northEdgeYKm);
        if (Math.Abs(legacyEastRangeKm - rangeKm) < 1.0)
        {
            throw new InvalidOperationException(
                $"俄乌北缘夹具未能复现投影圆与实际地表距离的明显差异：legacy={legacyEastRangeKm:R} km; expected={rangeKm:R} km。");
        }

        var projectedRing = new List<(double XKm, double YKm)>();
        const int segmentCount = 48;
        if (!MapCanvas.PopulateGeodesicRangeRingPoints(world, projectedRing,
                centerXKm, northEdgeYKm, rangeKm, segmentCount)
            || projectedRing.Count != segmentCount + 1)
        {
            throw new InvalidOperationException("桌面生产范围圈路径未能生成完整的地理弧段。");
        }

        double maximumRangeErrorKm = 0.0;
        for (int index = 0; index < segmentCount; index++)
        {
            (double xKm, double yKm) = projectedRing[index];
            double actualRangeKm = world.MeasureSurfaceDistanceKm(centerXKm, northEdgeYKm, xKm, yKm);
            maximumRangeErrorKm = Math.Max(maximumRangeErrorKm, Math.Abs(actualRangeKm - rangeKm));
        }

        (double firstXKm, double firstYKm) = projectedRing[0];
        (double lastXKm, double lastYKm) = projectedRing[^1];
        double closureErrorKm = world.MeasureSurfaceDistanceKm(firstXKm, firstYKm, lastXKm, lastYKm);
        if (maximumRangeErrorKm > 1E-7 || closureErrorKm > 1E-9)
        {
            throw new InvalidOperationException(
                $"桌面地理范围圈没有保持真实地表半径或闭合：maxError={maximumRangeErrorKm:R} km; closure={closureErrorKm:R} km; legacyEast={legacyEastRangeKm:R} km。");
        }

        var planarWorld = new SimulationWorld(seed: 675);
        if (!MapCanvas.PopulateGeodesicRangeRingPoints(planarWorld, projectedRing, 400.0, 280.0,
                rangeKm, segmentCount)
            || projectedRing.Count != segmentCount + 1)
        {
            throw new InvalidOperationException("无地理框架的平面范围圈兼容路径未生成。");
        }

        double maximumPlanarErrorKm = 0.0;
        for (int index = 0; index < segmentCount; index++)
        {
            (double xKm, double yKm) = projectedRing[index];
            double actualRangeKm = planarWorld.MeasureSurfaceDistanceKm(400.0, 280.0, xKm, yKm);
            maximumPlanarErrorKm = Math.Max(maximumPlanarErrorKm, Math.Abs(actualRangeKm - rangeKm));
        }
        if (maximumPlanarErrorKm > 1E-9)
        {
            throw new InvalidOperationException(
                $"范围圈回退破坏了非地理地图原有平面坐标语义：maxError={maximumPlanarErrorKm:R} km。");
        }

        Console.WriteLine($"DESKTOP-GEODETIC-RANGE-RING: segments={segmentCount}; range={rangeKm:R}km; legacyNorthEast={legacyEastRangeKm:R}km; maxGeodeticError={maximumRangeErrorKm:R}km; planarError={maximumPlanarErrorKm:R}km; closed={closureErrorKm:R}km");
    }

    private static void VerifyLogisticsControlPresentation()
    {
        var world = new SimulationWorld(seed: 2719)
        {
            Mode = GameMode.FreeBattle,
            PlayerFaction = Faction.Defender,
            IsPaused = true
        };
        Unit headquarters = world.Deploy(DataCatalog.GetUnit("hq"), Faction.Defender, 100.0, 350.0, out string reason)
            ?? throw new InvalidOperationException(reason);
        Unit friendlyWarehouse = world.Deploy(DataCatalog.GetUnit("m1075_pls"), Faction.Defender, 100.2, 350.0, out reason)
            ?? throw new InvalidOperationException(reason);
        Unit friendlyTruck = world.Deploy(DataCatalog.GetUnit("m1075_pls"), Faction.Defender, 100.4, 350.0, out reason)
            ?? throw new InvalidOperationException(reason);
        Unit friendlyHelicopter = world.Deploy(DataCatalog.GetUnit("ch47f"), Faction.Defender, 100.6, 350.0, out reason)
            ?? throw new InvalidOperationException(reason);
        Unit enemyTruck = world.Deploy(DataCatalog.GetUnit("m1075_pls"), Faction.Attacker, 102.0, 350.0, out reason)
            ?? throw new InvalidOperationException(reason);
        if (!enemyTruck.IsAlive
            || !world.ConfigureLogisticsStorage(headquarters, 20_000.0, out reason)
            || !world.ConfigureLogisticsStorage(friendlyWarehouse, 20_000.0, out reason)
            || !world.SetLogisticsStock(headquarters, SimulationWorld.GetLogisticsMaterialId("mim104c"), 2, out reason))
        {
            throw new InvalidOperationException("后勤情景预配置失败：" + reason);
        }

        using (var form = new Form1(startSimulationTimer: false))
        {
            ToolStripButton? logisticsButton = DescendantsAndSelf(form).OfType<ToolStrip>()
                .SelectMany(strip => strip.Items.OfType<ToolStripButton>())
                .SingleOrDefault(button => button.Text == "后勤");
            if (logisticsButton is null)
            {
                throw new InvalidOperationException("主工具栏没有“后勤”入口。");
            }
        }

        using (var setupDialog = new LogisticsControlDialog(world))
        {
            Control[] controls = DescendantsAndSelf(setupDialog).ToArray();
            ComboBox materialPicker = controls.OfType<ComboBox>().Single(control => control.Name == "logisticsStockMaterial");
            ComboBox carrierPicker = controls.OfType<ComboBox>().Single(control => control.Name == "logisticsTransporter");
            Button capacityButton = controls.OfType<Button>().Single(control => control.Name == "logisticsApplyStorage");
            Button stockButton = controls.OfType<Button>().Single(control => control.Name == "logisticsApplyStock");
            if (materialPicker.Items.Count == 0
                || materialPicker.Items.Cast<LogisticsMaterialDefinition>().All(material => material.WeaponId != "mim104c")
                || carrierPicker.Items.Count != 4
                || carrierPicker.Items.Cast<Unit>().Count(unit => unit.Faction == Faction.Defender) != 3
                || carrierPicker.Items.Cast<Unit>().Count(unit => unit.Faction == Faction.Attacker) != 1
                || !carrierPicker.Items.Cast<Unit>().Any(unit => unit.Id == friendlyHelicopter.Id)
                || !capacityButton.Enabled || !stockButton.Enabled)
            {
                throw new InvalidOperationException("部署阶段后勤窗口未显示可用目录物资、双方已部署运输单位，或错误锁定有限库存配置。");
            }
            PerformLayoutTree(setupDialog);
            Control? summary = controls.SingleOrDefault(control => control.Name == "logisticsStockSummary");
            if (summary is null || summary.Width < 250 || summary.Height < 60)
            {
                throw new InvalidOperationException($"后勤库存快照在对话框布局中不可读：实际 {summary?.Width ?? -1}×{summary?.Height ?? -1}，要求至少 250×60。");
            }
        }

        if (!world.StartFreeBattle(out reason))
        {
            throw new InvalidOperationException("无法进入部署锁定回归：" + reason);
        }
        using var battleDialog = new LogisticsControlDialog(world);
        Control[] battleControls = DescendantsAndSelf(battleDialog).ToArray();
        int visibleCarriers = battleControls.OfType<ComboBox>()
            .Single(control => control.Name == "logisticsTransporter").Items.Count;
        if (visibleCarriers != 3
            || battleControls.OfType<ComboBox>().Single(control => control.Name == "logisticsTransporter").Items
                .Cast<Unit>().Any(unit => unit.Faction != Faction.Defender)
            || battleControls.OfType<Button>().Single(control => control.Name == "logisticsApplyStorage").Enabled
            || battleControls.OfType<Button>().Single(control => control.Name == "logisticsApplyStock").Enabled
            || battleControls.OfType<ComboBox>().Single(control => control.Name == "logisticsSource").Items.Cast<Unit>().Any(unit => unit.Faction != Faction.Defender))
        {
            throw new InvalidOperationException("开战后的后勤界面必须锁定情景库存编辑并仅显示己方来源与运输车。");
        }
    }

    private static void VerifyMixedLogisticsManifestPresentation()
    {
        var world = new SimulationWorld(seed: 2026111103)
        {
            Mode = GameMode.Sandbox,
            IsPaused = true
        };
        Unit root = world.Deploy(world.Catalog.GetUnit("patriot_ecs_cp"), Faction.Defender,
            100.0, 350.0, out string reason) ?? throw new InvalidOperationException(reason);
        Unit store = world.DeployWithCommandRoot(world.Catalog.GetUnit("patriot_m985_tl"),
            Faction.Defender, 100.0, 350.0, root, out reason) ?? throw new InvalidOperationException(reason);
        Unit source = world.Deploy(world.Catalog.GetUnit("m1075_pls"), Faction.Defender,
            100.0, 350.0, out reason) ?? throw new InvalidOperationException(reason);
        Unit transporter = world.Deploy(world.Catalog.GetUnit("m1075_pls"), Faction.Defender,
            100.0, 350.0, out reason) ?? throw new InvalidOperationException(reason);
        Unit presentationAirport = world.Deploy(world.Catalog.GetUnit("airport"), Faction.Defender,
            100.0, 350.0, out reason) ?? throw new InvalidOperationException(reason);
        Unit fixedWingTransporter = world.Deploy(world.Catalog.GetUnit("c130j30"), Faction.Defender,
            100.0, 350.0, out reason) ?? throw new InvalidOperationException(reason);
        fixedWingTransporter.AircraftPhysics.GroundState = AircraftGroundState.Parked;
        fixedWingTransporter.AircraftPhysics.GroundAirportId = presentationAirport.Id;
        fixedWingTransporter.AirMission = AirMissionState.Combat;
        fixedWingTransporter.DirectFlightControl = false;
        Unit rotaryTransporter = world.Deploy(world.Catalog.GetUnit("ch47f"), Faction.Defender,
            100.0, 350.0, out reason) ?? throw new InvalidOperationException(reason);
        rotaryTransporter.AircraftPhysics.GroundState = AircraftGroundState.Parked;
        rotaryTransporter.AirMission = AirMissionState.Combat;
        rotaryTransporter.DirectFlightControl = false;
        LogisticsMaterialDefinition pac2 = world.Catalog.LogisticsMaterials.Single(material => material.WeaponId == "mim104c");
        LogisticsMaterialDefinition spareParts = world.Catalog.LogisticsMaterials.Single(material =>
            material.Id == LogisticsMaterialCatalog.SparePartsGram);
        if (!world.ConfigureLogisticsStorage(store, 50_000.0, out reason)
            || !world.ConfigureLogisticsStorage(source, 50_000.0, out reason)
            || !world.SetLogisticsStock(source, pac2.Id, 1, out reason)
            || !world.SetLogisticsStock(source, spareParts.Id, 1, out reason))
        {
            throw new InvalidOperationException("混合货单 UI 情景预配置失败：" + reason);
        }

        using var dialog = new LogisticsControlDialog(world);
        PerformLayoutTree(dialog);
        Control[] controls = DescendantsAndSelf(dialog).ToArray();
        TableLayoutPanel fields = controls.OfType<TableLayoutPanel>().Single(control => control.Name == "logisticsTransferFields");
        ComboBox transporterPicker = controls.OfType<ComboBox>().Single(control => control.Name == "logisticsTransporter");
        ComboBox sourcePicker = controls.OfType<ComboBox>().Single(control => control.Name == "logisticsSource");
        ComboBox destinationPicker = controls.OfType<ComboBox>().Single(control => control.Name == "logisticsDestination");
        ComboBox materialPicker = controls.OfType<ComboBox>().Single(control => control.Name == "logisticsTransferMaterial");
        NumericUpDown countPicker = controls.OfType<NumericUpDown>().Single(control => control.Name == "logisticsTransferCount");
        CheckBox commandGroupTarget = controls.OfType<CheckBox>().Single(control => control.Name == "logisticsCommandGroupTarget");
        ListBox manifest = controls.OfType<ListBox>().Single(control => control.Name == "logisticsTransferManifest");
        Button addLine = controls.OfType<Button>().Single(control => control.Name == "logisticsAddManifestLine");

        if (fields.RowCount != 7 || fields.Controls.Cast<Control>().Any(control =>
                fields.GetRow(control) < 0 || fields.GetRow(control) >= fields.RowCount)
            || !commandGroupTarget.Enabled || !addLine.Enabled)
        {
            throw new InvalidOperationException("混合货单界面必须使用有效表格行、显示编组目标并启用目录物资加入操作。");
        }

        if (!transporterPicker.Items.Cast<Unit>().Any(unit => unit.Id == fixedWingTransporter.Id)
            || !transporterPicker.Items.Cast<Unit>().Any(unit => unit.Id == rotaryTransporter.Id))
        {
            throw new InvalidOperationException("后勤面板运输工具下拉列表必须完整展示陆运、固定翼空运与旋翼空运平台。");
        }

        transporterPicker.SelectedItem = transporterPicker.Items.Cast<Unit>().Single(unit => unit.Id == transporter.Id);
        sourcePicker.SelectedItem = sourcePicker.Items.Cast<Unit>().Single(unit => unit.Id == source.Id);
        commandGroupTarget.Checked = true;
        destinationPicker.SelectedItem = destinationPicker.Items.Cast<Unit>().Single(unit => unit.Id == root.Id);
        countPicker.Value = 1;
        materialPicker.SelectedItem = materialPicker.Items.Cast<LogisticsMaterialDefinition>()
            .Single(material => material.Id == pac2.Id);
        InvokePrivateMethod(dialog, "AddOrUpdateTransferManifestLine");
        materialPicker.SelectedItem = materialPicker.Items.Cast<LogisticsMaterialDefinition>()
            .Single(material => material.Id == spareParts.Id);
        InvokePrivateMethod(dialog, "AddOrUpdateTransferManifestLine");
        materialPicker.SelectedItem = materialPicker.Items.Cast<LogisticsMaterialDefinition>()
            .Single(material => material.Id == pac2.Id);
        InvokePrivateMethod(dialog, "AddOrUpdateTransferManifestLine");

        if (manifest.Items.Count != 2
            || manifest.Items.Cast<object>().Select(item => item.ToString()).Count(label => label?.Contains("×1", StringComparison.Ordinal) == true) != 2)
        {
            throw new InvalidOperationException("货单应保留两种不同物资，重复添加同一物资只更新原行而不能制造重复行。");
        }

        InvokePrivateMethod(dialog, "StartTransfer");
        LogisticsTransferTask? task = transporter.LogisticsTransferTask;
        if (!commandGroupTarget.Checked
            || task is null
            || task.DestinationCommandRootUnitId != root.Id
            || task.DestinationUnitId != store.Id
            || task.Items.Count != 2
            || task.Items.Any(item => item.PlannedCount != 1)
            || world.GetAvailableLogisticsStock(source, pac2.Id) != 0
            || world.GetAvailableLogisticsStock(source, spareParts.Id) != 0)
        {
            throw new InvalidOperationException("窗口提交必须调用真实混合货单/编组收货命令，并产生来源预留及具体实体仓绑定。");
        }

        string taskProjection = controls.OfType<TextBox>().Single(control => control.Name == "logisticsTaskSummary").Text;
        if (!taskProjection.Contains(root.Label, StringComparison.Ordinal)
            || !taskProjection.Contains(store.Label, StringComparison.Ordinal)
            || !taskProjection.Contains(pac2.Name, StringComparison.Ordinal)
            || !taskProjection.Contains(spareParts.Name, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("任务状态必须同时显示编组根、真实接收仓和逐项混合货单计划。");
        }
    }

    private static T GetPrivateField<T>(object instance, string fieldName)
    {
        FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"Private field {fieldName} was not found on {instance.GetType().Name}.");
        return field.GetValue(instance) is T value
            ? value
            : throw new InvalidOperationException($"Private field {fieldName} is not {typeof(T).Name}.");
    }

    private static void SetPrivateField<T>(object instance, string fieldName, T value)
    {
        FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"Private field {fieldName} was not found on {instance.GetType().Name}.");
        field.SetValue(instance, value);
    }

    private static void InvokePrivateMethod(object instance, string methodName)
    {
        MethodInfo method = instance.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"Private method {methodName} was not found on {instance.GetType().Name}.");
        method.Invoke(instance, null);
    }

    private static IEnumerable<Control> DescendantsAndSelf(Control root)
    {
        yield return root;
        foreach (Control child in root.Controls)
        {
            foreach (Control descendant in DescendantsAndSelf(child))
            {
                yield return descendant;
            }
        }
    }

    private static void PerformLayoutTree(Control root)
    {
        root.PerformLayout();
        foreach (Control child in root.Controls)
        {
            PerformLayoutTree(child);
        }
    }

    private static void VerifyDirectPowerMapPresentation()
    {
        using var form = new Form1(startSimulationTimer: false);
        SimulationWorld world = GetPrivateField<SimulationWorld>(form, "_world");
        MapCanvas map = GetPrivateField<MapCanvas>(form, "_map");
        RichTextBox details = GetPrivateField<RichTextBox>(form, "_details");
        MethodInfo refreshDetails = typeof(Form1).GetMethod("RefreshDetails", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Form1.RefreshDetails was not found.");

        world.SetBattlefieldSize(100.0, 100.0);
        Unit commandRoot = world.Deploy(DataCatalog.GetUnit("patriot_ecs_cp"), Faction.Defender, 50.0, 50.0, out string reason)
            ?? throw new InvalidOperationException("Failed to deploy ECS: " + reason);
        Unit generator = world.Deploy(DataCatalog.GetUnit("mep806b_generator"), Faction.Defender, 50.1, 50.0, out reason)
            ?? throw new InvalidOperationException("Failed to deploy generator: " + reason);
        Unit radar = world.Deploy(DataCatalog.GetUnit("patriot_mpq65"), Faction.Defender, 50.2, 50.0, out reason)
            ?? throw new InvalidOperationException("Failed to deploy radar: " + reason);

        // 1. 初始未连接电源状态
        SetPrivateField(form, "_selectedUnit", radar);
        map.SelectedUnit = radar;
        refreshDetails.Invoke(form, null);

        string unlinkedText = details.Text;
        if (!unlinkedText.Contains("供电：外接 45 kW", StringComparison.Ordinal)
            || !unlinkedText.Contains("未连接直接电源", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("未连接直接电源时的雷达供电摘要未显示正确状态：" + unlinkedText);
        }

        var relations = new List<DirectPowerRelationPresentation>();
        if (map.TryGetSelectedDirectPowerRelations(relations) || relations.Count != 0)
        {
            throw new InvalidOperationException("未建立直接供电连接时不得生成供电关系线。");
        }

        // 2. 建立有效直接供电连接
        if (!world.TryConnectPowerSource(generator, radar, out string connectReason))
        {
            throw new InvalidOperationException("供电连接建立失败：" + connectReason);
        }

        // 选中 radar 验证供电关系线
        refreshDetails.Invoke(form, null);
        string poweredText = details.Text;
        if (!poweredText.Contains("供电：外接 45 kW", StringComparison.Ordinal)
            || !poweredText.Contains($"来源 {generator.Label}", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("正常供电时的雷达供电摘要未显示来源：" + poweredText);
        }

        if (!map.TryGetSelectedDirectPowerRelations(relations) || relations.Count != 1)
        {
            throw new InvalidOperationException("选中用电单位时未能获取到供电关系线。");
        }
        DirectPowerRelationPresentation r = relations[0];
        if (r.SourceUnit != generator || r.ConsumerUnit != radar
            || r.PowerStatus.Availability != UnitPowerAvailability.Powered
            || r.PowerStatus.IsBackupPower
            || r.LineColor != Color.FromArgb(200, 30, 200, 220)
            || r.LineDashStyle != DashStyle.Solid
            || r.SourceScreenPoint != map.ToScreen(generator.X, generator.Y)
            || r.ConsumerScreenPoint != map.ToScreen(radar.X, radar.Y))
        {
            throw new InvalidOperationException("正常供电关系线属性或端点坐标不匹配。");
        }

        // 选中 generator 验证供电关系线
        SetPrivateField(form, "_selectedUnit", generator);
        map.SelectedUnit = generator;
        refreshDetails.Invoke(form, null);
        string genText = details.Text;
        if (!genText.Contains("电源：额定 60 kW", StringComparison.Ordinal)
            || !genText.Contains("直连负载 45 kW", StringComparison.Ordinal)
            || !genText.Contains("实际供电 45 kW", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("电源单位供电摘要未显示额定/负载/实际供电：" + genText);
        }

        if (!map.TryGetSelectedDirectPowerRelations(relations) || relations.Count != 1)
        {
            throw new InvalidOperationException("选中电源单位时未能获取到供电关系线。");
        }
        if (relations[0].SourceUnit != generator || relations[0].ConsumerUnit != radar)
        {
            throw new InvalidOperationException("选中电源单位时供电关系线端点不正确。");
        }

        // 3. 移动 generator 导致距离超限，进入备用储能供电
        generator.X = 55.0;
        SetPrivateField(form, "_selectedUnit", radar);
        map.SelectedUnit = radar;
        refreshDetails.Invoke(form, null);
        if (!map.TryGetSelectedDirectPowerRelations(relations) || relations.Count != 1)
        {
            throw new InvalidOperationException("超距进入备用储能时未能获取到供电关系线。");
        }
        r = relations[0];
        if (!r.PowerStatus.IsBackupPower
            || r.LineColor != Color.FromArgb(220, 255, 195, 40)
            || r.LineDashStyle != DashStyle.Dash
            || r.SourceScreenPoint != map.ToScreen(generator.X, generator.Y))
        {
            throw new InvalidOperationException("备用储能供电关系线样式或移动端点未正确反映。");
        }

        // 4. 模拟时间推进使备用储能耗尽，进入断供
        radar.PowerBackupEnergyKwh = 0.0;
        refreshDetails.Invoke(form, null);
        if (!map.TryGetSelectedDirectPowerRelations(relations) || relations.Count != 1)
        {
            throw new InvalidOperationException("断供后未能获取到断供状态关系线。");
        }
        r = relations[0];
        if (r.PowerStatus.Availability != UnitPowerAvailability.Unpowered
            || r.LineColor != Color.FromArgb(220, 240, 70, 70)
            || r.LineDashStyle != DashStyle.Dot)
        {
            throw new InvalidOperationException("断供供电关系线样式未正确反映。");
        }

        // 5. 显式断开直接供电
        if (!world.TryDisconnectPowerSource(radar, out string disconnectReason))
        {
            throw new InvalidOperationException("供电断开失败：" + disconnectReason);
        }
        if (map.TryGetSelectedDirectPowerRelations(relations) || relations.Count != 0)
        {
            throw new InvalidOperationException("断开供电后仍残留供电关系线。");
        }

        // 6. 战场切换隔离：创建新世界并不串联旧世界选中的孤立单位
        var replacementWorld = new SimulationWorld(seed: 2026111402)
        {
            Mode = GameMode.Sandbox,
            PlayerFaction = Faction.Defender,
            IsPaused = true
        };
        replacementWorld.SetBattlefieldSize(100.0, 100.0);
        var replacementMap = new MapCanvas { World = replacementWorld, SelectedUnit = radar };
        // 此时 replacementMap 选中了旧 world 中的 radar
        if (replacementMap.TryGetSelectedDirectPowerRelations(relations) || relations.Count != 0)
        {
            throw new InvalidOperationException("新世界的画布选中旧世界单位引用时不得生成供电关系线。");
        }

        Console.WriteLine("DESKTOP-DIRECT-POWER-PRESENTATION powered/backup/outage/disconnect/world-switch=PASS");
    }

    private static void VerifyNoInGameTerrainEditingControls()
    {
        using var form = new Form1(startSimulationTimer: false);
        List<Control> allControls = DescendantsAndSelf(form).ToList();

        string[] prohibitedKeywords = ["brush", "terrainedit", "terraingenerat", "elevationbrush", "heighterase", "smoothbrush"];
        foreach (Control control in allControls)
        {
            string name = (control.Name ?? string.Empty).ToLowerInvariant();
            string text = (control.Text ?? string.Empty).ToLowerInvariant();
            foreach (string keyword in prohibitedKeywords)
            {
                if (name.Contains(keyword) || text.Contains("地形编辑") || text.Contains("笔刷") || text.Contains("修改高程"))
                {
                    throw new InvalidOperationException($"游戏内界面违规包含地形编辑控件：Name={control.Name}, Text={control.Text}, Keyword={keyword}");
                }
            }
        }

        // 检查菜单栏/工具栏项目
        foreach (Control control in allControls)
        {
            if (control is ToolStrip toolStrip)
            {
                foreach (ToolStripItem item in toolStrip.Items)
                {
                    AssertNoTerrainEditingMenuItems(item, prohibitedKeywords);
                }
            }
        }

        // 验证底层地形数据读取与物理计算链路依然完整工作（未因移除编辑入口而受损）
        SimulationWorld world = GetPrivateField<SimulationWorld>(form, "_world");
        TerrainSample sample = world.GetTerrainAt(world.MapWidthKm * 0.5, world.MapHeightKm * 0.5);
        if (!sample.IsKnown)
        {
            throw new InvalidOperationException("移除游戏内地形编辑后，基础地形读取链路必须继续工作。");
        }

        Console.WriteLine("DESKTOP-NO-INGAME-TERRAIN-EDITING controls=0 menus=0 terrain-query=PASS");
    }

    private static void AssertNoTerrainEditingMenuItems(ToolStripItem item, string[] prohibitedKeywords)
    {
        string name = (item.Name ?? string.Empty).ToLowerInvariant();
        string text = (item.Text ?? string.Empty).ToLowerInvariant();
        foreach (string keyword in prohibitedKeywords)
        {
            if (name.Contains(keyword) || text.Contains("地形编辑") || text.Contains("笔刷") || text.Contains("修改高程"))
            {
                throw new InvalidOperationException($"菜单栏违规包含地形编辑项：Name={item.Name}, Text={item.Text}");
            }
        }
        if (item is ToolStripDropDownItem dropDown && dropDown.HasDropDownItems)
        {
            foreach (ToolStripItem subItem in dropDown.DropDownItems)
            {
                AssertNoTerrainEditingMenuItems(subItem, prohibitedKeywords);
            }
        }
    }
}
