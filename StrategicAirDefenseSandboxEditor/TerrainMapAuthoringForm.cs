using System.Runtime.InteropServices;
using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal sealed class TerrainMapAuthoringForm : Form
{
	private readonly FlowLayoutPanel _toolbar = new()
	{
		Dock = DockStyle.Top,
		AutoSize = true,
		WrapContents = true,
		Padding = new Padding(6),
		BackColor = SystemColors.Control
	};
	private readonly ComboBox _builtInMaps = new()
	{
		DropDownStyle = ComboBoxStyle.DropDownList,
		Width = 230
	};
	private readonly Button _createBuiltInButton = new() { Text = "从内置地图创建副本", AutoSize = true };
	private readonly Button _openButton = new() { Text = "打开 .sasmap…", AutoSize = true };
	private readonly Button _restoreDraftButton = new() { Text = "恢复草稿…", AutoSize = true };
	private readonly Button _saveButton = new() { Text = "另存为 .sasmap…", AutoSize = true, Enabled = false };
	private readonly Button _undoButton = new() { Text = "撤销", AutoSize = true, Enabled = false };
	private readonly Button _redoButton = new() { Text = "重做", AutoSize = true, Enabled = false };
	private readonly ComboBox _brushMode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 105 };
	private readonly ComboBox _editingLayer = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 142 };
	private readonly TabControl _featureTabs = new() { Dock = DockStyle.Fill };
	private readonly ListBox _terrainFeatureList = new() { Dock = DockStyle.Fill, IntegralHeight = false };
	private readonly TextBox _terrainFeatureLabel = new() { Width = 190, Text = "新地形区域" };
	private readonly ComboBox _terrainSurface = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
	private readonly NumericUpDown _terrainFeatureRadiusKm = CreateNumber(0.01M, 50000M, 5M, 3, 0.5M);
	private readonly NumericUpDown _terrainFeatureElevationKm = CreateNumber(0M, 3.5M, 0.5M, 2, 0.1M);
	private readonly NumericUpDown _terrainForestDensity = CreateNumber(0M, 1M, 0.7M, 2, 0.05M);
	private readonly Button _terrainFeatureApply = new() { Text = "添加 / 更新所选地形区域", AutoSize = true };
	private readonly Button _terrainFeatureRemove = new() { Text = "删除所选区域", AutoSize = true };
	private readonly ListBox _weatherFeatureList = new() { Dock = DockStyle.Fill, IntegralHeight = false };
	private readonly TextBox _weatherFeatureLabel = new() { Width = 190, Text = "新天气区域" };
	private readonly ComboBox _weatherType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
	private readonly NumericUpDown _weatherFeatureRadiusKm = CreateNumber(0.01M, 50000M, 20M, 3, 1M);
	private readonly NumericUpDown _weatherIntensity = CreateNumber(0.1M, 1M, 0.7M, 2, 0.05M);
	private readonly Button _weatherFeatureApply = new() { Text = "添加 / 更新所选天气区域", AutoSize = true };
	private readonly Button _weatherFeatureRemove = new() { Text = "删除所选区域", AutoSize = true };
	private readonly NumericUpDown _brushRadiusKm = new()
	{
		Minimum = 0.000001M,
		Maximum = 50000M,
		DecimalPlaces = 6,
		Increment = 0.5M,
		Value = 5M,
		Width = 82,
		ThousandsSeparator = true
	};
	private readonly Label _strengthLabel = new() { Text = "高度变化（米）", AutoSize = true, Padding = new Padding(0, 7, 0, 0) };
	private readonly NumericUpDown _brushStrength = new()
	{
		Minimum = 1,
		Maximum = 5000,
		Value = 100,
		Width = 78,
		ThousandsSeparator = true
	};
	private readonly PictureBox _preview = new()
	{
		Dock = DockStyle.Fill,
		SizeMode = PictureBoxSizeMode.Zoom,
		BackColor = Color.FromArgb(38, 42, 46),
		BorderStyle = BorderStyle.FixedSingle,
		Cursor = Cursors.Cross
	};
	private readonly Label _status = new()
	{
		Dock = DockStyle.Fill,
		AutoSize = true,
		Padding = new Padding(8),
		Text = "选择内置 DEM 或打开 .sasmap；升高、降低、整平、平滑会直接修改高程网格。"
	};
	private readonly ToolTip _toolTip = new();
	private readonly System.Windows.Forms.Timer _previewTimer = new() { Interval = 120 };
	private readonly System.Windows.Forms.Timer _recoveryTimer = new() { Interval = 30_000 };
	private readonly TerrainMapDraftRecoveryStore _recoveryStore;

	private TerrainMapAuthoringSession? _session;
	private bool _painting;
	private double _lastXRatio;
	private double _lastYRatio;
	private double _selectedXRatio;
	private double _selectedYRatio;
	private bool _hasSelectedMapPoint;

	public TerrainMapAuthoringForm(TerrainMapDraftRecoveryStore? recoveryStore = null)
	{
		_recoveryStore = recoveryStore ?? new TerrainMapDraftRecoveryStore(Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"StrategicAirDefenseSandbox", "TerrainDraftRecovery"));
		Text = "战略防空沙盒 — 独立地图与地形编辑器";
		StartPosition = FormStartPosition.CenterParent;
		MinimumSize = new Size(900, 650);
		Size = new Size(1320, 900);
		Font = new Font("Segoe UI", 9F);
		KeyPreview = true;
		BuildLayout();
		PopulateBuiltInMaps();
		WireEvents();
	}

	private void BuildLayout()
	{
		var root = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 1,
			RowCount = 3,
			Padding = new Padding(8)
		};
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		Controls.Add(root);

		_toolbar.Controls.Add(new Label { Text = "内置 DEM", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
		_toolbar.Controls.Add(_builtInMaps);
		_toolbar.Controls.Add(_createBuiltInButton);
		_toolbar.Controls.Add(_openButton);
		_toolbar.Controls.Add(_restoreDraftButton);
		_toolbar.Controls.Add(_saveButton);
		_toolbar.Controls.Add(_undoButton);
		_toolbar.Controls.Add(_redoButton);
		_toolbar.Controls.Add(new Label { Text = "地图编辑层", AutoSize = true, Padding = new Padding(8, 7, 0, 0) });
		_editingLayer.Items.AddRange(
		[
			new AuthoringLayerChoice(AuthoringLayer.Elevation, "高程笔刷"),
			new AuthoringLayerChoice(AuthoringLayer.TerrainFeature, "地形覆盖点位"),
			new AuthoringLayerChoice(AuthoringLayer.WeatherFeature, "天气区域点位")
		]);
		_editingLayer.SelectedIndex = 0;
		_toolTip.SetToolTip(_editingLayer, "高程层拖动绘制；地形/天气层单击地图选中心，再在右侧添加或更新区域。");
		_toolbar.Controls.Add(_editingLayer);
		_toolbar.Controls.Add(new Label { Text = "高程笔刷", AutoSize = true, Padding = new Padding(8, 7, 0, 0) });
		_brushMode.Items.AddRange(
		[
			new BrushModeChoice(TerrainBrushMode.Raise, "升高"),
			new BrushModeChoice(TerrainBrushMode.Lower, "降低"),
			new BrushModeChoice(TerrainBrushMode.Flatten, "整平"),
			new BrushModeChoice(TerrainBrushMode.Smooth, "平滑")
		]);
		_brushMode.SelectedIndex = 0;
		_toolbar.Controls.Add(_brushMode);
		_toolbar.Controls.Add(new Label { Text = "半径（km）", AutoSize = true, Padding = new Padding(4, 7, 0, 0) });
		_toolbar.Controls.Add(_brushRadiusKm);
		_toolbar.Controls.Add(_strengthLabel);
		_toolbar.Controls.Add(_brushStrength);
		root.Controls.Add(_toolbar, 0, 0);
		var workspace = new SplitContainer
		{
			Dock = DockStyle.Fill,
			Orientation = Orientation.Vertical,
			Size = new Size(1200, 700),
			FixedPanel = FixedPanel.Panel2
		};
		workspace.Panel1MinSize = 420;
		workspace.Panel2MinSize = 265;
		workspace.SplitterDistance = 900;
		workspace.Panel1.Controls.Add(_preview);
		BuildFeatureEditors();
		workspace.Panel2.Controls.Add(_featureTabs);
		root.Controls.Add(workspace, 0, 1);
		root.Controls.Add(_status, 0, 2);
	}

	private void BuildFeatureEditors()
	{
		var terrainPage = new TabPage("地形覆盖");
		terrainPage.Controls.Add(BuildFeatureEditorPanel(
			_terrainFeatureList, _terrainFeatureApply, _terrainFeatureRemove,
			("名称", _terrainFeatureLabel),
			("地表", _terrainSurface),
			("半径（km）", _terrainFeatureRadiusKm),
			("覆盖高程（km）", _terrainFeatureElevationKm),
			("森林密度", _terrainForestDensity)));
		foreach (TerrainSurface surface in Enum.GetValues<TerrainSurface>().Where(surface => surface != TerrainSurface.Unknown))
			_terrainSurface.Items.Add(new TerrainSurfaceChoice(surface));
		_terrainSurface.SelectedIndex = 0;
		_featureTabs.TabPages.Add(terrainPage);

		var weatherPage = new TabPage("局部天气");
		weatherPage.Controls.Add(BuildFeatureEditorPanel(
			_weatherFeatureList, _weatherFeatureApply, _weatherFeatureRemove,
			("名称", _weatherFeatureLabel),
			("天气", _weatherType),
			("半径（km）", _weatherFeatureRadiusKm),
			("强度", _weatherIntensity)));
		foreach (WeatherType type in Enum.GetValues<WeatherType>().Where(type => type != WeatherType.Clear))
			_weatherType.Items.Add(new WeatherTypeChoice(type));
		if (_weatherType.Items.Count > 0)
			_weatherType.SelectedIndex = 0;
		_featureTabs.TabPages.Add(weatherPage);
	}

	private static Control BuildFeatureEditorPanel(ListBox list, Button apply, Button remove,
		params (string Label, Control Control)[] fields)
	{
		var root = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 1,
			RowCount = 3,
			Padding = new Padding(8)
		};
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		var settings = new TableLayoutPanel
		{
			Dock = DockStyle.Top,
			AutoSize = true,
			ColumnCount = 2,
			RowCount = fields.Length
		};
		settings.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 102));
		settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		for (int row = 0; row < fields.Length; row++)
		{
			(string label, Control control) = fields[row];
			settings.RowStyles.Add(new RowStyle(SizeType.AutoSize));
			settings.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 5, 4, 0) }, 0, row);
			control.Dock = DockStyle.Fill;
			control.Margin = new Padding(3, 3, 3, 5);
			settings.Controls.Add(control, 1, row);
		}
		root.Controls.Add(settings, 0, 0);
		list.Margin = new Padding(0, 8, 0, 8);
		root.Controls.Add(list, 0, 1);
		var buttons = new FlowLayoutPanel
		{
			Dock = DockStyle.Fill,
			AutoSize = true,
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false
		};
		apply.MaximumSize = new Size(240, 0);
		remove.MaximumSize = new Size(240, 0);
		buttons.Controls.Add(apply);
		buttons.Controls.Add(remove);
		root.Controls.Add(buttons, 0, 2);
		return root;
	}

	private void PopulateBuiltInMaps()
	{
		foreach (BattlefieldPreset preset in SimulationContentCatalog.BuiltIn.BattlefieldPresets
			.OrderBy(candidate => candidate.Name, StringComparer.CurrentCulture))
		{
			if (!string.IsNullOrWhiteSpace(preset.TerrainProfileId)
				&& TerrainProfiles.TryGet(preset.TerrainProfileId, out TerrainProfile? profile)
				&& profile is not null)
				_builtInMaps.Items.Add(new BuiltInTerrainChoice(preset, profile));
		}
		if (_builtInMaps.Items.Count > 0)
			_builtInMaps.SelectedIndex = 0;
	}

	private void WireEvents()
	{
		_createBuiltInButton.Click += (_, _) => CreateFromBuiltIn();
		_openButton.Click += (_, _) => OpenPackage();
		_restoreDraftButton.Click += (_, _) => OpenRecoveryDrafts();
		_saveButton.Click += (_, _) => SaveAsPackage();
		_undoButton.Click += (_, _) => Undo();
		_redoButton.Click += (_, _) => Redo();
		_brushMode.SelectedIndexChanged += (_, _) => UpdateBrushControls();
		_editingLayer.SelectedIndexChanged += (_, _) =>
		{
			if (_editingLayer.SelectedItem is AuthoringLayerChoice { Layer: AuthoringLayer.TerrainFeature } && _featureTabs.SelectedIndex != 0)
				_featureTabs.SelectedIndex = 0;
			else if (_editingLayer.SelectedItem is AuthoringLayerChoice { Layer: AuthoringLayer.WeatherFeature } && _featureTabs.SelectedIndex != 1)
				_featureTabs.SelectedIndex = 1;
			UpdateEditingLayer();
		};
		_featureTabs.SelectedIndexChanged += (_, _) =>
		{
			if (_featureTabs.SelectedIndex == 0 && _editingLayer.SelectedIndex != 1)
				_editingLayer.SelectedIndex = 1;
			else if (_featureTabs.SelectedIndex == 1 && _editingLayer.SelectedIndex != 2)
				_editingLayer.SelectedIndex = 2;
		};
		_terrainFeatureApply.Click += (_, _) => ApplyTerrainFeature();
		_terrainFeatureRemove.Click += (_, _) => RemoveTerrainFeature();
		_weatherFeatureApply.Click += (_, _) => ApplyWeatherFeature();
		_weatherFeatureRemove.Click += (_, _) => RemoveWeatherFeature();
		_terrainFeatureList.SelectedIndexChanged += (_, _) => LoadSelectedTerrainFeature();
		_weatherFeatureList.SelectedIndexChanged += (_, _) => LoadSelectedWeatherFeature();
		_preview.MouseDown += PreviewMouseDown;
		_preview.MouseMove += PreviewMouseMove;
		_preview.MouseUp += PreviewMouseUp;
		_preview.MouseLeave += (_, _) => _toolTip.SetToolTip(_preview, string.Empty);
		_previewTimer.Tick += (_, _) => RefreshPreview();
		_recoveryTimer.Tick += (_, _) => SaveRecoveryDraft();
		FormClosing += ConfirmClose;
		FormClosed += (_, _) =>
		{
			_previewTimer.Stop();
			_recoveryTimer.Stop();
			_previewTimer.Dispose();
			_recoveryTimer.Dispose();
			_toolTip.Dispose();
			SetPreviewImage(null);
		};
		KeyDown += (_, eventArgs) =>
		{
			if (eventArgs.KeyCode != Keys.Escape || !_painting)
				return;
			_session?.CancelStroke();
			_painting = false;
			eventArgs.Handled = true;
			RefreshAfterEdit();
		};
		UpdateEditingLayer();
	}

	private void CreateFromBuiltIn()
	{
		if (_builtInMaps.SelectedItem is not BuiltInTerrainChoice choice || !ConfirmDiscardEdits())
			return;
		if (!TerrainMapDocumentFactory.TryCreateFromBuiltIn(choice.Preset, choice.Profile,
			out TerrainMapDocument? document, out string reason) || document is null)
		{
			SetStatus("无法从内置地形创建编辑副本：" + reason, failed: true);
			return;
		}
		LoadDocument(document, "已载入真实内置 DEM；编辑保留原地图，导出时另建稳定 ID。" );
	}

	private void OpenPackage()
	{
		using var dialog = new OpenFileDialog
		{
			Title = "打开地图数据包",
			Filter = "战略沙盒地图 (*.sasmap)|*.sasmap",
			CheckFileExists = true,
			Multiselect = false
		};
		if (dialog.ShowDialog(this) != DialogResult.OK || !ConfirmDiscardEdits())
			return;
		if (!TerrainMapAuthoringSession.TryOpenPackage(dialog.FileName,
			out TerrainMapAuthoringSession? openedSession, out string reason) || openedSession is null)
		{
			SetStatus("地图包未打开；当前地图未更改：" + reason, failed: true);
			return;
		}
		LoadDocument(openedSession.SourceDocument,
			$"已载入 {openedSession.SourceDocument.Name}：{openedSession.GridWidth} × {openedSession.GridHeight} 个真实高程样本；NoData 样本不会被笔刷改写。");
	}

	private void OpenRecoveryDrafts()
	{
		if (!_recoveryStore.TryList(out IReadOnlyList<RecoveredTerrainDraft> drafts,
			out IReadOnlyList<string> warnings))
		{
			SetStatus(string.Join(" ", warnings), failed: true);
			return;
		}
		if (drafts.Count == 0)
		{
			string suffix = warnings.Count == 0 ? string.Empty : " " + string.Join(" ", warnings);
			SetStatus("没有可恢复的自动草稿。" + suffix, failed: warnings.Count > 0);
			return;
		}
		using var dialog = new TerrainMapDraftRecoveryDialog(drafts, _recoveryStore);
		if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedDocument is null)
			return;
		TerrainMapDocument recovered = dialog.SelectedDocument;
		if (_session?.IsDirty == true && !ConfirmDiscardEdits(recovered.Id))
			return;
		LoadDocument(recovered, $"已恢复草稿 {recovered.Name}；原始地图包未更改。");
	}

	private void SaveRecoveryDraft()
	{
		_recoveryTimer.Stop();
		if (_painting || _session?.IsDirty != true)
			return;
		if (!TrySaveRecoveryDraft(out string reason))
		{
			SetStatus("自动恢复草稿未保存；当前编辑仍在内存中，另存为可正常使用。" + reason, failed: true);
			return;
		}
		SetStatus("自动恢复草稿已保存；正式地图包尚未改动。", failed: false);
	}

	private bool TrySaveRecoveryDraft(out string reason)
	{
		if (_session?.IsDirty != true)
		{
			reason = string.Empty;
			return true;
		}
		_recoveryTimer.Stop();
		TerrainMapAuthoringSession session = _session;
		TerrainMapDocument source = session.SourceDocument;
		if (RequiresSaveProgress(session))
		{
			var execution = RunPackageSaveWithProgress((progress, cancellationToken) =>
			{
				if (!session.TryCreateDocument(source.Id, source.Version, source.Name, source.Description,
					cancellationToken, progress, out TerrainMapDocument? draft, out string createReason)
					|| draft is null)
					return new TerrainMapRecoveryWriteResult(false, createReason);
				bool saved = _recoveryStore.TrySave(draft, progress, cancellationToken, out string saveReason);
				return new TerrainMapRecoveryWriteResult(saved, saveReason);
			});
			if (execution.Error is not null)
			{
				reason = "自动恢复草稿写入异常；已有恢复点保持不变：" + execution.Error.Message;
				return false;
			}
			reason = execution.Result?.Reason ?? "自动恢复草稿写入未返回结果。";
			return execution.Result?.Success == true;
		}
		if (!session.TryCreateDocument(source.Id, source.Version, source.Name, source.Description,
			out TerrainMapDocument? draft, out reason) || draft is null)
			return false;
		return _recoveryStore.TrySave(draft, out reason);
	}

	private void SaveAsPackage()
	{
		if (_session is null)
			return;
		TerrainMapAuthoringSession session = _session;
		string previousDraftId = session.SourceDocument.Id;
		string defaultId = "map.custom.edit-" + Guid.NewGuid().ToString("N")[..12];
		using var metadata = new TerrainMapSaveMetadataDialog(session.SourceDocument, defaultId);
		if (metadata.ShowDialog(this) != DialogResult.OK)
			return;

		using var dialog = new SaveFileDialog
		{
			Title = "另存为新地图包（不会覆盖已有文件）",
			Filter = "战略沙盒地图 (*.sasmap)|*.sasmap",
			DefaultExt = "sasmap",
			AddExtension = true,
			OverwritePrompt = false,
			CheckPathExists = true,
			FileName = metadata.MapId + TerrainMapPackageStore.PackageExtension
		};
		if (dialog.ShowDialog(this) != DialogResult.OK)
			return;
		string requiredFileName = metadata.MapId + TerrainMapPackageStore.PackageExtension;
		if (!string.Equals(Path.GetFileName(dialog.FileName), requiredFileName, StringComparison.Ordinal))
		{
			SetStatus($"为确保地图库可识别稳定 ID，文件名必须是 {requiredFileName}；地图未写入。", failed: true);
			return;
		}
		if (!TryCreateAndSaveMapPackage(session, dialog.FileName, metadata.MapId, metadata.Version,
			metadata.MapName, metadata.Description, out TerrainMapDocument? document,
			out TerrainMapPackageIdentity? identity, out string reason) || identity is null || document is null)
		{
			SetStatus("地图未保存；现有文件不会被覆盖：" + reason, failed: true);
			return;
		}
		session.MarkSaved(document);
		_recoveryTimer.Stop();
		UpdateHistoryButtons();
		string recoveryNote = _recoveryStore.TryRemove(previousDraftId, out string recoveryReason)
			? string.Empty
			: " 自动草稿仍保留，原因：" + recoveryReason;
		SetStatus($"新地图包已保存：{identity.Id} v{identity.Version}，SHA-256 {identity.ContentSha256[..12]}…；原始地图未改写。{recoveryNote}",
			failed: recoveryNote.Length > 0);
	}

	private bool TryCreateAndSaveMapPackage(TerrainMapAuthoringSession session, string path,
		string mapId, string version, string name, string description,
		out TerrainMapDocument? document, out TerrainMapPackageIdentity? identity, out string reason)
	{
		document = null;
		identity = null;
		if (!RequiresSaveProgress(session))
		{
			if (!session.TryCreateDocument(mapId, version, name, description, out document, out reason)
				|| document is null)
				return false;
			return TerrainMapPackageStore.TrySaveNew(path, document, out identity, out reason);
		}

		_recoveryTimer.Stop();
		var execution = RunPackageSaveWithProgress((progress, cancellationToken) =>
		{
			if (!session.TryCreateDocument(mapId, version, name, description, cancellationToken, progress,
				out TerrainMapDocument? snapshot, out string createReason) || snapshot is null)
				return new TerrainMapPackageWriteResult(false, null, null, createReason);
			bool saved = TerrainMapPackageStore.TrySaveNew(path, snapshot, progress, cancellationToken,
				out TerrainMapPackageIdentity? savedIdentity, out string saveReason);
			return new TerrainMapPackageWriteResult(saved, snapshot, savedIdentity, saveReason);
		});
		if (execution.Error is not null)
		{
			reason = "地图包写入异常；原始地图和目标文件保持不变：" + execution.Error.Message;
			if (_session?.IsDirty == true)
				_recoveryTimer.Start();
			return false;
		}
		if (execution.Result is null)
		{
			reason = "地图包写入未返回结果；原始地图和目标文件保持不变。";
			if (_session?.IsDirty == true)
				_recoveryTimer.Start();
			return false;
		}
		document = execution.Result.Document;
		identity = execution.Result.Identity;
		reason = execution.Result.Reason;
		bool success = execution.Result.Success;
		if (!success && _session?.IsDirty == true)
			_recoveryTimer.Start();
		return success;
	}

	private (T? Result, Exception? Error) RunPackageSaveWithProgress<T>(
		Func<IProgress<TerrainMapPackageSaveProgress>, CancellationToken, T> operation) where T : class
	{
		using var cancellation = new CancellationTokenSource();
		using var dialog = new AuthoringSaveProgressDialog(cancellation);
		IProgress<TerrainMapPackageSaveProgress> progress =
			new Progress<TerrainMapPackageSaveProgress>(item =>
				dialog.ReportProgress(DescribeMapSaveProgress(item), item.CompletedBytes, item.TotalBytes));
		Task<T> task = Task.Run(() => operation(progress, cancellation.Token));
		dialog.Shown += async (_, _) =>
		{
			try
			{
				await task;
			}
			catch
			{
				// The caller observes the original exception after the modal progress window closes.
			}
			finally
			{
				dialog.CompleteOperation();
			}
		};
		dialog.ShowDialog(this);
		try
		{
			return (task.GetAwaiter().GetResult(), null);
		}
		catch (Exception exception)
		{
			return (null, exception);
		}
	}

	private static bool RequiresSaveProgress(TerrainMapAuthoringSession session) =>
		(long)session.GridWidth * session.GridHeight >= 1_048_576;

	private static string DescribeMapSaveProgress(TerrainMapPackageSaveProgress progress) => progress.Stage switch
	{
		TerrainMapPackageSaveStage.Preparing => "准备地图包…",
		TerrainMapPackageSaveStage.Snapshotting => "正在复制编辑中的高程网格",
		TerrainMapPackageSaveStage.VerifyingExistingDraft => "正在校验已有恢复草稿…",
		TerrainMapPackageSaveStage.Validating => "正在校验地图高程…",
		TerrainMapPackageSaveStage.EncodingElevations => "正在编码高程网格",
		TerrainMapPackageSaveStage.HashingElevations => "正在校验高程指纹",
		TerrainMapPackageSaveStage.HashingContent => "正在计算地图内容指纹",
		TerrainMapPackageSaveStage.WritingManifest => "正在写入地图清单",
		TerrainMapPackageSaveStage.WritingElevations => "正在压缩并写入高程网格",
		TerrainMapPackageSaveStage.FinalizingArchive => "正在完成压缩包并同步到磁盘…",
		TerrainMapPackageSaveStage.ReadyToCommit => "正在原子提交；提交开始后将完成保存…",
		_ => "正在保存地图包…"
	};

	private sealed record TerrainMapPackageWriteResult(bool Success,
		TerrainMapDocument? Document, TerrainMapPackageIdentity? Identity, string Reason);

	private sealed record TerrainMapRecoveryWriteResult(bool Success, string Reason);

	private void PreviewMouseDown(object? sender, MouseEventArgs eventArgs)
	{
		if (eventArgs.Button != MouseButtons.Left || _session is null
			|| !TryGetMapRatio(eventArgs.Location, out double xRatio, out double yRatio))
			return;
		if (_editingLayer.SelectedItem is AuthoringLayerChoice { Layer: not AuthoringLayer.Elevation })
		{
			_selectedXRatio = xRatio;
			_selectedYRatio = yRatio;
			_hasSelectedMapPoint = true;
			UpdatePointerStatus(xRatio, yRatio);
			SetStatus($"已选择地图点 X {_selectedXRatio * _session.MapWidthKm:N2} km / Y {_selectedYRatio * _session.MapHeightKm:N2} km；请在右侧新建或更新覆盖区域。", failed: false);
			return;
		}
		if (!_session.BeginStroke(out string reason))
		{
			SetStatus("笔刷事务未开始：" + reason, failed: true);
			return;
		}
		_painting = true;
		_lastXRatio = xRatio;
		_lastYRatio = yRatio;
		if (!ApplyBrushAt(xRatio, yRatio))
			return;
		_preview.Capture = true;
		UpdatePointerStatus(xRatio, yRatio);
	}

	private void PreviewMouseMove(object? sender, MouseEventArgs eventArgs)
	{
		if (_session is null || !TryGetMapRatio(eventArgs.Location, out double xRatio, out double yRatio))
		{
			if (!_painting)
				SetStatus(_session is null ? "选择内置 DEM 或打开 .sasmap。" : "指针位于地图范围以外。", failed: false);
			return;
		}
		UpdatePointerStatus(xRatio, yRatio);
		if (!_painting || (eventArgs.Button & MouseButtons.Left) == 0)
			return;

		double deltaXKm = (xRatio - _lastXRatio) * _session.MapWidthKm;
		double deltaYKm = (yRatio - _lastYRatio) * _session.MapHeightKm;
		double distanceKm = Math.Sqrt(deltaXKm * deltaXKm + deltaYKm * deltaYKm);
		double stepKm = Math.Max(0.000001, (double)_brushRadiusKm.Value * 0.45);
		int stamps = Math.Clamp((int)Math.Ceiling(distanceKm / stepKm), 1, 256);
		for (int stamp = 1; stamp <= stamps; stamp++)
		{
			double amount = stamp / (double)stamps;
			if (!ApplyBrushAt(_lastXRatio + (xRatio - _lastXRatio) * amount,
				_lastYRatio + (yRatio - _lastYRatio) * amount))
				return;
		}
		_lastXRatio = xRatio;
		_lastYRatio = yRatio;
	}

	private void PreviewMouseUp(object? sender, MouseEventArgs eventArgs)
	{
		if (eventArgs.Button != MouseButtons.Left || !_painting)
			return;
		PreviewMouseMove(sender, new MouseEventArgs(MouseButtons.Left, eventArgs.Clicks,
			eventArgs.X, eventArgs.Y, eventArgs.Delta));
		if (!_painting)
			return;
		_preview.Capture = false;
		_painting = false;
		if (_session is not null && !_session.EndStroke(out string reason) && !string.IsNullOrWhiteSpace(reason))
			SetStatus("地形笔刷事务未提交：" + reason, failed: true);
		RefreshAfterEdit();
	}

	private bool ApplyBrushAt(double xRatio, double yRatio)
	{
		if (_session is null || _brushMode.SelectedItem is not BrushModeChoice choice)
			return false;
		var request = new TerrainBrushRequest(choice.Mode, xRatio, yRatio,
			(double)_brushRadiusKm.Value, (int)_brushStrength.Value);
		if (!_session.ApplyBrush(request, out string reason))
		{
			_session.CancelStroke();
			_painting = false;
			_preview.Capture = false;
			SetStatus("笔刷没有应用；未接受的连续笔刷已回滚：" + reason, failed: true);
			RefreshAfterEdit();
			return false;
		}
		SchedulePreviewRefresh();
		return true;
	}

	private bool TryGetMapRatio(Point point, out double xRatio, out double yRatio)
	{
		xRatio = 0.0;
		yRatio = 0.0;
		if (_session is null || _preview.ClientSize.Width <= 0 || _preview.ClientSize.Height <= 0)
			return false;
		double imageAspect = _session.GridWidth / (double)_session.GridHeight;
		double controlAspect = _preview.ClientSize.Width / (double)_preview.ClientSize.Height;
		double displayedWidth;
		double displayedHeight;
		double left;
		double top;
		if (controlAspect > imageAspect)
		{
			displayedHeight = _preview.ClientSize.Height;
			displayedWidth = displayedHeight * imageAspect;
			left = (_preview.ClientSize.Width - displayedWidth) / 2.0;
			top = 0.0;
		}
		else
		{
			displayedWidth = _preview.ClientSize.Width;
			displayedHeight = displayedWidth / imageAspect;
			left = 0.0;
			top = (_preview.ClientSize.Height - displayedHeight) / 2.0;
		}
		double localX = point.X - left;
		double localY = point.Y - top;
		if (localX < 0.0 || localX > displayedWidth || localY < 0.0 || localY > displayedHeight)
			return false;
		xRatio = Math.Clamp(localX / displayedWidth, 0.0, 1.0);
		yRatio = 1.0 - Math.Clamp(localY / displayedHeight, 0.0, 1.0);
		return true;
	}

	private void UpdatePointerStatus(double xRatio, double yRatio)
	{
		if (_session is null)
			return;
		short elevation = _session.GetElevationAt(xRatio, yRatio);
		double xKm = xRatio * _session.MapWidthKm;
		double yKm = yRatio * _session.MapHeightKm;
		string elevationText = TerrainElevationData.IsNoDataElevation(elevation)
			? "NoData" : $"{elevation:N0} m";
		string title = _session.SourceDocument.Name + $" — X {xKm:N2} km / Y {yKm:N2} km / 高程 {elevationText}";
		_toolTip.SetToolTip(_preview, title);
		_status.Text = title + (_session.IsDirty ? " — 有未导出的编辑" : string.Empty);
		_status.ForeColor = SystemColors.ControlText;
	}

	private void UpdateBrushControls()
	{
		if (_brushMode.SelectedItem is not BrushModeChoice choice)
			return;
		bool usesPercent = choice.Mode is TerrainBrushMode.Flatten or TerrainBrushMode.Smooth;
		_strengthLabel.Text = usesPercent ? "作用强度（%）" : "高度变化（米）";
		_brushStrength.Maximum = usesPercent ? 100 : 5000;
		if (_brushStrength.Value > _brushStrength.Maximum)
			_brushStrength.Value = _brushStrength.Maximum;
	}

	private void UpdateEditingLayer()
	{
		bool heightLayer = _editingLayer.SelectedItem is AuthoringLayerChoice { Layer: AuthoringLayer.Elevation };
		_brushMode.Enabled = heightLayer;
		_brushRadiusKm.Enabled = heightLayer;
		_brushStrength.Enabled = heightLayer;
		_strengthLabel.Enabled = heightLayer;
		_terrainFeatureApply.Enabled = _session is not null && _hasSelectedMapPoint
			&& _editingLayer.SelectedItem is AuthoringLayerChoice { Layer: AuthoringLayer.TerrainFeature };
		_weatherFeatureApply.Enabled = _session is not null && _hasSelectedMapPoint
			&& _editingLayer.SelectedItem is AuthoringLayerChoice { Layer: AuthoringLayer.WeatherFeature };
		_terrainFeatureRemove.Enabled = _session is not null && _terrainFeatureList.SelectedIndex >= 0;
		_weatherFeatureRemove.Enabled = _session is not null && _weatherFeatureList.SelectedIndex >= 0;
	}

	private void ApplyTerrainFeature()
	{
		if (_session is null || !_hasSelectedMapPoint || _terrainSurface.SelectedItem is not TerrainSurfaceChoice surface)
			return;
		string label = _terrainFeatureLabel.Text.Trim();
		if (string.IsNullOrWhiteSpace(label))
		{
			SetStatus("地形区域名称不能为空。", failed: true);
			return;
		}
		double radiusRatio = (double)_terrainFeatureRadiusKm.Value / Math.Min(_session.MapWidthKm, _session.MapHeightKm);
		var feature = new TerrainTemplate(label, surface.Surface, _selectedXRatio, _selectedYRatio,
			radiusRatio, (double)_terrainFeatureElevationKm.Value, (double)_terrainForestDensity.Value);
		int selectedIndex = _terrainFeatureList.SelectedIndex;
		bool success;
		string reason;
		if (selectedIndex >= 0)
			success = _session.TryUpdateTerrainFeature(selectedIndex, feature, out reason);
		else
			success = _session.TryAddTerrainFeature(feature, out reason);
		if (!success)
		{
			SetStatus("地形区域未应用：" + reason, failed: true);
			return;
		}
		RefreshFeatureLists(selectedIndex >= 0 ? selectedIndex : _session.TerrainFeatures.Count - 1, _weatherFeatureList.SelectedIndex);
		RefreshAfterEdit();
	}

	private void RemoveTerrainFeature()
	{
		if (_session is null || _terrainFeatureList.SelectedIndex < 0)
			return;
		if (!_session.TryRemoveTerrainFeature(_terrainFeatureList.SelectedIndex, out string reason))
		{
			SetStatus("地形区域未删除：" + reason, failed: true);
			return;
		}
		RefreshFeatureLists(-1, _weatherFeatureList.SelectedIndex);
		RefreshAfterEdit();
	}

	private void ApplyWeatherFeature()
	{
		if (_session is null || !_hasSelectedMapPoint || _weatherType.SelectedItem is not WeatherTypeChoice weather)
			return;
		string label = _weatherFeatureLabel.Text.Trim();
		if (string.IsNullOrWhiteSpace(label))
		{
			SetStatus("天气区域名称不能为空。", failed: true);
			return;
		}
		double radiusRatio = (double)_weatherFeatureRadiusKm.Value / Math.Min(_session.MapWidthKm, _session.MapHeightKm);
		var feature = new WeatherTemplate(label, weather.Type, _selectedXRatio, _selectedYRatio,
			radiusRatio, (double)_weatherIntensity.Value);
		int selectedIndex = _weatherFeatureList.SelectedIndex;
		bool success;
		string reason;
		if (selectedIndex >= 0)
			success = _session.TryUpdateWeatherFeature(selectedIndex, feature, out reason);
		else
			success = _session.TryAddWeatherFeature(feature, out reason);
		if (!success)
		{
			SetStatus("天气区域未应用：" + reason, failed: true);
			return;
		}
		RefreshFeatureLists(_terrainFeatureList.SelectedIndex, selectedIndex >= 0 ? selectedIndex : _session.WeatherFeatures.Count - 1);
		RefreshAfterEdit();
	}

	private void RemoveWeatherFeature()
	{
		if (_session is null || _weatherFeatureList.SelectedIndex < 0)
			return;
		if (!_session.TryRemoveWeatherFeature(_weatherFeatureList.SelectedIndex, out string reason))
		{
			SetStatus("天气区域未删除：" + reason, failed: true);
			return;
		}
		RefreshFeatureLists(_terrainFeatureList.SelectedIndex, -1);
		RefreshAfterEdit();
	}

	private void LoadSelectedTerrainFeature()
	{
		if (_terrainFeatureList.SelectedItem is not TerrainFeatureChoice choice)
		{
			UpdateEditingLayer();
			return;
		}
		_terrainFeatureLabel.Text = choice.Feature.Label;
		_terrainSurface.SelectedItem = _terrainSurface.Items.Cast<TerrainSurfaceChoice>()
			.FirstOrDefault(item => item.Surface == choice.Feature.Surface);
		_terrainFeatureRadiusKm.Value = ClampToControl(_terrainFeatureRadiusKm,
			(decimal)(choice.Feature.RadiusRatio * (_session is null ? 1.0 : Math.Min(_session.MapWidthKm, _session.MapHeightKm))));
		_terrainFeatureElevationKm.Value = ClampToControl(_terrainFeatureElevationKm, (decimal)choice.Feature.ElevationKm);
		_terrainForestDensity.Value = ClampToControl(_terrainForestDensity, (decimal)choice.Feature.ForestDensity);
		_selectedXRatio = choice.Feature.XRatio;
		_selectedYRatio = choice.Feature.YRatio;
		_hasSelectedMapPoint = true;
		UpdateEditingLayer();
		SchedulePreviewRefresh();
	}

	private void LoadSelectedWeatherFeature()
	{
		if (_weatherFeatureList.SelectedItem is not WeatherFeatureChoice choice)
		{
			UpdateEditingLayer();
			return;
		}
		_weatherFeatureLabel.Text = choice.Feature.Label;
		_weatherType.SelectedItem = _weatherType.Items.Cast<WeatherTypeChoice>()
			.FirstOrDefault(item => item.Type == choice.Feature.Type);
		_weatherFeatureRadiusKm.Value = ClampToControl(_weatherFeatureRadiusKm,
			(decimal)(choice.Feature.RadiusRatio * (_session is null ? 1.0 : Math.Min(_session.MapWidthKm, _session.MapHeightKm))));
		_weatherIntensity.Value = ClampToControl(_weatherIntensity, (decimal)choice.Feature.Intensity);
		_selectedXRatio = choice.Feature.XRatio;
		_selectedYRatio = choice.Feature.YRatio;
		_hasSelectedMapPoint = true;
		UpdateEditingLayer();
		SchedulePreviewRefresh();
	}

	private void RefreshFeatureLists(int terrainSelection = -1, int weatherSelection = -1)
	{
		_terrainFeatureList.BeginUpdate();
		_weatherFeatureList.BeginUpdate();
		try
		{
			_terrainFeatureList.Items.Clear();
			_weatherFeatureList.Items.Clear();
			if (_session is null)
				return;
			for (int index = 0; index < _session.TerrainFeatures.Count; index++)
				_terrainFeatureList.Items.Add(new TerrainFeatureChoice(index, _session.TerrainFeatures[index]));
			for (int index = 0; index < _session.WeatherFeatures.Count; index++)
				_weatherFeatureList.Items.Add(new WeatherFeatureChoice(index, _session.WeatherFeatures[index]));
			if ((uint)terrainSelection < (uint)_terrainFeatureList.Items.Count)
				_terrainFeatureList.SelectedIndex = terrainSelection;
			if ((uint)weatherSelection < (uint)_weatherFeatureList.Items.Count)
				_weatherFeatureList.SelectedIndex = weatherSelection;
		}
		finally
		{
			_terrainFeatureList.EndUpdate();
			_weatherFeatureList.EndUpdate();
		}
		UpdateEditingLayer();
	}

	private static decimal ClampToControl(NumericUpDown control, decimal value) =>
		Math.Clamp(value, control.Minimum, control.Maximum);

	private void Undo()
	{
		if (_session is null)
			return;
		if (!_session.Undo(out string reason))
		{
			if (!string.IsNullOrWhiteSpace(reason))
				SetStatus("撤销失败：" + reason, failed: true);
			return;
		}
		RefreshFeatureLists();
		RefreshAfterEdit();
	}

	private void Redo()
	{
		if (_session is null)
			return;
		if (!_session.Redo(out string reason))
		{
			if (!string.IsNullOrWhiteSpace(reason))
				SetStatus("重做失败：" + reason, failed: true);
			return;
		}
		RefreshFeatureLists();
		RefreshAfterEdit();
	}

	private bool ConfirmDiscardEdits(string? preserveDraftId = null)
	{
		if (_session?.IsDirty != true)
			return true;
		if (MessageBox.Show(this,
			"当前地图有尚未另存为新地图包的编辑。放弃这些编辑并继续吗？",
			"确认放弃地图编辑", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
			MessageBoxDefaultButton.Button2) != DialogResult.Yes)
			return false;
		_recoveryTimer.Stop();
		if (!string.Equals(_session.SourceDocument.Id, preserveDraftId, StringComparison.Ordinal)
			&& !_recoveryStore.TryRemove(_session.SourceDocument.Id, out string reason))
			MessageBox.Show(this, "无法移除旧的自动恢复草稿，它会继续保留在恢复列表中。\n" + reason,
				"恢复草稿仍保留", MessageBoxButtons.OK, MessageBoxIcon.Warning);
		return true;
	}

	private void ConfirmClose(object? sender, FormClosingEventArgs eventArgs)
	{
		if (_session?.IsDirty != true)
			return;
		bool recoverySaved = TrySaveRecoveryDraft(out string recoveryReason);
		string closeMessage = recoverySaved
			? "当前地图尚未另存为正式地图包。关闭前已保存自动恢复草稿；确定关闭吗？"
			: "当前地图尚未另存为正式地图包，且自动恢复草稿保存失败：\n" + recoveryReason
				+ "\n仍要关闭并放弃内存中的编辑吗？";
		DialogResult result = MessageBox.Show(this,
			closeMessage,
			"确认关闭地图编辑器", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
			MessageBoxDefaultButton.Button2);
		if (result != DialogResult.Yes)
		{
			eventArgs.Cancel = true;
			if (_session?.IsDirty == true)
				_recoveryTimer.Start();
		}
	}

	private void RefreshAfterEdit()
	{
		RefreshPreview();
		UpdateHistoryButtons();
		_recoveryTimer.Stop();
		if (_session?.IsDirty == true)
			_recoveryTimer.Start();
		if (_session is not null)
			SetStatus(_session.IsDirty ? "地图内容已修改；撤销/重做以单次笔刷或地图对象事务为单位。" : "地图已回到当前保存基线。", failed: false);
	}

	private void SchedulePreviewRefresh() => _previewTimer.StopAndRestart();

	private void RefreshPreview()
	{
		_previewTimer.Stop();
		if (_session is null)
		{
			SetPreviewImage(null);
			return;
		}
		try
		{
			SetPreviewImage(TerrainDemPreviewRenderer.Render(_session));
		}
		catch (Exception exception) when (exception is ArgumentException or ExternalException or OutOfMemoryException)
		{
			SetPreviewImage(null);
			SetStatus("DEM 预览生成失败：" + exception.Message, failed: true);
		}
		UpdateHistoryButtons();
	}

	private void SetPreviewImage(Image? image)
	{
		Image? oldImage = _preview.Image;
		_preview.Image = image;
		oldImage?.Dispose();
	}

	private void UpdateHistoryButtons()
	{
		_saveButton.Enabled = _session is not null;
		_undoButton.Enabled = _session?.CanUndo == true;
		_redoButton.Enabled = _session?.CanRedo == true;
		UpdateEditingLayer();
	}

	private void UpdateBrushRadiusMaximum(TerrainMapAuthoringSession session)
	{
		double diagonalKm = Math.Sqrt(session.MapWidthKm * session.MapWidthKm
			+ session.MapHeightKm * session.MapHeightKm);
		decimal maximum = Math.Min(50000M, (decimal)diagonalKm);
		decimal minimum = Math.Min(0.000001M, maximum);
		minimum = Math.Max(0.000001M, minimum);
		maximum = Math.Max(minimum, maximum);
		_brushRadiusKm.Minimum = minimum;
		_brushRadiusKm.Maximum = maximum;
		_brushRadiusKm.Value = Math.Clamp(_brushRadiusKm.Value, minimum, maximum);
	}

	private void LoadDocument(TerrainMapDocument document, string status)
	{
		if (!TerrainMapAuthoringSession.TryCreate(document, out TerrainMapAuthoringSession? session,
			out string reason) || session is null)
		{
			SetStatus("地图未载入：" + reason, failed: true);
			return;
		}
		_recoveryTimer.Stop();
		_session = session;
		UpdateBrushRadiusMaximum(session);
		UpdateAreaRadiusBounds(session);
		_hasSelectedMapPoint = false;
		RefreshFeatureLists();
		RefreshPreview();
		UpdateHistoryButtons();
		SetStatus(status + $"（{session.GridWidth} × {session.GridHeight}）", failed: false);
	}

	private void UpdateAreaRadiusBounds(TerrainMapAuthoringSession session)
	{
		decimal minimum = (decimal)(Math.Min(session.MapWidthKm, session.MapHeightKm) * 0.01);
		decimal maximum = (decimal)Math.Min(session.MapWidthKm, session.MapHeightKm);
		foreach (NumericUpDown control in new[] { _terrainFeatureRadiusKm, _weatherFeatureRadiusKm })
		{
			control.Minimum = minimum;
			control.Maximum = maximum;
			control.Value = Math.Clamp(control.Value, minimum, maximum);
		}
	}

	private void SetStatus(string message, bool failed)
	{
		_status.Text = message;
		_status.ForeColor = failed ? Color.Firebrick : SystemColors.ControlText;
	}

	private sealed record BuiltInTerrainChoice(BattlefieldPreset Preset, TerrainProfile Profile)
	{
		public override string ToString() => Preset.Name + $" — {Profile.Width} × {Profile.Height}";
	}

	private sealed record BrushModeChoice(TerrainBrushMode Mode, string Name)
	{
		public override string ToString() => Name;
	}

	private enum AuthoringLayer
	{
		Elevation,
		TerrainFeature,
		WeatherFeature
	}

	private sealed record AuthoringLayerChoice(AuthoringLayer Layer, string Name)
	{
		public override string ToString() => Name;
	}

	private sealed record TerrainSurfaceChoice(TerrainSurface Surface)
	{
		public override string ToString() => Surface switch
		{
			TerrainSurface.Plain => "平原",
			TerrainSurface.Forest => "森林",
			TerrainSurface.Water => "水面",
			TerrainSurface.Highland => "高地",
			_ => Surface.ToString()
		};
	}

	private sealed record WeatherTypeChoice(WeatherType Type)
	{
		public override string ToString() => Type switch
		{
			WeatherType.Rain => "降雨",
			WeatherType.HeavyRain => "强降雨",
			WeatherType.Fog => "雾",
			WeatherType.Storm => "风暴",
			WeatherType.Snow => "降雪",
			_ => Type.ToString()
		};
	}

	private sealed record TerrainFeatureChoice(int Index, TerrainTemplate Feature)
	{
		public override string ToString() => $"{Feature.Label} — {new TerrainSurfaceChoice(Feature.Surface)} — ({Feature.XRatio:P0}, {Feature.YRatio:P0})";
	}

	private sealed record WeatherFeatureChoice(int Index, WeatherTemplate Feature)
	{
		public override string ToString() => $"{Feature.Label} — {new WeatherTypeChoice(Feature.Type)} — {Feature.Intensity:P0}";
	}

	private static NumericUpDown CreateNumber(decimal minimum, decimal maximum, decimal value,
		int decimalPlaces, decimal increment) => new()
	{
		Minimum = minimum,
		Maximum = maximum,
		Value = value,
		DecimalPlaces = decimalPlaces,
		Increment = increment,
		ThousandsSeparator = true,
		Width = 190
	};
}

