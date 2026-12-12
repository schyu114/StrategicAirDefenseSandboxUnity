using System;
using System.Collections.Generic;
using System.Linq;

namespace StrategicAirDefenseSandbox;

public enum UnitPowerAvailability
{
	NoExternalPowerRequired,
	Powered,
	Unpowered
}

/// <summary>Derived operational view of one unit's explicit, direct power connection.</summary>
public sealed record UnitPowerStatus(
	UnitPowerAvailability Availability,
	int? SourceUnitId,
	double RequestedKw,
	double SuppliedKw,
	double SourceAvailableKw,
	double ConnectionDistanceKm,
	string StatusReason,
	bool IsBackupPower = false)
{
	public bool IsOperational => Availability is UnitPowerAvailability.NoExternalPowerRequired or UnitPowerAvailability.Powered;
}

internal static class PowerProfileValidation
{
	private const PowerConsumerSystem AllSystems = PowerConsumerSystem.ActiveRadar
		| PowerConsumerSystem.FireControl | PowerConsumerSystem.WeaponLaunch
		| PowerConsumerSystem.Reload | PowerConsumerSystem.Communications;

	public static void Validate(IEnumerable<UnitDefinition> definitions)
	{
		foreach (UnitDefinition definition in definitions)
		{
			bool hasPowerProfile = definition.PowerGenerationKw != 0.0
				|| definition.PowerSupplyMode != UnitPowerSupplyMode.NotModeled
				|| definition.PowerDemandKw != 0.0
				|| definition.PowerConnectionRangeKm != 0.0
				|| definition.PowerConsumerSystems != PowerConsumerSystem.None
				|| definition.PowerFuelConsumptionKgPerHourAtRatedOutput != 0.0
				|| definition.PowerFuelCapacityKg != 0.0
				|| definition.PowerInitialFuelKg != 0.0
				|| definition.PowerBackupCapacityKwh != 0.0
				|| definition.PowerInitialBackupKwh != 0.0
				|| definition.PowerBackupRechargeKw != 0.0
				|| definition.PowerFuelMaterialId != null
				|| definition.PowerSourceCanOperateWhileMoving
				|| definition.PowerConsumerCanOperateWhileMoving
				|| definition.PowerProfileDataStatus != null
				|| definition.PowerProfileSourceUrl != null;
			if (!hasPowerProfile)
				continue;

			if (!Enum.IsDefined(typeof(UnitPowerSupplyMode), definition.PowerSupplyMode)
				|| !double.IsFinite(definition.PowerGenerationKw) || definition.PowerGenerationKw < 0.0
				|| !double.IsFinite(definition.PowerDemandKw) || definition.PowerDemandKw < 0.0
				|| !double.IsFinite(definition.PowerConnectionRangeKm) || definition.PowerConnectionRangeKm < 0.0
				|| !double.IsFinite(definition.PowerFuelConsumptionKgPerHourAtRatedOutput) || definition.PowerFuelConsumptionKgPerHourAtRatedOutput < 0.0
				|| !double.IsFinite(definition.PowerFuelCapacityKg) || definition.PowerFuelCapacityKg < 0.0
				|| !double.IsFinite(definition.PowerInitialFuelKg) || definition.PowerInitialFuelKg < 0.0
				|| definition.PowerInitialFuelKg > definition.PowerFuelCapacityKg + 1e-9
				|| !double.IsFinite(definition.PowerBackupCapacityKwh) || definition.PowerBackupCapacityKwh < 0.0
				|| !double.IsFinite(definition.PowerInitialBackupKwh) || definition.PowerInitialBackupKwh < 0.0
				|| definition.PowerInitialBackupKwh > definition.PowerBackupCapacityKwh + 1e-9
				|| !double.IsFinite(definition.PowerBackupRechargeKw) || definition.PowerBackupRechargeKw < 0.0
				|| definition.PowerLoadPriority < 0
				|| (((int)definition.PowerConsumerSystems) & ~(int)AllSystems) != 0)
				throw new ArgumentException($"单位 {definition.Id} 的供电参数包含无效值。", nameof(definitions));

			bool isSource = definition.PowerGenerationKw > 0.0;
			bool isConsumer = definition.PowerDemandKw > 0.0;
			bool hasFuelProfile = definition.PowerFuelConsumptionKgPerHourAtRatedOutput != 0.0
				|| definition.PowerFuelCapacityKg != 0.0 || definition.PowerInitialFuelKg != 0.0
				|| definition.PowerFuelMaterialId != null;
			switch (definition.PowerSupplyMode)
			{
				case UnitPowerSupplyMode.SelfPowered:
					if (isSource || isConsumer || definition.PowerConnectionRangeKm != 0.0
						|| definition.PowerConsumerSystems != PowerConsumerSystem.None || hasFuelProfile
						|| definition.PowerBackupCapacityKwh != 0.0
						|| definition.PowerBackupRechargeKw != 0.0
						|| string.IsNullOrWhiteSpace(definition.PowerProfileDataStatus))
						throw new ArgumentException($"自供电单位 {definition.Id} 不得声明外接负载/电源，且必须说明数据状态。", nameof(definitions));
					break;
				case UnitPowerSupplyMode.ExternalPowerRequired:
					if (!isConsumer || isSource || definition.PowerConnectionRangeKm <= 0.0
						|| definition.PowerConsumerSystems == PowerConsumerSystem.None
						|| !double.IsFinite(definition.PowerConnectionRangeKm)
						|| string.IsNullOrWhiteSpace(definition.PowerProfileDataStatus))
						throw new ArgumentException($"外接用电单位 {definition.Id} 的负载、系统、距离或数据状态不完整。", nameof(definitions));
					break;
				case UnitPowerSupplyMode.ExternalPowerSource:
					if (!isSource || isConsumer || definition.PowerConnectionRangeKm <= 0.0
						|| definition.PowerConsumerSystems != PowerConsumerSystem.None
						|| !double.IsFinite(definition.PowerConnectionRangeKm)
						|| string.IsNullOrWhiteSpace(definition.PowerProfileDataStatus))
						throw new ArgumentException($"外接电源单位 {definition.Id} 的输出、距离或数据状态不完整。", nameof(definitions));
					break;
				default:
					throw new ArgumentException($"单位 {definition.Id} 声明了供电资料，但未选择供电模式。", nameof(definitions));
			}
			if (definition.PowerFuelConsumptionKgPerHourAtRatedOutput > 0.0
				&& (!isSource || definition.PowerFuelCapacityKg <= 0.0
					|| string.IsNullOrWhiteSpace(definition.PowerFuelMaterialId)
					|| definition.PowerInitialFuelKg > definition.PowerFuelCapacityKg))
				throw new ArgumentException($"单位 {definition.Id} 的燃油供电参数不完整。", nameof(definitions));
			if (!isSource && hasFuelProfile)
				throw new ArgumentException($"非电源单位 {definition.Id} 不得声明发电机燃料参数。", nameof(definitions));
			if (definition.PowerBackupCapacityKwh > 0.0
				&& (!isConsumer || definition.PowerSupplyMode != UnitPowerSupplyMode.ExternalPowerRequired))
				throw new ArgumentException($"单位 {definition.Id} 的备用电能只能归属外接用电单位。", nameof(definitions));
			if (definition.PowerBackupRechargeKw > 0.0
				&& (!isConsumer || definition.PowerBackupCapacityKwh <= 0.0))
				throw new ArgumentException($"单位 {definition.Id} 的备用电能充电功率没有有效储能负载。", nameof(definitions));
			if (definition.PowerInitialBackupKwh > 0.0
				&& definition.PowerBackupCapacityKwh <= 0.0)
				throw new ArgumentException($"单位 {definition.Id} 的备用初始电量超过容量。", nameof(definitions));
			if (definition.PowerSupplyMode == UnitPowerSupplyMode.NotModeled
				&& (isSource || isConsumer || definition.PowerConnectionRangeKm != 0.0
				|| definition.PowerConsumerSystems != PowerConsumerSystem.None || hasFuelProfile
				|| definition.PowerBackupCapacityKwh != 0.0
				|| definition.PowerBackupRechargeKw != 0.0
					|| definition.PowerProfileDataStatus != null || definition.PowerProfileSourceUrl != null))
				throw new ArgumentException($"单位 {definition.Id} 的供电模式未建模，但同时包含供电参数。", nameof(definitions));
			if (!isSource && (definition.PowerFuelConsumptionKgPerHourAtRatedOutput != 0.0
				|| definition.PowerFuelCapacityKg != 0.0 || definition.PowerInitialFuelKg != 0.0
				|| definition.PowerFuelMaterialId != null || definition.PowerSourceCanOperateWhileMoving))
				throw new ArgumentException($"非电源单位 {definition.Id} 不得声明发电机参数。", nameof(definitions));
		}
	}
}

