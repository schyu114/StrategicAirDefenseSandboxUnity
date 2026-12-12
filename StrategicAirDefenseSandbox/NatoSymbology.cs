using System.Runtime.CompilerServices;

namespace StrategicAirDefenseSandbox;

/// <summary>
/// 本游戏实际使用的 APP-6D / MIL-STD-2525D 符号子集。
///
/// SIDC 使用 20 位数字格式：版本、上下文/标准身份、符号集、状态、HQ/特遣、
/// 放大器、实体/类型/子类型及两个扇区修饰符。这里刻意只映射游戏中可明确
/// 表达的类别；不会为型号名称臆造标准中没有的专用图标。
/// </summary>
public static class NatoSymbology
{
    public const string StandardName = "APP-6D / MIL-STD-2525D 20 位 SIDC 子集";

    private static readonly HashSet<string> AttackAircraft = new(StringComparer.OrdinalIgnoreCase)
    {
        "su25", "ac130u", "a10c"
    };

    private static readonly HashSet<string> FighterBomberAircraft = new(StringComparer.OrdinalIgnoreCase)
    {
        "su7bkl", "su30sm", "su34", "f4e"
    };

    private static readonly HashSet<string> BomberAircraft = new(StringComparer.OrdinalIgnoreCase)
    {
        "b52h", "b1b", "b2a", "tu95ms", "tu160m", "h6k", "tu22m3"
    };

    private static readonly HashSet<string> AirborneEarlyWarningAircraft = new(StringComparer.OrdinalIgnoreCase)
    {
        "e2d", "e3_sentry", "e7_wedgetail", "a50u", "kj500"
    };

    private static readonly HashSet<string> AirborneElectronicWarfareAircraft = new(StringComparer.OrdinalIgnoreCase)
    {
        "ea18g", "ea6b", "ea37b"
    };

    private static readonly ConditionalWeakTable<UnitDefinition, DefinitionSymbolPair> DefinitionSymbols = new();

    public static NatoSymbolInfo ForUnit(Unit unit) => ForDefinition(unit.Definition, unit.Faction);

    public static NatoSymbolInfo ForDefinition(UnitDefinition definition, Faction faction = Faction.Defender)
    {
        return DefinitionSymbols.GetValue(definition, static cachedDefinition => new DefinitionSymbolPair(cachedDefinition))
            .ForFaction(faction);
    }

    private static NatoSymbolInfo CreateDefinitionSymbol(UnitDefinition definition, Faction faction)
    {
        return definition.Kind switch
        {
            UnitKind.Headquarters => Create(
                faction, 10, "110000", "指挥与控制（HQ 标志）", NatoFrameKind.LandUnit,
                NatoGraphicKind.CommandAndControl, headquarters: true),
            UnitKind.CommandVehicle => Create(
                faction, 10, "110000", "指挥与控制车辆", NatoFrameKind.LandUnit,
                NatoGraphicKind.CommandAndControl),
            UnitKind.CommunicationsVehicle => Create(
                faction, 10, "110000", "通信 / 数据链中继车辆", NatoFrameKind.LandUnit,
                NatoGraphicKind.CommandAndControl),
            UnitKind.LogisticsVehicle => Create(
                faction, 10, "120000", "后勤 / 运输保障车辆", NatoFrameKind.LandEquipment,
                NatoGraphicKind.Logistics),
            UnitKind.Airport => Create(
                faction, 20, "120100", "航空设施 / 机场", NatoFrameKind.LandEquipment,
                NatoGraphicKind.Airport),
            UnitKind.LongRangeSam => Create(
                faction, 15, "111107", "防空导弹发射装置，重型", NatoFrameKind.LandEquipment,
                NatoGraphicKind.AirDefenseMissileLauncher),
            UnitKind.MediumRangeSam => Create(
                faction, 15, "111104", "防空导弹发射装置，中型", NatoFrameKind.LandEquipment,
                NatoGraphicKind.AirDefenseMissileLauncher),
            UnitKind.ShortRangeSam => Create(
                faction, 15, "111101", "防空导弹发射装置，轻型", NatoFrameKind.LandEquipment,
                NatoGraphicKind.AirDefenseMissileLauncher),
            UnitKind.Spaag => Create(
                faction, 15, "110502", "防空炮，中型", NatoFrameKind.LandEquipment,
                NatoGraphicKind.AirDefenseGun),
            UnitKind.Radar => Create(
                faction, 15, "220300", "传感器 / 雷达", NatoFrameKind.LandEquipment,
                NatoGraphicKind.Radar),
            UnitKind.ElectronicWarfare => Create(
                faction, 10, "150504", "情报 / 电子战 / 干扰", NatoFrameKind.LandUnit,
                NatoGraphicKind.ElectronicWarfare),
            UnitKind.MrbmLauncher => Create(
                faction, 15, "111302", "地对地导弹发射装置，中型", NatoFrameKind.LandEquipment,
                NatoGraphicKind.SurfaceToSurfaceMissileLauncher),
            UnitKind.Helicopter => Create(
                faction, 1, "110200", "军用旋翼机", NatoFrameKind.Air,
                NatoGraphicKind.RotaryWing),
            UnitKind.Aircraft => CreateAircraftSymbol(definition, faction),
            // 30/35 分别是 APP-6D 的海面/水下符号集；这里保留平台级通用实体，
            // 型号、舷号和武器由游戏的公开资料目录显示，避免为保密/未公开子型臆造 SIDC。
            UnitKind.Destroyer => Create(
                faction, 30, "110000", "海面作战舰艇 / 驱逐舰", NatoFrameKind.SeaSurface,
                NatoGraphicKind.Destroyer),
            UnitKind.Cruiser => Create(
                faction, 30, "110000", "海面作战舰艇 / 巡洋舰", NatoFrameKind.SeaSurface,
                NatoGraphicKind.Cruiser),
            UnitKind.AircraftCarrier => Create(
                faction, 30, "110000", "海面作战舰艇 / 航空母舰", NatoFrameKind.SeaSurface,
                NatoGraphicKind.AircraftCarrier),
            UnitKind.Submarine => Create(
                faction, 35, "110000", "水下作战舰艇 / 潜艇", NatoFrameKind.Subsurface,
                NatoGraphicKind.Submarine),
            _ => Create(faction, 0, "000000", "未指定", NatoFrameKind.None, NatoGraphicKind.Unknown)
        };
    }