internal sealed class TerrainMapSaveMetadataDialog : Form
{
	private readonly TextBox _id = new() { Dock = DockStyle.Fill };
	private readonly TextBox _version = new() { Dock = DockStyle.Fill };
	private readonly TextBox _name = new() { Dock = DockStyle.Fill };
	private readonly TextBox _description = new() { Dock = DockStyle.Fill, Multiline = true, Height = 100, ScrollBars = ScrollBars.Vertical };

	public TerrainMapSaveMetadataDialog(TerrainMapDocument source, string defaultId)
	{
		Text = "新地图身份与说明";
		StartPosition = FormStartPosition.CenterParent;
		MinimumSize = new Size(600, 340);
		Size = new Size(720, 420);
		FormBorderStyle = FormBorderStyle.FixedDialog;
		MaximizeBox = false;
		MinimizeBox = false;
		ShowInTaskbar = false;
		_id.Text = defaultId;
		_version.Text = "1.0.0";
		_name.Text = source.Name + "（编辑版）";
		_description.Text = source.Description;
		var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(12) };
		root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
		root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
		for (int row = 0; row < 4; row++)
			root.RowStyles.Add(new RowStyle(row == 3 ? SizeType.Percent : SizeType.AutoSize, row == 3 ? 100 : 0));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		AddRow(root, 0, "稳定地图 ID", _id);
		AddRow(root, 1, "语义版本", _version);
		AddRow(root, 2, "地图名称", _name);
		AddRow(root, 3, "地图说明", _description);
		var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
		var save = new Button { Text = "继续", DialogResult = DialogResult.OK, AutoSize = true };
		var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, AutoSize = true };
		buttons.Controls.Add(save);
		buttons.Controls.Add(cancel);
		root.Controls.Add(buttons, 0, 4);
		root.SetColumnSpan(buttons, 2);
		Controls.Add(root);
		AcceptButton = save;
		CancelButton = cancel;
	}

	public string MapId => _id.Text.Trim();
	public string Version => _version.Text.Trim();
	public string MapName => _name.Text.Trim();
	public string Description => _description.Text;

	private static void AddRow(TableLayoutPanel panel, int row, string label, Control control)
	{
		panel.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 5, 4, 0) }, 0, row);
		control.Margin = new Padding(3, 4, 3, 4);
		panel.Controls.Add(control, 1, row);
	}
}