public sealed partial class SimulationWorld
{
	private const double PowerFuelMassKgPerStockUnit = LogisticsMaterialCatalog.AviationFuelMassKgPerUnit;
	private const double PowerFuelRemainderToleranceKg = 1e-9;
	private readonly Dictionary<int, UnitPowerStatus> _unitPowerStatuses = new();
	private readonly List<Unit> _powerConsumersScratch = new();
	private readonly Dictionary<int, double> _powerLoadBySourceScratch = new();
	private readonly List<int> _powerSourceIdsScratch = new();

	public UnitPowerStatus GetPowerStatus(Unit consumer)
	{
		if (consumer == null)
			return new UnitPowerStatus(UnitPowerAvailability.Unpowered, null, 0.0, 0.0, 0.0, double.NaN, "未选择有效单位。");
		if (!IsRegisteredUnit(consumer))
			return new UnitPowerStatus(UnitPowerAvailability.Unpowered, consumer.PowerSourceUnitId,
				consumer.Definition.PowerDemandKw, 0.0, 0.0, double.NaN, "用电单位不在当前战场。");
		if (!consumer.IsAlive && consumer.Definition.PowerDemandKw > 0.0)
			return Unpowered(consumer, "用电单位已失效。", 0.0, double.NaN);
		if (consumer.Definition.PowerDemandKw <= 0.0)
			return new UnitPowerStatus(UnitPowerAvailability.NoExternalPowerRequired, null, 0.0, 0.0, 0.0, double.NaN, "无需外部供电。");
		if (!_unitPowerStatuses.TryGetValue(consumer.Id, out UnitPowerStatus? status))
		{
			RebuildPowerStatusSnapshot();
			if (!_unitPowerStatuses.TryGetValue(consumer.Id, out status))
				return new UnitPowerStatus(UnitPowerAvailability.Unpowered, consumer.PowerSourceUnitId,
					consumer.Definition.PowerDemandKw, 0.0, 0.0, double.NaN, "尚无有效供电状态。");
		}
		if (status.Availability == UnitPowerAvailability.Powered
			&& (status.IsBackupPower
				? consumer.PowerBackupEnergyKwh <= 0.0
				: (!consumer.PowerSourceUnitId.HasValue || status.SourceUnitId != consumer.PowerSourceUnitId
				|| GetUnit(consumer.PowerSourceUnitId.Value) is not Unit source
				|| !source.IsAlive || source.Faction != consumer.Faction
				|| !HasAvailablePowerFuel(source) || IsPowerUnitMoving(source) || IsPowerUnitMoving(consumer)
				|| Math.Abs(ResolvePowerSourceRatedOutputKw(source) - status.SourceAvailableKw) > 1e-9
				|| MeasureSurfaceDistanceKm(source.X, source.Y, consumer.X, consumer.Y)
					> Math.Min(source.Definition.PowerConnectionRangeKm, consumer.Definition.PowerConnectionRangeKm) + 1e-9)))
		{
			RebuildPowerStatusSnapshot();
			if (_unitPowerStatuses.TryGetValue(consumer.Id, out UnitPowerStatus? refreshedStatus))
				status = refreshedStatus;
		}
		return status;
	}

