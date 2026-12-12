using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StrategicAirDefenseSandbox;

/// <summary>
/// Immutable definition snapshot owned by one simulation session. DataCatalog remains the
/// shipped built-in source; enabled data-only packages are merged into this snapshot before
/// a world is created. A world never consults a mutable process-global "current mod" list.
/// </summary>
public sealed class SimulationContentCatalog
{
    private static readonly Lazy<SimulationContentCatalog> BuiltInCatalog = new(CreateBuiltIn);
    private readonly IReadOnlyDictionary<string, UnitDefinition> _unitsById;
    private readonly IReadOnlyDictionary<string, WeaponDefinition> _weaponsById;
    private readonly IReadOnlyDictionary<string, LogisticsMaterialDefinition> _logisticsMaterialsById;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<ModDependency>> _enabledModDependenciesById;
    private readonly IReadOnlyDictionary<string, string> _unitPriceOverrideOwnersByDefinitionId;
    private readonly IReadOnlyDictionary<string, string> _weaponPriceOverrideOwnersByDefinitionId;
    private readonly bool _canReconstructPreR531AircraftProfiles;
    private const string LegacyBuiltInPortableFingerprintV78BeforeR695PantsirRadarProfile = "829096360A9FAD3ACB7B2B0B583849732368850D8350B56C8D5A7F0A7625B77E";
    private const string LegacyBuiltInPortableFingerprintV76BeforeR690AircraftRadarProfiles = "78CBC7872E81051A55EE48D02FEE8E831CFA94CE77D40932A8D456D0FDDCD1EB";
    private const string LegacyBuiltInPortableFingerprintV75BeforeR681TwsProfiles = "BFD02F53C85654B0081754AA2D08211A959EED2EF0E7794F721E3A8C99214514";
    private const string LegacyPantsirS1NotesBeforeR695RadarProfile = "弹炮合一近程系统；搜索/跟踪、导弹和 30mm 机炮整合在单车内，因此作为可独立交战的集成火力单元；轮式底盘道路机动量级用于手动航路，机炮可自动/手动交战。";
    private const string LegacyPantsirS1SourceBeforeR695RadarProfile = "https://roe.ru/eng/catalog/air-defense-systems/";
    private const string LegacyPatriotMpq65NotesBeforeR803DirectPower = "Patriot 的单部组合式搜索、跟踪和火控雷达；它作为一个真实车辆级节点，同时满足编组的搜索与火控依赖，不会在地图上拆成两部虚构雷达。";
    private const string LegacySu34SeadPresetDescriptionBeforeR924 = "防空压制与电子自卫挂载。";
    private const string LegacyF22NotesBeforeR690RadarProfile = "低可探测制空/多用途战斗机；公开资料列出 6 枚 AIM-120、2 枚 AIM-9 与 480 发 M61A2 的空优挂载。";
    private const string LegacyF35NotesBeforeR690RadarProfile = "第五代多用途战斗机；公开资料列出内部 GAU-22/A、两枚 AIM-120 与两枚 GBU-31 的标准内部挂载示例。";
    private const string LegacyF15ExNotesBeforeR690RadarProfile = "新一代 F-15 系列多用途战斗机；任务载荷为游戏化公开配置。";
    private const string LegacyMiG21BisSourceUrlBeforeR591 = "https://roe.ru/eng/catalog/air-defense-systems/";
    private const string LegacyMiG29SourceUrlBeforeR590 = "https://roe.ru/eng/catalog/air-defense-systems/";
    private const double LegacyB52HMaximumSpeedKphBeforeR603 = 1_050.0;
    private const double LegacyAc130uMaximumSpeedKphBeforeR601 = 483.0;
    private const string LegacyAc130uPublicSourceUrlBeforeR601 = "https://www.af.mil/About-Us/Fact-Sheets/";
    private const string LegacyAc130uReferenceConditionsBeforeR601 = "USAF AC-130U: four T56-A-15 at 4,300 shaft horsepower each, maximum speed 300 mph at sea level, 155,000-lb MTOW and 25,000-ft ceiling. The model uses the published aggregate shaft power with explicit estimated 0.80 propulsive efficiency, shared estimated density power lapse and 40 m/s low-speed denominator floor; this is not a measured thrust curve or independent envelope validation.";
    private const string LegacyE3DataStatusBeforeR599 = "Zero-fuel weight, MTOW, engine thrust, cruise speed and ceiling published; wing area/fuel split/aero coefficients estimated";
    private const string LegacyE3ReferenceSourceUrlBeforeR599 = "https://www.tinker.af.mil/About-Tinker/Fact-Sheets/Display/Article/3141964/e-3-sentry-awacs/";
    private const string LegacyE3ReferenceConditionsBeforeR599 = "USAF E-3: 92,986-kg zero-fuel weight; 147,418-kg MTOW; 4x20,500-lbf engines; optimum cruise 360 mph/Mach 0.48, not maximum speed.";

    public static SimulationContentCatalog BuiltIn => BuiltInCatalog.Value;

    public static string DisplayKind(UnitKind kind) => DataCatalog.DisplayKind(kind);

    public IReadOnlyList<UnitDefinition> Units { get; }
    public IReadOnlyList<WeaponDefinition> Weapons { get; }
    public IReadOnlyList<WeaponDefinition> BallisticMissiles { get; }
    public IReadOnlyList<LogisticsMaterialDefinition> LogisticsMaterials { get; }
    public string LogisticsMaterialFingerprint { get; }
    /// <summary>Exact material fingerprint used before R794 added bulk-fuel units and reusable empty drums.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR794BulkFuel { get; }
    /// <summary>Exact material fingerprint used by v104 after R794 but before R795 service supplies.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR795CountermeasureRepairSupply { get; }
    /// <summary>Exact v106 material fingerprint before ammunition unit-load packaging mass was modeled.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR796AmmunitionPackaging { get; }
    /// <summary>Exact v107 material fingerprint with the R796 AMRAAM profile but before AIM-9X packaging.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR797Aim9xPackaging { get; }
    /// <summary>Exact v120 logistics identity from before GBU-38/GBU-54 ordnance was added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1026Gbu38Gbu54 { get; }
    /// <summary>Exact pre-R1065 logistics identity before MIM-104C unit-load packaging mass was added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1065Mim104cPackaging { get; }
    /// <summary>Exact v121 logistics identity before AIM-54C unit-load packaging mass was added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1072Aim54cPackaging { get; }
    /// <summary>Exact v122 logistics identity before AIM-9L unit-load packaging mass was added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1073Aim9lPackaging { get; }
    /// <summary>Exact v123 logistics identity before AIM-120D unit-load packaging mass was added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1074Aim120dPackaging { get; }
    /// <summary>Exact v124 logistics identity before AGM-65B/CNU-445 unit-load packaging mass was added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1075Agm65bPackaging { get; }
    /// <summary>Exact v125 logistics identity before AGM-65F/CNU-447 unit-load packaging mass was added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1076Agm65fPackaging { get; }
    /// <summary>Exact v126 logistics identity before the AGM-114L-5 weapon and unit-load allocation were added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1078Agm114l5Packaging { get; }
    /// <summary>Exact v127 logistics identity before AGM-114K2 and its unit-load allocation were added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1079Agm114k2Packaging { get; }
    /// <summary>Exact v128 logistics identity before AGM-114N-5 and its unit-load allocation were added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1081Agm114n5Packaging { get; }
    /// <summary>Exact v129 logistics identity before FIM-92A Stinger mass and unit-load allocation were added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1082F92StingerPackaging { get; }
    /// <summary>Exact v130 logistics identity before the AIM-7F neighboring-variant unit-load proxy was added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1083Aim7fPackaging { get; }
    /// <summary>Exact v131 logistics identity before the AGM-65H neighboring-variant unit-load estimate was added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1086Agm65hPackaging { get; }
    /// <summary>Exact v132 logistics identity before the AGM-65D/CNU-445 unit-load estimate was added.</summary>
    public string LegacyLogisticsMaterialFingerprintBeforeR1088Agm65dPackaging { get; }
    public IReadOnlyList<AirDefenseBatteryTemplate> AirDefenseBatteryTemplates { get; }
    public IReadOnlyList<BattlefieldPreset> BattlefieldPresets { get; }
    public IReadOnlyList<ModPackageIdentity> EnabledMods { get; }
    public string ContentFingerprint { get; }
    /// <summary>Exact v127 catalog identity before the built-in AGM-114K2 definition and AH-64D compatibility were added.</summary>
    public string LegacyContentFingerprintBeforeR1079Agm114k2 { get; }
    /// <summary>Exact v128 catalog identity before the built-in AGM-114N-5 definition and AH-64D compatibility were added.</summary>
    public string LegacyContentFingerprintBeforeR1081Agm114n5 { get; }
    /// <summary>Exact v129 catalog identity before the generic FIM-92 Stinger baseline mass was sourced.</summary>
    public string LegacyContentFingerprintBeforeR1082F92StingerMass { get; }
    /// <summary>Exact v126 catalog identity before AGM-114L-5 and its AH-64D compatibility were added.</summary>
    public string LegacyContentFingerprintBeforeR1078Agm114l5 { get; }
    /// <summary>Exact current-schema catalog identity before the built-in GBU-38/GBU-54 definitions.</summary>
    public string LegacyContentFingerprintBeforeR1026Gbu38Gbu54 { get; }
    /// <summary>Content identity before the R924 Su-34 radar and SEAD preset metadata update, preserving the same mod definitions.</summary>
    public string LegacyContentFingerprintBeforeR924Su34ProfileUpdate { get; }
    /// <summary>Exact pre-R894 catalog identity, before the built-in F-15E Strike Eagle definition.</summary>
    public string LegacyContentFingerprintBeforeR894F15e { get; }
    /// <summary>Exact built-in catalog identity before direct power profiles and saved power links were introduced.</summary>
    public string LegacyContentFingerprintBeforeR803DirectPower { get; }
    public UnitCostCatalog UnitCosts { get; }
    public string LegacyContentFingerprintBeforeR791HelicopterLogistics { get; }
    public string LegacyContentFingerprintBeforeR790CargoAircraft { get; }
    public string LegacyContentFingerprintV80BeforeR717Logistics { get; }
    internal string LegacyRuntimeContentFingerprint { get; }
    /// <summary>Exact v75 built-in catalog fingerprint before TWS profiles became tri-state and source-backed.</summary>
    public string? LegacyContentFingerprintV75BeforeR681TwsProfiles { get; }
    /// <summary>Exact schema-v77/v78 built-in catalog fingerprint before the R695 Pantsir-S1 radar profile correction.</summary>
    public string? LegacyContentFingerprintV78BeforeR695PantsirRadarProfile { get; }
    /// <summary>Exact v76 catalog fingerprint before the source-backed F-22A/F-35A/F-15EX AESA and TWS profiles.</summary>
    public string? LegacyContentFingerprintV76BeforeR690AircraftRadarProfiles { get; }
    /// <summary>Exact built-in-only schema-v69 fingerprint before r606 transferred the AH-64D maximum gross mass.</summary>
    public string? LegacyContentFingerprintV69BeforeR606Ah64dMaximumGrossMass { get; }
    public string? LegacyContentFingerprintV71BeforeR608Mi35mMaximumSpeed { get; }
    /// <summary>Exact built-in-only schema-v72 fingerprint before r610 transferred the Mi-35M published empty mass.</summary>
    public string? LegacyContentFingerprintV72BeforeR610Mi35mEmptyMass { get; }
    public string? LegacyContentFingerprintV70BeforeR607Mi35mMaximumTakeoffMass { get; }
    /// <summary>Exact built-in-only schema-v67 fingerprint before r604 transferred published F-35A/F135 thrust classes.</summary>
    public string? LegacyContentFingerprintV67BeforeR604F35AThrust { get; }
    /// <summary>Exact built-in-only schema-v68 fingerprint before r605 transferred the Ka-52 maximum takeoff mass.</summary>
    public string? LegacyContentFingerprintV68BeforeR605Ka52MaximumTakeoffMass { get; }
    /// <summary>Exact built-in-only schema-v66 fingerprint before r603 corrected B-52H source-speed precision.</summary>
    public string? LegacyContentFingerprintV66BeforeR603B52HSpeed { get; }
    /// <summary>Exact built-in-only schema-v65 fingerprint before r601 corrected AC-130U speed precision and row attribution.</summary>
    public string? LegacyContentFingerprintV65BeforeR601Ac130uSourceSpeed { get; }
    /// <summary>Exact built-in-only schema-v64 fingerprint before r600 bounded the B-1B afterburner thrust.</summary>
    public string? LegacyContentFingerprintV64BeforeR600B1BAfterburnerBound { get; }
    /// <summary>Exact built-in-only schema-v63 fingerprint before r599 converted the published E-3 sea-level thrust to SI.</summary>
    public string? LegacyContentFingerprintV63BeforeR599E3SeaLevelThrust { get; }
    /// <summary>Exact built-in-only schema-v62 fingerprint before r591 applied the MiG-21bis public G-boundary source.</summary>
    public string? LegacyContentFingerprintV62BeforeR591MiG21BisData { get; }
    /// <summary>Exact built-in-only schema-v61 fingerprint before r590 corrected the generic MiG-29 source URL.</summary>
    public string? LegacyContentFingerprintV61BeforeR590MiG29Source { get; }
    /// <summary>Exact built-in-only portable schema-v60 fingerprint before r558 added Boeing's F-15EX MTOW cap.</summary>
    public string? LegacyContentFingerprintV60BeforeR558F15ExMaximumTakeoffMass { get; }
    /// <summary>Exact built-in-only portable schema-v59 fingerprint before r557 applied Mirage 2000-5 G-boundary provenance.</summary>
    public string? LegacyContentFingerprintV59BeforeR557MirageGLimits { get; }
    /// <summary>Exact built-in-only portable schema-v56 fingerprint before r507 applied the public F/A-18E/F takeoff-mass limit.</summary>
    public string? LegacyContentFingerprintV56BeforeR507Fa18MaximumTakeoffMass { get; }
    /// <summary>Exact built-in-only portable schema-v57 fingerprint before r531 corrected five non-afterburning aircraft profiles.</summary>
    public string? LegacyContentFingerprintV57BeforeR531NonAfterburningAircraftProfiles { get; }
    /// <summary>Portable schema-v54 fingerprint before r472 moved Pershing II range provenance to a publicly disclosed source.</summary>
    public string? LegacyContentFingerprintV54BeforeR472PershingPublicRange { get; }
    /// <summary>Portable schema fingerprint before r471 corrected the Pershing II operational range/source row.</summary>
    public string? LegacyContentFingerprintV53BeforeR471PershingRange { get; }
    /// <summary>Portable schema fingerprint used by v52 and early v53 saves before r469 added Pershing II motor metadata.</summary>
    public string? LegacyContentFingerprintBeforeR469PershingMotorData { get; }
    /// <summary>Exact schema-v49 fingerprint before r450 attached public range and motor-architecture sources to DF-41.</summary>
    public string? LegacyContentFingerprintV49BeforeR450Df41Data { get; }
    /// <summary>Explains why the exact built-in v49 catalog fingerprint cannot be restored.</summary>
    public string? LegacyContentFingerprintV49UnavailableReason { get; }
    /// <summary>Exact schema-v48 fingerprint before r449 added the DIA-sourced CSS-10/DF-31 row.</summary>
    public string? LegacyContentFingerprintV48BeforeR449Df31Data { get; }
    /// <summary>Explains why the exact built-in v48 catalog fingerprint cannot be restored.</summary>
    public string? LegacyContentFingerprintV48UnavailableReason { get; }
    /// <summary>Exact schema-v47 fingerprint before r448 attached DIA range and solid-propellant data to DF-26.</summary>
    public string? LegacyContentFingerprintV47BeforeR448Df26Data { get; }
    /// <summary>Explains why the exact built-in v47 catalog fingerprint cannot be restored.</summary>
    public string? LegacyContentFingerprintV47UnavailableReason { get; }
    /// <summary>Exact schema-v46 fingerprint before r446 corrected the strategic ballistic source, range, and motor-architecture rows.</summary>
    public string? LegacyContentFingerprintV46BeforeR446StrategicBallisticData { get; }
    /// <summary>Explains why the exact built-in v46 catalog fingerprint cannot be restored.</summary>
    public string? LegacyContentFingerprintV46UnavailableReason { get; }
    /// <summary>Exact schema-v45 fingerprint before r434 added the Kh-58UShKE carrier release envelope.</summary>
    public string? LegacyContentFingerprintV45BeforeR434Kh58LaunchEnvelope { get; }
    /// <summary>Explains why the exact built-in v45 catalog fingerprint cannot be restored.</summary>
    public string? LegacyContentFingerprintV45UnavailableReason { get; }
    /// <summary>Exact schema-v44 fingerprint before r433 corrected the source-backed Kh-58UShKE data.</summary>
    public string? LegacyContentFingerprintV44BeforeR433Kh58UshkeData { get; }
    /// <summary>Explains why the exact built-in v44 catalog fingerprint cannot be restored.</summary>
    public string? LegacyContentFingerprintV44UnavailableReason { get; }
    /// <summary>Exact schema-v43 fingerprint before r432 added the source-backed R-73E catalog entry.</summary>
    public string? LegacyContentFingerprintV43BeforeR432R73eVariant { get; }
    /// <summary>Explains why the exact built-in v43 catalog fingerprint cannot be restored.</summary>
    public string? LegacyContentFingerprintV43UnavailableReason { get; }
    /// <summary>Exact schema-v42 fingerprint before r430 added sourced AGM-65 variants and motor metadata.</summary>
    public string? LegacyContentFingerprintV42BeforeR430Agm65Variants { get; }
    /// <summary>Explains why the exact built-in v42 compatibility fingerprint is unavailable for this catalog.</summary>
    public string? LegacyContentFingerprintV42UnavailableReason { get; }
    /// <summary>Exact schema-v41 fingerprint before r429 added approximate AIM-9L family carried mass.</summary>
    public string? LegacyContentFingerprintV41BeforeR429Aim9lCarriedMass { get; }
    /// <summary>Exact schema-v40 fingerprint before r426 transferred NAVAIR AIM-120C/C-4 and D launch weights.</summary>
    public string? LegacyContentFingerprintV40BeforeR426Aim120CarriedMasses { get; }
    /// <summary>Exact schema-v39 fingerprint before r424 transferred published AIM-54C, Sparrow-family and MICA carried masses.</summary>
    public string? LegacyContentFingerprintV39BeforeR424AirToAirCarriedMasses { get; }
    /// <summary>Exact schema-v38 fingerprint before r423 transferred MBDA's published Meteor carried mass.</summary>
    public string? LegacyContentFingerprintV38BeforeR423MeteorCarriedMass { get; }
    /// <summary>Exact schema-v37 fingerprint before r382 separated the published B-52H takeoff rating.</summary>
    public string? LegacyContentFingerprintV37BeforeR382B52TakeoffRating { get; }
    /// <summary>Exact schema-v36 fingerprint before r381 corrected the B-52H Basic Mission I power annotation.</summary>
    public string? LegacyContentFingerprintV36BeforeR381B52MissionPowerCorrection { get; }
    /// <summary>Exact schema-v35 fingerprint before r380 added the source-bounded F-14D Lot 19 mass/area profile.</summary>
    public string? LegacyContentFingerprintV35BeforeR380F14dLot19Profile { get; }
    /// <summary>Exact schema-v34 fingerprint before B-52H's sea-level static thrust condition became explicit.</summary>
    public string? LegacyContentFingerprintV34BeforeR377B52StaticThrustCondition { get; }
    /// <summary>Exact schema-v34 fingerprint before r356 corrected the built-in Mi-28NM source and source-boundary note.</summary>
    public string? LegacyContentFingerprintV34BeforeR356Mi28nmSourceCorrection { get; }
    /// <summary>Exact schema-v34 fingerprint before r355 corrected the built-in Z-10ME source and source-boundary note.</summary>
    public string? LegacyContentFingerprintV34BeforeR355Z10meSourceCorrection { get; }
    /// <summary>Exact schema-v33 fingerprint before r352 added the source-bounded Mi-24P rotor-power inputs.</summary>
    public string? LegacyContentFingerprintV33BeforeR352Mi24pRotorPowerProfile { get; }
    /// <summary>Exact schema-v32 built-in/content-package fingerprint before r351 corrected the Mi-24P cannon identity.</summary>
    public string? LegacyContentFingerprintV32BeforeR351Mi24pCannonCorrection { get; }
    /// <summary>Exact built-in/content-package fingerprint expected from pre-v25-propulsion v24 saves.</summary>
    public string? LegacyContentFingerprintV24 { get; }
    /// <summary>Exact v24 fingerprint from the immediately preceding built-in AH-64D directory entry.</summary>
    public string? LegacyContentFingerprintV24BeforeAh64dSpeedCorrection { get; }
    /// <summary>Exact v25 fingerprint from before the A-10 published-data/provenance update.</summary>
    public string? LegacyContentFingerprintV25BeforeA10PublishedDataReference { get; }
    /// <summary>Exact v26 catalog fingerprint before adding the F100-PW-229-specific F-16C/D variant.</summary>
    public string? LegacyContentFingerprintV26BeforeF16FuelFlowVariant { get; }
    /// <summary>Exact v27/v28 fingerprint before adding the F110-GE-129-specific F-16C/D variant.</summary>
    public string? LegacyContentFingerprintV27V28BeforeF16Ge129Variant { get; }
    /// <summary>Exact v28 fingerprint before r256 added source-verified motor architecture to the AIM-9X, R-77 and MICA catalog rows.</summary>
    public string? LegacyContentFingerprintV28BeforeR256PropulsionMetadata { get; }
    /// <summary>Exact v29 fingerprint before r258 added the family-level AIM-7F solid-motor class.</summary>
    public string? LegacyContentFingerprintV29BeforeR258Aim7fMetadata { get; }
    /// <summary>Exact v30 fingerprint before r265 corrected the published Su-35S internal fuel capacity.</summary>
    public string? LegacyContentFingerprintV30BeforeR265Su35FuelCapacity { get; }
    /// <summary>Exact v31 fingerprint before r268 transferred the USAF-published A-10C fuel capacity.</summary>
    public string? LegacyContentFingerprintV31BeforeR268A10FuelCapacity { get; }

    private const string LegacyBuiltInFingerprintV50V51SystemTextJson8 = "7B7F0480F0918E4FFF2072E881D0AAB840263E761398D7F1061AC553DF57FFDF";
    private const string LegacyBuiltInFingerprintV50V51SystemTextJson10 = "90427FEEF0C1F3E3A0892AB14892A1749CC2EA07CA96CC3D61B12D4D3C01730B";
    private const string LegacyBuiltInFingerprintV49SystemTextJson8 = "3939FF2A0607C82A31C30B0E120FCFBE476ABFDAB3FBD147415C1000D4EE4DB0";
    private const string LegacyBuiltInFingerprintV49SystemTextJson10 = "56D8E1A3BE36DD0917B14C6EBA8175E57D93E110C5E42BA9D493DDDF4A10B3BA";
    private const string LegacyBuiltInFingerprintV48SystemTextJson8 = "E69537E5C9DEB701336AA59A39B4A9EE1CA8A40795FC33B83578015D66FA403C";
    private const string LegacyBuiltInFingerprintV48SystemTextJson10 = "9FFDC5ED49635FD5E77858133F57DE5E49520C70C1AB0E0B45CDC08F0A90B353";
    private const string LegacyBuiltInFingerprintV47SystemTextJson8 = "C07308AF51DFAB88B0AC52ECE5CF036411412DE23E6C90DBC4193432903D3D8C";
    private const string LegacyBuiltInFingerprintV47SystemTextJson10 = "A3AFDDE0B5ABBBE76FCCC8A05B5D495D2D3DCFF4CB6B3D2EA916A71E19621E35";
    private const string LegacyBuiltInFingerprintV46SystemTextJson8 = "C38311060BEC8B24CC2DCA96E030F32649B8FBB0DD9A3E3DB8C0DF525210E3F4";
    private const string LegacyBuiltInFingerprintV46SystemTextJson10 = "5013EC28101399CBD3243282521318E6096296C46F5AAD4C7C5474BEAC7432A4";
    private const string LegacyBuiltInFingerprintV45SystemTextJson8 = "317A2C7C811F94E2C0E2D964E3B73C4016E75BFE3AB32F130CF51394B46470CB";
    private const string LegacyBuiltInFingerprintV45SystemTextJson10 = "60D645026A1B3A0874921604AC2D05AA4C3346AED4FE11938F5C5E3F695BFCCC";
    private const string LegacyBuiltInFingerprintV44SystemTextJson8 = "7CED233B0C419DA4C9247AF3DFDB34BA5AEB5962AB4A5FDB12BA6CE6792C396C";
    private const string LegacyBuiltInFingerprintV44SystemTextJson10 = "A514A5DBCF7DEE37E5F9626FE7E4D834CB166F7AE0C094FBBE651AC87AB4E478";
    private const string LegacyBuiltInFingerprintV43SystemTextJson8 = "443F4F4E9E5A60A869F145120A117C40C365E5005D23B46779329F2C15234616";
    private const string LegacyBuiltInFingerprintV43SystemTextJson10 = "EA408BA02485D0CBC243FCE674DB7EE18123C537A917AD55A98F325EA8FB8459";
    private const string LegacyBuiltInFingerprintV42SystemTextJson8 = "4370B2B1A4BCC22A5AA86CE1B34071D87FE3C05CB7E58C058C2F24CBA15F851D";
    private const string LegacyBuiltInFingerprintV42SystemTextJson10 = "52211FA06B025DB691737953F470E109DC4690A0E30FE6FBF33842A06AB2BD92";
    private const string LegacyBuiltInFingerprintV41SystemTextJson8 = "31E5D6F219CDC17B922AB42840D4684F0358D798090C4CFDAE9C58D49688BD88";
    private const string LegacyBuiltInFingerprintV41SystemTextJson10 = "88F4532CAB74BA2213EB71AAF64B63C7C054F71237F0E2FC8811EFD3C935FC71";
    private const string LegacyBuiltInFingerprintV40SystemTextJson8 = "945B03D0F99AD26126D1A3EDABE578B5AF0EA004EBBD554BD881B01D966821E9";
    private const string LegacyBuiltInFingerprintV40SystemTextJson10 = "43BD9445041E975A15D2D3EBCA0A2C23F5B10D9EFD45B661256BF1942545E407";
    private const string LegacyBuiltInFingerprintV39SystemTextJson8 = "85A699B8E3919A5335E77362ADA337B0A11E3E284A7449ED34110D49C2F7B3AA";
    private const string LegacyBuiltInFingerprintV39SystemTextJson10 = "3247A3066C67B1FEEECDCB8031E25C3754285A033076ACB6E5355CD0E1FB776D";
    private const string LegacyBuiltInFingerprintV38SystemTextJson8 = "A344B4BD23EB64B83341B89CF985635E54703DB6B66E74136A9992B7998A7D22";
    private const string LegacyBuiltInFingerprintV38SystemTextJson10 = "ED02F17C303957D8AFDB736423469F52805A76356590688F19E0958FD603B49F";
    private const string LegacyBuiltInFingerprintV37SystemTextJson8 = "586651C5B8E46872FF5EDADBAEF26915750DA497AD9D329607D04B7F72CFD1B7";
    private const string LegacyBuiltInFingerprintV37SystemTextJson10 = "8103F9F5D25EF7A6AFE0B108FAB4AC6C69448D64512174CE2B914ADFE491EB57";
    private const string LegacyBuiltInFingerprintV36SystemTextJson8 = "8EA19F0FE4815589D434D94D128D793BED7E8836AA952AC2C70EB1A590A3A21E";
    private const string LegacyBuiltInFingerprintV36SystemTextJson10 = "BAB7B384F7601E2168D040EACA286BBCBB12D2BD06366A1041E6879D9619626F";
    private const string LegacyBuiltInFingerprintV35SystemTextJson8 = "E092BF992EAC6FCE278953B91B579355530E8D97BAF66686D96C8F4491714103";
    private const string LegacyBuiltInFingerprintV35SystemTextJson10 = "CC40567C40BB2F4FB89C78BC2B9BFEFB75ADFDA525149E8E6256039D277D9B01";
    private const string LegacyBuiltInFingerprintV34R377SystemTextJson8 = "62CFBD935EB5C28326885ACE6F09C362BB16C3679C811AA15E31B34DDE672C3C";
    private const string LegacyBuiltInFingerprintV34R377SystemTextJson10 = "795E4B4E6D2CD751475A1692C75B8A2D1AE67ACBE631333C2B4AC22E02B604B4";
    private const string LegacyBuiltInFingerprintV34R356SystemTextJson8 = "013ED1B0ABC9FE81744525FF5CEDFFC7FAEC2E96DCA9062E6C1B7A7464CAE260";
    private const string LegacyBuiltInFingerprintV34R356SystemTextJson10 = "BD964B48D965796221B8FAD27642D5FFB0B3EF7C9554CEED87D4DC045E4334C3";
    private const string LegacyBuiltInFingerprintV34R355SystemTextJson8 = "D4841F5BBE9A4BE649085BD44C8C3C4B6DA4DE2B369B2DA116D247802D14951A";
    private const string LegacyBuiltInFingerprintV34R355SystemTextJson10 = "EE9018BC9E57721654E65910DF4C2AE922DFEBF9052D32DAF4CF5E7FEC9EBD40";
    private const string LegacyBuiltInFingerprintV33SystemTextJson8 = "4A2B63B8BDA77E4B9661B889C2D5756F607C1A2F08A5A2677E058300237E4F6E";
    private const string LegacyBuiltInFingerprintV33SystemTextJson10 = "B8DE0A316BE10C7FE774EA104E1FC9F176D792ADD66C91990E77F23F507884B2";
    private const string LegacyBuiltInFingerprintV32SystemTextJson8 = "182A70B2775281A1F36C5240811F736903B4CF4A8A08721B62A42D6E912CC538";
    private const string LegacyBuiltInFingerprintV32SystemTextJson10 = "8278F3476CC750BE252C4A8465BA9DDBBBF59AFD32016452AB2C39E1764964DC";
    private const string LegacyBuiltInFingerprintV31SystemTextJson8 = "35FDA53BD0B1CEA37F5723C490981C66EE8CFD2D5C6DC53417AC8715E6449568";
    private const string LegacyBuiltInFingerprintV31SystemTextJson10 = "E13B7169A425EFDBECA2DB74B5BB36E967E95DE629C00888033EB7351531AABC";
    private const string LegacyBuiltInFingerprintV30SystemTextJson8 = "971C849FEEA161D07B84019557E1D54D3F4BFF618E90DAD76855567BD22EAFC6";
    private const string LegacyBuiltInFingerprintV30SystemTextJson10 = "A1B8A93047FC54453B65BC74113953BBE70E8E5C2D53E610D82D1E1D4560363A";
    private const string LegacyBuiltInFingerprintV29SystemTextJson8 = "846E9DEBB0D376477BB1F21B3EC1F439EE049936F75403F888DFF6302EC85D97";
    private const string LegacyBuiltInFingerprintV29SystemTextJson10 = "0EADCDECECFBA5BB846ED91CEB6EED2BEBEC2F7CC9C5B50B0366E318E42B10CC";
    private const string LegacyBuiltInFingerprintV28R256SystemTextJson8 = "72F392B6CBD780F71138A57A05D3166F43E28E228C1E81A04FB3039C45EE18FE";
    private const string LegacyBuiltInFingerprintV28R256SystemTextJson10 = "2A97C934EA1AE7B15D8FDF7646D7D60A1C33BAB7298AE2B77A1D9663BC47DB8A";
    // Exact portable built-in fingerprints preserve known historical saves without
    // reconstructing withdrawn HAF-derived F-16 fuel-flow rows or guessing modded hashes.
    private const string LegacyBuiltInPortableFingerprintV69BeforeR606Ah64dMaximumGrossMass = "A9D5F9617441841027F5A42EBE56C56B02B11D312550F2FEC5BE88EAB1C9F299";
    private const string LegacyBuiltInPortableFingerprintV70BeforeR607Mi35mMaximumTakeoffMass = "650C6F3E18F683AC5628B7659E51B7124ADB9A2D2E3FD1CE12824C8C0B000EC5";
    private const string LegacyBuiltInPortableFingerprintV71BeforeR608Mi35mMaximumSpeed = "E9736FFD3AB0F1257F13573DFD46B7A8ACD4AFE688375AA330CFAA5740C8D364";
    private const string LegacyBuiltInPortableFingerprintV72BeforeR610Mi35mEmptyMass = "C67DF5BCB43DB1745294B9B28C3A82F2DB597816C9A3EB6B311588B747576DCF";
    private const string LegacyBuiltInPortableFingerprintV68BeforeR605Ka52MaximumTakeoffMass = "DC26FB8405F0F1B4308DEAA945A3E601C7D4E2C894B3D72FF0194132AF06E31A";
    private const string LegacyBuiltInPortableFingerprintV67BeforeR604F35AThrust = "F2DEBC540B5C892FDF078A8267E0FFC013F202C3E0C9C69A20CCA9E281AA896F";
    private const string LegacyBuiltInPortableFingerprintV66BeforeR603B52HSpeed = "7890B35A081295A7272205047DE4AAB5F79BE39BC24E5B7284B41A79E4EC8F3B";
    private const string LegacyBuiltInPortableFingerprintV64BeforeR600B1BAfterburnerBound = "DB5482ACD86ADCDEC8A631AD024EB3750312BA53001A5C0FEE594ED1ED0A19F9";
    private const string LegacyBuiltInPortableFingerprintV65BeforeR601Ac130uSourceSpeed = "6BF40FE0F053448E004E4A411E444CD5B501A8CFC06C64C364EC8FE3FCF62F43";
    private const string LegacyBuiltInPortableFingerprintV58BeforeR555F16FuelFlowWithdrawal = "5CDAEEE6906CB702C6DDFDDFB58CB2449B65C12702DBDCEE003A27B5BCAFFE7C";
    private const string LegacyBuiltInPortableFingerprintV57BeforeR531NonAfterburningAircraftProfiles = "6B4B49106E0E87A54DACBEA52D707F24D1F123C5640BDD42384417ADA6CB4803";
    private const string LegacyBuiltInPortableFingerprintV56BeforeR507Fa18MaximumTakeoffMass = "722F1B7FFDCE0FA53D8F609861F6A0FE183197E2737BB3F57EA088C68B71E634";
    private const string LegacyBuiltInPortableFingerprintV54BeforeR472PershingPublicRange = "A092DB0EFC632BEA2B4DD480556875802933E7DE4143D9389EFCFE25494A8989";
    private const string LegacyBuiltInPortableFingerprintV53BeforeR471PershingRange = "22D9F88A879B6D2157298E3CCDE06806D06536D48D3A88AEABA66719838352FB";
    private const string LegacyBuiltInPortableFingerprintV52BeforeR469PershingMotorData = "85B620ECAC66C36C8A765571E09AE2567889DF2C6F34EA750D1BAD810F2FC03E";
    private const string LegacyBuiltInFingerprintV27V28Ge129SystemTextJson8 = "CD55024BAE2EAAA8634D03E095D9353D01FE4E3B631674578816BCCADFE3A826";
    private const string LegacyBuiltInFingerprintV27V28Ge129SystemTextJson10 = "5C0F9F6448C3D92745514B78D8092CC7290A466F17B9AD5B6BF072CCEE05720E";
    private const string LegacyBuiltInFingerprintV26SystemTextJson8 = "3D756D16678414E23929D814F6D89B3A4E92777D68488D08AEF8EA14E68C1491";
    private const string LegacyBuiltInFingerprintV26SystemTextJson10 = "F7CFFD6D09C850DBE95DD939E78174649FD77A7FB721104800E418878CEC2337";
    private const string LegacyBuiltInFingerprintV25SystemTextJson8 = "8ADBCBBAC35C1108B64DD7334270FEBC44B211680906403299B7366263C4806B";
    private const string LegacyBuiltInFingerprintV25SystemTextJson10 = "77F2907B9E06170AABE3FFB69F6C86C57A6C2438A2265900E44BB0D958E45BDD";
    private const string LegacyBuiltInFingerprintV24SystemTextJson8 = "FD9CB2DA660A2E407AE28C545C0B929FE77B6370D5CFCEE39BADC107D531786A";
    private const string LegacyBuiltInFingerprintV24SystemTextJson10 = "652482E6E51B7DF71F497C60560FF9ADC764C65B38E2C69DE59282714C43E8BA";
    private const string LegacyBuiltInFingerprintV24Ah64dSystemTextJson8 = "EC7C25B1F7A006159668D0E457F1A31BB87BA2980EBBCFBB927CB71DACC3DA73";
    private const string LegacyBuiltInFingerprintV24Ah64dSystemTextJson10 = "AAA861ED1B88150974A606A0608B57D0D0C7035069EF42DEEF9346208DB92C4E";
    private const string LegacySu35SDataStatusBeforeR265 = "Maximum dry thrust and full-afterburner special-mode thrust published by UAC; engine altitude/speed lapse, installation losses, empty mass/area, and aerodynamic/control coefficients remain estimated; transonic drag increment 0.01844 is a legacy two-point estimate (not published) derived under the former exponential density approximation and is not validated under ISA density";
    private const string LegacySu35SReferenceConditionsBeforeR265 = "ROE Su-35: 25.3-t normal takeoff with stated 2×RVV-AE + 2×R-73E load; 34.5-t MTOW; 1,400 km/h at 200 m and Mach 2.25 at 11,000 m. UAC Su-35/Su-35S specification lists two 117S engines, maximum dry thrust 2×8,800 kgf = 172,597.04 N, and full-afterburner special mode 2×14,500 kgf = 284,392.85 N; the model preserves their ratio without rounding. UAC does not state the engine rating altitude, airspeed, installation losses, or thrust lapse, so these rated values anchor the configuration only; production altitude/speed thrust factors remain model estimates. SupersonicDragIncrementEstimate=0.01844 is a legacy force-balance estimate derived under the former exponential density approximation; it is not published aerodynamic data and has not been revalidated after switching the force model to ISA density. The source does not publish aerodynamic drag coefficients, so the same two speed anchors cannot serve as independent validation. Altitude intervals are linearly interpolated; endpoint hold outside the published interval is an explicit model assumption.";