internal sealed class TerrainMapDraftRecoveryDialog : Form
{
	private readonly ListBox _drafts = new() { Dock = DockStyle.Fill, IntegralHeight = false };
	private readonly Button _restore = new() { Text = "恢复所选草稿", AutoSize = true };
	private readonly Button _remove = new() { Text = "删除所选草稿…", AutoSize = true };
	private readonly TerrainMapDraftRecoveryStore _store;

	public TerrainMapDraftRecoveryDialog(IReadOnlyList<RecoveredTerrainDraft> drafts,
		TerrainMapDraftRecoveryStore store)
	{
		_store = store;
		Text = "自动恢复草稿";
		StartPosition = FormStartPosition.CenterParent;
		MinimumSize = new Size(650, 360);
		Size = new Size(760, 460);
		ShowInTaskbar = false;
		var root = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 1,
			RowCount = 3,
			Padding = new Padding(10)
		};
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.Controls.Add(new Label
		{
			Text = "选择此前自动保存的地图编辑草稿。恢复只载入到编辑器，不会覆盖正式地图包。",
			AutoSize = true,
			Padding = new Padding(0, 0, 0, 8)
		}, 0, 0);
		foreach (RecoveredTerrainDraft draft in drafts.OrderByDescending(candidate => candidate.LastWriteTimeUtc))
			_drafts.Items.Add(new DraftChoice(draft));
		root.Controls.Add(_drafts, 0, 1);
		var buttons = new FlowLayoutPanel
		{
			Dock = DockStyle.Fill,
			FlowDirection = FlowDirection.RightToLeft,
			AutoSize = true,
			Padding = new Padding(0, 8, 0, 0)
		};
		var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, AutoSize = true };
		buttons.Controls.Add(cancel);
		buttons.Controls.Add(_remove);
		buttons.Controls.Add(_restore);
		root.Controls.Add(buttons, 0, 2);
		Controls.Add(root);
		AcceptButton = _restore;
		CancelButton = cancel;
		if (_drafts.Items.Count > 0)
			_drafts.SelectedIndex = 0;
		_drafts.SelectedIndexChanged += (_, _) => UpdateButtons();
		_drafts.DoubleClick += (_, _) => RestoreSelected();
		_restore.Click += (_, _) => RestoreSelected();
		_remove.Click += (_, _) => RemoveSelected();
		UpdateButtons();
	}

	public TerrainMapDocument? SelectedDocument { get; private set; }

	private void RestoreSelected()
	{
		if (_drafts.SelectedItem is not DraftChoice choice)
			return;
		SelectedDocument = choice.Draft.Document;
		DialogResult = DialogResult.OK;
		Close();
	}

	private void RemoveSelected()
	{
		if (_drafts.SelectedItem is not DraftChoice choice
			|| MessageBox.Show(this,
				$"确定删除恢复草稿“{choice.Draft.Document.Name}”（{choice.Draft.Document.Id}）吗？正式地图包不会受影响。",
				"确认删除恢复草稿", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button2) != DialogResult.Yes)
			return;
		if (!_store.TryRemove(choice.Draft.Document.Id, out string reason))
		{
			MessageBox.Show(this, reason, "草稿未删除", MessageBoxButtons.OK, MessageBoxIcon.Error);
			return;
		}
		int selectedIndex = _drafts.SelectedIndex;
		_drafts.Items.Remove(choice);
		if (_drafts.Items.Count > 0)
			_drafts.SelectedIndex = Math.Min(selectedIndex, _drafts.Items.Count - 1);
		UpdateButtons();
	}

	private void UpdateButtons()
	{
		bool hasSelection = _drafts.SelectedItem is DraftChoice;
		_restore.Enabled = hasSelection;
		_remove.Enabled = hasSelection;
	}

	private sealed record DraftChoice(RecoveredTerrainDraft Draft)
	{
		public override string ToString() =>
			$"{Draft.Document.Name}  |  {Draft.Document.Id}  |  {Draft.LastWriteTimeUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss} UTC{TimeZoneInfo.Local.GetUtcOffset(Draft.LastWriteTimeUtc):hh\\:mm}";
	}
}

internal static class TimerExtensions
{
	public static void StopAndRestart(this System.Windows.Forms.Timer timer)
	{
		timer.Stop();
		timer.Start();
	}
}