	public bool TryConnectPowerSource(Unit source, Unit consumer, out string reason)
	{
		if (!TryValidatePowerLink(source, consumer, out double rangeKm, out double distanceKm, out reason))
			return false;
		if (consumer.PowerSourceUnitId.HasValue)
		{
			if (consumer.PowerSourceUnitId.Value == source.Id)
			{
				RebuildPowerStatusSnapshot();
				reason = string.Empty;
				return true;
			}
			reason = "该用电单位已直接连接另一电源；请先明确断开原连接，再切换电源。";
			return false;
		}

		double availableOutputKw = ResolvePowerSourceRatedOutputKw(source);
		double committedDemandKw = 0.0;
		foreach (Unit linkedConsumer in Units)
		{
			if (linkedConsumer.IsAlive && linkedConsumer.PowerSourceUnitId == source.Id)
				committedDemandKw += linkedConsumer.Definition.PowerDemandKw;
		}
		if (committedDemandKw + consumer.Definition.PowerDemandKw > availableOutputKw + 1e-9)
		{
			reason = $"电源容量不足：现有直连负载 {committedDemandKw:0.###} kW，加上本单位 {consumer.Definition.PowerDemandKw:0.###} kW，超过可用输出 {availableOutputKw:0.###} kW。";
			return false;
		}

		consumer.PowerSourceUnitId = source.Id;
		RebuildPowerStatusSnapshot();
		Log($"供电连接：{source.Label} → {consumer.Label}（{consumer.Definition.PowerDemandKw:0.###} kW，距离 {distanceKm:0.###}/{rangeKm:0.###} km）。");
		reason = string.Empty;
		return true;
	}

