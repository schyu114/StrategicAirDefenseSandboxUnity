using System.Text.Json.Serialization;

namespace StrategicAirDefenseSandbox;

public enum LogisticsMaterialKind
{
    Ordnance,
    AviationFuel,
    Countermeasure,
    SpareParts,
    Packaging
}

public enum LogisticsTransportDomain
{
    GroundVehicle,
    FixedWing,
    RotaryWing
}

/// <summary>
/// Shared compatibility rules for cargo carriers and recipients. Transporters have generic
/// cargo bays; material restrictions apply at the receiving/storage point, not by cargo type.
/// </summary>
public static class LogisticsMaterialCompatibility
{
    public static bool TryGetTransportDomain(UnitDefinition? definition, out LogisticsTransportDomain domain)
    {
        domain = default;
        if (definition is null || !double.IsFinite(definition.MaximumCargoMassKg)
            || definition.MaximumCargoMassKg <= 0.0)
        {
            return false;
        }

        switch (definition.Kind)
        {
            case UnitKind.LogisticsVehicle:
                domain = LogisticsTransportDomain.GroundVehicle;
                return true;
            case UnitKind.Aircraft:
                domain = LogisticsTransportDomain.FixedWing;
                return true;
            case UnitKind.Helicopter:
                domain = LogisticsTransportDomain.RotaryWing;
                return true;
            default:
                return false;
        }
    }

    public static bool CanTransport(UnitDefinition? transporter, LogisticsMaterialDefinition? material)
    {
        return material is not null
            && !string.IsNullOrWhiteSpace(material.Id)
            && double.IsFinite(material.MassKgPerUnit)
            && material.MassKgPerUnit > 0.0
            && TryGetTransportDomain(transporter, out _);
    }