    public static NatoSymbolInfo? ForProjectile(Projectile projectile)
    {
        if (projectile.Weapon.Role == WeaponRole.Gun)
        {
            return null;
        }

        if (projectile.Weapon.Role == WeaponRole.Ballistic)
        {
            return Create(
                projectile.Faction, 2, "110000", "空中导弹 / 弹道", NatoFrameKind.None,
                NatoGraphicKind.BallisticMissile, modifierOne: 6, modifierTwo: BallisticRangeModifier(projectile.Weapon.RangeKm));
        }

        var (modifierOne, modifierTwo, label) = projectile.Weapon.Role switch
        {
            WeaponRole.SurfaceToAir => (2, 1, "空中导弹 / 地面发射 / 对空"),
            WeaponRole.AirToAir => (1, 1, "空中导弹 / 空中发射 / 对空"),
            WeaponRole.AirToGround => (1, 2, "空中导弹 / 空中发射 / 对地"),
            WeaponRole.AntiRadiation => (1, 2, "空中导弹 / 空中发射 / 反辐射"),
            WeaponRole.AntiShip => (3, 2, "反舰导弹 / 海面目标"),
            WeaponRole.Torpedo => (3, 3, "鱼雷 / 反潜武器"),
            _ => (0, 0, "空中导弹")
        };
        return Create(projectile.Faction, 2, "110000", label, NatoFrameKind.None, NatoGraphicKind.AirMissile, modifierOne, modifierTwo);
    }

    public static bool IsValidSidc(string sidc)
    {
        return sidc.Length == 20 && sidc.All(character => character >= '0' && character <= '9');
    }

    /// <summary>
    /// 供目录/展示层自检使用。可部署单位不能退化为“未知”框架或通用问号图形；
    /// 这样新增单位类别时，测试会先失败，而不是在战场上静默显示错误军标。
    /// </summary>
    public static bool HasCompleteUnitMapping(UnitDefinition definition)
    {
        var symbol = ForDefinition(definition);
        return IsValidSidc(symbol.Sidc)
            && symbol.Frame != NatoFrameKind.None
            && symbol.Graphic != NatoGraphicKind.Unknown;
    }

    public static string AffiliationText(Faction faction) => faction == Faction.Defender ? "友军（蓝）" : "敌军（红）";

