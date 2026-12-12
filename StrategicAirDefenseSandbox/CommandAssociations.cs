#nullable enable

namespace StrategicAirDefenseSandbox;

/// <summary>
/// Explicit one-level command-root relationships. The member Unit owns the direct root ID;
/// SimulationWorld validates every mutation, persistence reference, and group query.
/// Command association is not a tactical data link and never creates physical inventory.
/// </summary>
public sealed partial class SimulationWorld
{
	public Unit? GetCommandRoot(Unit member)
	{
		if (!IsRegisteredUnit(member) || !member.IsAlive || !member.CommandRootUnitId.HasValue)
			return null;

		Unit? root = GetUnit(member.CommandRootUnitId.Value);
		return root != null && root.IsAlive && IsCommandRootDefinition(root.Definition)
			&& root.Faction == member.Faction && !root.CommandRootUnitId.HasValue
			&& CanAssociateCommandRootDefinitions(member.Definition, member.Faction, root.Definition, out _)
			? root
			: null;
	}

	/// <summary>Returns live members plus the root itself; inventories remain on their physical owners.</summary>
	public IReadOnlyList<Unit> GetCommandGroupMembers(Unit root)
	{
		if (!IsRegisteredUnit(root) || !root.IsAlive || !IsCommandRootDefinition(root.Definition)
			|| root.CommandRootUnitId.HasValue)
			return Array.Empty<Unit>();

		return Units.Where(unit => unit.IsAlive && unit.Faction == root.Faction
			&& (unit.Id == root.Id || unit.CommandRootUnitId == root.Id
				&& CanAssociateCommandRootDefinitions(unit.Definition, unit.Faction, root.Definition, out _)))
			.OrderBy(unit => unit.Id).ToArray();
	}

	/// <summary>
	/// Lists real physical storage members in one explicitly associated command group.
	/// The command vehicle is never promoted to a warehouse by this relationship.
	/// </summary>
	public IReadOnlyList<Unit> GetCommandGroupStorageMembers(Unit root, string materialId)
	{
		if (string.IsNullOrWhiteSpace(materialId) || !IsRegisteredUnit(root) || !root.IsAlive)
			return Array.Empty<Unit>();

		return GetCommandGroupMembers(root)
			.Where(unit => unit.Id != root.Id && unit.LogisticsStorageCapacityKg > 0.0
				&& CanStoreLogisticsMaterial(unit, materialId))
			.OrderBy(unit => unit.Id).ToArray();
	}

	/// <summary>Projects stock held by real member stores; no inventory is moved onto or duplicated at the root.</summary>
	public long GetAvailableCommandGroupLogisticsStock(Unit root, string materialId)
		=> GetCommandGroupStorageMembers(root, materialId)
			.Sum(location => (long)GetAvailableLogisticsStock(location, materialId));

	/// <summary>Projects free mass capacity across compatible physical member stores.</summary>
	public double GetCommandGroupFreeLogisticsMassKg(Unit root, string materialId)
	{
		if (!TryGetLogisticsMaterial(materialId, out _))
			return double.NaN;
		return GetCommandGroupStorageMembers(root, materialId)
			.Sum(GetLogisticsStorageFreeMassKg);
	}

	/// <summary>
	/// Resolves a command-root delivery request to one compatible, physical member store and
	/// starts the ordinary logistics transaction. The root is only the player's group target;
	/// it never owns cargo, capacity, reservations, or inventory.
	/// </summary>
	public bool StartLogisticsTransferToCommandGroup(Unit transporter, Unit source, Unit commandRoot,
		string materialId, int requestedCount, out Unit? receivingStorage, out string reason)
		=> StartLogisticsTransferToCommandGroup(transporter, source, commandRoot,
			new[] { new LogisticsTransferRequestLine(materialId, requestedCount) }, out receivingStorage, out reason);