    public static bool CanReceive(UnitDefinition? recipient, LogisticsMaterialDefinition? material,
        IEnumerable<string>? mountedWeaponIds = null)
    {
        if (recipient is null || material is null || string.IsNullOrWhiteSpace(material.Id))
        {
            return false;
        }

        if (material.CompatibleStorageKinds is not null
            && material.CompatibleStorageKinds.Contains(recipient.Kind))
        {
            return true;
        }

        if (material.Kind != LogisticsMaterialKind.Ordnance || string.IsNullOrWhiteSpace(material.WeaponId))
        {
            return false;
        }

        return recipient.CompatibleWeaponIds is not null
                && recipient.CompatibleWeaponIds.Contains(material.WeaponId, StringComparer.OrdinalIgnoreCase)
            || mountedWeaponIds is not null
                && mountedWeaponIds.Any(weaponId => string.Equals(weaponId, material.WeaponId,
                    StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// One stable, catalog-owned cargo item. Payload and packaging mass are kept separate;
/// MassKgPerUnit is the gross logistics mass used by storage and transport calculations.
/// For ordnance, supported public unit-load profiles may provide a transparent derived
/// packaging proxy; other absent shipping packages remain explicitly unmodeled.
/// </summary>
public sealed record LogisticsMaterialDefinition(
    string Id,
    LogisticsMaterialKind Kind,
    string WeaponId,
    string Name,
    string CountUnitLabel,
    double PayloadMassKgPerUnit,
    double PackagingMassKgPerUnit,
    bool PackagingMassIncludedInLogisticsMass,
    string MassDataStatus,
    string PublicSourceUrl,
    string PackagingMassDataStatus,
    string PackagingSourceUrl,
    IReadOnlyList<UnitKind> CompatibleStorageKinds)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? EmptyPackagingMaterialId { get; init; }

    public double MassKgPerUnit => PayloadMassKgPerUnit + PackagingMassKgPerUnit;

    public string MassBreakdownLabel => PackagingMassIncludedInLogisticsMass
        ? $"毛重 {MassKgPerUnit:0.###} kg/{CountUnitLabel}（内容 {PayloadMassKgPerUnit:0.###} + 包装 {PackagingMassKgPerUnit:0.###} kg）"
        : $"单件 {PayloadMassKgPerUnit:0.###} kg/{CountUnitLabel}（未含运输包装）";

    public string MassProvenanceLabel => $"内容质量：{MassDataStatus}；包装质量：{PackagingMassDataStatus}";

    public string PickerLabel => $"{Name} · {MassBreakdownLabel}";
}

/// <summary>Stable built-in non-weapon supplies; these remain logistics cargo, never aircraft weapons.</summary>
public static class LogisticsMaterialCatalog
{
    public const string AviationFuelDrum200L = "supply:jp8-200l-drum";
    public const string AviationFuelTenthKg = "supply:jp8-0.1kg";
    public const string EmptyAviationFuelDrum200L = "supply:jp8-empty-200l-drum";
    public const string CountermeasureCase20 = "supply:countermeasure-case-20";
    public const string CountermeasureCartridge = "supply:countermeasure-0.25kg";
    public const string EmptyCountermeasureCase20 = "supply:countermeasure-empty-case-20";
    public const string SparePartsCrate25Kg = "supply:spares-crate-25kg";
    public const string SparePartsGram = "supply:spares-1g";
    public const string EmptySparePartsCrate25Kg = "supply:spares-empty-crate-25kg";
    public const int AviationFuelTenthKgUnitsPerDrum = 1_680;
    public const int CountermeasureUnitsPerCase = 20;
    public const int SparePartsGramsPerCrate = 25_000;
    public const int SparePartsGramsPerHitPoint = 100;
    public const double AviationFuelMassKgPerUnit = 0.1;
    public const double AviationFuelNetMassKgPerDrum = 168.0;
    public const double EmptyAviationFuelDrumMassKg = 18.0;
    public const double CountermeasureMassKgPerUnit = 0.25;
    public const double CountermeasureCasePackagingMassKg = 1.0;
    public const double SparePartsMassKgPerUnit = 0.001;
    public const double SparePartsCratePayloadMassKg = 25.0;
    public const double SparePartsCratePackagingMassKg = 5.0;
    public const double SparePartsMassKgPerHitPoint = 0.1;
    public const string CountermeasurePublicSourceUrl = "https://www.saffm.hq.af.mil/Portals/84/documents/FY26/FY26%20Air%20Force%20Ammunition%20Procurement.pdf";
    public const string AmraamPackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Aim9xPackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Aim9xPackagingMassSourceUrl = "https://www.navair.navy.mil/product/AIM-9X-Sidewinder";
    public const string Aim54cPackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Aim7fPackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Aim9lPackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Aim120dPackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Agm65bPackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Agm65hPackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Agm65dPackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Agm65fPackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Agm114l5PackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Agm114k2PackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Agm114n5PackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string F92StingerPackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    public const string Mim104cPackagingPublicSourceUrl = "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf";
    private const double PoundsToKilograms = 0.45359237;

    private sealed record AmmunitionPackagingProfile(double UnitLoadMassPounds, int RoundsPerUnitLoad,
        string PackagingMassDataStatus, string PackagingSourceUrl, string? EmptyPackagingMaterialId,
        string? EmptyPackagingMaterialName);

    public const string AmraamEmptyPackagingMaterialId = "packaging:amraam-cnu415b-load-share";
    public const string Aim120dEmptyPackagingMaterialId = "packaging:aim120d-cnu415b-load-share";
    public const string Aim9xEmptyPackagingMaterialId = "packaging:aim9x-cnu609-load-share";
    public const string Gau8aEmptyPackagingMaterialId = "packaging:gau8a-cnu332-load-share";

    // The public table identifies AIM-120C-5 in a four-round CNU-415B unit load.
    // This is a neighboring-variant proxy for the generic AIM-120C game entry, not a CNU tare weight.
    private static readonly IReadOnlyDictionary<string, AmmunitionPackagingProfile> PublicAmmunitionPackagingProfiles =
        new Dictionary<string, AmmunitionPackagingProfile>(StringComparer.OrdinalIgnoreCase)
        {
            ["amraam"] = new(
                2_118.0,
                4,
                "Derived Proxy：USADAC CAPULDI 2024 给出 AIM-120C-5/CNU-415B 单元载荷质量 2,118 lb、4 枚/单元；按每枚平均单元载荷质量减去目录 AIM-120C 代表载荷质量。结果分摊了单元化包装，不是 CNU 单独皮重；对通用 AIM-120C 条目属于邻近型号估算。",
                AmraamPackagingPublicSourceUrl,
                AmraamEmptyPackagingMaterialId,
                "AIM-120C-5 / CNU-415B 单元化包装分摊余件（估算）"),
            ["aim9x"] = new(
                1_386.0,
                4,
                "Derived Proxy：USADAC CAPULDI 2024列出战术AIM-9X/CNU-609四枚单元载荷1,386 lb；按单元总质量均摊并减去NAVAIR公布、目录采用的84.37 kg导弹载荷质量（186 lb）。结果含单元化包装/载具分摊，不是CNU-609空箱皮重。",
                Aim9xPackagingPublicSourceUrl,
                Aim9xEmptyPackagingMaterialId,
                "AIM-9X / CNU-609 单元化包装分摊余件（估算）"),
            ["aim9l"] = new(
                1_380.0,
                4,
                "Derived Proxy：USADAC CAPULDI 2024 的 PB52/NSN 1410011352771 将 AIM-9L/CNU-310 列为 1,380 lb/unit load、4 packages/unit load，但 RDS/PACK 留空；按每个 CNU-310 一枚导弹的明确假设分摊，并减去目录采用的USAF Sidewinder家族近似发射质量190 lb（非AIM-9L专属值）。结果含整单元包装/载具分摊，不是CNU-310空箱皮重；公开表未证实单包弹数，故不创建空包装回收。",
                Aim9lPackagingPublicSourceUrl,
                null,
                null),
            ["aim120d"] = new(
                2_227.0,
                4,
                "Derived Proxy：USADAC CAPULDI 2024列出 AIM-120C-7/CNU-415B 单元载荷 2,219 lb、4 packages/unit load；NAVAIR分别列 C-7 为356 lb、AIM-120D为358 lb。按每包一枚的估算假设，将四枚D型比C-7多出的8 lb加入整单元，得到2,227 lb并均摊；包装质量是同族/邻近型号分摊代理，不是AIM-120D实测单元总重或CNU皮重。CAPULDI未列D型RDS/PACK，故每包一枚仍是明确假设。",
                Aim120dPackagingPublicSourceUrl,
                Aim120dEmptyPackagingMaterialId,
                "AIM-120D / CNU-415B 单元化包装分摊余件（估算）"),
            ["agm65b"] = new(
                1_120.0,
                1,
                "Derived Proxy：USADAC CAPULDI 2024 的 PA31 / NSN 1410001256760 将 AGM-65B/CNU-445 列为 1,120 lb/unit load、1 package/unit load；PACKAGE WGT 与 RDS/PACK 留空。以 USADAC 单数型号名、一个 CNU-445 包装/单元的记录作为一单元对应一枚弹的明确估算，不能视为公开确认的单包弹数或实测CNU皮重。目录继续使用 USAF 公布的 AGM-65B/H 462 lb 发射质量及精确磅-千克换算；差额是单元化运输包装分摊，不是空箱皮重。未建模空包装回收。",
                Agm65bPackagingPublicSourceUrl,
                null,
                null),
            ["agm65h"] = new(
                1_120.0,
                1,
                "Estimated neighboring-variant proxy：USADAC CAPULDI 2024 的 PA31 / NSN 1410001256760 直接列 AGM-65B/CNU-445、1,120 lb/unit load、1 package/unit load；PACKAGE WGT 与 RDS/PACK 留空。USAF 将 AGM-65H 描述为由 AGM-65B 升级的电视制导型号，并把 B/H 发射质量同列为 462 lb，但未直接给出H型包装记录。因此游戏显式假设H继续采用B的CNU-445单元化包装，并以一单元一枚分摊；该假设不是公开确认的RDS/PACK或CNU皮重。单枚物流毛重估算508.0234544 kg，扣除公开462 lb载荷后的包装/单元化分摊为298.46377946 kg；不回收未知空包装。",
                Agm65hPackagingPublicSourceUrl,
                null,
                null),
            ["agm65d"] = new(
                1_120.0,
                1,
                "Derived Proxy：USADAC CAPULDI 2024 PB68 / NSN 1410011582873 直接列 AGM-65D/CNU-445、1,120 lb/unit load、1 package/unit load；PACKAGE WGT 与 RDS/PACK 留空。USAF公布AGM-65D发射质量485 lb；游戏按每个单位载荷一枚的显式假设形成508.0234544 kg/枚毛重估算，扣除精确换算的219.99229945 kg载荷质量后，包装/单位化合计分摊288.03115495 kg。该推算不等于公开RDS/PACK或实测CNU-445皮重；未知空包装不回收。",
                Agm65dPackagingPublicSourceUrl,
                null,
                null),
            ["agm65f"] = new(
                1_019.0,
                1,
                "Derived Proxy：USADAC CAPULDI 2024 的 PD63 / NSN 1410012538073 将 AGM-65F/CNU-447 列为 UNIT LOAD WGT 1,019 lb、1 PKG/UNIT LOAD；PACK WGT 与 RDS/PACK 留空。型号名称标为 AGM-65F MAVERICK，Yellow Book将该NSN标为一枚All-Up Round，作为每个CNU-447单元一枚弹的显式估算依据，但CAPULDI未公开单包弹数。USAF公布AGM-65F发射质量804 lb；按精确磅-千克换算，单元毛重代理462.21062503 kg、包装/单元化分摊97.52235955 kg。该分摊不是CNU-447实测空箱皮重；不建模空包装回收。DLA MIL-STD-1320-254的2,244 lb针对两只容器及公路装载固定，不与CAPULDI单个单位载荷直接混算。",
                Agm65fPackagingPublicSourceUrl,
                null,
                null),
            ["agm114l5"] = new(
                1_884.0,
                9,
                "Published unit-load data with derived per-round allocation: USADAC CAPULDI 2024 WF97 / NSN 1410015054144 identifies AGM-114L-5 Longbow Hellfire and lists 200 lb package weight, 1 round/package, 1,884 lb unit-load weight, and 9 packages/unit load. Nine rounds per unit load are explicit; gross mass is allocated as 1,884/9 lb per round (not 200 lb × 9, leaving the 84 lb unit-load allowance visible). The 108 lb launch mass is an Army Longbow-family proxy, not stated as L-5-specific. The difference is aggregate package/unitization allocation, not measured empty-package tare; no empty-package recovery is modeled.",
                Agm114l5PackagingPublicSourceUrl,
                null,
                null),
            ["agm114k2"] = new(
                1_783.0,
                9,
                "Published CAPULDI 2024 DODIC PU72 / NSN 1410014124435 identifies AGM-114K2 Hellfire II and reports 188.8 lb package weight, RDS/PACK=1, 1,783 lb unit-load weight, and 9 packages per unit load. Nine rounds per unit load are therefore explicit. Logistics gross mass is allocated as 1,783/9 lb per round, preserving unitization mass; the direct 188.8 lb package figure is not substituted for full unit-load allocation. The residual after subtracting the Army handbook's 100 lb K/K2 launch-mass value is derived package/unitization allocation, not a measured empty-container tare; no empty-package recovery is modeled.",
                Agm114k2PackagingPublicSourceUrl,
                null,
                null),
            ["agm114n5"] = new(
                1_812.0,
                9,
                "Published CAPULDI 2024 DODIC WH65 / NSN 1410015499403 identifies AGM-114N-5 Hellfire and reports 192 lb package gross mass, RDS/PACK=1, 1,812 lb unit-load gross mass, and 9 packages per unit load. Nine rounds per unit load are explicit; the nine package gross masses total 1,728 lb, leaving 84 lb for unitization/pallet allowance. The derived 1,812/9 lb per-round gross allocation is used for logistics. The AGM-114N-5-specific launch mass is not published; the AGM-114N 106 lb figure is only a predecessor proxy. The remaining allocation is not a measured empty-container tare; no empty-package recovery is modeled. The separate WF96/AGM-114N row reports a 1,252 lb unit load, which conflicts with 9 x 192 lb packages, so it is intentionally not used for this N-5 material.",
                Agm114n5PackagingPublicSourceUrl,
                null,
                null),
            ["f92_stinger"] = new(
                758.0,
                9,
                "Published CAPULDI 2024 PB71 / NSN 1410010246938 identifies FIM-92A Basic Stinger and reports 78 lb package gross mass, RDS/PACK=1, 758 lb unit-load gross mass, and 9 packages per unit load. Nine rounds per unit load are explicit. Logistics gross mass is allocated as 758/9 lb per round; 9 x 78 lb packages account for 702 lb, with 56 lb remaining for unitization. Relative to the published 10.4 kg FIM-92A missile mass, the derived per-round allocation is package plus unitization mass, not measured empty-container tare. The generic FIM-92 catalog entry uses FIM-92A Basic as a baseline proxy, not as a mass claim for every later block. No empty-package recovery is modeled.",
                F92StingerPackagingPublicSourceUrl,
                null,
                null),
            ["gau8a"] = new(
                1_200.0,
                575,
                "Derived：美国陆军 CAPULDI 2024 的 B103 / CNU-332 条目列出 575 发 linked 30 mm 弹药、单包装质量 1,200 lb；按每发平均包装毛重减去制造商公布的 GAU-8/A 5:1 混合弹链完整弹药筒加权质量。包装余量是分摊值，不是 CNU-332 空容器皮重。",
                "https://defenseammunitioncenter.army.mil/usatces/capdraw/capuldi/pdfs/CAPULDI_2024.pdf",
                Gau8aEmptyPackagingMaterialId,
                "GAU-8/A / CNU-332 单发平均包装质量分摊余件（估算）"),
            ["aim54c"] = new(
                3_115.0,
                2,
                "Derived Proxy：USADAC CAPULDI 2024 Rev.10 的 PC41–PC46 将 AIM-54C / CNU-242 单元载荷列为 3,115 lb、每单元 2 包；按每包 1 枚 AIM-54C 的建模假设均摊，再减去 NAVAIR 公布的 463 kg AIM-54C 发射质量。CAPULDI未给该条目的单包弹数、单包皮重；结果是整单元包装/托盘分摊值，不是 CNU-242 空箱皮重，也不模拟空包装回收。",
                Aim54cPackagingPublicSourceUrl,
                null,
                null),
            ["aim7f"] = new(
                2_855.0,
                4,
                "Derived neighboring-variant proxy：USADAC CAPULDI 2024 Rev.10 的 PV68 / NSN 1410013083789 与 1410013083788 记录为 AIM-7M / CNU-305、2,855 lb unit load、4 packages/unit load；USATCES Sparrow 图纸索引另列 AIM-7F 导弹使用 CNU-305/E（亦列其他容器）。CAPULDI该行的包重与RDS/PACK为空，且质量/4包数据属于 AIM-7M，不是 AIM-7F 直接测值。游戏用其作为同CNU相邻型号估算，并显式假设每个CNU装一枚弹；再减去USAF约500 lb Sparrow家族质量（不是AIM-7F专属质量），所得余量是包装/单位化分摊，不是空CNU皮重，不回收空包装。",
                Aim7fPackagingPublicSourceUrl,
                null,
                null),
            ["mim104c"] = new(
                3_750.0,
                1,
                "Derived Proxy：USADAC CAPULDI 2024 的 PC28 / NSN 1410012869689（MIM-104C Patriot）记录给出 UNIT LOAD WGT 3,750 lb、每个 unit load 1 个 container；按该单枚装载质量减去目录采用的PAC-2 2,000 lb发射质量。该公开MIM-104C记录作为本游戏“MIM-104C PAC-2 GEM-T”条目的型号族代理，不代表精确GEM-T单独包装数据。余量代表单元化运输/发射容器分摊质量，不是空罐皮重。PAC-2容器兼作运输、储存及发射筒；当前不模拟回收空筒。",
                Mim104cPackagingPublicSourceUrl,
                null,
                null)
        };

    private static readonly IReadOnlyList<UnitKind> StorageNodeKinds = Array.AsReadOnly(new[]
    {
        UnitKind.Headquarters,
        UnitKind.Airport,
        UnitKind.LogisticsVehicle
    });

    private static readonly LogisticsMaterialDefinition[] NonWeaponMaterials =
    {
        new(
            AviationFuelDrum200L,
            LogisticsMaterialKind.AviationFuel,
            string.Empty,
            "JP-8 / F-34 航空燃油桶（200 L）",
            "桶",
            168.0,
            18.0,
            true,
            "Proxy：按 200 L × 840 kg/m³（公开规格上限）保守计量燃油净重；不是本机动力燃油状态。",
            "https://quartermaster.army.mil/pwd/Publications/Petroleum/MIL-STD-3004C.pdf",
            "Estimated：钢桶桶皮 18 kg；未找到可用于本项目统一包装规格的公开皮重数据。",
            string.Empty,
            StorageNodeKinds),
        new(
            AviationFuelTenthKg,
            LogisticsMaterialKind.AviationFuel,
            string.Empty,
            "JP-8 / F-34 散装燃油",
            "0.1 kg",
            AviationFuelMassKgPerUnit,
            0.0,
            true,
            "Derived：从200 L桶装载荷净重换算为0.1 kg库存计量单位；加油只消耗实际转入机载油箱的质量。",
            "https://quartermaster.army.mil/pwd/Publications/Petroleum/MIL-STD-3004C.pdf",
            "无独立运输包装；散装库存仍按燃油净质量计。",
            string.Empty,
            StorageNodeKinds),
        new(
            EmptyAviationFuelDrum200L,
            LogisticsMaterialKind.Packaging,
            string.Empty,
            "空200 L航空燃油钢桶",
            "只",
            EmptyAviationFuelDrumMassKg,
            0.0,
            true,
            "Estimated：保留原JP-8桶装货估算的18 kg桶皮质量；拆桶后作为可回收包装留在仓储。",
            string.Empty,
            "桶体本身是包装载荷，不另加二次包装。",
            string.Empty,
            StorageNodeKinds),
        new(
            CountermeasureCase20,
            LogisticsMaterialKind.Countermeasure,
            string.Empty,
            "航空干扰弹补充箱（20 枚，估算）",
            "箱",
            5.0,
            1.0,
            true,
            "Estimated proxy：20 枚混合箔条/热焰弹，净重按 0.25 kg/枚估计。",
            string.Empty,
            "Estimated proxy：周转箱皮重 1 kg。",
            string.Empty,
            StorageNodeKinds),
        new(
            CountermeasureCartridge,
            LogisticsMaterialKind.Countermeasure,
            string.Empty,
            "航空干扰弹单枚（混合箔条/热焰弹，估算）",
            "枚",
            CountermeasureMassKgPerUnit,
            0.0,
            true,
            "Estimated proxy：按混合箔条/热焰弹平均0.25 kg/枚计；公开采购资料说明干扰弹种类与用途，但未给出统一单枚质量。",
            CountermeasurePublicSourceUrl,
            "单枚载荷不另计运输包装；箱装包装另列为空箱物资。",
            string.Empty,
            StorageNodeKinds),
        new(
            EmptyCountermeasureCase20,
            LogisticsMaterialKind.Packaging,
            string.Empty,
            "航空干扰弹空周转箱（20枚）",
            "只",
            CountermeasureCasePackagingMassKg,
            0.0,
            true,
            "Estimated：保留原干扰弹补充箱定义中的1 kg包装皮重；拆箱后可回收入库。",
            string.Empty,
            "箱体本身作为包装物资，不另加二次包装。",
            string.Empty,
            StorageNodeKinds),
        new(
            SparePartsCrate25Kg,
            LogisticsMaterialKind.SpareParts,
            string.Empty,
            "通用备件箱（25 kg，估算）",
            "箱",
            25.0,
            5.0,
            true,
            "Estimated proxy：不指定单一零件型号，按 25 kg 可用备件净重计。",
            string.Empty,
            "Estimated proxy：周转箱及缓冲包装皮重 5 kg。",
            string.Empty,
            StorageNodeKinds),
        new(
            SparePartsGram,
            LogisticsMaterialKind.SpareParts,
            string.Empty,
            "通用维修备件散装质量（1 g）",
            "1 g",
            SparePartsMassKgPerUnit,
            0.0,
            true,
            "Derived：按25 kg备件净载荷拆分为1 g计量单位；维修换算为Estimated游戏参数，不代表特定零件规格。",
            string.Empty,
            "无独立运输包装；散装库存按净质量计。",
            string.Empty,
            StorageNodeKinds),
        new(
            EmptySparePartsCrate25Kg,
            LogisticsMaterialKind.Packaging,
            string.Empty,
            "通用备件空周转箱（25 kg）",
            "只",
            SparePartsCratePackagingMassKg,
            0.0,
            true,
            "Estimated：保留原25 kg备件箱定义中的5 kg包装皮重；拆箱后可回收入库。",
            string.Empty,
            "箱体本身作为包装物资，不另加二次包装。",
            string.Empty,
            StorageNodeKinds)
    };

    internal static IReadOnlyList<LogisticsMaterialDefinition> Create(IEnumerable<WeaponDefinition> weapons,
        bool includePublicAmmunitionPackagingProfiles = true,
        bool includeOrdnanceStorageCompatibility = true,
        IReadOnlyCollection<string>? includedPublicAmmunitionPackagingWeaponIds = null)
    {
        var materials = new List<LogisticsMaterialDefinition>(NonWeaponMaterials.Length);
        foreach (WeaponDefinition weapon in weapons)
        {
            if (weapon.Role == WeaponRole.ElectronicWarfarePod
                || weapon.CarriedMassKg is not double massKg
                || !double.IsFinite(massKg) || massKg <= 0.0
                || string.IsNullOrWhiteSpace(weapon.CarriedMassDataStatus)
                || string.Equals(weapon.CarriedMassDataStatus, "Unknown", StringComparison.OrdinalIgnoreCase)
                || !Uri.TryCreate(weapon.CarriedMassSourceUrl, UriKind.Absolute, out Uri? sourceUri)
                || sourceUri is null
                || sourceUri.Scheme is not ("http" or "https"))
            {
                continue;
            }

            double packagingMassKg = 0.0;
            bool packagingMassIncluded = false;
            string packagingMassDataStatus = "未建模：以上质量是单件载荷质量，不含运输包装；此缺口不得解释为实测零包装质量。";
            string packagingSourceUrl = string.Empty;
            string? emptyPackagingMaterialId = null;
            string? emptyPackagingMaterialName = null;
            bool profileIncluded = includedPublicAmmunitionPackagingWeaponIds is null
                || includedPublicAmmunitionPackagingWeaponIds.Contains(weapon.Id, StringComparer.OrdinalIgnoreCase);
            if (includePublicAmmunitionPackagingProfiles && profileIncluded
                && PublicAmmunitionPackagingProfiles.TryGetValue(weapon.Id, out AmmunitionPackagingProfile? profile))
            {
                double averageUnitLoadMassKg = profile.UnitLoadMassPounds
                    / profile.RoundsPerUnitLoad * PoundsToKilograms;
                double derivedPackagingMassKg = averageUnitLoadMassKg - massKg;
                if (double.IsFinite(derivedPackagingMassKg) && derivedPackagingMassKg > 0.0)
                {
                    packagingMassKg = derivedPackagingMassKg;
                    packagingMassIncluded = true;
                    packagingMassDataStatus = profile.PackagingMassDataStatus;
                    packagingSourceUrl = profile.PackagingSourceUrl;
                    emptyPackagingMaterialId = profile.EmptyPackagingMaterialId;
                    emptyPackagingMaterialName = profile.EmptyPackagingMaterialName;
                }
            }

            materials.Add(new LogisticsMaterialDefinition(
                SimulationWorld.GetLogisticsMaterialId(weapon.Id),
                LogisticsMaterialKind.Ordnance,
                weapon.Id,
                weapon.Name,
                weapon.Role == WeaponRole.Gun ? "发" : "枚",
                massKg,
                packagingMassKg,
                packagingMassIncluded,
                weapon.CarriedMassDataStatus,
                weapon.CarriedMassSourceUrl,
                packagingMassDataStatus,
                packagingSourceUrl,
                includeOrdnanceStorageCompatibility ? StorageNodeKinds : Array.Empty<UnitKind>())
            {
                EmptyPackagingMaterialId = emptyPackagingMaterialId
            });
            if (!string.IsNullOrWhiteSpace(emptyPackagingMaterialId))
            {
                materials.Add(new LogisticsMaterialDefinition(
                    emptyPackagingMaterialId,
                    LogisticsMaterialKind.Packaging,
                    string.Empty,
                    emptyPackagingMaterialName ?? "弹药空包装质量分摊余件",
                    "份",
                    packagingMassKg,
                    0.0,
                    true,
                    packagingMassDataStatus,
                    packagingSourceUrl,
                    "包装分摊余件以物资本体质量计量，不重复计入二次包装。",
                    string.Empty,
                    StorageNodeKinds));
            }
        }

        materials.AddRange(NonWeaponMaterials);
        return Array.AsReadOnly(materials.OrderBy(material => material.Id, StringComparer.OrdinalIgnoreCase).ToArray());
    }
}

/// <summary>A homogeneous, integer-count inventory or cargo stack.</summary>
public sealed record LogisticsInventoryStack(string MaterialId, int Count);

/// <summary>A user-requested line in one finite cargo manifest.</summary>
public sealed record LogisticsTransferRequestLine(string MaterialId, int RequestedCount);

/// <summary>Core-planned outcome for one requested material in a transfer manifest.</summary>
public sealed class LogisticsTransferManifestLine
{
    public string MaterialId { get; internal set; } = string.Empty;
    public int RequestedCount { get; internal set; }
    public int PlannedCount { get; internal set; }
    public string StatusReason { get; internal set; } = string.Empty;
}

public enum LogisticsTransferState
{
    MovingToSource,
    Loading,
    MovingToDestination,
    Unloading,
    Blocked,
    Completed,
    Cancelled,
    CarrierLost,
    EndpointLost,
    Paused
}

/// <summary>Identifies the authoritative collection from which a logistics task reserves material.</summary>
public enum LogisticsTransferSourceKind
{
    StorageInventory,
    DestroyedCarrierCargo
}

public enum GroundWeaponReloadState
{
    Queued,
    Loading,
    Paused,
    Completed,
    Cancelled
}

/// <summary>One physical ammunition type reserved for a ground unit's reload task.</summary>
public sealed class GroundWeaponReloadLine
{
    public string MaterialId { get; internal set; } = string.Empty;
    public int RequestedCount { get; internal set; }
    public int ReservedCount { get; internal set; }
    public int CompletedCount { get; internal set; }
    public double ProgressKg { get; internal set; }
}

/// <summary>
/// Simulation-owned, finite-time ground weapon reload. Inventory remains at the physical
/// receiver; reservations and partial progress survive save/load without duplicating stock.
/// </summary>
public sealed class GroundWeaponReloadTask
{
    public const int MaximumLineCount = 64;

    public List<GroundWeaponReloadLine> Items { get; internal set; } = [];
    /// <summary>The physical inventory owner; command-group membership never duplicates its stock.</summary>
    public int SourceStorageUnitId { get; internal set; }
    public int? SupportUnitId { get; internal set; }
    public double QueuedAtSimulationSeconds { get; internal set; }
    public bool ContinueUntilFull { get; internal set; }
    public GroundWeaponReloadState State { get; internal set; } = GroundWeaponReloadState.Queued;
    public string StatusReason { get; internal set; } = string.Empty;

    public bool IsActive => State is GroundWeaponReloadState.Queued
        or GroundWeaponReloadState.Loading or GroundWeaponReloadState.Paused;
}

/// <summary>
/// Simulation-owned transfer state. UI surfaces may observe it, but only SimulationWorld
/// mutates it and the associated source inventory, cargo, or destination inventory.
/// </summary>
public sealed class LogisticsTransferTask
{
    public const int MaximumManifestLineCount = 64;

    public int SourceUnitId { get; internal set; }
    public LogisticsTransferSourceKind SourceKind { get; internal set; } = LogisticsTransferSourceKind.StorageInventory;
    public int DestinationUnitId { get; internal set; }
    /// <summary>Explicit command-root scope captured from a physical source storage member.</summary>
    public int? SourceCommandRootUnitId { get; internal set; }
    /// <summary>Explicit command-root scope captured from a physical destination storage member.</summary>
    public int? DestinationCommandRootUnitId { get; internal set; }
    /// <summary>Current fixed-wing airport leg's inbound course, retained across saves.</summary>
    public double? FixedWingApproachHeadingDegrees { get; internal set; }
    public List<LogisticsTransferManifestLine> Items { get; internal set; } = [];
    public string MaterialId => Items.Count == 1 ? Items[0].MaterialId : string.Empty;
    public int RequestedCount => Items.Sum(item => item.RequestedCount);
    public int PlannedCount => Items.Sum(item => item.PlannedCount);
    public LogisticsTransferState State { get; internal set; }
    public bool CargoLoaded { get; internal set; }
    public bool RestoreAutoControl { get; internal set; }
    public LogisticsTransferState ResumeState { get; internal set; } = LogisticsTransferState.MovingToSource;
    public double HandlingProgressKg { get; internal set; }
    public double NoProgressSeconds { get; internal set; }
    public double LastObservedXKm { get; internal set; }
    public double LastObservedYKm { get; internal set; }
    public string StatusReason { get; internal set; } = string.Empty;

    public bool IsActive => State is LogisticsTransferState.MovingToSource
        or LogisticsTransferState.Loading
        or LogisticsTransferState.MovingToDestination
        or LogisticsTransferState.Unloading
        or LogisticsTransferState.Blocked
        or LogisticsTransferState.Paused;
}