	public bool TryDisconnectPowerSource(Unit consumer, out string reason)
	{
		if (!IsRegisteredUnit(consumer))
		{
			reason = "断开供电需要当前战场中的有效用电单位。";
			return false;
		}
		if (!consumer.PowerSourceUnitId.HasValue)
		{
			reason = string.Empty;
			return true;
		}
		int sourceId = consumer.PowerSourceUnitId.Value;
		consumer.PowerSourceUnitId = null;
		RebuildPowerStatusSnapshot();
		Log($"供电断开：{GetUnit(sourceId)?.Label ?? $"电源 #{sourceId}"} × {consumer.Label}。");
		reason = string.Empty;
		return true;
	}

	internal bool HasPowerFor(Unit unit, PowerConsumerSystem system)
	{
		if ((unit.Definition.PowerConsumerSystems & system) == 0)
			return true;
		return GetPowerStatus(unit).IsOperational;
	}

	internal bool IsRadarEmissionOperational(Unit sensor) =>
		sensor.RadarEmissionEnabled && HasPowerFor(sensor, PowerConsumerSystem.ActiveRadar);

	internal void InitializePowerSourceInventory(Unit unit)
	{
		UnitDefinition definition = unit.Definition;
		if (definition.PowerGenerationKw <= 0.0 || definition.PowerInitialFuelKg <= 0.0
			|| string.IsNullOrWhiteSpace(definition.PowerFuelMaterialId))
			return;

		if (!TryGetLogisticsMaterial(definition.PowerFuelMaterialId, out LogisticsMaterialDefinition fuel)
			|| Math.Abs(fuel.MassKgPerUnit - PowerFuelMassKgPerStockUnit) > 1e-9)
			throw new InvalidOperationException($"电源 {definition.Id} 的初始燃料必须使用现有的 0.1 kg 航空燃油库存单位。");
		double rawUnits = definition.PowerInitialFuelKg / fuel.MassKgPerUnit;
		int units = checked((int)Math.Round(rawUnits, MidpointRounding.AwayFromZero));
		if (Math.Abs(units * fuel.MassKgPerUnit - definition.PowerInitialFuelKg) > 1e-7)
			throw new InvalidOperationException($"电源 {definition.Id} 的初始燃油必须与物资库存单位对齐。");
		unit.LogisticsStorageCapacityKg = definition.PowerFuelCapacityKg;
		SetLogisticsStackCount(unit.MutableLogisticsInventory, fuel.Id, units);
	}

	internal void UpdatePowerSystems(double dt)
	{
		RebuildPowerStatusSnapshot();
		if (!double.IsFinite(dt) || dt <= 0.0)
			return;

		foreach (Unit consumer in Units)
		{
			if (!_unitPowerStatuses.TryGetValue(consumer.Id, out UnitPowerStatus? status)
				|| status.Availability != UnitPowerAvailability.Powered || !status.IsBackupPower
				|| consumer.PowerBackupEnergyKwh <= 0.0)
				continue;
			double energyRequiredKwh = status.SuppliedKw * dt / 3600.0;
			double energyUsedKwh = Math.Min(consumer.PowerBackupEnergyKwh, energyRequiredKwh);
			consumer.PowerBackupEnergyKwh = Math.Max(0.0, consumer.PowerBackupEnergyKwh - energyUsedKwh);
		}

		_powerLoadBySourceScratch.Clear();
		foreach (KeyValuePair<int, UnitPowerStatus> pair in _unitPowerStatuses)
		{
			UnitPowerStatus status = pair.Value;
			if (status.Availability != UnitPowerAvailability.Powered || status.IsBackupPower
				|| !status.SourceUnitId.HasValue)
				continue;
			_powerLoadBySourceScratch.TryGetValue(status.SourceUnitId.Value, out double currentLoadKw);
			_powerLoadBySourceScratch[status.SourceUnitId.Value] = currentLoadKw + status.SuppliedKw;
		}

		_powerSourceIdsScratch.Clear();
		foreach (int sourceId in _powerLoadBySourceScratch.Keys)
			_powerSourceIdsScratch.Add(sourceId);
		foreach (int sourceId in _powerSourceIdsScratch)
		{
			double currentLoadKw = _powerLoadBySourceScratch[sourceId];
			Unit? source = GetUnit(sourceId);
			if (source == null || !source.IsAlive)
				continue;
			double remainingKw = Math.Max(0.0, ResolvePowerSourceRatedOutputKw(source) - currentLoadKw);
			if (remainingKw <= 0.0)
				continue;
			foreach (Unit consumer in _powerConsumersScratch)
			{
				if (consumer.PowerSourceUnitId != source.Id)
					continue;
				if (remainingKw <= 0.0 || consumer.PowerBackupEnergyKwh >= consumer.Definition.PowerBackupCapacityKwh)
					continue;
				if (!_unitPowerStatuses.TryGetValue(consumer.Id, out UnitPowerStatus? status)
					|| status.Availability != UnitPowerAvailability.Powered || status.IsBackupPower)
					continue;
				double rechargeKw = Math.Min(remainingKw, consumer.Definition.PowerBackupRechargeKw);
				double energyCapacityKw = (consumer.Definition.PowerBackupCapacityKwh
					- consumer.PowerBackupEnergyKwh) * 3600.0 / dt;
				rechargeKw = Math.Min(rechargeKw, energyCapacityKw);
				if (rechargeKw <= 0.0)
					continue;
				consumer.PowerBackupEnergyKwh = Math.Min(consumer.Definition.PowerBackupCapacityKwh,
					consumer.PowerBackupEnergyKwh + rechargeKw * dt / 3600.0);
				remainingKw -= rechargeKw;
				_powerLoadBySourceScratch[source.Id] += rechargeKw;
			}
		}

		foreach (KeyValuePair<int, double> load in _powerLoadBySourceScratch)
		{
			Unit? source = GetUnit(load.Key);
			if (source == null || !source.IsAlive || source.Definition.PowerFuelConsumptionKgPerHourAtRatedOutput <= 0.0
				|| string.IsNullOrWhiteSpace(source.Definition.PowerFuelMaterialId))
				continue;
			if (!TryGetLogisticsMaterial(source.Definition.PowerFuelMaterialId, out LogisticsMaterialDefinition fuel))
				continue;

			double ratedOutputKw = source.Definition.PowerGenerationKw;
			if (ratedOutputKw <= 0.0 || load.Value <= 0.0)
				continue;
			double totalBurnKg = Math.Max(0.0, source.PowerFuelBurnRemainderKg)
				+ source.Definition.PowerFuelConsumptionKgPerHourAtRatedOutput
					* Math.Clamp(load.Value / ratedOutputKw, 0.0, 1.0) * dt / 3600.0;
			int unitsDue = (int)Math.Floor((totalBurnKg + PowerFuelRemainderToleranceKg) / fuel.MassKgPerUnit);
			int unitsAvailable = GetAvailableLogisticsStock(source, fuel.Id);
			int unitsToConsume = Math.Min(unitsDue, unitsAvailable);
			if (unitsToConsume > 0 && !TryConsumeAvailableLogisticsStock(source, fuel.Id, unitsToConsume))
				unitsToConsume = 0;
			if (unitsToConsume == unitsDue)
				source.PowerFuelBurnRemainderKg = Math.Clamp(totalBurnKg - unitsToConsume * fuel.MassKgPerUnit,
					0.0, Math.Max(0.0, fuel.MassKgPerUnit - 1e-12));
			else
				source.PowerFuelBurnRemainderKg = 0.0;
		}
		RebuildPowerStatusSnapshot();
	}

	private bool TryValidatePowerLink(Unit source, Unit consumer, out double rangeKm, out double distanceKm, out string reason)
	{
		rangeKm = 0.0;
		distanceKm = double.NaN;
		if (!IsRegisteredUnit(source) || !IsRegisteredUnit(consumer) || source.Id == consumer.Id
			|| !source.IsAlive || !consumer.IsAlive || !source.IsGroundUnit || !consumer.IsGroundUnit
			|| source.Definition.PowerGenerationKw <= 0.0 || consumer.Definition.PowerDemandKw <= 0.0
			|| consumer.Definition.PowerConsumerSystems == PowerConsumerSystem.None)
		{
			reason = "供电连接需要存活的地面电源和明确声明外接负载/系统的用电单位。";
			return false;
		}
		if (source.Faction != consumer.Faction)
		{
			reason = "电源与用电单位必须属于同一阵营。";
			return false;
		}
		if ((!source.Definition.PowerSourceCanOperateWhileMoving && IsPowerUnitMoving(source))
			|| (!consumer.Definition.PowerConsumerCanOperateWhileMoving && IsPowerUnitMoving(consumer)))
		{
			reason = "电源或用电单位正在移动；当前供电连接不支持移动中接线。";
			return false;
		}
		rangeKm = Math.Min(source.Definition.PowerConnectionRangeKm, consumer.Definition.PowerConnectionRangeKm);
		if (!double.IsFinite(rangeKm) || rangeKm <= 0.0)
		{
			reason = "电源或用电单位没有有效的直接接入距离。";
			return false;
		}
		distanceKm = MeasureSurfaceDistanceKm(source.X, source.Y, consumer.X, consumer.Y);
		if (!double.IsFinite(distanceKm) || distanceKm > rangeKm + 1e-9)
		{
			reason = $"供电距离超限：当前 {distanceKm:0.###} km，接入上限 {rangeKm:0.###} km。";
			return false;
		}
		reason = string.Empty;
		return true;
	}

	private bool IsPowerUnitMoving(Unit unit) =>
		unit.ManualMoveDestinationX.HasValue || unit.ManualMoveDestinationY.HasValue
		|| IsUnitInActiveGroundConvoy(unit.Id);

	private void RebuildPowerStatusSnapshot()
	{
		_unitPowerStatuses.Clear();
		_powerConsumersScratch.Clear();
		foreach (Unit unit in Units)
		{
			if (unit.Definition.PowerDemandKw <= 0.0)
			{
				_unitPowerStatuses[unit.Id] = new UnitPowerStatus(UnitPowerAvailability.NoExternalPowerRequired,
					null, 0.0, 0.0, 0.0, double.NaN, "无需外部供电。");
				continue;
			}

			if (!unit.IsAlive)
			{
				_unitPowerStatuses[unit.Id] = Unpowered(unit, "用电单位已失效。", 0.0, double.NaN);
				continue;
			}
			if (!unit.PowerSourceUnitId.HasValue)
			{
				_unitPowerStatuses[unit.Id] = BackupOrUnpowered(unit, "未连接直接电源。", 0.0, double.NaN);
				continue;
			}

			Unit? source = GetUnit(unit.PowerSourceUnitId.Value);
			if (source == null)
			{
				_unitPowerStatuses[unit.Id] = BackupOrUnpowered(unit, "直接连接的电源不在当前战场。", 0.0, double.NaN);
				continue;
			}
			if (source.Id == unit.Id || !source.IsAlive || source.Faction != unit.Faction
				|| !source.IsGroundUnit || source.Definition.PowerGenerationKw <= 0.0)
			{
				_unitPowerStatuses[unit.Id] = BackupOrUnpowered(unit,
					source.IsAlive ? "直接电源类型或阵营已不兼容。" : "直接连接的电源已损毁。",
					0.0, MeasureSurfaceDistanceKm(source.X, source.Y, unit.X, unit.Y));
				continue;
			}
			if ((!source.Definition.PowerSourceCanOperateWhileMoving && IsPowerUnitMoving(source))
				|| (!unit.Definition.PowerConsumerCanOperateWhileMoving && IsPowerUnitMoving(unit)))
			{
				_unitPowerStatuses[unit.Id] = BackupOrUnpowered(unit, "电源或用电单位正在移动，供电暂停。",
					ResolvePowerSourceRatedOutputKw(source), MeasureSurfaceDistanceKm(source.X, source.Y, unit.X, unit.Y));
				continue;
			}

			double rangeKm = Math.Min(source.Definition.PowerConnectionRangeKm, unit.Definition.PowerConnectionRangeKm);
			double distanceKm = MeasureSurfaceDistanceKm(source.X, source.Y, unit.X, unit.Y);
			if (!double.IsFinite(rangeKm) || rangeKm <= 0.0 || !double.IsFinite(distanceKm) || distanceKm > rangeKm + 1e-9)
			{
				_unitPowerStatuses[unit.Id] = BackupOrUnpowered(unit,
					$"直接供电线超出范围（{distanceKm:0.###}/{rangeKm:0.###} km）。",
					ResolvePowerSourceRatedOutputKw(source), distanceKm);
				continue;
			}
			if (source.Definition.PowerFuelConsumptionKgPerHourAtRatedOutput > 0.0
				&& !HasAvailablePowerFuel(source))
			{
				_unitPowerStatuses[unit.Id] = BackupOrUnpowered(unit, "电源无可用燃油库存。", 0.0, distanceKm);
				continue;
			}
			_powerConsumersScratch.Add(unit);
		}

		_powerConsumersScratch.Sort(static (left, right) =>
		{
			int bySource = left.PowerSourceUnitId.GetValueOrDefault().CompareTo(right.PowerSourceUnitId.GetValueOrDefault());
			if (bySource != 0)
				return bySource;
			int byPriority = right.Definition.PowerLoadPriority.CompareTo(left.Definition.PowerLoadPriority);
			return byPriority != 0 ? byPriority : left.Id.CompareTo(right.Id);
		});

		int currentSourceId = -1;
		double sourceAvailableKw = 0.0;
		double remainingKw = 0.0;
		foreach (Unit consumer in _powerConsumersScratch)
		{
			int sourceId = consumer.PowerSourceUnitId!.Value;
			if (sourceId != currentSourceId)
			{
				currentSourceId = sourceId;
				Unit? source = GetUnit(sourceId);
				sourceAvailableKw = source == null ? 0.0 : ResolvePowerSourceRatedOutputKw(source);
				if (source != null && source.Definition.PowerFuelConsumptionKgPerHourAtRatedOutput > 0.0
					&& !HasAvailablePowerFuel(source))
					sourceAvailableKw = 0.0;
				remainingKw = sourceAvailableKw;
			}

			double demandKw = consumer.Definition.PowerDemandKw;
			double distanceKm = double.NaN;
			Unit? linkedSource = GetUnit(sourceId);
			if (linkedSource != null)
				distanceKm = MeasureSurfaceDistanceKm(linkedSource.X, linkedSource.Y, consumer.X, consumer.Y);
			if (demandKw > remainingKw + 1e-9)
			{
				_unitPowerStatuses[consumer.Id] = BackupOrUnpowered(consumer,
					$"电源容量分配不足；当前输出剩余 {remainingKw:0.###} kW。", sourceAvailableKw, distanceKm);
				continue;
			}
			remainingKw = Math.Max(0.0, remainingKw - demandKw);
			_unitPowerStatuses[consumer.Id] = new UnitPowerStatus(UnitPowerAvailability.Powered,
				sourceId, demandKw, demandKw, sourceAvailableKw, distanceKm,
				$"由 #{sourceId} 直接供电：{demandKw:0.###} kW。");
		}
	}

	private double ResolvePowerSourceRatedOutputKw(Unit source)
	{
		if (!source.IsAlive || source.Definition.PowerGenerationKw <= 0.0
			|| !double.IsFinite(source.MaxHitPoints) || source.MaxHitPoints <= 0.0)
			return 0.0;
		double condition = Math.Clamp(source.HitPoints / source.MaxHitPoints, 0.0, 1.0);
		return source.Definition.PowerGenerationKw * condition;
	}

	private bool HasAvailablePowerFuel(Unit source)
	{
		return !source.IsAlive || source.Definition.PowerFuelConsumptionKgPerHourAtRatedOutput <= 0.0
			|| (!string.IsNullOrWhiteSpace(source.Definition.PowerFuelMaterialId)
				&& GetAvailableLogisticsStock(source, source.Definition.PowerFuelMaterialId) > 0);
	}

	private static UnitPowerStatus BackupOrUnpowered(Unit consumer, string externalReason,
		double sourceAvailableKw, double distanceKm)
	{
		if (consumer.PowerBackupEnergyKwh > 0.0)
		{
			return new UnitPowerStatus(UnitPowerAvailability.Powered, consumer.PowerSourceUnitId,
				consumer.Definition.PowerDemandKw, consumer.Definition.PowerDemandKw, sourceAvailableKw,
				distanceKm, $"{externalReason}由备用储能供电，剩余 {consumer.PowerBackupEnergyKwh:0.###} kWh。", true);
		}
		return Unpowered(consumer, externalReason, sourceAvailableKw, distanceKm);
	}

	private static UnitPowerStatus Unpowered(Unit consumer, string reason, double sourceAvailableKw, double distanceKm) =>
		new(UnitPowerAvailability.Unpowered, consumer.PowerSourceUnitId, consumer.Definition.PowerDemandKw,
			0.0, sourceAvailableKw, distanceKm, reason);
}