	/// <summary>
	/// Resolves a mixed manifest to one real receiving store in the explicitly selected command
	/// group. Candidate choice is deterministic: maximize compatible requested lines and counts,
	/// then free physical capacity, then unit ID. Existing transfer planning remains authoritative
	/// for source reservations, transport mass, partial delivery, and inbound capacity.
	/// </summary>
	public bool StartLogisticsTransferToCommandGroup(Unit transporter, Unit source, Unit commandRoot,
		IReadOnlyList<LogisticsTransferRequestLine> requestedItems, out Unit? receivingStorage, out string reason)
	{
		receivingStorage = null;
		if (!IsRegisteredUnit(commandRoot) || !commandRoot.IsAlive
			|| !IsCommandRootDefinition(commandRoot.Definition) || commandRoot.CommandRootUnitId.HasValue
			|| !IsRegisteredUnit(transporter) || !transporter.IsAlive
			|| commandRoot.Faction != transporter.Faction)
		{
			reason = "补给目标必须是运输单位同阵营、存活且有效的指挥根；不能把货物交给失效或跨阵营编组。";
			return false;
		}
		if (requestedItems is null || requestedItems.Count == 0
			|| requestedItems.Count > LogisticsTransferTask.MaximumManifestLineCount)
		{
			reason = $"货单必须包含 1 至 {LogisticsTransferTask.MaximumManifestLineCount} 种不同物资。";
			return false;
		}

		HashSet<string> materialIds = new(StringComparer.OrdinalIgnoreCase);
		foreach (LogisticsTransferRequestLine item in requestedItems)
		{
			if (item is null || string.IsNullOrWhiteSpace(item.MaterialId)
				|| item.RequestedCount <= 0 || item.RequestedCount > 1_000_000
				|| !materialIds.Add(item.MaterialId.Trim())
				|| !TryGetLogisticsMaterial(item.MaterialId, out _))
			{
				reason = "货单含有未知、重复或无效的物资编号/数量；没有创建运输预留。";
				return false;
			}
		}

		Unit[] commandGroupMembers = GetCommandGroupMembers(commandRoot).ToArray();
		var candidates = commandGroupMembers
			.Where(unit => unit.Id != commandRoot.Id && unit.Id != transporter.Id
				&& (source == null || unit.Id != source.Id)
				&& unit.IsGroundUnit && unit.LogisticsStorageCapacityKg > 0.0)
			.Select(unit =>
			{
				int compatibleLines = 0;
			long compatibleRequestedCount = 0;
			long activeReloadDemandCount = 0;
				foreach (LogisticsTransferRequestLine item in requestedItems)
				{
					if (!CanStoreLogisticsMaterial(unit, item.MaterialId))
						continue;
					compatibleLines++;
					compatibleRequestedCount += item.RequestedCount;
				}
				foreach (Unit member in commandGroupMembers)
				{
					GroundWeaponReloadTask? reloadTask = member.GroundWeaponReloadTask;
					if (reloadTask?.IsActive != true || reloadTask.SourceStorageUnitId != unit.Id)
						continue;
					double distanceKm = MeasureDistance3DKm(member.X, member.Y,
						GetEngagementAltitudeKm(member), unit.X, unit.Y, GetEngagementAltitudeKm(unit));
					if (!double.IsFinite(distanceKm) || distanceKm > GroundWeaponReloadSupportRadiusKm)
						continue;
					foreach (GroundWeaponReloadLine reloadLine in reloadTask.Items)
					{
						LogisticsTransferRequestLine? matchingRequest = requestedItems.FirstOrDefault(item =>
							string.Equals(item.MaterialId, reloadLine.MaterialId, StringComparison.OrdinalIgnoreCase));
						if (matchingRequest == null)
							continue;
						int remainingDemand = Math.Max(0, reloadLine.RequestedCount
							- reloadLine.CompletedCount - reloadLine.ReservedCount);
					activeReloadDemandCount = Math.Min(1_000_000_000L, activeReloadDemandCount
						+ Math.Min((long)remainingDemand, matchingRequest.RequestedCount));
					}
				}
				double freeMassKg = GetLogisticsStorageFreeMassKg(unit);
				return new { Unit = unit, CompatibleLines = compatibleLines,
					CompatibleRequestedCount = compatibleRequestedCount,
					ActiveReloadDemandCount = activeReloadDemandCount, FreeMassKg = freeMassKg };
			})
			.Where(candidate => candidate.CompatibleLines > 0
				&& double.IsFinite(candidate.FreeMassKg) && candidate.FreeMassKg > 0.0)
			.OrderByDescending(candidate => candidate.ActiveReloadDemandCount)
			.ThenByDescending(candidate => candidate.CompatibleLines)
			.ThenByDescending(candidate => candidate.CompatibleRequestedCount)
			.ThenByDescending(candidate => candidate.FreeMassKg)
			.ThenBy(candidate => candidate.Unit.Id)
			.ToArray();

		if (candidates.Length == 0)
		{
			reason = "所选阵地没有可用的兼容实体成员仓库；指挥根本身不接收或保存货物。";
			return false;
		}

		string lastReason = string.Empty;
		foreach (var candidate in candidates)
		{
			if (!TryStartLogisticsTransfer(transporter, source, candidate.Unit, requestedItems,
				LogisticsTransferSourceKind.StorageInventory, out lastReason))
				continue;

			LogisticsTransferTask? task = transporter.LogisticsTransferTask;
			if (task == null || task.DestinationUnitId != candidate.Unit.Id
				|| task.DestinationCommandRootUnitId != commandRoot.Id)
			{
				throw new InvalidOperationException("阵地收货事务未绑定选中的实体仓库和指挥根。");
			}
			receivingStorage = candidate.Unit;
			reason = string.Empty;
			return true;
		}

		reason = string.IsNullOrWhiteSpace(lastReason)
			? "所选阵地内的实体仓库无法接收该货单。"
			: $"所选阵地内没有可完成本次收货的实体仓库：{lastReason}";
		return false;
	}

