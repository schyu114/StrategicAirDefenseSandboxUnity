using System.Globalization;
using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal sealed class PriceProfileEditorForm : Form
{
	private readonly TextBox _rootPath = new() { Dock = DockStyle.Fill };
	private readonly Button _browseButton = new() { Text = "浏览…", AutoSize = true };
	private readonly Button _refreshButton = new() { Text = "刷新目录", AutoSize = true };
	private readonly Button _createPackageButton = new() { Text = "新建数据包", AutoSize = true };
	private readonly Button _createUnitTypeButton = new() { Text = "新建单位类型…", AutoSize = true, Enabled = false };
	private readonly Button _openTerrainEditorButton = new() { Text = "地图/地形编辑器…", AutoSize = true };
	private readonly Button _openScenarioEditorButton = new() { Text = "关卡/AI任务编辑器…", AutoSize = true };
	private readonly ComboBox _packages = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 360 };
	private readonly TabControl _definitionTabs = new() { Dock = DockStyle.Fill };
	private readonly TextBox _definitionSearch = new()
	{
		Dock = DockStyle.Fill,
		PlaceholderText = "按名称或 ID 搜索；可省略空格/连字符",
		AccessibleName = "单位与武器目录搜索"
	};
	private readonly Label _definitionSearchSummary = new() { AutoSize = true, Anchor = AnchorStyles.Right, Text = "0 项" };
	private readonly DataGridView _unitsGrid = CreateGrid();
	private readonly DataGridView _weaponsGrid = CreateGrid();
	private readonly NumericUpDown _price = MoneyControl(1);
	private readonly ComboBox _evidence = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
	private readonly NumericUpDown _referenceLow = MoneyControl(0);
	private readonly NumericUpDown _referenceHigh = MoneyControl(0);
	private readonly NumericUpDown _referenceYear = new() { Minimum = 0, Maximum = 2100, Dock = DockStyle.Fill };
	private readonly NumericUpDown _referenceQuantity = new() { Minimum = 0, Maximum = 1_000_000_000, Dock = DockStyle.Fill, ThousandsSeparator = true };
	private readonly TextBox _currency = new() { Dock = DockStyle.Fill };
	private readonly TextBox _sourceUrl = new() { Dock = DockStyle.Fill };
	private readonly TextBox _accessDate = new() { Dock = DockStyle.Fill };
	private readonly TextBox _referenceBasis = MultiLineTextBox();
	private readonly TextBox _methodology = MultiLineTextBox();
	private readonly TextBox _costType = new() { Dock = DockStyle.Fill };
	private readonly TextBox _inclusions = MultiLineTextBox();
	private readonly Label _selectedDefinition = new() { AutoSize = true, Text = "先选择一个单位或武器。" };
	private readonly Label _status = new() { AutoSize = true, Text = "请选择模组根目录。", Padding = new Padding(4) };
	private readonly Button _saveButton = new() { Text = "保存价格档案", AutoSize = true, Enabled = false };
	private readonly Button _reloadPackageButton = new() { Text = "重新加载", AutoSize = true, Enabled = false };
	private readonly Button _undoButton = new() { Text = "撤销", AutoSize = true, Enabled = false };
	private readonly Button _redoButton = new() { Text = "重做", AutoSize = true, Enabled = false };
	private readonly System.Windows.Forms.Timer _draftRecoveryTimer = new() { Interval = 750 };
	private readonly PriceProfileDraftRecoveryStore _draftRecoveryStore;
	private readonly EditorWindowLayoutStore? _windowLayoutStore;
	private SplitContainer? _mainSplit;
	private readonly string? _packageBackupRoot;
	private readonly Dictionary<string, PriceProfileFormDraft> _recoveryDrafts = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<PriceProfileFormDraft> _undoHistory = new();
	private readonly List<PriceProfileFormDraft> _redoHistory = new();

	private PriceProfileEditorSession? _session;
	private IReadOnlyList<PriceDefinitionChoice> _unitDefinitions = Array.Empty<PriceDefinitionChoice>();
	private IReadOnlyList<PriceDefinitionChoice> _weaponDefinitions = Array.Empty<PriceDefinitionChoice>();
	private TerrainMapAuthoringForm? _terrainAuthoringForm;
	private BudgetScenarioAuthoringForm? _scenarioAuthoringForm;
	private string? _selectedDefinitionId;
	private bool _selectedDefinitionIsUnit;
	private bool _loadingControls;
	private bool _currentProfileDirty;
	private PriceProfileFormDraft? _lastFormSnapshot;

	public PriceProfileEditorForm()
		: this(new PriceProfileDraftRecoveryStore(Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"StrategicAirDefenseSandbox", "EditorRecovery", "PriceProfiles")), packageBackupRoot: null,
			windowLayoutStore: EditorWindowLayoutStore.ForCurrentUser("main"))
	{
	}

	internal PriceProfileEditorForm(PriceProfileDraftRecoveryStore draftRecoveryStore,
		string? packageBackupRoot = null, EditorWindowLayoutStore? windowLayoutStore = null)
	{
		_draftRecoveryStore = draftRecoveryStore ?? throw new ArgumentNullException(nameof(draftRecoveryStore));
		_windowLayoutStore = windowLayoutStore;
		_packageBackupRoot = string.IsNullOrWhiteSpace(packageBackupRoot) ? null : Path.GetFullPath(packageBackupRoot);
		Text = "战略防空沙盒 — 独立内容作者工具";
		StartPosition = FormStartPosition.CenterScreen;
		MinimumSize = new Size(1120, 760);
		Size = new Size(1420, 940);
		Font = new Font("Segoe UI", 9F);
		BuildLayout();
		WireEvents();
		Shown += (_, _) => RestoreWindowLayout();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
			_draftRecoveryTimer.Dispose();
		base.Dispose(disposing);
	}

	private void BuildLayout()
	{
		var root = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 1,
			RowCount = 3,
			Padding = new Padding(10)
		};
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		Controls.Add(root);

		var header = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 6, RowCount = 3, AutoSize = true, Padding = new Padding(0, 0, 0, 8) };
		header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		header.Controls.Add(new Label { Text = "模组根目录", AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 8, 0) }, 0, 0);
		header.Controls.Add(_rootPath, 1, 0);
		header.Controls.Add(_browseButton, 2, 0);
		header.Controls.Add(_refreshButton, 3, 0);
		header.Controls.Add(_createPackageButton, 4, 0);
		header.Controls.Add(_createUnitTypeButton, 5, 0);
		header.Controls.Add(new Label { Text = "编辑目标", AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 8, 8, 0) }, 0, 1);
		header.Controls.Add(_packages, 1, 1);
		header.SetColumnSpan(_packages, 3);
		header.Controls.Add(_reloadPackageButton, 4, 1);
		header.Controls.Add(_openTerrainEditorButton, 5, 1);
		header.Controls.Add(_openScenarioEditorButton, 5, 2);
		root.Controls.Add(header, 0, 0);

		var split = new SplitContainer
		{
			Dock = DockStyle.Fill,
			Orientation = Orientation.Vertical,
			SplitterDistance = 550,
			FixedPanel = FixedPanel.Panel1
		};
		_mainSplit = split;
		root.Controls.Add(split, 0, 1);
		var unitPage = new TabPage("单位价格");
		var weaponPage = new TabPage("武器价格");
		unitPage.Controls.Add(_unitsGrid);
		weaponPage.Controls.Add(_weaponsGrid);
		_definitionTabs.TabPages.Add(unitPage);
		_definitionTabs.TabPages.Add(weaponPage);
		var definitionBrowser = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 1,
			RowCount = 2,
			Padding = new Padding(4)
		};
		definitionBrowser.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		definitionBrowser.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		definitionBrowser.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		var searchRow = new TableLayoutPanel
		{
			Dock = DockStyle.Top,
			ColumnCount = 2,
			RowCount = 1,
			AutoSize = true,
			Padding = new Padding(0, 0, 0, 5)
		};
		searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		searchRow.Controls.Add(_definitionSearch, 0, 0);
		searchRow.Controls.Add(_definitionSearchSummary, 1, 0);
		definitionBrowser.Controls.Add(searchRow, 0, 0);
		definitionBrowser.Controls.Add(_definitionTabs, 0, 1);
		split.Panel1.Controls.Add(definitionBrowser);
		split.Panel2.Controls.Add(BuildProfilePanel());

		var footer = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
		footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		footer.Controls.Add(_status, 0, 0);
		var editActions = new FlowLayoutPanel
		{
			AutoSize = true,
			Dock = DockStyle.Fill,
			FlowDirection = FlowDirection.LeftToRight,
			WrapContents = false,
			Margin = Padding.Empty
		};
		editActions.Controls.Add(_undoButton);
		editActions.Controls.Add(_redoButton);
		editActions.Controls.Add(_saveButton);
		footer.Controls.Add(editActions, 1, 0);
		root.Controls.Add(footer, 0, 2);
	}

	private Control BuildProfilePanel()
	{
		var panel = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			AutoScroll = true,
			ColumnCount = 2,
			Padding = new Padding(14, 4, 4, 4)
		};
		panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155F));
		panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		panel.Controls.Add(_selectedDefinition, 0, 0);
		panel.SetColumnSpan(_selectedDefinition, 2);
		AddProfileRow(panel, 1, "游戏价格（等值美元）", _price);
		foreach (CostEvidenceKind evidence in Enum.GetValues<CostEvidenceKind>())
			_evidence.Items.Add(evidence);
		AddProfileRow(panel, 2, "价格证据类型", _evidence);
		AddProfileRow(panel, 3, "公开参考下限", _referenceLow);
		AddProfileRow(panel, 4, "公开参考上限", _referenceHigh);
		AddProfileRow(panel, 5, "参考价格年份", _referenceYear);
		AddProfileRow(panel, 6, "参考数量", _referenceQuantity);
		AddProfileRow(panel, 7, "参考币种", _currency);
		AddProfileRow(panel, 8, "来源 HTTPS 链接", _sourceUrl);
		AddProfileRow(panel, 9, "来源访问日期", _accessDate);
		AddProfileRow(panel, 10, "参考口径", _referenceBasis);
		AddProfileRow(panel, 11, "计价方法", _methodology);
		AddProfileRow(panel, 12, "成本类型", _costType);
		AddProfileRow(panel, 13, "包含/排除范围", _inclusions);
		return panel;
	}

	private static void AddProfileRow(TableLayoutPanel panel, int row, string label, Control control)
	{
		panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		panel.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 6, 0) }, 0, row);
		control.Margin = new Padding(3, 4, 3, 4);
		panel.Controls.Add(control, 1, row);
	}

	private void WireEvents()
	{
		_browseButton.Click += (_, _) => BrowseForRoot();
		_refreshButton.Click += (_, _) => RefreshPackageList();
		_reloadPackageButton.Click += (_, _) => LoadSelectedPackage();
		_createPackageButton.Click += (_, _) => CreatePricePackage();
		_createUnitTypeButton.Click += (_, _) => CreateUnitType();
		_openTerrainEditorButton.Click += (_, _) => OpenTerrainEditor();
		_openScenarioEditorButton.Click += (_, _) => OpenScenarioEditor();
		_packages.SelectedIndexChanged += (_, _) => LoadSelectedPackage();
		_definitionSearch.TextChanged += (_, _) => RefreshDefinitionFilter();
		_unitsGrid.SelectionChanged += (_, _) => SelectGridRow(_unitsGrid, isUnit: true);
		_weaponsGrid.SelectionChanged += (_, _) => SelectGridRow(_weaponsGrid, isUnit: false);
		_definitionTabs.SelectedIndexChanged += (_, _) =>
		{
			RefreshDefinitionFilter();
			SelectActiveGridRow();
			UpdateDefinitionSearchSummary();
		};
		_evidence.SelectedIndexChanged += (_, _) => UpdateEvidenceControls();
		_evidence.SelectedIndexChanged += DraftControlChanged;
		_saveButton.Click += (_, _) => SaveCurrentProfile();
		_undoButton.Click += (_, _) => UndoCurrentProfileEdit();
		_redoButton.Click += (_, _) => RedoCurrentProfileEdit();
		_draftRecoveryTimer.Tick += (_, _) =>
		{
			_draftRecoveryTimer.Stop();
			PersistCurrentDraft(showStatus: true);
		};
		foreach (TextBox control in new[]
			{ _currency, _sourceUrl, _accessDate, _referenceBasis, _methodology, _costType, _inclusions })
			control.TextChanged += DraftControlChanged;
		foreach (NumericUpDown control in new[] { _price, _referenceLow, _referenceHigh, _referenceYear, _referenceQuantity })
			control.ValueChanged += DraftControlChanged;
	}

	private void BrowseForRoot()
	{
		using var dialog = new FolderBrowserDialog
		{
			Description = "选择本地数据模组根目录（其中每个子文件夹是一个模组包）",
			UseDescriptionForTitle = true,
			ShowNewFolderButton = true
		};
		if (Directory.Exists(_rootPath.Text))
			dialog.InitialDirectory = _rootPath.Text;
		if (dialog.ShowDialog(this) == DialogResult.OK)
		{
			_rootPath.Text = dialog.SelectedPath;
			RefreshPackageList();
		}
	}

	private void OpenTerrainEditor()
	{
		if (_terrainAuthoringForm is null || _terrainAuthoringForm.IsDisposed)
			_terrainAuthoringForm = new TerrainMapAuthoringForm();
		if (!_terrainAuthoringForm.Visible)
			_terrainAuthoringForm.Show(this);
		else
		{
			if (_terrainAuthoringForm.WindowState == FormWindowState.Minimized)
				_terrainAuthoringForm.WindowState = FormWindowState.Normal;
			_terrainAuthoringForm.Activate();
		}
	}

	private void OpenScenarioEditor()
	{
		SimulationContentCatalog authoringCatalog = _session?.Catalog ?? SimulationContentCatalog.BuiltIn;
		if (_scenarioAuthoringForm is null || _scenarioAuthoringForm.IsDisposed)
			_scenarioAuthoringForm = new BudgetScenarioAuthoringForm(authoringCatalog);
		if (!_scenarioAuthoringForm.Visible)
			_scenarioAuthoringForm.Show(this);
		else
		{
			if (_scenarioAuthoringForm.WindowState == FormWindowState.Minimized)
				_scenarioAuthoringForm.WindowState = FormWindowState.Normal;
			_scenarioAuthoringForm.Activate();
		}
	}

	private void RefreshPackageList()
	{
		if (_session is not null && !PersistCurrentDraft(showStatus: false))
		{
			SetStatus("刷新已取消：当前编辑草稿无法写入恢复区，仍保留在此窗口。", failed: true);
			return;
		}
		_session = null;
		ClearDefinitionBrowser();
		_recoveryDrafts.Clear();
		_createUnitTypeButton.Enabled = false;
		_packages.Items.Clear();
		ClearProfile();
		_reloadPackageButton.Enabled = false;
		if (string.IsNullOrWhiteSpace(_rootPath.Text))
		{
			SetStatus("请先选择模组根目录。", failed: true);
			return;
		}

		IReadOnlyList<ModInventoryEntry> packages = PriceProfileEditorSession.ScanPackages(_rootPath.Text);
		foreach (ModInventoryEntry package in packages.Where(candidate => candidate.IsValid))
			_packages.Items.Add(package);
		if (_packages.Items.Count == 0)
		{
			string invalidReason = packages.FirstOrDefault(candidate => !candidate.IsValid)?.Status ?? "目录中尚无模组包；可新建单位与价格数据包。";
			SetStatus(invalidReason, failed: packages.Any(candidate => !candidate.IsValid));
			return;
		}
		_packages.DisplayMember = nameof(ModInventoryEntry.Name);
		_packages.SelectedIndex = 0;
		if (packages.Any(candidate => !candidate.IsValid))
			SetStatus("已列出有效模组；另有无效模组，需先在模组管理中修复。", failed: true);
	}

	private void LoadSelectedPackage()
	{
		if (_loadingControls)
			return;
		if (_packages.SelectedItem is not ModInventoryEntry package)
			return;
		string? previousPackageId = _session?.PackageId;
		if (_session is not null && !PersistCurrentDraft(showStatus: false))
		{
			_loadingControls = true;
			try
			{
				_packages.SelectedItem = _packages.Items.Cast<ModInventoryEntry>().FirstOrDefault(item =>
					string.Equals(item.Id, previousPackageId, StringComparison.OrdinalIgnoreCase));
			}
			finally
			{
				_loadingControls = false;
			}
			SetStatus("切换已取消：当前编辑草稿无法写入恢复区，仍保留在此窗口。", failed: true);
			return;
		}
		if (!PriceProfileEditorSession.TryOpen(_rootPath.Text, package.Id, out PriceProfileEditorSession? session,
			out string reason, _packageBackupRoot))
		{
			_session = null;
			ClearDefinitionBrowser();
			_recoveryDrafts.Clear();
			_currentProfileDirty = false;
			ResetEditHistory();
			_createUnitTypeButton.Enabled = false;
			ClearProfile();
			SetStatus(reason, failed: true);
			return;
		}
		_session = session;
		ClearProfile();
		_recoveryDrafts.Clear();
		_currentProfileDirty = false;
		_lastFormSnapshot = null;
		ResetEditHistory();
		_createUnitTypeButton.Enabled = true;
		_reloadPackageButton.Enabled = true;
		bool recoveryLoaded = _draftRecoveryStore.TryLoad(session!.PackageRoot, session.PackageId,
			session.PackageContentSha256, out IReadOnlyList<PriceProfileFormDraft> recoveredDrafts,
			out bool recoveryFound, out string recoveryReason);
		if (recoveryLoaded && recoveryFound)
		{
			foreach (PriceProfileFormDraft draft in recoveredDrafts)
			{
				bool definitionExists = draft.IsUnit
					? session.TryGetUnitPrice(draft.DefinitionId, out _)
					: session.TryGetWeaponPrice(draft.DefinitionId, out _);
				if (definitionExists)
					_recoveryDrafts[ProfileKey(draft.DefinitionId, draft.IsUnit)] = draft;
			}
			if (_recoveryDrafts.Count != recoveredDrafts.Count)
				recoveryReason = "部分恢复条目不再对应此包中的单位/武器定义，已跳过；文件保留。";
		}
		else if (!recoveryLoaded)
			recoveryReason = recoveryReason.Length == 0 ? "读取价格恢复草稿失败。" : recoveryReason;

		_unitDefinitions = session.GetUnits();
		_weaponDefinitions = session.GetWeapons();
		_loadingControls = true;
		try
		{
			_definitionSearch.Clear();
			FillGrid(_unitsGrid, _unitDefinitions);
			FillGrid(_weaponsGrid, _weaponDefinitions);
		}
		finally
		{
			_loadingControls = false;
		}

		PriceProfileFormDraft? preferredDraft = _recoveryDrafts.Values.FirstOrDefault();
		if (preferredDraft is not null)
		{
			SelectDefinition(preferredDraft.DefinitionId, preferredDraft.IsUnit);
			SelectGridRow(preferredDraft.IsUnit ? _unitsGrid : _weaponsGrid, preferredDraft.IsUnit);
		}
		else if (_unitsGrid.Rows.Count > 0 && _unitsGrid.Rows[0].Tag is string firstUnitId)
		{
			SelectDefinition(firstUnitId, isUnit: true);
			SelectGridRow(_unitsGrid, isUnit: true);
		}
		else if (_weaponsGrid.Rows.Count > 0 && _weaponsGrid.Rows[0].Tag is string firstWeaponId)
		{
			SelectDefinition(firstWeaponId, isUnit: false);
			SelectGridRow(_weaponsGrid, isUnit: false);
		}
		else
			ClearProfile();
		UpdateDefinitionSearchSummary();

		if (_recoveryDrafts.Count > 0)
			SetStatus($"已恢复 {_recoveryDrafts.Count} 条未发布价格草稿；原数据包文件尚未修改。", failed: false);
		else if (!string.IsNullOrEmpty(recoveryReason))
			SetStatus(recoveryReason, failed: true);
		else
			SetStatus($"已加载 {session.PackageName}；价格编辑通过共享 Core 模组加载器校验。", failed: false);
	}

	private void CreateUnitType()
	{
		if (_session is null)
		{
			SetStatus("先选择并加载一个数据包，再创建单位类型。", failed: true);
			return;
		}
		using var dialog = new UnitDefinitionAuthoringDialog(_session);
		if (dialog.ShowDialog(this) != DialogResult.OK)
			return;
		LoadSelectedPackage();
		SelectDefinition(dialog.CreatedDefinitionId, isUnit: true);
		SetStatus($"单位类型 {dialog.CreatedDefinitionId} 已保存；Core 已验证默认挂载部署。平台 Estimated ${dialog.CreatedPlatformPrice:N0}，同一成本目录的默认采购报价 ${dialog.CreatedDefaultDeploymentPrice:N0}。", failed: false);
	}

	private void FillGrid(DataGridView grid, IReadOnlyList<PriceDefinitionChoice> definitions)
	{
		grid.Rows.Clear();
		foreach (PriceDefinitionChoice definition in definitions)
		{
			int rowIndex = grid.Rows.Add(definition.Name, definition.Price.ToString("N0", CultureInfo.InvariantCulture), definition.Evidence.ToString());
			grid.Rows[rowIndex].Tag = definition.Id;
		}
	}

	private void ClearDefinitionBrowser()
	{
		_unitDefinitions = Array.Empty<PriceDefinitionChoice>();
		_weaponDefinitions = Array.Empty<PriceDefinitionChoice>();
		bool wasLoading = _loadingControls;
		_loadingControls = true;
		try
		{
			_definitionSearch.Clear();
			_unitsGrid.Rows.Clear();
			_weaponsGrid.Rows.Clear();
		}
		finally
		{
			_loadingControls = wasLoading;
		}
		_definitionSearchSummary.Text = "0 项";
	}

	private void RefreshDefinitionFilter()
	{
		if (_loadingControls)
			return;

		bool isUnit = _definitionTabs.SelectedIndex == 0;
		DataGridView grid = isUnit ? _unitsGrid : _weaponsGrid;
		IReadOnlyList<PriceDefinitionChoice> definitions = isUnit ? _unitDefinitions : _weaponDefinitions;
		string? selectedId = grid.CurrentRow?.Tag as string;
		if (selectedId is null && _selectedDefinitionIsUnit == isUnit)
			selectedId = _selectedDefinitionId;
		PriceDefinitionChoice[] filtered = definitions
			.Where(definition => MatchesDefinitionSearch(definition, _definitionSearch.Text))
			.ToArray();

		_loadingControls = true;
		try
		{
			FillGrid(grid, filtered);
			DataGridViewRow? restoredRow = selectedId is null
				? null
				: grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(row =>
					string.Equals(row.Tag as string, selectedId, StringComparison.OrdinalIgnoreCase));
			grid.ClearSelection();
			if (restoredRow is null)
				grid.CurrentCell = null;
			else
			{
				restoredRow.Selected = true;
				grid.CurrentCell = restoredRow.Cells[0];
			}
		}
		finally
		{
			_loadingControls = false;
		}
		UpdateDefinitionSearchSummary(filteredCount: filtered.Length, definitions: definitions, isUnit: isUnit);
	}

	private void UpdateDefinitionSearchSummary()
	{
		bool isUnit = _definitionTabs.SelectedIndex == 0;
		IReadOnlyList<PriceDefinitionChoice> definitions = isUnit ? _unitDefinitions : _weaponDefinitions;
		int filteredCount = definitions.Count(definition => MatchesDefinitionSearch(definition, _definitionSearch.Text));
		UpdateDefinitionSearchSummary(filteredCount, definitions, isUnit);
	}

	private void UpdateDefinitionSearchSummary(int filteredCount,
		IReadOnlyList<PriceDefinitionChoice> definitions, bool isUnit)
	{
		_definitionSearchSummary.Text = filteredCount == definitions.Count
			? $"共 {definitions.Count:N0} 项"
			: $"显示 {filteredCount:N0}/{definitions.Count:N0} 项";
		if (_selectedDefinitionId is not null && _selectedDefinitionIsUnit == isUnit)
		{
			PriceDefinitionChoice? selected = definitions.FirstOrDefault(definition =>
				string.Equals(definition.Id, _selectedDefinitionId, StringComparison.OrdinalIgnoreCase));
			if (selected is not null && !MatchesDefinitionSearch(selected, _definitionSearch.Text))
				_definitionSearchSummary.Text += " · 当前编辑项已隐藏";
		}
	}

	internal static bool MatchesDefinitionSearch(PriceDefinitionChoice definition, string? searchText)
	{
		string normalizedSearch = NormalizeDefinitionSearchText(searchText ?? string.Empty);
		return normalizedSearch.Length == 0
			|| NormalizeDefinitionSearchText(definition.Id).Contains(normalizedSearch, StringComparison.Ordinal)
			|| NormalizeDefinitionSearchText(definition.Name).Contains(normalizedSearch, StringComparison.Ordinal);
	}

	private static string NormalizeDefinitionSearchText(string value) =>
		string.Concat(value.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant));

	internal string? SelectedDefinitionIdForSelfTest => _selectedDefinitionId;

	private void SelectActiveGridRow()
	{
		if (_definitionTabs.SelectedIndex == 0)
			SelectGridRow(_unitsGrid, isUnit: true);
		else
			SelectGridRow(_weaponsGrid, isUnit: false);
	}

	private void SelectGridRow(DataGridView grid, bool isUnit)
	{
		if (_loadingControls)
			return;
		if (!ReferenceEquals(grid, _definitionTabs.SelectedIndex == 0 ? _unitsGrid : _weaponsGrid))
			return;
		if (_session is null || grid.CurrentRow?.Tag is not string definitionId)
		{
			PersistCurrentDraft(showStatus: false);
			_currentProfileDirty = false;
			_lastFormSnapshot = null;
			ResetEditHistory();
			ClearProfile();
			return;
		}
		if (string.Equals(_selectedDefinitionId, definitionId, StringComparison.OrdinalIgnoreCase)
			&& _selectedDefinitionIsUnit == isUnit)
			return;
		PersistCurrentDraft(showStatus: false);
		_selectedDefinitionId = definitionId;
		_selectedDefinitionIsUnit = isUnit;
		_currentProfileDirty = false;
		ResetEditHistory();
		_loadingControls = true;
		try
		{
			if (isUnit && _session.TryGetUnitPrice(definitionId, out UnitCostProfile unitProfile))
				LoadProfile(unitProfile);
			else if (!isUnit && _session.TryGetWeaponPrice(definitionId, out WeaponCostProfile weaponProfile))
				LoadProfile(weaponProfile);
			else
				throw new InvalidOperationException($"成本目录缺少 {definitionId} 的价格档案。");
			if (_recoveryDrafts.TryGetValue(ProfileKey(definitionId, isUnit), out PriceProfileFormDraft? recovered))
			{
				ApplyDraftToControls(recovered);
				_currentProfileDirty = true;
			}
			_selectedDefinition.Text = $"{(isUnit ? "单位" : "武器")}：{definitionId}";
			_saveButton.Enabled = true;
		}
		catch (Exception exception)
		{
			ClearProfile();
			SetStatus(exception.Message, failed: true);
		}
		finally
		{
			_loadingControls = false;
		}
		_lastFormSnapshot = CaptureCurrentFormDraft();
		UpdateEvidenceControls();
		UpdateUndoRedoButtons();
	}

	private void LoadProfile(UnitCostProfile profile)
	{
		_price.Value = ToControlValue(profile.PlatformPriceUsd, _price.Maximum);
		_evidence.SelectedItem = profile.Evidence;
		_referenceLow.Value = ToControlValue(profile.ReferenceLowUsd ?? 0, _referenceLow.Maximum);
		_referenceHigh.Value = ToControlValue(profile.ReferenceHighUsd ?? 0, _referenceHigh.Maximum);
		_referenceYear.Value = Math.Clamp(profile.ReferencePriceYear ?? 0, 0, 2100);
		_referenceQuantity.Value = Math.Clamp(profile.ReferenceQuantity ?? 0, 0, 1_000_000_000);
		_currency.Text = profile.ReferenceCurrency;
		_sourceUrl.Text = profile.SourceUrl;
		_accessDate.Text = profile.SourceAccessDate;
		_referenceBasis.Text = profile.ReferenceBasis;
		_methodology.Text = profile.Methodology;
		_costType.Text = profile.ReferenceCostType;
		_inclusions.Text = profile.ReferenceInclusions;
	}

	private void LoadProfile(WeaponCostProfile profile)
	{
		_price.Value = ToControlValue(profile.UnitPriceUsd, _price.Maximum);
		_evidence.SelectedItem = profile.Evidence;
		_referenceLow.Value = ToControlValue(profile.ReferenceLowUsd ?? 0, _referenceLow.Maximum);
		_referenceHigh.Value = ToControlValue(profile.ReferenceHighUsd ?? 0, _referenceHigh.Maximum);
		_referenceYear.Value = Math.Clamp(profile.ReferencePriceYear ?? 0, 0, 2100);
		_referenceQuantity.Value = Math.Clamp(profile.ReferenceQuantity ?? 0, 0, 1_000_000_000);
		_currency.Text = profile.ReferenceCurrency;
		_sourceUrl.Text = profile.SourceUrl;
		_accessDate.Text = profile.SourceAccessDate;
		_referenceBasis.Text = profile.ReferenceBasis;
		_methodology.Text = profile.Methodology;
		_costType.Text = profile.ReferenceCostType;
		_inclusions.Text = profile.ReferenceInclusions;
	}

	private void DraftControlChanged(object? sender, EventArgs e)
	{
		if (_loadingControls || _session is null || _selectedDefinitionId is null)
			return;

		PriceProfileFormDraft? current = CaptureCurrentFormDraft();
		if (current is null)
			return;
		if (_lastFormSnapshot is not null && _lastFormSnapshot != current)
		{
			if (_undoHistory.Count == 100)
				_undoHistory.RemoveAt(0);
			_undoHistory.Add(_lastFormSnapshot);
			_redoHistory.Clear();
		}
		_lastFormSnapshot = current;
		_currentProfileDirty = true;
		_saveButton.Enabled = true;
		_draftRecoveryTimer.Stop();
		_draftRecoveryTimer.Start();
		UpdateUndoRedoButtons();
	}

	private PriceProfileFormDraft? CaptureCurrentFormDraft()
	{
		if (_selectedDefinitionId is null)
			return null;
		return new PriceProfileFormDraft(_selectedDefinitionId, _selectedDefinitionIsUnit,
			_price.Value.ToString(CultureInfo.InvariantCulture), _evidence.SelectedItem?.ToString() ?? string.Empty,
			_referenceLow.Value.ToString(CultureInfo.InvariantCulture), _referenceHigh.Value.ToString(CultureInfo.InvariantCulture),
			_referenceYear.Value.ToString(CultureInfo.InvariantCulture), _referenceQuantity.Value.ToString(CultureInfo.InvariantCulture),
			_currency.Text, _sourceUrl.Text, _accessDate.Text, _referenceBasis.Text, _methodology.Text,
			_costType.Text, _inclusions.Text);
	}

	private void ApplyDraftToControls(PriceProfileFormDraft draft)
	{
		if (!string.Equals(draft.DefinitionId, _selectedDefinitionId, StringComparison.OrdinalIgnoreCase)
			|| draft.IsUnit != _selectedDefinitionIsUnit)
			throw new InvalidOperationException("恢复草稿与当前价格定义不匹配。");
		SetNumericValue(_price, draft.Price);
		if (Enum.TryParse(draft.Evidence, ignoreCase: false, out CostEvidenceKind evidence)
			&& Enum.IsDefined(evidence))
			_evidence.SelectedItem = evidence;
		else
			_evidence.SelectedIndex = -1;
		SetNumericValue(_referenceLow, draft.ReferenceLow);
		SetNumericValue(_referenceHigh, draft.ReferenceHigh);
		SetNumericValue(_referenceYear, draft.ReferenceYear);
		SetNumericValue(_referenceQuantity, draft.ReferenceQuantity);
		_currency.Text = draft.Currency;
		_sourceUrl.Text = draft.SourceUrl;
		_accessDate.Text = draft.AccessDate;
		_referenceBasis.Text = draft.ReferenceBasis;
		_methodology.Text = draft.Methodology;
		_costType.Text = draft.CostType;
		_inclusions.Text = draft.Inclusions;
	}

	private static void SetNumericValue(NumericUpDown control, string value)
	{
		if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
			return;
		control.Value = Math.Clamp(parsed, control.Minimum, control.Maximum);
	}

	private bool PersistCurrentDraft(bool showStatus)
	{
		if (_session is null)
			return true;
		if (_currentProfileDirty && CaptureCurrentFormDraft() is PriceProfileFormDraft current)
			_recoveryDrafts[ProfileKey(current.DefinitionId, current.IsUnit)] = current;
		bool saved = _draftRecoveryStore.TrySave(_session.PackageRoot, _session.PackageId,
			_session.PackageContentSha256, _recoveryDrafts.Values.ToArray(), out string reason);
		if (!saved)
		{
			if (showStatus)
				SetStatus("价格恢复草稿未能落盘：" + reason, failed: true);
			return false;
		}
		if (showStatus && _recoveryDrafts.Count > 0)
			SetStatus($"未发布编辑已自动保存到本地恢复区（{_recoveryDrafts.Count} 条）；数据包尚未修改。", failed: false);
		return true;
	}

	private void UndoCurrentProfileEdit()
	{
		if (_undoHistory.Count == 0 || CaptureCurrentFormDraft() is not PriceProfileFormDraft current)
			return;
		_redoHistory.Add(current);
		PriceProfileFormDraft previous = _undoHistory[^1];
		_undoHistory.RemoveAt(_undoHistory.Count - 1);
		ApplyHistorySnapshot(previous);
	}

	private void RedoCurrentProfileEdit()
	{
		if (_redoHistory.Count == 0 || CaptureCurrentFormDraft() is not PriceProfileFormDraft current)
			return;
		if (_undoHistory.Count == 100)
			_undoHistory.RemoveAt(0);
		_undoHistory.Add(current);
		PriceProfileFormDraft next = _redoHistory[^1];
		_redoHistory.RemoveAt(_redoHistory.Count - 1);
		ApplyHistorySnapshot(next);
	}

	private void ApplyHistorySnapshot(PriceProfileFormDraft snapshot)
	{
		_loadingControls = true;
		try
		{
			ApplyDraftToControls(snapshot);
		}
		finally
		{
			_loadingControls = false;
		}
		_lastFormSnapshot = snapshot;
		_currentProfileDirty = true;
		_draftRecoveryTimer.Stop();
		_draftRecoveryTimer.Start();
		UpdateEvidenceControls();
		UpdateUndoRedoButtons();
	}

	private void ResetEditHistory()
	{
		_undoHistory.Clear();
		_redoHistory.Clear();
		UpdateUndoRedoButtons();
	}

	private void UpdateUndoRedoButtons()
	{
		_undoButton.Enabled = _undoHistory.Count > 0;
		_redoButton.Enabled = _redoHistory.Count > 0;
	}

	private static string ProfileKey(string definitionId, bool isUnit) =>
		(isUnit ? "U:" : "W:") + definitionId;

	private void UpdateEvidenceControls()
	{
		if (_loadingControls)
			return;
		bool referenceIsRequired = _evidence.SelectedItem is CostEvidenceKind.Published or CostEvidenceKind.Proxy;
		foreach (Control control in new Control[]
			{ _referenceLow, _referenceHigh, _referenceYear, _referenceQuantity, _currency, _sourceUrl, _accessDate, _referenceBasis })
			control.Enabled = referenceIsRequired;
	}

	private void SaveCurrentProfile()
	{
		if (_session is null || _selectedDefinitionId is null || _evidence.SelectedItem is not CostEvidenceKind evidence)
			return;
		_draftRecoveryTimer.Stop();
		string savedDefinitionId = _selectedDefinitionId;
		bool savedDefinitionIsUnit = _selectedDefinitionIsUnit;
		string priorPackageContentSha256 = _session.PackageContentSha256;
		string reason;
		bool succeeded;
		if (_selectedDefinitionIsUnit)
		{
			succeeded = _session.TrySave(new UnitCostProfile(_selectedDefinitionId, decimal.ToInt64(_price.Value), evidence,
				OptionalLong(evidence, _referenceLow.Value), OptionalLong(evidence, _referenceHigh.Value), OptionalInt(evidence, _referenceYear.Value),
				_evidenceMetadata(evidence, _currency.Text), _evidenceMetadata(evidence, _sourceUrl.Text), _methodology.Text.Trim(),
				_evidenceMetadata(evidence, _accessDate.Text), _evidenceMetadata(evidence, _referenceBasis.Text),
				OptionalInt(evidence, _referenceQuantity.Value), _costType.Text.Trim(), _inclusions.Text.Trim()), out reason);
		}
		else
		{
			succeeded = _session.TrySave(new WeaponCostProfile(_selectedDefinitionId, decimal.ToInt64(_price.Value), evidence,
				OptionalLong(evidence, _referenceLow.Value), OptionalLong(evidence, _referenceHigh.Value), OptionalInt(evidence, _referenceYear.Value),
				_evidenceMetadata(evidence, _currency.Text), _evidenceMetadata(evidence, _sourceUrl.Text), _methodology.Text.Trim(),
				_evidenceMetadata(evidence, _accessDate.Text), _evidenceMetadata(evidence, _referenceBasis.Text),
				OptionalInt(evidence, _referenceQuantity.Value), _costType.Text.Trim(), _inclusions.Text.Trim()), out reason);
		}
		if (!succeeded)
		{
			PersistCurrentDraft(showStatus: false);
			SetStatus("未保存：" + reason, failed: true);
			return;
		}
		_recoveryDrafts.Remove(ProfileKey(savedDefinitionId, savedDefinitionIsUnit));
		_currentProfileDirty = false;
		_lastFormSnapshot = null;
		ResetEditHistory();
		LoadSelectedPackage();
		SelectDefinition(savedDefinitionId, savedDefinitionIsUnit);
		bool packageIdentityChanged = !string.Equals(priorPackageContentSha256, _session.PackageContentSha256,
			StringComparison.OrdinalIgnoreCase);
		string cleanupReason = string.Empty;
		bool staleDraftRemoved = !packageIdentityChanged
			|| _draftRecoveryStore.TryRemove(_session.PackageRoot, _session.PackageId,
				priorPackageContentSha256, out cleanupReason);
		SetStatus(!staleDraftRemoved
			? "价格档案已保存；旧恢复版本未能清除，仍保留且不会自动应用到不同内容版本：" + cleanupReason
			: _recoveryDrafts.Count > 0
			? $"价格档案已通过 Core 校验并保存；另有 {_recoveryDrafts.Count} 条未发布草稿已保留。"
			: "价格档案已通过 Core 校验并保存；旧文件备份位于本机应用数据目录。", failed: false);
	}

	private static string _evidenceMetadata(CostEvidenceKind evidence, string value) =>
		evidence == CostEvidenceKind.Estimated ? string.Empty : value.Trim();

	private static long? OptionalLong(CostEvidenceKind evidence, decimal value) =>
		evidence == CostEvidenceKind.Estimated || value <= 0 ? null : decimal.ToInt64(value);
	private static int? OptionalInt(CostEvidenceKind evidence, decimal value) =>
		evidence == CostEvidenceKind.Estimated || value <= 0 ? null : decimal.ToInt32(value);

	private void SelectDefinition(string? id, bool isUnit)
	{
		if (id is null)
			return;
		_definitionTabs.SelectedIndex = isUnit ? 0 : 1;
		DataGridView grid = isUnit ? _unitsGrid : _weaponsGrid;
		foreach (DataGridViewRow row in grid.Rows)
		{
			if (string.Equals(row.Tag as string, id, StringComparison.OrdinalIgnoreCase))
			{
				row.Selected = true;
				grid.CurrentCell = row.Cells[0];
				break;
			}
		}
	}

	private void CreatePricePackage()
	{
		if (string.IsNullOrWhiteSpace(_rootPath.Text))
		{
			SetStatus("先指定新数据包的模组根目录。", failed: true);
			return;
		}
		using var dialog = new NewDataPackageDialog();
		if (dialog.ShowDialog(this) != DialogResult.OK)
			return;
		if (!PriceProfileEditorSession.TryCreateDataPackage(_rootPath.Text, dialog.PackageId, dialog.PackageName,
			out PriceProfileEditorSession? session, out string reason, _packageBackupRoot))
		{
			SetStatus("新建失败：" + reason, failed: true);
			return;
		}
		_rootPath.Text = Path.GetFullPath(_rootPath.Text);
		RefreshPackageList();
		_packages.SelectedItem = _packages.Items.Cast<ModInventoryEntry>().FirstOrDefault(package =>
			string.Equals(package.Id, session!.PackageId, StringComparison.OrdinalIgnoreCase));
		SetStatus("数据包已创建；可先从模板派生单位，再编辑单位/武器价格。", failed: false);
	}

	private void ClearProfile()
	{
		_selectedDefinitionId = null;
		_currentProfileDirty = false;
		_lastFormSnapshot = null;
		ResetEditHistory();
		_selectedDefinition.Text = "先选择一个单位或武器。";
		_saveButton.Enabled = false;
	}

	protected override void OnFormClosing(FormClosingEventArgs e)
	{
		_draftRecoveryTimer.Stop();
		bool hasUnpublishedDrafts = _currentProfileDirty || _recoveryDrafts.Count > 0;
		if (hasUnpublishedDrafts && _session is not null)
		{
			bool recovered = PersistCurrentDraft(showStatus: false);
			string message = recovered
				? $"仍有 {_recoveryDrafts.Count} 条未发布价格草稿，已写入本机恢复区；关闭后可在下次打开时继续。仍要关闭吗？"
				: "未发布价格草稿未能写入恢复区。继续关闭可能丢失这些编辑。仍要关闭吗？";
			if (MessageBox.Show(this, message, "未发布价格草稿", MessageBoxButtons.YesNo,
				MessageBoxIcon.Warning) != DialogResult.Yes)
			{
				e.Cancel = true;
				_draftRecoveryTimer.Start();
				return;
			}
		}
		base.OnFormClosing(e);
		if (!e.Cancel)
			SaveWindowLayout();
	}

	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		_draftRecoveryTimer.Dispose();
		base.OnFormClosed(e);
	}

	private void RestoreWindowLayout()
	{
		if (_windowLayoutStore is null)
			return;
		if (!_windowLayoutStore.TryLoad(out EditorWindowLayoutState? state, out string reason)
			|| state is null)
		{
			if (!string.IsNullOrWhiteSpace(reason))
				System.Diagnostics.Trace.TraceWarning("编辑器窗口布局未恢复：{0}", reason);
			return;
		}

		Rectangle savedBounds = new(state.Left, state.Top, state.Width, state.Height);
		Rectangle workingArea = Screen.FromRectangle(savedBounds).WorkingArea;
		StartPosition = FormStartPosition.Manual;
		Bounds = EditorWindowLayoutStore.ClampToWorkingArea(savedBounds, workingArea, MinimumSize);
		if (_mainSplit is { IsHandleCreated: true } split && state.SplitterDistance > 0)
		{
			int minimum = split.Panel1MinSize;
			int maximum = split.ClientSize.Width - split.SplitterWidth - split.Panel2MinSize;
			if (maximum >= minimum)
				split.SplitterDistance = Math.Clamp(state.SplitterDistance, minimum, maximum);
		}
		if (state.Maximized)
			WindowState = FormWindowState.Maximized;
	}

	private void SaveWindowLayout()
	{
		if (_windowLayoutStore is null)
			return;
		Rectangle normalBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
		if (normalBounds.Width <= 0 || normalBounds.Height <= 0)
			return;
		var state = new EditorWindowLayoutState(EditorWindowLayoutState.CurrentSchemaVersion,
			normalBounds.Left, normalBounds.Top, normalBounds.Width, normalBounds.Height,
			WindowState == FormWindowState.Maximized, _mainSplit?.SplitterDistance ?? 0);
		if (!_windowLayoutStore.TrySave(state, out string reason))
			System.Diagnostics.Trace.TraceWarning("编辑器窗口布局未保存：{0}", reason);
	}

	private void SetStatus(string message, bool failed)
	{
		_status.Text = message;
		_status.ForeColor = failed ? Color.Firebrick : Color.DarkGreen;
	}

	private static DataGridView CreateGrid()
	{
		var grid = new DataGridView
		{
			Dock = DockStyle.Fill,
			ReadOnly = true,
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			MultiSelect = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect,
			AutoGenerateColumns = false,
			RowHeadersVisible = false,
			BackgroundColor = SystemColors.Window
		};
		grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "型号/定义", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
		grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "当前价格", Width = 130 });
		grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "证据类型", Width = 100 });
		return grid;
	}

	private static NumericUpDown MoneyControl(decimal minimum) => new()
	{
		Minimum = minimum,
		Maximum = 9_000_000_000_000_000_000M,
		DecimalPlaces = 0,
		ThousandsSeparator = true,
		Dock = DockStyle.Fill
	};

	private static TextBox MultiLineTextBox() => new()
	{
		Dock = DockStyle.Fill,
		Multiline = true,
		ScrollBars = ScrollBars.Vertical,
		Height = 66
	};

	private static decimal ToControlValue(long value, decimal maximum) => Math.Clamp((decimal)value, 0, maximum);
}