    private static NatoSymbolInfo CreateAircraftSymbol(UnitDefinition definition, Faction faction)
    {
        if (AirborneEarlyWarningAircraft.Contains(definition.Id))
        {
            return Create(faction, 1, "110106", "军用固定翼 / 空中预警与控制", NatoFrameKind.Air, NatoGraphicKind.FixedWingAew);
        }

        if (AirborneElectronicWarfareAircraft.Contains(definition.Id))
        {
            return Create(faction, 1, "110105", "军用固定翼 / 电子战与干扰", NatoFrameKind.Air, NatoGraphicKind.FixedWingElectronicWarfare);
        }

        if (BomberAircraft.Contains(definition.Id))
        {
            return Create(faction, 1, "110103", "军用固定翼 / 轰炸机", NatoFrameKind.Air, NatoGraphicKind.FixedWingBomber);
        }

        if (AttackAircraft.Contains(definition.Id))
        {
            return Create(faction, 1, "110102", "军用固定翼 / 攻击-突击", NatoFrameKind.Air, NatoGraphicKind.FixedWingAttack);
        }

        if (FighterBomberAircraft.Contains(definition.Id))
        {
            return Create(faction, 1, "110105", "军用固定翼 / 战斗轰炸", NatoFrameKind.Air, NatoGraphicKind.FixedWingFighterBomber);
        }

        return Create(faction, 1, "110104", "军用固定翼 / 战斗机", NatoFrameKind.Air, NatoGraphicKind.FixedWingFighter);
    }

    private static int BallisticRangeModifier(double rangeKm)
    {
        return rangeKm switch
        {
            <= 1000 => 12,
            <= 3500 => 14,
            <= 5500 => 15,
            _ => 16
        };
    }

    private static NatoSymbolInfo Create(
        Faction faction,
        int symbolSet,
        string entity,
        string entityLabel,
        NatoFrameKind frame,
        NatoGraphicKind graphic,
        int modifierOne = 0,
        int modifierTwo = 0,
        bool headquarters = false)
    {
        var affiliation = faction == Faction.Defender ? 3 : 6;
        var sidc = BuildSidc(affiliation, symbolSet, entity, modifierOne, modifierTwo, headquarters);
        return new NatoSymbolInfo(sidc, entityLabel, frame, graphic, faction == Faction.Defender ? "友军" : "敌军", headquarters);
    }

    private static string BuildSidc(int affiliation, int symbolSet, string entity, int modifierOne, int modifierTwo, bool headquarters)
    {
        if (symbolSet < 0 || symbolSet > 99 || affiliation < 0 || affiliation > 9
            || modifierOne < 0 || modifierOne > 99 || modifierTwo < 0 || modifierTwo > 99)
        {
            throw new ArgumentOutOfRangeException("SIDC 字段超出可表示范围。");
        }
        if (entity.Length != 6 || !entity.All(character => character >= '0' && character <= '9'))
        {
            throw new ArgumentException("SIDC 实体字段必须是 6 位数字。", nameof(entity));
        }

        // 10 = MIL-STD-2525D / APP-6D 版本；0 = 现实上下文；0 = 现存状态；00 = 无放大器。
        var sidc = $"100{affiliation}{symbolSet:00}0{(headquarters ? 1 : 0)}00{entity}{modifierOne:00}{modifierTwo:00}";
        if (!IsValidSidc(sidc))
        {
            throw new InvalidOperationException($"生成了无效 SIDC：{sidc}");
        }
        return sidc;
    }

    private sealed class DefinitionSymbolPair
    {
        private readonly NatoSymbolInfo _defender;
        private readonly NatoSymbolInfo _attacker;

        public DefinitionSymbolPair(UnitDefinition definition)
        {
            _defender = CreateDefinitionSymbol(definition, Faction.Defender);
            _attacker = CreateDefinitionSymbol(definition, Faction.Attacker);
        }

        public NatoSymbolInfo ForFaction(Faction faction) => faction == Faction.Defender ? _defender : _attacker;
    }
}

public enum NatoFrameKind
{
    None,
    LandUnit,
    LandEquipment,
    Air,
    SeaSurface,
    Subsurface
}

public enum NatoGraphicKind
{
    Unknown,
    CommandAndControl,
    AirDefenseMissileLauncher,
    AirDefenseGun,
    Radar,
    ElectronicWarfare,
    Logistics,
    SurfaceToSurfaceMissileLauncher,
    Airport,
    FixedWingAttack,
    FixedWingFighter,
    FixedWingFighterBomber,
    FixedWingBomber,
    FixedWingAew,
    FixedWingElectronicWarfare,
    RotaryWing,
    Destroyer,
    Cruiser,
    AircraftCarrier,
    Submarine,
    AirMissile,
    BallisticMissile
}

public sealed record NatoSymbolInfo(
    string Sidc,
    string EntityLabel,
    NatoFrameKind Frame,
    NatoGraphicKind Graphic,
    string Affiliation,
    bool IsHeadquarters = false);