	/// <summary>Redirects already-loaded cargo to a compatible physical store in an explicitly selected group.</summary>
	public bool RedirectLogisticsTransferToCommandGroup(Unit transporter, Unit commandRoot,
		out Unit? receivingStorage, out string reason)
	{
		receivingStorage = null;
		if (!IsRegisteredUnit(transporter) || !transporter.IsAlive
			|| transporter.LogisticsTransferTask is not LogisticsTransferTask task
			|| !task.CargoLoaded || !HasLogisticsManifestCargo(transporter, task)
			|| !IsRegisteredUnit(commandRoot) || !commandRoot.IsAlive
			|| !IsCommandRootDefinition(commandRoot.Definition) || commandRoot.CommandRootUnitId.HasValue
			|| commandRoot.Faction != transporter.Faction
			|| !TryMeasureLogisticsManifestKg(task.Items, out double cargoMassKg))
		{
			reason = "改派目标必须是同阵营有效指挥根，且运输平台仍持有完整的已装货单。";
			return false;
		}

		var candidates = GetCommandGroupMembers(commandRoot)
			.Where(unit => unit.Id != commandRoot.Id && unit.Id != transporter.Id
				&& unit.IsGroundUnit && unit.LogisticsStorageCapacityKg > 0.0
				&& task.Items.Where(item => item.PlannedCount > 0)
					.All(item => CanStoreLogisticsMaterial(unit, item.MaterialId)))
			.Select(unit =>
			{
				double storedMassKg = GetLogisticsInventoryMassKg(unit);
				double freeMassKg = double.IsFinite(storedMassKg)
					? Math.Max(0.0, unit.LogisticsStorageCapacityKg - storedMassKg
						- GetReservedInboundMassKg(unit.Id, transporter.Id))
					: double.NaN;
				return new { Unit = unit, FreeMassKg = freeMassKg };
			})
			.Where(candidate => double.IsFinite(candidate.FreeMassKg)
				&& candidate.FreeMassKg + 1e-6 >= cargoMassKg)
			.OrderByDescending(candidate => candidate.FreeMassKg)
			.ThenBy(candidate => candidate.Unit.Id)
			.ToArray();

		if (candidates.Length == 0)
		{
			reason = "所选阵地没有兼容且有足够实体容量的收货仓库；货物仍留在当前运输平台。";
			return false;
		}

		string lastReason = string.Empty;
		foreach (var candidate in candidates)
		{
			if (!RedirectLogisticsTransfer(transporter, candidate.Unit, out lastReason))
				continue;
			if (task.DestinationUnitId != candidate.Unit.Id
				|| task.DestinationCommandRootUnitId != commandRoot.Id)
				throw new InvalidOperationException("阵地改派事务未绑定选中的实体仓库和指挥根。");
			receivingStorage = candidate.Unit;
			reason = string.Empty;
			return true;
		}

		reason = string.IsNullOrWhiteSpace(lastReason)
			? "所选阵地内的实体仓库无法接收当前货物。"
			: $"所选阵地内没有可完成本次改派的实体仓库：{lastReason}";
		return false;
	}