internal sealed class NewDataPackageDialog : Form
{
	private readonly TextBox _id = new() { Dock = DockStyle.Fill, PlaceholderText = "example-prices" };
	private readonly TextBox _name = new() { Dock = DockStyle.Fill, PlaceholderText = "战术内容包" };

	public NewDataPackageDialog()
	{
		Text = "新建数据模组";
		FormBorderStyle = FormBorderStyle.FixedDialog;
		StartPosition = FormStartPosition.CenterParent;
		MinimizeBox = false;
		MaximizeBox = false;
		ClientSize = new Size(500, 180);
		var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 3 };
		layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
		layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
		layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		layout.Controls.Add(new Label { Text = "模组 ID", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
		layout.Controls.Add(_id, 1, 0);
		layout.Controls.Add(new Label { Text = "显示名称", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
		layout.Controls.Add(_name, 1, 1);
		var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
		var create = new Button { Text = "创建", DialogResult = DialogResult.OK, AutoSize = true };
		var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, AutoSize = true };
		buttons.Controls.Add(create);
		buttons.Controls.Add(cancel);
		layout.Controls.Add(buttons, 0, 2);
		layout.SetColumnSpan(buttons, 2);
		Controls.Add(layout);
		AcceptButton = create;
		CancelButton = cancel;
		create.Click += (_, e) =>
		{
			if (string.IsNullOrWhiteSpace(_id.Text) || string.IsNullOrWhiteSpace(_name.Text))
			{
				MessageBox.Show(this, "模组 ID 和名称都必须填写。", "信息不完整", MessageBoxButtons.OK, MessageBoxIcon.Warning);
				DialogResult = DialogResult.None;
			}
		};
	}

	public string PackageId => _id.Text.Trim();
	public string PackageName => _name.Text.Trim();
}