    private SimulationContentCatalog(
        IEnumerable<UnitDefinition> units,
        IEnumerable<WeaponDefinition> weapons,
        IEnumerable<AirDefenseBatteryTemplate> batteries,
        IEnumerable<BattlefieldPreset> battlefields,
        IEnumerable<ModPackageIdentity> enabledMods,
        IEnumerable<UnitCostProfile>? unitPriceOverrides = null,
        IEnumerable<WeaponCostProfile>? weaponPriceOverrides = null,
        IEnumerable<LoadedModPackage>? loadedPackages = null)
    {
        UnitDefinition[] unitArray = units.ToArray();
        PowerProfileValidation.Validate(unitArray);
        UnitDefinition[] unitArrayBeforeR1081Agm114n5 = unitArray.Select(unit =>
            string.Equals(unit.Id, "ah64d", StringComparison.OrdinalIgnoreCase)
                ? unit with
                {
                    CompatibleWeaponIds = unit.CompatibleWeaponIds
                        .Where(weaponId => !string.Equals(weaponId, "agm114n5", StringComparison.OrdinalIgnoreCase))
                        .ToArray(),
                    Notes = "美国陆军列出的 AH-64D 作战任务最大速度为 145 kt（268.54 km/h）；未给出对应高度/测试质量条件。含 M230 30mm 链炮。AGM-114K2 与 AGM-114L-5 作为独立激光/毫米波型号提供手动挂载选择；默认挂载仍为泛型半主动激光 Hellfire。"
                }
                : unit).ToArray();
        UnitDefinition[] unitArrayBeforeR1079Agm114k2 = unitArrayBeforeR1081Agm114n5.Select(unit =>
            string.Equals(unit.Id, "ah64d", StringComparison.OrdinalIgnoreCase)
                ? unit with
                {
                    CompatibleWeaponIds = unit.CompatibleWeaponIds
                        .Where(weaponId => !string.Equals(weaponId, "agm114k2", StringComparison.OrdinalIgnoreCase))
                        .ToArray(),
                }
                : unit).ToArray();
        UnitDefinition[] unitArrayBeforeR1078Agm114l5 = unitArrayBeforeR1079Agm114k2.Select(unit =>
            string.Equals(unit.Id, "ah64d", StringComparison.OrdinalIgnoreCase)
                ? unit with
                {
                    CompatibleWeaponIds = unit.CompatibleWeaponIds
                        .Where(weaponId => !string.Equals(weaponId, "agm114l5", StringComparison.OrdinalIgnoreCase))
                        .ToArray(),
                    Notes = "美国陆军列出的 AH-64D 作战任务最大速度为 145 kt（268.54 km/h）；未给出对应高度/测试质量条件。含 M230 30mm 链炮。"
                }
                : unit).ToArray();
        // Build every older historical catalog from the R1078 pre-variant baseline. Otherwise
        // newly added weapons leak into older price/content/logistics fingerprints and make
        // previously valid saves and authored scenarios look incompatible.
        UnitDefinition[] unitArrayBeforeR1026Gbu38Gbu54 = unitArrayBeforeR1078Agm114l5.Select(unit =>
            string.Equals(unit.Id, "f15e", StringComparison.OrdinalIgnoreCase)
                ? unit with { SupportsLaserDesignation = false, LaserDesignationRangeKm = 0.0 }
                : unit).ToArray();
        WeaponDefinition[] currentWeaponArray = weapons.ToArray();
        WeaponDefinition[] currentWeaponArrayBeforeR1082F92StingerMass = currentWeaponArray
            .Select(weapon => string.Equals(weapon.Id, "f92_stinger", StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    CarriedMassKg = null,
                    CarriedMassDataStatus = "Unknown",
                    CarriedMassSourceUrl = string.Empty
                }
                : weapon)
            .ToArray();
        // Historical fingerprints must retain the pre-R1082 Stinger definition. Build
        // every older compatibility baseline from this source so adding this mass does
        // not silently invalidate older save/package identities.
        WeaponDefinition[] currentWeaponArrayBeforeR1081Agm114n5 = currentWeaponArrayBeforeR1082F92StingerMass
            .Where(weapon => !string.Equals(weapon.Id, "agm114n5", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        WeaponDefinition[] currentWeaponArrayBeforeR1079Agm114k2 = currentWeaponArrayBeforeR1081Agm114n5
            .Where(weapon => !string.Equals(weapon.Id, "agm114k2", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        WeaponDefinition[] currentWeaponArrayBeforeR1078Agm114l5 = currentWeaponArrayBeforeR1079Agm114k2
            .Where(weapon => !string.Equals(weapon.Id, "agm114l5", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        WeaponDefinition[] weaponArrayBeforeR1026Gbu38Gbu54 = currentWeaponArrayBeforeR1078Agm114l5
            .Where(weapon => !string.Equals(weapon.Id, "gbu38", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(weapon.Id, "gbu54", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        // Historical content and logistics fingerprints must represent the pre-R993
        // GAU-8/A ammunition mass, while the live catalog keeps the newly sourced value.
        WeaponDefinition[] weaponArray = RestorePreR993Gau8aCartridgeMass(weaponArrayBeforeR1026Gbu38Gbu54);
        AirDefenseBatteryTemplate[] batteryArray = batteries.ToArray();
        BattlefieldPreset[] battlefieldArray = battlefields.ToArray();
        ModPackageIdentity[] modArray = enabledMods.OrderBy(mod => mod.Id, StringComparer.OrdinalIgnoreCase).ToArray();
        UnitDefinition[] unitArrayBeforeR936AttackAircraftOpticalSensors =
            RestorePreR936AttackAircraftOpticalSensors(unitArrayBeforeR1026Gbu38Gbu54);
        UnitDefinition[] unitArrayBeforeR936AndR993A10Preset =
            RestorePreR993A10AmmunitionPreset(unitArrayBeforeR936AttackAircraftOpticalSensors);
        UnitDefinition[] unitArrayBeforeR924Su34ProfileUpdate = RestorePreR924Su34ProfileUpdate(
            unitArrayBeforeR936AndR993A10Preset);
        UnitDefinition[] unitArrayBeforeR894F15e = unitArrayBeforeR924Su34ProfileUpdate
            .Where(unit => !string.Equals(unit.Id, "f15e", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        UnitDefinition[] unitArrayBeforeR803DirectPower = RestorePreR803DirectPowerProfiles(unitArrayBeforeR894F15e);
		UnitDefinition[] unitArrayBeforeR791HelicopterLogistics = unitArrayBeforeR803DirectPower
			.Where(unit => !string.Equals(unit.Id, "ch47f", StringComparison.OrdinalIgnoreCase))
			.ToArray();
        UnitDefinition[] unitArrayBeforeR790CargoAircraft = unitArrayBeforeR791HelicopterLogistics
            .Where(unit => !string.Equals(unit.Id, "c130j30", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        bool canRestorePreR695PantsirRadarProfile = TryRestorePreR695PantsirRadarProfile(
            unitArrayBeforeR790CargoAircraft, out UnitDefinition[] unitArrayBeforeR695PantsirRadarProfile, out _);
        UnitDefinition[] unitArrayForLegacyFingerprintReconstruction = canRestorePreR695PantsirRadarProfile
            ? unitArrayBeforeR695PantsirRadarProfile
            : unitArrayBeforeR790CargoAircraft;
        bool canRestorePreR690AircraftRadarProfiles = TryRestorePreR690AircraftRadarProfiles(
            unitArrayForLegacyFingerprintReconstruction, out UnitDefinition[] unitArrayBeforeR690AircraftRadarProfiles, out _);
        UnitDefinition[] unitArrayBeforeR681TwsProfiles = unitArrayForLegacyFingerprintReconstruction;
        bool canRestorePreR681TwsProfiles = TryRestorePreR681TwsProfiles(
            unitArrayForLegacyFingerprintReconstruction, out unitArrayBeforeR681TwsProfiles, out _);
        bool canRestorePreR610Mi35mEmptyMass = TryRestorePreR610Mi35mEmptyMass(
            unitArrayForLegacyFingerprintReconstruction, out UnitDefinition[] unitArrayBeforeR610Mi35mEmptyMass, out _);
        UnitDefinition[] unitArrayBeforeR608Mi35mMaximumSpeed = unitArrayBeforeR610Mi35mEmptyMass;
        bool canRestorePreR608Mi35mMaximumSpeed = canRestorePreR610Mi35mEmptyMass
            && TryRestorePreR608Mi35mMaximumSpeed(
                unitArrayBeforeR610Mi35mEmptyMass, out unitArrayBeforeR608Mi35mMaximumSpeed, out _);
        UnitDefinition[] unitArrayBeforeR607Mi35mMaximumTakeoffMass = unitArrayBeforeR608Mi35mMaximumSpeed;
        bool canRestorePreR607Mi35mMaximumTakeoffMass = canRestorePreR608Mi35mMaximumSpeed
            && TryRestorePreR607Mi35mMaximumTakeoffMass(
                unitArrayBeforeR608Mi35mMaximumSpeed, out unitArrayBeforeR607Mi35mMaximumTakeoffMass, out _);
        UnitDefinition[] unitArrayBeforeR606Ah64dMaximumGrossMass = unitArrayBeforeR607Mi35mMaximumTakeoffMass;
        bool canRestorePreR606Ah64dMaximumGrossMass = canRestorePreR607Mi35mMaximumTakeoffMass
            && TryRestorePreR606Ah64dMaximumGrossMass(
                unitArrayBeforeR607Mi35mMaximumTakeoffMass, out unitArrayBeforeR606Ah64dMaximumGrossMass, out _);
        UnitDefinition[] unitArrayBeforeR605Ka52MaximumTakeoffMass = unitArrayBeforeR606Ah64dMaximumGrossMass;
        bool canRestorePreR605Ka52MaximumTakeoffMass = canRestorePreR606Ah64dMaximumGrossMass
            && TryRestorePreR605Ka52MaximumTakeoffMass(
                unitArrayBeforeR606Ah64dMaximumGrossMass, out unitArrayBeforeR605Ka52MaximumTakeoffMass, out _);
        UnitDefinition[] unitArrayBeforeR604F35AThrust = unitArrayBeforeR605Ka52MaximumTakeoffMass;
        bool canRestorePreR604F35AThrust = canRestorePreR605Ka52MaximumTakeoffMass
            && TryRestorePreR604F35AThrust(
                unitArrayBeforeR605Ka52MaximumTakeoffMass, out unitArrayBeforeR604F35AThrust, out _);
        UnitDefinition[] unitArrayBeforeR603B52HSpeed = unitArrayBeforeR604F35AThrust;
        bool canRestorePreR603B52HSpeed = canRestorePreR604F35AThrust
            && TryRestorePreR603B52HSpeed(
                unitArrayBeforeR604F35AThrust, out unitArrayBeforeR603B52HSpeed, out _);
        UnitDefinition[] unitArrayBeforeR601Ac130uSourceSpeed = unitArrayBeforeR603B52HSpeed;
        bool canRestorePreR601Ac130uSourceSpeed = canRestorePreR603B52HSpeed
            && TryRestorePreR601Ac130uSourceSpeed(
                unitArrayBeforeR603B52HSpeed, out unitArrayBeforeR601Ac130uSourceSpeed, out _);
        UnitDefinition[] unitArrayBeforeR600B1BAfterburnerBound = unitArrayBeforeR601Ac130uSourceSpeed;
        bool canRestorePreR600B1BAfterburnerBound = canRestorePreR601Ac130uSourceSpeed
            && TryRestorePreR600B1BAfterburnerBound(
                unitArrayBeforeR601Ac130uSourceSpeed, out unitArrayBeforeR600B1BAfterburnerBound, out _);
        UnitDefinition[] unitArrayBeforeR599E3SeaLevelThrust = unitArrayBeforeR600B1BAfterburnerBound;
        bool canRestorePreR599E3SeaLevelThrust = canRestorePreR600B1BAfterburnerBound
            && TryRestorePreR599E3SeaLevelThrust(
                unitArrayBeforeR600B1BAfterburnerBound, out unitArrayBeforeR599E3SeaLevelThrust, out _);
        bool canRestorePreR591MiG21BisData = TryRestorePreR591MiG21BisData(
            unitArrayBeforeR599E3SeaLevelThrust, out UnitDefinition[] unitArrayBeforeR591MiG21BisData, out _);
        bool canRestorePreR590MiG29Source = TryRestorePreR590MiG29Source(
            unitArrayBeforeR591MiG21BisData, out UnitDefinition[] unitArrayBeforeR590MiG29Source, out _);
        bool canRestorePreR558F15ExMaximumTakeoffMass = TryRestorePreR558F15ExMaximumTakeoffMass(
            unitArrayBeforeR590MiG29Source, out UnitDefinition[] unitArrayBeforeR558F15ExMaximumTakeoffMass, out _);
        bool canRestorePreR557MirageGLimits = TryRestorePreR557MirageGLimits(
            unitArrayBeforeR558F15ExMaximumTakeoffMass,
            out UnitDefinition[] unitArrayBeforeR557MirageGLimits, out _);
        bool canRestorePreR531NonAfterburningAircraftProfiles = TryRestorePreR531NonAfterburningAircraftProfiles(
            unitArrayBeforeR558F15ExMaximumTakeoffMass,
            out UnitDefinition[] unitArrayBeforeR531NonAfterburningAircraftProfiles, out _);
        bool canReconstructPreR591AircraftCatalog = canRestorePreR599E3SeaLevelThrust
            && canRestorePreR591MiG21BisData
            && canRestorePreR590MiG29Source;
        _canReconstructPreR531AircraftProfiles = canRestorePreR531NonAfterburningAircraftProfiles
            && canReconstructPreR591AircraftCatalog;
        UnitDefinition[] unitArrayBeforeR507Fa18MaximumTakeoffMass = unitArrayBeforeR531NonAfterburningAircraftProfiles;
        bool canRestorePreR507Fa18MaximumTakeoffMass = TryRestorePreR507Fa18MaximumTakeoffMass(
            unitArrayBeforeR531NonAfterburningAircraftProfiles,
            out unitArrayBeforeR507Fa18MaximumTakeoffMass, out _);
        UnitDefinition[] unitArrayBeforeR507 = canRestorePreR507Fa18MaximumTakeoffMass
            ? unitArrayBeforeR507Fa18MaximumTakeoffMass
            : unitArrayBeforeR531NonAfterburningAircraftProfiles;

        var unitMap = CreateUniqueMap(unitArray, unit => unit.Id, "单位");
        var weaponMap = CreateUniqueMap(currentWeaponArray, weapon => weapon.Id, "武器");
        Units = Array.AsReadOnly(unitArray);
        Weapons = Array.AsReadOnly(currentWeaponArray);
        BallisticMissiles = Array.AsReadOnly(currentWeaponArray.Where(weapon => weapon.Role == WeaponRole.Ballistic).ToArray());
        AirDefenseBatteryTemplates = Array.AsReadOnly(batteryArray);
        BattlefieldPresets = Array.AsReadOnly(battlefieldArray);
        EnabledMods = Array.AsReadOnly(modArray);
        var dependenciesByPackage = new Dictionary<string, IReadOnlyList<ModDependency>>(StringComparer.OrdinalIgnoreCase);
        var unitPriceOverrideOwners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var weaponPriceOverrideOwners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (LoadedModPackage package in loadedPackages ?? Array.Empty<LoadedModPackage>())
        {
            ModDependency[] dependencies = package.Manifest.Dependencies?.ToArray() ?? Array.Empty<ModDependency>();
            dependenciesByPackage.Add(package.Identity.Id, Array.AsReadOnly(dependencies));
            foreach (UnitCostProfile profile in package.UnitPriceOverrides)
            {
                if (profile is not null && !unitPriceOverrideOwners.TryAdd(profile.DefinitionId, package.Identity.Id))
                    throw new InvalidDataException($"多个启用模组重复为单位 {profile.DefinitionId} 提供价格所有权。");
            }
            foreach (WeaponCostProfile profile in package.WeaponPriceOverrides)
            {
                if (profile is not null && !weaponPriceOverrideOwners.TryAdd(profile.DefinitionId, package.Identity.Id))
                    throw new InvalidDataException($"多个启用模组重复为武器 {profile.DefinitionId} 提供价格所有权。");
            }
        }
        _enabledModDependenciesById = new ReadOnlyDictionary<string, IReadOnlyList<ModDependency>>(dependenciesByPackage);
        _unitPriceOverrideOwnersByDefinitionId = new ReadOnlyDictionary<string, string>(unitPriceOverrideOwners);
        _weaponPriceOverrideOwnersByDefinitionId = new ReadOnlyDictionary<string, string>(weaponPriceOverrideOwners);
        _unitsById = new ReadOnlyDictionary<string, UnitDefinition>(unitMap);
        _weaponsById = new ReadOnlyDictionary<string, WeaponDefinition>(weaponMap);
        LogisticsMaterialDefinition[] logisticsMaterials = LogisticsMaterialCatalog.Create(currentWeaponArray).ToArray();
        LogisticsMaterialDefinition[] r795LogisticsMaterials = LogisticsMaterialCatalog.Create(weaponArray,
            includePublicAmmunitionPackagingProfiles: false,
            includeOrdnanceStorageCompatibility: false).ToArray();
        LogisticsMaterialDefinition[] r796LogisticsMaterials = LogisticsMaterialCatalog.Create(weaponArray,
            includedPublicAmmunitionPackagingWeaponIds: new[] { "amraam" }).ToArray();
        _logisticsMaterialsById = new ReadOnlyDictionary<string, LogisticsMaterialDefinition>(
            CreateUniqueMap(logisticsMaterials, material => material.Id, "后勤物资"));
        LogisticsMaterials = Array.AsReadOnly(logisticsMaterials);
        LogisticsMaterialFingerprint = ComputeLogisticsMaterialFingerprint(logisticsMaterials);
        string[] publicAmmunitionPackagingIdsBeforeR1083 =
        [
            "amraam", "aim9x", "gau8a", "mim104c", "aim54c", "aim9l", "aim120d", "agm65b", "agm65f",
            "agm114l5", "agm114k2", "agm114n5", "f92_stinger"
        ];
        LegacyLogisticsMaterialFingerprintBeforeR794BulkFuel = ComputeLogisticsMaterialFingerprint(
            r795LogisticsMaterials.Where(material =>
                !string.Equals(material.Id, LogisticsMaterialCatalog.AviationFuelTenthKg, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(material.Id, LogisticsMaterialCatalog.EmptyAviationFuelDrum200L, StringComparison.OrdinalIgnoreCase)
                && !IsR795CountermeasureRepairMaterial(material.Id))
            .ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR795CountermeasureRepairSupply = ComputeLogisticsMaterialFingerprint(
            r795LogisticsMaterials.Where(material => !IsR795CountermeasureRepairMaterial(material.Id))
            .ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR796AmmunitionPackaging =
            ComputeLogisticsMaterialFingerprint(r795LogisticsMaterials);
        LegacyLogisticsMaterialFingerprintBeforeR797Aim9xPackaging =
            ComputeLogisticsMaterialFingerprint(r796LogisticsMaterials);
        LegacyLogisticsMaterialFingerprintBeforeR1026Gbu38Gbu54 = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(weaponArrayBeforeR1026Gbu38Gbu54,
                includedPublicAmmunitionPackagingWeaponIds: publicAmmunitionPackagingIdsBeforeR1083).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1065Mim104cPackaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArrayBeforeR1078Agm114l5,
                includedPublicAmmunitionPackagingWeaponIds: new[] { "amraam", "aim9x", "gau8a" }).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1072Aim54cPackaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArrayBeforeR1078Agm114l5,
                includedPublicAmmunitionPackagingWeaponIds: new[] { "amraam", "aim9x", "gau8a", "mim104c" }).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1073Aim9lPackaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArrayBeforeR1078Agm114l5,
                includedPublicAmmunitionPackagingWeaponIds: new[] { "amraam", "aim9x", "gau8a", "mim104c", "aim54c" }).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1074Aim120dPackaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArrayBeforeR1078Agm114l5,
                includedPublicAmmunitionPackagingWeaponIds: new[] { "amraam", "aim9x", "gau8a", "mim104c", "aim54c", "aim9l" }).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1075Agm65bPackaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArrayBeforeR1078Agm114l5,
                includedPublicAmmunitionPackagingWeaponIds: new[] { "amraam", "aim9x", "gau8a", "mim104c", "aim54c", "aim9l", "aim120d" }).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1076Agm65fPackaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArrayBeforeR1078Agm114l5,
                includedPublicAmmunitionPackagingWeaponIds: new[] { "amraam", "aim9x", "gau8a", "mim104c", "aim54c", "aim9l", "aim120d", "agm65b" }).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1078Agm114l5Packaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArrayBeforeR1078Agm114l5,
                includedPublicAmmunitionPackagingWeaponIds: publicAmmunitionPackagingIdsBeforeR1083).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1079Agm114k2Packaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArrayBeforeR1079Agm114k2,
                includedPublicAmmunitionPackagingWeaponIds: publicAmmunitionPackagingIdsBeforeR1083).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1081Agm114n5Packaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArrayBeforeR1081Agm114n5,
                includedPublicAmmunitionPackagingWeaponIds: publicAmmunitionPackagingIdsBeforeR1083).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1082F92StingerPackaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArrayBeforeR1082F92StingerMass,
                includedPublicAmmunitionPackagingWeaponIds: publicAmmunitionPackagingIdsBeforeR1083).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1083Aim7fPackaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArray,
                includedPublicAmmunitionPackagingWeaponIds: publicAmmunitionPackagingIdsBeforeR1083).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1086Agm65hPackaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArray,
                includedPublicAmmunitionPackagingWeaponIds: publicAmmunitionPackagingIdsBeforeR1083.Append("aim7f").ToArray()).ToArray());
        LegacyLogisticsMaterialFingerprintBeforeR1088Agm65dPackaging = ComputeLogisticsMaterialFingerprint(
            LogisticsMaterialCatalog.Create(currentWeaponArray,
                includedPublicAmmunitionPackagingWeaponIds: publicAmmunitionPackagingIdsBeforeR1083
                    .Append("aim7f").Append("agm65h").ToArray()).ToArray());
        ContentFingerprint = ComputeCurrentPortableFingerprint(
            unitArray, currentWeaponArray, batteryArray, battlefieldArray, modArray,
            includeR717LogisticsData: true);
        LegacyContentFingerprintBeforeR1082F92StingerMass = ComputeCurrentPortableFingerprint(
            unitArray, currentWeaponArrayBeforeR1082F92StingerMass, batteryArray, battlefieldArray, modArray,
            includeR717LogisticsData: true);
        LegacyContentFingerprintBeforeR1081Agm114n5 = ComputeCurrentPortableFingerprint(
            unitArrayBeforeR1081Agm114n5, currentWeaponArrayBeforeR1081Agm114n5,
            batteryArray, battlefieldArray, modArray, includeR717LogisticsData: true);
        LegacyContentFingerprintBeforeR1079Agm114k2 = ComputeCurrentPortableFingerprint(
            unitArrayBeforeR1079Agm114k2, currentWeaponArrayBeforeR1079Agm114k2,
            batteryArray, battlefieldArray, modArray, includeR717LogisticsData: true);
        LegacyContentFingerprintBeforeR1078Agm114l5 = ComputeCurrentPortableFingerprint(
            unitArrayBeforeR1078Agm114l5, currentWeaponArrayBeforeR1078Agm114l5,
            batteryArray, battlefieldArray, modArray, includeR717LogisticsData: true);
        LegacyContentFingerprintBeforeR1026Gbu38Gbu54 = ComputeCurrentPortableFingerprint(
            unitArrayBeforeR1026Gbu38Gbu54, weaponArrayBeforeR1026Gbu38Gbu54, batteryArray, battlefieldArray, modArray,
            includeR717LogisticsData: true);
        string legacyContentFingerprintBeforeR936 = modArray.Length == 0
            && unitPriceOverrides == null && weaponPriceOverrides == null
            ? ComputeCurrentPortableFingerprint(unitArrayBeforeR936AndR993A10Preset,
                weaponArray, batteryArray, battlefieldArray, modArray, includeR717LogisticsData: true)
            : string.Empty;
        LegacyContentFingerprintBeforeR924Su34ProfileUpdate = ComputeCurrentPortableFingerprint(
            unitArrayBeforeR924Su34ProfileUpdate, weaponArray, batteryArray,
            battlefieldArray, modArray, includeR717LogisticsData: true);
        LegacyContentFingerprintBeforeR894F15e = modArray.Length == 0
            || unitArrayBeforeR894F15e.Length != unitArray.Length
            ? ComputeCurrentPortableFingerprint(unitArrayBeforeR894F15e, weaponArray,
                batteryArray, battlefieldArray, modArray, includeR717LogisticsData: true)
            : string.Empty;
        LegacyContentFingerprintBeforeR803DirectPower = modArray.Length == 0
            ? ComputeCurrentPortableFingerprint(unitArrayBeforeR803DirectPower, weaponArray,
                batteryArray, battlefieldArray, modArray, includeR717LogisticsData: true)
            : string.Empty;
        LegacyContentFingerprintBeforeR791HelicopterLogistics = ComputeCurrentPortableFingerprint(
            unitArrayBeforeR791HelicopterLogistics, weaponArray, batteryArray, battlefieldArray, modArray,
            includeR717LogisticsData: true);
        LegacyContentFingerprintBeforeR790CargoAircraft = ComputeCurrentPortableFingerprint(
            unitArrayBeforeR790CargoAircraft, weaponArray, batteryArray, battlefieldArray, modArray,
            includeR717LogisticsData: true);
        UnitCosts = new UnitCostCatalog(unitArray, currentWeaponArray, ContentFingerprint,
            LegacyContentFingerprintBeforeR894F15e,
            LegacyContentFingerprintBeforeR791HelicopterLogistics,
            LegacyContentFingerprintBeforeR790CargoAircraft, unitPriceOverrides, weaponPriceOverrides,
            preserveBuiltInLegacyPolicyV5Fingerprint: modArray.Length == 0
                && unitPriceOverrides == null && weaponPriceOverrides == null,
            legacyContentFingerprintBeforeR936: legacyContentFingerprintBeforeR936,
            legacyContentFingerprintBeforeR1026Gbu38Gbu54: LegacyContentFingerprintBeforeR1026Gbu38Gbu54,
            legacyContentFingerprintBeforeR1082F92StingerMass: LegacyContentFingerprintBeforeR1082F92StingerMass,
            legacyContentFingerprintBeforeR1081Agm114n5: LegacyContentFingerprintBeforeR1081Agm114n5,
            legacyContentFingerprintBeforeR1079Agm114k2: LegacyContentFingerprintBeforeR1079Agm114k2,
            legacyContentFingerprintBeforeR1078Agm114l5: LegacyContentFingerprintBeforeR1078Agm114l5);
        UnitDefinition[] unitsBeforeR717Logistics = unitArrayBeforeR790CargoAircraft
            .Select(unit => unit with
            {
                MaximumCargoMassKg = 0.0,
                MaximumCargoMassDataStatus = null,
                MaximumCargoMassSourceUrl = null
            })
            .ToArray();
        LegacyContentFingerprintV80BeforeR717Logistics = ComputeCurrentPortableFingerprint(
            unitsBeforeR717Logistics, weaponArray, batteryArray, battlefieldArray, modArray);
        string? preR695PantsirFingerprint = canRestorePreR695PantsirRadarProfile
            ? ComputeCurrentPortableFingerprint(
                unitArrayBeforeR695PantsirRadarProfile, weaponArray, batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV78BeforeR695PantsirRadarProfile = preR695PantsirFingerprint is not null
            && (modArray.Length > 0
                || string.Equals(preR695PantsirFingerprint,
                    LegacyBuiltInPortableFingerprintV78BeforeR695PantsirRadarProfile,
                    StringComparison.OrdinalIgnoreCase))
            ? preR695PantsirFingerprint
            : null;
        string? preR690AircraftRadarFingerprint = canRestorePreR690AircraftRadarProfiles
            ? ComputeCurrentPortableFingerprint(
                unitArrayBeforeR690AircraftRadarProfiles, weaponArray, batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV76BeforeR690AircraftRadarProfiles = preR690AircraftRadarFingerprint is not null
            && (modArray.Length > 0
                || string.Equals(preR690AircraftRadarFingerprint,
                    LegacyBuiltInPortableFingerprintV76BeforeR690AircraftRadarProfiles,
                    StringComparison.OrdinalIgnoreCase))
            ? preR690AircraftRadarFingerprint
            : null;
        string? preR681Fingerprint = canRestorePreR681TwsProfiles
            ? ComputePortableFingerprint(unitArrayBeforeR681TwsProfiles, weaponArray, batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV75BeforeR681TwsProfiles = preR681Fingerprint is not null
            && (modArray.Length > 0
                || string.Equals(preR681Fingerprint, LegacyBuiltInPortableFingerprintV75BeforeR681TwsProfiles,
                    StringComparison.OrdinalIgnoreCase))
            ? preR681Fingerprint
            : null;
        LegacyContentFingerprintV72BeforeR610Mi35mEmptyMass = modArray.Length == 0
            && canRestorePreR610Mi35mEmptyMass
            && string.Equals(
                ComputePortableFingerprint(unitArrayBeforeR610Mi35mEmptyMass, weaponArray, batteryArray, battlefieldArray, modArray),
                LegacyBuiltInPortableFingerprintV72BeforeR610Mi35mEmptyMass,
                StringComparison.OrdinalIgnoreCase)
            ? LegacyBuiltInPortableFingerprintV72BeforeR610Mi35mEmptyMass
            : null;
        LegacyContentFingerprintV71BeforeR608Mi35mMaximumSpeed = modArray.Length == 0
            && canRestorePreR608Mi35mMaximumSpeed
            && string.Equals(
                ComputePortableFingerprint(unitArrayBeforeR608Mi35mMaximumSpeed, weaponArray, batteryArray, battlefieldArray, modArray),
                LegacyBuiltInPortableFingerprintV71BeforeR608Mi35mMaximumSpeed,
                StringComparison.OrdinalIgnoreCase)
            ? LegacyBuiltInPortableFingerprintV71BeforeR608Mi35mMaximumSpeed
            : null;
        LegacyContentFingerprintV70BeforeR607Mi35mMaximumTakeoffMass = modArray.Length == 0
            && canRestorePreR607Mi35mMaximumTakeoffMass
            && string.Equals(
                ComputePortableFingerprint(unitArrayBeforeR607Mi35mMaximumTakeoffMass, weaponArray, batteryArray, battlefieldArray, modArray),
                LegacyBuiltInPortableFingerprintV70BeforeR607Mi35mMaximumTakeoffMass,
                StringComparison.OrdinalIgnoreCase)
            ? LegacyBuiltInPortableFingerprintV70BeforeR607Mi35mMaximumTakeoffMass
            : null;
        LegacyContentFingerprintV69BeforeR606Ah64dMaximumGrossMass = modArray.Length == 0
            && canRestorePreR606Ah64dMaximumGrossMass
            && string.Equals(
                ComputePortableFingerprint(unitArrayBeforeR606Ah64dMaximumGrossMass, weaponArray, batteryArray, battlefieldArray, modArray),
                LegacyBuiltInPortableFingerprintV69BeforeR606Ah64dMaximumGrossMass,
                StringComparison.OrdinalIgnoreCase)
            ? LegacyBuiltInPortableFingerprintV69BeforeR606Ah64dMaximumGrossMass
            : null;
        LegacyContentFingerprintV68BeforeR605Ka52MaximumTakeoffMass = modArray.Length == 0
            && canRestorePreR605Ka52MaximumTakeoffMass
            && string.Equals(
                ComputePortableFingerprint(unitArrayBeforeR605Ka52MaximumTakeoffMass, weaponArray, batteryArray, battlefieldArray, modArray),
                LegacyBuiltInPortableFingerprintV68BeforeR605Ka52MaximumTakeoffMass,
                StringComparison.OrdinalIgnoreCase)
            ? LegacyBuiltInPortableFingerprintV68BeforeR605Ka52MaximumTakeoffMass
            : null;
        LegacyContentFingerprintV67BeforeR604F35AThrust = modArray.Length == 0
            && canRestorePreR604F35AThrust
            && string.Equals(
                ComputePortableFingerprint(unitArrayBeforeR604F35AThrust, weaponArray, batteryArray, battlefieldArray, modArray),
                LegacyBuiltInPortableFingerprintV67BeforeR604F35AThrust,
                StringComparison.OrdinalIgnoreCase)
            ? LegacyBuiltInPortableFingerprintV67BeforeR604F35AThrust
            : null;
        LegacyContentFingerprintV66BeforeR603B52HSpeed = modArray.Length == 0
            && canRestorePreR603B52HSpeed
            && string.Equals(
                ComputePortableFingerprint(unitArrayBeforeR603B52HSpeed, weaponArray, batteryArray, battlefieldArray, modArray),
                LegacyBuiltInPortableFingerprintV66BeforeR603B52HSpeed,
                StringComparison.OrdinalIgnoreCase)
            ? LegacyBuiltInPortableFingerprintV66BeforeR603B52HSpeed
            : null;
        LegacyContentFingerprintV65BeforeR601Ac130uSourceSpeed = modArray.Length == 0
            && canRestorePreR601Ac130uSourceSpeed
            && string.Equals(
                ComputePortableFingerprint(unitArrayBeforeR601Ac130uSourceSpeed, weaponArray, batteryArray, battlefieldArray, modArray),
                LegacyBuiltInPortableFingerprintV65BeforeR601Ac130uSourceSpeed,
                StringComparison.OrdinalIgnoreCase)
            ? LegacyBuiltInPortableFingerprintV65BeforeR601Ac130uSourceSpeed
            : null;
        LegacyContentFingerprintV64BeforeR600B1BAfterburnerBound = modArray.Length == 0
            && canRestorePreR600B1BAfterburnerBound
            && string.Equals(
                ComputePortableFingerprint(unitArrayBeforeR600B1BAfterburnerBound, weaponArray, batteryArray, battlefieldArray, modArray),
                LegacyBuiltInPortableFingerprintV64BeforeR600B1BAfterburnerBound,
                StringComparison.OrdinalIgnoreCase)
            ? LegacyBuiltInPortableFingerprintV64BeforeR600B1BAfterburnerBound
            : null;
        LegacyContentFingerprintV63BeforeR599E3SeaLevelThrust = modArray.Length == 0 && canRestorePreR599E3SeaLevelThrust
            ? ComputePortableFingerprint(unitArrayBeforeR599E3SeaLevelThrust, weaponArray, batteryArray, battlefieldArray, modArray)
            : null;
        LegacyRuntimeContentFingerprint = canReconstructPreR591AircraftCatalog
            ? ComputeFingerprint(unitArrayBeforeR507, weaponArray, batteryArray, battlefieldArray, modArray)
            : string.Empty;
        LegacyContentFingerprintV62BeforeR591MiG21BisData = modArray.Length == 0
            && canRestorePreR599E3SeaLevelThrust
            && canRestorePreR591MiG21BisData
            ? ComputePortableFingerprint(unitArrayBeforeR591MiG21BisData, weaponArray, batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV61BeforeR590MiG29Source = modArray.Length == 0
            && canRestorePreR599E3SeaLevelThrust
            && canRestorePreR591MiG21BisData
            && canRestorePreR590MiG29Source
            ? ComputePortableFingerprint(unitArrayBeforeR590MiG29Source, weaponArray, batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV60BeforeR558F15ExMaximumTakeoffMass = modArray.Length == 0
            && canReconstructPreR591AircraftCatalog
            && canRestorePreR558F15ExMaximumTakeoffMass
            ? ComputePortableFingerprint(unitArrayBeforeR558F15ExMaximumTakeoffMass,
                weaponArray, batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV59BeforeR557MirageGLimits = modArray.Length == 0
            && canReconstructPreR591AircraftCatalog
            && canRestorePreR558F15ExMaximumTakeoffMass
            && canRestorePreR557MirageGLimits
            ? ComputePortableFingerprint(unitArrayBeforeR557MirageGLimits, weaponArray, batteryArray, battlefieldArray, modArray)
            : null;
        // These exact fingerprints were captured from the last public-source catalog before r555.
        // The active F-16 fuel maps are withdrawn, so old snapshots cannot be rebuilt from current
        // definitions without restoring the withdrawn chart data. Keep only exact built-in aliases;
        // historical modded catalogs are deliberately not inferred from a changed base catalog.
        LegacyContentFingerprintV57BeforeR531NonAfterburningAircraftProfiles = modArray.Length == 0
            && canRestorePreR531NonAfterburningAircraftProfiles
            ? LegacyBuiltInPortableFingerprintV57BeforeR531NonAfterburningAircraftProfiles
            : null;
        LegacyContentFingerprintV56BeforeR507Fa18MaximumTakeoffMass = modArray.Length == 0
            && canRestorePreR531NonAfterburningAircraftProfiles
            && canRestorePreR507Fa18MaximumTakeoffMass
            ? LegacyBuiltInPortableFingerprintV56BeforeR507Fa18MaximumTakeoffMass
            : null;
        bool canRestorePreR472PershingPublicRange = TryRestorePreR472PershingPublicRange(
            weaponArray, out WeaponDefinition[] weaponArrayBeforeR472PershingPublicRange,
            out _);
        LegacyContentFingerprintV54BeforeR472PershingPublicRange = modArray.Length == 0
            && canRestorePreR472PershingPublicRange
            ? LegacyBuiltInPortableFingerprintV54BeforeR472PershingPublicRange
            : null;
        bool canRestorePreR471PershingRange = TryRestorePreR471PershingRange(
            weaponArray, out WeaponDefinition[] weaponArrayBeforeR471PershingRange,
            out string legacyV53UnavailableReason);
        LegacyContentFingerprintV53BeforeR471PershingRange = modArray.Length == 0
            && canRestorePreR471PershingRange
            ? LegacyBuiltInPortableFingerprintV53BeforeR471PershingRange
            : null;
        WeaponDefinition[] weaponArrayBeforeR469PershingMotorData = weaponArrayBeforeR471PershingRange;
        string legacyV49UnavailableReason = legacyV53UnavailableReason;
        bool canRestorePreR469PershingMotorData = canRestorePreR471PershingRange
            && TryRestorePreR469PershingMotorData(weaponArrayBeforeR471PershingRange,
                out weaponArrayBeforeR469PershingMotorData, out legacyV49UnavailableReason);
        LegacyContentFingerprintBeforeR469PershingMotorData = modArray.Length == 0
            && canRestorePreR469PershingMotorData
            ? LegacyBuiltInPortableFingerprintV52BeforeR469PershingMotorData
            : null;
        bool canRestorePreR450Df41Data = false;
        WeaponDefinition[] weaponArrayBeforeR450Df41Data = weaponArrayBeforeR469PershingMotorData;
        if (canRestorePreR469PershingMotorData)
        {
            canRestorePreR450Df41Data = TryRestorePreR450Df41Data(
                weaponArrayBeforeR469PershingMotorData, out weaponArrayBeforeR450Df41Data,
                out legacyV49UnavailableReason);
        }
        LegacyContentFingerprintV49BeforeR450Df41Data = canRestorePreR450Df41Data
            ? ComputeFingerprint(unitArrayBeforeR507, weaponArrayBeforeR450Df41Data,
                batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV49UnavailableReason = canRestorePreR450Df41Data
            ? null
            : legacyV49UnavailableReason;
        bool canRestorePreR449Df31Data = false;
        WeaponDefinition[] weaponArrayBeforeR449Df31Data = weaponArrayBeforeR450Df41Data;
        string legacyV48UnavailableReason = legacyV49UnavailableReason;
        if (canRestorePreR450Df41Data)
        {
            canRestorePreR449Df31Data = TryRestorePreR449Df31Data(
                weaponArrayBeforeR450Df41Data, out weaponArrayBeforeR449Df31Data,
                out legacyV48UnavailableReason);
        }
        LegacyContentFingerprintV48BeforeR449Df31Data = canRestorePreR449Df31Data
            ? ComputeFingerprint(unitArrayBeforeR507, weaponArrayBeforeR449Df31Data,
                batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV48UnavailableReason = canRestorePreR449Df31Data
            ? null
            : legacyV48UnavailableReason;
        bool canRestorePreR448Df26Data = false;
        WeaponDefinition[] weaponArrayBeforeR448Df26Data = weaponArrayBeforeR449Df31Data;
        string legacyV47UnavailableReason = legacyV48UnavailableReason;
        if (canRestorePreR449Df31Data)
        {
            canRestorePreR448Df26Data = TryRestorePreR448Df26Data(
                weaponArrayBeforeR449Df31Data, out weaponArrayBeforeR448Df26Data,
                out legacyV47UnavailableReason);
        }
        LegacyContentFingerprintV47BeforeR448Df26Data = canRestorePreR448Df26Data
            ? ComputeFingerprint(unitArrayBeforeR507, weaponArrayBeforeR448Df26Data,
                batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV47UnavailableReason = canRestorePreR448Df26Data
            ? null
            : legacyV47UnavailableReason;
        bool canRestorePreR446StrategicBallisticData = false;
        WeaponDefinition[] weaponArrayBeforeR446StrategicBallisticData = weaponArrayBeforeR448Df26Data;
        string legacyV46UnavailableReason = legacyV47UnavailableReason;
        if (canRestorePreR448Df26Data)
        {
            canRestorePreR446StrategicBallisticData = TryRestorePreR446StrategicBallisticData(
                weaponArrayBeforeR448Df26Data, out weaponArrayBeforeR446StrategicBallisticData,
                out legacyV46UnavailableReason);
        }
        LegacyContentFingerprintV46BeforeR446StrategicBallisticData = canRestorePreR446StrategicBallisticData
            ? ComputeFingerprint(unitArrayBeforeR507, weaponArrayBeforeR446StrategicBallisticData,
                batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV46UnavailableReason = canRestorePreR446StrategicBallisticData
            ? null
            : legacyV46UnavailableReason;
        WeaponDefinition[] weaponArrayBeforeR434Kh58LaunchEnvelope = weaponArrayBeforeR446StrategicBallisticData;
        string legacyV45UnavailableReason = canRestorePreR446StrategicBallisticData
            ? string.Empty
            : legacyV46UnavailableReason;
        bool canRestorePreR434Kh58LaunchEnvelope = TryRestorePreR434Kh58LaunchEnvelope(
            weaponArrayBeforeR446StrategicBallisticData, out weaponArrayBeforeR434Kh58LaunchEnvelope,
            out legacyV45UnavailableReason) && canRestorePreR446StrategicBallisticData;
        LegacyContentFingerprintV45BeforeR434Kh58LaunchEnvelope = canRestorePreR434Kh58LaunchEnvelope
            ? ComputeFingerprint(unitArrayBeforeR507, weaponArrayBeforeR434Kh58LaunchEnvelope,
                batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV45UnavailableReason = canRestorePreR434Kh58LaunchEnvelope
            ? null
            : (canRestorePreR446StrategicBallisticData
                ? legacyV45UnavailableReason
                : legacyV46UnavailableReason);
        bool canRestorePreR433Kh58UshkeData = TryRestorePreR433Kh58UshkeSourceData(
            unitArrayBeforeR507, weaponArrayBeforeR434Kh58LaunchEnvelope,
            out UnitDefinition[] unitArrayBeforeR433Kh58UshkeData,
            out WeaponDefinition[] weaponArrayBeforeR433Kh58UshkeData,
            out string legacyV44UnavailableReason);
        bool canRestorePreR433Catalog = canRestorePreR434Kh58LaunchEnvelope && canRestorePreR433Kh58UshkeData;
        LegacyContentFingerprintV44BeforeR433Kh58UshkeData = canRestorePreR433Catalog
            ? ComputeFingerprint(unitArrayBeforeR433Kh58UshkeData, weaponArrayBeforeR433Kh58UshkeData,
                batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV44UnavailableReason = canRestorePreR433Catalog
            ? null
            : (canRestorePreR434Kh58LaunchEnvelope ? legacyV44UnavailableReason : legacyV45UnavailableReason);
        bool canRestorePreR432R73eVariant = TryRestorePreR432R73eVariant(
            unitArrayBeforeR433Kh58UshkeData, weaponArrayBeforeR433Kh58UshkeData,
            out UnitDefinition[] unitArrayBeforeR432R73eVariant,
            out WeaponDefinition[] weaponArrayBeforeR432R73eVariant,
            out string legacyV43UnavailableReason);
        bool canRestorePreR432R73eCatalog = canRestorePreR433Catalog && canRestorePreR432R73eVariant;
        LegacyContentFingerprintV43BeforeR432R73eVariant = canRestorePreR432R73eCatalog
            ? ComputeFingerprint(unitArrayBeforeR432R73eVariant, weaponArrayBeforeR432R73eVariant,
                batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV43UnavailableReason = canRestorePreR432R73eCatalog
            ? null
            : (canRestorePreR433Catalog
                ? legacyV43UnavailableReason
                : (canRestorePreR434Kh58LaunchEnvelope ? legacyV44UnavailableReason : legacyV45UnavailableReason));
        bool canRestorePreR430Agm65VariantRows = TryRestorePreR430Agm65Variants(
            unitArrayBeforeR432R73eVariant, weaponArrayBeforeR432R73eVariant,
            out UnitDefinition[] unitArrayBeforeR430Agm65Variants,
            out WeaponDefinition[] weaponArrayBeforeR430Agm65Variants,
            out string legacyV42UnavailableReason);
        bool canRestorePreR430Agm65Variants = canRestorePreR432R73eCatalog
            && canRestorePreR430Agm65VariantRows;
        LegacyContentFingerprintV42BeforeR430Agm65Variants = canRestorePreR430Agm65Variants
            ? ComputeFingerprint(unitArrayBeforeR430Agm65Variants, weaponArrayBeforeR430Agm65Variants,
                batteryArray, battlefieldArray, modArray)
            : null;
        LegacyContentFingerprintV42UnavailableReason = canRestorePreR430Agm65Variants
            ? null
            : (canRestorePreR432R73eCatalog
                ? legacyV42UnavailableReason
                : (canRestorePreR433Catalog
                    ? legacyV43UnavailableReason
                    : (canRestorePreR434Kh58LaunchEnvelope ? legacyV44UnavailableReason : legacyV45UnavailableReason)));
        bool canRestorePreR429Aim9lCarriedMass = TryRestorePreR429Aim9lCarriedMass(
            weaponArrayBeforeR430Agm65Variants, out WeaponDefinition[] weaponArrayBeforeR429Aim9lCarriedMass);
        LegacyContentFingerprintV41BeforeR429Aim9lCarriedMass = canRestorePreR430Agm65Variants
            && canRestorePreR429Aim9lCarriedMass
            ? ComputeFingerprint(unitArrayBeforeR430Agm65Variants, weaponArrayBeforeR429Aim9lCarriedMass,
                batteryArray, battlefieldArray, modArray)
            : null;
        bool canRestorePreR426Aim120CarriedMasses = TryRestorePreR426Aim120CarriedMasses(
            weaponArrayBeforeR429Aim9lCarriedMass, out WeaponDefinition[] weaponArrayBeforeR426Aim120CarriedMasses);
        LegacyContentFingerprintV40BeforeR426Aim120CarriedMasses = canRestorePreR430Agm65Variants
            && canRestorePreR429Aim9lCarriedMass
            && canRestorePreR426Aim120CarriedMasses
            ? ComputeFingerprint(unitArrayBeforeR430Agm65Variants, weaponArrayBeforeR426Aim120CarriedMasses,
                batteryArray, battlefieldArray, modArray)
            : null;
        bool canRestorePreR424AirToAirCarriedMasses = TryRestorePreR424AirToAirCarriedMasses(
            weaponArrayBeforeR426Aim120CarriedMasses, out WeaponDefinition[] weaponArrayBeforeR424AirToAirCarriedMasses);
        LegacyContentFingerprintV39BeforeR424AirToAirCarriedMasses = canRestorePreR430Agm65Variants
            && canRestorePreR429Aim9lCarriedMass
            && canRestorePreR426Aim120CarriedMasses
            && canRestorePreR424AirToAirCarriedMasses
            ? ComputeFingerprint(unitArrayBeforeR430Agm65Variants, weaponArrayBeforeR424AirToAirCarriedMasses,
                batteryArray, battlefieldArray, modArray)
            : null;
        bool canRestorePreR423MeteorCarriedMass = TryRestorePreR423MeteorCarriedMass(
            weaponArrayBeforeR424AirToAirCarriedMasses, out WeaponDefinition[] weaponArrayBeforeR423MeteorCarriedMass);
        bool canRestoreOlderCatalogFingerprints = canRestorePreR430Agm65Variants
            && canRestorePreR429Aim9lCarriedMass
            && canRestorePreR426Aim120CarriedMasses
            && canRestorePreR424AirToAirCarriedMasses
            && canRestorePreR423MeteorCarriedMass;
        LegacyContentFingerprintV38BeforeR423MeteorCarriedMass = canRestoreOlderCatalogFingerprints
            ? ComputeFingerprint(unitArrayBeforeR430Agm65Variants, weaponArrayBeforeR423MeteorCarriedMass,
                batteryArray, battlefieldArray, modArray)
            : null;
        bool canRestorePreR382B52TakeoffRating = TryRestorePreR382B52TakeoffRating(
            unitArrayBeforeR430Agm65Variants, out UnitDefinition[] unitArrayBeforeR382B52TakeoffRating);
        LegacyContentFingerprintV37BeforeR382B52TakeoffRating = canRestoreOlderCatalogFingerprints
            && canRestorePreR382B52TakeoffRating
            ? ComputeFingerprint(unitArrayBeforeR382B52TakeoffRating,
                weaponArrayBeforeR423MeteorCarriedMass, batteryArray, battlefieldArray, modArray)
            : null;
        bool canRestorePreR381B52MissionPowerCorrection = TryRestorePreR381B52MissionPowerCorrection(
            unitArrayBeforeR382B52TakeoffRating, out UnitDefinition[] unitArrayBeforeR381B52MissionPowerCorrection);
        LegacyContentFingerprintV36BeforeR381B52MissionPowerCorrection = canRestoreOlderCatalogFingerprints
            && canRestorePreR381B52MissionPowerCorrection
            ? ComputeFingerprint(unitArrayBeforeR381B52MissionPowerCorrection,
                weaponArrayBeforeR423MeteorCarriedMass, batteryArray, battlefieldArray, modArray)
            : null;
        bool canRestorePreR380F14dLot19Profile = TryRestorePreR380F14dLot19Profile(
            unitArrayBeforeR381B52MissionPowerCorrection,
            out UnitDefinition[] unitArrayBeforeR380F14dLot19Profile);
        LegacyContentFingerprintV35BeforeR380F14dLot19Profile = canRestoreOlderCatalogFingerprints
            && canRestorePreR380F14dLot19Profile
            ? ComputeFingerprint(unitArrayBeforeR380F14dLot19Profile,
                weaponArrayBeforeR423MeteorCarriedMass, batteryArray, battlefieldArray, modArray)
            : null;
        bool canRestorePreR377B52StaticThrustCondition = TryRestorePreR377B52StaticThrustCondition(
            unitArrayBeforeR380F14dLot19Profile,
            out UnitDefinition[] unitArrayBeforeR377B52StaticThrustCondition);
        UnitDefinition[] legacyUnitArray = canRestorePreR377B52StaticThrustCondition
            ? unitArrayBeforeR377B52StaticThrustCondition
            : unitArrayBeforeR430Agm65Variants;
        LegacyContentFingerprintV34BeforeR377B52StaticThrustCondition = canRestoreOlderCatalogFingerprints
            && canRestorePreR377B52StaticThrustCondition
            ? ComputeFingerprint(unitArrayBeforeR377B52StaticThrustCondition,
                weaponArrayBeforeR423MeteorCarriedMass, batteryArray, battlefieldArray, modArray)
            : null;
        bool canRestorePreR356Mi28nmSource = TryRestorePreR356Mi28nmSourceCorrection(
            legacyUnitArray, out UnitDefinition[] unitArrayBeforeR356Mi28nmSourceCorrection);
        LegacyContentFingerprintV34BeforeR356Mi28nmSourceCorrection = canRestoreOlderCatalogFingerprints
            && canRestorePreR356Mi28nmSource
            ? ComputeFingerprint(unitArrayBeforeR356Mi28nmSourceCorrection,
                weaponArrayBeforeR423MeteorCarriedMass, batteryArray, battlefieldArray, modArray)
            : null;
        UnitDefinition[] unitsForPreR355Migration = canRestorePreR356Mi28nmSource
            ? unitArrayBeforeR356Mi28nmSourceCorrection
            : legacyUnitArray;
        bool canRestorePreR355Z10meSource = TryRestorePreR355Z10meSourceCorrection(
            unitsForPreR355Migration, out UnitDefinition[] unitArrayBeforeR355Z10meSourceCorrection);
        LegacyContentFingerprintV34BeforeR355Z10meSourceCorrection = canRestoreOlderCatalogFingerprints
            && canRestorePreR355Z10meSource
            ? ComputeFingerprint(unitArrayBeforeR355Z10meSourceCorrection,
                weaponArrayBeforeR423MeteorCarriedMass, batteryArray, battlefieldArray, modArray)
            : null;
        bool canRestorePreR352Mi24pRotorProfile = TryRestorePreR352Mi24pRotorPowerProfile(
            unitArrayBeforeR355Z10meSourceCorrection, out UnitDefinition[] unitArrayBeforeR352Mi24pRotorPowerProfile);
        LegacyContentFingerprintV33BeforeR352Mi24pRotorPowerProfile = canRestoreOlderCatalogFingerprints
            && canRestorePreR352Mi24pRotorProfile
            ? ComputeFingerprint(unitArrayBeforeR352Mi24pRotorPowerProfile,
                weaponArrayBeforeR423MeteorCarriedMass, batteryArray, battlefieldArray, modArray)
            : null;
        bool canRestorePreR351Mi24pCatalog = TryRestorePreR351Mi24pCannonCorrection(
            unitArrayBeforeR352Mi24pRotorPowerProfile, weaponArrayBeforeR423MeteorCarriedMass,
            out UnitDefinition[] unitArrayBeforeR351Mi24pCannonCorrection,
            out WeaponDefinition[] weaponArrayBeforeR351Mi24pCannonCorrection);
        LegacyContentFingerprintV32BeforeR351Mi24pCannonCorrection = canRestoreOlderCatalogFingerprints
            && canRestorePreR351Mi24pCatalog
            ? ComputeFingerprint(unitArrayBeforeR351Mi24pCannonCorrection,
                weaponArrayBeforeR351Mi24pCannonCorrection, batteryArray, battlefieldArray, modArray)
            : null;
        UnitDefinition[] unitArrayBeforeR268A10FuelCapacity = RestorePreR268A10FuelCapacity(
            unitArrayBeforeR351Mi24pCannonCorrection);
        LegacyContentFingerprintV31BeforeR268A10FuelCapacity = canRestoreOlderCatalogFingerprints
            ? ComputeFingerprint(
            unitArrayBeforeR268A10FuelCapacity, weaponArrayBeforeR351Mi24pCannonCorrection,
            batteryArray, battlefieldArray, modArray)
            : null;
        UnitDefinition[] unitArrayBeforeR265Su35FuelCapacity = RestorePreR265Su35FuelCapacity(unitArrayBeforeR268A10FuelCapacity);
        LegacyContentFingerprintV30BeforeR265Su35FuelCapacity = canRestoreOlderCatalogFingerprints
            ? ComputeFingerprint(
            unitArrayBeforeR265Su35FuelCapacity, weaponArrayBeforeR351Mi24pCannonCorrection,
            batteryArray, battlefieldArray, modArray)
            : null;
        WeaponDefinition[] weaponArrayBeforeR258Aim7fMetadata = RestorePreR258Aim7fPropulsionMetadata(
            weaponArrayBeforeR351Mi24pCannonCorrection);
        LegacyContentFingerprintV29BeforeR258Aim7fMetadata = canRestoreOlderCatalogFingerprints
            ? ComputeFingerprint(unitArrayBeforeR265Su35FuelCapacity, weaponArrayBeforeR258Aim7fMetadata,
                batteryArray, battlefieldArray, modArray)
            : null;
        WeaponDefinition[] weaponArrayBeforeR256PropulsionMetadata = RestorePreR256PropulsionMetadata(
            weaponArrayBeforeR351Mi24pCannonCorrection);
        LegacyContentFingerprintV28BeforeR256PropulsionMetadata = canRestoreOlderCatalogFingerprints
            ? ComputeFingerprint(unitArrayBeforeR265Su35FuelCapacity, weaponArrayBeforeR256PropulsionMetadata,
                batteryArray, battlefieldArray, modArray)
            : null;
        UnitDefinition[] unitArrayBeforeF16FuelFlowVariant = unitArrayBeforeR265Su35FuelCapacity
            .Where(unit => !string.Equals(unit.Id, "f16c_pw229", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(unit.Id, "f16c_ge129", StringComparison.OrdinalIgnoreCase)).ToArray();
        LegacyContentFingerprintV26BeforeF16FuelFlowVariant = canRestoreOlderCatalogFingerprints
            ? ComputeFingerprint(unitArrayBeforeF16FuelFlowVariant, weaponArrayBeforeR256PropulsionMetadata,
                batteryArray, battlefieldArray, modArray)
            : null;
        UnitDefinition[] unitArrayBeforeF16Ge129Variant = unitArrayBeforeR265Su35FuelCapacity
            .Where(unit => !string.Equals(unit.Id, "f16c_ge129", StringComparison.OrdinalIgnoreCase)).ToArray();
        LegacyContentFingerprintV27V28BeforeF16Ge129Variant = canRestoreOlderCatalogFingerprints
            ? ComputeFingerprint(unitArrayBeforeF16Ge129Variant, weaponArrayBeforeR256PropulsionMetadata,
                batteryArray, battlefieldArray, modArray)
            : null;

        UnitDefinition[] legacyA10Units = unitArrayBeforeF16FuelFlowVariant;
        UnitDefinition? updatedA10c = unitArrayBeforeF16FuelFlowVariant.SingleOrDefault(unit => string.Equals(unit.Id, "a10c", StringComparison.OrdinalIgnoreCase));
        if (updatedA10c?.AircraftConfig is { } updatedA10Config
            && updatedA10c.MaxSpeedKph == DataCatalog.A10cPublishedMaximumSpeedKph
            && string.Equals(updatedA10c.Notes, DataCatalog.A10cPublishedUnitNotes, StringComparison.Ordinal)
            && string.Equals(updatedA10c.PublicSourceUrl, DataCatalog.A10cFactSheetSource, StringComparison.Ordinal)
            && updatedA10Config.WingAreaM2 == DataCatalog.A10cFamilyWingAreaM2
            && updatedA10Config.MilitaryThrustNewton == DataCatalog.A10cPublishedMilitaryThrustNewton
            && string.Equals(updatedA10Config.DataStatus, DataCatalog.A10cFamilyGeometryDataStatus, StringComparison.Ordinal)
            && string.Equals(updatedA10Config.ReferenceSourceUrl, DataCatalog.A10cFamilyGeometrySourceUrl, StringComparison.Ordinal)
            && string.Equals(updatedA10Config.ReferenceConditions, DataCatalog.A10cFamilyGeometryConditions, StringComparison.Ordinal))
        {
            UnitDefinition previousA10c = updatedA10c with
            {
                // v25's U(...) row said 706, but the catalog's later A-10 override made 676 the effective saved value.
                MaxSpeedKph = 676.0,
                Notes = DataCatalog.LegacyA10cUnitNotes,
                PublicSourceUrl = DataCatalog.LegacyA10cUnitSourceUrl,
                AircraftConfig = updatedA10Config with
                {
                    WingAreaM2 = 47.0,
                    MilitaryThrustNewton = 80_650,
                    DataStatus = DataCatalog.LegacyA10cGeometryDataStatus,
                    ReferenceSourceUrl = DataCatalog.LegacyA10cGeometrySourceUrl,
                    ReferenceConditions = DataCatalog.LegacyA10cGeometryConditions
                }
            };
            legacyA10Units = unitArrayBeforeR265Su35FuelCapacity
                .Select(unit => ReferenceEquals(unit, updatedA10c) ? previousA10c : unit).ToArray();
            LegacyContentFingerprintV25BeforeA10PublishedDataReference = canRestoreOlderCatalogFingerprints
                ? ComputeFingerprint(
                legacyA10Units, weaponArrayBeforeR256PropulsionMetadata,
                batteryArray, battlefieldArray, modArray)
                : null;
        }

        LegacyContentFingerprintV24 = canRestoreOlderCatalogFingerprints
            ? ComputeFingerprint(legacyA10Units,
                weaponArrayBeforeR256PropulsionMetadata, batteryArray, battlefieldArray, modArray,
                legacyWeaponSchemaV24: true)
            : null;

        UnitDefinition? correctedAh64d = unitArrayBeforeR265Su35FuelCapacity
            .SingleOrDefault(unit => string.Equals(unit.Id, "ah64d", StringComparison.OrdinalIgnoreCase));
        if (correctedAh64d is not null
            && correctedAh64d.MaxSpeedKph == 268.54
            && string.Equals(correctedAh64d.Notes,
                "美国陆军列出的 AH-64D 作战任务最大速度为 145 kt（268.54 km/h）；未给出对应高度/测试质量条件。含 M230 30mm 链炮。",
                StringComparison.Ordinal)
            && string.Equals(correctedAh64d.PublicSourceUrl,
                "https://www.army.mil/article/137579/AH_64E_APACHE_ATTACK_HELICOPTER/",
                StringComparison.Ordinal))
        {
            UnitDefinition[] previousAh64dUnits = legacyA10Units.Select(unit =>
                ReferenceEquals(unit, correctedAh64d)
                    ? unit with
                    {
                        MaxSpeedKph = 293.0,
                        Notes = "攻击直升机，含 M230 30mm 链炮。",
                        PublicSourceUrl = "https://www.af.mil/About-Us/Fact-Sheets/"
                    }
                    : unit).ToArray();
            LegacyContentFingerprintV24BeforeAh64dSpeedCorrection = canRestoreOlderCatalogFingerprints
                ? ComputeFingerprint(previousAh64dUnits, weaponArrayBeforeR256PropulsionMetadata,
                    batteryArray, battlefieldArray, modArray, legacyWeaponSchemaV24: true)
                : null;
        }
    }

    private static SimulationContentCatalog CreateBuiltIn()
    {
        ModPackageLoader.ValidateBuiltInDefinitions();
        return new SimulationContentCatalog(
            DataCatalog.Units,
            DataCatalog.Weapons,
            DataCatalog.AirDefenseBatteryTemplates,
            DataCatalog.BattlefieldPresets,
            Array.Empty<ModPackageIdentity>());
    }

    internal static SimulationContentCatalog WithPackages(IReadOnlyList<LoadedModPackage> packages)
    {
        var unitDefinitions = DataCatalog.Units.ToList();
        var weaponDefinitions = DataCatalog.Weapons.ToList();
        foreach (LoadedModPackage package in packages)
        {
            unitDefinitions.AddRange(package.Units);
            weaponDefinitions.AddRange(package.Weapons);
        }
        UnitCostProfile[] unitPriceOverrides = packages.SelectMany(package => package.UnitPriceOverrides).ToArray();
        WeaponCostProfile[] weaponPriceOverrides = packages.SelectMany(package => package.WeaponPriceOverrides).ToArray();
        return new SimulationContentCatalog(
            unitDefinitions,
            weaponDefinitions,
            DataCatalog.AirDefenseBatteryTemplates,
            DataCatalog.BattlefieldPresets,
            packages.Select(package => package.Identity), unitPriceOverrides, weaponPriceOverrides, packages);
    }

    internal bool TryGetEnabledModDependencies(string modId, out IReadOnlyList<ModDependency> dependencies)
    {
        if (!string.IsNullOrWhiteSpace(modId)
            && _enabledModDependenciesById.TryGetValue(modId, out dependencies!))
            return true;

        dependencies = Array.Empty<ModDependency>();
        return false;
    }

    internal bool TryGetUnitPriceOverrideOwner(string definitionId, out string packageId) =>
        _unitPriceOverrideOwnersByDefinitionId.TryGetValue(definitionId ?? string.Empty, out packageId!);

    internal bool TryGetWeaponPriceOverrideOwner(string definitionId, out string packageId) =>
        _weaponPriceOverrideOwnersByDefinitionId.TryGetValue(definitionId ?? string.Empty, out packageId!);

    /// <summary>
    /// Fingerprints only definitions reachable from a scenario's allowed/referenced units and
    /// weapons. Runtime saves keep using the complete catalog identity; portable scenario packages
    /// use this scoped identity alongside their exact mod dependency closure.
    /// </summary>
    internal bool TryComputeScenarioDefinitionFingerprint(IEnumerable<string> unitDefinitionIds,
        IEnumerable<string> weaponDefinitionIds, IEnumerable<string> allowedUnitDefinitionIds,
        out string fingerprint, out string reason)
    {
        fingerprint = string.Empty;
        string[] unitIds = (unitDefinitionIds ?? Array.Empty<string>())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
            .ThenBy(id => id, StringComparer.Ordinal)
            .ToArray();
        string[] weaponIds = (weaponDefinitionIds ?? Array.Empty<string>())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
            .ThenBy(id => id, StringComparer.Ordinal)
            .ToArray();
        var scenarioUnits = new UnitDefinition[unitIds.Length];
        for (int index = 0; index < unitIds.Length; index++)
        {
            if (!_unitsById.TryGetValue(unitIds[index], out UnitDefinition? definition) || definition is null)
            {
                reason = $"预算关包引用的单位定义不存在于当前目录：{unitIds[index]}。";
                return false;
            }
            scenarioUnits[index] = definition;
        }
        var scenarioWeapons = new WeaponDefinition[weaponIds.Length];
        for (int index = 0; index < weaponIds.Length; index++)
        {
            if (!_weaponsById.TryGetValue(weaponIds[index], out WeaponDefinition? definition) || definition is null)
            {
                reason = $"预算关包引用的武器定义不存在于当前目录：{weaponIds[index]}。";
                return false;
            }
            scenarioWeapons[index] = definition;
        }

        var allowedUnitIds = new HashSet<string>((allowedUnitDefinitionIds ?? Array.Empty<string>())
            .Where(id => !string.IsNullOrWhiteSpace(id)), StringComparer.OrdinalIgnoreCase);
        AirDefenseBatteryTemplate[] reachableBatteries = AirDefenseBatteryTemplates
            .Where(battery => battery.Components.All(component => allowedUnitIds.Contains(component.UnitDefinitionId)))
            .OrderBy(battery => battery.Id, StringComparer.OrdinalIgnoreCase)
            .ThenBy(battery => battery.Id, StringComparer.Ordinal)
            .ToArray();
        fingerprint = ComputeCurrentPortableFingerprint(
            scenarioUnits, scenarioWeapons, reachableBatteries, Array.Empty<BattlefieldPreset>(),
            Array.Empty<ModPackageIdentity>(), includeR717LogisticsData: true);
        reason = string.Empty;
        return true;
    }

    public bool TryGetUnit(string id, out UnitDefinition unit)
    {
        if (!string.IsNullOrWhiteSpace(id) && _unitsById.TryGetValue(id, out unit!))
            return true;

        // Keep the historic built-in save alias without allowing it to shadow a mod ID.
        if (!string.IsNullOrWhiteSpace(id) && DataCatalog.TryGetUnit(id, out unit!))
            return true;

        unit = null!;
        return false;
    }

    public UnitDefinition GetUnit(string id) => TryGetUnit(id, out UnitDefinition unit)
        ? unit
        : throw new KeyNotFoundException($"当前资料库找不到单位型号：{id}");

    public bool TryGetWeapon(string id, out WeaponDefinition weapon)
    {
        if (!string.IsNullOrWhiteSpace(id) && _weaponsById.TryGetValue(id, out weapon!))
            return true;
        weapon = null!;
        return false;
    }

    public bool TryGetLogisticsMaterial(string id, out LogisticsMaterialDefinition material)
    {
        if (!string.IsNullOrWhiteSpace(id) && _logisticsMaterialsById.TryGetValue(id, out material!))
            return true;

        material = null!;
        return false;
    }

    public WeaponDefinition GetWeapon(string id) => _weaponsById[id];

    public static readonly string[] CountryFilterCategories = new[] { "全部国家", "中国", "美国", "俄/苏", "欧洲/北约", "其他" };
    public static readonly string[] EraFilterCategories = new[] { "全部时代", "早期冷战(~1975)", "冷战高峰(1976-1990)", "现代精确(1991-2010)", "隐身当代(2011+)" };

    public static int ExtractServiceStartYear(string? servicePeriod)
    {
        if (string.IsNullOrWhiteSpace(servicePeriod)) return 1990;
        var match = System.Text.RegularExpressions.Regex.Match(servicePeriod, @"\b(19\d{2}|20\d{2})\b");
        if (match.Success && int.TryParse(match.Value, out int year))
        {
            return year;
        }
        return 1990;
    }

    public static bool MatchCountry(string? unitCountry, string? category)
    {
        if (string.IsNullOrWhiteSpace(category) || category == "全部国家" || category == "全部") return true;
        string country = unitCountry ?? string.Empty;
        if (category is "中国" or "中")
            return country.Contains("中国") || country.Contains("中");
        if (category is "美国" or "美")
            return country.Contains("美国") || country.Contains("美");
        if (category is "俄罗斯" or "苏联" or "俄/苏" or "俄罗斯/苏联")
            return country.Contains("俄") || country.Contains("苏");
        if (category is "欧洲" or "欧洲/北约" or "北约")
            return country.Contains("英") || country.Contains("法") || country.Contains("德") || country.Contains("意") || country.Contains("瑞典") || country.Contains("欧");
        if (category is "其他")
            return !MatchCountry(unitCountry, "中国") && !MatchCountry(unitCountry, "美国") && !MatchCountry(unitCountry, "俄/苏") && !MatchCountry(unitCountry, "欧洲/北约");
        return country.Contains(category, StringComparison.OrdinalIgnoreCase);
    }

    public static bool MatchEra(int startYear, int eraCategory)
    {
        return eraCategory switch
        {
            1 => startYear <= 1975,
            2 => startYear >= 1976 && startYear <= 1990,
            3 => startYear >= 1991 && startYear <= 2010,
            4 => startYear >= 2011,
            _ => true
        };
    }

    public IReadOnlyList<UnitDefinition> GetDeployableUnits(UnitKind? kind = null) =>
        GetDeployableUnits(kind, null, 0, null);

    public IReadOnlyList<UnitDefinition> GetDeployableUnits(
        UnitKind? kind,
        string? countryCategory,
        int eraCategory = 0,
        string? searchKeyword = null) => Units
        .Where(definition => definition.Kind != UnitKind.MrbmLauncher
            && (!kind.HasValue || definition.Kind == kind.Value)
            && MatchCountry(definition.Country, countryCategory)
            && MatchEra(ExtractServiceStartYear(definition.ServicePeriod), eraCategory)
            && (string.IsNullOrWhiteSpace(searchKeyword)
                || definition.Name.Contains(searchKeyword, StringComparison.OrdinalIgnoreCase)
                || definition.Country.Contains(searchKeyword, StringComparison.OrdinalIgnoreCase)
                || definition.Id.Contains(searchKeyword, StringComparison.OrdinalIgnoreCase)))
        .OrderBy(definition => DataCatalog.DisplayKind(definition.Kind), StringComparer.Ordinal)
        .ThenBy(definition => definition.Name, StringComparer.Ordinal)
        .ToArray();

    public IReadOnlyList<LoadoutPreset> GetLoadoutPresets(UnitDefinition definition)
    {
        if (definition is null || definition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
            return Array.Empty<LoadoutPreset>();

        var presets = new List<LoadoutPreset>
        {
            new("default", "默认挂载", "该型号目录的默认公开游戏化挂载。", definition.DefaultLoadout)
        };
        foreach (LoadoutPreset preset in definition.AvailableLoadoutPresets)
        {
            if (!string.IsNullOrWhiteSpace(preset.Id)
                && !presets.Any(existing => string.Equals(existing.Id, preset.Id, StringComparison.OrdinalIgnoreCase)))
                presets.Add(preset);
        }

        AddGeneratedPresetIfUseful(presets, definition, "multirole", "多功能", "按兼容武器生成的保守多用途方案。", WeaponRole.AirToAir, WeaponRole.AirToGround);
        AddGeneratedPresetIfUseful(presets, definition, "air_to_air", "对空", "按公开兼容武器生成的对空方案。", WeaponRole.AirToAir);
        AddGeneratedPresetIfUseful(presets, definition, "air_to_ground", "对地", "按公开兼容武器生成的对地方案。", WeaponRole.AirToGround);
        AddGeneratedPresetIfUseful(presets, definition, "sead", "SEAD", "按公开兼容反辐射武器生成的防空压制方案。", WeaponRole.AntiRadiation);
        bool supportsEwPod = definition.CompatibleWeaponIds.Any(id => TryGetWeapon(id, out WeaponDefinition weapon)
            && weapon.Role == WeaponRole.ElectronicWarfarePod);
        if (definition.HasEcm || definition.EffectiveElectronicWarfareFunctions != ElectronicWarfareFunction.None || supportsEwPod)
        {
            string ewDescription = definition.HasEcm && !supportsEwPod
                ? "使用内置电子自卫，保留自卫与压制挂载。" : "保留兼容吊舱、自卫与压制挂载。";
            AddGeneratedPresetIfUseful(presets, definition, "electronic_warfare", "电子战", ewDescription, WeaponRole.ElectronicWarfarePod, WeaponRole.AntiRadiation, WeaponRole.AirToAir);
            if (!presets.Any(preset => string.Equals(preset.Id, "electronic_warfare", StringComparison.OrdinalIgnoreCase)))
                presets.Add(new LoadoutPreset("electronic_warfare", "电子战", "使用机载内置电子战/通信压制任务设备；不额外挂载虚构武器。", Array.Empty<LoadoutEntry>()));
        }
        return presets.AsReadOnly();
    }

    private void AddGeneratedPresetIfUseful(List<LoadoutPreset> presets, UnitDefinition definition, string id,
        string name, string description, params WeaponRole[] roles)
    {
        if (presets.Any(preset => string.Equals(preset.Id, id, StringComparison.OrdinalIgnoreCase)))
            return;

        var entries = new List<LoadoutEntry>();
        int remainingStores = Math.Max(0, definition.Hardpoints);
        foreach (string weaponId in definition.CompatibleWeaponIds)
        {
            if (!TryGetWeapon(weaponId, out WeaponDefinition weapon))
                continue;
            if (weapon.Role == WeaponRole.Gun)
            {
                int rounds = definition.DefaultLoadout.FirstOrDefault(entry => string.Equals(entry.WeaponId, weapon.Id, StringComparison.OrdinalIgnoreCase))?.Count ?? 0;
                if (rounds > 0)
                    entries.Add(new LoadoutEntry(weapon.Id, rounds));
                continue;
            }
            if (!roles.Contains(weapon.Role) || remainingStores <= 0)
                continue;
            int catalogueCount = definition.DefaultLoadout.FirstOrDefault(entry => string.Equals(entry.WeaponId, weapon.Id, StringComparison.OrdinalIgnoreCase))?.Count ?? 2;
            int count = Math.Clamp(catalogueCount, 1, remainingStores);
            entries.Add(new LoadoutEntry(weapon.Id, count));
            remainingStores -= count;
        }
        if (entries.Any(entry => TryGetWeapon(entry.WeaponId, out WeaponDefinition weapon) && weapon.Role != WeaponRole.Gun))
            presets.Add(new LoadoutPreset(id, name, description, entries.AsReadOnly()));
    }

    public bool MatchesSavedContent(string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return MatchesSavedMods(savedMods)
            && (string.Equals(ContentFingerprint, fingerprint, StringComparison.OrdinalIgnoreCase)
                || string.Equals(LegacyContentFingerprintBeforeR803DirectPower,
                    fingerprint, StringComparison.OrdinalIgnoreCase)
                || string.Equals(LegacyContentFingerprintBeforeR791HelicopterLogistics,
                    fingerprint, StringComparison.OrdinalIgnoreCase)
                || string.Equals(LegacyContentFingerprintBeforeR790CargoAircraft,
                    fingerprint, StringComparison.OrdinalIgnoreCase));
    }

    public bool MatchesCurrentSavedContent(string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return (string.Equals(ContentFingerprint, fingerprint, StringComparison.OrdinalIgnoreCase)
                || string.Equals(LegacyContentFingerprintBeforeR1082F92StingerMass,
                    fingerprint, StringComparison.OrdinalIgnoreCase)
                || string.Equals(LegacyContentFingerprintBeforeR1081Agm114n5,
                    fingerprint, StringComparison.OrdinalIgnoreCase)
                || string.Equals(LegacyContentFingerprintBeforeR1079Agm114k2,
                    fingerprint, StringComparison.OrdinalIgnoreCase)
                || string.Equals(LegacyContentFingerprintBeforeR1078Agm114l5,
                    fingerprint, StringComparison.OrdinalIgnoreCase)
                || string.Equals(LegacyContentFingerprintBeforeR1026Gbu38Gbu54,
                    fingerprint, StringComparison.OrdinalIgnoreCase)
                || !string.IsNullOrWhiteSpace(LegacyContentFingerprintBeforeR924Su34ProfileUpdate)
                && string.Equals(LegacyContentFingerprintBeforeR924Su34ProfileUpdate,
                    fingerprint, StringComparison.OrdinalIgnoreCase)
                || !string.IsNullOrWhiteSpace(LegacyContentFingerprintBeforeR894F15e)
                && string.Equals(LegacyContentFingerprintBeforeR894F15e,
                    fingerprint, StringComparison.OrdinalIgnoreCase))
            && MatchesSavedMods(savedMods);
    }

    /// <summary>Matches a newly-versioned save against this exact content identity, without legacy fingerprint fallbacks.</summary>
    public bool MatchesExactSavedContent(string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return string.Equals(ContentFingerprint, fingerprint, StringComparison.OrdinalIgnoreCase)
            && MatchesSavedMods(savedMods);
    }

    public bool MatchesLegacySavedContentBeforeR803DirectPower(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return string.Equals(LegacyContentFingerprintBeforeR803DirectPower,
                fingerprint, StringComparison.OrdinalIgnoreCase)
            && MatchesSavedMods(savedMods);
    }

    public bool MatchesLegacySavedContentBeforeR791HelicopterLogistics(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return string.Equals(LegacyContentFingerprintBeforeR791HelicopterLogistics,
                fingerprint, StringComparison.OrdinalIgnoreCase)
            && MatchesSavedMods(savedMods);
    }

    public bool MatchesLegacySavedContentBeforeR790CargoAircraft(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return string.Equals(LegacyContentFingerprintBeforeR790CargoAircraft,
                fingerprint, StringComparison.OrdinalIgnoreCase)
            && MatchesSavedMods(savedMods);
    }

    public bool MatchesLegacySavedContentV80BeforeR717Logistics(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return string.Equals(LegacyContentFingerprintV80BeforeR717Logistics,
                fingerprint, StringComparison.OrdinalIgnoreCase)
            && MatchesSavedMods(savedMods);
    }

    public bool MatchesLegacySavedContentV75BeforeR681TwsProfiles(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV75BeforeR681TwsProfiles is { } legacyFingerprint
            && string.Equals(legacyFingerprint, fingerprint, StringComparison.OrdinalIgnoreCase)
            && MatchesSavedMods(savedMods);
    }

    public bool MatchesLegacySavedContentV78BeforeR695PantsirRadarProfile(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV78BeforeR695PantsirRadarProfile is { } legacyFingerprint
            && string.Equals(legacyFingerprint, fingerprint, StringComparison.OrdinalIgnoreCase)
            && MatchesSavedMods(savedMods);
    }

    public bool MatchesLegacySavedContentV76BeforeR690AircraftRadarProfiles(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV76BeforeR690AircraftRadarProfiles is { } legacyFingerprint
            && string.Equals(legacyFingerprint, fingerprint, StringComparison.OrdinalIgnoreCase)
            && MatchesSavedMods(savedMods);
    }

    public bool MatchesLegacySavedContentV67BeforeR604F35AThrust(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV67BeforeR604F35AThrust,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV68BeforeR605Ka52MaximumTakeoffMass(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV68BeforeR605Ka52MaximumTakeoffMass,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV69BeforeR606Ah64dMaximumGrossMass(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV69BeforeR606Ah64dMaximumGrossMass,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV70BeforeR607Mi35mMaximumTakeoffMass(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV70BeforeR607Mi35mMaximumTakeoffMass,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV71BeforeR608Mi35mMaximumSpeed(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV71BeforeR608Mi35mMaximumSpeed,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV72BeforeR610Mi35mEmptyMass(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV72BeforeR610Mi35mEmptyMass,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV66BeforeR603B52HSpeed(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV66BeforeR603B52HSpeed,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV65BeforeR601Ac130uSourceSpeed(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV65BeforeR601Ac130uSourceSpeed,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV64BeforeR600B1BAfterburnerBound(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV64BeforeR600B1BAfterburnerBound,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV63BeforeR599E3SeaLevelThrust(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return MatchesLegacyPortableSavedContent(
            LegacyContentFingerprintV63BeforeR599E3SeaLevelThrust, fingerprint, savedMods);
    }

    public bool MatchesLegacySavedContentV62BeforeR591MiG21BisData(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV62BeforeR591MiG21BisData,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV61BeforeR590MiG29Source(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV61BeforeR590MiG29Source,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV57BeforeR531NonAfterburningAircraftProfiles(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return MatchesLegacyPortableSavedContent(
            LegacyContentFingerprintV57BeforeR531NonAfterburningAircraftProfiles, fingerprint, savedMods);
    }

    public bool MatchesLegacySavedContentV59BeforeR557MirageGLimits(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV59BeforeR557MirageGLimits,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV60BeforeR558F15ExMaximumTakeoffMass(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyContentFingerprintV60BeforeR558F15ExMaximumTakeoffMass,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV58BeforeR555F16FuelFlowWithdrawal(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        bool builtInOnlySave = EnabledMods.Count == 0
            && (savedMods is null || !savedMods.Any());
        return builtInOnlySave
            && string.Equals(LegacyBuiltInPortableFingerprintV58BeforeR555F16FuelFlowWithdrawal,
                fingerprint, StringComparison.OrdinalIgnoreCase);
    }

    public bool MatchesLegacySavedContentV56BeforeR507Fa18MaximumTakeoffMass(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return MatchesLegacyPortableSavedContent(
            LegacyContentFingerprintV56BeforeR507Fa18MaximumTakeoffMass, fingerprint, savedMods);
    }

    public bool MatchesLegacySavedContentV54BeforeR472PershingPublicRange(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return MatchesLegacyPortableSavedContent(
            LegacyContentFingerprintV54BeforeR472PershingPublicRange, fingerprint, savedMods);
    }

    public bool MatchesLegacySavedContentV53AfterPershingDataUpdates(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return MatchesLegacyPortableSavedContent(
                LegacyContentFingerprintV53BeforeR471PershingRange, fingerprint, savedMods)
            || MatchesLegacyPortableSavedContent(
                LegacyContentFingerprintBeforeR469PershingMotorData, fingerprint, savedMods);
    }

    public bool MatchesLegacySavedContentV52BeforeR469PershingMotorData(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return MatchesLegacyPortableSavedContent(
            LegacyContentFingerprintBeforeR469PershingMotorData, fingerprint, savedMods);
    }

    public bool MatchesLegacySavedContentV50OrV51(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return MatchesLegacySavedContent(
            LegacyRuntimeContentFingerprint,
            fingerprint,
            savedMods,
            LegacyBuiltInFingerprintV50V51SystemTextJson8,
            LegacyBuiltInFingerprintV50V51SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV49BeforeR450Df41Data(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV49BeforeR450Df41Data is { } previousDf41DataFingerprint
            && MatchesLegacySavedContent(previousDf41DataFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV49SystemTextJson8, LegacyBuiltInFingerprintV49SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV48BeforeR449Df31Data(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV48BeforeR449Df31Data is { } previousDf31DataFingerprint
            && MatchesLegacySavedContent(previousDf31DataFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV48SystemTextJson8, LegacyBuiltInFingerprintV48SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV47BeforeR448Df26Data(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV47BeforeR448Df26Data is { } previousDf26DataFingerprint
            && MatchesLegacySavedContent(previousDf26DataFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV47SystemTextJson8, LegacyBuiltInFingerprintV47SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV46BeforeR446StrategicBallisticData(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV46BeforeR446StrategicBallisticData is { } previousBallisticDataFingerprint
            && MatchesLegacySavedContent(previousBallisticDataFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV46SystemTextJson8, LegacyBuiltInFingerprintV46SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV45BeforeR434Kh58LaunchEnvelope(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV45BeforeR434Kh58LaunchEnvelope is { } previousKh58EnvelopeFingerprint
            && MatchesLegacySavedContent(previousKh58EnvelopeFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV45SystemTextJson8, LegacyBuiltInFingerprintV45SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV44BeforeR433Kh58UshkeData(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV44BeforeR433Kh58UshkeData is { } previousKh58UshkeFingerprint
            && MatchesLegacySavedContent(previousKh58UshkeFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV44SystemTextJson8, LegacyBuiltInFingerprintV44SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV43BeforeR432R73eVariant(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV43BeforeR432R73eVariant is { } previousR73eFingerprint
            && MatchesLegacySavedContent(previousR73eFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV43SystemTextJson8, LegacyBuiltInFingerprintV43SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV42BeforeR430Agm65Variants(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV42BeforeR430Agm65Variants is { } previousAgm65Fingerprint
            && MatchesLegacySavedContent(previousAgm65Fingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV42SystemTextJson8, LegacyBuiltInFingerprintV42SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV41BeforeR429Aim9lCarriedMass(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV41BeforeR429Aim9lCarriedMass is { } previousAim9lMassFingerprint
            && MatchesLegacySavedContent(previousAim9lMassFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV41SystemTextJson8, LegacyBuiltInFingerprintV41SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV40BeforeR426Aim120CarriedMasses(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV40BeforeR426Aim120CarriedMasses is { } previousAim120MassFingerprint
            && MatchesLegacySavedContent(previousAim120MassFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV40SystemTextJson8, LegacyBuiltInFingerprintV40SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV39BeforeR424AirToAirCarriedMasses(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV39BeforeR424AirToAirCarriedMasses is { } previousAirToAirMassFingerprint
            && MatchesLegacySavedContent(previousAirToAirMassFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV39SystemTextJson8, LegacyBuiltInFingerprintV39SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV38BeforeR423MeteorCarriedMass(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV38BeforeR423MeteorCarriedMass is { } previousMeteorFingerprint
            && MatchesLegacySavedContent(previousMeteorFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV38SystemTextJson8, LegacyBuiltInFingerprintV38SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV37BeforeR382B52TakeoffRating(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV37BeforeR382B52TakeoffRating is { } previousB52Fingerprint
            && MatchesLegacySavedContent(previousB52Fingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV37SystemTextJson8, LegacyBuiltInFingerprintV37SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV36BeforeR381B52MissionPowerCorrection(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV36BeforeR381B52MissionPowerCorrection is { } previousB52Fingerprint
            && MatchesLegacySavedContent(previousB52Fingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV36SystemTextJson8, LegacyBuiltInFingerprintV36SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV35BeforeR380F14dLot19Profile(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV35BeforeR380F14dLot19Profile is { } previousF14dFingerprint
            && MatchesLegacySavedContent(previousF14dFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV35SystemTextJson8, LegacyBuiltInFingerprintV35SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV34BeforeR377B52StaticThrustCondition(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV34BeforeR377B52StaticThrustCondition is { } previousB52Fingerprint
            && MatchesLegacySavedContent(previousB52Fingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV34R377SystemTextJson8, LegacyBuiltInFingerprintV34R377SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV34BeforeR356Mi28nmSourceCorrection(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV34BeforeR356Mi28nmSourceCorrection is { } previousMi28nmFingerprint
            && MatchesLegacySavedContent(previousMi28nmFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV34R356SystemTextJson8, LegacyBuiltInFingerprintV34R356SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV34BeforeR355Z10meSourceCorrection(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV34BeforeR355Z10meSourceCorrection is { } previousZ10meFingerprint
            && MatchesLegacySavedContent(previousZ10meFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV34R355SystemTextJson8, LegacyBuiltInFingerprintV34R355SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV33BeforeR352Mi24pRotorPowerProfile(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV33BeforeR352Mi24pRotorPowerProfile is { } previousMi24pFingerprint
            && MatchesLegacySavedContent(previousMi24pFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV33SystemTextJson8, LegacyBuiltInFingerprintV33SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV32BeforeR351Mi24pCannonCorrection(
        string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV32BeforeR351Mi24pCannonCorrection is { } previousMi24pFingerprint
            && MatchesLegacySavedContent(previousMi24pFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV32SystemTextJson8, LegacyBuiltInFingerprintV32SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV24(string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        return (LegacyContentFingerprintV24 is { } legacyV24Fingerprint
                && MatchesLegacySavedContent(legacyV24Fingerprint, fingerprint, savedMods,
                    LegacyBuiltInFingerprintV24SystemTextJson8, LegacyBuiltInFingerprintV24SystemTextJson10))
            || (LegacyContentFingerprintV24BeforeAh64dSpeedCorrection is { } previousAh64dFingerprint
                && MatchesLegacySavedContent(previousAh64dFingerprint, fingerprint, savedMods,
                    LegacyBuiltInFingerprintV24Ah64dSystemTextJson8, LegacyBuiltInFingerprintV24Ah64dSystemTextJson10));
    }

    public bool MatchesLegacySavedContentV25(string? fingerprint, IEnumerable<ModPackageIdentity>? savedMods)
    {
        if (LegacyContentFingerprintV25BeforeA10PublishedDataReference is not { } previousA10Fingerprint)
            return false;
        return MatchesLegacySavedContent(previousA10Fingerprint, fingerprint, savedMods,
            LegacyBuiltInFingerprintV25SystemTextJson8, LegacyBuiltInFingerprintV25SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV26BeforeF16FuelFlowVariant(string? fingerprint,
        IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV26BeforeF16FuelFlowVariant is { } previousF16Fingerprint
            && MatchesLegacySavedContent(previousF16Fingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV26SystemTextJson8, LegacyBuiltInFingerprintV26SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV27V28BeforeF16Ge129Variant(string? fingerprint,
        IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV27V28BeforeF16Ge129Variant is { } previousGe129Fingerprint
            && MatchesLegacySavedContent(previousGe129Fingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV27V28Ge129SystemTextJson8, LegacyBuiltInFingerprintV27V28Ge129SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV28BeforeR256PropulsionMetadata(string? fingerprint,
        IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV28BeforeR256PropulsionMetadata is { } previousPropulsionFingerprint
            && MatchesLegacySavedContent(previousPropulsionFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV28R256SystemTextJson8, LegacyBuiltInFingerprintV28R256SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV29BeforeR258Aim7fMetadata(string? fingerprint,
        IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV29BeforeR258Aim7fMetadata is { } previousAim7fFingerprint
            && MatchesLegacySavedContent(previousAim7fFingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV29SystemTextJson8, LegacyBuiltInFingerprintV29SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV30BeforeR265Su35FuelCapacity(string? fingerprint,
        IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV30BeforeR265Su35FuelCapacity is { } previousSu35Fingerprint
            && MatchesLegacySavedContent(previousSu35Fingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV30SystemTextJson8, LegacyBuiltInFingerprintV30SystemTextJson10);
    }

    public bool MatchesLegacySavedContentV31BeforeR268A10FuelCapacity(string? fingerprint,
        IEnumerable<ModPackageIdentity>? savedMods)
    {
        return LegacyContentFingerprintV31BeforeR268A10FuelCapacity is { } previousA10Fingerprint
            && MatchesLegacySavedContent(previousA10Fingerprint, fingerprint, savedMods,
                LegacyBuiltInFingerprintV31SystemTextJson8, LegacyBuiltInFingerprintV31SystemTextJson10);
    }

    private bool MatchesSavedMods(IEnumerable<ModPackageIdentity>? savedMods)
    {
        ModPackageIdentity[] saved = (savedMods ?? Array.Empty<ModPackageIdentity>())
            .OrderBy(mod => mod.Id, StringComparer.OrdinalIgnoreCase).ToArray();
        return EnabledMods.SequenceEqual(saved);
    }

    private bool MatchesLegacyPortableSavedContent(
        string? expectedPortableFingerprint,
        string? fingerprint,
        IEnumerable<ModPackageIdentity>? savedMods)
    {
        return _canReconstructPreR531AircraftProfiles
            && expectedPortableFingerprint is not null
            && string.Equals(expectedPortableFingerprint, fingerprint, StringComparison.OrdinalIgnoreCase)
            && MatchesSavedMods(savedMods);
    }

    private bool MatchesLegacySavedContent(
        string expectedRuntimeFingerprint,
        string? fingerprint,
        IEnumerable<ModPackageIdentity>? savedMods,
        string? builtInRuntimeFingerprint8 = null,
        string? builtInRuntimeFingerprint10 = null)
    {
        if (!_canReconstructPreR531AircraftProfiles || !MatchesSavedMods(savedMods))
            return false;
        if (string.Equals(expectedRuntimeFingerprint, fingerprint, StringComparison.OrdinalIgnoreCase))
            return true;
        if (EnabledMods.Count != 0)
            return false;
        return (builtInRuntimeFingerprint8 is not null
                && string.Equals(builtInRuntimeFingerprint8, fingerprint, StringComparison.OrdinalIgnoreCase))
            || (builtInRuntimeFingerprint10 is not null
                && string.Equals(builtInRuntimeFingerprint10, fingerprint, StringComparison.OrdinalIgnoreCase));
    }

    private static Dictionary<string, T> CreateUniqueMap<T>(IEnumerable<T> values, Func<T, string> getId, string kind)
    {
        var map = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
        foreach (T value in values)
        {
            string id = getId(value);
            if (string.IsNullOrWhiteSpace(id) || !map.TryAdd(id, value))
                throw new InvalidOperationException($"资料目录包含空白或重复的{kind}编号：{id}");
        }
        return map;
    }

    private static string ComputeFingerprint(UnitDefinition[] units, WeaponDefinition[] weapons,
        AirDefenseBatteryTemplate[] batteries, BattlefieldPreset[] battlefields, ModPackageIdentity[] mods,
        bool legacyWeaponSchemaV24 = false)
    {
        units = NormalizeUnitsForPreR681TwsFingerprint(units);
        byte[] unitsHash = Hash(JsonSerializer.SerializeToUtf8Bytes(units, ModPackageJson.Options));
        byte[] weaponJson = legacyWeaponSchemaV24
            ? SerializeWeaponsV24(weapons)
            : JsonSerializer.SerializeToUtf8Bytes(weapons, ModPackageJson.Options);
        byte[] weaponsHash = Hash(weaponJson);
        byte[] batteriesHash = Hash(JsonSerializer.SerializeToUtf8Bytes(batteries, ModPackageJson.Options));
        byte[] battlefieldsHash = Hash(JsonSerializer.SerializeToUtf8Bytes(battlefields, ModPackageJson.Options));
        string canonical = string.Join("\n", new[]
        {
            "catalog-schema=1",
            ToHex(unitsHash),
            ToHex(weaponsHash),
            ToHex(batteriesHash),
            ToHex(battlefieldsHash)
        }.Concat(mods.OrderBy(mod => mod.Id, StringComparer.OrdinalIgnoreCase)
            .Select(mod => $"mod={mod.Id.ToLowerInvariant()}|{mod.Version}|{mod.ContentSha256.ToUpperInvariant()}")));
        return ToHex(Hash(Encoding.UTF8.GetBytes(canonical)));
    }

    private static string ComputePortableFingerprint(UnitDefinition[] units, WeaponDefinition[] weapons,
        AirDefenseBatteryTemplate[] batteries, BattlefieldPreset[] battlefields, ModPackageIdentity[] mods)
    {
        return ComputeCurrentPortableFingerprint(
            NormalizeUnitsForPreR681TwsFingerprint(units), weapons, batteries, battlefields, mods);
    }

    private static string ComputeCurrentPortableFingerprint(UnitDefinition[] units, WeaponDefinition[] weapons,
        AirDefenseBatteryTemplate[] batteries, BattlefieldPreset[] battlefields, ModPackageIdentity[] mods,
        bool includeR717LogisticsData = false)
    {
        if (!includeR717LogisticsData)
        {
            units = units.Select(unit => unit with
            {
                MaximumCargoMassKg = 0.0,
                MaximumCargoMassDataStatus = null,
                MaximumCargoMassSourceUrl = null
            }).ToArray();
            weapons = weapons.Select(weapon => string.Equals(weapon.Id, "mim104c", StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    CarriedMassKg = null,
                    CarriedMassDataStatus = "Unknown",
                    CarriedMassSourceUrl = string.Empty
                }
                : weapon).ToArray();
        }
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, new UTF8Encoding(false, true), leaveOpen: true))
        {
            writer.Write("strategic-air-defense-catalog-fingerprint-v2");
            WriteCanonicalSection(writer, "units", JsonSerializer.SerializeToUtf8Bytes(units, ModPackageJson.Options));
            WriteCanonicalSection(writer, "weapons", JsonSerializer.SerializeToUtf8Bytes(weapons, ModPackageJson.Options));
            WriteCanonicalSection(writer, "batteries", JsonSerializer.SerializeToUtf8Bytes(batteries, ModPackageJson.Options));
            WriteCanonicalSection(writer, "battlefields", JsonSerializer.SerializeToUtf8Bytes(battlefields, ModPackageJson.Options));
            foreach (ModPackageIdentity mod in mods.OrderBy(mod => mod.Id, StringComparer.OrdinalIgnoreCase))
            {
                writer.Write((byte)0x4D);
                writer.Write(mod.Id.ToLowerInvariant());
                writer.Write(mod.Version);
                writer.Write(mod.ContentSha256.ToUpperInvariant());
            }
        }
        return ToHex(Hash(stream.ToArray()));
    }

    private static bool IsR795CountermeasureRepairMaterial(string materialId)
    {
        return string.Equals(materialId, LogisticsMaterialCatalog.CountermeasureCartridge, StringComparison.OrdinalIgnoreCase)
            || string.Equals(materialId, LogisticsMaterialCatalog.EmptyCountermeasureCase20, StringComparison.OrdinalIgnoreCase)
            || string.Equals(materialId, LogisticsMaterialCatalog.SparePartsGram, StringComparison.OrdinalIgnoreCase)
            || string.Equals(materialId, LogisticsMaterialCatalog.EmptySparePartsCrate25Kg, StringComparison.OrdinalIgnoreCase);
    }

    private static string ComputeLogisticsMaterialFingerprint(LogisticsMaterialDefinition[] materials)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, new UTF8Encoding(false, true), leaveOpen: true))
        {
            writer.Write("strategic-air-defense-logistics-materials-v1");
            WriteCanonicalSection(writer, "materials",
                JsonSerializer.SerializeToUtf8Bytes(materials, ModPackageJson.Options));
        }
        return ToHex(Hash(stream.ToArray()));
    }

    private static UnitDefinition[] NormalizeUnitsForPreR681TwsFingerprint(UnitDefinition[] units)
    {
        units = NormalizeUnitsForPreR690AircraftRadarProfiles(units);
        var profileIdsAddedInR681 = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "fa18ef",
            "ea18g",
            "rafale_c",
            "su35s"
        };
        return units.Select(unit => profileIdsAddedInR681.Contains(unit.Id)
                ? unit with { RadarScanMechanism = RadarScanMechanism.Mechanical, SupportsTws = false }
                : unit with { SupportsTws = unit.SupportsTws ?? false }).ToArray();
    }

    private static UnitDefinition[] NormalizeUnitsForPreR690AircraftRadarProfiles(UnitDefinition[] units)
    {
        return units.Select(unit => unit.Id.ToLowerInvariant() switch
        {
            "f22a" => unit with
            {
                Notes = LegacyF22NotesBeforeR690RadarProfile,
                RadarScanMechanism = RadarScanMechanism.Mechanical,
                SupportsTws = null
            },
            "f35a" => unit with
            {
                Notes = LegacyF35NotesBeforeR690RadarProfile,
                RadarScanMechanism = RadarScanMechanism.Mechanical,
                SupportsTws = null
            },
            "f15ex" => unit with
            {
                Notes = LegacyF15ExNotesBeforeR690RadarProfile,
                RadarScanMechanism = RadarScanMechanism.Mechanical,
                SupportsTws = null
            },
            _ => unit
        }).ToArray();
    }

    private static void WriteCanonicalSection(BinaryWriter writer, string name, byte[] json)
    {
        writer.Write((byte)0x53);
        writer.Write(name);
        using JsonDocument document = JsonDocument.Parse(json);
        WriteCanonicalElement(writer, document.RootElement);
    }

    private static void WriteCanonicalElement(BinaryWriter writer, JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
            {
                JsonProperty[] properties = element.EnumerateObject()
                    .OrderBy(property => property.Name, StringComparer.Ordinal).ToArray();
                for (int index = 1; index < properties.Length; index++)
                {
                    if (string.Equals(properties[index - 1].Name, properties[index].Name, StringComparison.Ordinal))
                        throw new InvalidDataException("Catalog fingerprint JSON contains a duplicate object property.");
                }
                writer.Write((byte)0x01);
                writer.Write(properties.Length);
                foreach (JsonProperty property in properties)
                {
                    writer.Write(property.Name);
                    WriteCanonicalElement(writer, property.Value);
                }
                break;
            }
            case JsonValueKind.Array:
            {
                JsonElement[] items = element.EnumerateArray().ToArray();
                writer.Write((byte)0x02);
                writer.Write(items.Length);
                foreach (JsonElement item in items)
                    WriteCanonicalElement(writer, item);
                break;
            }
            case JsonValueKind.String:
                writer.Write((byte)0x03);
                writer.Write(element.GetString() ?? string.Empty);
                break;
            case JsonValueKind.Number:
            {
                double value = element.GetDouble();
                if (double.IsFinite(value) && Math.Abs(value) <= 9007199254740992d)
                {
                    writer.Write((byte)0x04);
                    writer.Write(BitConverter.DoubleToInt64Bits(value));
                }
                else
                {
                    writer.Write((byte)0x08);
                    writer.Write(NormalizeJsonNumber(element.GetRawText()));
                }
                break;
            }
            case JsonValueKind.True:
                writer.Write((byte)0x05);
                break;
            case JsonValueKind.False:
                writer.Write((byte)0x06);
                break;
            case JsonValueKind.Null:
                writer.Write((byte)0x07);
                break;
            default:
                throw new InvalidDataException("Catalog fingerprint JSON contains an unsupported token.");
        }
    }

    private static string NormalizeJsonNumber(string raw)
    {
        int exponentIndex = raw.IndexOf('e');
        if (exponentIndex < 0)
            exponentIndex = raw.IndexOf('E');
        string significand = exponentIndex < 0 ? raw : raw.Substring(0, exponentIndex);
        long exponent = 0;
        if (exponentIndex >= 0
            && !long.TryParse(raw.Substring(exponentIndex + 1), NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out exponent))
        {
            throw new InvalidDataException("Catalog fingerprint JSON contains an invalid numeric exponent.");
        }

        bool negative = significand.Length > 0 && significand[0] == '-';
        int start = negative ? 1 : 0;
        int decimalIndex = significand.IndexOf('.', start);
        int fractionalDigits = decimalIndex < 0 ? 0 : significand.Length - decimalIndex - 1;
        var digitsBuilder = new StringBuilder(significand.Length - start);
        for (int index = start; index < significand.Length; index++)
        {
            if (significand[index] != '.')
                digitsBuilder.Append(significand[index]);
        }

        string digits = digitsBuilder.ToString().TrimStart('0');
        if (digits.Length == 0)
            return negative ? "-0e0" : "0e0";

        long decimalExponent;
        try
        {
            decimalExponent = checked(exponent - fractionalDigits);
            int normalizedLength = digits.Length;
            while (normalizedLength > 1 && digits[normalizedLength - 1] == '0')
            {
                normalizedLength--;
                decimalExponent = checked(decimalExponent + 1);
            }
            if (normalizedLength != digits.Length)
                digits = digits.Substring(0, normalizedLength);
        }
        catch (OverflowException exception)
        {
            throw new InvalidDataException("Catalog fingerprint JSON numeric exponent is outside the supported range.", exception);
        }

        return (negative ? "-" : string.Empty) + digits + "e" + decimalExponent.ToString(CultureInfo.InvariantCulture);
    }

    private const string LegacyMi28nmSourceUrlBeforeR356 = "https://roe.ru/eng/catalog/air-defense-systems/";
    private const string LegacyMi28nmNotesBeforeR356 = "现代攻击直升机；以公开型号用途为基础的游戏化挂载，含 30mm 机炮。";
    private const string LegacyZ10meSourceUrlBeforeR355 = "https://missilethreat.csis.org/";
    private const string LegacyZ10meNotesBeforeR355 = "攻击直升机；低空飞行会受到高地、树林与气象的更强遮蔽影响。";

    private static bool TryRestorePreR381B52MissionPowerCorrection(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits)
    {
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, "b52h", StringComparison.OrdinalIgnoreCase));
        UnitDefinition currentBuiltIn = DataCatalog.Units.Single(unit =>
            string.Equals(unit.Id, "b52h", StringComparison.OrdinalIgnoreCase));
        if (!TryRestorePreR603B52HSpeed([currentBuiltIn], out UnitDefinition[] builtInBeforeR603, out _)
            || !TryRestorePreR382B52TakeoffRating(builtInBeforeR603, out UnitDefinition[] builtInBeforeR382))
        {
            legacyUnits = units;
            return false;
        }
        UnitDefinition builtIn = builtInBeforeR382.Single(unit =>
            string.Equals(unit.Id, "b52h", StringComparison.OrdinalIgnoreCase));
        if (current is null || current.AircraftConfig is not { } currentConfig
            || !string.Equals(currentConfig.ReferenceConditions,
                DataCatalog.B52HReferenceConditionsR381, StringComparison.Ordinal))
        {
            legacyUnits = units;
            return false;
        }

        byte[] currentBytes = JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options);
        byte[] expectedBuiltIn = JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options);
        if (!currentBytes.SequenceEqual(expectedBuiltIn))
        {
            // Only the exact built-in B-52H receives a fingerprint for this annotation-only change.
            legacyUnits = units;
            return false;
        }

        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, "b52h", StringComparison.OrdinalIgnoreCase)
                ? unit with
                {
                    AircraftConfig = unit.AircraftConfig! with
                    {
                        ReferenceConditions = DataCatalog.B52HReferenceConditionsBeforeR381
                    }
                }
                : unit).ToArray();
        return true;
    }

    private static bool TryRestorePreR382B52TakeoffRating(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits)
    {
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, "b52h", StringComparison.OrdinalIgnoreCase));
        UnitDefinition currentBuiltIn = DataCatalog.Units.Single(unit =>
            string.Equals(unit.Id, "b52h", StringComparison.OrdinalIgnoreCase));
        if (!TryRestorePreR603B52HSpeed([currentBuiltIn], out UnitDefinition[] builtInBeforeR603, out _))
        {
            legacyUnits = units;
            return false;
        }
        UnitDefinition builtIn = builtInBeforeR603.Single(unit =>
            string.Equals(unit.Id, "b52h", StringComparison.OrdinalIgnoreCase));
        if (current is null || current.AircraftConfig is not { } currentConfig
            || currentConfig.TakeoffThrustNewton != DataCatalog.B52HPublishedMaximumThrustNewton
            || !string.Equals(currentConfig.ReferenceConditions,
                DataCatalog.B52HReferenceConditionsR382, StringComparison.Ordinal))
        {
            legacyUnits = units;
            return false;
        }

        byte[] currentBytes = JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options);
        byte[] expectedBuiltIn = JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options);
        if (!currentBytes.SequenceEqual(expectedBuiltIn))
        {
            // Only the exact built-in B-52H receives the v37 fingerprint for this rating change.
            legacyUnits = units;
            return false;
        }

        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, "b52h", StringComparison.OrdinalIgnoreCase)
                ? unit with
                {
                    AircraftConfig = unit.AircraftConfig! with
                    {
                        TakeoffThrustNewton = null,
                        DataStatus = DataCatalog.B52HDataStatusR381,
                        ReferenceConditions = DataCatalog.B52HReferenceConditionsR381
                    }
                }
                : unit).ToArray();
        return true;
    }

    private static bool TryRestorePreR380F14dLot19Profile(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits)
    {
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, "f14d", StringComparison.OrdinalIgnoreCase));
        UnitDefinition builtIn = DataCatalog.Units.Single(unit =>
            string.Equals(unit.Id, "f14d", StringComparison.OrdinalIgnoreCase));
        if (current is null)
        {
            legacyUnits = units;
            return false;
        }

        byte[] currentBytes = JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options);
        byte[] expectedBuiltIn = JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options);
        if (!currentBytes.SequenceEqual(expectedBuiltIn))
        {
            // Only the exact built-in F-14D can receive this historical fingerprint.
            legacyUnits = units;
            return false;
        }

        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, "f14d", StringComparison.OrdinalIgnoreCase)
                ? unit with
                {
                    AircraftConfig = unit.AircraftConfig! with
                    {
                        FuelMassKg = 6_000.0,
                        WingAreaM2 = 54.5,
                        MaximumTakeoffMassKg = null,
                        DataStatus = DataCatalog.LegacyF14dDataStatusBeforeR380,
                        ReferenceSourceUrl = DataCatalog.F14dMuseumSourceUrl,
                        ReferenceConditions = DataCatalog.LegacyF14dReferenceConditionsBeforeR380
                    }
                }
                : unit).ToArray();
        return true;
    }

    private static bool TryRestorePreR377B52StaticThrustCondition(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits)
    {
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, "b52h", StringComparison.OrdinalIgnoreCase));
        if (current?.AircraftConfig is not { MilitaryThrustRatingCondition: AircraftThrustRatingCondition.SeaLevelStatic })
        {
            legacyUnits = units;
            return false;
        }

        // This only removes the newly introduced optional metadata field. Any other
        // changed definition or package remains represented in its existing content hash.
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, "b52h", StringComparison.OrdinalIgnoreCase)
                ? unit with
                {
                    AircraftConfig = unit.AircraftConfig! with
                    {
                        MilitaryThrustRatingCondition = AircraftThrustRatingCondition.Unspecified
                    }
                }
                : unit).ToArray();
        return true;
    }

    private static bool TryRestorePreR356Mi28nmSourceCorrection(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits)
    {
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, "mi28nm", StringComparison.OrdinalIgnoreCase));
        UnitDefinition builtIn = DataCatalog.Units.Single(unit =>
            string.Equals(unit.Id, "mi28nm", StringComparison.OrdinalIgnoreCase));
        if (current is null
            || !string.Equals(current.PublicSourceUrl, builtIn.PublicSourceUrl, StringComparison.Ordinal)
            || !string.Equals(current.Notes, builtIn.Notes, StringComparison.Ordinal))
        {
            legacyUnits = units;
            return false;
        }

        byte[] normalizedCurrent = JsonSerializer.SerializeToUtf8Bytes(
            current with { PublicSourceUrl = builtIn.PublicSourceUrl, Notes = builtIn.Notes }, ModPackageJson.Options);
        byte[] expectedBuiltIn = JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options);
        if (!normalizedCurrent.SequenceEqual(expectedBuiltIn))
        {
            // Do not synthesize a legacy fingerprint for a modded or otherwise changed Mi-28NM.
            legacyUnits = units;
            return false;
        }

        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, "mi28nm", StringComparison.OrdinalIgnoreCase)
                ? unit with
                {
                    PublicSourceUrl = LegacyMi28nmSourceUrlBeforeR356,
                    Notes = LegacyMi28nmNotesBeforeR356
                }
                : unit).ToArray();
        return true;
    }

    private static bool TryRestorePreR355Z10meSourceCorrection(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits)
    {
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, "z10me", StringComparison.OrdinalIgnoreCase));
        UnitDefinition builtIn = DataCatalog.Units.Single(unit =>
            string.Equals(unit.Id, "z10me", StringComparison.OrdinalIgnoreCase));
        if (current is null
            || !string.Equals(current.PublicSourceUrl, builtIn.PublicSourceUrl, StringComparison.Ordinal)
            || !string.Equals(current.Notes, builtIn.Notes, StringComparison.Ordinal))
        {
            legacyUnits = units;
            return false;
        }

        byte[] normalizedCurrent = JsonSerializer.SerializeToUtf8Bytes(
            current with { PublicSourceUrl = builtIn.PublicSourceUrl, Notes = builtIn.Notes }, ModPackageJson.Options);
        byte[] expectedBuiltIn = JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options);
        if (!normalizedCurrent.SequenceEqual(expectedBuiltIn))
        {
            // Do not synthesize a legacy fingerprint for a modded or otherwise changed Z-10ME.
            legacyUnits = units;
            return false;
        }

        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, "z10me", StringComparison.OrdinalIgnoreCase)
                ? unit with
                {
                    PublicSourceUrl = LegacyZ10meSourceUrlBeforeR355,
                    Notes = LegacyZ10meNotesBeforeR355
                }
                : unit).ToArray();
        return true;
    }

    private const string LegacyB2aDataStatusBeforeR531 = "Weight, MTOW, fuel and engine thrust published; wing area/dry-thrust split/aero coefficients estimated";
    private const string LegacyB2aReferenceConditionsBeforeR531 = "USAF B-2A: 72,575-kg weight, 152,634-kg MTOW, 75,750-kg fuel, four engines at 17,300 lbf each; high-subsonic speed only.";
    private const string LegacyGenericAircraftDataStatusBeforeR531 = "Estimated; no adopted type-specific flight-envelope source";
    private const string LegacyGenericAircraftReferenceConditionsBeforeR531 = "Generic symbology-category estimate plus catalog speed seed only; not a measured/public aircraft configuration. See FLIGHT_MODEL_REFERENCES.md for per-model Unknown fields.";
    private static readonly string[] R531NonAfterburningAircraftUnitIds = ["b2a", "su25", "ea6b", "ea37b", "yak130m"];

    private static bool TryRestorePreR590MiG29Source(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "mig29";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current is null || builtIn is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "MiG-29 is absent or differs from the current built-in row; its exact pre-r590 schema-v61 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        UnitDefinition legacyDefinition = current with { PublicSourceUrl = LegacyMiG29SourceUrlBeforeR590 };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR599E3SeaLevelThrust(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "e3_sentry";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current?.AircraftConfig is null || builtIn?.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "E-3 is absent, lacks its current built-in aircraft profile, or differs from the current built-in row; its exact pre-r599 schema-v63 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        AircraftConfig legacyConfig = current.AircraftConfig with
        {
            MilitaryThrustNewton = 364_800.0,
            MilitaryThrustRatingCondition = AircraftThrustRatingCondition.Unspecified,
            DataStatus = LegacyE3DataStatusBeforeR599,
            ReferenceSourceUrl = LegacyE3ReferenceSourceUrlBeforeR599,
            ReferenceConditions = LegacyE3ReferenceConditionsBeforeR599
        };
        UnitDefinition legacyDefinition = current with { AircraftConfig = legacyConfig };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static UnitDefinition RestorePreR695PantsirRadarProfile(UnitDefinition current)
    {
        return current with
        {
            Notes = LegacyPantsirS1NotesBeforeR695RadarProfile,
            PublicSourceUrl = LegacyPantsirS1SourceBeforeR695RadarProfile,
            AutoEngagementChannels = 2,
            AutoMissilesPerTarget = 1,
            RadarFunctions = RadarFunction.None
        };
    }

    private static UnitDefinition[] GetBuiltInUnitsBeforeR790CargoAircraft() => RestorePreR803DirectPowerProfiles(
        RestorePreR924Su34ProfileUpdate(
            RestorePreR993A10AmmunitionPreset(
                RestorePreR936AttackAircraftOpticalSensors(DataCatalog.Units))))
        .Where(unit => !string.Equals(unit.Id, "c130j30", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(unit.Id, "ch47f", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(unit.Id, "f15e", StringComparison.OrdinalIgnoreCase))
        .ToArray();

    private static UnitDefinition[] RestorePreR993A10AmmunitionPreset(
        IEnumerable<UnitDefinition> definitions)
    {
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, "a10c", StringComparison.OrdinalIgnoreCase));
        if (builtIn is null)
            return definitions.ToArray();

        UnitDefinition expectedBeforeR993 = builtIn with { SensorModality = SensorModality.ActiveRadar };
        return definitions.Select(unit =>
        {
            if (!string.Equals(unit.Id, "a10c", StringComparison.OrdinalIgnoreCase)
                || !JsonSerializer.SerializeToUtf8Bytes(unit, ModPackageJson.Options).SequenceEqual(
                    JsonSerializer.SerializeToUtf8Bytes(expectedBeforeR993, ModPackageJson.Options)))
            {
                return unit;
            }

            LoadoutPreset[] previousPresets = unit.LoadoutPresets?.Select(preset =>
                string.Equals(preset.Id, "tank_hunt", StringComparison.OrdinalIgnoreCase)
                    ? preset with
                    {
                        Description = "最大化 AGM-65 的反装甲挂载。",
                        Entries = new[]
                        {
                            new LoadoutEntry("agm65", 9),
                            new LoadoutEntry("gau8a", 800)
                        }
                    }
                    : preset).ToArray() ?? Array.Empty<LoadoutPreset>();
            return unit with { LoadoutPresets = previousPresets };
        }).ToArray();
    }

    private static UnitDefinition[] RestorePreR936AttackAircraftOpticalSensors(
        IEnumerable<UnitDefinition> definitions)
    {
        var currentBuiltIns = DataCatalog.Units.ToDictionary(unit => unit.Id, StringComparer.OrdinalIgnoreCase);
        return definitions.Select(unit =>
        {
            if (unit.Id is not ("su25" or "a10c")
                || !currentBuiltIns.TryGetValue(unit.Id, out UnitDefinition? builtIn)
                || !JsonSerializer.SerializeToUtf8Bytes(unit, ModPackageJson.Options).SequenceEqual(
                    JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
            {
                return unit;
            }

            return unit with { SensorModality = SensorModality.ActiveRadar };
        }).ToArray();
    }

    private static UnitDefinition[] RestorePreR924Su34ProfileUpdate(IEnumerable<UnitDefinition> definitions)
    {
        return definitions.Select(unit =>
            string.Equals(unit.Id, "su34", StringComparison.OrdinalIgnoreCase)
                ? unit with
                {
                    RadarFunctions = RadarFunction.None,
                    LoadoutPresets = unit.LoadoutPresets?.Select(preset =>
                        string.Equals(preset.Id, "sead", StringComparison.OrdinalIgnoreCase)
                            ? preset with { Description = LegacySu34SeadPresetDescriptionBeforeR924 }
                            : preset).ToArray()
                }
                : unit).ToArray();
    }

    private static UnitDefinition[] RestorePreR803DirectPowerProfiles(IEnumerable<UnitDefinition> definitions)
    {
        return definitions
            .Where(unit => !string.Equals(unit.Id, "mep806b_generator", StringComparison.OrdinalIgnoreCase))
            .Select(unit => unit.Id.ToLowerInvariant() switch
            {
                "patriot_mpq65" => unit with
                {
                    Notes = LegacyPatriotMpq65NotesBeforeR803DirectPower,
                    PowerGenerationKw = 0.0,
                    PowerSupplyMode = UnitPowerSupplyMode.NotModeled,
                    PowerDemandKw = 0.0,
                    PowerConnectionRangeKm = 0.0,
                    PowerConsumerSystems = PowerConsumerSystem.None,
                    PowerLoadPriority = 0,
                    PowerFuelConsumptionKgPerHourAtRatedOutput = 0.0,
                    PowerFuelCapacityKg = 0.0,
                    PowerInitialFuelKg = 0.0,
                    PowerBackupCapacityKwh = 0.0,
                    PowerInitialBackupKwh = 0.0,
                    PowerBackupRechargeKw = 0.0,
                    PowerFuelMaterialId = null,
                    PowerSourceCanOperateWhileMoving = false,
                    PowerConsumerCanOperateWhileMoving = false,
                    PowerProfileDataStatus = null,
                    PowerProfileSourceUrl = null
                },
                "bukm2_9a317_tel" => unit with
                {
                    PowerGenerationKw = 0.0,
                    PowerSupplyMode = UnitPowerSupplyMode.NotModeled,
                    PowerDemandKw = 0.0,
                    PowerConnectionRangeKm = 0.0,
                    PowerConsumerSystems = PowerConsumerSystem.None,
                    PowerLoadPriority = 0,
                    PowerFuelConsumptionKgPerHourAtRatedOutput = 0.0,
                    PowerFuelCapacityKg = 0.0,
                    PowerInitialFuelKg = 0.0,
                    PowerBackupCapacityKwh = 0.0,
                    PowerInitialBackupKwh = 0.0,
                    PowerBackupRechargeKw = 0.0,
                    PowerFuelMaterialId = null,
                    PowerSourceCanOperateWhileMoving = false,
                    PowerConsumerCanOperateWhileMoving = false,
                    PowerProfileDataStatus = null,
                    PowerProfileSourceUrl = null
                },
                _ => unit
            })
            .ToArray();
    }

    private static bool TryRestorePreR695PantsirRadarProfile(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "pantsir_s1";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current is null || builtIn is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "Pantsir-S1 is absent or differs from its current built-in row; the exact pre-R695 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        UnitDefinition legacyDefinition = RestorePreR695PantsirRadarProfile(current);
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR681TwsProfiles(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        if (!TryRestorePreR690AircraftRadarProfiles(units, out UnitDefinition[] unitsBeforeR690, out failureReason))
        {
            legacyUnits = units;
            return false;
        }

        legacyUnits = NormalizeUnitsForPreR681TwsFingerprint(unitsBeforeR690);
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR690AircraftRadarProfiles(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        var currentById = units.ToDictionary(unit => unit.Id, StringComparer.OrdinalIgnoreCase);
        foreach (UnitDefinition builtIn in GetBuiltInUnitsBeforeR790CargoAircraft())
        {
            if (!currentById.TryGetValue(builtIn.Id, out UnitDefinition? current))
            {
                failureReason = $"Built-in unit {builtIn.Id} is absent or differs from its current source row; the exact pre-r681 TWS-profile catalog fingerprint cannot be reconstructed.";
                legacyUnits = units;
                return false;
            }

            bool matchesCurrentSource = JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options));
            bool matchesPreR695PantsirSource = string.Equals(builtIn.Id, "pantsir_s1", StringComparison.OrdinalIgnoreCase)
                && JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                    JsonSerializer.SerializeToUtf8Bytes(
                        RestorePreR695PantsirRadarProfile(builtIn), ModPackageJson.Options));
            if (!matchesCurrentSource && !matchesPreR695PantsirSource)
            {
                failureReason = $"Built-in unit {builtIn.Id} is absent or differs from its current source row; the exact pre-r681 TWS-profile catalog fingerprint cannot be reconstructed.";
                legacyUnits = units;
                return false;
            }
        }

        legacyUnits = NormalizeUnitsForPreR690AircraftRadarProfiles(units);
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR610Mi35mEmptyMass(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "mi35m";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current?.AircraftConfig is null || builtIn?.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "Mi-35M is absent, lacks its current built-in aircraft profile, or differs from the current built-in row; its exact pre-r610 schema-v72 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        AircraftConfig legacyConfig = current.AircraftConfig with
        {
            ReferenceMassKg = DataCatalog.Mi35MReferenceMassEstimateBeforeR610Kg,
            DataStatus = DataCatalog.Mi35MDataStatusR608,
            ReferenceSourceUrl = DataCatalog.Mi35MReferenceSourceR608,
            ReferenceConditions = DataCatalog.Mi35MReferenceConditionsR608
        };
        UnitDefinition legacyDefinition = current with
        {
            Notes = DataCatalog.Mi35MUnitNotesR608,
            PublicSourceUrl = DataCatalog.Mi35MPublicSourceR608,
            AircraftConfig = legacyConfig
        };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR608Mi35mMaximumSpeed(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "mi35m";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        bool canReconstructR608BuiltInRow = TryRestorePreR610Mi35mEmptyMass(
            GetBuiltInUnitsBeforeR790CargoAircraft(), out UnitDefinition[] builtInUnitsBeforeR610, out _);
        UnitDefinition? builtInR608 = canReconstructR608BuiltInRow
            ? builtInUnitsBeforeR610.SingleOrDefault(unit =>
                string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase))
            : null;
        if (current?.AircraftConfig is null || builtInR608?.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtInR608, ModPackageJson.Options)))
        {
            failureReason = "Mi-35M is absent, lacks its exact reconstructed pre-r608 built-in aircraft profile, or differs from that row; its exact pre-r608 schema-v71 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        AircraftConfig legacyConfig = current.AircraftConfig with
        {
            DataStatus = DataCatalog.Mi35MDataStatusR607,
            ReferenceConditions = DataCatalog.Mi35MReferenceConditionsR607
        };
        UnitDefinition legacyDefinition = current with
        {
            MaxSpeedKph = 300.0,
            Notes = DataCatalog.Mi35MUnitNotesBeforeR608,
            PublicSourceUrl = DataCatalog.Mi35MTechnicalSource,
            AircraftConfig = legacyConfig
        };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR607Mi35mMaximumTakeoffMass(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "mi35m";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        bool canRestorePreR610BuiltIn = TryRestorePreR610Mi35mEmptyMass(
            GetBuiltInUnitsBeforeR790CargoAircraft(), out UnitDefinition[] builtInUnitsBeforeR610, out _);
        UnitDefinition[] builtInUnitsBeforeR607 = builtInUnitsBeforeR610;
        bool canReconstructPreR607BuiltIn = canRestorePreR610BuiltIn
            && TryRestorePreR608Mi35mMaximumSpeed(
                builtInUnitsBeforeR610, out builtInUnitsBeforeR607, out _);
        UnitDefinition? expectedBuiltIn = canReconstructPreR607BuiltIn
            ? builtInUnitsBeforeR607.SingleOrDefault(unit =>
                string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase))
            : null;
        if (current?.AircraftConfig is null || expectedBuiltIn?.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(expectedBuiltIn, ModPackageJson.Options)))
        {
            failureReason = "Mi-35M is absent, lacks its exact pre-r607 built-in aircraft profile, or differs from the reconstructed pre-r607 built-in row; its exact schema-v70 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        AircraftConfig legacyConfig = current.AircraftConfig with
        {
            MaximumTakeoffMassKg = null,
            DataStatus = DataCatalog.Mi35MDataStatusBeforeR607,
            ReferenceConditions = DataCatalog.Mi35MReferenceConditionsBeforeR607
        };
        UnitDefinition legacyDefinition = current with { AircraftConfig = legacyConfig };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR606Ah64dMaximumGrossMass(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "ah64d";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current?.AircraftConfig is null || builtIn?.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "AH-64D is absent, lacks its current built-in aircraft profile, or differs from the current built-in row; its exact pre-r606 schema-v69 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        AircraftConfig legacyConfig = current.AircraftConfig with
        {
            MaximumTakeoffMassKg = null,
            DataStatus = DataCatalog.Ah64dDataStatusBeforeR606,
            ReferenceConditions = DataCatalog.Ah64dReferenceConditionsBeforeR606
        };
        UnitDefinition legacyDefinition = current with { AircraftConfig = legacyConfig };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR605Ka52MaximumTakeoffMass(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "ka52";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current?.AircraftConfig is null || builtIn?.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "Ka-52 is absent, lacks its current built-in aircraft profile, or differs from the current built-in row; its exact pre-r605 schema-v68 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        AircraftConfig legacyConfig = current.AircraftConfig with
        {
            MaximumTakeoffMassKg = null,
            DataStatus = DataCatalog.Ka52DataStatusBeforeR605,
            ReferenceConditions = DataCatalog.Ka52ReferenceConditionsBeforeR605
        };
        UnitDefinition legacyDefinition = current with { AircraftConfig = legacyConfig };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR604F35AThrust(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "f35a";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current?.AircraftConfig is null || builtIn?.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "F-35A is absent, lacks its current built-in aircraft profile, or differs from the current built-in row; its exact pre-r604 schema-v67 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        AircraftConfig legacyConfig = current.AircraftConfig with
        {
            MilitaryThrustNewton = 127_000.0,
            AfterburnerThrustMultiplier = 1.50,
            DataStatus = DataCatalog.F35ADataStatusBeforeR604,
            ReferenceSourceUrl = DataCatalog.F35AFactSheetSourceUrl,
            ReferenceConditions = DataCatalog.F35AReferenceConditionsBeforeR604,
            MilitaryThrustRatingCondition = AircraftThrustRatingCondition.Unspecified
        };
        UnitDefinition legacyDefinition = current with { AircraftConfig = legacyConfig };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR603B52HSpeed(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "b52h";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current?.AircraftConfig is null || builtIn?.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "B-52H is absent, lacks its current built-in aircraft profile, or differs from the current built-in row; its exact pre-r603 schema-v66 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        AircraftConfig legacyConfig = current.AircraftConfig with
        {
            DataStatus = DataCatalog.B52HDataStatusR382,
            ReferenceConditions = DataCatalog.B52HReferenceConditionsR382
        };
        UnitDefinition legacyDefinition = current with
        {
            MaxSpeedKph = LegacyB52HMaximumSpeedKphBeforeR603,
            AircraftConfig = legacyConfig
        };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR601Ac130uSourceSpeed(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "ac130u";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current?.AircraftConfig is null || builtIn?.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "AC-130U is absent, lacks its current built-in aircraft profile, or differs from the current built-in row; its exact pre-r601 schema-v65 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        AircraftConfig legacyConfig = current.AircraftConfig with
        {
            ReferenceConditions = LegacyAc130uReferenceConditionsBeforeR601
        };
        UnitDefinition legacyDefinition = current with
        {
            MaxSpeedKph = LegacyAc130uMaximumSpeedKphBeforeR601,
            PublicSourceUrl = LegacyAc130uPublicSourceUrlBeforeR601,
            AircraftConfig = legacyConfig
        };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR600B1BAfterburnerBound(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "b1b";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current?.AircraftConfig is null || builtIn?.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "B-1B is absent, lacks its current built-in aircraft profile, or differs from the current built-in row; its exact pre-r600 schema-v64 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        AircraftConfig legacyConfig = current.AircraftConfig with
        {
            AfterburnerThrustMultiplier = 1.50,
            DataStatus = DataCatalog.B1BDataStatusBeforeR600,
            ReferenceConditions = DataCatalog.B1BReferenceConditionsBeforeR600
        };
        UnitDefinition legacyDefinition = current with { AircraftConfig = legacyConfig };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR591MiG21BisData(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "mig21bis";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current is null || builtIn is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "MiG-21bis is absent or differs from the current built-in row; its exact pre-r591 schema-v62 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        UnitDefinition legacyBase = current with
        {
            AircraftConfig = null,
            PublicSourceUrl = LegacyMiG21BisSourceUrlBeforeR591
        };
        AircraftConfig legacyConfig = SimulationWorld.GetAircraftConfig(legacyBase) with
        {
            // Before r591 the catalog's generic fallback replaced the source/status
            // metadata after deriving the category estimate. Recreate that exact profile.
            DataStatus = LegacyGenericAircraftDataStatusBeforeR531,
            ReferenceSourceUrl = string.Empty,
            ReferenceConditions = LegacyGenericAircraftReferenceConditionsBeforeR531
        };
        UnitDefinition legacyDefinition = legacyBase with { AircraftConfig = legacyConfig };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR558F15ExMaximumTakeoffMass(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "f15ex";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current?.AircraftConfig is null || builtIn?.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "F-15EX is absent, lacks its current built-in aircraft profile, or differs from the current built-in row; its exact pre-r558 schema-v60 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        UnitDefinition legacyBase = current with
        {
            AircraftConfig = null,
            PublicSourceUrl = DataCatalog.LegacyF15ExCatalogSourceUrlBeforeR558
        };
        // Before r558 the DataCatalog fallback branch replaced the generic
        // AircraftConfig source/condition labels (rather than retaining the
        // UnitDefinition URL passed to GetAircraftConfig). Recreate that exact
        // row so the portable v60 fingerprint remains byte-for-byte stable.
        AircraftConfig legacyConfig = SimulationWorld.GetAircraftConfig(legacyBase) with
        {
            DataStatus = LegacyGenericAircraftDataStatusBeforeR531,
            ReferenceSourceUrl = string.Empty,
            ReferenceConditions = LegacyGenericAircraftReferenceConditionsBeforeR531
        };
        UnitDefinition legacyDefinition = legacyBase with { AircraftConfig = legacyConfig };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR557MirageGLimits(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "mirage2000_5";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current?.AircraftConfig is null || builtIn?.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "Mirage 2000-5 is absent, lacks its current aircraft profile, or differs from the current built-in row; its exact pre-r557 schema-v59 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        AircraftConfig legacyConfig = SimulationWorld.GetAircraftConfig(current with { AircraftConfig = null });
        UnitDefinition legacyDefinition = current with { AircraftConfig = legacyConfig };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR531NonAfterburningAircraftProfiles(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        var restoredRows = new Dictionary<string, UnitDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (string unitId in R531NonAfterburningAircraftUnitIds)
        {
            UnitDefinition? current = units.SingleOrDefault(unit =>
                string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
            UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
                string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
            if (current?.AircraftConfig is not { } currentConfig || builtIn?.AircraftConfig is null)
            {
                failureReason = $"{unitId} is absent or lacks its configured built-in aircraft profile; the exact pre-r531 schema-v57 catalog fingerprint cannot be reconstructed.";
                legacyUnits = units;
                return false;
            }

            AircraftConfig legacyConfig;
            if (string.Equals(unitId, "b2a", StringComparison.OrdinalIgnoreCase))
            {
                legacyConfig = currentConfig with
                {
                    MilitaryThrustNewton = 210_000.0,
                    AfterburnerThrustMultiplier = 1.46,
                    AfterburnerFuelMultiplier = 1.45,
                    DataStatus = LegacyB2aDataStatusBeforeR531,
                    ReferenceSourceUrl = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104482/b-2-spirit/",
                    ReferenceConditions = LegacyB2aReferenceConditionsBeforeR531
                };
            }
            else
            {
                legacyConfig = SimulationWorld.GetAircraftConfig(current with { AircraftConfig = null }) with
                {
                    DataStatus = LegacyGenericAircraftDataStatusBeforeR531,
                    ReferenceConditions = LegacyGenericAircraftReferenceConditionsBeforeR531
                };
            }
            UnitDefinition legacyDefinition = current with { AircraftConfig = legacyConfig };

            if (SameUnitDefinition(current, builtIn))
            {
                restoredRows.Add(unitId, legacyDefinition);
            }
            else if (SameUnitDefinition(current, legacyDefinition))
            {
                // A content package can still carry the exact previous built-in row;
                // preserve it rather than applying the correction twice.
            }
            else
            {
                failureReason = $"{unitId} differs from both the current built-in row and the exact pre-r531 row; refusing to synthesize a legacy fingerprint for changed aircraft data.";
                legacyUnits = units;
                return false;
            }
        }

        legacyUnits = units.Select(unit =>
            restoredRows.TryGetValue(unit.Id, out UnitDefinition? restored) ? restored : unit).ToArray();
        failureReason = string.Empty;
        return true;

        static bool SameUnitDefinition(UnitDefinition left, UnitDefinition right) =>
            JsonSerializer.SerializeToUtf8Bytes(left, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(right, ModPackageJson.Options));
    }

    private const string LegacyMissileThreatSourceBeforeR450 = "https://missilethreat.csis.org/";
    private const double LegacyPershingRangeKmBeforeR471 = 1770.0;
    private const string LegacyPershingRangeSourceBeforeR472 = "https://upload.wikimedia.org/wikipedia/commons/0/0a/Pershing_II_Weapon_System_TM_9-1425-386-10-1.pdf";
    private const double LegacyPershingRangeKmBeforeR472 = 1738.0;
    private const string LegacyFa18efDataStatusBeforeR507 = "F/A-18E/F public MTOW, static engine-thrust class and F414 maximum-thrust altitude/Mach engine table (mapped to afterburner as an explicit inference); reference mass, wing area, military-thrust curve, fuel allocation and airframe aerodynamics remain estimated";
    private const string LegacyFa18efReferenceConditionsBeforeR507 = "NAVAIR F/A-18E/F: 66,000-lb MTOW and two F414 at 22,000 lbf static maximum thrust each. GAO Appendix III Table III.1 labels the F414-GE-400 values engine maximum thrust, but does not explicitly state afterburner setting; this simulation maps that maximum setting to its afterburner command as an inference. Source coverage: SLS/5,000 ft at Mach 0.8/0.9/1.0/1.2; 20,000 ft additionally at Mach 1.4; 40,000 ft additionally at Mach 1.4/1.6. It is per-engine thrust, not installed-aircraft or military-power data. Military-power thrust remains estimated; table-edge holds outside source coverage are estimates.";

    private static bool TryRestorePreR507Fa18MaximumTakeoffMass(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits,
        out string failureReason)
    {
        const string unitId = "fa18ef";
        UnitDefinition? current = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase));
        if (current is null || builtIn is null || current.AircraftConfig is not { } currentConfig
            || builtIn.AircraftConfig is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "F/A-18E/F is absent, lacks its current aircraft profile, or differs from the built-in row; its exact pre-r507 schema-v56 catalog fingerprint cannot be reconstructed.";
            legacyUnits = units;
            return false;
        }

        UnitDefinition legacyDefinition = current with
        {
            AircraftConfig = currentConfig with
            {
                MaximumTakeoffMassKg = null,
                DataStatus = LegacyFa18efDataStatusBeforeR507,
                ReferenceConditions = LegacyFa18efReferenceConditionsBeforeR507
            }
        };
        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, unitId, StringComparison.OrdinalIgnoreCase)
                ? legacyDefinition
                : unit).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR472PershingPublicRange(
        WeaponDefinition[] weapons,
        out WeaponDefinition[] legacyWeapons,
        out string failureReason)
    {
        const string weaponId = "pershing2";
        WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtIn = DataCatalog.Weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        if (current is null || builtIn is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "Pershing II is absent or differs from the current public-source built-in row; the exact pre-r472 schema-v54 catalog fingerprint cannot be reconstructed.";
            legacyWeapons = weapons;
            return false;
        }

        legacyWeapons = weapons.Select(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    RangeKm = LegacyPershingRangeKmBeforeR472,
                    PublicSourceUrl = LegacyPershingRangeSourceBeforeR472
                }
                : weapon).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR471PershingRange(
        WeaponDefinition[] weapons,
        out WeaponDefinition[] legacyWeapons,
        out string failureReason)
    {
        const string weaponId = "pershing2";
        WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtIn = DataCatalog.Weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        if (current is null || builtIn is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "Pershing II is absent or differs from the corrected built-in row; the exact pre-r471 catalog fingerprint cannot be reconstructed.";
            legacyWeapons = weapons;
            return false;
        }

        legacyWeapons = weapons.Select(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    RangeKm = LegacyPershingRangeKmBeforeR471,
                    PublicSourceUrl = LegacyMissileThreatSourceBeforeR450
                }
                : weapon).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR469PershingMotorData(
        WeaponDefinition[] weapons,
        out WeaponDefinition[] legacyWeapons,
        out string failureReason)
    {
        const string weaponId = "pershing2";
        WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtIn = DataCatalog.Weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtInBeforeR471 = builtIn is null
            ? null
            : builtIn with
            {
                RangeKm = LegacyPershingRangeKmBeforeR471,
                PublicSourceUrl = LegacyMissileThreatSourceBeforeR450
            };
        if (current is null || builtInBeforeR471 is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtInBeforeR471, ModPackageJson.Options)))
        {
            failureReason = "Pershing II differs from the exact pre-r471 built-in row; exact pre-r469 save fingerprints cannot be reconstructed.";
            legacyWeapons = weapons;
            return false;
        }

        legacyWeapons = weapons.Select(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    PropulsionType = WeaponPropulsionType.Unknown,
                    PropulsionTypeDataStatus = "Unknown",
                    PropulsionTypeSourceUrl = string.Empty
                }
                : weapon).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR450Df41Data(
        WeaponDefinition[] weapons,
        out WeaponDefinition[] legacyWeapons,
        out string failureReason)
    {
        const string weaponId = "df41";
        WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtIn = DataCatalog.Weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        if (current is null || builtIn is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "DF-41 definition is absent or differs from the current built-in row; the exact pre-r450 v49 fingerprint cannot be reconstructed.";
            legacyWeapons = weapons;
            return false;
        }

        legacyWeapons = weapons.Select(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    PublicSourceUrl = LegacyMissileThreatSourceBeforeR450,
                    PropulsionType = WeaponPropulsionType.Unknown,
                    PropulsionTypeDataStatus = "Unknown",
                    PropulsionTypeSourceUrl = string.Empty
                }
                : weapon).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR449Df31Data(
        WeaponDefinition[] weapons,
        out WeaponDefinition[] legacyWeapons,
        out string failureReason)
    {
        const string weaponId = "df31";
        WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtIn = DataCatalog.Weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        if (current is null || builtIn is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "CSS-10/DF-31 definition is absent or differs from the current built-in row; the exact pre-r449 v48 fingerprint cannot be reconstructed.";
            legacyWeapons = weapons;
            return false;
        }

        legacyWeapons = weapons.Where(weapon =>
            !string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase)).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR448Df26Data(
        WeaponDefinition[] weapons,
        out WeaponDefinition[] legacyWeapons,
        out string failureReason)
    {
        const string weaponId = "df26";
        WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtIn = DataCatalog.Weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        if (current is null || builtIn is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "DF-26 definition is absent or differs from the current built-in row; the exact pre-r448 v47 fingerprint cannot be reconstructed.";
            legacyWeapons = weapons;
            return false;
        }

        legacyWeapons = weapons.Select(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    PublicSourceUrl = "https://missilethreat.csis.org/",
                    PropulsionType = WeaponPropulsionType.Unknown,
                    PropulsionTypeDataStatus = "Unknown",
                    PropulsionTypeSourceUrl = string.Empty
                }
                : weapon).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private const string LegacyGenericAfFactSheetsSourceBeforeR446 = "https://www.af.mil/About-Us/Fact-Sheets/";

    private static bool TryRestorePreR446StrategicBallisticData(
        WeaponDefinition[] weapons,
        out WeaponDefinition[] legacyWeapons,
        out string failureReason)
    {
        const string minutemanId = "minuteman3";
        const string tridentId = "trident2";
        WeaponDefinition? currentMinuteman = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, minutemanId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? currentTrident = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, tridentId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtInMinuteman = DataCatalog.Weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, minutemanId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtInTrident = DataCatalog.Weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, tridentId, StringComparison.OrdinalIgnoreCase));
        bool minutemanIsExactBuiltIn = currentMinuteman is not null && builtInMinuteman is not null
            && JsonSerializer.SerializeToUtf8Bytes(currentMinuteman, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtInMinuteman, ModPackageJson.Options));
        bool tridentIsExactBuiltIn = currentTrident is not null && builtInTrident is not null
            && JsonSerializer.SerializeToUtf8Bytes(currentTrident, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtInTrident, ModPackageJson.Options));
        if (!minutemanIsExactBuiltIn || !tridentIsExactBuiltIn)
        {
            failureReason = "Minuteman III or Trident II definition is absent or differs from its current built-in row; the exact pre-r446 fingerprint cannot be reconstructed.";
            legacyWeapons = weapons;
            return false;
        }

        legacyWeapons = weapons.Select(weapon => weapon.Id switch
        {
            minutemanId => weapon with
            {
                PublicSourceUrl = LegacyGenericAfFactSheetsSourceBeforeR446,
                PropulsionType = WeaponPropulsionType.Unknown,
                PropulsionTypeDataStatus = "Unknown",
                PropulsionTypeSourceUrl = string.Empty
            },
            tridentId => weapon with
            {
                RangeKm = 12000.0,
                PublicSourceUrl = LegacyGenericAfFactSheetsSourceBeforeR446,
                PropulsionType = WeaponPropulsionType.Unknown,
                PropulsionTypeDataStatus = "Unknown",
                PropulsionTypeSourceUrl = string.Empty
            },
            _ => weapon
        }).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR434Kh58LaunchEnvelope(
        WeaponDefinition[] weapons,
        out WeaponDefinition[] legacyWeapons,
        out string failureReason)
    {
        const string weaponId = "kh58ushke";
        WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtIn = DataCatalog.Weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        if (current is null || builtIn?.AircraftLaunchEnvelope is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            failureReason = "Kh-58UShKE definition is absent or differs from the current built-in row; the exact pre-r434 fingerprint cannot be reconstructed.";
            legacyWeapons = weapons;
            return false;
        }

        legacyWeapons = weapons.Select(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase)
                ? weapon with { AircraftLaunchEnvelope = null }
                : weapon).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR433Kh58UshkeSourceData(
        UnitDefinition[] units,
        WeaponDefinition[] weapons,
        out UnitDefinition[] legacyUnits,
        out WeaponDefinition[] legacyWeapons,
        out string failureReason)
    {
        const string weaponId = "kh58ushke";
        WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtIn = DataCatalog.Weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        if (current is null || builtIn is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(
                    builtIn with { AircraftLaunchEnvelope = null }, ModPackageJson.Options)))
        {
            failureReason = "Kh-58UShKE definition is absent or differs from the current built-in row.";
            legacyUnits = units;
            legacyWeapons = weapons;
            return false;
        }

        legacyUnits = units;
        legacyWeapons = weapons.Select(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    SpeedKmPerSecond = .78,
                    WarheadKg = 150.0,
                    Guidance = "反辐射",
                    PublicSourceUrl = "https://roe.ru/upload/pdf/41765_post.pdf",
                    CarriedMassKg = null,
                    CarriedMassDataStatus = "Unknown",
                    CarriedMassSourceUrl = string.Empty
                }
                : weapon).ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR432R73eVariant(
        UnitDefinition[] units,
        WeaponDefinition[] weapons,
        out UnitDefinition[] legacyUnits,
        out WeaponDefinition[] legacyWeapons,
        out string failureReason)
    {
        const string variantId = "r73e";
        const string aircraftId = "su35s";

        WeaponDefinition? currentR73e = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, variantId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtInR73e = DataCatalog.Weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, variantId, StringComparison.OrdinalIgnoreCase));
        if (currentR73e is null || builtInR73e is null
            || !JsonSerializer.SerializeToUtf8Bytes(currentR73e, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtInR73e, ModPackageJson.Options)))
        {
            failureReason = "R-73E definition is absent or differs from the current built-in row.";
            legacyUnits = units;
            legacyWeapons = weapons;
            return false;
        }

        UnitDefinition? currentAircraft = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, aircraftId, StringComparison.OrdinalIgnoreCase));
        UnitDefinition? builtInAircraft = DataCatalog.Units.SingleOrDefault(unit =>
            string.Equals(unit.Id, aircraftId, StringComparison.OrdinalIgnoreCase));
        if (currentAircraft is null || builtInAircraft is null
            || !JsonSerializer.SerializeToUtf8Bytes(currentAircraft, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtInAircraft, ModPackageJson.Options)))
        {
            failureReason = "Su-35S compatibility row is absent or differs from the current built-in row.";
            legacyUnits = units;
            legacyWeapons = weapons;
            return false;
        }

        string? unexpectedCompatibilityUnit = units
            .Where(unit => !string.Equals(unit.Id, aircraftId, StringComparison.OrdinalIgnoreCase)
                && unit.CompatibleWeaponIds.Any(id => string.Equals(id, variantId, StringComparison.OrdinalIgnoreCase)))
            .Select(unit => unit.Id)
            .FirstOrDefault();
        if (unexpectedCompatibilityUnit is not null)
        {
            failureReason = $"Unit row '{unexpectedCompatibilityUnit}' references R-73E outside the known built-in Su-35S compatibility row.";
            legacyUnits = units;
            legacyWeapons = weapons;
            return false;
        }

        legacyUnits = units.Select(unit => string.Equals(unit.Id, aircraftId, StringComparison.OrdinalIgnoreCase)
            ? unit with
            {
                CompatibleWeaponIds = unit.CompatibleWeaponIds
                    .Where(id => !string.Equals(id, variantId, StringComparison.OrdinalIgnoreCase)).ToArray()
            }
            : unit).ToArray();
        legacyWeapons = weapons
            .Where(weapon => !string.Equals(weapon.Id, variantId, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR430Agm65Variants(
        UnitDefinition[] units,
        WeaponDefinition[] weapons,
        out UnitDefinition[] legacyUnits,
        out WeaponDefinition[] legacyWeapons,
        out string failureReason)
    {
        string[] variantIds = ["agm65b", "agm65h", "agm65d", "agm65e", "agm65f", "agm65g", "agm65k"];
        string[] aircraftIds = ["a10c", "f16c", "f16c_pw229", "f16c_ge129"];
        string[] f16Agm65NoteUnitIds = ["f16c", "f16c_pw229", "f16c_ge129"];
        const string f16Agm65NoteAddition = "及公开列出的 AGM-65 分型";

        WeaponDefinition? generic = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, "agm65", StringComparison.OrdinalIgnoreCase));
        WeaponDefinition builtInGeneric = DataCatalog.Weapons.Single(weapon =>
            string.Equals(weapon.Id, "agm65", StringComparison.OrdinalIgnoreCase));
        if (generic is null
            || !JsonSerializer.SerializeToUtf8Bytes(generic, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtInGeneric, ModPackageJson.Options)))
        {
            failureReason = "Generic AGM-65 definition is absent or differs from the current built-in row.";
            legacyUnits = units;
            legacyWeapons = weapons;
            return false;
        }

        foreach (string variantId in variantIds)
        {
            WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
                string.Equals(weapon.Id, variantId, StringComparison.OrdinalIgnoreCase));
            WeaponDefinition? builtIn = DataCatalog.Weapons.SingleOrDefault(weapon =>
                string.Equals(weapon.Id, variantId, StringComparison.OrdinalIgnoreCase));
            if (current is null || builtIn is null
                || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                    JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
            {
                failureReason = $"AGM-65 variant '{variantId}' is absent or differs from the current built-in row.";
                legacyUnits = units;
                legacyWeapons = weapons;
                return false;
            }
        }

        foreach (string aircraftId in aircraftIds)
        {
            UnitDefinition? current = units.SingleOrDefault(unit =>
                string.Equals(unit.Id, aircraftId, StringComparison.OrdinalIgnoreCase));
            UnitDefinition? builtIn = DataCatalog.Units.SingleOrDefault(unit =>
                string.Equals(unit.Id, aircraftId, StringComparison.OrdinalIgnoreCase));
            if (current is null || builtIn is null
                || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                    JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
            {
                failureReason = $"Aircraft row '{aircraftId}' is absent or differs from the current built-in row.";
                legacyUnits = units;
                legacyWeapons = weapons;
                return false;
            }
        }

        foreach (string aircraftId in f16Agm65NoteUnitIds)
        {
            UnitDefinition current = units.Single(unit =>
                string.Equals(unit.Id, aircraftId, StringComparison.OrdinalIgnoreCase));
            int noteAdditionIndex = current.Notes.IndexOf(f16Agm65NoteAddition, StringComparison.Ordinal);
            if (noteAdditionIndex < 0
                || current.Notes.IndexOf(f16Agm65NoteAddition, noteAdditionIndex + f16Agm65NoteAddition.Length,
                    StringComparison.Ordinal) >= 0)
            {
                failureReason = $"F-16 row '{aircraftId}' does not contain exactly one r430 note addition.";
                legacyUnits = units;
                legacyWeapons = weapons;
                return false;
            }
        }

        string? unexpectedCompatibilityUnit = units
            .Where(unit => !aircraftIds.Contains(unit.Id, StringComparer.OrdinalIgnoreCase)
                && unit.CompatibleWeaponIds.Any(id => variantIds.Contains(id, StringComparer.OrdinalIgnoreCase)))
            .Select(unit => unit.Id)
            .FirstOrDefault();
        if (unexpectedCompatibilityUnit is not null)
        {
            failureReason = $"Unit row '{unexpectedCompatibilityUnit}' references an r430 variant outside the known built-in aircraft rows.";
            legacyUnits = units;
            legacyWeapons = weapons;
            return false;
        }

        legacyUnits = units.Select(unit => aircraftIds.Contains(unit.Id, StringComparer.OrdinalIgnoreCase)
            ? unit with
            {
                CompatibleWeaponIds = unit.CompatibleWeaponIds
                    .Where(id => !variantIds.Contains(id, StringComparer.OrdinalIgnoreCase)).ToArray(),
                Notes = f16Agm65NoteUnitIds.Contains(unit.Id, StringComparer.OrdinalIgnoreCase)
                    ? unit.Notes.Replace(f16Agm65NoteAddition, string.Empty, StringComparison.Ordinal)
                    : unit.Notes
            }
            : unit).ToArray();
        legacyWeapons = weapons
            .Where(weapon => !variantIds.Contains(weapon.Id, StringComparer.OrdinalIgnoreCase))
            .Select(weapon => string.Equals(weapon.Id, "agm65", StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    RangeKm = 27.0,
                    PublicSourceUrl = "https://www.af.mil/About-Us/Fact-Sheets/",
                    PropulsionType = WeaponPropulsionType.Unknown,
                    PropulsionTypeDataStatus = "Unknown",
                    PropulsionTypeSourceUrl = string.Empty
            }
            : weapon)
            .ToArray();
        failureReason = string.Empty;
        return true;
    }

    private static bool TryRestorePreR429Aim9lCarriedMass(
        WeaponDefinition[] weapons,
        out WeaponDefinition[] legacyWeapons)
    {
        const double expectedFamilyLaunchMassKg = 190.0 * 0.45359237;
        const string expectedMassStatus = "Published approximate Sidewinder-family launch weight (USAF 190 lb); AIM-9L-specific weight not stated";
        const string expectedMassSource = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104557/aim-9-sidewinder/";
        WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, "aim9l", StringComparison.OrdinalIgnoreCase));
        WeaponDefinition builtIn = DataCatalog.Weapons.Single(weapon =>
            string.Equals(weapon.Id, "aim9l", StringComparison.OrdinalIgnoreCase));
        if (current is null
            || current.Role != WeaponRole.AirToAir
            || current.CarriedMassKg != expectedFamilyLaunchMassKg
            || !string.Equals(current.CarriedMassDataStatus, expectedMassStatus, StringComparison.Ordinal)
            || !string.Equals(current.CarriedMassSourceUrl, expectedMassSource, StringComparison.Ordinal)
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            legacyWeapons = weapons;
            return false;
        }

        legacyWeapons = weapons.Select(weapon =>
            string.Equals(weapon.Id, "aim9l", StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    CarriedMassKg = null,
                    CarriedMassDataStatus = "Unknown",
                    CarriedMassSourceUrl = string.Empty
                }
                : weapon).ToArray();
        return true;
    }

    private static bool TryRestorePreR426Aim120CarriedMasses(
        WeaponDefinition[] weapons,
        out WeaponDefinition[] legacyWeapons)
    {
        const string previousAim120MassSource = "https://www.af.mil/News/Fact-Sheets/Display/Article/104576/aim-120-amraam/";
        const string previousAmraamMassStatus = "Published family launch mass (USAF 335 lb); C-variant-specific mass is not stated on the adopted page";
        (string Id, double MassKg, string Status)[] expectedMasses =
        [
            ("amraam", 348.0 * 0.45359237,
                "Published NAVAIR AIM-120C/C-4 group launch weight (348 lb); AIM-120C-5/6/7 are a separate 356 lb group"),
            ("aim120d", 358.0 * 0.45359237,
                "Published NAVAIR AIM-120D launch weight (358 lb)")
        ];

        foreach ((string id, double massKg, string status) in expectedMasses)
        {
            WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
                string.Equals(weapon.Id, id, StringComparison.OrdinalIgnoreCase));
            WeaponDefinition builtIn = DataCatalog.Weapons.Single(weapon =>
                string.Equals(weapon.Id, id, StringComparison.OrdinalIgnoreCase));
            if (current is null
                || current.Role != WeaponRole.AirToAir
                || current.CarriedMassKg != massKg
                || !string.Equals(current.CarriedMassDataStatus, status, StringComparison.Ordinal)
                || !string.Equals(current.CarriedMassSourceUrl, "https://www.navair.navy.mil/product/AMRAAM", StringComparison.Ordinal)
                || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                    JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
            {
                legacyWeapons = weapons;
                return false;
            }
        }

        legacyWeapons = weapons.Select(weapon =>
            string.Equals(weapon.Id, "amraam", StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    Name = "AIM-120C AMRAAM",
                    CarriedMassKg = 150.75,
                    CarriedMassDataStatus = previousAmraamMassStatus,
                    CarriedMassSourceUrl = previousAim120MassSource
                }
                : string.Equals(weapon.Id, "aim120d", StringComparison.OrdinalIgnoreCase)
                    ? weapon with
                    {
                        CarriedMassKg = null,
                        CarriedMassDataStatus = "Unknown",
                        CarriedMassSourceUrl = string.Empty
                    }
                    : weapon).ToArray();
        return true;
    }

    private static bool TryRestorePreR424AirToAirCarriedMasses(
        WeaponDefinition[] weapons,
        out WeaponDefinition[] legacyWeapons)
    {
        (string Id, double MassKg, string Status, string SourceUrl)[] expectedMasses =
        [
            ("aim7f", 500.0 * 0.45359237,
                "Published approximate Sparrow-family launch weight (USAF 500 lb); F-model-specific weight not stated",
                "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104575/aim-7-sparrow/"),
            ("aim54c", 463.0,
                "Published AIM-54C launch weight",
                "https://www.navair.navy.mil/node/12701"),
            ("mica", 112.0,
                "Published MICA RF/IR family weight",
                "https://www.mbda-systems.com/products/air-dominance/mica-family/mica")
        ];

        foreach ((string id, double massKg, string status, string sourceUrl) in expectedMasses)
        {
            WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
                string.Equals(weapon.Id, id, StringComparison.OrdinalIgnoreCase));
            WeaponDefinition builtIn = DataCatalog.Weapons.Single(weapon =>
                string.Equals(weapon.Id, id, StringComparison.OrdinalIgnoreCase));
            if (current is null
                || current.Role != WeaponRole.AirToAir
                || current.CarriedMassKg != massKg
                || !string.Equals(current.CarriedMassDataStatus, status, StringComparison.Ordinal)
                || !string.Equals(current.CarriedMassSourceUrl, sourceUrl, StringComparison.Ordinal)
                || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                    JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
            {
                // Do not invent a v39 fingerprint when any affected built-in weapon differs.
                legacyWeapons = weapons;
                return false;
            }
        }

        legacyWeapons = weapons.Select(weapon =>
            expectedMasses.Any(expected => string.Equals(weapon.Id, expected.Id, StringComparison.OrdinalIgnoreCase))
                ? weapon with
                {
                    CarriedMassKg = null,
                    CarriedMassDataStatus = "Unknown",
                    CarriedMassSourceUrl = string.Empty
                }
                : weapon).ToArray();
        return true;
    }

    private static WeaponDefinition[] RestorePreR993Gau8aCartridgeMass(
        WeaponDefinition[] weapons)
    {
        const string weaponId = "gau8a";
        WeaponDefinition? current = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        WeaponDefinition? builtIn = DataCatalog.Weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase));
        if (current is null || builtIn is null
            || !JsonSerializer.SerializeToUtf8Bytes(current, ModPackageJson.Options).SequenceEqual(
                JsonSerializer.SerializeToUtf8Bytes(builtIn, ModPackageJson.Options)))
        {
            return weapons;
        }

        return weapons.Select(weapon =>
            string.Equals(weapon.Id, weaponId, StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    CarriedMassKg = null,
                    CarriedMassDataStatus = "Unknown",
                    CarriedMassSourceUrl = string.Empty
                }
                : weapon).ToArray();
    }

    private static bool TryRestorePreR423MeteorCarriedMass(
        WeaponDefinition[] weapons,
        out WeaponDefinition[] legacyWeapons)
    {
        WeaponDefinition? meteor = weapons.SingleOrDefault(weapon =>
            string.Equals(weapon.Id, "meteor", StringComparison.OrdinalIgnoreCase));
        WeaponDefinition builtInMeteor = DataCatalog.Weapons.Single(weapon =>
            string.Equals(weapon.Id, "meteor", StringComparison.OrdinalIgnoreCase));
        if (meteor is null
            || meteor.CarriedMassKg != 190.0
            || !string.Equals(meteor.CarriedMassDataStatus, "Published", StringComparison.Ordinal)
            || !string.Equals(meteor.CarriedMassSourceUrl, "https://www.mbda-systems.com/products/air-dominance/meteor", StringComparison.Ordinal))
        {
            legacyWeapons = weapons;
            return false;
        }

        byte[] currentBytes = JsonSerializer.SerializeToUtf8Bytes(meteor, ModPackageJson.Options);
        byte[] expectedBuiltIn = JsonSerializer.SerializeToUtf8Bytes(builtInMeteor, ModPackageJson.Options);
        if (!currentBytes.SequenceEqual(expectedBuiltIn))
        {
            // Only the exact built-in Meteor row receives a pre-r423 content fingerprint.
            legacyWeapons = weapons;
            return false;
        }

        legacyWeapons = weapons.Select(weapon =>
            string.Equals(weapon.Id, "meteor", StringComparison.OrdinalIgnoreCase)
                ? weapon with
                {
                    CarriedMassKg = null,
                    CarriedMassDataStatus = "Unknown",
                    CarriedMassSourceUrl = string.Empty
                }
                : weapon).ToArray();
        return true;
    }

    private static bool TryRestorePreR351Mi24pCannonCorrection(
        UnitDefinition[] units,
        WeaponDefinition[] weapons,
        out UnitDefinition[] legacyUnits,
        out WeaponDefinition[] legacyWeapons)
    {
        UnitDefinition? mi24p = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, "mi24p", StringComparison.OrdinalIgnoreCase));
        bool hasCorrectedCannon = mi24p is not null
            && mi24p.DefaultLoadout.Any(entry => string.Equals(entry.WeaponId, "gsh30_2k", StringComparison.OrdinalIgnoreCase))
            && mi24p.CompatibleWeaponIds.Contains("gsh30_2k", StringComparer.OrdinalIgnoreCase)
            && weapons.Any(weapon => string.Equals(weapon.Id, "gsh30_2k", StringComparison.OrdinalIgnoreCase));
        if (!hasCorrectedCannon)
        {
            legacyUnits = units;
            legacyWeapons = weapons;
            return false;
        }

        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, "mi24p", StringComparison.OrdinalIgnoreCase)
                ? unit with
                {
                    DefaultLoadout = unit.DefaultLoadout.Select(entry =>
                        string.Equals(entry.WeaponId, "gsh30_2k", StringComparison.OrdinalIgnoreCase)
                            ? entry with { WeaponId = "gsh23l" }
                            : entry).ToArray(),
                    CompatibleWeaponIds = unit.CompatibleWeaponIds
                        .Select(id => string.Equals(id, "gsh30_2k", StringComparison.OrdinalIgnoreCase) ? "gsh23l" : id)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToArray(),
                    Notes = "武装运输直升机，含 23mm 机炮。"
                }
                : unit).ToArray();
        legacyWeapons = weapons.Where(weapon =>
            !string.Equals(weapon.Id, "gsh30_2k", StringComparison.OrdinalIgnoreCase)).ToArray();
        return true;
    }

    private static bool TryRestorePreR352Mi24pRotorPowerProfile(
        UnitDefinition[] units,
        out UnitDefinition[] legacyUnits)
    {
        UnitDefinition? mi24p = units.SingleOrDefault(unit =>
            string.Equals(unit.Id, "mi24p", StringComparison.OrdinalIgnoreCase));
        if (mi24p?.AircraftConfig is not { } currentConfig)
        {
            legacyUnits = units;
            return false;
        }

        AircraftConfig genericConfig = SimulationWorld.GetAircraftConfig(mi24p with { AircraftConfig = null });
        AircraftConfig expectedCurrentConfig = DataCatalog.ApplyMi24pRotorPowerProfile(genericConfig);
        if (currentConfig != expectedCurrentConfig)
        {
            // Do not guess through modded or otherwise changed Mi-24P flight data.
            legacyUnits = units;
            return false;
        }

        legacyUnits = units.Select(unit =>
            string.Equals(unit.Id, "mi24p", StringComparison.OrdinalIgnoreCase)
                ? unit with { AircraftConfig = genericConfig }
                : unit).ToArray();
        return true;
    }

    private static WeaponDefinition[] RestorePreR256PropulsionMetadata(WeaponDefinition[] weapons) => weapons
        .Select(weapon => weapon.Id switch
        {
            "aim7f" or "aim9x" or "r77" or "mica" or "vl_mica_rf" or "vl_mica_ir" => weapon with
            {
                PropulsionType = WeaponPropulsionType.Unknown,
                PropulsionTypeDataStatus = "Unknown",
                PropulsionTypeSourceUrl = string.Empty
            },
            _ => weapon
        })
        .ToArray();

    private static UnitDefinition[] RestorePreR268A10FuelCapacity(UnitDefinition[] units) => units
        .Select(unit => string.Equals(unit.Id, "a10c", StringComparison.OrdinalIgnoreCase)
            && unit.AircraftConfig is { } config
                ? unit with
                {
                    AircraftConfig = config with
                    {
                        FuelMassKg = DataCatalog.LegacyA10cFuelMassBeforeR268Kg,
                        DataStatus = DataCatalog.A10cFamilyGeometryDataStatus,
                        ReferenceSourceUrl = DataCatalog.A10cFamilyGeometrySourceUrl,
                        ReferenceConditions = DataCatalog.A10cFamilyGeometryConditions
                    }
                }
                : unit)
        .ToArray();

    private static UnitDefinition[] RestorePreR265Su35FuelCapacity(UnitDefinition[] units) => units
        .Select(unit => string.Equals(unit.Id, "su35s", StringComparison.OrdinalIgnoreCase)
            && unit.AircraftConfig is { } config
                ? unit with
                {
                    AircraftConfig = config with
                    {
                        FuelMassKg = 6_800.0,
                        DataStatus = LegacySu35SDataStatusBeforeR265,
                        ReferenceConditions = LegacySu35SReferenceConditionsBeforeR265
                    }
                }
                : unit)
        .ToArray();

    private static WeaponDefinition[] RestorePreR258Aim7fPropulsionMetadata(WeaponDefinition[] weapons) => weapons
        .Select(weapon => string.Equals(weapon.Id, "aim7f", StringComparison.OrdinalIgnoreCase)
            ? weapon with
            {
                PropulsionType = WeaponPropulsionType.Unknown,
                PropulsionTypeDataStatus = "Unknown",
                PropulsionTypeSourceUrl = string.Empty
            }
            : weapon)
        .ToArray();

    private static byte[] SerializeWeaponsV24(WeaponDefinition[] weapons)
    {
        using JsonDocument document = JsonDocument.Parse(JsonSerializer.SerializeToUtf8Bytes(weapons, ModPackageJson.Options));
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartArray();
            foreach (JsonElement weapon in document.RootElement.EnumerateArray())
            {
                writer.WriteStartObject();
                foreach (JsonProperty property in weapon.EnumerateObject())
                {
                    if (property.Name is nameof(WeaponDefinition.PropulsionType)
                        or nameof(WeaponDefinition.PropulsionTypeDataStatus)
                        or nameof(WeaponDefinition.PropulsionTypeSourceUrl))
                        continue;

                    writer.WritePropertyName(property.Name);
                    property.Value.WriteTo(writer);
                }
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
        }
        return stream.ToArray();
    }

    private static byte[] Hash(byte[] bytes)
    {
        using SHA256 sha256 = SHA256.Create();
        return sha256.ComputeHash(bytes);
    }

    private static string ToHex(byte[] bytes) => string.Concat(bytes.Select(value => value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture)));
}

public sealed class ModManifest
{
    public int SchemaVersion { get; set; } = 1;
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public int RequiredCatalogSchema { get; set; } = 1;
    public List<ModDependency> Dependencies { get; set; } = new();
}

public sealed record ModDependency(string Id, string Version);
public sealed record ModPackageIdentity(string Id, string Version, string ContentSha256);
public sealed record ModLoadDiagnostic(string ModId, string FileName, string Message);
public sealed record ModInventoryEntry(string Id, string Name, string Version, bool IsEnabled, bool IsValid, string Status);

public sealed class LoadedModPackage
{
    public ModManifest Manifest { get; }
    public ModPackageIdentity Identity { get; }
    public IReadOnlyList<UnitDefinition> Units { get; }
    public IReadOnlyList<WeaponDefinition> Weapons { get; }
    public IReadOnlyList<UnitCostProfile> UnitPriceOverrides { get; }
    public IReadOnlyList<WeaponCostProfile> WeaponPriceOverrides { get; }

    internal LoadedModPackage(ModManifest manifest, ModPackageIdentity identity,
        IEnumerable<UnitDefinition> units, IEnumerable<WeaponDefinition> weapons,
        IEnumerable<UnitCostProfile>? unitPriceOverrides = null,
        IEnumerable<WeaponCostProfile>? weaponPriceOverrides = null)
    {
        Manifest = manifest;
        Identity = identity;
        Units = Array.AsReadOnly(units.ToArray());
        Weapons = Array.AsReadOnly(weapons.ToArray());
        UnitPriceOverrides = Array.AsReadOnly((unitPriceOverrides ?? Array.Empty<UnitCostProfile>()).ToArray());
        WeaponPriceOverrides = Array.AsReadOnly((weaponPriceOverrides ?? Array.Empty<WeaponCostProfile>()).ToArray());
    }
}

public sealed class ModCatalogLoadResult
{
    public SimulationContentCatalog? Catalog { get; }
    public IReadOnlyList<LoadedModPackage> Packages { get; }
    public IReadOnlyList<ModLoadDiagnostic> Diagnostics { get; }
    public bool Succeeded => Catalog is not null && Diagnostics.Count == 0;

    internal ModCatalogLoadResult(SimulationContentCatalog? catalog,
        IEnumerable<LoadedModPackage> packages, IEnumerable<ModLoadDiagnostic> diagnostics)
    {
        Catalog = catalog;
        Packages = Array.AsReadOnly(packages.ToArray());
        Diagnostics = Array.AsReadOnly(diagnostics.ToArray());
    }
}

public sealed record ModProviderOperationResult(bool Succeeded, bool IsSupported, string Message)
{
    public static ModProviderOperationResult Unsupported(string operation) =>
        new(false, false, $"当前离线模组提供方不支持 {operation}；没有模拟 Workshop 成功状态。");
}

/// <summary>Platform-neutral content contract consumed by the application, never by SimulationWorld.</summary>
public interface IModProvider
{
    string LocationDescription { get; }
    IReadOnlyList<ModInventoryEntry> GetInventory();
    ModCatalogLoadResult LoadEnabledCatalog();
    ModProviderOperationResult SetEnabled(string modId, bool enabled);
    Task<ModProviderOperationResult> SubscribeAsync(string publishedFileId, CancellationToken cancellationToken = default);
    Task<ModProviderOperationResult> DownloadAsync(string publishedFileId, CancellationToken cancellationToken = default);
    Task<ModProviderOperationResult> UpdateAsync(string publishedFileId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Real local-folder provider for offline play. It persists enabled package IDs only after the
/// full dependency set and data catalog validate; Workshop-only actions return unsupported.
/// </summary>
public sealed class LocalModProvider : IModProvider
{
    private const string EnabledFileName = "enabled-mods.json";
    private readonly string _root;

    public string RootPath => _root;
    public string LocationDescription => _root;

    public IReadOnlyList<ModInventoryEntry> GetInventory()
    {
        if (!TryReadEnabled(out string[] enabledIds, out string readError))
            return new[] { new ModInventoryEntry("", "模组启用清单", "", false, false, readError) };

        IReadOnlyList<ModInventoryEntry> inventory = ModPackageLoader.ScanInstalled(_root, enabledIds);
        ModCatalogLoadResult result = ModPackageLoader.Load(_root, enabledIds);
        var effective = new HashSet<string>(result.Packages.Select(package => package.Manifest.Id), StringComparer.OrdinalIgnoreCase);
        var configured = new HashSet<string>(enabledIds, StringComparer.OrdinalIgnoreCase);
        var diagnostics = result.Diagnostics.GroupBy(diagnostic => diagnostic.ModId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => string.Join("；", group.Select(item => item.Message)), StringComparer.OrdinalIgnoreCase);
        return inventory.Select(entry => diagnostics.TryGetValue(entry.Id, out string? diagnostic)
            ? entry with { IsEnabled = configured.Contains(entry.Id) || effective.Contains(entry.Id), IsValid = false, Status = diagnostic }
            : entry with { IsEnabled = configured.Contains(entry.Id) || effective.Contains(entry.Id) }).ToArray();
    }

    public LocalModProvider(string root)
    {
        if (string.IsNullOrWhiteSpace(root))
            throw new ArgumentException("模组目录不能为空。", nameof(root));
        _root = Path.GetFullPath(root);
    }

    public ModCatalogLoadResult LoadEnabledCatalog()
    {
        if (!TryReadEnabled(out string[] enabled, out string error))
            return new ModCatalogLoadResult(null, Array.Empty<LoadedModPackage>(),
                new[] { new ModLoadDiagnostic("", EnabledFileName, error) });
        return ModPackageLoader.Load(_root, enabled);
    }

    public ModProviderOperationResult SetEnabled(string modId, bool enabled)
    {
        if (!ModPackageLoader.IsValidPackageId(modId))
            return new ModProviderOperationResult(false, true, "模组 ID 无效。");
        if (!TryReadEnabled(out string[] current, out string error))
            return new ModProviderOperationResult(false, true, error);

        var next = new HashSet<string>(current, StringComparer.OrdinalIgnoreCase);
        if (enabled)
            next.Add(modId);
        else
            next.Remove(modId);
        string[] proposed = next.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray();
        ModCatalogLoadResult validation = ModPackageLoader.Load(_root, proposed);
        if (!validation.Succeeded)
            return new ModProviderOperationResult(false, true, string.Join("；", validation.Diagnostics.Select(item => item.Message)));

        try
        {
            Directory.CreateDirectory(_root);
            if (File.Exists(_root) || (File.GetAttributes(_root) & FileAttributes.ReparsePoint) != 0)
                return new ModProviderOperationResult(false, true, "模组目录必须是普通本地目录。");
            string enabledPath = Path.Combine(_root, EnabledFileName);
            if (File.Exists(enabledPath) && (File.GetAttributes(enabledPath) & FileAttributes.ReparsePoint) != 0)
                return new ModProviderOperationResult(false, true, "启用清单不能是符号链接或重解析点。");
            string temporaryPath = Path.Combine(_root, ".enabled-mods-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(temporaryPath, JsonSerializer.Serialize(proposed, ModPackageJson.Options), new UTF8Encoding(false));
                if (File.Exists(enabledPath))
                    File.Replace(temporaryPath, enabledPath, null);
                else
                    File.Move(temporaryPath, enabledPath);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
            return new ModProviderOperationResult(true, true,
                enabled ? "模组和依赖已验证并将在新战场生效。" : "模组已从启用集合移除；当前战场不会被热改写。");
        }
        catch (Exception exception)
        {
            return new ModProviderOperationResult(false, true, "写入本地模组启用清单失败：" + exception.Message);
        }
    }

    public Task<ModProviderOperationResult> SubscribeAsync(string publishedFileId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ModProviderOperationResult.Unsupported("Workshop 订阅"));

    public Task<ModProviderOperationResult> DownloadAsync(string publishedFileId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ModProviderOperationResult.Unsupported("Workshop 下载"));

    public Task<ModProviderOperationResult> UpdateAsync(string publishedFileId, CancellationToken cancellationToken = default) =>
        Task.FromResult(ModProviderOperationResult.Unsupported("Workshop 更新"));

    private bool TryReadEnabled(out string[] enabled, out string error)
    {
        enabled = Array.Empty<string>();
        error = string.Empty;
        try
        {
            if (!Directory.Exists(_root))
                return true;
            if ((File.GetAttributes(_root) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("模组目录不能是符号链接或重解析点。");
            string path = Path.Combine(_root, EnabledFileName);
            if (!File.Exists(path))
                return true;
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("启用清单不能是符号链接或重解析点。");
            byte[] bytes = ModPackageLoader.ReadConfigurationFile(path);
            string[]? parsed = JsonSerializer.Deserialize<string[]>(new UTF8Encoding(false, true).GetString(bytes), ModPackageJson.Options);
            enabled = parsed ?? throw new InvalidDataException("启用清单 JSON 为空。");
            if (enabled.Length > ModPackageLoader.MaximumEnabledPackages
                || enabled.Any(string.IsNullOrWhiteSpace)
                || enabled.Distinct(StringComparer.OrdinalIgnoreCase).Count() != enabled.Length)
                throw new InvalidDataException("启用清单包含空白、重复或过多的模组 ID。");
            return true;
        }
        catch (Exception exception)
        {
            error = "读取本地模组启用清单失败：" + exception.Message;
            return false;
        }
    }
}

/// <summary>
/// Reads only bounded JSON data files from a mod folder. No assemblies, scripts, arbitrary
/// paths, reflection hooks, or simulation callbacks are loaded from package content.
/// </summary>
public static class ModPackageLoader
{
    public const int SupportedManifestSchema = 1;
    public const int SupportedCatalogSchema = 1;
    public const int MaximumManifestBytes = 64 * 1024;
    public const int MaximumDefinitionFileBytes = 4 * 1024 * 1024;
    public const int MaximumEnabledPackages = 64;
    public const int MaximumDefinitionsPerFile = 512;
    public const int MaximumConfigurationBytes = 16 * 1024;

    /// <summary>
    /// Computes the same package-content identity used by Load without deserializing or
    /// rebuilding the catalog. This is intended for optimistic-concurrency checks after
    /// a package has already been fully validated in the current session.
    /// </summary>
    public static bool TryGetPackageContentSha256(string packageDirectory, out string contentSha256, out string reason)
    {
        contentSha256 = string.Empty;
        if (string.IsNullOrWhiteSpace(packageDirectory))
        {
            reason = "模组目录路径为空。";
            return false;
        }

        try
        {
            string directory = Path.GetFullPath(packageDirectory);
            if (!Directory.Exists(directory) || IsReparsePoint(directory))
                throw new InvalidDataException("模组目录不存在或是符号链接/重解析点。");
            ValidatePackageFiles(directory);
            byte[] manifestBytes = ReadBoundedFile(Path.Combine(directory, "manifest.json"), MaximumManifestBytes);
            byte[] unitsBytes = ReadOptionalDefinitionFile(directory, "units.json");
            byte[] weaponsBytes = ReadOptionalDefinitionFile(directory, "weapons.json");
            byte[] pricesBytes = ReadOptionalDefinitionFile(directory, "prices.json");
            contentSha256 = HashPackage(manifestBytes, unitsBytes, weaponsBytes, pricesBytes);
            reason = string.Empty;
            return true;
        }
        catch (Exception exception)
        {
            reason = "读取模组内容身份失败：" + exception.Message;
            return false;
        }
    }

    private sealed record DiscoveredPackage(string DirectoryPath, ModManifest Manifest, byte[] ManifestBytes);
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static ModCatalogLoadResult Load(string packagesRoot, IEnumerable<string> enabledModIds)
    {
        var diagnostics = new List<ModLoadDiagnostic>();
        var loaded = new List<LoadedModPackage>();
        string[] enabled = (enabledModIds ?? Array.Empty<string>()).Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (string.IsNullOrWhiteSpace(packagesRoot))
            return Failure("", "", "模组目录路径为空。");

        string root;
        try { root = Path.GetFullPath(packagesRoot); }
        catch (Exception exception) { return Failure("", "", "模组目录路径无效：" + exception.Message); }
        if (!Directory.Exists(root))
            return enabled.Length > 0 ? Failure("", "", "启用列表中指定了模组，但本地模组目录不存在。")
                : new ModCatalogLoadResult(SimulationContentCatalog.BuiltIn, loaded, diagnostics);
        if (IsReparsePoint(root))
            return Failure("", "", "模组根目录不能是符号链接或重解析点。");

        Dictionary<string, DiscoveredPackage> discovered;
        try
        {
            discovered = Discover(root, diagnostics);
        }
        catch (Exception exception)
        {
            return Failure("", "", "扫描本地模组失败：" + exception.Message);
        }
        if (enabled.Length > MaximumEnabledPackages)
            return Failure("", "", $"启用模组数超过上限 {MaximumEnabledPackages}。");
        if (enabled.Any(id => !IsValidModId(id)))
            return Failure("", "", "启用列表包含无效的模组 ID。");

        // A broken package that is not selected must not disable unrelated content.
        // If it is a selected root, preserve its concrete manifest diagnostic below.
        var enabledSet = new HashSet<string>(enabled, StringComparer.OrdinalIgnoreCase);
        diagnostics.RemoveAll(diagnostic => !enabledSet.Contains(diagnostic.ModId));
        if (enabled.Length == 0)
            return new ModCatalogLoadResult(SimulationContentCatalog.BuiltIn, loaded, diagnostics);

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var order = new List<DiscoveredPackage>();
        foreach (string id in enabled.OrderBy(value => value, StringComparer.OrdinalIgnoreCase))
        {
            if (!discovered.TryGetValue(id, out DiscoveredPackage? package))
                diagnostics.Add(new ModLoadDiagnostic(id, "manifest.json", "启用的模组未安装或其清单 ID 不匹配。"));
            else if (!Visit(package))
                break;
        }
        if (diagnostics.Count != 0)
            return new ModCatalogLoadResult(null, loaded, diagnostics);

        foreach (DiscoveredPackage package in order)
        {
            try
            {
                ValidatePackageFiles(package.DirectoryPath);
                byte[] unitsBytes = ReadOptionalDefinitionFile(package.DirectoryPath, "units.json");
                byte[] weaponsBytes = ReadOptionalDefinitionFile(package.DirectoryPath, "weapons.json");
                byte[] pricesBytes = ReadOptionalDefinitionFile(package.DirectoryPath, "prices.json");
                ValidateRequiredConfigurationProperties(unitsBytes, "units.json",
                    "Id", "Name", "Country", "ServicePeriod", "Kind", "HitPoints", "MaxSpeedKph",
                    "DetectionKm", "SignatureScale", "HasRwr", "HasEcm", "Hardpoints",
                    "DefaultLoadout", "CompatibleWeaponIds", "Notes", "PublicSourceUrl");
                ValidateRequiredConfigurationProperties(weaponsBytes, "weapons.json",
                    "Id", "Name", "Role", "RangeKm", "SpeedKmPerSecond", "WarheadKg",
                    "BaseHitChance", "CooldownSeconds", "InterceptsBallistic", "Guidance", "PublicSourceUrl");
                UnitDefinition[] units = unitsBytes.Length == 0 ? Array.Empty<UnitDefinition>()
                    : Deserialize<UnitDefinition[]>(unitsBytes, "units.json")
                        ?? throw new InvalidDataException("units.json 根节点不能为 null；请提供定义数组或省略文件。");
                WeaponDefinition[] weapons = weaponsBytes.Length == 0 ? Array.Empty<WeaponDefinition>()
                    : Deserialize<WeaponDefinition[]>(weaponsBytes, "weapons.json")
                        ?? throw new InvalidDataException("weapons.json 根节点不能为 null；请提供定义数组或省略文件。");
                EconomyPricingFile pricing = DeserializePricingFile(pricesBytes);
                if (units.Length > MaximumDefinitionsPerFile || weapons.Length > MaximumDefinitionsPerFile
                    || pricing.Units.Length > MaximumDefinitionsPerFile || pricing.Weapons.Length > MaximumDefinitionsPerFile)
                    throw new InvalidDataException($"每个 JSON 文件最多包含 {MaximumDefinitionsPerFile} 条定义。");
                string contentHash = HashPackage(package.ManifestBytes, unitsBytes, weaponsBytes, pricesBytes);
                loaded.Add(new LoadedModPackage(package.Manifest,
                    new ModPackageIdentity(package.Manifest.Id, package.Manifest.Version, contentHash), units, weapons,
                    pricing.Units, pricing.Weapons));
            }
            catch (Exception exception)
            {
                diagnostics.Add(new ModLoadDiagnostic(package.Manifest.Id, "units.json / weapons.json / prices.json", exception.Message));
                return new ModCatalogLoadResult(null, loaded, diagnostics);
            }
        }

        if (diagnostics.Count != 0)
            return new ModCatalogLoadResult(null, loaded, diagnostics);

        try
        {
            ValidatePackageDefinitions(loaded);
            SimulationContentCatalog catalog = SimulationContentCatalog.WithPackages(loaded);
            return new ModCatalogLoadResult(catalog, loaded, diagnostics);
        }
        catch (Exception exception)
        {
            foreach (LoadedModPackage package in loaded)
                diagnostics.Add(new ModLoadDiagnostic(package.Manifest.Id, "units.json / weapons.json / prices.json", exception.Message));
            if (diagnostics.Count == 0)
                diagnostics.Add(new ModLoadDiagnostic("", "units.json / weapons.json / prices.json", exception.Message));
            return new ModCatalogLoadResult(null, loaded, diagnostics);
        }

        bool Visit(DiscoveredPackage package)
        {
            string id = package.Manifest.Id;
            if (visited.Contains(id))
                return true;
            if (!visiting.Add(id))
            {
                diagnostics.Add(new ModLoadDiagnostic(id, "manifest.json", "模组依赖关系形成循环。"));
                return false;
            }
            foreach (ModDependency dependency in package.Manifest.Dependencies)
            {
                if (!discovered.TryGetValue(dependency.Id, out DiscoveredPackage? dependencyPackage))
                {
                    diagnostics.Add(new ModLoadDiagnostic(id, "manifest.json", $"缺少依赖模组：{dependency.Id} {dependency.Version}。"));
                    return false;
                }
                if (!string.Equals(dependencyPackage.Manifest.Version, dependency.Version, StringComparison.Ordinal))
                {
                    diagnostics.Add(new ModLoadDiagnostic(id, "manifest.json", $"依赖版本不兼容：需要 {dependency.Id} {dependency.Version}，实际为 {dependencyPackage.Manifest.Version}。"));
                    return false;
                }
                if (!Visit(dependencyPackage))
                    return false;
            }
            visiting.Remove(id);
            visited.Add(id);
            order.Add(package);
            if (order.Count > MaximumEnabledPackages)
            {
                diagnostics.Add(new ModLoadDiagnostic(id, "manifest.json", $"启用模组及其依赖超过上限 {MaximumEnabledPackages}。"));
                return false;
            }
            return true;
        }
    }

    public static IReadOnlyList<ModInventoryEntry> ScanInstalled(string packagesRoot, IEnumerable<string>? enabledModIds = null)
    {
        if (string.IsNullOrWhiteSpace(packagesRoot))
            return new[] { new ModInventoryEntry("", "模组目录", "", false, false, "模组目录路径为空。") };
        string root;
        try { root = Path.GetFullPath(packagesRoot); }
        catch (Exception exception) { return new[] { new ModInventoryEntry("", "模组目录", "", false, false, exception.Message) }; }
        if (!Directory.Exists(root))
            return Array.Empty<ModInventoryEntry>();

        var diagnostics = new List<ModLoadDiagnostic>();
        Dictionary<string, DiscoveredPackage> packages;
        try { packages = Discover(root, diagnostics); }
        catch (Exception exception) { return new[] { new ModInventoryEntry("", "模组目录", "", false, false, exception.Message) }; }
        var enabled = new HashSet<string>(enabledModIds ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        var entries = packages.Values.Select(package => new ModInventoryEntry(
            package.Manifest.Id, package.Manifest.Name, package.Manifest.Version, enabled.Contains(package.Manifest.Id), true, "已发现" )).ToList();
        entries.AddRange(diagnostics.Select(diagnostic => new ModInventoryEntry(
            diagnostic.ModId, diagnostic.ModId, "", enabled.Contains(diagnostic.ModId), false,
            diagnostic.Message)));
        return entries.OrderBy(entry => entry.Id, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static Dictionary<string, DiscoveredPackage> Discover(string root, List<ModLoadDiagnostic> diagnostics)
    {
        var result = new Dictionary<string, DiscoveredPackage>(StringComparer.OrdinalIgnoreCase);
        foreach (string directory in Directory.EnumerateDirectories(root).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            if (IsReparsePoint(directory))
            {
                diagnostics.Add(new ModLoadDiagnostic(Path.GetFileName(directory), "", "模组包目录不能是符号链接或重解析点。"));
                continue;
            }
            string manifestPath = Path.Combine(directory, "manifest.json");
            if (!File.Exists(manifestPath))
                continue;
            try
            {
                byte[] bytes = ReadBoundedFile(manifestPath, MaximumManifestBytes);
                ModManifest? manifest = Deserialize<ModManifest>(bytes, "manifest.json");
                if (manifest is null || !IsValidModId(manifest.Id) || !string.Equals(manifest.Id, Path.GetFileName(directory), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("manifest.json 中的 ID 必须是有效值，且与所在目录名称一致。");
                if (manifest.SchemaVersion != SupportedManifestSchema)
                    throw new InvalidDataException($"不支持的模组清单版本：{manifest.SchemaVersion}。");
                if (manifest.RequiredCatalogSchema != SupportedCatalogSchema)
                    throw new InvalidDataException($"模组要求目录 schema {manifest.RequiredCatalogSchema}，当前支持 {SupportedCatalogSchema}。");
                if (string.IsNullOrWhiteSpace(manifest.Name) || manifest.Name.Length > 128 || !IsVersion(manifest.Version))
                    throw new InvalidDataException("模组名称或语义版本无效。");
                manifest.Id = manifest.Id.ToLowerInvariant();
                if (manifest.Dependencies is null || manifest.Dependencies.Count > MaximumEnabledPackages
                    || manifest.Dependencies.Any(dependency => dependency is null || !IsValidModId(dependency.Id) || !IsVersion(dependency.Version))
                    || manifest.Dependencies.Select(dependency => dependency.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != manifest.Dependencies.Count)
                    throw new InvalidDataException("依赖列表包含无效、重复或过多的项。");
                if (!result.TryAdd(manifest.Id, new DiscoveredPackage(directory, manifest, bytes)))
                    throw new InvalidDataException("存在重复的模组 ID。");
            }
            catch (Exception exception)
            {
                diagnostics.Add(new ModLoadDiagnostic(Path.GetFileName(directory), "manifest.json", exception.Message));
            }
        }
        return result;
    }

    private static void ValidatePackageFiles(string directory)
    {
        foreach (string childDirectory in Directory.EnumerateDirectories(directory))
            throw new InvalidDataException("数据模组暂不允许嵌套目录或外部资产目录。");

        foreach (string path in Directory.EnumerateFiles(directory))
        {
            string name = Path.GetFileName(path);
            if (IsReparsePoint(path))
                throw new InvalidDataException($"{name} 不能是符号链接或重解析点。");
            if (name.Equals("manifest.json", StringComparison.OrdinalIgnoreCase)
                || name.Equals("units.json", StringComparison.OrdinalIgnoreCase)
                || name.Equals("weapons.json", StringComparison.OrdinalIgnoreCase)
                || name.Equals("prices.json", StringComparison.OrdinalIgnoreCase))
                continue;
            if (name.Equals("README.md", StringComparison.OrdinalIgnoreCase))
            {
                if (new FileInfo(path).Length > 256 * 1024)
                    throw new InvalidDataException("README.md 超过 256 KiB 限制。");
                continue;
            }
            throw new InvalidDataException($"暂不支持模组文件 {name}；只接受 manifest.json、units.json、weapons.json、prices.json 和 README.md，不加载 DLL/脚本/任意资产。");
        }
    }

    private static void ValidatePackageDefinitions(IReadOnlyList<LoadedModPackage> packages)
    {
        var units = new Dictionary<string, UnitDefinition>(StringComparer.OrdinalIgnoreCase);
        var weapons = new Dictionary<string, WeaponDefinition>(StringComparer.OrdinalIgnoreCase);
        var packageById = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (UnitDefinition builtin in DataCatalog.Units)
            units.Add(builtin.Id, builtin);
        foreach (WeaponDefinition builtin in DataCatalog.Weapons)
            weapons.Add(builtin.Id, builtin);

        foreach (LoadedModPackage package in packages)
        {
            string prefix = package.Manifest.Id + ":";
            foreach (WeaponDefinition weapon in package.Weapons)
            {
                if (weapon is null || string.IsNullOrWhiteSpace(weapon.Id) || !weapon.Id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"模组 {package.Manifest.Id} 中每个武器 ID 必须以 '{prefix}' 开头。");
                ValidateWeapon(weapon);
                if (!weapons.TryAdd(weapon.Id, weapon))
                    throw new InvalidDataException($"武器 ID 重复或覆盖内置定义：{weapon.Id}。");
                packageById.Add(weapon.Id, package.Manifest.Id);
            }
        }

        foreach (LoadedModPackage package in packages)
        {
            string prefix = package.Manifest.Id + ":";
            foreach (UnitDefinition unit in package.Units)
            {
                if (unit is null || string.IsNullOrWhiteSpace(unit.Id) || !unit.Id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"模组 {package.Manifest.Id} 中每个单位 ID 必须以 '{prefix}' 开头。");
                ValidateUnit(unit);
                if (!units.TryAdd(unit.Id, unit))
                    throw new InvalidDataException($"单位 ID 重复或覆盖内置定义：{unit.Id}。");
                packageById.Add(unit.Id, package.Manifest.Id);
            }
        }

        foreach (LoadedModPackage package in packages)
        {
            foreach (UnitDefinition unit in package.Units)
            {
                foreach (string weaponId in unit.CompatibleWeaponIds.Concat(unit.DefaultLoadout.Select(entry => entry.WeaponId))
                    .Concat(unit.AvailableLoadoutPresets.SelectMany(preset => preset.Entries.Select(entry => entry.WeaponId))))
                {
                    if (!weapons.ContainsKey(weaponId))
                        throw new InvalidDataException($"单位 {unit.Id} 引用了不存在的武器：{weaponId}。");
                    if (packageById.TryGetValue(weaponId, out string? owner) && !string.Equals(owner, package.Manifest.Id, StringComparison.OrdinalIgnoreCase)
                        && !package.Manifest.Dependencies.Any(dependency => string.Equals(dependency.Id, owner, StringComparison.OrdinalIgnoreCase)))
                        throw new InvalidDataException($"单位 {unit.Id} 使用了 {owner} 的武器，但 manifest 未声明该依赖。");
                }

                foreach (LoadoutPreset preset in unit.AvailableLoadoutPresets)
                {
                    long occupiedStores = 0;
                    foreach (LoadoutEntry entry in preset.Entries)
                    {
                        if (!unit.CompatibleWeaponIds.Contains(entry.WeaponId, StringComparer.OrdinalIgnoreCase))
                            throw new InvalidDataException($"单位 {unit.Id} 的挂载预设 {preset.Id} 使用了未列入兼容清单的武器：{entry.WeaponId}。");

                        if (unit.Kind is UnitKind.Aircraft or UnitKind.Helicopter
                            && weapons[entry.WeaponId].Role != WeaponRole.Gun)
                            occupiedStores += entry.Count;
                    }

                    if (unit.Kind is UnitKind.Aircraft or UnitKind.Helicopter && occupiedStores > unit.Hardpoints)
                        throw new InvalidDataException($"单位 {unit.Id} 的挂载预设 {preset.Id} 占用 {occupiedStores} 个非机炮挂点，超过平台上限 {unit.Hardpoints}。");
                }
            }
        }

        var pricedUnitIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pricedWeaponIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (LoadedModPackage package in packages)
        {
            foreach (UnitCostProfile profile in package.UnitPriceOverrides)
            {
                if (profile is null || !units.ContainsKey(profile.DefinitionId))
                    throw new InvalidDataException($"价格包 {package.Manifest.Id} 引用了不存在的单位定义：{profile?.DefinitionId ?? "<null>"}。");
                if (!pricedUnitIds.Add(profile.DefinitionId))
                    throw new InvalidDataException($"多个启用模组重复为单位 {profile.DefinitionId} 提供价格；每个定义只能有一个价格所有者。");
                ValidatePriceOverrideDependency(package, profile.DefinitionId, packageById, "单位");
            }
            foreach (WeaponCostProfile profile in package.WeaponPriceOverrides)
            {
                if (profile is null || !weapons.ContainsKey(profile.DefinitionId))
                    throw new InvalidDataException($"价格包 {package.Manifest.Id} 引用了不存在的武器定义：{profile?.DefinitionId ?? "<null>"}。");
                if (!pricedWeaponIds.Add(profile.DefinitionId))
                    throw new InvalidDataException($"多个启用模组重复为武器 {profile.DefinitionId} 提供价格；每个定义只能有一个价格所有者。");
                ValidatePriceOverrideDependency(package, profile.DefinitionId, packageById, "武器");
            }
        }
    }

    private static void ValidatePriceOverrideDependency(LoadedModPackage package, string definitionId,
        IReadOnlyDictionary<string, string> packageById, string definitionType)
    {
        if (packageById.TryGetValue(definitionId, out string? owner)
            && !string.Equals(owner, package.Manifest.Id, StringComparison.OrdinalIgnoreCase)
            && !package.Manifest.Dependencies.Any(dependency =>
                string.Equals(dependency.Id, owner, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException($"模组 {package.Manifest.Id} 为 {owner} 所有的{definitionType} {definitionId} 定价，但 manifest 未声明该依赖。");
    }

    private static EconomyPricingFile DeserializePricingFile(byte[] bytes)
    {
        if (bytes.Length == 0)
            return new EconomyPricingFile();

        using JsonDocument document = JsonDocument.Parse(bytes);
        EnsureRequiredObjectProperties(document.RootElement, "prices.json", "根对象",
            "SchemaVersion", "Units", "Weapons");
        EnsureOnlyAllowedObjectProperties(document.RootElement, "prices.json", "根对象",
            "SchemaVersion", "Units", "Weapons");
        if (!TryGetPropertyIgnoreCase(document.RootElement, "SchemaVersion", out JsonElement schemaElement)
            || schemaElement.ValueKind != JsonValueKind.Number || !schemaElement.TryGetInt32(out int schemaVersion)
            || schemaVersion != EconomyPricingFile.SupportedSchemaVersion)
            throw new InvalidDataException($"prices.json schema 不受支持；当前只接受版本 {EconomyPricingFile.SupportedSchemaVersion}。");
        if (!TryGetPropertyIgnoreCase(document.RootElement, "Units", out JsonElement unitsElement)
            || unitsElement.ValueKind != JsonValueKind.Array
            || !TryGetPropertyIgnoreCase(document.RootElement, "Weapons", out JsonElement weaponsElement)
            || weaponsElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("prices.json 的 Units 和 Weapons 必须是数组。");

        ValidatePriceProfileObjects(unitsElement, "Units", "PlatformPriceUsd");
        ValidatePriceProfileObjects(weaponsElement, "Weapons", "UnitPriceUsd");
        EconomyPricingFile pricing = Deserialize<EconomyPricingFile>(bytes, "prices.json")
            ?? throw new InvalidDataException("prices.json 根对象不能为 null。");
        if (pricing.Units is null || pricing.Weapons is null)
            throw new InvalidDataException("prices.json 的 Units 和 Weapons 不能为 null。");
        foreach (UnitCostProfile profile in pricing.Units)
            ValidatePriceProfile(profile, profile?.PlatformPriceUsd ?? 0, "单位");
        foreach (WeaponCostProfile profile in pricing.Weapons)
            ValidatePriceProfile(profile, profile?.UnitPriceUsd ?? 0, "武器");
        return pricing;
    }

    private static void ValidatePriceProfileObjects(JsonElement profiles, string section, string priceProperty)
    {
        string[] allowed =
        [
            "DefinitionId", priceProperty, "Evidence", "ReferenceLowUsd", "ReferenceHighUsd",
            "ReferencePriceYear", "ReferenceCurrency", "SourceUrl", "Methodology", "SourceAccessDate",
            "ReferenceBasis", "ReferenceQuantity", "ReferenceCostType", "ReferenceInclusions"
        ];
        int index = 0;
        foreach (JsonElement profile in profiles.EnumerateArray())
        {
            string description = $"{section}[{index}]";
            EnsureRequiredObjectProperties(profile, "prices.json", description, allowed);
            EnsureOnlyAllowedObjectProperties(profile, "prices.json", description, allowed);
            index++;
        }
    }

    private static void ValidatePriceProfile(UnitCostProfile? profile, long price, string definitionType) =>
        ValidatePriceProfileFields(profile?.DefinitionId, profile?.Evidence, price,
            profile?.ReferenceLowUsd, profile?.ReferenceHighUsd, profile?.ReferencePriceYear,
            profile?.ReferenceCurrency, profile?.SourceUrl, profile?.Methodology, profile?.SourceAccessDate,
            profile?.ReferenceBasis, profile?.ReferenceQuantity, profile?.ReferenceCostType,
            profile?.ReferenceInclusions, definitionType);

    private static void ValidatePriceProfile(WeaponCostProfile? profile, long price, string definitionType) =>
        ValidatePriceProfileFields(profile?.DefinitionId, profile?.Evidence, price,
            profile?.ReferenceLowUsd, profile?.ReferenceHighUsd, profile?.ReferencePriceYear,
            profile?.ReferenceCurrency, profile?.SourceUrl, profile?.Methodology, profile?.SourceAccessDate,
            profile?.ReferenceBasis, profile?.ReferenceQuantity, profile?.ReferenceCostType,
            profile?.ReferenceInclusions, definitionType);

    private static void ValidatePriceProfileFields(string? definitionId, CostEvidenceKind? evidence, long price,
        long? referenceLow, long? referenceHigh, int? referenceYear, string? currency, string? sourceUrl,
        string? methodology, string? sourceAccessDate, string? referenceBasis, int? referenceQuantity,
        string? referenceCostType, string? referenceInclusions, string definitionType)
    {
        bool commonMetadataValid = !string.IsNullOrWhiteSpace(definitionId) && definitionId.Length <= 128
            && price > 0 && evidence.HasValue && Enum.IsDefined(typeof(CostEvidenceKind), evidence.Value)
            && IsBoundedText(methodology, 4096) && IsBoundedText(referenceCostType, 512)
            && IsBoundedText(referenceInclusions, 2048);
        if (!commonMetadataValid)
            throw new InvalidDataException($"{definitionType}价格必须有有效 ID、正整数价格、有效证据类型、方法说明、成本类型和包含范围。");

        if (evidence == CostEvidenceKind.Estimated)
        {
            if (referenceLow.HasValue || referenceHigh.HasValue || referenceYear.HasValue || referenceQuantity.HasValue
                || !string.IsNullOrWhiteSpace(currency) || !string.IsNullOrWhiteSpace(sourceUrl)
                || !string.IsNullOrWhiteSpace(sourceAccessDate) || !string.IsNullOrWhiteSpace(referenceBasis))
                throw new InvalidDataException($"估算{definitionType}价格不能伪装成有公开来源的发布/代理价格。");
            return;
        }

        bool sourceValid = Uri.TryCreate(sourceUrl, UriKind.Absolute, out Uri? uri)
            && uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrWhiteSpace(uri.Host) && string.IsNullOrEmpty(uri.UserInfo);
        bool dateValid = DateTime.TryParseExact(sourceAccessDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out _);
        if (!sourceValid || !dateValid || referenceLow is null or <= 0 || referenceHigh is null or <= 0
            || referenceLow > referenceHigh || referenceYear is null or < 1900 or > 2100
            || referenceQuantity is null or <= 0 || string.IsNullOrWhiteSpace(currency) || currency.Length > 64
            || string.IsNullOrWhiteSpace(referenceBasis) || referenceBasis.Length > 4096)
            throw new InvalidDataException($"发布价/代理{definitionType}价格必须包含 HTTPS 来源、访问日期、有效年份/区间/数量、币种和价格口径。");
    }

    private static bool IsBoundedText(string? value, int maximumLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maximumLength;

    private static void EnsureOnlyAllowedObjectProperties(JsonElement value, string fileName, string description,
        params string[] allowedProperties)
    {
        if (value.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException($"{fileName} {description} 必须是 JSON 对象。");
        var allowed = new HashSet<string>(allowedProperties, StringComparer.OrdinalIgnoreCase);
        foreach (JsonProperty property in value.EnumerateObject())
        {
            if (!allowed.Contains(property.Name))
                throw new InvalidDataException($"{fileName} {description} 含未知字段 {property.Name}。");
        }
    }

    internal static void ValidateBuiltInDefinitions()
    {
        foreach (WeaponDefinition weapon in DataCatalog.Weapons)
            ValidateWeapon(weapon);
        foreach (UnitDefinition unit in DataCatalog.Units)
            ValidateUnit(unit);
    }

    private static void ValidateRequiredConfigurationProperties(byte[] bytes, string fileName, params string[] requiredProperties)
    {
        if (bytes.Length == 0)
            return;

        using JsonDocument document = JsonDocument.Parse(bytes);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException($"{fileName} 根节点必须是定义数组；空定义请使用 [] 或省略文件。");

        int index = 0;
        foreach (JsonElement definition in document.RootElement.EnumerateArray())
        {
            EnsureRequiredObjectProperties(definition, fileName, $"第 {index + 1} 条定义", requiredProperties);
            if (string.Equals(fileName, "units.json", StringComparison.OrdinalIgnoreCase)
                && TryGetPropertyIgnoreCase(definition, "Kind", out JsonElement kindValue)
                && kindValue.ValueKind == JsonValueKind.String
                && Enum.TryParse(kindValue.GetString(), ignoreCase: true, out UnitKind kind)
                && (kind is UnitKind.Aircraft or UnitKind.Helicopter))
            {
                if (!TryGetPropertyIgnoreCase(definition, "AircraftConfig", out JsonElement aircraftConfig)
                    || aircraftConfig.ValueKind != JsonValueKind.Object)
                    throw new InvalidDataException($"units.json 第 {index + 1} 条航空单位缺少 AircraftConfig 对象。");

                EnsureRequiredObjectProperties(aircraftConfig, fileName, $"第 {index + 1} 条 AircraftConfig",
                    "WingAreaM2", "ReferenceMassKg", "FuelMassKg", "MilitaryThrustNewton");
                if (TryGetPropertyIgnoreCase(aircraftConfig, "PublicSpeedEnvelope", out JsonElement envelope)
                    && envelope.ValueKind == JsonValueKind.Array)
                {
                    int pointIndex = 0;
                    foreach (JsonElement point in envelope.EnumerateArray())
                    {
                        EnsureRequiredObjectProperties(point, fileName,
                            $"第 {index + 1} 条 AircraftConfig.PublicSpeedEnvelope[{pointIndex}]",
                            "AltitudeKm", "MaximumTrueAirspeedKph", "MaximumMach", "Conditions");
                        pointIndex++;
                    }
                }
            }
            index++;
        }
    }

    private static void EnsureRequiredObjectProperties(JsonElement value, string fileName, string description,
        params string[] requiredProperties)
    {
        if (value.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException($"{fileName} {description} 必须是 JSON 对象。");

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (JsonProperty property in value.EnumerateObject())
        {
            if (!names.Add(property.Name))
                throw new InvalidDataException($"{fileName} {description} 含重复字段 {property.Name}。");
        }
        foreach (string property in requiredProperties)
        {
            if (!names.Contains(property))
                throw new InvalidDataException($"{fileName} {description} 缺少必需字段 {property}。");
        }
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement value, string name, out JsonElement result)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in value.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    result = property.Value;
                    return true;
                }
            }
        }
        result = default;
        return false;
    }

    private static void ValidateWeapon(WeaponDefinition weapon)
    {
        bool isElectronicWarfarePod = weapon.Role == WeaponRole.ElectronicWarfarePod;
        if (string.IsNullOrWhiteSpace(weapon.Name) || string.IsNullOrWhiteSpace(weapon.Guidance)
            || !Enum.IsDefined(typeof(WeaponRole), weapon.Role)
            || !Enum.IsDefined(typeof(WeaponPropulsionType), weapon.PropulsionType)
            || (weapon.ElectronicWarfareFunctions & ~(ElectronicWarfareFunction.RadarNoiseJamming
                | ElectronicWarfareFunction.RadarDeceptionJamming | ElectronicWarfareFunction.CommunicationsJamming
                | ElectronicWarfareFunction.NavigationJamming | ElectronicWarfareFunction.ElectronicSupport
                | ElectronicWarfareFunction.AntiRadiationSupport | ElectronicWarfareFunction.CounterUavControlJamming)) != 0
            || (weapon.PropulsionType == WeaponPropulsionType.Unknown
                ? !string.Equals(weapon.PropulsionTypeDataStatus, "Unknown", StringComparison.Ordinal)
                    || !string.IsNullOrWhiteSpace(weapon.PropulsionTypeSourceUrl)
                : !IsPublishedPropulsionDataStatus(weapon.PropulsionTypeDataStatus)
                    || !IsPublicHttpSource(weapon.PropulsionTypeSourceUrl))
            || !FiniteInRange(weapon.RangeKm, isElectronicWarfarePod ? 0.0 : 0.000001, 100000.0)
            || !FiniteInRange(weapon.SpeedKmPerSecond, 0.0, 20.0)
            || !FiniteInRange(weapon.WarheadKg, 0.0, 1000000.0)
            || !FiniteInRange(weapon.BaseHitChance, 0.0, 1.0)
            || !FiniteInRange(weapon.CooldownSeconds, 0.0, 86400.0)
            || !FiniteInRange(weapon.MaximumEngagementAltitudeKm, 0.0, 1000.0)
            || !FiniteInRange(weapon.RadarJammingRadiusKm, 0.0, 100000.0)
            || !FiniteInRange(weapon.RadarJammingEffect, 0.0, 1.0)
            || !FiniteInRange(weapon.CommunicationJammingRadiusKm, 0.0, 100000.0)
            || !FiniteInRange(weapon.CommunicationJammingEffect, 0.0, 1.0)
            || !FiniteInRange(weapon.NavigationJammingRadiusKm, 0.0, 100000.0)
            || !FiniteInRange(weapon.NavigationJammingEffect, 0.0, 1.0)
            || (weapon.CarriedMassKg.HasValue && !FiniteInRange(weapon.CarriedMassKg.Value, 0.0, 1000000.0))
            || !IsValidAircraftWeaponLaunchEnvelope(weapon)
            || (!isElectronicWarfarePod && (weapon.SpeedKmPerSecond <= 0.0 || weapon.CooldownSeconds <= 0.0))
            || (isElectronicWarfarePod && (weapon.RangeKm != 0.0 || weapon.SpeedKmPerSecond != 0.0
                || weapon.WarheadKg != 0.0 || weapon.BaseHitChance != 0.0 || weapon.CooldownSeconds != 0.0)))
            throw new InvalidDataException($"武器定义 {weapon.Id} 含无效枚举、空名称/制导文本或越界数值。");
    }

    private static bool IsValidAircraftWeaponLaunchEnvelope(WeaponDefinition weapon)
    {
        AircraftWeaponLaunchEnvelope? envelope = weapon.AircraftLaunchEnvelope;
        if (envelope is null)
            return true;

        bool hasNumericBound = envelope.MinimumAltitudeKm.HasValue || envelope.MaximumAltitudeKm.HasValue
            || envelope.MinimumMach.HasValue || envelope.MaximumMach.HasValue
            || envelope.MinimumTargetRangeKm.HasValue || envelope.MinimumTargetRangeConditionAltitudeKm.HasValue;
        bool hasConditionalMinimumRange = envelope.MinimumTargetRangeKm.HasValue
            == envelope.MinimumTargetRangeConditionAltitudeKm.HasValue;
        return hasNumericBound
            && (!envelope.MinimumAltitudeKm.HasValue || FiniteInRange(envelope.MinimumAltitudeKm.Value, 0.0, 100.0))
            && (!envelope.MaximumAltitudeKm.HasValue || FiniteInRange(envelope.MaximumAltitudeKm.Value, 0.0, 100.0))
            && (!envelope.MinimumMach.HasValue || FiniteInRange(envelope.MinimumMach.Value, 0.0, 10.0))
            && (!envelope.MaximumMach.HasValue || FiniteInRange(envelope.MaximumMach.Value, 0.0, 10.0))
            && (!envelope.MinimumAltitudeKm.HasValue || !envelope.MaximumAltitudeKm.HasValue
                || envelope.MinimumAltitudeKm.Value <= envelope.MaximumAltitudeKm.Value)
            && (!envelope.MinimumMach.HasValue || !envelope.MaximumMach.HasValue
                || envelope.MinimumMach.Value <= envelope.MaximumMach.Value)
            && hasConditionalMinimumRange
            && (!envelope.MinimumTargetRangeKm.HasValue
                || (FiniteInRange(envelope.MinimumTargetRangeKm.Value, 0.0, 100000.0)
                    && envelope.MinimumTargetRangeKm.Value <= weapon.RangeKm))
            && (!envelope.MinimumTargetRangeConditionAltitudeKm.HasValue
                || FiniteInRange(envelope.MinimumTargetRangeConditionAltitudeKm.Value, 0.0, 100.0))
            && !string.IsNullOrWhiteSpace(envelope.Conditions)
            && !string.IsNullOrWhiteSpace(envelope.DataStatus)
            && !string.Equals(envelope.DataStatus, "Unknown", StringComparison.Ordinal)
            && IsPublicHttpSource(envelope.SourceUrl);
    }

    private static bool IsPublicHttpSource(string? source)
    {
        return Uri.TryCreate(source, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && !string.IsNullOrWhiteSpace(uri.Host);
    }

    private static bool IsPublishedPropulsionDataStatus(string? status)
    {
        return string.Equals(status, "Published", StringComparison.Ordinal)
            || string.Equals(status, "Published family-level", StringComparison.Ordinal);
    }

    private static void ValidateUnit(UnitDefinition unit)
    {
        if (unit.InfraredSearchTrack is not null && !unit.InfraredSearchTrack.IsValid)
            throw new InvalidDataException("IRST配置无效：" + unit.Id);
        double[] unitValues =
        {
            unit.CommunicationJammingRadiusKm, unit.CommunicationJammingEffect,
            unit.ActiveSonarDetectionKm, unit.PassiveSonarDetectionKm, unit.SonarSignatureScale,
            unit.SubmergedDepthKm, unit.FuelEnduranceMinutes, unit.DataLinkJammingResistance,
            unit.AirDefenseCoordinationRangeKm, unit.NavigationJammingRadiusKm, unit.NavigationJammingEffect,
            unit.ResupplyTimeMultiplier, unit.MaintenanceRadiusKm, unit.MaintenanceRateHitPointsPerMinute,
            unit.CommunicationRelayRangeKm, unit.DataLinkJammingResistanceBonus, unit.InfraredSignatureScale,
            unit.MaximumCargoMassKg, unit.LaserDesignationRangeKm
        };
        if (string.IsNullOrWhiteSpace(unit.Name) || string.IsNullOrWhiteSpace(unit.Country)
            || !Enum.IsDefined(typeof(UnitKind), unit.Kind)
            || !FiniteInRange(unit.HitPoints, 0.000001, 100000000.0)
            || !FiniteInRange(unit.MaxSpeedKph, 0.0, 20000.0)
            || !FiniteInRange(unit.DetectionKm, 0.0, 100000.0)
            || !FiniteInRange(unit.SignatureScale, 0.000001, 1000000.0)
            || unit.Hardpoints < 0 || unit.Hardpoints > 256
            || unit.AutoEngagementChannels < 0 || unit.AutoEngagementChannels > 256
            || unit.AutoMissilesPerTarget < 0 || unit.AutoMissilesPerTarget > 64
            || unit.RadarTrackChannels < 0 || unit.RadarTrackChannels > 512
            || !FiniteInRange(unit.DefaultAltitudeKm, 0.0, 100.0)
            || unit.DefaultCountermeasureCount < 0 || unit.DefaultCountermeasureCount > 10000
            || !FiniteInRange(unit.ElectronicWarfareRadiusKm, 0.0, 100000.0)
            || !FiniteInRange(unit.ElectronicWarfareEffect, 0.0, 1.0)
            || !FiniteInRange(unit.RwrDetectionKm, 0.0, 100000.0)
            || !FiniteInRange(unit.RwrCoverageDegrees, 0.0, 360.0)
            || !FiniteInRange(unit.RadarAzimuthDegrees, 0.0, 360.0)
            || !FiniteInRange(unit.RadarRotationPeriodSeconds, 0.0, 100000.0)
            || !FiniteInRange(unit.RadarBeamWidthDegrees, 0.0, 360.0)
            || !Enum.IsDefined(typeof(RadarBand), unit.RadarBand)
            || (unit.RadarFunctions & ~(RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch
                | RadarFunction.FireControl | RadarFunction.MissileWarning | RadarFunction.BallisticTracking
                | RadarFunction.Identification | RadarFunction.GroundSearch)) != 0
            || !Enum.IsDefined(typeof(RadarRecognitionCapability), unit.RadarRecognition)
            || !Enum.IsDefined(typeof(RwrBearingResolution), unit.RwrBearingResolution)
            || !Enum.IsDefined(typeof(RwrEmitterRecognition), unit.RwrEmitterRecognition)
            || !Enum.IsDefined(typeof(RadarScanMechanism), unit.RadarScanMechanism)
            || !Enum.IsDefined(typeof(SensorModality), unit.SensorModality)
            || !Enum.IsDefined(typeof(SonarMode), unit.SonarMode)
            || (unit.SupportsLaserDesignation != (unit.LaserDesignationRangeKm > 0.0))
            || (unit.ElectronicWarfareFunctions & ~(ElectronicWarfareFunction.RadarNoiseJamming
                | ElectronicWarfareFunction.RadarDeceptionJamming | ElectronicWarfareFunction.CommunicationsJamming
                | ElectronicWarfareFunction.NavigationJamming | ElectronicWarfareFunction.ElectronicSupport
                | ElectronicWarfareFunction.AntiRadiationSupport | ElectronicWarfareFunction.CounterUavControlJamming)) != 0
            || !Enum.IsDefined(typeof(AirDefenseComponentRole), unit.AirDefenseRole)
            || unit.DefaultLoadout is null || unit.CompatibleWeaponIds is null || unit.AvailableLoadoutPresets is null
            || unit.DefaultLoadout.Count > 128 || unit.CompatibleWeaponIds.Count > 256 || unit.AvailableLoadoutPresets.Count > 128
            || unitValues.Any(value => !FiniteInRange(value, 0.0, 100000000.0))
            || (unit.MaximumCargoMassKg > 0.0
                && (unit.Kind is not (UnitKind.LogisticsVehicle or UnitKind.Aircraft or UnitKind.Helicopter)
                    || string.IsNullOrWhiteSpace(unit.MaximumCargoMassDataStatus)
                    || !IsPublicHttpSource(unit.MaximumCargoMassSourceUrl)))
            || unit.AvailableLoadoutPresets.Any(preset => preset is null || preset.Entries is null || preset.Entries.Count > 128))
            throw new InvalidDataException($"单位定义 {unit.Id} 含无效枚举、空名称或越界参数。");

        if (unit.Notes is null || unit.Notes.Length > 16_384)
            throw new InvalidDataException($"单位定义 {unit.Id} 的 Notes 缺失或超过 16,384 个字符。");
        if (unit.PublicSourceUrl is null || unit.PublicSourceUrl.Length > 2_048
            || (!string.IsNullOrWhiteSpace(unit.PublicSourceUrl) && !IsPublicHttpSource(unit.PublicSourceUrl)))
            throw new InvalidDataException($"单位定义 {unit.Id} 的公开来源必须为空或不超过 2,048 个字符的绝对 HTTP(S) URL。");

        if (unit.Kind == UnitKind.Radar && unit.RadarFunctions == RadarFunction.None)
            throw new InvalidDataException($"雷达单位 {unit.Id} 缺少 RadarFunctions；无功能的雷达节点不能进入战场目录。");

        if (unit.DefaultLoadout.Concat(unit.AvailableLoadoutPresets.SelectMany(preset => preset.Entries))
            .Any(entry => entry is null || string.IsNullOrWhiteSpace(entry.WeaponId) || entry.Count < 0 || entry.Count > 10000))
            throw new InvalidDataException($"单位定义 {unit.Id} 的挂载列表无效。");
        if (unit.CompatibleWeaponIds.Any(string.IsNullOrWhiteSpace)
            || unit.CompatibleWeaponIds.Distinct(StringComparer.OrdinalIgnoreCase).Count() != unit.CompatibleWeaponIds.Count)
            throw new InvalidDataException($"单位定义 {unit.Id} 的兼容武器列表含空白或重复 ID。");

        if (unit.LoadoutPresets is { Count: > 0 } && unit.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
            throw new InvalidDataException($"非航空单位 {unit.Id} 不能声明航空挂载预设。");
        if (unit.AvailableLoadoutPresets.Count > 0)
        {
            var presetIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (LoadoutPreset preset in unit.AvailableLoadoutPresets)
            {
                if (!IsValidLoadoutPresetId(preset.Id)
                    || string.Equals(preset.Id, "default", StringComparison.OrdinalIgnoreCase)
                    || !presetIds.Add(preset.Id))
                    throw new InvalidDataException($"单位 {unit.Id} 的挂载预设编号无效、重复或保留：{preset.Id}。");
                if (string.IsNullOrWhiteSpace(preset.Name) || preset.Name.Length > 128
                    || preset.Description is null || preset.Description.Length > 2048
                    || preset.Entries.Count > 128
                    || preset.Entries.Any(entry => entry is null || string.IsNullOrWhiteSpace(entry.WeaponId)
                        || entry.Count < 1 || entry.Count > 10000)
                    || preset.Entries.Select(entry => entry.WeaponId)
                        .Distinct(StringComparer.OrdinalIgnoreCase).Count() != preset.Entries.Count)
                    throw new InvalidDataException($"单位 {unit.Id} 的挂载预设 {preset.Id} 含无效名称、说明或重复/越界武器条目。");
            }
        }

        bool isAircraft = unit.Kind is UnitKind.Aircraft or UnitKind.Helicopter;
        if (isAircraft && unit.MaxSpeedKph <= 0.0)
            throw new InvalidDataException($"航空单位 {unit.Id} 的 MaxSpeedKph 必须是正数（km/h）。");

        AircraftConfig? config = unit.AircraftConfig;
        if (isAircraft && config is null)
            throw new InvalidDataException($"航空单位 {unit.Id} 缺少 AircraftConfig；模组飞机不能静默回退到通用估算配置。");
        if (config is not null)
        {
            try
            {
                SimulationWorld.ValidateAircraftConfig(config, unit);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidDataException($"单位定义 {unit.Id} 的 AircraftConfig 校验失败：{exception.Message}", exception);
            }
        }
    }

    private static bool FiniteInRange(double value, double minimum, double maximum) =>
        double.IsFinite(value) && value >= minimum && value <= maximum;

    private static bool IsValidLoadoutPresetId(string? id) =>
        !string.IsNullOrWhiteSpace(id)
        && id.Length <= 48
        && id[0] is >= 'a' and <= 'z' or >= '0' and <= '9'
        && id.All(character => character is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_');

    private static byte[] ReadOptionalDefinitionFile(string directory, string fileName)
    {
        string path = Path.Combine(directory, fileName);
        if (!File.Exists(path))
            return Array.Empty<byte>();
        if (IsReparsePoint(path))
            throw new InvalidDataException($"{fileName} 不能是符号链接或重解析点。");
        return ReadBoundedFile(path, MaximumDefinitionFileBytes);
    }

    private static byte[] ReadBoundedFile(string path, int maximumBytes)
    {
        var info = new FileInfo(path);
        if (info.Length <= 0 || info.Length > maximumBytes)
            throw new InvalidDataException($"文件大小必须在 1..{maximumBytes} 字节之间。");
        byte[] bytes = File.ReadAllBytes(path);
        if (bytes.Length != info.Length || bytes.Length > maximumBytes)
            throw new InvalidDataException("文件在读取期间发生变化或超过大小限制。");
        _ = StrictUtf8.GetString(bytes);
        return bytes;
    }

    private static T? Deserialize<T>(byte[] bytes, string fileName)
    {
        if (bytes.Length == 0)
            return default;
        try { return JsonSerializer.Deserialize<T>(StrictUtf8.GetString(bytes), ModPackageJson.Options); }
        catch (Exception exception) { throw new InvalidDataException($"{fileName} JSON 无效：{exception.Message}", exception); }
    }

    private static string HashPackage(byte[] manifest, byte[] units, byte[] weapons, byte[] prices)
    {
        using var stream = new MemoryStream();
        WritePart(stream, "manifest.json", manifest);
        WritePart(stream, "units.json", units);
        WritePart(stream, "weapons.json", weapons);
        // Preserve the historical package identity exactly when the optional price file is absent.
        if (prices.Length != 0)
            WritePart(stream, "prices.json", prices);
        using SHA256 sha256 = SHA256.Create();
        byte[] hash = sha256.ComputeHash(stream.ToArray());
        return string.Concat(hash.Select(value => value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture)));
    }

    private static void WritePart(Stream stream, string name, byte[] content)
    {
        byte[] nameBytes = Encoding.UTF8.GetBytes(name + "\n");
        stream.Write(nameBytes, 0, nameBytes.Length);
        byte[] size = Encoding.ASCII.GetBytes(content.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\n");
        stream.Write(size, 0, size.Length);
        stream.Write(content, 0, content.Length);
    }

    private static bool IsValidModId(string? id) => !string.IsNullOrWhiteSpace(id)
        && id.Length <= 64 && id.All(IsAsciiLetterOrDigit)
        && IsAsciiAlphaNumeric(id[0]);

    internal static bool IsValidPackageId(string? id) => IsValidModId(id);

    internal static byte[] ReadConfigurationFile(string path) => ReadBoundedFile(path, MaximumConfigurationBytes);

    private static bool IsVersion(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 32)
            return false;
        string[] parts = value.Split('.');
        return parts.Length == 3 && parts.All(part => part.Length > 0 && part.All(IsAsciiDigit)
            && int.TryParse(part, out int parsed) && parsed >= 0);
    }

    private static bool IsAsciiLetterOrDigit(char value) =>
        value is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '.' or '_' or '-';

    private static bool IsAsciiAlphaNumeric(char value) =>
        value is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9';

    private static bool IsAsciiDigit(char value) => value is >= '0' and <= '9';

    private static bool IsReparsePoint(string path)
    {
        try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
        catch (FileNotFoundException) { return false; }
    }

    private static ModCatalogLoadResult Failure(string id, string file, string message) =>
        new(null, Array.Empty<LoadedModPackage>(), new[] { new ModLoadDiagnostic(id, file, message) });
}

internal static class ModPackageJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        MaxDepth = 32,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };
}