	public bool IsCommandGroupStorageMember(Unit root, Unit storage, string materialId)
		=> GetCommandGroupStorageMembers(root, materialId)
			.Any(location => location.Id == storage.Id);

	public IReadOnlyList<Unit> GetCommandRootCandidates(UnitDefinition memberDefinition, Faction faction)
	{
		if (memberDefinition == null || !CanJoinCommandGroup(memberDefinition)
			|| !Enum.IsDefined(typeof(Faction), faction))
			return Array.Empty<Unit>();

		return Units.Where(root => root.IsAlive && root.Faction == faction
			&& IsCommandRootDefinition(root.Definition) && !root.CommandRootUnitId.HasValue
			&& CanAssociateCommandRootDefinitions(memberDefinition, faction, root.Definition, out _))
			.OrderBy(root => root.Label, StringComparer.OrdinalIgnoreCase)
			.ThenBy(root => root.Id).ToArray();
	}

	public bool CanAssociateCommandRoot(UnitDefinition memberDefinition, Faction faction, Unit root,
		out string reason)
		=> CanAssociateCommandRootDefinition(memberDefinition, faction, root, out reason);

	public bool TrySetCommandRootAssociation(Unit member, Unit? root, out string reason)
		=> TrySetCommandRootAssociationCore(member, root, allowInitialBudgetScenarioSetup: false, out reason);

	/// <summary>
	/// Applies a stable relation while the Core factory is constructing the initial, paused budget
	/// scenario. Public runtime editing remains closed for budget matches; all entity and compatibility
	/// validation is shared with the ordinary command path.
	/// </summary>
	internal bool TrySetInitialScenarioCommandRootAssociation(Unit member, Unit root, out string reason)
		=> TrySetCommandRootAssociationCore(member, root, allowInitialBudgetScenarioSetup: true, out reason);

	private bool TrySetCommandRootAssociationCore(Unit member, Unit? root,
		bool allowInitialBudgetScenarioSetup, out string reason)
	{
		bool initialBudgetSetupAllowed = allowInitialBudgetScenarioSetup
			&& Mode == GameMode.FreeBattle && HasBudgetMatch && !BattleStarted && IsPaused;
		if (!CanEditLogisticsScenario && !initialBudgetSetupAllowed)
		{
			reason = "当前战斗阶段不能新建或改绑指挥根关系。";
			return false;
		}
		if (!IsRegisteredUnit(member) || !member.IsAlive)
		{
			reason = "关联成员必须是当前战场中的存活单位。";
			return false;
		}
		if (ReferenceEquals(member, root))
		{
			reason = "指挥车自身是关联根，不能关联到自身。";
			return false;
		}
		if (root == null)
		{
			if (member.CommandRootUnitId.HasValue)
			{
				member.CommandRootUnitId = null;
				RefreshLogisticsTransferCommandRootScopes(member, null);
				Log($"解除指挥关联：{member.Label} 已设为未关联单位。");
			}
			reason = string.Empty;
			return true;
		}
		if (!CanAssociateCommandRootDefinition(member.Definition, member.Faction, root, out reason))
			return false;
		if (member.CommandRootUnitId == root.Id)
		{
			reason = string.Empty;
			return true;
		}

		member.CommandRootUnitId = root.Id;
		RefreshLogisticsTransferCommandRootScopes(member, root);
		Log($"建立指挥关联：{member.Label} → {root.Label}。");
		reason = string.Empty;
		return true;
	}

	/// <summary>Deploys one unit with an explicit root in the same atomic world mutation.</summary>
	public Unit? DeployWithCommandRoot(UnitDefinition definition, Faction faction, double x, double y,
		Unit commandRoot, out string reason)
		=> DeployWithCommandRoot(definition, faction, x, y, null, commandRoot, out reason);

	public Unit? DeployWithCommandRoot(UnitDefinition definition, Faction faction, double x, double y,
		IEnumerable<LoadoutEntry>? initialLoadout, Unit commandRoot, out string reason)
		=> DeployCore(definition, faction, x, y, initialLoadout,
			allowScenarioReinforcement: false, reinforcementAirport: null, commandRoot, out reason);

	private bool CanAssociateCommandRootDefinition(UnitDefinition memberDefinition, Faction faction,
		Unit commandRoot, out string reason)
	{
		if (!IsRegisteredUnit(commandRoot) || !commandRoot.IsAlive
			|| commandRoot.Faction != faction || commandRoot.CommandRootUnitId.HasValue
			|| !IsCommandRootDefinition(commandRoot.Definition))
		{
			reason = "指挥根必须是当前战场中存活、同阵营且未从属于其他根的防空指挥车。";
			return false;
		}
		if (!CanAssociateCommandRootDefinitions(memberDefinition, faction, commandRoot.Definition, out reason))
			return false;
		reason = string.Empty;
		return true;
	}

	private static bool CanAssociateCommandRootDefinitions(UnitDefinition memberDefinition, Faction faction,
		UnitDefinition rootDefinition, out string reason)
	{
		if (!Enum.IsDefined(typeof(Faction), faction)
			|| !IsCommandRootDefinition(rootDefinition)
			|| !CanJoinCommandGroup(memberDefinition))
		{
			reason = "仅防空组件、后勤车或通信车可以加入有效防空指挥根。";
			return false;
		}
		if (memberDefinition.AirDefenseRole != AirDefenseComponentRole.None
			&& !string.Equals(memberDefinition.AirDefenseSystemId, rootDefinition.AirDefenseSystemId,
				StringComparison.OrdinalIgnoreCase))
		{
			reason = $"{memberDefinition.Name} 与指挥根的防空系统型号不兼容。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private static bool IsCommandRootDefinition(UnitDefinition definition)
		=> definition != null && definition.Kind == UnitKind.CommandVehicle
			&& definition.AirDefenseRole == AirDefenseComponentRole.CommandPost
			&& !string.IsNullOrWhiteSpace(definition.AirDefenseSystemId);

	public static bool CanJoinCommandGroup(UnitDefinition definition)
		=> definition != null && !IsCommandRootDefinition(definition)
			&& (definition.AirDefenseRole != AirDefenseComponentRole.None
			&& !string.IsNullOrWhiteSpace(definition.AirDefenseSystemId)
			|| definition.Kind is UnitKind.LogisticsVehicle or UnitKind.CommunicationsVehicle);

	private bool ValidateSavedCommandRootAssociations(List<SavedUnitState> savedUnits, int version,
		out string reason)
	{
		if (version < SavedGameState.CommandRootAssociationVersion)
		{
			reason = string.Empty;
			return true;
		}
		if (savedUnits == null || savedUnits.Any(unit => unit == null)
			|| savedUnits.GroupBy(unit => unit.Id).Any(group => group.Count() != 1))
		{
			reason = "存档包含重复或空的指挥关联单位记录。";
			return false;
		}

		Dictionary<int, SavedUnitState> byId = savedUnits.ToDictionary(unit => unit.Id);
		foreach (SavedUnitState member in savedUnits)
		{
			if (!member.CommandRootUnitId.HasValue)
				continue;
			int rootId = member.CommandRootUnitId.Value;
			if (member.Id <= 0 || rootId <= 0 || rootId == member.Id
				|| !byId.TryGetValue(rootId, out SavedUnitState? savedRoot)
				|| savedRoot.CommandRootUnitId.HasValue
				|| member.Faction != savedRoot.Faction
				|| !Catalog.TryGetUnit(member.DefinitionId, out UnitDefinition memberDefinition)
				|| !Catalog.TryGetUnit(savedRoot.DefinitionId, out UnitDefinition rootDefinition)
				|| !IsCommandRootDefinition(rootDefinition)
				|| !CanAssociateCommandRootDefinitions(memberDefinition, member.Faction, rootDefinition, out _))
			{
				reason = "存档中的指挥根关系引用了不存在、同阵营不符、角色不兼容或形成多层关联的单位。";
				return false;
			}
		}
		reason = string.Empty;
		return true;
	}

	/// <summary>
	/// v108 and older template BatteryId values are explicit user-deployed group identity,
	/// unlike ungrouped proximity. Recover their exact included command vehicle only; never
	/// infer links for standalone units from distance, name, or faction.
	/// </summary>
	private void MigrateExplicitTemplateCommandRoots()
	{
		Dictionary<int, int> rootByBatteryId = Units
			.Where(unit => unit.AirDefenseBatteryId.HasValue && IsCommandRootDefinition(unit.Definition))
			.GroupBy(unit => unit.AirDefenseBatteryId!.Value)
			.ToDictionary(group => group.Key, group => group.OrderBy(unit => unit.Id).First().Id);
		foreach (Unit member in Units)
		{
			if (member.CommandRootUnitId.HasValue || !member.AirDefenseBatteryId.HasValue
				|| !rootByBatteryId.TryGetValue(member.AirDefenseBatteryId.Value, out int rootId)
				|| member.Id == rootId)
				continue;
			member.CommandRootUnitId = rootId;
		}
	}

	private bool IsValidCommandRootStorageAssociation(Unit? storage, int? commandRootId)
	{
		if (!commandRootId.HasValue)
			return true;
		return storage != null && IsRegisteredUnit(storage) && storage.IsAlive
			&& storage.LogisticsStorageCapacityKg > 0.0
			&& storage.CommandRootUnitId == commandRootId.Value
			&& GetCommandRoot(storage)?.Id == commandRootId.Value;
	}

	private bool IsValidSavedCommandRootStorageScope(int? commandRootId, SavedUnitState? endpoint,
		bool endpointRequired, Faction faction, IReadOnlyDictionary<int, SavedUnitState> unitsById)
	{
		if (!commandRootId.HasValue)
			return !endpointRequired || endpoint == null || !endpoint.CommandRootUnitId.HasValue;
		if (commandRootId.Value <= 0 || !unitsById.TryGetValue(commandRootId.Value, out SavedUnitState? root)
			|| !Catalog.TryGetUnit(root.DefinitionId, out UnitDefinition rootDefinition)
			|| !IsCommandRootDefinition(rootDefinition) || root.Faction != faction)
			return false;
		return !endpointRequired || (root.HitPoints > 0.0 && endpoint != null
			&& endpoint.HitPoints > 0.0 && endpoint.CommandRootUnitId == root.Id);
	}

	private void RefreshLogisticsTransferCommandRootScopes(Unit member, Unit? root)
	{
		foreach (Unit carrier in Units)
		{
			if (carrier.LogisticsTransferTask is not LogisticsTransferTask task)
				continue;
			if (task.SourceKind == LogisticsTransferSourceKind.StorageInventory
				&& task.SourceUnitId == member.Id)
				task.SourceCommandRootUnitId = root?.Id;
			if (task.DestinationUnitId == member.Id)
				task.DestinationCommandRootUnitId = root?.Id;
		}
	}

	private void MigrateExplicitCommandRootTransferScopes(int saveVersion)
	{
		if (saveVersion >= SavedGameState.CommandRootStorageTransferVersion)
			return;

		foreach (Unit carrier in Units)
		{
			if (carrier.LogisticsTransferTask is not LogisticsTransferTask task)
				continue;
			if (task.SourceKind == LogisticsTransferSourceKind.StorageInventory
				&& GetUnit(task.SourceUnitId) is Unit source
				&& GetCommandRoot(source) is Unit sourceRoot)
				task.SourceCommandRootUnitId = sourceRoot.Id;
			if (GetUnit(task.DestinationUnitId) is Unit destination
				&& GetCommandRoot(destination) is Unit destinationRoot)
				task.DestinationCommandRootUnitId = destinationRoot.Id;
		}
	}

	private void ClearCommandRootAssociationsForRemovedUnit(Unit removed)
	{
		foreach (Unit carrier in Units)
		{
			if (carrier.LogisticsTransferTask is not LogisticsTransferTask task)
				continue;
			bool sourceRootLost = task.SourceCommandRootUnitId == removed.Id;
			bool destinationRootLost = task.DestinationCommandRootUnitId == removed.Id;
			if ((sourceRootLost || destinationRootLost) && task.IsActive)
			{
				if (task.CargoLoaded && destinationRootLost)
					BlockLogisticsTransfer(carrier, task, $"指挥根 {removed.Label} 已从场景移除；货物仍在运输车上，请重新选择接收点后改派。");
				else if (!task.CargoLoaded)
					EndLogisticsTransferForLostEndpoint(carrier, task, $"指挥根 {removed.Label} 已从场景移除；来源库存未扣减且运输预留已释放。");
			}
			if (sourceRootLost)
				task.SourceCommandRootUnitId = null;
			if (destinationRootLost)
				task.DestinationCommandRootUnitId = null;
		}
		foreach (Unit member in Units)
		{
			if (member.CommandRootUnitId == removed.Id)
				member.CommandRootUnitId = null;
		}
		removed.CommandRootUnitId = null;
	}
}
