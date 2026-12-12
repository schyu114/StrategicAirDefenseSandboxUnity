using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace StrategicAirDefenseSandbox;

public enum CostEvidenceKind
{
	Published,
	Proxy,
	Estimated
}

public enum BudgetLedgerEntryKind
{
	Purchase,
	Refund,
	ScenarioGrant,
	Income,
	Research,
	ResearchCancellation,
	AircraftOrder,
	AircraftOrderFulfillment,
	AircraftOrderRefund,
	UnitKillReward,
	StrategicTargetReward
}

public enum BudgetCostLineKind
{
	Platform,
	Weapon
}

/// <summary>
/// Cost metadata lives beside the immutable content catalog, not in UI name tables.
/// A null reference value means the cost is an explicit game estimate, not a claimed
/// procurement price. The ledger uses USD-equivalent game credits; each profile preserves its source year and declares whether the amount is inflation-adjusted.
/// </summary>
public sealed record UnitCostProfile(
	string DefinitionId,
	long PlatformPriceUsd,
	CostEvidenceKind Evidence,
	long? ReferenceLowUsd,
	long? ReferenceHighUsd,
	int? ReferencePriceYear,
	string ReferenceCurrency,
	string SourceUrl,
	string Methodology,
	string SourceAccessDate = "",
	string ReferenceBasis = "",
	int? ReferenceQuantity = null,
	string ReferenceCostType = "",
	string ReferenceInclusions = "");

public sealed record WeaponCostProfile(
	string DefinitionId,
	long UnitPriceUsd,
	CostEvidenceKind Evidence,
	long? ReferenceLowUsd,
	long? ReferenceHighUsd,
	int? ReferencePriceYear,
	string ReferenceCurrency,
	string SourceUrl,
	string Methodology,
	string SourceAccessDate = "",
	string ReferenceBasis = "",
	int? ReferenceQuantity = null,
	string ReferenceCostType = "",
	string ReferenceInclusions = "");

public sealed class EconomyPricingFile
{
	public const int SupportedSchemaVersion = 1;
	public int SchemaVersion { get; init; }
	public UnitCostProfile[] Units { get; init; } = Array.Empty<UnitCostProfile>();
	public WeaponCostProfile[] Weapons { get; init; } = Array.Empty<WeaponCostProfile>();
}

public sealed class UnitCostCatalog
{
	public const int CurrentPolicyVersion = 58;
	// Exact full-catalog identity stored by the shipped schema-1 technology scenario package 1.4.5.
	internal const string LegacyTechnologyScenario145Policy58Fingerprint =
		"D1C176E8DB733F34E644717DA544623EA11BAA8B26A0178AA09695EA510078F0";
	private const int LegacyPolicyVersionBeforeR727 = 1;
	private const int LegacyPolicyVersionR727 = 2;
	private const int LegacyPolicyVersionR729 = 3;
	private const int LegacyPolicyVersionR730 = 4;
	private const int LegacyPolicyVersionR731 = 5;
	private const int LegacyPolicyVersionR810 = 6;
	private const int LegacyPolicyVersionR811 = 7;
	private const int LegacyPolicyVersionR812 = 8;
	private const int LegacyPolicyVersionR813 = 9;
	private const int LegacyPolicyVersionR814 = 10;
	private const int LegacyPolicyVersionR815 = 11;
	private const int LegacyPolicyVersionR816 = 12;
	private const int LegacyPolicyVersionR817 = 13;
	private const int LegacyPolicyVersionR818 = 14;
	private const int LegacyPolicyVersionR819 = 15;
	private const int LegacyPolicyVersionR820 = 16;
	private const int LegacyPolicyVersionR821 = 17;
	private const int LegacyPolicyVersionR822 = 18;
	private const int LegacyPolicyVersionR823 = 19;
	private const int LegacyPolicyVersionR824 = 20;
	private const int LegacyPolicyVersionR825 = 21;
	private const int LegacyPolicyVersionR826 = 22;
	private const int LegacyPolicyVersionR827 = 23;
	private const int LegacyPolicyVersionR828 = 24;
	private const int LegacyPolicyVersionR829 = 25;
	private const int LegacyPolicyVersionR830 = 26;
	private const int LegacyPolicyVersionR831 = 27;
	private const int LegacyPolicyVersionR832 = 28;
	private const int LegacyPolicyVersionR833 = 29;
	private const int LegacyPolicyVersionR834 = 30;
	private const int LegacyPolicyVersionR835 = 31;
	private const int LegacyPolicyVersionR836 = 32;
	private const int LegacyPolicyVersionR837 = 33;
	private const int LegacyPolicyVersionR838 = 34;
	private const int LegacyPolicyVersionR839 = 35;
	private const int LegacyPolicyVersionBeforeR894F15e = 36;
	private const int LegacyPolicyVersionBeforeR895Typhoon = 37;
	private const int LegacyPolicyVersionBeforeR896RafaleC = 38;
	private const int LegacyPolicyVersionBeforeR897Mica = 39;
	private const int LegacyPolicyVersionBeforeR898Aim9x = 40;
	private const int LegacyPolicyVersionBeforeR899Stinger = 41;
	private const int LegacyPolicyVersionBeforeR900Agm65 = 42;
	private const int LegacyPolicyVersionBeforeR901Agm65VariantCosts = 43;
	private const int LegacyPolicyVersionBeforeR902StormShadow = 44;
	private const int LegacyPolicyVersionBeforeR903Aim54c = 45;
	private const int LegacyPolicyVersionBeforeR904Mk48Mod7 = 46;
	private const int LegacyPolicyVersionBeforeR905Aim9l = 47;
	private const int LegacyPolicyVersionBeforeR906Aim7f = 48;
	private const int LegacyPolicyVersionBeforeR907ScalpEg = 49;
	private const int LegacyPolicyVersionBeforeR908ProxyPointBounds = 50;
	private const int LegacyPolicyVersionBeforeR909HarpoonProxy = 51;
	private const int LegacyPolicyVersionBeforeR910Nsm = 52;
	private const int LegacyPolicyVersionBeforeR911Aasm = 53;
	private const int LegacyPolicyVersionBeforeR920F16EngineVariants = 54;
	private const int LegacyPolicyVersionBeforeR921M61A1AmmoProxy = 55;
	private const int LegacyPolicyVersionBeforeR922Gau8aRoundCost = 56;
	private const int LegacyPolicyVersionBeforeR923Gau22aRoundCost = 57;
	private const int EstimateMethodologyVersion = 2;
	private const string BuiltInLegacyPolicyV5Fingerprint = "E359BCFE245E31F7D0C0CB34A3A7CB1F1586E9C5610A284BF069AB5CEF1AFA8F";
	public const int GamePriceYear = 2026;
	public const string GameCurrency = "USD-equivalent credits";
	private const string AirForceFy2027WeaponProcurementSource = "https://www.af.mil/Portals/1/documents/Secretariat%20of%20the%20AF/SAF-FM/Budget%20-%202027/Budget%20docs/FY27%20Air%20Force%20Aircraft%20%20Missile%20Procurement.pdf?ver=6zKfXa_IITL18fK0xVVdIA%3D%3D";
	private const string NavyFy2027WeaponProcurementSource = "https://www.secnav.navy.mil/fmc/fmb/Documents/27pres/WPN_Book.pdf";
	private const string NavyFy2025WeaponProcurementSource = "https://www.secnav.navy.mil/fmc/fmb/Documents/25pres/WPN_Book.pdf";
	private const string ArmyFy2026MissileProcurementSource = "https://www.asafm.army.mil/Portals/72/Documents/BudgetMaterial/2026/Discretionary%20Budget/Procurement/Missile%20Procurement%20Army.pdf";
	private const string ArmyFy2027MissileProcurementSource = "https://www.asafm.army.mil/Portals/72/Documents/BudgetMaterial/2027/Discretionary%20Budget/Procurement/Missile%20Procurement%20Army.pdf";
	private const string MdaFy2026ProcurementSource = "https://comptroller.defense.gov/Portals/45/Documents/defbudget/FY2026/budget_justification/pdfs/02_Procurement/PROC_MDA_VOL2B_PB_2026.pdf";
	private const string AirForceFy2026AmmunitionProcurementSource = "https://www.saffm.hq.af.mil/Portals/84/documents/FY26/FY26%20Air%20Force%20Ammunition%20Procurement.pdf";
	private const string AirForceFy2023AmmunitionProcurementSource = "https://www.saffm.hq.af.mil/Portals/84/documents/FY23/PROCUREMENT_/FY23%20Air%20Force%20Ammunition%20Procurement.pdf?ver=daiYoNAYPd8hiS55nNJIDQ%3D%3D";
	private const string AirForceFy2027AmmunitionProcurementSource = "https://www.saffm.hq.af.mil/LinkClick.aspx?fileticket=K-8ctMZpXiw%3D&portalid=84";
	private const string AirForceFy2002Mk84P5Source = "https://www.saffm.hq.af.mil/Portals/84/documents/FY02/AFD-070223-112.pdf?ver=2016-08-19-124943-483";
	private const string BlsCpiHistoricalTableSource = "https://www.bls.gov/regions/northeast/data/consumerpriceindex_us_table.htm";
	private const string BlsCpi1995HistoricalTableSource = "https://www.bls.gov/regions/southwest/data/consumerpriceindexhistorical_us1982-84_table.pdf";
	private const string BlsCpi1988HistoricalTableSource = "https://www.bls.gov/cpi/tables/supplemental-files/historical-cpi-u-202312.pdf";
	private const string BlsCpi2024HistoricalTableSource = "https://www.bls.gov/cpi/tables/supplemental-files/historical-cpi-u-202406.pdf";
	private const string BlsCpiSeptember2026Source = "https://www.bls.gov/news.release/cpi.t01.htm";
	private const string DodFy1980AnnualReportSource = "https://history.defense.gov/Portals/70/Documents/annual_reports/1980_DoD_AR.pdf?ver=2014-06-24-150830-927";
	private const string DodFy1981AnnualReportSource = "https://history.defense.gov/Portals/70/Documents/annual_reports/1981_DoD_AR.pdf?ver=2014-06-24-150845-130";
	private const string DodFy1982AnnualReportSource = "https://history.defense.gov/Portals/70/Documents/annual_reports/1982_DoD_AR.pdf?ver=2014-06-24-150904-113";
	private const string GaoAgm65HistoricalProductionCostSource = "https://www.gao.gov/assets/nsiad-95-95.pdf";
	private const string GaoHarpoonHistoricalProductionCostSource = "https://www.gao.gov/assets/nsiad-95-95.pdf";
	private const string GaoAim54cProcurementCostSource = "https://www.gao.gov/assets/nsiad-88-104.pdf";
	private const string OnsUkCpiAllItemsD7btSource = "https://www.ons.gov.uk/economy/inflationandpriceindices/timeseries/d7bt";
	private const string BankOfEnglandUsdRatesSource = "https://www.bankofengland.co.uk/boeapps/database/Rates.asp?into=USD";
	private const string AirForceE3SentryFactSheetSource = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104504/e-3-sentry-awacs/";
	private const string AirForceGlobalStrikeB52FactSheetSource = "https://www.afgsc.af.mil/About/Fact-Sheets/Article/630716/b-52-stratofortress/";
	private const string AirForceB2FactSheetSource = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104482/b-2-spirit/";
	private const string AirForceColumbusB1bUnitCostSource = "https://www.columbus.af.mil/Portals/39/SilverWings/PDFs/2017/SW170210.pdf";
	private const string AirForceFy2027F15ExProcurementSource = "https://www.saffm.hq.af.mil/LinkClick.aspx?fileticket=QFoSTSB9KRs%3D&portalid=84";
	private const string AirForceFy2026F35ProcurementSource = "https://www.saffm.hq.af.mil/Portals/84/documents/FY26/FY26%20Air%20Force%20Aircraft%20Procurement%20Vol%20I.pdf";
	private const string AirForceFy2027C130jProcurementSource = "https://www.af.mil/Portals/1/documents/Secretariat%20of%20the%20AF/SAF-FM/Budget%20-%202027/Budget%20docs/FY27%20Air%20Force%20Aircraft%20Procurement%20Volume%20I.pdf?ver=4kiKWbFkcqsD4dDrO7-P4g%3D%3D";
	private const string ArmyCh47fBlockIILot6AwardSource = "https://www.army.mil/article/292177/the_legend_evolves_army_awards_lot_6_for_rapid_fielding_of_next_generation_ch_47f";
	private const string NavyFy2026AircraftProcurementSource = "https://www.secnav.navy.mil/fmc/fmb/Documents/26pres/APN_BA1-4_Book.pdf";
	private const string AirForceFy2026MissileProcurementSource = "https://www.saffm.hq.af.mil/Portals/84/documents/FY26/FY26%20Air%20Force%20Missile%20Procurement.pdf";
	private const string AirForceFy2023AircraftProcurementSource = "https://www.saffm.hq.af.mil/Portals/84/documents/FY23/PROCUREMENT_/FY23%20Air%20Force%20Aircraft%20Procurement%20Vol%20I.pdf?ver=G7mDgA6gGUT-vbPL4Xs1jA%3D%3D";
	private const string NavyFy2024Fa18efAircraftProcurementSource = "https://www.secnav.navy.mil/fmc/fmb/Documents/24pres/APN_BA1-4_Book.pdf";
	private const string GaoFy2005F22FlyawayCostSource = "https://www.gao.gov/assets/gao-05-304.pdf";
	private const string AirForceF15EagleFactSheetCostSource = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104501/f-15-eagle/";
	private const string AirForceF15EStrikeEagleFactSheetCostSource = "https://www.af.mil/News/Article/104499/f-15e-strike-eagle/";
	private const string ParliamentTyphoonProjectCostSource = "https://publications.parliament.uk/pa/cm201011/cmselect/cmpubacc/860/86004.htm";
	private const string ParliamentStormShadowGrossBookValueSource = "https://publications.parliament.uk/pa/cm201011/cmhansrd/cm110517/text/110517w0001.htm";
	private const string ParliamentRafaleUnitCostSource = "https://www.assemblee-nationale.fr/12/rap-info/i1922.asp";
	private const string ParliamentMicaUnitCostSource = "https://www.assemblee-nationale.fr/12/pdf/budget/plf2004/a1114-a06.pdf";
	private const string ParliamentScalpEgUnitCostSource = "https://www.assemblee-nationale.fr/12/budget/plf2004/b1110-a40-2.asp";
	private const string ParliamentAster30UnitCostSource = "https://www.assemblee-nationale.fr/12/budget/plf2004/a1114-06.asp";
	private const string ParliamentAasmUnitCostSource = "https://www.senat.fr/rap/a12-150-8/a12-150-8_mono.html";
	private const string EurostatHicpMonthlyIndexSource = "https://ec.europa.eu/eurostat/databrowser/view/prc_hicp_minr/default/table?lang=en";
	private const string EurostatHicpAnnualIndexSource = "https://ec.europa.eu/eurostat/api/dissemination/statistics/1.0/data/prc_hicp_aind?geo=FR&coicop=CP00&unit=INX_A_AVG&freq=A&sinceTimePeriod=2003&untilTimePeriod=2025";
	private const string InseeHicpSeptember2026Source = "https://www.insee.fr/en/statistiques/9080263";
	private const string EcbEuroReferenceRatesSource = "https://www.ecb.europa.eu/stats/policy_and_exchange_rates/euro_reference_exchange_rates/html/index.en.html";
	private const string OnsCpiAllItemsTimeSeriesSource = "https://www.ons.gov.uk/economy/inflationandpriceindices/timeseries/d7bt";
	private const string BankOfEnglandUsdSpotRatesSource = "https://www.bankofengland.co.uk/boeapps/database/Rates.asp?into=USD";
	private const string AirForceF16FightingFalconFactSheetCostSource = "https://www.jble.af.mil/About-Us/Fact-Sheets/show/Article/440839/f-16-fighting-falcon/";
	private const string OfficeHistorianIranF4eFmsCostSource = "https://history.state.gov/historicaldocuments/frus1969-76ve04/d103";
	private const string GaoF14dQuickstrikeCostSource = "https://www.gao.gov/assets/nsiad-93-287r.pdf";
	private const string GaoEa18gProcurementUnitCostSource = "https://www.gao.gov/assets/gao-10-789.pdf";
	private const string CrsEa6bHistoricalProcurementCostSource = "https://www.everycrsreport.com/files/20011203_RL30639_1642407fe01bfae3fbc14cca40ffaf7d74a90d6c.pdf";
	private const string ArmyFy2005SupplementApacheDReplacementSource = "https://comptroller.defense.gov/Portals/45/Documents/defbudget/fy2006/fy2005_supp.pdf";
	private const string AirForceFy2024CompassCallProcurementSource = "https://www.saffm.hq.af.mil/Portals/84/documents/FY24/Procurement/FY24%20Air%20Force%20Aircraft%20Procurement%20Vol%20I.pdf?ver=NMExUp6ZOJkMDUTjzBwtbA%3D%3D";

	private readonly IReadOnlyDictionary<string, UnitCostProfile> _unitsById;
	private readonly IReadOnlyDictionary<string, WeaponCostProfile> _weaponsById;
	private readonly string _legacyPolicyV1Fingerprint;
	private readonly string _legacyPolicyV2Fingerprint;
	private readonly string _legacyPolicyV3Fingerprint;
	private readonly string _legacyPolicyV4Fingerprint;
	private readonly string _legacyPolicyV5Fingerprint;
	private readonly string _legacyPolicyV6Fingerprint;
	private readonly string _legacyPolicyV7Fingerprint;
	private readonly string _legacyPolicyV8Fingerprint;
	private readonly string _legacyPolicyV9Fingerprint;
	private readonly string _legacyPolicyV10Fingerprint;
	private readonly string _legacyPolicyV11Fingerprint;
	private readonly string _legacyPolicyV12Fingerprint;
	private readonly string _legacyPolicyV13Fingerprint;
	private readonly string _legacyPolicyV14Fingerprint;
	private readonly string _legacyPolicyV15Fingerprint;
	private readonly string _legacyPolicyV16Fingerprint;
	private readonly string _legacyPolicyV17Fingerprint;
	private readonly string _legacyPolicyV18Fingerprint;
	private readonly string _legacyPolicyV19Fingerprint;
	private readonly string _legacyPolicyV20Fingerprint;
	private readonly string _legacyPolicyV21Fingerprint;
	private readonly string _legacyPolicyV22Fingerprint;
	private readonly string _legacyPolicyV23Fingerprint;
	private readonly string _legacyPolicyV24Fingerprint;
	private readonly string _legacyPolicyV25Fingerprint;
	private readonly string _legacyPolicyV26Fingerprint;
	private readonly string _legacyPolicyV27Fingerprint;
	private readonly string _legacyPolicyV28Fingerprint;
	private readonly string _legacyPolicyV29Fingerprint;
	private readonly string _legacyPolicyV30Fingerprint;
	private readonly string _legacyPolicyV31Fingerprint;
	private readonly string _legacyPolicyV32Fingerprint;
	private readonly string _legacyPolicyV33Fingerprint;
	private readonly string _legacyPolicyV34Fingerprint;
	private readonly string _legacyPolicyV35Fingerprint;
	private readonly string _legacyPolicyV36Fingerprint;
	private readonly string _legacyPolicyV37Fingerprint;
	private readonly string _legacyPolicyV38Fingerprint;
	private readonly string _legacyPolicyV39Fingerprint;
	private readonly string _legacyPolicyV40Fingerprint;
	private readonly string _legacyPolicyV41Fingerprint;
	private readonly long _legacyPolicyV41F92StingerPriceUsd;
	private readonly string _legacyPolicyV42Fingerprint;
	private readonly long _legacyPolicyV42Agm65PriceUsd;
	private readonly string _legacyPolicyV43Fingerprint;
	private readonly IReadOnlyDictionary<string, long> _legacyPolicyV43Agm65WeaponPricesUsd;
	private readonly string _legacyPolicyV44Fingerprint;
	private readonly long _legacyPolicyV44StormShadowPriceUsd;
	private readonly string _legacyPolicyV45Fingerprint;
	private readonly long _legacyPolicyV45Aim54cPriceUsd;
	private readonly string _legacyPolicyV46Fingerprint;
	private readonly long _legacyPolicyV46Mk48Mod7PriceUsd;
	private readonly string _legacyPolicyV47Fingerprint;
	private readonly long _legacyPolicyV47Aim9lPriceUsd;
	private readonly string _legacyPolicyV48Fingerprint;
	private readonly long _legacyPolicyV48Aim7fPriceUsd;
	private readonly string _legacyPolicyV49Fingerprint;
	private readonly long _legacyPolicyV49ScalpPriceUsd;
	private readonly string _legacyPolicyV50Fingerprint;
	private readonly long _legacyPolicyV50Aster30PriceUsd;
	private readonly string _legacyPolicyV51Fingerprint;
	private readonly long _legacyPolicyV51HarpoonPriceUsd;
	private readonly string _legacyPolicyV52Fingerprint;
	private readonly long _legacyPolicyV52NsmPriceUsd;
	private readonly string _legacyPolicyV53Fingerprint;
	private readonly long _legacyPolicyV53AasmPriceUsd;
	private readonly string _legacyPolicyV54Fingerprint;
	private readonly string _legacyPolicyV54FingerprintBeforeR936;
	private readonly string _legacyPolicyV55Fingerprint;
	private readonly long _legacyPolicyV55M61A1PriceUsd;
	private readonly string _legacyPolicyV56Fingerprint;
	private readonly long _legacyPolicyV56Gau8aPriceUsd;
	private readonly string _legacyPolicyV57Fingerprint;
	private readonly long _legacyPolicyV57Gau22aPriceUsd;
	private readonly string _legacyPolicyV58FingerprintBeforeR936;
	private readonly string _legacyPolicyV58FingerprintBeforeR1026Gbu38Gbu54;
	private readonly string _legacyPolicyV58FingerprintBeforeR1082F92StingerMass;
	private readonly string _legacyPolicyV58FingerprintBeforeR1081Agm114n5;
	private readonly string _legacyPolicyV58FingerprintBeforeR1079Agm114k2;
	private readonly string _legacyPolicyV58FingerprintBeforeR1078Agm114l5;

	public IReadOnlyDictionary<string, UnitCostProfile> UnitsById => _unitsById;
	public IReadOnlyDictionary<string, WeaponCostProfile> WeaponsById => _weaponsById;
	public int PolicyVersion => CurrentPolicyVersion;
	public string Fingerprint { get; }
	internal string LegacyPolicyV1Fingerprint => _legacyPolicyV1Fingerprint;
	internal string LegacyPolicyV2Fingerprint => _legacyPolicyV2Fingerprint;
	internal string LegacyPolicyV3Fingerprint => _legacyPolicyV3Fingerprint;
	internal string LegacyPolicyV4Fingerprint => _legacyPolicyV4Fingerprint;
	internal string LegacyPolicyV5Fingerprint => _legacyPolicyV5Fingerprint;
	internal string LegacyPolicyV6Fingerprint => _legacyPolicyV6Fingerprint;
	internal string LegacyPolicyV7Fingerprint => _legacyPolicyV7Fingerprint;
	internal string LegacyPolicyV8Fingerprint => _legacyPolicyV8Fingerprint;
	internal string LegacyPolicyV9Fingerprint => _legacyPolicyV9Fingerprint;
	internal string LegacyPolicyV10Fingerprint => _legacyPolicyV10Fingerprint;
	internal string LegacyPolicyV11Fingerprint => _legacyPolicyV11Fingerprint;
	internal string LegacyPolicyV12Fingerprint => _legacyPolicyV12Fingerprint;
	internal string LegacyPolicyV13Fingerprint => _legacyPolicyV13Fingerprint;
	internal string LegacyPolicyV14Fingerprint => _legacyPolicyV14Fingerprint;
	internal string LegacyPolicyV15Fingerprint => _legacyPolicyV15Fingerprint;
	internal string LegacyPolicyV16Fingerprint => _legacyPolicyV16Fingerprint;
	internal string LegacyPolicyV17Fingerprint => _legacyPolicyV17Fingerprint;
	internal string LegacyPolicyV18Fingerprint => _legacyPolicyV18Fingerprint;
	internal string LegacyPolicyV19Fingerprint => _legacyPolicyV19Fingerprint;
	internal string LegacyPolicyV20Fingerprint => _legacyPolicyV20Fingerprint;
	internal string LegacyPolicyV21Fingerprint => _legacyPolicyV21Fingerprint;
	internal string LegacyPolicyV22Fingerprint => _legacyPolicyV22Fingerprint;
	internal string LegacyPolicyV23Fingerprint => _legacyPolicyV23Fingerprint;
	internal string LegacyPolicyV24Fingerprint => _legacyPolicyV24Fingerprint;
	internal string LegacyPolicyV25Fingerprint => _legacyPolicyV25Fingerprint;
	internal string LegacyPolicyV26Fingerprint => _legacyPolicyV26Fingerprint;
	internal string LegacyPolicyV27Fingerprint => _legacyPolicyV27Fingerprint;
	internal string LegacyPolicyV28Fingerprint => _legacyPolicyV28Fingerprint;
	internal string LegacyPolicyV29Fingerprint => _legacyPolicyV29Fingerprint;
	internal string LegacyPolicyV30Fingerprint => _legacyPolicyV30Fingerprint;
	internal string LegacyPolicyV31Fingerprint => _legacyPolicyV31Fingerprint;
	internal string LegacyPolicyV32Fingerprint => _legacyPolicyV32Fingerprint;
	internal string LegacyPolicyV33Fingerprint => _legacyPolicyV33Fingerprint;
	internal string LegacyPolicyV34Fingerprint => _legacyPolicyV34Fingerprint;
	internal string LegacyPolicyV35Fingerprint => _legacyPolicyV35Fingerprint;
	internal string LegacyPolicyV36Fingerprint => _legacyPolicyV36Fingerprint;
	internal string LegacyPolicyV37Fingerprint => _legacyPolicyV37Fingerprint;
	internal string LegacyPolicyV38Fingerprint => _legacyPolicyV38Fingerprint;
	internal string LegacyPolicyV39Fingerprint => _legacyPolicyV39Fingerprint;
	internal string LegacyPolicyV40Fingerprint => _legacyPolicyV40Fingerprint;
	internal string LegacyPolicyV41Fingerprint => _legacyPolicyV41Fingerprint;
	internal long LegacyPolicyV41F92StingerPriceUsd => _legacyPolicyV41F92StingerPriceUsd;
	internal string LegacyPolicyV42Fingerprint => _legacyPolicyV42Fingerprint;
	internal long LegacyPolicyV42Agm65PriceUsd => _legacyPolicyV42Agm65PriceUsd;
	internal string LegacyPolicyV43Fingerprint => _legacyPolicyV43Fingerprint;
	internal long LegacyPolicyV43Agm65WeaponPriceUsd(string weaponId) =>
		_legacyPolicyV43Agm65WeaponPricesUsd.TryGetValue(weaponId, out long priceUsd)
			? priceUsd
			: throw new KeyNotFoundException($"No v43 AGM-65 historical price was captured for '{weaponId}'.");
	internal string LegacyPolicyV44Fingerprint => _legacyPolicyV44Fingerprint;
	internal long LegacyPolicyV44StormShadowPriceUsd => _legacyPolicyV44StormShadowPriceUsd;
	internal string LegacyPolicyV45Fingerprint => _legacyPolicyV45Fingerprint;
	internal long LegacyPolicyV45Aim54cPriceUsd => _legacyPolicyV45Aim54cPriceUsd;
	internal string LegacyPolicyV46Fingerprint => _legacyPolicyV46Fingerprint;
	internal long LegacyPolicyV46Mk48Mod7PriceUsd => _legacyPolicyV46Mk48Mod7PriceUsd;
	internal string LegacyPolicyV47Fingerprint => _legacyPolicyV47Fingerprint;
	internal long LegacyPolicyV47Aim9lPriceUsd => _legacyPolicyV47Aim9lPriceUsd;
	internal string LegacyPolicyV48Fingerprint => _legacyPolicyV48Fingerprint;
	internal long LegacyPolicyV48Aim7fPriceUsd => _legacyPolicyV48Aim7fPriceUsd;
	internal string LegacyPolicyV49Fingerprint => _legacyPolicyV49Fingerprint;
	internal long LegacyPolicyV49ScalpPriceUsd => _legacyPolicyV49ScalpPriceUsd;
	internal string LegacyPolicyV50Fingerprint => _legacyPolicyV50Fingerprint;
	internal long LegacyPolicyV50Aster30PriceUsd => _legacyPolicyV50Aster30PriceUsd;
	internal string LegacyPolicyV51Fingerprint => _legacyPolicyV51Fingerprint;
	internal long LegacyPolicyV51HarpoonPriceUsd => _legacyPolicyV51HarpoonPriceUsd;
	internal string LegacyPolicyV52Fingerprint => _legacyPolicyV52Fingerprint;
	internal long LegacyPolicyV52NsmPriceUsd => _legacyPolicyV52NsmPriceUsd;
	internal string LegacyPolicyV53Fingerprint => _legacyPolicyV53Fingerprint;
	internal long LegacyPolicyV53AasmPriceUsd => _legacyPolicyV53AasmPriceUsd;
	internal string LegacyPolicyV54Fingerprint => _legacyPolicyV54Fingerprint;
	internal string LegacyPolicyV55Fingerprint => _legacyPolicyV55Fingerprint;
	internal long LegacyPolicyV55M61A1PriceUsd => _legacyPolicyV55M61A1PriceUsd;
	internal string LegacyPolicyV56Fingerprint => _legacyPolicyV56Fingerprint;
	internal long LegacyPolicyV56Gau8aPriceUsd => _legacyPolicyV56Gau8aPriceUsd;
	internal string LegacyPolicyV57Fingerprint => _legacyPolicyV57Fingerprint;
	internal long LegacyPolicyV57Gau22aPriceUsd => _legacyPolicyV57Gau22aPriceUsd;
	internal string LegacyPolicyV58FingerprintBeforeR1026Gbu38Gbu54 => _legacyPolicyV58FingerprintBeforeR1026Gbu38Gbu54;
	internal string LegacyPolicyV58FingerprintBeforeR1082F92StingerMass => _legacyPolicyV58FingerprintBeforeR1082F92StingerMass;
	internal string LegacyPolicyV58FingerprintBeforeR1081Agm114n5 => _legacyPolicyV58FingerprintBeforeR1081Agm114n5;
	internal string LegacyPolicyV58FingerprintBeforeR1079Agm114k2 => _legacyPolicyV58FingerprintBeforeR1079Agm114k2;
	internal string LegacyPolicyV58FingerprintBeforeR1078Agm114l5 => _legacyPolicyV58FingerprintBeforeR1078Agm114l5;

	internal UnitCostCatalog(
		IEnumerable<UnitDefinition> units,
		IEnumerable<WeaponDefinition> weapons,
		string contentFingerprint,
		string legacyContentFingerprintBeforeR894F15e,
		string legacyContentFingerprintBeforeR791HelicopterLogistics,
		string legacyContentFingerprintBeforeR790CargoAircraft,
		IEnumerable<UnitCostProfile>? packageUnitPriceOverrides = null,
		IEnumerable<WeaponCostProfile>? packageWeaponPriceOverrides = null,
		bool preserveBuiltInLegacyPolicyV5Fingerprint = false,
		string legacyContentFingerprintBeforeR936 = "",
		string legacyContentFingerprintBeforeR1026Gbu38Gbu54 = "",
		string legacyContentFingerprintBeforeR1082F92StingerMass = "",
		string legacyContentFingerprintBeforeR1081Agm114n5 = "",
		string legacyContentFingerprintBeforeR1079Agm114k2 = "",
		string legacyContentFingerprintBeforeR1078Agm114l5 = "")
	{
		UnitCostProfile[] packageUnitOverrides = (packageUnitPriceOverrides ?? Array.Empty<UnitCostProfile>()).ToArray();
		WeaponCostProfile[] packageWeaponOverrides = (packageWeaponPriceOverrides ?? Array.Empty<WeaponCostProfile>()).ToArray();
		Dictionary<string, UnitCostProfile> unitProfiles = new(StringComparer.OrdinalIgnoreCase);
		foreach (UnitDefinition unit in units)
		{
			unitProfiles.Add(unit.Id, CreateEstimatedUnitProfile(unit));
		}
		string currentContentFingerprint = contentFingerprint;
		UnitCostProfile? f15eEstimatedProfile = null;
		if (unitProfiles.Remove("f15e", out UnitCostProfile? removedF15eProfile))
		{
			f15eEstimatedProfile = removedF15eProfile;
			if (string.IsNullOrWhiteSpace(legacyContentFingerprintBeforeR894F15e))
				throw new ArgumentException("A pre-R894 content fingerprint is required when the built-in F-15E is present.",
					nameof(legacyContentFingerprintBeforeR894F15e));
			contentFingerprint = legacyContentFingerprintBeforeR894F15e;
		}
		Dictionary<string, WeaponCostProfile> weaponProfiles = new(StringComparer.OrdinalIgnoreCase);
		foreach (WeaponDefinition weapon in weapons)
		{
			weaponProfiles.Add(weapon.Id, new WeaponCostProfile(
				weapon.Id,
				EstimateWeaponPrice(weapon),
				CostEvidenceKind.Estimated,
				null,
				null,
				null,
				string.Empty,
				string.Empty,
				$"Estimate policy v{EstimateMethodologyVersion}: weapon-role baseline scaled by modeled range, warhead, speed and support effects; not a published procurement value.",
				ReferenceCostType: "Estimated game-only per-item baseline",
				ReferenceInclusions: "One weapon item; not a published package or procurement price."));
		}
		ApplyPublishedWeaponReferences(weaponProfiles, includePac3Mse: false);
		IEnumerable<UnitCostProfile> legacyUnitProfiles = unitProfiles.Values
			.Where(profile => !string.Equals(profile.DefinitionId, "c130j30", StringComparison.OrdinalIgnoreCase)
				&& !string.Equals(profile.DefinitionId, "ch47f", StringComparison.OrdinalIgnoreCase));
		_legacyPolicyV2Fingerprint = ComputeFingerprint(legacyContentFingerprintBeforeR790CargoAircraft,
			LegacyPolicyVersionR727, legacyUnitProfiles, weaponProfiles.Values);
		ApplyPublishedWeaponReferences(weaponProfiles, includePac3Mse: true);
		_legacyPolicyV3Fingerprint = ComputeFingerprint(legacyContentFingerprintBeforeR790CargoAircraft,
			LegacyPolicyVersionR729, legacyUnitProfiles, weaponProfiles.Values);
		ApplyPublishedUnitReferences(unitProfiles);
		_legacyPolicyV4Fingerprint = ComputeFingerprint(legacyContentFingerprintBeforeR790CargoAircraft,
			LegacyPolicyVersionR730, legacyUnitProfiles, weaponProfiles.Values);
		ApplyPublishedF35AReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		legacyUnitProfiles = unitProfiles.Values
			.Where(profile => !string.Equals(profile.DefinitionId, "c130j30", StringComparison.OrdinalIgnoreCase)
				&& !string.Equals(profile.DefinitionId, "ch47f", StringComparison.OrdinalIgnoreCase));
		_legacyPolicyV5Fingerprint = preserveBuiltInLegacyPolicyV5Fingerprint
			&& packageUnitOverrides.Length == 0 && packageWeaponOverrides.Length == 0
			? BuiltInLegacyPolicyV5Fingerprint
			: ComputeFingerprint(legacyContentFingerprintBeforeR790CargoAircraft,
				LegacyPolicyVersionR731, legacyUnitProfiles, weaponProfiles.Values);
		ApplyPublishedSm6Reference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV6Fingerprint = ComputeFingerprint(legacyContentFingerprintBeforeR791HelicopterLogistics,
			LegacyPolicyVersionR810,
			unitProfiles.Values.Where(profile => !string.Equals(
				profile.DefinitionId, "ch47f", StringComparison.OrdinalIgnoreCase)),
			weaponProfiles.Values);
		ApplyPublishedHellfireReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV7Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR811,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyPublishedAim120dReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV8Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR812,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyPublishedAgm158cReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV9Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR813,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyAgm88Reference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV10Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR814,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyEssmBlock2Reference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV11Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR815,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyJassmErReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV12Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR816,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyRim116Reference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV13Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR817,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxySm2MrReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV14Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR818,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyPublishedThaadInterceptorReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV15Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR819,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyPublishedSm3IiaReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV16Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR820,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyEstimatedGbu31Reference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV17Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR821,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyPublishedC130j30Reference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV18Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR822,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyCh47fReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV19Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR823,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyE2dAheReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV20Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR824,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyMq9aReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV21Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR825,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyE3SentryReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV22Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR826,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyB52hReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV23Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR827,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyB2aReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV24Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR828,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyB1bReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV25Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR829,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyFa18efReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV26Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR830,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyF22aReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV27Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR831,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyF15cReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV28Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR832,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyF16cReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV29Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR833,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyA10cReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV30Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR834,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyF4eReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV31Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR835,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyF14dReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV32Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR836,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyEa18gReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV33Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR837,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyEa6bReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV34Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR838,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyAh64dReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV35Fingerprint = ComputeFingerprint(contentFingerprint, LegacyPolicyVersionR839,
			unitProfiles.Values, weaponProfiles.Values);
		ApplyProxyEa37bReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV36Fingerprint = ComputeFingerprint(legacyContentFingerprintBeforeR894F15e,
			LegacyPolicyVersionBeforeR894F15e,
			unitProfiles.Values,
			weaponProfiles.Values);
		if (f15eEstimatedProfile != null)
		{
			unitProfiles.Add(f15eEstimatedProfile.DefinitionId, f15eEstimatedProfile);
			ApplyProxyF15eReference(unitProfiles);
			ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		}
		_legacyPolicyV37Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR895Typhoon,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyTyphoonReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV38Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR896RafaleC,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyRafaleCReference(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV39Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR897Mica,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyMicaReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV40Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR898Aim9x,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyPublishedAim9xAURReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV41F92StingerPriceUsd = weaponProfiles.TryGetValue("f92_stinger", out WeaponCostProfile? legacyF92StingerPrice)
			? legacyF92StingerPrice.UnitPriceUsd
			: 0;
		_legacyPolicyV41Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR899Stinger,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyF92StingerReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV42Agm65PriceUsd = weaponProfiles.TryGetValue("agm65", out WeaponCostProfile? legacyAgm65Price)
			? legacyAgm65Price.UnitPriceUsd
			: 0;
		_legacyPolicyV42Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR900Agm65,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyAgm65Reference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV43Agm65WeaponPricesUsd = new ReadOnlyDictionary<string, long>(
			new[] { "agm65", "agm65d", "agm65g", "agm65e", "agm65f" }
				.Where(weaponProfiles.ContainsKey)
				.ToDictionary(weaponId => weaponId, weaponId => weaponProfiles[weaponId].UnitPriceUsd, StringComparer.OrdinalIgnoreCase));
		_legacyPolicyV43Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR901Agm65VariantCosts,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyAgm65VariantGroupReferences(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV44StormShadowPriceUsd = weaponProfiles.TryGetValue("storm_shadow", out WeaponCostProfile? legacyStormShadowPrice)
			? legacyStormShadowPrice.UnitPriceUsd
			: throw new InvalidOperationException("The built-in Storm Shadow weapon profile is required for the v44 price fingerprint.");
		_legacyPolicyV44Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR902StormShadow,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyStormShadowReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV45Aim54cPriceUsd = weaponProfiles.TryGetValue("aim54c", out WeaponCostProfile? legacyAim54cPrice)
			? legacyAim54cPrice.UnitPriceUsd
			: throw new InvalidOperationException("The built-in AIM-54C weapon profile is required for the v45 price fingerprint.");
		_legacyPolicyV45Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR903Aim54c,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyAim54cReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV46Mk48Mod7PriceUsd = weaponProfiles.TryGetValue("mk48_mod7", out WeaponCostProfile? legacyMk48Mod7Price)
			? legacyMk48Mod7Price.UnitPriceUsd
			: throw new InvalidOperationException("The built-in MK-48 Mod 7 weapon profile is required for the v46 price fingerprint.");
		_legacyPolicyV46Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR904Mk48Mod7,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyMk48Mod7Reference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV47Aim9lPriceUsd = weaponProfiles.TryGetValue("aim9l", out WeaponCostProfile? legacyAim9lPrice)
			? legacyAim9lPrice.UnitPriceUsd
			: throw new InvalidOperationException("The built-in AIM-9L weapon profile is required for the v47 price fingerprint.");
		_legacyPolicyV47Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR905Aim9l,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyAim9lReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV48Aim7fPriceUsd = weaponProfiles.TryGetValue("aim7f", out WeaponCostProfile? legacyAim7fPrice)
			? legacyAim7fPrice.UnitPriceUsd
			: throw new InvalidOperationException("The built-in AIM-7F weapon profile is required for the v48 price fingerprint.");
		_legacyPolicyV48Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR906Aim7f,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyAim7fReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV49ScalpPriceUsd = weaponProfiles.TryGetValue("scalp", out WeaponCostProfile? legacyScalpPrice)
			? legacyScalpPrice.UnitPriceUsd
			: throw new InvalidOperationException("The built-in SCALP-EG weapon profile is required for the v49 price fingerprint.");
		_legacyPolicyV49Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR907ScalpEg,
			unitProfiles.Values,
			weaponProfiles.Values);
		Dictionary<string, UnitCostProfile> legacyV50UnitProfiles = new(unitProfiles, StringComparer.OrdinalIgnoreCase);
		Dictionary<string, WeaponCostProfile> legacyV50WeaponProfiles = new(weaponProfiles, StringComparer.OrdinalIgnoreCase);
		ApplyFrenchHicpProxyReferences(legacyV50UnitProfiles, legacyV50WeaponProfiles,
			68.20416666666667m, "R907");
		ApplyProxyScalpEgReference(legacyV50WeaponProfiles);
		ApplyPackagePriceOverrides(legacyV50UnitProfiles, packageUnitOverrides);
		ApplyPackageWeaponPriceOverrides(legacyV50WeaponProfiles, packageWeaponOverrides);
		_legacyPolicyV50Aster30PriceUsd = legacyV50WeaponProfiles.TryGetValue("aster30", out WeaponCostProfile? legacyV50Aster30Price)
			? legacyV50Aster30Price.UnitPriceUsd
			: throw new InvalidOperationException("The built-in Aster 30 weapon profile is required for the v50 price fingerprint.");
		_legacyPolicyV50Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR908ProxyPointBounds,
			legacyV50UnitProfiles.Values,
			legacyV50WeaponProfiles.Values);
		ApplyFrenchHicpProxyReferences(unitProfiles, weaponProfiles, 84.86m, "R908");
		ApplyProxyScalpEgReference(weaponProfiles);
		ApplyProxyAster30Reference(weaponProfiles);
		ApplySinglePointProxyReferenceBounds(weaponProfiles, "storm_shadow");
		ApplySinglePointProxyReferenceBounds(weaponProfiles, "aim9l");
		ApplySinglePointProxyReferenceBounds(weaponProfiles, "aim7f");
		ApplySinglePointProxyReferenceBounds(weaponProfiles, "scalp");
		ApplySinglePointProxyReferenceBounds(weaponProfiles, "aster30");
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		Dictionary<string, UnitCostProfile> legacyV51UnitProfiles = new(unitProfiles, StringComparer.OrdinalIgnoreCase);
		Dictionary<string, WeaponCostProfile> legacyV51WeaponProfiles = new(weaponProfiles, StringComparer.OrdinalIgnoreCase);
		_legacyPolicyV51HarpoonPriceUsd = legacyV51WeaponProfiles.TryGetValue("harpoon_blk2", out WeaponCostProfile? legacyV51HarpoonPrice)
			? legacyV51HarpoonPrice.UnitPriceUsd
			: throw new InvalidOperationException("The built-in Harpoon Block II weapon profile is required for the v51 price fingerprint.");
		_legacyPolicyV51Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR909HarpoonProxy,
			legacyV51UnitProfiles.Values,
			legacyV51WeaponProfiles.Values);
		ApplyProxyHarpoonBlock2Reference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV52NsmPriceUsd = weaponProfiles.TryGetValue("nsm", out WeaponCostProfile? legacyNsmPrice)
			? legacyNsmPrice.UnitPriceUsd
			: throw new InvalidOperationException("The built-in Naval Strike Missile weapon profile is required for the v52 price fingerprint.");
		_legacyPolicyV52Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR910Nsm,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyPublishedNsmReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV53AasmPriceUsd = weaponProfiles.TryGetValue("aasm", out WeaponCostProfile? legacyAasmPrice)
			? legacyAasmPrice.UnitPriceUsd
			: throw new InvalidOperationException("The built-in AASM weapon profile is required for the v53 price fingerprint.");
		_legacyPolicyV53Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR911Aasm,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyAasmReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV54Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR920F16EngineVariants,
			unitProfiles.Values,
			weaponProfiles.Values);
		_legacyPolicyV54FingerprintBeforeR936 = string.IsNullOrWhiteSpace(legacyContentFingerprintBeforeR936)
			? string.Empty
			: ComputeFingerprint(legacyContentFingerprintBeforeR936,
				LegacyPolicyVersionBeforeR920F16EngineVariants,
				unitProfiles.Values,
				weaponProfiles.Values);
		ApplyProxyF16cEngineVariantReferences(unitProfiles);
		ApplyPackagePriceOverrides(unitProfiles, packageUnitOverrides);
		_legacyPolicyV55M61A1PriceUsd = weaponProfiles.TryGetValue("m61a1", out WeaponCostProfile? legacyM61A1Price)
			? legacyM61A1Price.UnitPriceUsd
			: throw new InvalidOperationException("The built-in M61A1 ammunition weapon profile is required for the v55 price fingerprint.");
		_legacyPolicyV55Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR921M61A1AmmoProxy,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyM61A1RoundCostReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV56Gau8aPriceUsd = weaponProfiles.TryGetValue("gau8a", out WeaponCostProfile? legacyGau8aPrice)
			? legacyGau8aPrice.UnitPriceUsd
			: throw new InvalidOperationException("The built-in GAU-8/A ammunition weapon profile is required for the v56 price fingerprint.");
		_legacyPolicyV56Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR922Gau8aRoundCost,
			unitProfiles.Values,
			weaponProfiles.Values);
		ApplyProxyGau8aRoundCostReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_legacyPolicyV57Gau22aPriceUsd = weaponProfiles.TryGetValue("gau22a", out WeaponCostProfile? legacyGau22aPrice)
			? legacyGau22aPrice.UnitPriceUsd
			: throw new InvalidOperationException("The built-in GAU-22/A ammunition weapon profile is required for the v57 price fingerprint.");
		_legacyPolicyV57Fingerprint = ComputeFingerprint(currentContentFingerprint,
			LegacyPolicyVersionBeforeR923Gau22aRoundCost,
			unitProfiles.Values,
			weaponProfiles.Values);
		CorrectFy2026AmmunitionBudgetColumnLabels(weaponProfiles);
		ApplyProxyGau22aRoundCostReference(weaponProfiles);
		ApplyPackageWeaponPriceOverrides(weaponProfiles, packageWeaponOverrides);
		_unitsById = new ReadOnlyDictionary<string, UnitCostProfile>(unitProfiles);
		_weaponsById = new ReadOnlyDictionary<string, WeaponCostProfile>(weaponProfiles);
		_legacyPolicyV1Fingerprint = ComputeLegacyPolicyFingerprint(legacyContentFingerprintBeforeR790CargoAircraft,
			LegacyPolicyVersionBeforeR727);
		Fingerprint = ComputeFingerprint(currentContentFingerprint, CurrentPolicyVersion, unitProfiles.Values,
			weaponProfiles.Values, includeGbu38Gbu54WeaponProfiles: true, includeAgm114l5WeaponProfile: true,
			includeAgm114k2WeaponProfile: true, includeAgm114n5WeaponProfile: true);
		_legacyPolicyV58FingerprintBeforeR936 = string.IsNullOrWhiteSpace(legacyContentFingerprintBeforeR936)
			? string.Empty
			: ComputeFingerprint(legacyContentFingerprintBeforeR936, CurrentPolicyVersion,
				unitProfiles.Values, weaponProfiles.Values);
		_legacyPolicyV58FingerprintBeforeR1026Gbu38Gbu54 = string.IsNullOrWhiteSpace(legacyContentFingerprintBeforeR1026Gbu38Gbu54)
			? string.Empty
			: ComputeFingerprint(legacyContentFingerprintBeforeR1026Gbu38Gbu54, CurrentPolicyVersion,
				unitProfiles.Values, weaponProfiles.Values);
		_legacyPolicyV58FingerprintBeforeR1082F92StingerMass = string.IsNullOrWhiteSpace(legacyContentFingerprintBeforeR1082F92StingerMass)
			? string.Empty
			: ComputeFingerprint(legacyContentFingerprintBeforeR1082F92StingerMass, CurrentPolicyVersion,
				unitProfiles.Values, weaponProfiles.Values, includeGbu38Gbu54WeaponProfiles: true,
				includeAgm114l5WeaponProfile: true, includeAgm114k2WeaponProfile: true,
				includeAgm114n5WeaponProfile: true);
		_legacyPolicyV58FingerprintBeforeR1081Agm114n5 = string.IsNullOrWhiteSpace(legacyContentFingerprintBeforeR1081Agm114n5)
			? string.Empty
			: ComputeFingerprint(legacyContentFingerprintBeforeR1081Agm114n5, CurrentPolicyVersion,
				unitProfiles.Values, weaponProfiles.Values,
				includeGbu38Gbu54WeaponProfiles: true, includeAgm114l5WeaponProfile: true,
				includeAgm114k2WeaponProfile: true, includeAgm114n5WeaponProfile: false);
		_legacyPolicyV58FingerprintBeforeR1079Agm114k2 = string.IsNullOrWhiteSpace(legacyContentFingerprintBeforeR1079Agm114k2)
			? string.Empty
			: ComputeFingerprint(legacyContentFingerprintBeforeR1079Agm114k2, CurrentPolicyVersion,
				unitProfiles.Values, weaponProfiles.Values,
				includeGbu38Gbu54WeaponProfiles: true, includeAgm114l5WeaponProfile: true,
				includeAgm114k2WeaponProfile: false, includeAgm114n5WeaponProfile: false);
		_legacyPolicyV58FingerprintBeforeR1078Agm114l5 = string.IsNullOrWhiteSpace(legacyContentFingerprintBeforeR1078Agm114l5)
			? string.Empty
			: ComputeFingerprint(legacyContentFingerprintBeforeR1078Agm114l5, CurrentPolicyVersion,
				unitProfiles.Values, weaponProfiles.Values, includeGbu38Gbu54WeaponProfiles: true,
				includeAgm114k2WeaponProfile: false, includeAgm114n5WeaponProfile: false);
	}

	internal bool IsCompatibleFingerprint(int policyVersion, string fingerprint)
	{
		if (string.IsNullOrWhiteSpace(fingerprint))
			return false;
		if (policyVersion == CurrentPolicyVersion)
			return string.Equals(fingerprint, Fingerprint, StringComparison.Ordinal)
				|| string.Equals(fingerprint, LegacyTechnologyScenario145Policy58Fingerprint, StringComparison.Ordinal)
				|| string.Equals(fingerprint, _legacyPolicyV58FingerprintBeforeR936, StringComparison.Ordinal)
				|| string.Equals(fingerprint, _legacyPolicyV58FingerprintBeforeR1026Gbu38Gbu54, StringComparison.Ordinal)
				|| string.Equals(fingerprint, _legacyPolicyV58FingerprintBeforeR1082F92StingerMass, StringComparison.Ordinal)
				|| string.Equals(fingerprint, _legacyPolicyV58FingerprintBeforeR1081Agm114n5, StringComparison.Ordinal)
				|| string.Equals(fingerprint, _legacyPolicyV58FingerprintBeforeR1079Agm114k2, StringComparison.Ordinal)
				|| string.Equals(fingerprint, _legacyPolicyV58FingerprintBeforeR1078Agm114l5, StringComparison.Ordinal);
		return policyVersion == LegacyPolicyVersionBeforeR727
			&& string.Equals(fingerprint, _legacyPolicyV1Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR727
			&& string.Equals(fingerprint, _legacyPolicyV2Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR729
			&& string.Equals(fingerprint, _legacyPolicyV3Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR730
			&& string.Equals(fingerprint, _legacyPolicyV4Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR731
			&& string.Equals(fingerprint, _legacyPolicyV5Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR810
			&& string.Equals(fingerprint, _legacyPolicyV6Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR811
			&& string.Equals(fingerprint, _legacyPolicyV7Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR812
			&& string.Equals(fingerprint, _legacyPolicyV8Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR813
			&& string.Equals(fingerprint, _legacyPolicyV9Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR814
			&& string.Equals(fingerprint, _legacyPolicyV10Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR815
			&& string.Equals(fingerprint, _legacyPolicyV11Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR816
			&& string.Equals(fingerprint, _legacyPolicyV12Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR817
			&& string.Equals(fingerprint, _legacyPolicyV13Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR818
			&& string.Equals(fingerprint, _legacyPolicyV14Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR819
			&& string.Equals(fingerprint, _legacyPolicyV15Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR820
			&& string.Equals(fingerprint, _legacyPolicyV16Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR821
			&& string.Equals(fingerprint, _legacyPolicyV17Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR822
			&& string.Equals(fingerprint, _legacyPolicyV18Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR823
			&& string.Equals(fingerprint, _legacyPolicyV19Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR824
			&& string.Equals(fingerprint, _legacyPolicyV20Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR825
			&& string.Equals(fingerprint, _legacyPolicyV21Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR826
			&& string.Equals(fingerprint, _legacyPolicyV22Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR827
			&& string.Equals(fingerprint, _legacyPolicyV23Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR828
			&& string.Equals(fingerprint, _legacyPolicyV24Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR829
			&& string.Equals(fingerprint, _legacyPolicyV25Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR830
			&& string.Equals(fingerprint, _legacyPolicyV26Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR831
			&& string.Equals(fingerprint, _legacyPolicyV27Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR832
			&& string.Equals(fingerprint, _legacyPolicyV28Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR833
			&& string.Equals(fingerprint, _legacyPolicyV29Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR834
			&& string.Equals(fingerprint, _legacyPolicyV30Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR835
			&& string.Equals(fingerprint, _legacyPolicyV31Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR836
			&& string.Equals(fingerprint, _legacyPolicyV32Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR837
			&& string.Equals(fingerprint, _legacyPolicyV33Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR838
			&& string.Equals(fingerprint, _legacyPolicyV34Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionR839
			&& string.Equals(fingerprint, _legacyPolicyV35Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR894F15e
			&& string.Equals(fingerprint, _legacyPolicyV36Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR895Typhoon
			&& string.Equals(fingerprint, _legacyPolicyV37Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR896RafaleC
			&& string.Equals(fingerprint, _legacyPolicyV38Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR897Mica
			&& string.Equals(fingerprint, _legacyPolicyV39Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR898Aim9x
			&& string.Equals(fingerprint, _legacyPolicyV40Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR899Stinger
			&& string.Equals(fingerprint, _legacyPolicyV41Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR900Agm65
			&& string.Equals(fingerprint, _legacyPolicyV42Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR901Agm65VariantCosts
			&& string.Equals(fingerprint, _legacyPolicyV43Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR902StormShadow
			&& string.Equals(fingerprint, _legacyPolicyV44Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR903Aim54c
			&& string.Equals(fingerprint, _legacyPolicyV45Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR904Mk48Mod7
			&& string.Equals(fingerprint, _legacyPolicyV46Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR905Aim9l
			&& string.Equals(fingerprint, _legacyPolicyV47Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR906Aim7f
			&& string.Equals(fingerprint, _legacyPolicyV48Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR907ScalpEg
			&& string.Equals(fingerprint, _legacyPolicyV49Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR908ProxyPointBounds
			&& string.Equals(fingerprint, _legacyPolicyV50Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR909HarpoonProxy
			&& string.Equals(fingerprint, _legacyPolicyV51Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR910Nsm
			&& string.Equals(fingerprint, _legacyPolicyV52Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR911Aasm
			&& string.Equals(fingerprint, _legacyPolicyV53Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR920F16EngineVariants
			&& (string.Equals(fingerprint, _legacyPolicyV54Fingerprint, StringComparison.Ordinal)
				|| string.Equals(fingerprint, _legacyPolicyV54FingerprintBeforeR936, StringComparison.Ordinal))
			|| policyVersion == LegacyPolicyVersionBeforeR921M61A1AmmoProxy
			&& string.Equals(fingerprint, _legacyPolicyV55Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR922Gau8aRoundCost
			&& string.Equals(fingerprint, _legacyPolicyV56Fingerprint, StringComparison.Ordinal)
			|| policyVersion == LegacyPolicyVersionBeforeR923Gau22aRoundCost
			&& string.Equals(fingerprint, _legacyPolicyV57Fingerprint, StringComparison.Ordinal);
}

	private static void ApplyPublishedC130j30Reference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("c130j30"))
		{
			unitProfiles["c130j30"] = new UnitCostProfile(
				"c130j30", 148_000_000, CostEvidenceKind.Proxy, 148_000_000, 148_000_000, 2026, "USD",
				AirForceFy2027C130jProcurementSource,
				"Game price adopts the FY2026 six-aircraft C-130J flyaway-end-item budget cost as 2026 USD-equivalent credits, with no balance multiplier. The program line covers multiple C-130J variants, so this is a proxy for the catalog's C-130J-30, not a variant-specific contract price.",
				"2026-10-28",
				"PB 2027 Air Force P-5 Cost Analysis, C130J0 / C-130J: FY2026 six-aircraft line lists $144.000M Airframe plus $4.000M Other Government Furnished Equipment per aircraft. The same FY2026 exhibit lists one LC-130J separately at $165.000M; its remark says LC-130J is the short variant, 15 ft less than standard combat-delivery C-130J.",
				6,
				"Air Force FY2026 C-130J flyaway end-item budget unit cost; proxy for C-130J-30.",
				"One aircraft flyaway end item including airframe and listed government-furnished equipment only; excludes separately itemized spares, support, training, and program costs. Budget program line includes multiple variants and is not a lot-specific contract, FMS case, or complete support package.");
		}
	}

	private static void ApplyProxyCh47fReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("ch47f"))
		{
			unitProfiles["ch47f"] = new UnitCostProfile(
				"ch47f", 54_341_667, CostEvidenceKind.Proxy, 54_341_667, 54_341_667, 2026, "USD",
				ArmyCh47fBlockIILot6AwardSource,
				"Game price uses the rounded per-aircraft average of the U.S. Army's 2026 firm-fixed-price Lot 6 award as 2026 USD-equivalent credits, without a balance multiplier. The award is for remanufactured CH-47F Block II aircraft, so it is a procurement proxy for the catalog's generic CH-47F, not a price for a specific new-build Block I airframe.",
				"2026-10-28",
				"U.S. Army May 4, 2026 Lot 6 award announcement: $326.050M for six CH-47F Block II remanufactured cargo helicopters; aggregate award divided by six is $54,341,666.67, rounded to the nearest USD ($54,341,667).",
				6,
				"Firm-fixed-price remanufactured Block II six-aircraft lot average; proxy for generic CH-47F.",
				"The announcement gives an aggregate contract amount and quantity but does not disaggregate per-aircraft airframe, government-furnished equipment, spares, support, training, or other contract content. This is not an exact new-build CH-47F flyaway quote or a complete life-cycle/FMS package price.");
		}
	}

	private static void ApplyProxyE2dAheReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("e2d"))
		{
			unitProfiles["e2d"] = new UnitCostProfile(
				"e2d", 375_889_000, CostEvidenceKind.Proxy, 375_889_000, 375_889_000, 2026, "USD",
				NavyFy2026AircraftProcurementSource,
				"Game price adopts the U.S. Navy FY2026 E-2D AHE P-5 gross/weapon-system unit-cost estimate as 2026 USD-equivalent credits, without a balance multiplier. It is a program budget average for the catalog's generic E-2D definition, not a definitized aircraft contract unit price.",
				"2026-10-28",
				"PB 2026 Navy APN Exhibit P-5, P-1 Line 0195 / E-2D AHE: FY2026 Base Gross/Weapon System Cost $1,503.556M for 4 aircraft, reported unit cost $375.889M. FY2026 aircraft procurement justification describes the program as procuring four aircraft and associated support costs.",
				4,
				"Navy FY2026 gross/weapon-system budget unit cost; proxy for the generic E-2D AHE definition.",
				"FY2026 program-average procurement cost for one aircraft, with support costs captured in the Gross/Weapon System Cost line; not a definitized contract unit price, pure flyaway-only price, foreign military sale, or life-cycle cost. The figure is a budget estimate, not a market price.");
		}
	}

	private static void ApplyProxyMq9aReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("mq9a"))
		{
			unitProfiles["mq9a"] = new UnitCostProfile(
				"mq9a", 22_245_000, CostEvidenceKind.Proxy, 22_245_000, 22_245_000, 2022, "USD",
				AirForceFy2023AircraftProcurementSource,
				"Game price adopts the latest quantity-bearing USAF FY2023 P-5 MQ-9 flyaway end-item budget cost ($22.245M each for four FY2022 aircraft) as nominal FY2022 USD-equivalent credits, without inflation adjustment or a balance multiplier. The source uses the generic MQ-9 designation, so this is a proxy for the catalog's MQ-9A; it is a budget estimate, not an invoice or definitized contract price.",
				"2026-10-28",
				"PB 2023 Air Force Exhibit P-5, P-1 PRDTB1 / MQ-9: under Flyaway - Flyaway End Item Cost / Recurring Cost, the MQ-9 Reaper Aircraft and GFE line lists FY2021 16 aircraft at $18.939M each and FY2022 4 aircraft at $22.245M each. The later FY2022 unit value is selected.",
				4,
				"USAF FY2022 flyaway-end-item budget unit cost for one MQ-9 aircraft and listed GFE; proxy for the catalog's MQ-9A.",
				"One MQ-9 aircraft flyaway end item and the GFE represented by that cost line only. Does not include separately itemized mission kits, payloads, weaponization/modifications, production support or shutdown, DMS, training, maintenance, sustainment, or an FMS package; not a full mission-ready package price.");
		}
	}

	private static void ApplyProxyE3SentryReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("e3_sentry"))
		{
			const long referenceUnitCostUsd = 270_000_000;
			const double cpi1998AnnualAverage = 163.0;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi1998AnnualAverage, 1);
			unitProfiles["e3_sentry"] = new UnitCostProfile(
				"e3_sentry", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceUnitCostUsd, referenceUnitCostUsd, 1998, "USD",
				AirForceE3SentryFactSheetSource,
				"Game price CPI-U-normalizes the USAF-published $270M E-3 unit cost in FY1998 constant USD to September 2026 USD-equivalent credits ($558,121,472), without a game balance multiplier. This is only a transparent general-consumer-price approximation, not a defense procurement deflator, current replacement value, new-production quote, or modernization-adjusted price.",
				"2026-10-28",
				"USAF E-3 Sentry fact sheet (current as of September 2015) lists Unit Cost $270 million (fiscal 98 constant dollars). Conversion: $270,000,000 * (BLS CPI-U all-items NSA, September 2026 336.940 / 1998 annual-average CPI-U 163.0) = $558,121,472.39, rounded to nearest USD-equivalent credit.",
				1,
				"USAF published historical per-aircraft unit-cost figure, CPI-U-normalized; quantity 1 is the per-aircraft denominator and is not a disclosed procurement-lot quantity.",
				"One E-3 aircraft at the published 1998-dollar unit-cost basis, normalized only by CPI-U. The fact sheet does not identify a procurement-lot quantity, included support scope, or a current replacement price. The result is not a current E-3D/Block 40/45 production or upgrade cost, full mission-ready package, FMS case, or life-cycle cost. Sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyB52hReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("b52h"))
		{
			const long referenceUnitCostUsd = 84_000_000;
			const double cpi2012AnnualAverage = 229.594;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi2012AnnualAverage, 1);
			unitProfiles["b52h"] = new UnitCostProfile(
				"b52h", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceUnitCostUsd, referenceUnitCostUsd, 2012, "USD",
				AirForceGlobalStrikeB52FactSheetSource,
				"Game price CPI-U-normalizes the USAF-published $84M B-52H unit cost in FY2012 constant USD to September 2026 USD-equivalent credits ($123,273,953), without a game balance multiplier. This is only a transparent general-consumer-price approximation, not a defense procurement deflator or a current replacement, new-production, or modernization-adjusted price.",
				"2026-10-28",
				"Air Force Global Strike Command B-52 fact sheet (current as of November 2025) lists B-52H unit cost $84 million (fiscal 2012 constant dollars). Conversion: $84,000,000 * (BLS CPI-U all-items NSA, September 2026 336.940 / 2012 annual-average CPI-U 229.594) = $123,273,953.15, rounded to nearest USD-equivalent credit.",
				1,
				"USAF-published historical B-52H unit-cost figure, CPI-U-normalized; quantity 1 is the per-aircraft denominator and is not a disclosed procurement-lot quantity.",
				"One B-52H platform line at the published FY2012 unit-cost basis, normalized only by CPI-U. The fact sheet does not identify its procurement-lot quantity or included scope. Core separately prices the catalog's default AGM-86C stores under the game's loadout schedule; that accounting convention does not establish whether the published source figure included stores. This is not a current replacement/new-production price, upgrade cost, full support package, FMS case, or life-cycle cost. Sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyB2aReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("b2a"))
		{
			const long referenceUnitCostUsd = 1_157_000_000;
			const double cpi1998AnnualAverage = 163.0;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi1998AnnualAverage, 1);
			unitProfiles["b2a"] = new UnitCostProfile(
				"b2a", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceUnitCostUsd, referenceUnitCostUsd, 1998, "USD",
				AirForceB2FactSheetSource,
				"Game price CPI-U-normalizes the USAF-published approximate $1.157B B-2 unit cost in FY1998 constant USD to September 2026 USD-equivalent credits ($2,391,653,865), without a game balance multiplier. This is only a transparent general-consumer-price approximation, not a defense procurement deflator or a current replacement, new-production, or modernization-adjusted price.",
				"2026-10-28",
				"U.S. Air Force B-2 fact sheet (current as of May 2026) lists approximate unit cost $1.157 billion (fiscal 1998 constant dollars). Conversion: $1,157,000,000 * (BLS CPI-U all-items NSA, September 2026 336.940 / 1998 annual-average CPI-U 163.0) = $2,391,653,865, rounded to nearest USD-equivalent credit.",
				1,
				"USAF-published approximate historical B-2 per-aircraft unit-cost figure, CPI-U-normalized; quantity 1 is the per-aircraft denominator and is not a disclosed procurement-lot quantity.",
				"One B-2 platform line at the published FY1998-dollar unit-cost basis, normalized only by CPI-U. The fact sheet does not disclose a procurement-lot quantity or clarify the cost's included program/support scope. Core separately prices the catalog's default JASSM-ER stores under the game's loadout schedule; that accounting convention does not establish whether the source figure included stores. This is not a current replacement/new-production price, modernization cost, full support package, FMS case, or life-cycle cost. Sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyB1bReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("b1b"))
		{
			const long referenceUnitCostUsd = 283_100_000;
			const double cpi1998AnnualAverage = 163.0;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi1998AnnualAverage, 1);
			unitProfiles["b1b"] = new UnitCostProfile(
				"b1b", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceUnitCostUsd, referenceUnitCostUsd, 1998, "USD",
				AirForceColumbusB1bUnitCostSource,
				"Game price CPI-U-normalizes the USAF-published $283.1M B-1B unit cost in FY1998 constant USD to September 2026 USD-equivalent credits ($585,200,699), without a game balance multiplier. This is only a transparent general-consumer-price approximation, not a defense procurement deflator or a current replacement, new-production, or modernization-adjusted price.",
				"2026-10-28",
				"U.S. Air Force Columbus AFB Silver Wings publication (February 10, 2017) lists B-1B Unit Cost $283.1 million (fiscal 98 constant dollars). Conversion: $283,100,000 * (BLS CPI-U all-items NSA, September 2026 336.940 / 1998 annual-average CPI-U 163.0) = $585,200,699.39, rounded to nearest USD-equivalent credit.",
				1,
				"USAF-published historical B-1B per-aircraft unit-cost figure, CPI-U-normalized; quantity 1 is the per-aircraft denominator and is not a disclosed procurement-lot quantity.",
				"One B-1B platform line at the published FY1998-dollar unit-cost basis, normalized only by CPI-U. The fact sheet does not disclose a procurement-lot quantity or clarify included program/support costs. Core separately prices the catalog's default eight JASSM-ER stores under the game's loadout schedule; that accounting convention does not establish whether the published source figure included stores. This is not a current replacement/new-production price, modernization cost, full support package, FMS case, or life-cycle cost. CPI sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyFa18efReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("fa18ef"))
		{
			const long referenceFlyawayUnitCostUsd = 74_732_500;
			const double cpi2023AnnualAverage = 304.702;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceFlyawayUnitCostUsd * cpiSeptember2026 / cpi2023AnnualAverage, 1);
			unitProfiles["fa18ef"] = new UnitCostProfile(
				"fa18ef", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceFlyawayUnitCostUsd, referenceFlyawayUnitCostUsd, 2023, "USD",
				NavyFy2024Fa18efAircraftProcurementSource,
				"Game price CPI-U-normalizes the Navy-published FY2023 F/A-18E/F flyaway unit-cost estimate ($74.7325M for eight aircraft) to September 2026 USD-equivalent credits ($82,639,328), without a game balance multiplier. This is a historical budget estimate and general-consumer-price approximation, not a defense procurement deflator, current replacement price, definitized contract quote, or full support package.",
				"2026-10-28",
				"PB 2024 Navy P-40, P-1 LI 0145 / FA-18E/F, 1 / 0145 F/A-18 E/F MYP: FY2023 procurement quantity 8; Flyaway Unit Cost $74,732.500K. The same table lists initial spares separately and the narrative identifies the combined E/F aircraft family. CPI-U conversion: $74,732,500 * (September 2026 index 336.940 / 2023 annual-average index 304.702) = $82,639,328.10, rounded to the nearest USD-equivalent credit.",
				8,
				"U.S. Navy FY2023 F/A-18E/F MYP flyaway unit-cost budget estimate, CPI-U-normalized; source and catalog both identify the combined E/F family.",
				"One aircraft flyaway unit-cost line for the combined F/A-18E/F family. The Navy budget shows initial spares as a separate informational line and describes production engineering support and integrated logistics support separately for the final Lot 47/FY2023 aircraft; this is not a complete support, FMS, or life-cycle price. The source does not define every flyaway element and does not state whether stores represented in this game's separate loadout quote are excluded; that split is only the game's accounting convention. CPI sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyF22aReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("f22a"))
		{
			const long referenceFlyawayUnitCostUsd = 178_000_000;
			const double cpi2003AnnualAverage = 184.0;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceFlyawayUnitCostUsd * cpiSeptember2026 / cpi2003AnnualAverage, 1);
			unitProfiles["f22a"] = new UnitCostProfile(
				"f22a", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceFlyawayUnitCostUsd, referenceFlyawayUnitCostUsd, 2003, "USD",
				GaoFy2005F22FlyawayCostSource,
				"Game price CPI-U-normalizes the GAO-reported 2003 average F/A-22 unit flyaway cost ($178M) to September 2026 USD-equivalent credits ($325,952,826), without a game balance multiplier. The pre-F-22A-designation F/A-22 program value is a historical proxy for the catalog's F-22A, not a current replacement price, defense procurement deflator, or full support package.",
				"2026-10-28",
				"GAO-05-304, p. 12 / PDF p. 15: average unit flyaway cost paid for F/A-22 aircraft bought in 2003 was $178M. The report defines flyaway cost as airframe, engines, avionics, other mission equipment, and certain nonrecurring production costs; it excludes sunk development/test and whole-system logistics/construction. CPI-U conversion: $178,000,000 * (September 2026 all-items NSA index 336.940 / 2003 annual-average index 184.0) = $325,952,826.09, rounded to the nearest USD-equivalent credit.",
				1,
				"GAO-reported 2003 average F/A-22 unit flyaway cost; proxy for the catalog F-22A. The report does not provide the 2003 procurement quantity in this cost passage; quantity 1 is the per-aircraft denominator only.",
				"One historical F/A-22 flyaway-cost line, CPI-U-normalized. The GAO definition includes airframe, engines, avionics, other mission equipment, and certain nonrecurring production costs; excludes sunk development/test and whole-system logistical support/construction. The report does not define whether detachable stores represented in this game's separate loadout quote are excluded; separate game loadout accounting does not imply that source exclusion. This is not a current F-22A replacement, modernization, full support, FMS, or life-cycle price. CPI sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyF15cReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("f15c"))
		{
			const long referenceUnitCostUsd = 29_900_000;
			const double cpi1998AnnualAverage = 163.0;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi1998AnnualAverage, 1);
			unitProfiles["f15c"] = new UnitCostProfile(
				"f15c", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceUnitCostUsd, referenceUnitCostUsd, 1998, "USD",
				AirForceF15EagleFactSheetCostSource,
				"Game price CPI-U-normalizes the USAF-published F-15C/D family unit cost ($29.9M in FY1998 constant dollars) to September 2026 USD-equivalent credits ($61,806,785), without a game balance multiplier. The C/D family figure is a historical proxy for the catalog's single-seat F-15C, not an F-15C-specific current contract, replacement, or modernization price; CPI-U is a general-consumer-price approximation, not a defense procurement deflator.",
				"2026-10-28",
				"USAF F-15 Eagle fact sheet (current as of April 2019), General Characteristics: Unit Cost lists C/D models at $29.9M (fiscal year 98 constant dollars); the same sheet describes F-15C as the single-seat C model. CPI-U conversion: $29,900,000 * (September 2026 all-items NSA index 336.940 / 1998 annual-average index 163.0) = $61,806,785.28, rounded to the nearest USD-equivalent credit.",
				1,
				"USAF-published historical C/D-family unit-cost figure; proxy for catalog F-15C. The fact sheet does not disclose the procurement quantity; quantity 1 is the per-aircraft denominator only.",
				"One historical F-15C/D-family unit-cost line, CPI-U-normalized. The fact sheet does not identify a production-lot quantity or cost-element inclusion/exclusion scope, including whether stores represented by this game's separately priced default loadout are included. Separate game loadout accounting does not imply source exclusion. This is not a current new-build, replacement, modernization, full-support, FMS, or life-cycle price. CPI sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyF15eReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("f15e"))
		{
			const long referenceUnitCostUsd = 31_100_000;
			const double cpi1998AnnualAverage = 163.0;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi1998AnnualAverage, 1);
			unitProfiles["f15e"] = new UnitCostProfile(
				"f15e", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceUnitCostUsd, referenceUnitCostUsd, 1998, "USD",
				AirForceF15EStrikeEagleFactSheetCostSource,
				"Game price CPI-U-normalizes the USAF-published F-15E unit cost ($31.1M in FY1998 constant dollars) to September 2026 USD-equivalent credits ($64,287,325), without a game balance multiplier. CPI-U is a general-consumer-price approximation, not a defense procurement deflator. This historical proxy is not a current new-build, replacement, modernization, full-support, FMS, or life-cycle price.",
				"2026-10-29",
				"USAF F-15E Strike Eagle fact sheet, General Characteristics: Unit cost $31.1M (fiscal year 98 constant dollars). BLS CPI-U conversion: $31,100,000 × (September 2026 all-items NSA index 336.940 / 1998 annual-average index 163.0) = $64,287,325.153..., rounded to the nearest USD-equivalent credit.",
				1,
				"USAF-published historical F-15E unit-cost value; the sheet does not disclose procurement quantity. Quantity 1 is the per-aircraft denominator only.",
				"One historical F-15E unit-cost line, CPI-U-normalized. The fact sheet does not define cost-element inclusion/exclusion or whether stores represented by this game's separately priced loadout are included. Separate game loadout accounting does not imply source exclusion. This is not a current contract, new-build, replacement, modernization, full-support, FMS, or life-cycle price. CPI sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyF16cReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("f16c"))
			unitProfiles["f16c"] = CreateF16cProxyProfile("f16c", engineVariant: null);
	}

	private static void ApplyProxyF16cEngineVariantReferences(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		(string DefinitionId, string EngineVariant)[] variants =
		[
			("f16c_ge129", "F110-GE-129"),
			("f16c_pw229", "F100-PW-229")
		];
		foreach ((string definitionId, string engineVariant) in variants)
		{
			if (unitProfiles.ContainsKey(definitionId))
				unitProfiles[definitionId] = CreateF16cProxyProfile(definitionId, engineVariant);
		}
	}

	private static UnitCostProfile CreateF16cProxyProfile(string definitionId, string? engineVariant)
	{
		const long referenceUnitCostUsd = 18_800_000;
		const double cpi1998AnnualAverage = 163.0;
		const double cpiSeptember2026 = 336.940;
		long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi1998AnnualAverage, 1);
		bool isEngineVariantProxy = engineVariant is not null;
		string normalizedPriceText = normalizedGamePrice.ToString("N0", CultureInfo.InvariantCulture);
		string methodology = isEngineVariantProxy
			? $"Game price reuses the USAF-published F-16C/D family unit cost ($18.8M in FY1998 constant dollars) as an explicit proxy for the catalog's {engineVariant} F-16C/D engine variant. The fact sheet does not split price by Block or engine, so this is not a variant-specific price. CPI-U normalizes it to September 2026 USD-equivalent credits (${normalizedPriceText}) without a game balance multiplier; CPI-U is a general-consumer-price approximation, not a defense procurement deflator."
			: "Game price CPI-U-normalizes the USAF-published F-16C/D family unit cost ($18.8M in FY1998 constant dollars) to September 2026 USD-equivalent credits ($38,861,791), without a game balance multiplier. The C/D family figure is a historical proxy for the catalog's F-16C, not an F-16C-specific current contract, replacement, or modernization price; CPI-U is a general-consumer-price approximation, not a defense procurement deflator.";
		string referenceBasis = isEngineVariantProxy
			? $"USAF F-16 Fighting Falcon fact sheet (current as of September 2015), Unit Cost lists F-16C/D at $18.8M (fiscal year 98 constant dollars); the same sheet identifies a single pilot for F-16C. It does not break out {engineVariant} or Block 50/52+ cost. CPI-U conversion: $18,800,000 * (September 2026 all-items NSA index 336.940 / 1998 annual-average index 163.0) = $38,861,791.41, rounded to the nearest USD-equivalent credit."
			: "USAF F-16 Fighting Falcon fact sheet (current as of September 2015), Unit Cost lists F-16C/D at $18.8M (fiscal year 98 constant dollars); the same sheet identifies a single pilot for F-16C. CPI-U conversion: $18,800,000 * (September 2026 all-items NSA index 336.940 / 1998 annual-average index 163.0) = $38,861,791.41, rounded to the nearest USD-equivalent credit.";
		string referenceCostType = isEngineVariantProxy
			? $"USAF-published historical F-16C/D family unit-cost figure; proxy for the {engineVariant} engine variant because no engine-specific unit price is disclosed."
			: "USAF-published historical C/D-family unit-cost figure; proxy for catalog F-16C. The fact sheet does not disclose the procurement quantity; quantity 1 is the per-aircraft denominator only.";
		string referenceInclusions = isEngineVariantProxy
			? "One historical F-16C/D-family unit-cost line, CPI-U-normalized. The fact sheet does not identify a production-lot quantity, engine-specific price, or cost-element inclusion/exclusion scope, including whether stores represented by this game's separately priced default loadout are included. Separate game loadout accounting does not imply source exclusion. This is not a current new-build, replacement, modernization, full-support, FMS, or life-cycle price. CPI sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source
			: "One historical F-16C/D-family unit-cost line, CPI-U-normalized. The fact sheet does not identify a production-lot quantity or cost-element inclusion/exclusion scope, including whether stores represented by this game's separately priced default loadout are included. Separate game loadout accounting does not imply source exclusion. This is not a current new-build, replacement, modernization, full-support, FMS, or life-cycle price. CPI sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source;
		return new UnitCostProfile(
			definitionId, normalizedGamePrice, CostEvidenceKind.Proxy,
			referenceUnitCostUsd, referenceUnitCostUsd, 1998, "USD",
			AirForceF16FightingFalconFactSheetCostSource,
			methodology,
			"2026-10-28",
			referenceBasis,
			1,
			referenceCostType,
			referenceInclusions);
	}

	private static void ApplyProxyA10cReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("a10c"))
		{
			const long referenceUnitCostUsd = 9_800_000;
			const double cpi1998AnnualAverage = 163.0;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi1998AnnualAverage, 1);
			unitProfiles["a10c"] = new UnitCostProfile(
				"a10c", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceUnitCostUsd, referenceUnitCostUsd, 1998, "USD",
				DataCatalog.A10cFactSheetSource,
				"Game price CPI-U-normalizes the USAF A-10C fact-sheet historical unit cost ($9.8M in FY1998 constant dollars) to September 2026 USD-equivalent credits ($20,257,742), without a game balance multiplier. It is a historical proxy for the catalog A-10C, not a current replacement, modernization, or new-build price; CPI-U is a general-consumer-price approximation, not a defense procurement deflator.",
				"2026-10-28",
				"USAF A-10C Thunderbolt II fact sheet (current as of December 2020), Unit Cost: $9.8 million (fiscal 98 constant dollars). CPI-U conversion: $9,800,000 * (September 2026 all-items NSA index 336.940 / 1998 annual-average index 163.0) = $20,257,742.33, rounded to the nearest USD-equivalent credit.",
				1,
				"USAF-published historical A-10C fact-sheet unit-cost line; quantity 1 is the per-aircraft denominator only, not a disclosed procurement quantity.",
				"One historical A-10C fact-sheet unit-cost line, CPI-U-normalized. The fact sheet does not disclose production-lot quantity or cost-element inclusion/exclusion scope, including whether stores represented by this game's separately priced default loadout are included. Separate game accounting does not imply source exclusion. This is not a current replacement, modernization, full-support, FMS, or life-cycle price. CPI sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyF4eReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("f4e"))
		{
			const long referenceUnitCostUsd = 3_770_000;
			const double cpi1970AnnualAverage = 38.8;
			const double cpiSeptember2026 = 336.940;
			const string cpi1970Source = "https://www.bls.gov/cpi/tables/historical-cpi-u-201707.pdf";
			long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi1970AnnualAverage, 1);
			unitProfiles["f4e"] = new UnitCostProfile(
				"f4e", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceUnitCostUsd, referenceUnitCostUsd, 1970, "USD",
				OfficeHistorianIranF4eFmsCostSource,
				"Game price CPI-U-normalizes the U.S. Government's historical FMS unit-cost estimate given to Iran ($3.77M, the average of two estimated flyaway prices for 73 F-4E aircraft) to September 2026 USD-equivalent credits ($32,738,758). This is a historical F-4E proxy, not an actual invoice, a current contract, replacement or modernization price; CPI-U is a general-consumer-price approximation, not a defense procurement deflator.",
				"2026-10-28",
				"Foreign Relations of the United States, 1969–1976, Vol. E-4, Doc. 103 (1970-12-07), F-4s for Iran: estimated flyaway unit price $3.71M for aircraft ordered before 1970-12-31 and $3.84M after; Iran was given an FMS unit-cost estimate of $3.77M, the average of those figures for 73 aircraft. CPI-U conversion: $3,770,000 * (September 2026 all-items NSA index 336.940 / 1970 annual-average index 38.8) = $32,738,757.73, rounded to the nearest USD-equivalent credit.",
				73,
				"U.S. Government FMS unit-cost estimate; proxy for catalog F-4E, based on the mean of two estimated flyaway prices.",
				"Historical estimate for a 73-aircraft F-4E context; not a verified final sale amount or a catalog-era current price. The document does not define the full cost-element boundary, support package, or whether stores represented by this game's separately priced default loadout are included. Separate game accounting does not imply source exclusion. Not a current replacement, modernization, full-support, or life-cycle price. CPI sources: " + cpi1970Source + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyF14dReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("f14d"))
		{
			const long referenceUnitCostUsd = 43_500_000;
			const double cpi1990AnnualAverage = 130.7;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi1990AnnualAverage, 1);
			unitProfiles["f14d"] = new UnitCostProfile(
				"f14d", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceUnitCostUsd, referenceUnitCostUsd, 1990, "USD",
				GaoF14dQuickstrikeCostSource,
				"Game price CPI-U-normalizes the Navy's historical estimated F-14D Quickstrike unit procurement cost ($43.5M in FY1990 constant dollars) to September 2026 USD-equivalent credits ($112,141,469), without a game balance multiplier. Quickstrike was a proposed strike-capable F-14D variation, not the standard catalog configuration or a verified production purchase; CPI-U is a general-consumer-price approximation, not a defense procurement deflator.",
				"2026-10-28",
				"GAO/NSIAD-93-287R, Naval Aviation (1993), p. 3: GAO states the Navy's estimated F-14D Quickstrike unit procurement cost was $43.5M; p. 1, note 2, says all costs are FY1990 constant dollars. GAO describes Quickstrike as a variation of the F-14D with added ground-attack capabilities, and the Department of Defense comments state the cost/performance analysis was confined to the configuration in Grumman's Quickstrike proposal (p. 11). CPI-U conversion: $43,500,000 * (September 2026 all-items NSA index 336.940 / 1990 annual-average index 130.7) = $112,141,469.01, rounded to the nearest USD-equivalent credit.",
				1,
				"Navy estimated unit procurement cost for proposed F-14D Quickstrike; historical Proxy for the catalog F-14D. Quantity 1 is only the per-aircraft denominator; the report does not disclose the estimate's procurement-lot quantity.",
				"Historical estimate for the proposed F-14D Quickstrike configuration, not a standard F-14D production lot or actual contract. GAO reports the Navy's lifecycle comparison assumptions for attrition/replacements were not adequately supported; unit-cost inclusions, support scope, and whether stores are included are unspecified. Separate game loadout accounting does not imply source exclusion. Not a current replacement, modernization, full-support, FMS, or life-cycle price. CPI sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyEa18gReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("ea18g"))
		{
			const long referenceUnitCostUsd = 73_000_000;
			const double cpi2004AnnualAverage = 188.9;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi2004AnnualAverage, 1);
			unitProfiles["ea18g"] = new UnitCostProfile(
				"ea18g", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceUnitCostUsd, referenceUnitCostUsd, 2004, "USD",
				GaoEa18gProcurementUnitCostSource,
				"Game price CPI-U-normalizes GAO's historical Navy average EA-18G program procurement unit cost ($73M in base-year 2004 dollars) to September 2026 USD-equivalent credits ($130,209,741), with no game balance multiplier. The original estimate predates current aircraft configurations and is a historical Proxy, not a current contract, replacement, modernization, full-support, or life-cycle price. CPI-U is a general-consumer-price approximation, not a defense procurement deflator.",
				"2026-10-28",
				"GAO-10-789, p. 63 (report pagination): the Navy's average procurement unit cost was about $67M and had risen by $6M (9%) to $73M by December 2009, in base-year 2004 dollars. GAO describes the program as 88 originally planned aircraft plus 26 additional aircraft (114 total inventory/program context); it does not establish that 114 was the exact denominator underlying the reported average unit cost. CPI-U conversion: $73,000,000 * (September 2026 all-items NSA index 336.940 / 2004 annual-average index 188.9) = $130,209,741.13, rounded to the nearest USD-equivalent credit.",
				114,
				"Navy historical average EA-18G program procurement unit cost; Proxy for the current EA-18G catalog definition.",
				"GAO's historical estimate is program-average procurement cost, not a verified aircraft invoice or current exact-configuration price. Quantity 114 is only the reported program inventory context; the report does not confirm it as the calculation denominator. Cost elements, electronic-warfare pod/stores scope, support/initial spares, and other inclusions are unspecified. Separate game loadout accounting does not imply the source unit cost excludes stores. Not a current replacement, modernization, FMS package, or life-cycle cost. CPI sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyEa6bReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("ea6b"))
		{
			const long referenceLowUsd = 45_000_000;
			const long referenceHighUsd = 60_000_000;
			const long referenceMidpointUsd = (referenceLowUsd + referenceHighUsd) / 2;
			const double cpi2001AnnualAverage = 177.1;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceMidpointUsd * cpiSeptember2026 / cpi2001AnnualAverage, 1);
			unitProfiles["ea6b"] = new UnitCostProfile(
				"ea6b", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceLowUsd, referenceHighUsd, 2001, "USD",
				CrsEa6bHistoricalProcurementCostSource,
				"Game price selects the midpoint of CRS's $45M-$60M historical EA-6B unit-procurement range reported for a late-1980s production rate of 12 aircraft per year ($52.5M in constant FY2001 dollars), then CPI-U-normalizes it to September 2026 USD-equivalent credits ($99,883,399). The production rate is context only, not the calculation denominator. This is a historical Proxy for the catalog EA-6B, not a current configuration, replacement, modernization, full-support, or life-cycle price; CPI-U is a general-consumer-price approximation, not a defense procurement deflator.",
				"2026-10-28",
				"CRS Report RL30639, p. 5 (PDF p. 8): unit procurement costs for EA-6Bs procured at a rate of 12 per year in the late 1980s ranged from $45M to $60M, in constant FY2001 dollars; footnote 4 attributes the analysis to DoD P-1 documents from the 1980s. The source gives a production rate, not the quantity underlying a per-unit mean; the reported interval midpoint is used as the game's point value. CPI-U conversion: $52,500,000 * (September 2026 all-items NSA index 336.940 / 2001 annual-average index 177.1) = $99,883,399.21, rounded to the nearest USD-equivalent credit.",
				1,
				"CRS historical EA-6B unit-procurement cost range; midpoint Proxy for the current EA-6B catalog definition. Quantity 1 is only the per-aircraft denominator; no procurement-lot quantity is disclosed.",
				"Historical unit procurement estimate from 1980s DoD budget-document analysis, not an EA-6B invoice or a current exact-configuration price. CRS does not specify the full cost-element boundary, support/initial-spares coverage, or whether the ALQ-99 pods and other stores are included. Separate game loadout accounting does not imply the source unit cost excludes stores. Not a current replacement, modernization, FMS package, or life-cycle cost. CPI sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyAh64dReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("ah64d"))
		{
			const long referenceUnitCostUsd = 24_700_000;
			const double cpi2005AnnualAverage = 195.3;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi2005AnnualAverage, 1);
			unitProfiles["ah64d"] = new UnitCostProfile(
				"ah64d", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceUnitCostUsd, referenceUnitCostUsd, 2005, "USD",
				ArmyFy2005SupplementApacheDReplacementSource,
				"The FY2005 supplemental request lists $321.1M to replace 13 AH-64D Apache Longbow helicopters, each with Fire Control Radar; the $24.7M per-aircraft quotient is recorded as a historical budget Proxy, not a contract unit price. It is CPI-U-normalized to September 2026 USD-equivalent credits ($42,613,507). This generic CPI-U conversion is not a defense procurement deflator and does not represent a current AH-64D configuration or replacement cost.",
				"2026-10-28",
				"DoD FY2005 Supplemental Request, p. 23: AH-64D Apache Longbow row requests $321.1M, followed by the note that funds are requested to replace 13 Apache Longbows lost in OIF/OEF, all equipped with Fire Control Radar. Arithmetic proxy: $321,100,000 / 13 = $24,700,000 per aircraft in FY2005 budget dollars. CPI-U conversion: $24,700,000 * (September 2026 all-items NSA index 336.940 / 2005 annual-average index 195.3) = $42,613,506.96, rounded to the nearest USD-equivalent credit.",
				13,
				"Historical FY2005 supplemental replacement-budget quotient for 13 AH-64D Apache Longbows equipped with Fire Control Radar; Proxy for the current generic AH-64D catalog definition.",
				"The source is a supplemental budget request, not a contract or invoice, and the rounded $321.1M program figure may include costs not itemized in the aircraft replacement note. Cost-element boundaries, support/initial spares, weapons and stores inclusion are unspecified. The catalog entry is generic AH-64D and is not priced as a current AH-64E, upgrade, FMS package, or life-cycle cost. Separate game loadout accounting does not establish that the source price excludes stores. CPI-U sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyProxyTyphoonReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("typhoon"))
		{
			const long productionOnlyReferenceCostGbp = 73_100_000;
			const long developmentAndCapitalReferenceCostGbp = 126_000_000;
			const double ukCpi2010AnnualAverage = 89.4;
			const double ukCpiSeptember2026 = 144.1;
			const double usdPerGbpOnOctober15_2026 = 1.3253;
			long productionOnlyUsdEquivalent = RoundPositive(
				productionOnlyReferenceCostGbp * ukCpiSeptember2026 / ukCpi2010AnnualAverage * usdPerGbpOnOctober15_2026, 1);
			long fullProgramUsdEquivalent = RoundPositive(
				developmentAndCapitalReferenceCostGbp * ukCpiSeptember2026 / ukCpi2010AnnualAverage * usdPerGbpOnOctober15_2026, 1);
			unitProfiles["typhoon"] = new UnitCostProfile(
				"typhoon", productionOnlyUsdEquivalent, CostEvidenceKind.Proxy,
				productionOnlyUsdEquivalent, fullProgramUsdEquivalent, 2026, "USD",
				ParliamentTyphoonProjectCostSource,
				"Game price selects the historical production-only UK MoD unit-cost basis (£73.1M), CPI-normalized by UK CPI all-items (2010 annual average 89.4 to September 2026 144.1) and converted at the Bank of England 15 October 2026 spot rate (1 GBP = 1.3253 USD), yielding $156,155,770 USD-equivalent credits. The $269,160,425 upper reference is the alternative £126M unit basis including development and cost of capital, normalized by the same factors; it is not a confidence bound or a current quote. CPI is a consumer-price approximation, not a defense procurement deflator.",
				"2026-10-29",
				"UK Parliament Public Accounts Committee, Management of the Typhoon Project (prepared 15 April 2011): MoD production-only unit cost £73M; including development and cost of capital, £126M. CPI normalization uses ONS series D7BT (2010 annual average 89.4; September 2026 144.1). FX conversion uses Bank of England series XUDLUSS, 15 October 2026, 1 GBP = 1.3253 USD. Formula for selected basis: £73,100,000 × (144.1 / 89.4) × 1.3253 = $156,155,770.28; alternate full-program basis: £126,000,000 × (144.1 / 89.4) × 1.3253 = $269,160,424.83.",
				160,
				"Historical UK MoD Typhoon program unit cost, normalized to 2026 USD-equivalent credits; 160-aircraft program denominator.",
				"One aircraft platform. The selected £73.1M basis is production-only; the alternative £126M basis includes development and cost of capital. These different accounting bases form a reference span, not a statistical price interval. The source does not specify whether stores, support equipment, training, sustainment, or this game's default loadout are included; separate in-game loadout costing is a simulation convention, not a claim about source exclusions. Neither value is a current production, export, replacement, FMS, or life-cycle quote.");
		}
	}

	private static void ApplyProxyRafaleCReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("rafale_c"))
		{
			const double historicalReferenceCostEur = 46_800_000;
			const double franceHicp2004AnnualAverage = 68.20416666666667;
			const double franceHicpSeptember2026 = 103.45;
			const double usdPerEurOnOctober15_2026 = 1.1208;
			long normalizedUsdEquivalent = RoundPositive(
				historicalReferenceCostEur * franceHicpSeptember2026 / franceHicp2004AnnualAverage
					* usdPerEurOnOctober15_2026,
				1);
			unitProfiles["rafale_c"] = new UnitCostProfile(
				"rafale_c", normalizedUsdEquivalent, CostEvidenceKind.Proxy,
				normalizedUsdEquivalent, normalizedUsdEquivalent, 2026, "USD",
				ParliamentRafaleUnitCostSource,
				$"The 17 November 2004 French National Assembly report states a €46.8M unit cost for a single-seat Air Force Rafale described as ready-to-fly; this is a historical proxy for catalog Rafale C, not a price for a later standard. Normalize the report-period euro amount to September 2026 using France all-items HICP (annual-average 2004 index {franceHicp2004AnnualAverage:F7}; September 2026 index {franceHicpSeptember2026:F2}), then convert at the ECB 15 October 2026 EUR/USD reference rate ({usdPerEurOnOctober15_2026:F4}) = ${normalizedUsdEquivalent:N0} 2026 USD-equivalent credits. HICP is a consumer-price approximation, not a defence-procurement deflator.",
				"2026-10-29",
				"French National Assembly information report no. 1922, registered 17 November 2004: €46.8M reported unit cost for the single-seat Air Force Rafale, termed ready-to-fly; the report also lists €54.95M for the naval Rafale. The catalog Rafale C is treated as the closest single-seat Air Force mapping.",
				1,
				"Historical reported unit cost per one ready-to-fly single-seat Air Force Rafale; denominator 1 is the stated unit-cost basis, not a disclosed procurement-lot quantity; proxy for Rafale C",
				"The cited sentence states a unit cost but does not disclose the associated production-lot quantity, exact aircraft standard, detailed cost elements, or whether stores/support/training are included. ReferenceQuantity=1 records the per-aircraft unit-cost denominator only; it is not a claim that one aircraft was purchased. It is not a current production, export, replacement, FMS, or life-cycle quote. The report-period euro basis is treated as 2004 nominal euros for CPI normalization; that period mapping is an assumption. Separate game loadout accounting does not establish that the historical reference excluded weapons or support. HICP and a one-day ECB spot rate introduce additional approximation.");
		}
	}

	private static void ApplyProxyMicaReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("mica"))
		{
			const double electromagneticUnitCostEur = 660_000;
			const double infraredUnitCostEur = 620_000;
			const int electromagneticPlannedQuantity = 370;
			const int infraredPlannedQuantity = 700;
			const int plannedAirForceQuantity = electromagneticPlannedQuantity + infraredPlannedQuantity;
			const double franceHicp2004AnnualAverage = 68.20416666666667;
			const double franceHicpSeptember2026 = 103.45;
			const double usdPerEurOnOctober15_2026 = 1.1208;
			double weightedReferenceCostEur = (electromagneticPlannedQuantity * electromagneticUnitCostEur
				+ infraredPlannedQuantity * infraredUnitCostEur) / plannedAirForceQuantity;
			long normalizedWeightedUsdEquivalent = RoundPositive(
				weightedReferenceCostEur * franceHicpSeptember2026 / franceHicp2004AnnualAverage
					* usdPerEurOnOctober15_2026,
				1);
			long normalizedInfraredUsdEquivalent = RoundPositive(
				infraredUnitCostEur * franceHicpSeptember2026 / franceHicp2004AnnualAverage
					* usdPerEurOnOctober15_2026,
				1);
			long normalizedElectromagneticUsdEquivalent = RoundPositive(
				electromagneticUnitCostEur * franceHicpSeptember2026 / franceHicp2004AnnualAverage
					* usdPerEurOnOctober15_2026,
				1);
			weaponProfiles["mica"] = new WeaponCostProfile(
				"mica", normalizedWeightedUsdEquivalent, CostEvidenceKind.Proxy,
				normalizedInfraredUsdEquivalent, normalizedElectromagneticUsdEquivalent, 2026, "USD",
				ParliamentMicaUnitCostSource,
				$"The 9 October 2003 French National Assembly report for the 2004 budget gives per-missile MICA prices of €660,000 EM and €620,000 IR, and a planned French Air Force mix of 370 EM plus 700 IR. The catalog's single air-launched 'mica' definition merges both seeker variants, so its historical proxy is their quantity-weighted mean (€{weightedReferenceCostEur:N4}), not a variant-specific price. The source's 2004 budget context is treated as the nominal price year; normalize using France all-items HICP (2004 annual-average index {franceHicp2004AnnualAverage:F7}; September 2026 index {franceHicpSeptember2026:F2}) and the ECB 15 October 2026 EUR/USD reference rate ({usdPerEurOnOctober15_2026:F4}) = ${normalizedWeightedUsdEquivalent:N0} weighted 2026 USD-equivalent credits. HICP is a consumer-price approximation, not a defence-procurement deflator.",
				"2026-10-29",
				$"French National Assembly report no. 1114, registered 9 October 2003 for the 2004 budget: 370 MICA EM at €{electromagneticUnitCostEur:N0} each and 700 MICA IR at €{infraredUnitCostEur:N0} each; weighted per-missile mix price (€{electromagneticPlannedQuantity} × €{electromagneticUnitCostEur:N0} + {infraredPlannedQuantity} × €{infraredUnitCostEur:N0}) / {plannedAirForceQuantity} = €{weightedReferenceCostEur:N4}.",
				plannedAirForceQuantity,
				"Historical per-missile air-to-air MICA unit-cost mix proxy; 1,070 planned French Air Force missiles are used only to weight the two reported seeker variants, not as a divisor for the programme total.",
				"One air-to-air missile in the generic MICA EM/IR catalog entry. Reported variant costs are €660,000 for EM and €620,000 for IR; the catalog entry combines them by the source's 370/700 planned mix. The €1.827B programme total is common to the Air Force and Navy and includes broader programme costs, so it is not divided by missile quantity. The report does not fully define cost inclusions; supports, training, stores, and life-cycle scope are unknown. The source is a 2004 budget report registered in 2003, so 2004 is an explicit nominal-year assumption. This air-launched MICA proxy is not applied to VL MICA RF/IR ground-launched variants.");
		}
	}

	private static void ApplyPublishedAim9xAURReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("aim9x"))
		{
			weaponProfiles["aim9x"] = new WeaponCostProfile(
				"aim9x", 447_000, CostEvidenceKind.Published, 447_000, 447_000, 2026, "USD",
				AirForceFy2027WeaponProcurementSource,
				"Game price uses the Air Force FY2027 P-5a's FY2026 All Up Round Block II contract unit-cost entry ($0.447M for 144) as 2026 USD-equivalent credits, without a balance multiplier. This is the closest disclosed direct AUR price for the generic AIM-9X definition; it is not the P-5 gross/system cost.",
				"2026-10-29",
				"PB 2027 Air Force P-5a Procurement History and Planning, Sidewinder (AIM-9X): FY2026 All Up Round - Block II award entry, May 2026, 144 units at $0.447M each; first delivery August 2028. The separate P-5/P-40 FY2027 Base summary reports 648 units and $419.238M Gross/Weapon System Cost ($0.647M/unit), while the Air Force budget highlights say $541M for 648. The $121.762M summary difference is unexplained in those exhibits and neither FY2027 total is used to derive this profile.",
				144,
				"FY2026 P-5a All Up Round Block II procurement-history contract unit cost; the exhibit reports dollars in millions to three decimal places.",
				"One All Up Round Block II price from the listed contract award. The P-5a entry does not itemize all contract-level support or packaging; separately listed containers, initial spares, and gross weapon-system support are not added. Not an invoice, complete support/FMS package, or an exact Block II+ price; the catalog does not split AIM-9X Block II and II+.");
		}
	}

	private static void ApplyProxyF92StingerReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("f92_stinger"))
		{
			weaponProfiles["f92_stinger"] = new WeaponCostProfile(
				"f92_stinger", 739_843, CostEvidenceKind.Proxy, 739_843, 764_544, 2026, "USD",
				ArmyFy2027MissileProcurementSource,
				"The generic FIM-92 catalog definition uses the closest disclosed Army missile line as a budget-derived proxy, with no additional game-balance multiplier. The displayed annual budget totals are rounded to $0.001M; the per-round amount is derived and rounded to a whole game-credit dollar. ReferenceLowUsd/ReferenceHighUsd bracket the derived FY2026 and FY2025 annual rates, not a statistical confidence interval.",
				"2026-10-29",
				"Army FY2027 Missile Procurement P-3a, Stinger Mods / C21300 Stinger Block I Upgrades: affected model FIM-92E Stinger Block I Missile; modification type Service Life Extension. Under 'Block I Missiles with Proximity Fuze', FY2026 is 547 rounds / $404.694M = about $739,842.78 per round, rounded to $739,843. FY2025 is 810 / $619.281M = about $764,544.44 per round, rounded to $764,544.",
				547,
				"Army FY2026 recurring budget amount for the listed Block I missile line divided by its listed 547 rounds; this is a derived historical budget rate, not a separately published unit-price cell.",
				"One modeled FIM-92-family missile. The catalog definition does not distinguish FIM-92E Block I from other Stinger variants, so this is a proxy. The source places the line under a service-life-extension modification. It excludes the separate production-verification flight-test missile line, DDA, gripstocks, battery-cooling units, government management, non-recurring redesigns, broader system/support costs, and any FMS package. The source reports totals to $0.001M, limiting per-round precision.");
		}
	}

	private static void ApplyProxyAgm65Reference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("agm65"))
		{
			weaponProfiles["agm65"] = new WeaponCostProfile(
				"agm65", 270_237, CostEvidenceKind.Proxy, 270_237, 270_237, 2026, "USD",
				GaoAgm65HistoricalProductionCostSource,
				"Game price adopts the historical GAO Air Force Maverick production-unit cost as a family proxy and normalizes it with general CPI-U to September 2026 USD-equivalent credits, with no separate balance multiplier. CPI-U is not a defense procurement deflator; the catalog entry merges variants, and the source's EO-variant cost caveat prevents a Published classification. CPI sources: " + BlsCpi1995HistoricalTableSource + " ; " + BlsCpiSeptember2026Source,
				"2026-10-29",
				"GAO/NSIAD-95-95, Appendix II, Maverick—Air Force: reported quantity 23,689, production cost $2,895.5M, total acquisition cost $3,063.5M, acquisition unit cost $129,322 and production unit cost $122,230. The report's footnote says the Air Force reported 12,559 electro-optical/television rounds but had no cost information for that variant. Selected production unit value: $122,230 × (BLS September 2026 CPI-U 336.940 / 1995 annual-average CPI-U 152.4) = $270,237.38, rounded to $270,237.",
				23_689,
				"GAO-reported historical production-unit cost for one Air Force AGM-65-family missile, CPI-U normalized to 2026 USD-equivalent credits; not a current procurement quote.",
				"Production unit cost only; the separately reported $168M development cost is not added. The report does not detail packaging, logistics, training, support, FMS or stores inclusions, and it notes that cost information for 12,559 EO/TV variant rounds was unavailable. The generic catalog merges multiple AGM-65 variants, so this is a bounded family proxy rather than a variant-specific price.");
		}
	}

	private static void ApplyProxyAgm65VariantGroupReferences(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		const long airForceDgHistoricalUnitCostUsd = 122_230;
		const int airForceDgQuantity = 23_689;
		const long navyEfHistoricalUnitCostUsd = 152_491;
		const int navyEfQuantity = 4_115;
		const decimal historicalCpi1995 = 152.4m;
		const decimal cpiSeptember2026 = 336.940m;

		long airForceDgPriceUsd = NormalizeHistoricalAgm65UnitCost(airForceDgHistoricalUnitCostUsd,
			historicalCpi1995, cpiSeptember2026);
		long navyEfPriceUsd = NormalizeHistoricalAgm65UnitCost(navyEfHistoricalUnitCostUsd,
			historicalCpi1995, cpiSeptember2026);
		int pricedQuantity = checked(airForceDgQuantity + navyEfQuantity);
		long weightedHistoricalCostUsd = checked(
			checked(airForceDgHistoricalUnitCostUsd * airForceDgQuantity)
			+ checked(navyEfHistoricalUnitCostUsd * navyEfQuantity));
		decimal weightedHistoricalUnitCostUsd = weightedHistoricalCostUsd / (decimal)pricedQuantity;
		long weightedFamilyPriceUsd = NormalizeHistoricalAgm65UnitCost(weightedHistoricalUnitCostUsd,
			historicalCpi1995, cpiSeptember2026);

		SetAgm65ProxyProfile(weaponProfiles, "agm65", weightedFamilyPriceUsd, pricedQuantity,
			GaoAgm65HistoricalProductionCostSource,
			"Generic AGM-65 uses a quantity-weighted proxy of the GAO-reported Air Force D/G and Navy E/F production-unit costs, normalized with general CPI-U to September 2026 USD-equivalent credits. The weighted basis includes only the two groups with reported production prices; 12,559 Air Force electro-optical/television rounds lack source cost data. It is not a published all-variant price or defense-procurement deflator. CPI sources: " + BlsCpi1995HistoricalTableSource + " ; " + BlsCpiSeptember2026Source,
			$"GAO/NSIAD-95-95 Table I.1 reports Air Force Maverick D/G at {airForceDgQuantity:N0} units and ${airForceDgHistoricalUnitCostUsd:N0} production unit cost, and Navy E/F at {navyEfQuantity:N0} units and ${navyEfHistoricalUnitCostUsd:N0} production unit cost. Quantity-weighted disclosed production value: ${weightedHistoricalCostUsd:N0} / {pricedQuantity:N0} = ${weightedHistoricalUnitCostUsd:N2}; normalized ${weightedHistoricalUnitCostUsd:N2} × (336.940 / 152.4) = ${weightedFamilyPriceUsd:N0}.",
			"Historical production unit cost, quantity-weighted across the explicitly priced D/G and E/F variant groups; one generic game missile item.",
			"Production only; the GAO separately reports $168M Air Force development cost and $25.5M Navy development cost, excluded here. It says 12,559 Air Force EO/TV rounds lacked source cost information. The grouped source does not establish separate E vs F or D vs G prices; packaging, logistics, training, support, FMS and stores inclusion are not established.");

		SetAgm65ProxyProfile(weaponProfiles, "agm65d", airForceDgPriceUsd, airForceDgQuantity,
			GaoAgm65HistoricalProductionCostSource,
			$"Air Force D/G group proxy: GAO's group-level production unit cost, normalized by CPI-U to September 2026 USD-equivalent credits. This does not claim separate D and G prices. CPI sources: {BlsCpi1995HistoricalTableSource} ; {BlsCpiSeptember2026Source}",
			$"GAO/NSIAD-95-95 Appendix I Table I.1 and Appendix II, Maverick—Air Force: D/G group, {airForceDgQuantity:N0} units, ${airForceDgHistoricalUnitCostUsd:N0} production unit cost. Normalized ${airForceDgHistoricalUnitCostUsd:N0} × (336.940 / 152.4) = ${airForceDgPriceUsd:N0}.",
			"Historical Air Force D/G group production unit cost; one game missile item mapped to a member of that reported group.",
			"Group average only, not an individually published D or G price. Production only; excludes the separately reported development cost. Other lifecycle, support, FMS, packaging, logistics and stores inclusion are not established.");
		SetAgm65ProxyProfile(weaponProfiles, "agm65g", airForceDgPriceUsd, airForceDgQuantity,
			GaoAgm65HistoricalProductionCostSource,
			$"Air Force D/G group proxy: GAO's group-level production unit cost, normalized by CPI-U to September 2026 USD-equivalent credits. This does not claim separate D and G prices. CPI sources: {BlsCpi1995HistoricalTableSource} ; {BlsCpiSeptember2026Source}",
			$"GAO/NSIAD-95-95 Appendix I Table I.1 and Appendix II, Maverick—Air Force: D/G group, {airForceDgQuantity:N0} units, ${airForceDgHistoricalUnitCostUsd:N0} production unit cost. Normalized ${airForceDgHistoricalUnitCostUsd:N0} × (336.940 / 152.4) = ${airForceDgPriceUsd:N0}.",
			"Historical Air Force D/G group production unit cost; one game missile item mapped to a member of that reported group.",
			"Group average only, not an individually published D or G price. Production only; excludes the separately reported development cost. Other lifecycle, support, FMS, packaging, logistics and stores inclusion are not established.");
		SetAgm65ProxyProfile(weaponProfiles, "agm65e", navyEfPriceUsd, navyEfQuantity,
			GaoAgm65HistoricalProductionCostSource,
			$"Navy E/F group proxy: GAO's group-level production unit cost, normalized by CPI-U to September 2026 USD-equivalent credits. This does not claim separate E and F prices. CPI sources: {BlsCpi1995HistoricalTableSource} ; {BlsCpiSeptember2026Source}",
			$"GAO/NSIAD-95-95 Appendix I Table I.1 and Appendix II, Maverick—Navy: E/F group, {navyEfQuantity:N0} units, ${navyEfHistoricalUnitCostUsd:N0} production unit cost. Normalized ${navyEfHistoricalUnitCostUsd:N0} × (336.940 / 152.4) = ${navyEfPriceUsd:N0}.",
			"Historical Navy E/F group production unit cost; one game missile item mapped to a member of that reported group.",
			"Group average only, not an individually published E or F price. Production only; excludes the separately reported development cost. Other lifecycle, support, FMS, packaging, logistics and stores inclusion are not established.");
		SetAgm65ProxyProfile(weaponProfiles, "agm65f", navyEfPriceUsd, navyEfQuantity,
			GaoAgm65HistoricalProductionCostSource,
			$"Navy E/F group proxy: GAO's group-level production unit cost, normalized by CPI-U to September 2026 USD-equivalent credits. This does not claim separate E and F prices. CPI sources: {BlsCpi1995HistoricalTableSource} ; {BlsCpiSeptember2026Source}",
			$"GAO/NSIAD-95-95 Appendix I Table I.1 and Appendix II, Maverick—Navy: E/F group, {navyEfQuantity:N0} units, ${navyEfHistoricalUnitCostUsd:N0} production unit cost. Normalized ${navyEfHistoricalUnitCostUsd:N0} × (336.940 / 152.4) = ${navyEfPriceUsd:N0}.",
			"Historical Navy E/F group production unit cost; one game missile item mapped to a member of that reported group.",
			"Group average only, not an individually published E or F price. Production only; excludes the separately reported development cost. Other lifecycle, support, FMS, packaging, logistics and stores inclusion are not established.");
	}

	private static void ApplyProxyStormShadowReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("storm_shadow"))
			return;

		const decimal historicalGrossBookValueGbp = 790_000m;
		const decimal ukCpi2011AnnualAverage = 93.4m;
		const decimal ukCpiSeptember2026 = 144.1m;
		const decimal usdPerGbpOnOctober15_2026 = 1.3253m;
		long normalizedUsdEquivalent = decimal.ToInt64(decimal.Round(
			historicalGrossBookValueGbp * ukCpiSeptember2026 / ukCpi2011AnnualAverage * usdPerGbpOnOctober15_2026,
			0,
			MidpointRounding.AwayFromZero));
		weaponProfiles["storm_shadow"] = new WeaponCostProfile(
			"storm_shadow", normalizedUsdEquivalent, CostEvidenceKind.Proxy, null, null, 2026, "USD",
			ParliamentStormShadowGrossBookValueSource,
			"This is a historical UK government gross-book-value proxy normalized to September 2026 USD-equivalent credits, not a current procurement price or missile-only invoice. The reported value includes VAT and integrated weapon-system production cost. CPI and FX normalization are approximations, not a defense procurement deflator. Normalization references: ONS all-items CPI D7BT " + OnsUkCpiAllItemsD7btSource + "; Bank of England USD spot-rate series XUDLUSS " + BankOfEnglandUsdRatesSource + ".",
			"2026-10-29",
			FormattableString.Invariant($"UK House of Commons written answer, 17 May 2011: gross book value about £790,000 for each Storm Shadow missile expended in Libya; the response states all listed figures include VAT and that Storm Shadow's 1997 contract value includes integrated weapon-system production cost, not just the missile. ONS CPI all-items D7BT: 2011 annual average 93.4 to September 2026 144.1. Bank of England XUDLUSS: 15 October 2026, £1 = ${usdPerGbpOnOctober15_2026}. Formula: £{historicalGrossBookValueGbp:N0} × (144.1 / 93.4) × {usdPerGbpOnOctober15_2026} = ${normalizedUsdEquivalent:N0}."),
			1,
			"Historical UK MoD gross book value per expended Storm Shadow missile, normalized to 2026 USD-equivalent credits; no procurement-lot quantity is disclosed.",
			"The UK response says the gross book value includes VAT and the cost of producing an integrated weapon system, not only the missile purchase. It does not itemize the included system elements, procurement-lot denominator, support, storage, maintenance, training, or FMS scope. This proxy applies only to the Storm Shadow catalog entry and is not extrapolated to SCALP-EG.");
	}

	private static void ApplyProxyAim54cReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("aim54c"))
			return;

		const decimal historicalAverageProcurementUnitCostUsd = 922_000m;
		const decimal cpi1988AnnualAverage = 118.3m;
		const decimal cpiSeptember2026 = 336.940m;
		const int plannedProcurementQuantity = 7_204;
		long normalizedUsdEquivalent = decimal.ToInt64(decimal.Round(
			historicalAverageProcurementUnitCostUsd * cpiSeptember2026 / cpi1988AnnualAverage,
			0,
			MidpointRounding.AwayFromZero));
		weaponProfiles["aim54c"] = new WeaponCostProfile(
			"aim54c", normalizedUsdEquivalent, CostEvidenceKind.Proxy,
			922_000, 922_000,
			1988, "USD", GaoAim54cProcurementCostSource,
			FormattableString.Invariant($"Historical program-level average unit procurement cost for AIM-54C normalized to 2026 USD-equivalent credits. GAO does not state a separate price base year in the cited summary; 1988, the report year, is an explicit nominal-year assumption. BLS CPI-U all-items 1988 annual average 118.3: {BlsCpi1988HistoricalTableSource}; September 2026 index 336.940: {BlsCpiSeptember2026Source}. General CPI-U is only an approximation, not a defense procurement deflator. Formula: $922,000 × (336.940 / 118.3) = ${normalizedUsdEquivalent:N0}. This is a budget/program proxy, not a current price or a definitized contract-lot price."),
			"2026-10-29",
			FormattableString.Invariant($"GAO/NSIAD-88-104, Appendix III, Phoenix Missile (March 1988): the Navy planned to procure {plannedProcurementQuantity:N0} Phoenix AIM-54C missiles at an average unit procurement cost of $922,000; the report separately estimates total program cost at $6.8 billion. Price year 1988 is assumed from the report date, because the excerpt does not identify a different base year. BLS CPI-U all-items: 1988 annual average 118.3 ({BlsCpi1988HistoricalTableSource}); September 2026 index 336.940 ({BlsCpiSeptember2026Source}). Normalization: $922,000 × (336.940 / 118.3) = ${normalizedUsdEquivalent:N0}."),
			plannedProcurementQuantity,
			"GAO planned-program average unit procurement cost for AIM-54C; not an individual contract-lot price.",
			"One AIM-54C missile represented by GAO's average unit procurement-cost estimate. GAO describes the missile's guidance/control section integration with Navy-provided propulsion/armament sections and identifies the Target Detecting Device and FSU-10/A as government-furnished equipment, but does not establish whether all government-furnished components are included in the $922,000 average. The report does not itemize support, spares, storage, training, testing, packaging, or FMS inclusions; none are inferred as included or excluded. Applies only to the AIM-54C catalog entry.");
	}

	private static void ApplyProxyMk48Mod7Reference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("mk48_mod7"))
			return;

		const long reportedGrossWeaponSystemUnitCostUsd = 4_052_000;
		const int fiscalYearProcurementQuantity = 141;
		weaponProfiles["mk48_mod7"] = new WeaponCostProfile(
			"mk48_mod7", reportedGrossWeaponSystemUnitCostUsd, CostEvidenceKind.Proxy,
			reportedGrossWeaponSystemUnitCostUsd, reportedGrossWeaponSystemUnitCostUsd,
			2027, "USD", NavyFy2027WeaponProcurementSource,
			"The Navy FY2027 P-5 reports a $4.052M gross/weapon-system unit cost for the MK-48 Torpedo program and a FY2027 Base quantity of 141. The line's supporting detail combines MK 48 MOD 7 procurement with a MOD 8 TI-1 hardware group, so the published family/program figure is only a Proxy for the catalog's MK 48 Mod 7 item. The nominal FY2027 budget value is carried as game credits without CPI or exchange-rate conversion; it is not a Mod 7-only invoice or a current contract price.",
			"2026-10-29",
			"PB 2027 Navy Weapons Procurement P-5, P-1 3117 / MK-48 Torpedo: FY2027 Base procurement quantity 141; Gross/Weapon System Cost $571.274M; Gross/Weapon System Unit Cost displayed as $4,052K. The same cost analysis lists FY2027 Base MOD 7 G&C and afterbody/tail-cone hardware for 86 units and a separate MK 48 TI-1 MOD 8 G&C and afterbody/tail-cone group for 55 units, summing to the 141-item program quantity. The rounded published unit-cost cell is used rather than representing the quotient as more precise than the source.",
			fiscalYearProcurementQuantity,
			"Navy FY2027 P-5 program-level Gross/Weapon System Unit Cost for the MK-48 Torpedo family; Proxy for the MK 48 Mod 7 catalog entry.",
			"One modeled MK 48 Mod 7 torpedo priced using the Navy program-level gross/system unit-cost cell. The 141-item FY2027 line is mixed: the cost analysis separately describes 86 MOD 7 hardware groups and 55 MOD 8 TI-1 groups; it does not disclose a standalone Mod 7 all-up-round unit price. Program engineering, installation, manufacturing-source and TI costs appear in the P-5 detail, but their per-round allocation is not separately identified. Initial spares are shown separately in the resource summary. The nominal FY2027 budget estimate is not an invoice, foreign-sale case, or full life-cycle cost; no cross-variant price is asserted.");
	}

	private static long NormalizeHistoricalAgm65UnitCost(decimal historicalCostUsd, decimal historicalCpi, decimal currentCpi) =>
		decimal.ToInt64(decimal.Round(historicalCostUsd * currentCpi / historicalCpi, 0, MidpointRounding.AwayFromZero));

	private static void ApplyProxyAim9lReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("aim9l"))
			return;

		const decimal fy1980ActualProcurementFundingUsd = 86_900_000m;
		const int fy1980ActualProcurementQuantity = 2_050;
		const decimal cpi1980AnnualAverage = 82.4m;
		const decimal cpiSeptember2026 = 336.940m;
		decimal normalizedUnroundedUsd = fy1980ActualProcurementFundingUsd
			/ fy1980ActualProcurementQuantity
			* cpiSeptember2026
			/ cpi1980AnnualAverage;
		long normalizedUsdEquivalent = decimal.ToInt64(decimal.Round(
			normalizedUnroundedUsd / 1_000m,
			0,
			MidpointRounding.AwayFromZero) * 1_000m);
		weaponProfiles["aim9l"] = new WeaponCostProfile(
			"aim9l", normalizedUsdEquivalent, CostEvidenceKind.Proxy,
			null, null,
			1980, "USD", DodFy1980AnnualReportSource,
			FormattableString.Invariant($"The DoD FY1980 actual procurement program funding is divided by its reported 2,050 AIM-9L missiles, then normalized to September 2026 USD-equivalent credits using CPI-U: $86.9M / 2,050 × (336.940 / 82.4) = ${normalizedUnroundedUsd:N0}, rounded to the nearest $1,000 = ${normalizedUsdEquivalent:N0}. BLS historical CPI-U 1980 annual average 82.4: {BlsCpi2024HistoricalTableSource}; September 2026 CPI-U 336.940: {BlsCpiSeptember2026Source}. CPI-U is a general consumer-price approximation, not a defense procurement deflator; this program average is a Proxy, not a current or contract-lot unit price."),
			"2026-10-29",
			"DoD Annual Report FY1980, AIM-9L Sidewinder, actual procurement funding and quantity; program-average funding per missile.",
			fy1980ActualProcurementQuantity,
			"FY1980 actual government program procurement funding per missile; program-average Proxy, not an individual contract price.",
			"One AIM-9L catalog item. The annual report gives $86.9 million procurement funding and a 2,050-missile quantity, with development funding on a separate row; it does not itemize missile-only hardware, support, spares, training, testing, packaging, or other included program elements. CPI-U normalization is approximate. Applies only to AIM-9L and is not extrapolated to AIM-9M, AIM-9X, or other Sidewinder variants.");
	}

	private static void ApplyProxyAim7fReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("aim7f"))
			return;

		const decimal fy1979ActualProcurementFundingUsd = 122_800_000m;
		const int fy1979ActualProcurementQuantity = 1_500;
		const decimal cpi1979AnnualAverage = 72.6m;
		const decimal cpiSeptember2026 = 336.940m;
		decimal normalizedUnroundedUsd = fy1979ActualProcurementFundingUsd
			/ fy1979ActualProcurementQuantity
			* cpiSeptember2026
			/ cpi1979AnnualAverage;
		long normalizedUsdEquivalent = decimal.ToInt64(decimal.Round(
			normalizedUnroundedUsd / 1_000m,
			0,
			MidpointRounding.AwayFromZero) * 1_000m);
		weaponProfiles["aim7f"] = new WeaponCostProfile(
			"aim7f", normalizedUsdEquivalent, CostEvidenceKind.Proxy,
			null, null,
			1979, "USD", DodFy1981AnnualReportSource,
			FormattableString.Invariant($"The DoD FY1981 Annual Report lists FY1979 actual AIM-7F/M program procurement funding of $122.8M and 1,500 missiles. The FY1982 DoD report says initial AIM-7M procurement started in FY1980, so mapping this pre-M program average to the AIM-7F catalog entry is a bounded inference, not an explicitly variant-separated unit price. CPI-U normalization: $122.8M / 1,500 × (336.940 / 72.6) = ${normalizedUnroundedUsd:N0}; rounded to the nearest $1,000 = ${normalizedUsdEquivalent:N0}. BLS historical CPI-U 1979 annual average 72.6: {BlsCpi2024HistoricalTableSource}; September 2026 CPI-U 336.940: {BlsCpiSeptember2026Source}. CPI-U is a general consumer-price approximation, not a defense procurement deflator; this program value remains a Proxy, not a current or contract-lot price. Supporting variant-start boundary: {DodFy1982AnnualReportSource}."),
			"2026-10-29",
			FormattableString.Invariant($"DoD FY1981 Annual Report, AIM-7F/M (Sparrow), FY1979 actual procurement: {fy1979ActualProcurementQuantity:N0} missiles and $122.8M funding; DoD FY1982 Annual Report states initial AIM-7M procurement began in FY1980 ({DodFy1982AnnualReportSource}). The FY1979 line is therefore treated as an AIM-7F-era program-average proxy, while the report does not isolate an AIM-7F contract-lot price. CPI-U normalization uses 1979 annual average 72.6 and September 2026 index 336.940."),
			fy1979ActualProcurementQuantity,
			"FY1979 actual government AIM-7F/M program procurement funding per missile; Proxy mapping to the AIM-7F catalog item based on the later FY1980 initial AIM-7M procurement boundary.",
			"One AIM-7F catalog item. The source uses a combined AIM-7F/M program label and does not split exact variant quantities, hardware cost, support, spares, training, testing, packaging, or other program inclusions. DoD's statement that AIM-7M initial procurement began in FY1980 supports—but does not explicitly state—the FY1979 F-era mapping. CPI-U normalization is approximate. Applies only to aim7f and is not extrapolated to AIM-7M or other Sparrow variants.");
	}

	private static decimal FranceHicpUsdEquivalentFactor(decimal historicalAnnualIndex2015Base)
	{
		const decimal franceHicp2025AnnualAverage2015Base = 124.43m;
		const decimal franceHicpSeptember2026Index2025Base = 103.45m;
		const decimal usdPerEurOnOctober27_2026 = 1.1150m;
		decimal historicalIndex2025Base = historicalAnnualIndex2015Base * 100m / franceHicp2025AnnualAverage2015Base;
		return franceHicpSeptember2026Index2025Base / historicalIndex2025Base * usdPerEurOnOctober27_2026;
	}

	private static long RoundPriceToIncrement(decimal value, long increment) =>
		checked(decimal.ToInt64(decimal.Round(value / increment, 0, MidpointRounding.AwayFromZero)) * increment);

	private static void ApplyFrenchHicpProxyReferences(
		Dictionary<string, UnitCostProfile> unitProfiles,
		Dictionary<string, WeaponCostProfile> weaponProfiles,
		decimal franceHicp2004AnnualAverage2015Base,
		string revisionLabel)
	{
		if (unitProfiles.ContainsKey("rafale_c"))
		{
			const decimal historicalRafaleUnitCostEur = 46_800_000m;
			decimal factor = FranceHicpUsdEquivalentFactor(franceHicp2004AnnualAverage2015Base);
			long normalizedUsdEquivalent = RoundPriceToIncrement(historicalRafaleUnitCostEur * factor, 1);
			decimal rebasedHicp2004Index = franceHicp2004AnnualAverage2015Base * 100m / 124.43m;
			unitProfiles["rafale_c"] = new UnitCostProfile(
				"rafale_c", normalizedUsdEquivalent, CostEvidenceKind.Proxy,
				normalizedUsdEquivalent, normalizedUsdEquivalent, 2026, "USD",
				ParliamentRafaleUnitCostSource,
				FormattableString.Invariant($"{revisionLabel} re-normalizes the reported €46.8M single-seat Air Force Rafale unit cost using France all-items HICP on a common 2025=100 base: 2004 annual-average index {franceHicp2004AnnualAverage2015Base:F7} (2015=100) rebases to {rebasedHicp2004Index:F7}; September 2026 index 103.45 (2025=100); ECB 27 October 2026 reference rate 1 EUR = 1.1150 USD. Result ${normalizedUsdEquivalent:N0} 2026 USD-equivalent credits. HICP is a consumer-price approximation, not a defence-procurement deflator. Sources: {EurostatHicpAnnualIndexSource}; {InseeHicpSeptember2026Source}; {EcbEuroReferenceRatesSource}."),
				"2026-10-29",
				FormattableString.Invariant($"French National Assembly report no. 1922: historical €46.8M reported unit cost for a single-seat Air Force Rafale described as ready-to-fly. HICP chain-link: 2004 annual average {franceHicp2004AnnualAverage2015Base:F7} (2015=100), 2025 annual average 124.43 (2015=100), rebased 2004 index {rebasedHicp2004Index:F7} (2025=100), September 2026 index 103.45 (2025=100); ECB EUR/USD 27 October 2026: 1.1150. The catalog Rafale C remains a historical single-seat mapping."),
				1,
				"Historical reported unit cost per one ready-to-fly single-seat Air Force Rafale; normalized to 2026 USD-equivalent credits; proxy for Rafale C",
				"The source does not disclose the procurement-lot quantity, exact aircraft standard, detailed cost elements, or whether stores/support/training are included. ReferenceQuantity=1 is the reported per-aircraft unit denominator, not a procurement-lot size. Not a current production, export, replacement, FMS, or life-cycle quote. HICP and ECB reference FX are normalization approximations; separate game loadout accounting does not establish that stores were excluded.");
		}

		if (weaponProfiles.ContainsKey("mica"))
		{
			const decimal electromagneticUnitCostEur = 660_000m;
			const decimal infraredUnitCostEur = 620_000m;
			const int electromagneticPlannedQuantity = 370;
			const int infraredPlannedQuantity = 700;
			const int plannedAirForceQuantity = electromagneticPlannedQuantity + infraredPlannedQuantity;
			decimal weightedReferenceCostEur =
				(electromagneticPlannedQuantity * electromagneticUnitCostEur
					+ infraredPlannedQuantity * infraredUnitCostEur) / plannedAirForceQuantity;
			decimal factor = FranceHicpUsdEquivalentFactor(franceHicp2004AnnualAverage2015Base);
			long normalizedWeightedUsdEquivalent = RoundPriceToIncrement(weightedReferenceCostEur * factor, 1);
			long normalizedInfraredUsdEquivalent = RoundPriceToIncrement(infraredUnitCostEur * factor, 1);
			long normalizedElectromagneticUsdEquivalent = RoundPriceToIncrement(electromagneticUnitCostEur * factor, 1);
			decimal rebasedHicp2004Index = franceHicp2004AnnualAverage2015Base * 100m / 124.43m;
			weaponProfiles["mica"] = new WeaponCostProfile(
				"mica", normalizedWeightedUsdEquivalent, CostEvidenceKind.Proxy,
				normalizedInfraredUsdEquivalent, normalizedElectromagneticUsdEquivalent, 2026, "USD",
				ParliamentMicaUnitCostSource,
				FormattableString.Invariant($"{revisionLabel} re-normalizes the 2004 French National Assembly's MICA EM/IR prices to 2026 USD-equivalent credits using France all-items HICP on a common 2025=100 base: 2004 annual-average index {franceHicp2004AnnualAverage2015Base:F7} (2015=100) rebases to {rebasedHicp2004Index:F7}; September 2026 index 103.45 (2025=100); ECB 27 October 2026 reference rate 1 EUR = 1.1150 USD. The {electromagneticPlannedQuantity}/{infraredPlannedQuantity} planned-missile weighted mean is €{weightedReferenceCostEur:N4}, yielding ${normalizedWeightedUsdEquivalent:N0}. HICP is a consumer-price approximation, not a defence-procurement deflator. Sources: {EurostatHicpAnnualIndexSource}; {InseeHicpSeptember2026Source}; {EcbEuroReferenceRatesSource}."),
				"2026-10-29",
				FormattableString.Invariant($"The 9 October 2003 French National Assembly report for the 2004 budget gives €660,000 EM and €620,000 IR per-missile MICA costs and a planned Air Force mix of {electromagneticPlannedQuantity} EM plus {infraredPlannedQuantity} IR. The catalog's single air-launched MICA definition uses their quantity-weighted mean (€{weightedReferenceCostEur:N4}); those quantities are used to weight seeker variants, not as a divisor for the programme total. HICP chain-link: 2004 annual average {franceHicp2004AnnualAverage2015Base:F7} (2015=100), 2025 annual average 124.43 (2015=100), rebased 2004 index {rebasedHicp2004Index:F7} (2025=100), September 2026 index 103.45 (2025=100); ECB EUR/USD 27 October 2026: 1.1150."),
				plannedAirForceQuantity,
				"Historical per-missile air-to-air MICA unit-cost mix proxy; 1,070 planned French Air Force missiles are only the weighting denominator for the two seeker variants.",
				"One air-to-air missile in the generic MICA EM/IR catalog entry. The source reports €660,000 EM and €620,000 IR; the catalog combines them by the source's 370/700 mix. The €1.827B programme total is not divided by missile quantity. Detailed support, packaging, stores, and life-cycle scope remain unspecified. Not applied to VL MICA RF/IR ground-launched variants.");
		}
	}

	private static void ApplyProxyScalpEgReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("scalp"))
			return;

		const decimal historicalScalpEgUnitCostEur = 870_000m;
		const decimal franceHicp2003AnnualAverage2015Base = 82.93m;
		const decimal franceHicp2025AnnualAverage2015Base = 124.43m;
		const decimal franceHicpSeptember2026Index2025Base = 103.45m;
		const decimal usdPerEurOnOctober27_2026 = 1.1150m;
		decimal franceHicp2003AnnualAverage2025Base =
			franceHicp2003AnnualAverage2015Base * 100m / franceHicp2025AnnualAverage2015Base;
		decimal normalizedUnroundedUsd = historicalScalpEgUnitCostEur
			* franceHicpSeptember2026Index2025Base / franceHicp2003AnnualAverage2025Base
			* usdPerEurOnOctober27_2026;
		long normalizedUsdEquivalent = RoundPriceToIncrement(normalizedUnroundedUsd, 1_000);
		weaponProfiles["scalp"] = new WeaponCostProfile(
			"scalp", normalizedUsdEquivalent, CostEvidenceKind.Proxy,
			null, null, 2003, "EUR", ParliamentScalpEgUnitCostSource,
			FormattableString.Invariant($"The French National Assembly reports a historical €870,000 (2003) SCALP-EG unit cost. Normalize to September 2026 USD-equivalent credits using France all-items HICP on a common 2025=100 base: 2003 annual average {franceHicp2003AnnualAverage2015Base:F2} (2015=100) and 2025 annual average {franceHicp2025AnnualAverage2015Base:F2} (2015=100) give a rebased 2003 index {franceHicp2003AnnualAverage2025Base:F7}; September 2026 index is {franceHicpSeptember2026Index2025Base:F2} (2025=100). Convert at the ECB 27 October 2026 EUR/USD reference rate {usdPerEurOnOctober27_2026:F4}. Formula: €{historicalScalpEgUnitCostEur:N0} × ({franceHicpSeptember2026Index2025Base:F2} / {franceHicp2003AnnualAverage2025Base:F7}) × {usdPerEurOnOctober27_2026:F4} = ${normalizedUnroundedUsd:N2}; rounded to the nearest $1,000 = ${normalizedUsdEquivalent:N0}. HICP is a consumer-price approximation, not a defence-procurement deflator. Sources: {EurostatHicpAnnualIndexSource}; {InseeHicpSeptember2026Source}; {EcbEuroReferenceRatesSource}."),
			"2026-10-29",
			FormattableString.Invariant($"French National Assembly report no. 1110, registered for the 2004 budget: SCALP-EG cost is reported as €0.87M (2003); the same section states a 500-missile delivery target and separately lists €312M development and €473M production programme costs. The source does not reconcile the unit price against the programme totals or itemize all inclusions. Its HICP annual dataset reports France all-items 2003 index 82.93 and 2025 index 124.43 on 2015=100; rebased 2003 value {franceHicp2003AnnualAverage2025Base:F7} on 2025=100. INSEE reports September 2026 HICP index 103.45 (2025=100). ECB reference rate on 27 October 2026 is 1 EUR = {usdPerEurOnOctober27_2026:F4} USD."),
			1,
			"Historical French government-reported SCALP-EG per-munition unit cost; 500 missiles are a stated programme target, not an asserted divisor for the published unit figure.",
			"One SCALP-EG catalog item. The €870,000 figure is explicitly reported as a 2003 unit cost; the adjacent €312M development and €473M production totals and 500-missile programme target are contextual and are not used to derive it. The source does not reconcile the unit figure to those totals or itemize support, spares, training, packaging, logistics, or stores. This is historical and not a current contract-lot, export, FMS, or life-cycle quote. It applies only to SCALP-EG and is not extrapolated to Storm Shadow.");
	}

	private static void ApplyProxyAasmReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("aasm"))
			return;

		const decimal historicalAasmUnitCostEur = 164_000m;
		const decimal franceHicp2011AnnualAverage2015Base = 96.20m;
		const decimal franceHicp2025AnnualAverage2015Base = 124.43m;
		const decimal franceHicpSeptember2026Index2025Base = 103.45m;
		const decimal usdPerEurOnOctober27_2026 = 1.1150m;
		const int reportedKitQuantity = 2_348;
		decimal franceHicp2011AnnualAverage2025Base =
			franceHicp2011AnnualAverage2015Base * 100m / franceHicp2025AnnualAverage2015Base;
		decimal normalizedUnroundedUsd = historicalAasmUnitCostEur
			* franceHicpSeptember2026Index2025Base / franceHicp2011AnnualAverage2025Base
			* usdPerEurOnOctober27_2026;
		long normalizedUsdEquivalent = RoundPriceToIncrement(normalizedUnroundedUsd, 1_000);
		weaponProfiles["aasm"] = new WeaponCostProfile(
			"aasm", normalizedUsdEquivalent, CostEvidenceKind.Proxy,
			normalizedUsdEquivalent, normalizedUsdEquivalent, 2011, "EUR", ParliamentAasmUnitCostSource,
			FormattableString.Invariant($"The French Senate's 2013 defense-equipment report gives a historical AASM unit price excluding development of €{historicalAasmUnitCostEur:N0} in 2011 euros, associated with 2,348 kits. Normalize to September 2026 USD-equivalent credits using France all-items HICP on a common 2025=100 base: 2011 annual average {franceHicp2011AnnualAverage2015Base:F2} (2015=100), 2025 annual average {franceHicp2025AnnualAverage2015Base:F2} (2015=100), rebased 2011 value {franceHicp2011AnnualAverage2025Base:F7}, and September 2026 value {franceHicpSeptember2026Index2025Base:F2}; convert at the ECB 27 October 2026 EUR/USD reference rate {usdPerEurOnOctober27_2026:F4}. Formula: €{historicalAasmUnitCostEur:N0} × ({franceHicpSeptember2026Index2025Base:F2} / {franceHicp2011AnnualAverage2025Base:F7}) × {usdPerEurOnOctober27_2026:F4} = ${normalizedUnroundedUsd:N2}; rounded to the nearest $1,000 = ${normalizedUsdEquivalent:N0}. The generic catalog entry combines three guidance-kit variants, so this remains a family-level Proxy, not a variant-specific price. HICP is a consumer-price approximation, not a defense-procurement deflator. Sources: {EurostatHicpAnnualIndexSource}; {InseeHicpSeptember2026Source}; {EcbEuroReferenceRatesSource}."),
			"2026-10-29",
			FormattableString.Invariant($"French Senate Avis no. 150 (2012–2013), registered 22 November 2012: AASM unit price excluding development is €{historicalAasmUnitCostEur:N0} (2011 euros), stated for {reportedKitQuantity:N0} kits; reported programme total €592.2M is not divided by that quantity. The report describes three guidance kits (inertial/GPS, infrared imaging, and laser) and Rafale air/naval employment. HICP chain-link: 2011 annual average {franceHicp2011AnnualAverage2015Base:F2} (2015=100), 2025 annual average {franceHicp2025AnnualAverage2015Base:F2} (2015=100), rebased 2011 value {franceHicp2011AnnualAverage2025Base:F7} (2025=100), September 2026 value {franceHicpSeptember2026Index2025Base:F2}; ECB EUR/USD 27 October 2026: {usdPerEurOnOctober27_2026:F4}."),
			reportedKitQuantity,
			"Historical French government-reported per-kit AASM family unit price excluding development, normalized to 2026 USD-equivalent credits; Proxy for the combined generic catalog entry.",
			"One AASM kit in the generic catalog entry. The report gives €164,000 per unit excluding development and associates the unit price with a planned/reference quantity of 2,348 kits; that quantity is contextual and is not used to divide the published unit figure or programme total. The source does not itemize support, spares, packaging, training, delivery, or life-cycle scope. It describes three guidance kits (inertial/GPS, infrared imaging, and laser), while the catalog merges them into one AASM definition, so this family-level historical price is not variant-specific. HICP and ECB reference FX are normalization approximations; not a current contract-lot, export, FMS, or life-cycle quote.");
	}

	private static void ApplyProxyM61A1RoundCostReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("m61a1"))
			return;

		const long fy2026BaseBudgetUsd = 2_000_000;
		const int fy2026BaseQuantity = 58_022;
		long derivedRoundCostUsd = RoundPositive((double)fy2026BaseBudgetUsd / fy2026BaseQuantity, 1);
		weaponProfiles["m61a1"] = new WeaponCostProfile(
			"m61a1", derivedRoundCostUsd, CostEvidenceKind.Proxy,
			derivedRoundCostUsd, derivedRoundCostUsd, 2026, "USD",
			AirForceFy2027AmmunitionProcurementSource,
			FormattableString.Invariant($"Game price uses an explicitly approximate FY2026 budget-average proxy for one generic 20 mm combat round: ${fy2026BaseBudgetUsd:N0} divided by {fy2026BaseQuantity:N0} rounds = ${((double)fy2026BaseBudgetUsd / fy2026BaseQuantity):N4}, rounded to ${derivedRoundCostUsd:N0}. The source reports an aggregate budget line, not an item-level contract price, and its table precision materially limits the derived average."),
			"2026-10-29",
			FormattableString.Invariant($"PB 2027 Air Force Ammunition Procurement, Exhibit P-40a, P-1 line 352010 (Cartridges), Medium Cal Ammo, DODIC AA22: 20MM PGU-28 A/B Semi-AP, HEI. FY2026 Base quantity {fy2026BaseQuantity:N0} and total cost ${fy2026BaseBudgetUsd / 1_000_000:N3}M; published unit-cost column rounds to $0.000M. Derived budget average: ${fy2026BaseBudgetUsd:N0} / {fy2026BaseQuantity:N0} = ${((double)fy2026BaseBudgetUsd / fy2026BaseQuantity):N4} per round, rounded to ${derivedRoundCostUsd:N0}."),
			fy2026BaseQuantity,
			"FY2026 Base aggregate procurement-budget average for one 20 mm PGU-28 A/B cartridge, used only as a caliber-level Proxy for the catalog's M61A1 per-round loadout item.",
			"One modeled 20 mm ammunition round only; not the M61A1 gun, aircraft integration, or a complete weapon system. The catalog does not identify a cartridge subtype, so AA22 is a caliber-level proxy rather than a confirmed one-to-one ammunition match. P-40a reports a rounded aggregate budget amount, not a contract/invoice; the source notes medium-caliber program-support costs are not centrally tracked and does not itemize all inclusions. Not a current item-level procurement price.");
	}

	private static void ApplyProxyGau8aRoundCostReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("gau8a"))
			return;

		const long fy2026BaseBudgetUsd = 8_000_000;
		const int fy2026BaseQuantity = 62_538;
		long derivedRoundCostUsd = RoundPositive((double)fy2026BaseBudgetUsd / fy2026BaseQuantity, 1);
		double budgetAverageUsd = (double)fy2026BaseBudgetUsd / fy2026BaseQuantity;
		weaponProfiles["gau8a"] = new WeaponCostProfile(
			"gau8a", derivedRoundCostUsd, CostEvidenceKind.Proxy,
			derivedRoundCostUsd, derivedRoundCostUsd, 2026, "USD",
			AirForceFy2027AmmunitionProcurementSource,
			FormattableString.Invariant($"Game price uses an explicitly approximate FY2026 aggregate-budget average for one generic 30 mm GAU-8/A ammunition round: ${fy2026BaseBudgetUsd:N0} divided by {fy2026BaseQuantity:N0} rounds = ${budgetAverageUsd:N4}, rounded to ${derivedRoundCostUsd:N0}. The cited budget entry identifies PGU-13 D/B HEI; it is a representative round proxy because the generic game item does not select a cartridge subtype. The source is not an item-level contract or invoice price."),
			"2026-10-30",
			FormattableString.Invariant($"PB 2027 Air Force Ammunition Procurement, Exhibit P-40a, P-1 line 352010 (Cartridges), Medium Cal Ammo, DODIC AB18: 30MM PGU-13 D/B. FY2026 Base quantity {fy2026BaseQuantity:N0} and total cost ${fy2026BaseBudgetUsd / 1_000_000:N3}M; published unit-cost column rounds to $0.000M. Derived budget average: ${fy2026BaseBudgetUsd:N0} / {fy2026BaseQuantity:N0} = ${budgetAverageUsd:N4} per round, rounded to ${derivedRoundCostUsd:N0}. The source description identifies the HEI PGU-13 D/B round as ammunition for the GAU-8/A cannon on the A-10."),
			fy2026BaseQuantity,
			"FY2026 Base aggregate procurement-budget average for 30 mm PGU-13 D/B HEI, used as a representative Proxy for the catalog's generic GAU-8/A ammunition item; not a published contract unit price.",
			"One modeled 30 mm ammunition round only; not the GAU-8/A gun, aircraft integration, or complete weapon system. The generic game entry does not select among GAU-8/A cartridge types, so PGU-13 D/B HEI is a representative subtype and not a claim that every modeled round is this cartridge or a combat mix. P-40a reports a rounded aggregate budget amount and a $0.000M rounded unit-cost field; medium-caliber program-support costs are not centrally tracked, and all cost inclusions are not itemized.");
	}

	private static void CorrectFy2026AmmunitionBudgetColumnLabels(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		// Preserve the exact v56/v57 fingerprints first; only the current v58 profiles
		// receive the corrected FY2026 table label and separate FY2023 weapon cross-reference.
		foreach (string weaponId in new[] { "m61a1", "gau8a" })
		{
			if (!weaponProfiles.TryGetValue(weaponId, out WeaponCostProfile? profile)
				|| profile.Evidence != CostEvidenceKind.Proxy
				|| !string.Equals(profile.SourceUrl, AirForceFy2027AmmunitionProcurementSource, StringComparison.Ordinal))
				continue;

			static string CorrectColumnLabel(string value) => value.Replace("FY2026 Base", "FY2026", StringComparison.Ordinal);
			WeaponCostProfile correctedProfile = profile with
			{
				Methodology = CorrectColumnLabel(profile.Methodology),
				ReferenceBasis = CorrectColumnLabel(profile.ReferenceBasis),
				ReferenceCostType = CorrectColumnLabel(profile.ReferenceCostType)
			};
			if (weaponId == "gau8a")
			{
				correctedProfile = correctedProfile with
				{
					Methodology = correctedProfile.Methodology.Replace(
						"The cited budget entry identifies PGU-13 D/B HEI;",
						"A separate USAF FY2023 P-40 description identifies PGU-13 D/B HEI for the GAU-8/A;",
						StringComparison.Ordinal),
					ReferenceBasis = correctedProfile.ReferenceBasis.Replace(
						"The source description identifies the HEI PGU-13 D/B round as ammunition for the GAU-8/A cannon on the A-10.",
						"A separate USAF FY2023 P-40 description identifies the HEI PGU-13 D/B round as ammunition for the GAU-8/A cannon on the A-10.",
						StringComparison.Ordinal) + FormattableString.Invariant(
						$" Cartridge-to-gun cross-reference: USAF PB 2023 Ammunition Procurement, Exhibit P-40, PGU-13 D/B description: {AirForceFy2023AmmunitionProcurementSource}.")
				};
			}
			weaponProfiles[weaponId] = correctedProfile;
		}
	}

	private static void ApplyProxyGau22aRoundCostReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("gau22a"))
			return;

		const long fy2026BudgetUsd = 14_054_000;
		const int fy2026Quantity = 58_558;
		double budgetAverageUsd = (double)fy2026BudgetUsd / fy2026Quantity;
		long derivedRoundCostUsd = RoundPositive(budgetAverageUsd, 1);
		weaponProfiles["gau22a"] = new WeaponCostProfile(
			"gau22a", derivedRoundCostUsd, CostEvidenceKind.Proxy,
			derivedRoundCostUsd, derivedRoundCostUsd, 2026, "USD",
			AirForceFy2027AmmunitionProcurementSource,
			FormattableString.Invariant($"Game price uses an explicitly approximate FY2026 aggregate-budget average for one generic 25 mm GAU-22/A ammunition round: ${fy2026BudgetUsd:N0} divided by {fy2026Quantity:N0} rounds = ${budgetAverageUsd:N4}, rounded to ${derivedRoundCostUsd:N0}. A separate USAF FY2023 P-40 description identifies the PGU-48/B round for the GAU-22/A on F-35/JSF, but the game item does not select ammunition subtype. The FY2027 budget table is not an item-level contract or invoice price."),
			"2026-10-30",
			FormattableString.Invariant($"PB 2027 Air Force Ammunition Procurement, Exhibit P-40a, P-1 line 352010 (Cartridges), Medium Cal Ammo, DODIC AB98: 25MM PGU-48/B. The FY2026 column lists quantity {fy2026Quantity:N0} and total cost ${(double)fy2026BudgetUsd / 1_000_000:N3}M; the published unit-cost column rounds to $0.000M. Derived budget average: ${fy2026BudgetUsd:N0} / {fy2026Quantity:N0} = ${budgetAverageUsd:N4} per round, rounded to ${derivedRoundCostUsd:N0}. Ammunition-to-gun cross-reference: USAF PB 2023 Ammunition Procurement, Exhibit P-40, DODIC AB98 description: {AirForceFy2023AmmunitionProcurementSource}."),
			fy2026Quantity,
			"FY2026 aggregate procurement-budget average for 25 mm PGU-48/B, used as a representative Proxy for the catalog's generic GAU-22/A per-round inventory item.",
			"One modeled 25 mm ammunition round only; not the GAU-22/A gun, aircraft integration, or complete weapon system. USAF PB 2023 P-40 identifies PGU-48/B for the GAU-22/A gun system on F-35/JSF; the generic game inventory does not distinguish cartridges or establish that every game round is PGU-48/B. The FY2027 P-40a source is a rounded aggregate budget amount with a $0.000M rounded unit-cost field; program-support costs are not centrally tracked and all cost inclusions are not itemized.");
	}

	private static void ApplyProxyAster30Reference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("aster30"))
			return;

		const decimal historicalAster30UnitCostEur = 1_400_000m;
		const decimal franceHicp2004AnnualAverage2015Base = 84.86m;
		const decimal franceHicp2025AnnualAverage2015Base = 124.43m;
		const decimal franceHicpSeptember2026Index2025Base = 103.45m;
		const decimal usdPerEurOnOctober27_2026 = 1.1150m;
		const int plannedAster30Quantity = 300;
		decimal franceHicp2004AnnualAverage2025Base =
			franceHicp2004AnnualAverage2015Base * 100m / franceHicp2025AnnualAverage2015Base;
		decimal normalizedUnroundedUsd = historicalAster30UnitCostEur
			* franceHicpSeptember2026Index2025Base / franceHicp2004AnnualAverage2025Base
			* usdPerEurOnOctober27_2026;
		long normalizedUsdEquivalent = RoundPriceToIncrement(normalizedUnroundedUsd, 1_000);
		weaponProfiles["aster30"] = new WeaponCostProfile(
			"aster30", normalizedUsdEquivalent, CostEvidenceKind.Proxy,
			null, null, 2004, "EUR", ParliamentAster30UnitCostSource,
			FormattableString.Invariant($"The French National Assembly's 2004 budget report gives €1.4M per Aster 30 missile. Treat 2004, the report's budget year, as the nominal-price-year assumption because the source does not state a different constant-price basis. Normalize to September 2026 USD-equivalent credits using France all-items HICP: 2004 annual average {franceHicp2004AnnualAverage2015Base:F2} (2015=100), 2025 annual average {franceHicp2025AnnualAverage2015Base:F2} (2015=100), rebased 2004 value {franceHicp2004AnnualAverage2025Base:F7} (2025=100), and September 2026 value {franceHicpSeptember2026Index2025Base:F2} (2025=100); convert at the ECB 27 October 2026 EUR/USD rate {usdPerEurOnOctober27_2026:F4}. Formula: €{historicalAster30UnitCostEur:N0} × ({franceHicpSeptember2026Index2025Base:F2} / {franceHicp2004AnnualAverage2025Base:F7}) × {usdPerEurOnOctober27_2026:F4} = ${normalizedUnroundedUsd:N2}; round to nearest $1,000 = ${normalizedUsdEquivalent:N0}. HICP is a consumer-price approximation, not a defence-procurement deflator. This price applies only to baseline Aster 30 and is not extrapolated to Aster 30 B1NT. Sources: {ParliamentAster30UnitCostSource}; {EurostatHicpAnnualIndexSource}; {InseeHicpSeptember2026Source}; {EcbEuroReferenceRatesSource}."),
			"2026-10-29",
			FormattableString.Invariant($"French National Assembly report no. 1114, registered for the 2004 budget: each SAMP/T section is estimated at €48.9M, to which the report says €1.4M per Aster 30 missile must be added; the Air Force plan is six sections and {plannedAster30Quantity} Aster 30 missiles. The per-missile figure is reported separately from the section price; the 300-missile plan is context and is not used to derive the published per-missile amount. The report does not state a separate constant-price year, so 2004 is the explicit nominal-price-year assumption."),
			plannedAster30Quantity,
			"Historical French budget-report per-missile Aster 30 acquisition estimate; Proxy for the baseline Aster 30 catalog item only, not B1NT.",
			"One baseline Aster 30 missile at the reported per-missile amount, normalized to 2026 USD-equivalent credits. The report lists the €48.9M SAMP/T section cost separately and says the €1.4M missile cost is additional; this is not the price of a complete SAMP/T section or battery. The report's 300-missile plan is not a divisor. Support, spares, packaging, logistics, training, export, FMS, and life-cycle inclusions are not itemized. The source does not identify a lot-specific invoice or a separate price base year.");
	}

	private static void ApplyProxyHarpoonBlock2Reference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("harpoon_blk2"))
			return;

		const double historicalProductionUnitCostUsd = 474_609;
		const double cpi1995AnnualAverage = 152.4;
		const double cpiSeptember2026 = 336.940;
		long normalizedGamePrice = RoundPositive(
			historicalProductionUnitCostUsd * cpiSeptember2026 / cpi1995AnnualAverage, 1);
		weaponProfiles["harpoon_blk2"] = new WeaponCostProfile(
			"harpoon_blk2", normalizedGamePrice, CostEvidenceKind.Proxy,
			normalizedGamePrice, normalizedGamePrice, 2026, "USD",
			GaoHarpoonHistoricalProductionCostSource,
			$"The game price uses GAO's historical Harpoon-family production unit cost of $474,609 and normalizes it with BLS CPI-U to September 2026 USD-equivalent credits: $474,609 × (336.940 / 152.4) = ${normalizedGamePrice:N0}. This is a consumer-price approximation, not a defense-procurement deflator or a current Block II contract price; it remains Proxy because the source is family-level and predates Block II.",
			"2026-10-29",
			"GAO/NSIAD-95-95 Appendix I Table I.1 lists Harpoon production unit cost $474,609 and quantity 6,073; Appendix II page 33 describes the common Navy/Air Force missile. CPI-U normalization uses the report's 1995 publication-year annual average, 152.4, and September 2026 all-items NSA index, 336.940.",
			6_073,
			"GAO historical Harpoon-family production unit-cost average, CPI-U normalized; Proxy for RGM-84L Harpoon Block II.",
			"One Harpoon-family production item at a historical average across 6,073 reported rounds; it is not specific to RGM-84L Block II, a current production lot, or an invoice. The report does not establish complete packaging, logistics, training, support, FMS, or stores inclusions. CPI-U is not a defense procurement deflator.");
	}

	private static void ApplyPublishedNsmReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (!weaponProfiles.ContainsKey("nsm"))
			return;

		weaponProfiles["nsm"] = new WeaponCostProfile(
			"nsm", 2_204_000, CostEvidenceKind.Published, 2_204_000, 2_250_000, 2027, "USD",
			NavyFy2027WeaponProcurementSource,
			"Game price uses the Navy FY2027 P-5 current multiyear-procurement negotiated unit cost for one exact Naval Strike Missile AUR, carrying nominal FY2027 USD unchanged as game credits. The same source lists a $2.250M unit tier for 20 additional quantities; the reference endpoints represent the two disclosed quantity tiers, not a statistical confidence interval. The selected $2.204M value is the 12-AUR FY2027 Base hardware line, not the $2.494M gross/weapon-system unit cost, which also reflects support/program costs.",
			"2026-10-29",
			"PB 2027 Navy WPN Book, P-5, P-1 Line 2292 / Naval Strike Missile (NSM), cost element 1.1.1 Naval Strike Missile: FY2027 Base 12 AURs at $2,204K each. Footnote (1) states the current MYP-negotiated FY2027 plan is 12 AURs at $2,204K plus 20 additional AURs at $2,250K (cost element 1.1.2).",
			12,
			"Navy FY2027 P-5 exact Naval Strike Missile AUR recurring hardware unit-cost line.",
			"One exact NSM all-up-round recurring hardware item at the 12-unit MYP price tier. Does not include the separately listed 20 additional-quantity tier, initial spares, production engineering support, other support/program costs, advance procurement, full system integration, or an FMS package. Nominal FY2027 USD is not inflation-adjusted.");
	}

	private static void ApplySinglePointProxyReferenceBounds(
		Dictionary<string, WeaponCostProfile> weaponProfiles,
		string weaponId)
	{
		if (!weaponProfiles.TryGetValue(weaponId, out WeaponCostProfile? profile)
			|| profile.Evidence != CostEvidenceKind.Proxy)
			return;

		if (profile.ReferenceLowUsd.HasValue || profile.ReferenceHighUsd.HasValue)
		{
			if (!profile.ReferenceLowUsd.HasValue || !profile.ReferenceHighUsd.HasValue)
				throw new InvalidOperationException($"Proxy weapon profile '{weaponId}' must define both reference bounds or neither.");
			return;
		}

		weaponProfiles[weaponId] = profile with
		{
			ReferenceLowUsd = profile.UnitPriceUsd,
			ReferenceHighUsd = profile.UnitPriceUsd,
			Methodology = profile.Methodology
				+ " Equal USD reference endpoints encode this single source-derived price point after normalization; they are not a statistical confidence interval."
		};
	}

	private static void SetAgm65ProxyProfile(
		Dictionary<string, WeaponCostProfile> weaponProfiles,
		string weaponId,
		long normalizedPriceUsd,
		int referenceQuantity,
		string sourceUrl,
		string methodology,
		string referenceBasis,
		string referenceCostType,
		string referenceInclusions)
	{
		if (!weaponProfiles.ContainsKey(weaponId))
			return;
		weaponProfiles[weaponId] = new WeaponCostProfile(
			weaponId, normalizedPriceUsd, CostEvidenceKind.Proxy, normalizedPriceUsd, normalizedPriceUsd,
			2026, "USD", sourceUrl, methodology, "2026-10-29", referenceBasis, referenceQuantity,
			referenceCostType, referenceInclusions);
	}

	private static void ApplyProxyEa37bReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("ea37b"))
		{
			const long referenceUnitCostUsd = 138_425_000;
			const double cpi2023AnnualAverage = 304.702;
			const double cpiSeptember2026 = 336.940;
			long normalizedGamePrice = RoundPositive(referenceUnitCostUsd * cpiSeptember2026 / cpi2023AnnualAverage, 1);
			unitProfiles["ea37b"] = new UnitCostProfile(
				"ea37b", normalizedGamePrice, CostEvidenceKind.Proxy,
				referenceUnitCostUsd, referenceUnitCostUsd, 2023, "USD",
				AirForceFy2024CompassCallProcurementSource,
				"The Air Force FY2024 P-40 publishes a FY2023 EC-37B gross/weapon-system unit cost of $138.425M for a quantity of four. Because this is a mixed weapon-system procurement cost rather than flyaway aircraft cost, it is a historical Proxy for the current EA-37B catalog entry, normalized with CPI-U to September 2026 USD-equivalent credits ($153,070,605). CPI-U is a general consumer-price approximation, not a defense procurement deflator.",
				"2026-10-28",
				"FY2024 Air Force Aircraft Procurement Volume I, P-40 CALL00 / Compass Call: FY2023 quantity 4, Gross/Weapon System Cost $553.700M and Gross/Weapon System Unit Cost $138.425M (cross-check $553.700M / 4). The P-40 identifies the re-host platform as EC-37B; the Air Force later redesignated it EA-37B. CPI-U conversion: $138,425,000 * (September 2026 all-items NSA index 336.940 / 2023 annual-average index 304.702) = $153,070,605.05, rounded to the nearest USD-equivalent credit.",
				4,
				"FY2023 EC-37B Compass Call Gross/Weapon System Unit Cost; a historical program-level per-aircraft Proxy for the current EA-37B catalog definition.",
				"The source labels this Gross/Weapon System Unit Cost, not Flyaway Unit Cost. Its description says procurement includes aircraft purchase, mission-system modification kits, installation, integration engineering, certification/test, a weapon-system trainer, support equipment, and other program-support costs; it does not allocate each element to the four-aircraft denominator. This therefore must not be presented as a bare-airframe contract price or a current EA-37B replacement/FMS/life-cycle cost. The catalog has no separate purchased trainer/support-equipment unit, so this is only a disclosed game platform-price Proxy; CPI-U sources: " + BlsCpiHistoricalTableSource + " ; " + BlsCpiSeptember2026Source);
		}
	}

	private static void ApplyPublishedF35AReference(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("f35a"))
		{
			unitProfiles["f35a"] = new UnitCostProfile(
				"f35a", 127_153_000, CostEvidenceKind.Proxy, 127_153_000, 127_153_000, 2026, "USD",
				AirForceFy2026F35ProcurementSource,
				"Game price adopts the USAF FY2026 F-35 program P-40 flyaway unit-cost estimate as 2026 USD-equivalent credits without a balance multiplier. The official Air Force procurement line is program-level rather than lot-specific; it is treated as a published F-35A proxy, not an invoice or definitized contract price.",
				"2026-10-25",
				"PB 2026 Air Force P-40 ATA000 / F-35: FY2026 Base procurement quantity 24 and Flyaway Unit Cost $127.153M. The service's aircraft procurement line is used as an F-35A proxy; no lot-specific aircraft price is claimed.",
				24,
				"USAF FY2026 F-35 program Flyaway Unit Cost; proxy for the F-35A definition.",
				"One aircraft flyaway unit-cost estimate from the Air Force program line; not a lot-specific contract, full support package, FMS case, or a quote for separately itemized stores.");
		}
	}

	private static void ApplyPublishedSm6Reference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("sm6"))
		{
			weaponProfiles["sm6"] = new WeaponCostProfile(
				"sm6", 5_448_667, CostEvidenceKind.Proxy, 5_448_667, 5_448_667, 2026, "USD",
				ArmyFy2027MissileProcurementSource,
				"Game price adopts the Army FY2027 P-5a FY2026 recurring missile cost as 2026 USD-equivalent credits without an added balance multiplier. The source plans Block IA SM-6; it is used as a proxy for this generic RIM-174 catalog definition, not as a contract invoice or complete weapon-system price.",
				"2026-10-26",
				"PB 2027 Army P-5a, C81216 / Standard Missile-6: FY2026 recurring cost, 6 missiles at $5,448.667K each; the exhibit remarks that the Army plans Block IA.",
				6,
				"Army FY2026 P-5a recurring missile cost; Block IA proxy for the generic SM-6 definition.",
				"One missile recurring-cost line only; excludes the separately listed $307K FY2026 canister, support/program-management lines, and full system or FMS costs.");
		}
	}

	private static void ApplyPublishedHellfireReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("hellfire"))
		{
			weaponProfiles["hellfire"] = new WeaponCostProfile(
				"hellfire", 139_400, CostEvidenceKind.Proxy, 139_400, 270_200, 2026, "USD",
				NavyFy2027WeaponProcurementSource,
				"Game price adopts the Navy FY2026 recurring hardware unit-cost estimate for Longbow Hellfire as 2026 USD-equivalent credits without an extra balance multiplier. The published line is variant-specific, so it is a proxy for the generic AGM-114 definition, not a claim that every Hellfire variant has this price.",
				"2026-10-27",
				"PB 2027 Navy P-5, item 1.1.1 Longbow Hellfire Missile: FY2025 5 missiles at $270,200 each; FY2026 Base 10 missiles at $139,400 each. The game uses the FY2026 Base recurring hardware figure.",
				10,
				"Navy FY2026 recurring missile hardware unit-cost estimate; Longbow Hellfire proxy for generic AGM-114.",
				"One Longbow Hellfire recurring hardware line only. The broader budget exhibit lists ordnance handling equipment and support separately; this is not a complete support or FMS package price.");
		}
	}

	private static void ApplyPublishedAim120dReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("aim120d"))
		{
			weaponProfiles["aim120d"] = new WeaponCostProfile(
				"aim120d", 1_169_000, CostEvidenceKind.Proxy, 1_169_000, 1_178_000, 2026, "USD",
				AirForceFy2027WeaponProcurementSource,
				"Game price adopts the FY2026 AIM-120 All Up Round unit cost as 2026 USD-equivalent credits without an extra balance multiplier. The official budget remarks say unit cost is the same for each variant/service, but the procurement history is family-level rather than AIM-120D-only; this is a documented family proxy, not a variant-specific contract price.",
				"2026-10-27",
				"FY2027 Air Force P-5a procurement history: FY2025 AIM-120 AUR, 411 units at $1.178M; FY2026, 237 units at $1.169M. Remarks: unit cost depends on quantity and is the same for each variant/service. Applied to AIM-120D using that explicit family-level statement.",
				237,
				"Air Force FY2026 AIM-120 All Up Round (AUR) procurement-history unit cost; family-level proxy for AIM-120D.",
				"One AUR. The exhibit does not separately enumerate all packaging, logistics, or support inclusions for this P-5a item; no FMS package price is claimed.");
		}
	}

	private static void ApplyPublishedAgm158cReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("agm158c"))
		{
			weaponProfiles["agm158c"] = new WeaponCostProfile(
				"agm158c", 3_089_000, CostEvidenceKind.Published, 3_034_000, 3_089_000, 2026, "USD",
				AirForceFy2026MissileProcurementSource,
				"Game price adopts the Air Force FY2026 LRASM recurring hardware unit cost for the exact AGM-158C line as 2026 USD-equivalent credits without a balance multiplier. The FY2026 P-5 lists AGM-158C-3 separately at a different price; that variant is not substituted for this catalog entry.",
				"2026-10-27",
				"PB 2026 Air Force P-5 Cost Analysis, LRASM0 / Hardware - LRASM Cost / Recurring Cost: FY2025 AGM-158C, 151 units at $3.034M; FY2026 Base, 83 units at $3.089M. The same exhibit separates AGM-158C-3 (FY2026 10 units at $4.124M).",
				83,
				"USAF FY2026 recurring hardware unit cost; exact AGM-158C line, not C-3.",
				"One AGM-158C recurring hardware item only. Excludes separately reported initial spares, support, engineering/obsolescence, tooling, launcher/integration, and FMS package costs.");
		}
	}

	private static void ApplyProxyAgm88Reference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("agm88"))
		{
			weaponProfiles["agm88"] = new WeaponCostProfile(
				"agm88", 1_727_000, CostEvidenceKind.Proxy, 1_727_000, 2_616_104, 2026, "USD",
				NavyFy2027WeaponProcurementSource,
				"Game price adopts the Navy FY2026 AGM-88G All Up Round procurement unit cost as 2026 USD-equivalent credits without a balance multiplier. AGM-88G AARGM-ER is a later, extended-range variant and is used only as a documented price proxy for the generic AGM-88 catalog item, not as an exact price for every HARM variant.",
				"2026-10-27",
				"PB 2027 Navy P-5, item 2327 AARGM-ER, cost element 1.1.1 AGM-88G All Up Round: prior years 154 units at $2.616104M; FY2026 82 units at $1.727M. The exhibit lists containers, telemetry sections, support equipment, and engineering changes separately.",
				82,
				"Navy FY2026 AGM-88G AARGM-ER All Up Round; price proxy for the generic AGM-88 definition.",
				"One AGM-88G AUR recurring missile item used as a proxy only; not a generic HARM variant-specific price. Excludes separately listed containers, telemetry sections, support equipment, engineering changes, and full system/FMS costs.");
		}
	}

	private static void ApplyProxyEssmBlock2Reference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("essm_blk2"))
		{
			weaponProfiles["essm_blk2"] = new WeaponCostProfile(
				"essm_blk2", 1_351_000, CostEvidenceKind.Proxy, 1_351_000, 1_351_000, 2026, "USD",
				NavyFy2027WeaponProcurementSource,
				"Game price adopts the Navy FY2024-FY2026 negotiated ESSM unit missile cost as 2026 USD-equivalent credits without an extra balance multiplier. The budget line is program-level while this catalog entry is Block 2, so it remains a family proxy rather than a Block 2-specific invoice price.",
				"2026-10-28",
				"PB 2027 Navy P-5, P-1 2307 / Evolved Sea Sparrow Missile: footnote (1) states FY2024-FY2026 contracts were negotiated at $1.351M per missile; FY2026 quantity 305 is projected using that unit cost.",
				305,
				"Navy FY2024-FY2026 negotiated ESSM unit missile cost; proxy for RIM-162 ESSM Block 2 AUR.",
				"One ESSM missile unit cost only. Shipping containers and support are listed separately; the FY2026 Gross/Weapon System Unit Cost of $1.650M is not substituted for the negotiated missile unit cost. Not a complete system, support, or FMS package price.");
		}
	}

	private static void ApplyProxyJassmErReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("jassm_er"))
		{
			weaponProfiles["jassm_er"] = new WeaponCostProfile(
				"jassm_er", 1_450_000, CostEvidenceKind.Proxy, 1_450_000, 1_450_000, 2025, "USD",
				AirForceFy2026MissileProcurementSource,
				"Game price uses the USAF FY2025 recurring flyaway cost for AGM-158B-2 as a documented proxy for the catalog's baseline AGM-158B JASSM-ER. The nominal FY2025 USD amount is carried unchanged as the game-credit reference; it is not represented as inflation-adjusted FY2026 dollars or as an exact base-B price.",
				"2026-10-28",
				"PB 2026 Air Force P-5 Cost Analysis, JASSM0 / Joint Air-Surface Standoff Missile / Flyaway - Flyaway End Item Cost / Recurring Cost: FY2025, 150 AGM-158B-2 units at $1.450M each.",
				150,
				"USAF FY2025 recurring flyaway end-item cost; AGM-158B-2 price proxy for the baseline AGM-158B JASSM-ER definition.",
				"One recurring flyaway end item only. Excludes separately listed initial spares and engineering/tooling/maintenance/support costs, aircraft integration, and FMS/package costs. Nominal FY2025 source-year value is not inflation-adjusted.");
		}
	}

	private static void ApplyProxyRim116Reference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("rim116"))
		{
			weaponProfiles["rim116"] = new WeaponCostProfile(
				"rim116", 811_978, CostEvidenceKind.Proxy, 811_978, 811_978, 2027, "USD",
				NavyFy2027WeaponProcurementSource,
				"Game price uses the sum of the five FY2027 Base recurring EF008 Block 2 missile component unit costs, rounded to the nearest dollar. The game catalog entry is generic RIM-116 RAM, while the Navy exhibit prices Block 2 components; this is a documented variant proxy. The nominal FY2027 USD value is carried unchanged as game credits and is not inflation-adjusted to 2026 USD.",
				"2026-10-28",
				"PB 2027 Navy P-5, P-1 2242 / Rolling Airframe Missile, Hardware - EF008 Block 2 Missile Cost: FY2027 Base lists G&C $628,496.00, propulsion $91,629.31, safe and arm device $7,862.07, ordnance pack $55,904.00, and warhead $28,086.21, each for 116 items; sum $811,977.59 per missile, rounded to $811,978.",
				116,
				"Navy FY2027 recurring hardware cost for five Block 2 missile components; proxy for the generic RIM-116 RAM catalog definition.",
				"One missile's five recurring Block 2 component costs only. The P-5 lists EF007 canister hardware separately and separately reports support costs; neither canister nor support is included. Nominal FY2027 source-year USD is not inflation-adjusted; not a complete system or FMS package price.");
		}
	}

	private static void ApplyProxySm2MrReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("sm2mr"))
		{
			weaponProfiles["sm2mr"] = new WeaponCostProfile(
				"sm2mr", 2_526_000, CostEvidenceKind.Proxy, 2_526_000, 2_556_000, 2025, "USD",
				NavyFy2025WeaponProcurementSource,
				"Game price uses the Navy FY2025 SM-2 Block IIIC procurement-history unit cost as a documented proxy for the catalog's generic RIM-66M SM-2MR. The nominal FY2025 USD amount is carried unchanged as game credits; it is not inflation-adjusted to 2026 USD.",
				"2026-10-28",
				"PB 2025 Navy P-5a, P-1 2356 / Standard Missiles Mods, item 1.1.1 FK007 SM-2 BLK IIIC: FY2025 quantity 17 at $2.526M each; FY2024 quantity 24 at $2.556M each.",
				17,
				"Navy FY2025 SM-2 Block IIIC procurement-history unit cost; proxy for the generic RIM-66M SM-2MR catalog definition.",
				"One missile procurement-history unit only. Excludes separately listed canister, Block IIIA modification, and support costs. The Block IIIC cost is a proxy for the generic RIM-66M entry, not a variant-specific price for every SM-2MR configuration; nominal FY2025 USD is not inflation-adjusted.");
		}
	}

	private static void ApplyPublishedThaadInterceptorReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("thaad"))
		{
			weaponProfiles["thaad"] = new WeaponCostProfile(
				"thaad", 11_983_259, CostEvidenceKind.Published, 11_983_259, 11_983_259, 2027, "USD",
				ArmyFy2027MissileProcurementSource,
				"Game price uses the Army FY2027 P-5 C20211 recurring hardware unit cost for one THAAD interceptor. The nominal FY2027 USD amount is carried unchanged as game credits and is not inflation-adjusted to 2026 USD; it is a published budget estimate, not an invoice or a complete THAAD battery price.",
				"2026-10-28",
				"PB 2027 Army P-5 Cost Analysis, P-1 8046C20200 / C20211 Talon Interceptor Procurement: FY2027 Base lists 27 interceptors at $11,983.259K each ($323.548M total). The cost-elements table identifies this recurring hardware line as Interceptor.",
				27,
				"Army FY2027 recurring interceptor hardware unit cost; one THAAD interceptor.",
				"One interceptor recurring hardware line only. Not the full battery, launchers, radar, ground components, obsolescence mitigation, stockpile reliability, support, or an FMS package. Nominal FY2027 USD is not inflation-adjusted to 2026 USD.");
		}
	}

	private static void ApplyPublishedSm3IiaReference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("sm3_iia"))
		{
			weaponProfiles["sm3_iia"] = new WeaponCostProfile(
				"sm3_iia", 28_686_000, CostEvidenceKind.Published, 28_686_000, 28_703_000, 2026, "USD",
				MdaFy2026ProcurementSource,
				"Game price uses the exact SM-3 Block IIA FY2026 recurring flyaway unit-cost estimate as 2026 USD-equivalent credits without a balance multiplier. The published budget line is an estimate, not an invoice or definitized contract price; canisters and support costs are separately listed and excluded.",
				"2026-10-28",
				"PB 2026 Missile Defense Agency P-5, MD14 / SM-3 Block IIA: FY2025 12 interceptors at $28.703M each; FY2026 Base 12 at $28.686M each. The selected price is the exact-variant FY2026 recurring flyaway line.",
				12,
				"MDA FY2026 budget estimate, P-5 recurring flyaway unit cost for one SM-3 Block IIA interceptor.",
				"One recurring flyaway interceptor unit only. Separately listed canister procurement, investment spares, service-life evaluation, maintenance, obsolescence, and broader system/support costs are excluded.");
		}
	}

	private static void ApplyEstimatedGbu31Reference(Dictionary<string, WeaponCostProfile> weaponProfiles)
	{
		if (weaponProfiles.ContainsKey("gbu31"))
		{
			weaponProfiles["gbu31"] = new WeaponCostProfile(
				"gbu31", 60_468, CostEvidenceKind.Estimated, null, null, 2026, "USD",
				AirForceFy2026AmmunitionProcurementSource,
				"This is a transparent composite game-price estimate, not a published complete GBU-31 unit price. It adds one FY2026 JDAM tail-kit average to the FY2000 Mk-84 bomb-body and load/assemble/pack budget costs normalized by the general CPI-U to September 2026. CPI-U is not a defense procurement deflator; the extrapolation is approximate.",
				"2026-10-28",
				"PB 2026 USAF P-5, line 353620 / Joint Direct Attack Munition: FY2026 Base tail-kit total $82.024M / 1,500 kits = $54,682.67 each. USAF FY2002 Weapon System Cost Analysis P-5 (June 2001), FY2000 Mk-84 components: bomb body $2,001.81 + load/assemble/pack $954.78. BLS CPI-U all-items NSA annual average 2000=172.2; September 2026=336.940. Estimate: ($2,001.81 + $954.78) * (336.940 / 172.2) + ($82,024,000 / 1,500) = $60,467.76, rounded to $60,468. Sources: " + AirForceFy2002Mk84P5Source + " ; " + BlsCpiHistoricalTableSource,
				null,
				"Composite component estimate for one Mk-84-based GBU-31-like weapon; not a published complete-round procurement cost.",
				"Includes one FY2026 average JDAM tail kit and CPI-U-normalized FY2000 Mk-84 bomb-body plus load/assemble/pack budget amounts. It is incomplete: the historical exhibit marks unpriced explosive materials as government-furnished; no fuze, explosive-fill value, separately listed lugs/pallets, modern production-cost change, test/handling, aircraft integration, or support/FMS package is claimed.");
		}
	}

	private static void ApplyPackagePriceOverrides(
		Dictionary<string, UnitCostProfile> unitProfiles,
		IEnumerable<UnitCostProfile>? overrides)
	{
		HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
		foreach (UnitCostProfile profile in overrides ?? Array.Empty<UnitCostProfile>())
		{
			if (profile == null || string.IsNullOrWhiteSpace(profile.DefinitionId) || !seen.Add(profile.DefinitionId)
				|| !unitProfiles.ContainsKey(profile.DefinitionId))
				throw new InvalidOperationException("单位价格包包含空档案、重复 ID 或不存在的单位定义。");
			unitProfiles[profile.DefinitionId] = profile;
		}
	}

	private static void ApplyPackageWeaponPriceOverrides(
		Dictionary<string, WeaponCostProfile> weaponProfiles,
		IEnumerable<WeaponCostProfile>? overrides)
	{
		HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
		foreach (WeaponCostProfile profile in overrides ?? Array.Empty<WeaponCostProfile>())
		{
			if (profile == null || string.IsNullOrWhiteSpace(profile.DefinitionId) || !seen.Add(profile.DefinitionId)
				|| !weaponProfiles.ContainsKey(profile.DefinitionId))
				throw new InvalidOperationException("武器价格包包含空档案、重复 ID 或不存在的武器定义。");
			weaponProfiles[profile.DefinitionId] = profile;
		}
	}

	private static void ApplyPublishedUnitReferences(Dictionary<string, UnitCostProfile> unitProfiles)
	{
		if (unitProfiles.ContainsKey("f15ex"))
		{
			unitProfiles["f15ex"] = new UnitCostProfile(
				"f15ex", 115_000_000, CostEvidenceKind.Published, 101_495_000, 115_000_000, 2026, "USD",
				AirForceFy2027F15ExProcurementSource,
				"Game price adopts the FY2026 F-15EX flyaway unit cost in the Air Force FY2027 P-40 as 2026 USD-equivalent credits, with no added balance multiplier. It is a published budget value, not an invoice or definitized contract price; the same exhibit reports a different FY2027 flyaway estimate for a larger quantity.",
				"2026-10-25",
				"PB 2027 Air Force P-40, F015EX: FY2026 procurement quantity 1 and Flyaway Unit Cost $115.000M; FY2027 Base quantity 24 and Flyaway Unit Cost $101.495M. The FY2026 rate is selected to preserve the catalog's 2026 USD-equivalent price basis.",
				1,
				"Air Force FY2026 Flyaway Unit Cost for one F-15EX, PB2027 P-40.",
				"One F-15EX aircraft flyaway line; excludes separately itemized stores in this game's quote. Not a complete support package, FMS case, or guaranteed contract price.");
		}
	}

	private static void ApplyPublishedWeaponReferences(Dictionary<string, WeaponCostProfile> weaponProfiles, bool includePac3Mse)
	{
		if (weaponProfiles.ContainsKey("amraam"))
		{
			weaponProfiles["amraam"] = new WeaponCostProfile(
				"amraam", 1_169_000, CostEvidenceKind.Proxy, 1_169_000, 1_178_000, 2026, "USD",
				AirForceFy2027WeaponProcurementSource,
				"Game price adopts the FY2026 AIM-120 All Up Round unit cost as 2026 USD-equivalent credits without an extra balance multiplier; the public source is family-level, so it is a proxy for this C/C-4 definition.",
				"2026-10-25",
				"FY2027 Air Force P-5a procurement history: FY2025 AIM-120 AUR, 411 units at $1.178M; FY2026, 237 units at $1.169M. The source notes quantity dependence and equal unit cost across services/variants.",
				237,
				"AIM-120 All Up Round (AUR) procurement-history unit cost; not a foreign military sales package price.",
				"One AUR. The exhibit does not separately enumerate all packaging, logistics, or support inclusions for this P-5a item.");
		}
		if (weaponProfiles.ContainsKey("aim9x"))
		{
			weaponProfiles["aim9x"] = new WeaponCostProfile(
				"aim9x", 561_236, CostEvidenceKind.Published, 476_423, 561_236, 2026, "USD",
				NavyFy2027WeaponProcurementSource,
				"Game price uses the FY2026 Navy budget unit-cost figure rounded to the nearest dollar as 2026 USD-equivalent credits; it is a budget estimate, not an invoice or a separate balance multiplier.",
				"2026-10-25",
				"FY2027 Navy P-5 Sidewinder Block II: FY2025 unit cost $476,422.70 for 608 units and FY2026 $561,236.22 for 127 units. The exhibit marks the basis [Flyaway]; its footnote describes FY2025 as a composite Lot 25/Lot 26 cost and notes quantity dependence.",
				127,
				"Navy FY2026 budget estimate, P-5 gross/weapon-system unit-cost line for Sidewinder Block II ([Flyaway]).",
				"One Sidewinder Block II missile cost line; not a complete FMS package. The FY2026 value is a published budget estimate.");
		}
		if (includePac3Mse && weaponProfiles.ContainsKey("pac3_mse"))
		{
			weaponProfiles["pac3_mse"] = new WeaponCostProfile(
				"pac3_mse", 3_889_727, CostEvidenceKind.Published, 3_825_131, 3_889_727, 2026, "USD",
				ArmyFy2026MissileProcurementSource,
				"Game price adopts the Army FY2026 P-5a Missile Hardware unit-cost estimate as 2026 USD-equivalent credits without an added balance multiplier. The budget notes that the FY2024-FY2026 multiyear-contract unit cost remained subject to definitization.",
				"2026-10-25",
				"Army FY2026 Missile Procurement P-5a: FY2023 Missile Hardware, 252 each at $3,825.131K; FY2026, 121 each at $3,889.727K. This is the missile-hardware line, not the separately described ancillary hardware/producibility-resilience allocation.",
				121,
				"Army FY2026 budget estimate, P-5a Missile Hardware procurement-history unit cost for PAC-3 MSE (DODIC C53101).",
				"One PAC-3 MSE missile hardware line. Excludes the separately listed ancillary hardware and producibility-resilience allocations; not a complete system or FMS package price.");
		}
	}

	public bool TryGetUnit(string definitionId, out UnitCostProfile profile) =>
		_unitsById.TryGetValue(definitionId ?? string.Empty, out profile!);

	public bool TryGetWeapon(string definitionId, out WeaponCostProfile profile) =>
		_weaponsById.TryGetValue(definitionId ?? string.Empty, out profile!);

	/// <summary>
	/// Creates a stable identity for the effective prices a scenario can actually transact.
	/// Unlike <see cref="Fingerprint"/>, this deliberately excludes unrelated content packages.
	/// Package ownership and transitive package hashes are validated separately by the scenario
	/// package loader.
	/// </summary>
	internal bool TryComputeScenarioPriceFingerprint(IEnumerable<string> unitDefinitionIds,
		IEnumerable<string> weaponDefinitionIds, out string fingerprint, out string reason)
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
		var unitProfiles = new UnitCostProfile[unitIds.Length];
		for (int index = 0; index < unitIds.Length; index++)
		{
			if (!_unitsById.TryGetValue(unitIds[index], out UnitCostProfile? profile) || profile is null)
			{
				reason = $"预算关包引用的单位没有有效价格档案：{unitIds[index]}。";
				return false;
			}
			unitProfiles[index] = profile;
		}
		var weaponProfiles = new WeaponCostProfile[weaponIds.Length];
		for (int index = 0; index < weaponIds.Length; index++)
		{
			if (!_weaponsById.TryGetValue(weaponIds[index], out WeaponCostProfile? profile) || profile is null)
			{
				reason = $"预算关包引用的武器没有有效价格档案：{weaponIds[index]}。";
				return false;
			}
			weaponProfiles[index] = profile;
		}

		StringBuilder canonical = new();
		AppendFingerprintField(canonical, $"scenario-economy-price-policy={PolicyVersion}");
		AppendFingerprintField(canonical, $"game-price-year={GamePriceYear}");
		AppendFingerprintField(canonical, $"game-currency={GameCurrency}");
		AppendFingerprintField(canonical, $"unit-count={unitProfiles.Length}");
		foreach (UnitCostProfile profile in unitProfiles)
			AppendUnitPriceProfileFingerprint(canonical, profile);
		AppendFingerprintField(canonical, $"weapon-count={weaponProfiles.Length}");
		foreach (WeaponCostProfile profile in weaponProfiles)
			AppendWeaponPriceProfileFingerprint(canonical, profile);
		fingerprint = ComputeSha256Hex(Encoding.UTF8.GetBytes(canonical.ToString()));
		reason = string.Empty;
		return true;
	}

	private static void AppendUnitPriceProfileFingerprint(StringBuilder canonical, UnitCostProfile profile)
	{
		AppendFingerprintField(canonical, "unit");
		AppendFingerprintField(canonical, profile.DefinitionId);
		AppendFingerprintField(canonical, profile.PlatformPriceUsd.ToString(CultureInfo.InvariantCulture));
		AppendFingerprintField(canonical, ((int)profile.Evidence).ToString(CultureInfo.InvariantCulture));
		AppendFingerprintField(canonical, profile.ReferenceLowUsd?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
		AppendFingerprintField(canonical, profile.ReferenceHighUsd?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
		AppendFingerprintField(canonical, profile.ReferencePriceYear?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
		AppendFingerprintField(canonical, profile.ReferenceCurrency);
		AppendFingerprintField(canonical, profile.SourceUrl);
		AppendFingerprintField(canonical, profile.SourceAccessDate);
		AppendFingerprintField(canonical, profile.ReferenceBasis);
		AppendFingerprintField(canonical, profile.ReferenceQuantity?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
		AppendFingerprintField(canonical, profile.ReferenceCostType);
		AppendFingerprintField(canonical, profile.ReferenceInclusions);
		AppendFingerprintField(canonical, profile.Methodology);
	}

	private static void AppendWeaponPriceProfileFingerprint(StringBuilder canonical, WeaponCostProfile profile)
	{
		AppendFingerprintField(canonical, "weapon");
		AppendFingerprintField(canonical, profile.DefinitionId);
		AppendFingerprintField(canonical, profile.UnitPriceUsd.ToString(CultureInfo.InvariantCulture));
		AppendFingerprintField(canonical, ((int)profile.Evidence).ToString(CultureInfo.InvariantCulture));
		AppendFingerprintField(canonical, profile.ReferenceLowUsd?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
		AppendFingerprintField(canonical, profile.ReferenceHighUsd?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
		AppendFingerprintField(canonical, profile.ReferencePriceYear?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
		AppendFingerprintField(canonical, profile.ReferenceCurrency);
		AppendFingerprintField(canonical, profile.SourceUrl);
		AppendFingerprintField(canonical, profile.SourceAccessDate);
		AppendFingerprintField(canonical, profile.ReferenceBasis);
		AppendFingerprintField(canonical, profile.ReferenceQuantity?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
		AppendFingerprintField(canonical, profile.ReferenceCostType);
		AppendFingerprintField(canonical, profile.ReferenceInclusions);
		AppendFingerprintField(canonical, profile.Methodology);
	}

	/// <summary>Creates the same explicit game-only unit estimate used to seed the catalog.</summary>
	public static UnitCostProfile CreateEstimatedUnitProfile(UnitDefinition definition)
	{
		if (definition is null)
			throw new ArgumentNullException(nameof(definition));
		return new UnitCostProfile(
			definition.Id,
			EstimatePlatformPrice(definition),
			CostEvidenceKind.Estimated,
			null,
			null,
			null,
			string.Empty,
			string.Empty,
			$"Estimate policy v{EstimateMethodologyVersion}: platform class baseline scaled by the definition's modeled role/capability fields; excludes stores, fuel and support assets.",
			ReferenceCostType: "Estimated game-only platform baseline",
			ReferenceInclusions: "Platform only; excludes stores, fuel, and support assets.");
	}

	public long GetDefaultDeploymentPrice(UnitDefinition definition)
	{
		if (!TryBuildUnitLines(definition, definition.DefaultLoadout, out IReadOnlyList<BudgetCostLine> lines, out long total, out string reason))
			throw new InvalidOperationException(reason);
		return total;
	}

	public bool TryBuildUnitLines(
		UnitDefinition definition,
		IEnumerable<LoadoutEntry>? selectedLoadout,
		out IReadOnlyList<BudgetCostLine> lines,
		out long totalUsd,
		out string reason)
	{
		lines = Array.Empty<BudgetCostLine>();
		totalUsd = 0;
		if (definition == null || !_unitsById.TryGetValue(definition.Id, out UnitCostProfile? unitProfile) || unitProfile == null)
		{
			reason = "单位成本目录中没有该稳定定义编号。";
			return false;
		}
		return TryBuildUnitLinesCore(definition, selectedLoadout, unitProfile.PlatformPriceUsd,
			out lines, out totalUsd, out reason);
	}

	/// <summary>
	/// Builds the same Core purchase lines for an unsaved authoring draft whose
	/// explicitly confirmed platform price has not yet been added to this catalog.
	/// Weapon prices and all validation remain owned by this cost catalog.
	/// </summary>
	public bool TryBuildUnitLinesWithPlatformPrice(
		UnitDefinition definition,
		IEnumerable<LoadoutEntry>? selectedLoadout,
		long platformPriceUsd,
		out IReadOnlyList<BudgetCostLine> lines,
		out long totalUsd,
		out string reason)
	{
		lines = Array.Empty<BudgetCostLine>();
		totalUsd = 0;
		if (definition == null || string.IsNullOrWhiteSpace(definition.Id))
		{
			reason = "单位定义缺少稳定编号，无法报价。";
			return false;
		}
		if (platformPriceUsd <= 0)
		{
			reason = "平台单价必须为正数；缺价不能按免费单位报价。";
			return false;
		}
		return TryBuildUnitLinesCore(definition, selectedLoadout, platformPriceUsd,
			out lines, out totalUsd, out reason);
	}

	private bool TryBuildUnitLinesCore(
		UnitDefinition definition,
		IEnumerable<LoadoutEntry>? selectedLoadout,
		long platformPriceUsd,
		out IReadOnlyList<BudgetCostLine> lines,
		out long totalUsd,
		out string reason)
	{
		lines = Array.Empty<BudgetCostLine>();
		totalUsd = 0;
		List<BudgetCostLine> built = new();
		long subtotal = 0;
		if (!TryAddLine(built, BudgetCostLineKind.Platform, definition.Id, 1, platformPriceUsd, ref subtotal))
		{
			reason = "平台报价超出安全金额范围。";
			return false;
		}

		LoadoutEntry[] requestedLoadout = (selectedLoadout ?? definition.DefaultLoadout ?? Array.Empty<LoadoutEntry>()).ToArray();
		if (requestedLoadout.Any(entry => entry == null || entry.Count < 0
			|| (entry.Count > 0 && string.IsNullOrWhiteSpace(entry.WeaponId))))
		{
			reason = "挂载报价包含无效武器编号或负数量。";
			return false;
		}
		LoadoutEntry[] entries;
		try
		{
			entries = requestedLoadout
				.Where(entry => entry.Count > 0)
				.GroupBy(entry => entry.WeaponId, StringComparer.OrdinalIgnoreCase)
				.Select(group => new LoadoutEntry(group.Key, group.Aggregate(0, (count, entry) => checked(count + entry.Count))))
				.OrderBy(entry => entry.WeaponId, StringComparer.OrdinalIgnoreCase)
				.ToArray();
		}
		catch (OverflowException)
		{
			reason = "挂载报价数量超出安全范围。";
			return false;
		}
		foreach (LoadoutEntry entry in entries)
		{
			if (string.IsNullOrWhiteSpace(entry.WeaponId) || entry.Count <= 0
				|| !_weaponsById.TryGetValue(entry.WeaponId, out WeaponCostProfile? weaponProfile) || weaponProfile == null)
			{
				reason = "挂载报价包含无效或缺少成本策略的武器编号。";
				return false;
			}
			if (!TryAddLine(built, BudgetCostLineKind.Weapon, entry.WeaponId, entry.Count, weaponProfile.UnitPriceUsd, ref subtotal))
			{
				reason = "挂载报价超出安全金额范围。";
				return false;
			}
		}

		lines = built.AsReadOnly();
		totalUsd = subtotal;
		reason = string.Empty;
		return true;
	}

	public bool TryBuildBatteryLines(
		AirDefenseBatteryTemplate template,
		SimulationContentCatalog catalog,
		out IReadOnlyList<BudgetCostLine> lines,
		out long totalUsd,
		out string reason)
	{
		lines = Array.Empty<BudgetCostLine>();
		totalUsd = 0;
		if (template == null || template.Components == null || template.Components.Count == 0)
		{
			reason = "防空编组模板无效，无法报价。";
			return false;
		}
		List<BudgetCostLine> built = new();
		long subtotal = 0;
		foreach (AirDefenseBatteryComponent component in template.Components)
		{
			if (component.Count <= 0 || !catalog.TryGetUnit(component.UnitDefinitionId, out UnitDefinition definition)
				|| !_unitsById.TryGetValue(component.UnitDefinitionId, out UnitCostProfile? platformProfile) || platformProfile == null)
			{
				reason = "防空编组包含无效或缺少成本策略的组件。";
				return false;
			}
			if (!TryAddLine(built, BudgetCostLineKind.Platform, definition.Id, component.Count, platformProfile.PlatformPriceUsd, ref subtotal))
			{
				reason = "防空编组平台报价超出安全金额范围。";
				return false;
			}
			foreach (LoadoutEntry entry in definition.DefaultLoadout ?? Array.Empty<LoadoutEntry>())
			{
				if (entry.Count <= 0)
					continue;
				if (!_weaponsById.TryGetValue(entry.WeaponId, out WeaponCostProfile? weaponProfile) || weaponProfile == null)
				{
					reason = "防空编组组件的默认挂载没有成本策略。";
					return false;
				}
				int totalCount;
				try
				{
					totalCount = checked(entry.Count * component.Count);
				}
				catch (OverflowException)
				{
					reason = "防空编组挂载数量超出安全范围。";
					return false;
				}
				if (!TryAddLine(built, BudgetCostLineKind.Weapon, entry.WeaponId, totalCount, weaponProfile.UnitPriceUsd, ref subtotal))
				{
					reason = "防空编组挂载报价超出安全金额范围。";
					return false;
				}
			}
		}
		lines = built.AsReadOnly();
		totalUsd = subtotal;
		reason = string.Empty;
		return true;
	}

	private static bool TryAddLine(List<BudgetCostLine> lines, BudgetCostLineKind kind, string id, int quantity, long unitPriceUsd, ref long total)
	{
		if (quantity <= 0 || unitPriceUsd <= 0)
			return false;
		try
		{
			long lineTotal = checked((long)quantity * unitPriceUsd);
			total = checked(total + lineTotal);
			lines.Add(new BudgetCostLine
			{
				Kind = kind,
				ItemId = id,
				Quantity = quantity,
				UnitPriceUsd = unitPriceUsd,
				LineTotalUsd = lineTotal
			});
			return true;
		}
		catch (OverflowException)
		{
			return false;
		}
	}

	private static long EstimatePlatformPrice(UnitDefinition definition)
	{
		double baseline = definition.Kind switch
		{
			UnitKind.Headquarters => 2_000_000,
			UnitKind.Airport => 180_000_000,
			UnitKind.LongRangeSam => 12_000_000,
			UnitKind.MediumRangeSam => 4_500_000,
			UnitKind.ShortRangeSam => 1_500_000,
			UnitKind.Radar => 3_000_000,
			UnitKind.ElectronicWarfare => 3_500_000,
			UnitKind.Spaag => 3_000_000,
			UnitKind.Aircraft => 22_000_000,
			UnitKind.Helicopter => 17_000_000,
			UnitKind.Destroyer => 1_500_000_000,
			UnitKind.Cruiser => 3_500_000_000,
			UnitKind.AircraftCarrier => 9_000_000_000,
			UnitKind.Submarine => 2_500_000_000,
			UnitKind.MrbmLauncher => 30_000_000,
			UnitKind.CommandVehicle => 3_000_000,
			UnitKind.LogisticsVehicle => 1_250_000,
			UnitKind.CommunicationsVehicle => 2_500_000,
			_ => throw new ArgumentOutOfRangeException(nameof(definition), "Unsupported unit kind in price policy.")
		};

		double capability = 1.0 + Math.Clamp(definition.HitPoints / 1000.0, 0.0, 1.5) * 0.08;
		if (definition.Kind is UnitKind.Aircraft or UnitKind.Helicopter)
		{
			AircraftConfig config = definition.AircraftConfig ?? SimulationWorld.GetAircraftConfig(definition);
			double massTonnes = Math.Clamp(config.ReferenceMassKg / 1000.0, 0.0, 80.0);
			double thrustMegaNewtons = Math.Clamp(config.MilitaryThrustNewton / 1_000_000.0, 0.0, 2.0);
			baseline += massTonnes * 620_000.0 + thrustMegaNewtons * 2_500_000.0;
			baseline += Math.Clamp(definition.Hardpoints, 0, 20) * 380_000.0;
			baseline += Math.Clamp(definition.DetectionKm, 0.0, 600.0) * 42_000.0;
			baseline += (definition.HasRwr ? 650_000.0 : 0.0) + (definition.HasEcm ? 1_100_000.0 : 0.0);
		}
		else if (definition.Kind == UnitKind.Radar)
		{
			baseline += Math.Clamp(definition.DetectionKm, 0.0, 1200.0) * 105_000.0;
			baseline += Math.Clamp(definition.RadarTrackChannels, 0, 256) * 140_000.0;
			baseline += BitCount((int)definition.RadarFunctions) * 275_000.0;
		}
		else if (definition.Kind == UnitKind.ElectronicWarfare)
		{
			baseline += (Math.Clamp(definition.ElectronicWarfareRadiusKm, 0.0, 800.0)
				+ Math.Clamp(definition.CommunicationJammingRadiusKm, 0.0, 800.0)
				+ Math.Clamp(definition.NavigationJammingRadiusKm, 0.0, 800.0)) * 42_000.0;
		}
		else if (definition.AirDefenseRole is AirDefenseComponentRole.CommandPost or AirDefenseComponentRole.MultifunctionRadar
			or AirDefenseComponentRole.SearchRadar or AirDefenseComponentRole.TrackingRadar)
		{
			baseline += Math.Clamp(definition.AirDefenseCoordinationRangeKm, 0.0, 500.0) * 20_000.0;
		}
		else if (definition.Kind == UnitKind.LogisticsVehicle)
		{
			baseline += Math.Clamp(definition.MaximumCargoMassKg, 0.0, 100_000.0) * 110.0;
		}
		return RoundPositive(baseline * capability, 1_000);
	}

	private static long EstimateWeaponPrice(WeaponDefinition weapon)
	{
		double baseline = weapon.Role switch
		{
			WeaponRole.AirToAir => 320_000 + Math.Clamp(weapon.RangeKm, 0.0, 5000.0) * 25_000,
			WeaponRole.AirToGround => 45_000 + Math.Clamp(weapon.RangeKm, 0.0, 5000.0) * 12_000,
			WeaponRole.AntiRadiation => 420_000 + Math.Clamp(weapon.RangeKm, 0.0, 5000.0) * 25_000,
			WeaponRole.SurfaceToAir => 380_000 + Math.Clamp(weapon.RangeKm, 0.0, 5000.0) * 42_000,
			WeaponRole.Ballistic => 5_000_000 + Math.Clamp(weapon.RangeKm, 0.0, 30000.0) * 80_000,
			WeaponRole.Gun => 35,
			WeaponRole.AntiShip => 600_000 + Math.Clamp(weapon.RangeKm, 0.0, 5000.0) * 30_000,
			WeaponRole.Torpedo => 900_000 + Math.Clamp(weapon.RangeKm, 0.0, 1000.0) * 24_000,
			WeaponRole.ElectronicWarfarePod => 2_000_000
				+ (Math.Clamp(weapon.RadarJammingRadiusKm, 0.0, 1000.0)
					+ Math.Clamp(weapon.CommunicationJammingRadiusKm, 0.0, 1000.0)
					+ Math.Clamp(weapon.NavigationJammingRadiusKm, 0.0, 1000.0)) * 20_000,
			_ => throw new ArgumentOutOfRangeException(nameof(weapon), "Unsupported weapon role in price policy.")
		};
		baseline += Math.Clamp(weapon.WarheadKg, 0.0, 100_000.0) * 1_200.0;
		baseline += Math.Clamp(weapon.SpeedKmPerSecond, 0.0, 20.0) * 125_000.0;
		return RoundPositive(baseline, weapon.Role == WeaponRole.Gun ? 1 : 1_000);
	}

	private static int BitCount(int value)
	{
		uint bits = unchecked((uint)value);
		int count = 0;
		while (bits != 0)
		{
			bits &= bits - 1;
			count++;
		}
		return count;
	}

	private static long RoundPositive(double value, long quantum)
	{
		if (!double.IsFinite(value) || value <= 0 || quantum <= 0 || value > long.MaxValue - quantum)
			throw new InvalidOperationException("价格策略生成了非有限或超出范围的报价。" );
		double rounded = Math.Round(value / quantum, MidpointRounding.AwayFromZero) * quantum;
		return Math.Max(quantum, checked((long)rounded));
	}

	private static string ComputeFingerprint(
		string contentFingerprint,
		int policyVersion,
		IEnumerable<UnitCostProfile> units,
		IEnumerable<WeaponCostProfile> weapons,
		bool includeGbu38Gbu54WeaponProfiles = false,
		bool includeAgm114l5WeaponProfile = false,
		bool includeAgm114k2WeaponProfile = false,
		bool includeAgm114n5WeaponProfile = false)
	{
		if (!includeGbu38Gbu54WeaponProfiles)
		{
			weapons = weapons.Where(profile => !string.Equals(profile.DefinitionId, "gbu38", StringComparison.OrdinalIgnoreCase)
				&& !string.Equals(profile.DefinitionId, "gbu54", StringComparison.OrdinalIgnoreCase));
		}
		if (!includeAgm114l5WeaponProfile)
		{
			// Every price fingerprint authored before R1078 must remain byte-compatible
			// with its pre-variant weapon set, even though the live catalog now prices L-5.
			weapons = weapons.Where(profile =>
				!string.Equals(profile.DefinitionId, "agm114l5", StringComparison.OrdinalIgnoreCase));
		}
		if (!includeAgm114k2WeaponProfile)
		{
			weapons = weapons.Where(profile =>
				!string.Equals(profile.DefinitionId, "agm114k2", StringComparison.OrdinalIgnoreCase));
		}
		if (!includeAgm114n5WeaponProfile)
		{
			weapons = weapons.Where(profile =>
				!string.Equals(profile.DefinitionId, "agm114n5", StringComparison.OrdinalIgnoreCase));
		}
		StringBuilder canonical = new();
		AppendFingerprintField(canonical, $"economy-price-policy={policyVersion}");
		AppendFingerprintField(canonical, $"content={contentFingerprint}");
		AppendFingerprintField(canonical, $"game-price-year={GamePriceYear}");
		AppendFingerprintField(canonical, $"game-currency={GameCurrency}");
		foreach (UnitCostProfile profile in units.OrderBy(profile => profile.DefinitionId, StringComparer.OrdinalIgnoreCase))
		{
			AppendFingerprintField(canonical, "unit");
			AppendFingerprintField(canonical, profile.DefinitionId);
			AppendFingerprintField(canonical, profile.PlatformPriceUsd.ToString(CultureInfo.InvariantCulture));
			AppendFingerprintField(canonical, ((int)profile.Evidence).ToString(CultureInfo.InvariantCulture));
			AppendFingerprintField(canonical, profile.ReferenceLowUsd?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
			AppendFingerprintField(canonical, profile.ReferenceHighUsd?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
			AppendFingerprintField(canonical, profile.ReferencePriceYear?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
			AppendFingerprintField(canonical, profile.ReferenceCurrency);
			AppendFingerprintField(canonical, profile.SourceUrl);
			AppendFingerprintField(canonical, profile.SourceAccessDate);
			AppendFingerprintField(canonical, profile.ReferenceBasis);
			AppendFingerprintField(canonical, profile.ReferenceQuantity?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
			AppendFingerprintField(canonical, profile.ReferenceCostType);
			AppendFingerprintField(canonical, profile.ReferenceInclusions);
			AppendFingerprintField(canonical, profile.Methodology);
		}
		foreach (WeaponCostProfile profile in weapons.OrderBy(profile => profile.DefinitionId, StringComparer.OrdinalIgnoreCase))
		{
			AppendFingerprintField(canonical, "weapon");
			AppendFingerprintField(canonical, profile.DefinitionId);
			AppendFingerprintField(canonical, profile.UnitPriceUsd.ToString(CultureInfo.InvariantCulture));
			AppendFingerprintField(canonical, ((int)profile.Evidence).ToString(CultureInfo.InvariantCulture));
			AppendFingerprintField(canonical, profile.ReferenceLowUsd?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
			AppendFingerprintField(canonical, profile.ReferenceHighUsd?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
			AppendFingerprintField(canonical, profile.ReferencePriceYear?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
			AppendFingerprintField(canonical, profile.ReferenceCurrency);
			AppendFingerprintField(canonical, profile.SourceUrl);
			AppendFingerprintField(canonical, profile.SourceAccessDate);
			AppendFingerprintField(canonical, profile.ReferenceBasis);
			AppendFingerprintField(canonical, profile.ReferenceQuantity?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
			AppendFingerprintField(canonical, profile.ReferenceCostType);
			AppendFingerprintField(canonical, profile.ReferenceInclusions);
			AppendFingerprintField(canonical, profile.Methodology);
		}
		return ComputeSha256Hex(Encoding.UTF8.GetBytes(canonical.ToString()));
	}

	private static string ComputeLegacyPolicyFingerprint(string contentFingerprint, int policyVersion)
	{
		byte[] bytes = Encoding.UTF8.GetBytes($"economy-price-policy={policyVersion}\ncontent={contentFingerprint}");
		return ComputeSha256Hex(bytes);
	}

	private static void AppendFingerprintField(StringBuilder canonical, string? value)
	{
		string field = value ?? string.Empty;
		canonical.Append(field.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(field).Append('\n');
	}

	internal static string ComputeSha256Hex(byte[] bytes)
	{
		using SHA256 sha256 = SHA256.Create();
		return BitConverter.ToString(sha256.ComputeHash(bytes)).Replace("-", string.Empty);
	}
}

public sealed class BudgetDeploymentZone
{
	public Faction Faction { get; set; }
	public double MinimumXKm { get; set; }
	public double MaximumXKm { get; set; }
	public double MinimumYKm { get; set; }
	public double MaximumYKm { get; set; }
}

/// <summary>Versioned, serializable match rules. The live world takes a deep copy at start.</summary>
public sealed class BudgetMatchRules
{
	public string ScenarioId { get; set; } = string.Empty;
	public string ScenarioName { get; set; } = string.Empty;
	public string ScenarioBriefing { get; set; } = string.Empty;
	public string PlayerObjective { get; set; } = string.Empty;
	public int ScenarioVersion { get; set; } = 1;
	/// <summary>Exact immutable scenario-package version used to instantiate this runtime match.</summary>
	public string ScenarioPackageVersion { get; set; } = string.Empty;
	/// <summary>SHA-256 of the source package bytes; runtime saves use it to restart only that exact content.</summary>
	public string ScenarioPackageContentSha256 { get; set; } = string.Empty;
	public Faction PlayerFaction { get; set; } = Faction.Defender;
	/// <summary>Author-recommended challenge rating for scenario selection; it does not modify simulation behavior.</summary>
	public BudgetScenarioDifficulty RecommendedDifficulty { get; set; } = BudgetScenarioDifficulty.Standard;
	public long DefenderInitialBudgetUsd { get; set; }
	public long AttackerInitialBudgetUsd { get; set; }
	/// <summary>Refund percent for cancelling a wholly unused purchase before battle; zero disables cancellation.</summary>
	public int PreparationPurchaseRefundPercent { get; set; } = 100;
	public int PricePolicyVersion { get; set; } = UnitCostCatalog.CurrentPolicyVersion;
	public string PriceCatalogFingerprint { get; set; } = string.Empty;
	public List<string> AllowedUnitDefinitionIds { get; set; } = new();
	public List<BudgetDeploymentZone> DeploymentZones { get; set; } = new();
	/// <summary>Author-defined victory conditions evaluated by the Core mission owner.</summary>
	public List<BudgetScenarioObjectiveSet> MissionObjectiveSets { get; set; } = new();
	/// <summary>Bounded, author-configured Core scenario events with budget-ledger-backed AI reinforcements.</summary>
	public List<BudgetScenarioReinforcementEvent> ReinforcementEvents { get; set; } = new();
	/// <summary>Optional opt-in technology rules for the new realtime research mode; null preserves legacy budget battles.</summary>
	public BudgetTechnologyTreeRules? TechnologyTree { get; set; }
}

/// <summary>Versioned, scenario-authored technology definition. Live progress remains owned by SimulationWorld.</summary>
public sealed class BudgetTechnologyTreeRules
{
	public const int SupportedSchemaVersion = 2;
	/// <summary>Controls whether the non-player faction uses the same Core-owned economy to plan research.</summary>
	public BudgetTechnologyAiPolicy OpponentAiPolicy { get; set; } = BudgetTechnologyAiPolicy.Disabled;
	/// <summary>Maximum share of initial plus earned funds allocated to research; the remainder stays available for force procurement.</summary>
	public double AiResearchBudgetFraction { get; set; } = 0.45;
	/// <summary>Optional maximum share of initial plus earned funds used by opponent AI procurement; zero preserves research-only legacy behavior.</summary>
	public double AiProcurementBudgetFraction { get; set; }
	public int SchemaVersion { get; set; } = SupportedSchemaVersion;
	/// <summary>Simulation seconds from acceptance to a parked aircraft, advanced only by the Core fixed step.</summary>
	public double AircraftProductionSeconds { get; set; } = 120.0;
	/// <summary>Reserved/present fixed-wing and rotary-wing aircraft slots per airport.</summary>
	public int AirportParkingCapacity { get; set; } = 12;
	/// <summary>Credits paid to the faction that inflicted the last effective lethal hit, as a percent of frozen asset value.</summary>
	public int UnitKillRewardPercent { get; set; } = 30;
	public List<BudgetTechnologyNode> Nodes { get; set; } = new();
	public List<BudgetFactionTechnologySetup> Factions { get; set; } = new();
}

public enum BudgetTechnologyAiPolicy
{
	Disabled,
	Standard
}

public sealed class BudgetTechnologyNode
{
	public string Id { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string Description { get; set; } = string.Empty;
	public string BranchId { get; set; } = string.Empty;
	public string EraLabel { get; set; } = string.Empty;
	public long ResearchCostUsd { get; set; }
	public double ResearchDurationSeconds { get; set; }
	public List<string> PrerequisiteNodeIds { get; set; } = new();
	public List<string> UnlockUnitDefinitionIds { get; set; } = new();
	public List<string> UnlockWeaponDefinitionIds { get; set; } = new();
}

public sealed class BudgetFactionTechnologySetup
{
	public Faction Faction { get; set; }
	public List<string> InitiallyCompletedNodeIds { get; set; } = new();
	public List<string> InitiallyUnlockedUnitDefinitionIds { get; set; } = new();
	public List<string> InitiallyUnlockedWeaponDefinitionIds { get; set; } = new();
}

/// <summary>Read-only projection for the technology panel; no presentation code owns or advances progress.</summary>
public sealed record BudgetTechnologyFactionSnapshot(
	Faction Faction,
	IReadOnlyList<string> CompletedNodeIds,
	string? ActiveNodeId,
	string? ActiveRequestId,
	double ProgressSeconds,
	double ResearchDurationSeconds);

public enum BudgetTechnologyResearchNodeStatus
{
	Locked,
	Available,
	Researching,
	Completed
}

/// <summary>Read-only Core projection for a single technology-tree entry and its current research eligibility.</summary>
public sealed record BudgetTechnologyResearchNodeSnapshot(
	BudgetTechnologyNode Node,
	BudgetTechnologyResearchNodeStatus Status,
	bool CanStart,
	string? BlockingReason);

/// <summary>Human-facing author rating shown in the scenario library; not an AI or physics modifier.</summary>
public enum BudgetScenarioDifficulty
{
	Introductory,
	Standard,
	Advanced,
	Expert
}

public static class BudgetScenarioDifficultyExtensions
{
	public static string ToDisplayName(this BudgetScenarioDifficulty difficulty) => difficulty switch
	{
		BudgetScenarioDifficulty.Introductory => "入门",
		BudgetScenarioDifficulty.Standard => "标准",
		BudgetScenarioDifficulty.Advanced => "进阶",
		BudgetScenarioDifficulty.Expert => "专家",
		_ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "未知的预算关卡推荐难度。")
	};
}

public enum BudgetScenarioObjectiveKind
{
	DestroyAsset,
	ProtectAssetUntilSimulationTime,
	EliminateFaction,
	EventTriggered
}

public enum BudgetScenarioObjectiveCompletionMode
{
	All,
	Any
}

/// <summary>One side's authored victory condition group. Both factions must be represented.</summary>
public sealed class BudgetScenarioObjectiveSet
{
	public Faction VictoryFaction { get; set; }
	public BudgetScenarioObjectiveCompletionMode CompletionMode { get; set; } = BudgetScenarioObjectiveCompletionMode.All;
	public List<BudgetScenarioObjective> Conditions { get; set; } = new();
}

/// <summary>
/// A mission condition bound to a stable scenario-grant request ID, simulation time, or opposing faction.
/// These conditions resolve victory only; they do not grant AI or player access to hidden target coordinates.
/// </summary>
public sealed class BudgetScenarioObjective
{
	public string Id { get; set; } = string.Empty;
	public BudgetScenarioObjectiveKind Kind { get; set; }
	public string AssetRequestId { get; set; } = string.Empty;
	public Faction? TargetFaction { get; set; }
	public double RequiredSimulationSeconds { get; set; }
	/// <summary>Author-declared strategic importance in USD-equivalent credits; informational, never re-priced at runtime.</summary>
	public long StrategicValueUsd { get; set; }
	/// <summary>One-time fixed reward for destroying this authored strategic target; replaces ordinary bounty unless explicitly stacked.</summary>
	public long TargetRewardUsd { get; set; }
	public bool StackWithUnitKillReward { get; set; }
	/// <summary>When required, this condition must be complete before its objective set can resolve victory.</summary>
	public bool RequiredForVictory { get; set; }
	/// <summary>Authored target weight reserved for explicit objective scoring rules; current default victory is required-target destruction.</summary>
	public double VictoryWeight { get; set; } = 1.0;
}

/// <summary>Read-only runtime status evaluated by the same Core objective rules that resolve victory.</summary>
public sealed record BudgetScenarioObjectiveProgress(
	Faction VictoryFaction, string ObjectiveId, BudgetScenarioObjectiveKind Kind, bool IsComplete);

/// <summary>Detached player-only mission objective details for ordinary gameplay presentation.</summary>
public sealed record BudgetPlayerMissionObjectiveSnapshot(
	string ObjectiveId,
	BudgetScenarioObjectiveKind Kind,
	string DisplayText,
	bool RequiredForVictory,
	bool IsComplete,
	bool IsFailed,
	int RemainingAssetCount,
	int TotalAssetCount,
	double RequiredSimulationSeconds,
	double RemainingSimulationSeconds,
	long TargetRewardUsd,
	long EarnedTargetRewardUsd);

/// <summary>One authored completion group, evaluated by the same Core rules as mission victory.</summary>
public sealed record BudgetPlayerMissionObjectiveSetSnapshot(
	BudgetScenarioObjectiveCompletionMode CompletionMode,
	bool IsComplete,
	IReadOnlyList<BudgetPlayerMissionObjectiveSnapshot> Objectives);

/// <summary>
/// Safe player-facing mission HUD state. It deliberately contains no world coordinates, enemy
/// unit inventory, or opposing-faction objective progress.
/// </summary>
public sealed record BudgetPlayerMissionHudSnapshot(
	Faction PlayerFaction,
	string ScenarioName,
	string ScenarioBriefing,
	string PlayerObjective,
	long TotalEarnedRewardsUsd,
	IReadOnlyList<BudgetPlayerMissionObjectiveSetSnapshot> ObjectiveSets);

public enum BudgetScenarioReinforcementTriggerKind
{
	SimulationTime,
	InitialAssetDestroyed,
	MissionTaskCompleted,
	EventCompleted
}

/// <summary>
/// One bounded scenario condition→registered action. Core executes only registered actions:
/// priced aircraft/heli reinforcement, bounded income, AI waypoint assignment on an existing mobile
/// initial grant, or completion of an authored event-triggered mission objective. Conditions may
/// depend on a prior event's successful resolution; repeats are finite and saved with resolutions.
/// </summary>
public sealed class BudgetScenarioReinforcementEvent
{
	private List<BudgetScenarioEventAction> _actions = new();
	private bool _explicitActionList;

	public string Id { get; set; } = string.Empty;
	// These compatibility properties project onto the first action so older callers and
	// schema-1..10 packages can be migrated without retaining a second in-memory payload.
	public BudgetScenarioEventActionKind ActionKind { get => FirstAction.Kind; set => FirstAction.Kind = value; }
	public BudgetScenarioReinforcementTriggerKind TriggerKind { get; set; }
	public double TriggerAtSimulationSeconds { get; set; }
	public string TriggerAssetRequestId { get; set; } = string.Empty;
	public string TriggerMissionTaskId { get; set; } = string.Empty;
	public string TriggerEventId { get; set; } = string.Empty;
	public Faction Faction { get; set; }
	public string EntryAirportAssetRequestId { get => FirstAction.EntryAirportAssetRequestId; set => FirstAction.EntryAirportAssetRequestId = value; }
	public string AircraftDefinitionId { get => FirstAction.AircraftDefinitionId; set => FirstAction.AircraftDefinitionId = value; }
	public string TargetAssetRequestId { get => FirstAction.TargetAssetRequestId; set => FirstAction.TargetAssetRequestId = value; }
	public string TargetObjectiveId { get => FirstAction.TargetObjectiveId; set => FirstAction.TargetObjectiveId = value; }
	public Faction BudgetIncomeFaction { get => FirstAction.BudgetIncomeFaction; set => FirstAction.BudgetIncomeFaction = value; }
	public long BudgetIncomeAmountUsd { get => FirstAction.BudgetIncomeAmountUsd; set => FirstAction.BudgetIncomeAmountUsd = value; }
	public string MissionTaskId { get => FirstAction.MissionTaskId; set => FirstAction.MissionTaskId = value; }
	public UnitMissionTaskKind MissionTaskKind { get => FirstAction.MissionTaskKind; set => FirstAction.MissionTaskKind = value; }
	public double MissionTaskWaypointXKm { get => FirstAction.MissionTaskWaypointXKm; set => FirstAction.MissionTaskWaypointXKm = value; }
	public double MissionTaskWaypointYKm { get => FirstAction.MissionTaskWaypointYKm; set => FirstAction.MissionTaskWaypointYKm = value; }
	public double? MissionTaskSecondaryWaypointXKm { get => FirstAction.MissionTaskSecondaryWaypointXKm; set => FirstAction.MissionTaskSecondaryWaypointXKm = value; }
	public double? MissionTaskSecondaryWaypointYKm { get => FirstAction.MissionTaskSecondaryWaypointYKm; set => FirstAction.MissionTaskSecondaryWaypointYKm = value; }
	public double MissionTaskPatrolRadiusKm { get => FirstAction.MissionTaskPatrolRadiusKm; set => FirstAction.MissionTaskPatrolRadiusKm = value; }
	public List<UnitMissionWaypoint>? MissionTaskRouteWaypoints { get => FirstAction.MissionTaskRouteWaypoints; set => FirstAction.MissionTaskRouteWaypoints = value; }
	public int MaximumOccurrences { get; set; } = 1;
	public double RepeatIntervalSeconds { get; set; }
	public string CancelIfAssetDestroyedRequestId { get; set; } = string.Empty;
	public bool ContinueAfterFailure { get; set; }
	public List<BudgetScenarioEventAction> Actions
	{
		get => _actions;
		set
		{
			_actions = value ?? new List<BudgetScenarioEventAction>();
			_explicitActionList = true;
		}
	}
	internal bool HasExplicitActionList => _explicitActionList;

	private BudgetScenarioEventAction FirstAction
	{
		get
		{
			if (_actions.Count == 0)
				_actions.Add(new BudgetScenarioEventAction());
			return _actions[0];
		}
	}
}

/// <summary>One ordered, validated operation owned by an authored scenario event.</summary>
public sealed class BudgetScenarioEventAction
{
	public BudgetScenarioEventActionKind Kind { get; set; }
	public Faction BudgetIncomeFaction { get; set; } = Faction.Defender;
	public long BudgetIncomeAmountUsd { get; set; }
	public string EntryAirportAssetRequestId { get; set; } = string.Empty;
	public string AircraftDefinitionId { get; set; } = string.Empty;
	public string TargetAssetRequestId { get; set; } = string.Empty;
	public string TargetObjectiveId { get; set; } = string.Empty;
	public string MissionTaskId { get; set; } = string.Empty;
	public UnitMissionTaskKind MissionTaskKind { get; set; }
	public double MissionTaskWaypointXKm { get; set; }
	public double MissionTaskWaypointYKm { get; set; }
	public double? MissionTaskSecondaryWaypointXKm { get; set; }
	public double? MissionTaskSecondaryWaypointYKm { get; set; }
	public double MissionTaskPatrolRadiusKm { get; set; }
	public List<UnitMissionWaypoint>? MissionTaskRouteWaypoints { get; set; }
}

/// <summary>Only actions with a real Core execution path may be authored in a scenario event.</summary>
public enum BudgetScenarioEventActionKind
{
	AircraftReinforcement,
	AssignAiMoveToWaypoint,
	CompleteMissionObjective,
	GrantBudgetIncome
}

public enum BudgetScenarioEventResolutionStatus
{
	Completed,
	Failed,
	Cancelled,
	PrerequisiteFailed
}

/// <summary>Persisted outcome of one numbered occurrence of an authored event.</summary>
public sealed class BudgetScenarioEventResolution
{
	public string EventId { get; set; } = string.Empty;
	public int OccurrenceIndex { get; set; } = 1;
	public BudgetScenarioEventResolutionStatus Status { get; set; }
	public double ResolvedAtSimulationSeconds { get; set; }
	public string Result { get; set; } = string.Empty;
	public List<BudgetScenarioEventActionResult> ActionResults { get; set; } = new();
}

/// <summary>Persisted result for one ordered action in an event occurrence.</summary>
public sealed class BudgetScenarioEventActionResult
{
	public int ActionIndex { get; set; }
	public BudgetScenarioEventActionResultStatus Status { get; set; }
	public string Result { get; set; } = string.Empty;
}

public enum BudgetScenarioEventActionResultStatus
{
	Completed,
	Failed
}

/// <summary>
/// Serializable initial-state template for a budget match. This is deliberately separate from
/// SavedGameState: it contains only validated scenario inputs, never runtime entities or timers.
/// </summary>
public sealed class BudgetScenarioTemplate
{
	public const int PreparationPurchaseRefundSchemaVersion = 19;
	public const int RecommendedDifficultySchemaVersion = 20;
	public const int InitialLogisticsInventorySchemaVersion = 21;
	public const int StrategicTargetRewardSchemaVersion = 22;
	public const int BudgetIncomeEventActionSchemaVersion = 18;
	public const int CurrentSchemaVersion = StrategicTargetRewardSchemaVersion;
	public const int PatrolEventEndpointsSchemaVersion = 6;
	public const int PatrolAreaTaskSchemaVersion = 7;
	public const int WaypointRouteTaskSchemaVersion = 8;
	public const int MissionTaskCompletedEventTriggerSchemaVersion = 9;
	public const int EventCompletedTriggerSchemaVersion = 10;
	public const int OrderedEventActionsSchemaVersion = 11;
	public const int InitialAirStateSchemaVersion = 12;
	public const int InitialHealthFractionSchemaVersion = 13;
	public const int InitialSensorStateSchemaVersion = 14;
	public const int InitialAutoControlSchemaVersion = 15;
	public const int InitialHeadingSchemaVersion = 16;
	public const int InitialAssetRelationshipsSchemaVersion = 17;

	public int SchemaVersion { get; set; } = CurrentSchemaVersion;
	public int WorldSeed { get; set; }
	public string BattlefieldPresetId { get; set; } = string.Empty;
	public double MapWidthKm { get; set; }
	public double MapHeightKm { get; set; }
	public TerrainMapPackageIdentity? TerrainMapIdentity { get; set; }
	public BudgetMatchRules Rules { get; set; } = new();
	public List<BudgetScenarioInitialAsset> InitialAssets { get; set; } = new();
	/// <summary>Initial AI task assignments, applied once after their stable asset request IDs resolve.</summary>
	public List<BudgetScenarioInitialAiTask> InitialAiTasks { get; set; } = new();
}

/// <summary>Authored initial AI order. Runtime execution is owned by the assigned unit's Core task state.</summary>
public sealed class BudgetScenarioInitialAiTask
{
	public string Id { get; set; } = string.Empty;
	public string UnitAssetRequestId { get; set; } = string.Empty;
	public UnitMissionTaskKind Kind { get; set; }
	public double WaypointXKm { get; set; }
	public double WaypointYKm { get; set; }
	public double SecondaryWaypointXKm { get; set; }
	public double SecondaryWaypointYKm { get; set; }
	public double PatrolRadiusKm { get; set; }
	public List<UnitMissionWaypoint> RouteWaypoints { get; set; } = new();
}

public enum BudgetScenarioAssetKind
{
	ScenarioGrant,
	PurchasedUnit,
	PurchasedBattery
}

/// <summary>One stable, source-data-backed initial grant or priced purchase in a scenario template.</summary>
public sealed class BudgetScenarioInitialAsset
{
	public string RequestId { get; set; } = string.Empty;
	public BudgetScenarioAssetKind Kind { get; set; }
	public string DefinitionId { get; set; } = string.Empty;
	public string BatteryTemplateId { get; set; } = string.Empty;
	public Faction Faction { get; set; }
	public double XKm { get; set; }
	public double YKm { get; set; }
	/// <summary>Optional stable request ID of the explicit one-level command root for this single-unit asset.</summary>
	public string? CommandRootAssetRequestId { get; set; }
	/// <summary>Optional stable request ID of the direct power source; on a battery asset it feeds every external-power consumer inside that battery.</summary>
	public string? PowerSourceAssetRequestId { get; set; }
	/// <summary>Optional initial Unit heading for any single unit; air units also use it for their velocity/orientation initialization.</summary>
	public double? InitialHeadingDegrees { get; set; }
	public List<LoadoutEntry> InitialLoadout { get; set; } = new();
	/// <summary>Optional finite storage capacity initialized for this scenario-granted asset, in kilograms.</summary>
	public double? InitialLogisticsStorageCapacityKg { get; set; }
	/// <summary>Finite scenario-granted inventory for this individual authored asset; it is never a purchased weapon loadout.</summary>
	public List<LogisticsInventoryStack> InitialLogisticsInventory { get; set; } = new();
	/// <summary>Optional fraction of the definition's maximum hit points at scenario start; null means undamaged.</summary>
	public double? InitialHealthFraction { get; set; }
	/// <summary>Optional, source-validated flight condition for an initial aircraft/helicopter.</summary>
	public BudgetScenarioInitialAirState? InitialAirState { get; set; }
	/// <summary>Optional initial emitter/receiver switch positions; null members retain Core spawn defaults.</summary>
	public BudgetScenarioInitialSensorState? InitialSensorState { get; set; }
	/// <summary>Optional override of Unit.AutoControl; false means player command authority, not direct-flight mode.</summary>
	public bool? InitialAutoControlEnabled { get; set; }
	/// <summary>Author-frozen effective grant value for bounty accounting; null retains catalog-derived legacy behavior.</summary>
	public long? FrozenGrantValueUsd { get; set; }
}

/// <summary>Core-derived composition row for an authored initial placement preview.</summary>
public sealed record BudgetScenarioCompositionLine(string DefinitionId, string Name, int Count);

/// <summary>Core-derived replenishment or power-fuel requirement for an authored placement.</summary>
public sealed record BudgetScenarioLogisticsNeed(
	string MaterialId,
	string Name,
	long Quantity,
	string CountUnitLabel,
	double GrossMassKg,
	string Purpose);

public enum BudgetScenarioValidationSeverity
{
	Warning,
	Error
}

public enum BudgetScenarioValidationTargetKind
{
	Scenario,
	Rules,
	Map,
	InitialAsset,
	InitialAiTask,
	ReinforcementEvent,
	MissionObjective
}

/// <summary>A Core-owned authoring diagnostic addressed by stable object identity and field path.</summary>
public sealed record BudgetScenarioValidationIssue(
	string Code,
	BudgetScenarioValidationSeverity Severity,
	string Message,
	BudgetScenarioValidationTargetKind TargetKind,
	string? TargetId,
	string FieldPath,
	double? XKm = null,
	double? YKm = null);

/// <summary>Results from the same Core factory used for draft recovery and immutable package publication.</summary>
public sealed class BudgetScenarioValidationReport
{
	public bool CanSaveDraft { get; }
	public bool CanPublish { get; }
	public IReadOnlyList<BudgetScenarioValidationIssue> Issues { get; }

	internal BudgetScenarioValidationReport(bool canSaveDraft, bool canPublish,
		IEnumerable<BudgetScenarioValidationIssue> issues)
	{
		CanSaveDraft = canSaveDraft;
		CanPublish = canPublish;
		Issues = Array.AsReadOnly(issues.ToArray());
	}
}

/// <summary>
/// Core-derived preview for a complete initial deployment. This is advisory while a draft is being
/// edited; ValidationIssues are the same scenario-factory failures that block package publication.
/// </summary>
public sealed class BudgetScenarioPlacementPreview
{
	public int AssetCount { get; }
	public int UnitCount { get; }
	public long EstimatedCompositionValueUsd { get; }
	public long InitialPurchaseCostUsd { get; }
	public int CommandGroupCount { get; }
	public int DirectPowerConnectionCount { get; }
	public IReadOnlyList<BudgetScenarioCompositionLine> Composition { get; }
	public IReadOnlyList<string> Relationships { get; }
	public IReadOnlyList<BudgetCostLine> CostLines { get; }
	public IReadOnlyList<BudgetScenarioLogisticsNeed> LogisticsNeeds { get; }
	public IReadOnlyList<string> ValidationIssues { get; }
	public bool IsValid => ValidationIssues.Count == 0;

	internal BudgetScenarioPlacementPreview(int assetCount, int unitCount,
		long estimatedCompositionValueUsd, long initialPurchaseCostUsd, int commandGroupCount,
		int directPowerConnectionCount, IEnumerable<BudgetScenarioCompositionLine> composition,
		IEnumerable<string> relationships,
		IEnumerable<BudgetCostLine> costLines, IEnumerable<BudgetScenarioLogisticsNeed> logisticsNeeds,
		IEnumerable<string> validationIssues)
	{
		AssetCount = assetCount;
		UnitCount = unitCount;
		EstimatedCompositionValueUsd = estimatedCompositionValueUsd;
		InitialPurchaseCostUsd = initialPurchaseCostUsd;
		CommandGroupCount = commandGroupCount;
		DirectPowerConnectionCount = directPowerConnectionCount;
		Composition = Array.AsReadOnly(composition.ToArray());
		Relationships = Array.AsReadOnly(relationships.ToArray());
		CostLines = Array.AsReadOnly(costLines.Select(CloneCostLine).ToArray());
		LogisticsNeeds = Array.AsReadOnly(logisticsNeeds.ToArray());
		ValidationIssues = Array.AsReadOnly(validationIssues.ToArray());
	}

	private static BudgetCostLine CloneCostLine(BudgetCostLine line) => new()
	{
		Kind = line.Kind,
		ItemId = line.ItemId,
		Quantity = line.Quantity,
		UnitPriceUsd = line.UnitPriceUsd,
		LineTotalUsd = line.LineTotalUsd
	};
}

/// <summary>
/// Optional initial sensor switch positions. Runtime ownership remains on Unit.RadarEmissionEnabled and
/// Unit.EsmEnabled; these values are consumed only while the Core scenario world is being constructed.
/// </summary>
public sealed class BudgetScenarioInitialSensorState
{
	public bool? RadarEmissionEnabled { get; set; }
	public bool? EsmEnabled { get; set; }
}

/// <summary>
/// Optional initial kinematics/fuel overrides for authored air assets. Null members retain the
/// Core definition's normal spawn defaults; these values initialize physics state, not position
/// teleports during simulation.
/// </summary>
public sealed class BudgetScenarioInitialAirState
{
	/// <summary>Legacy heading stored by schemas 12–15; package migration moves it to BudgetScenarioInitialAsset.InitialHeadingDegrees.</summary>
	public double? HeadingDegrees { get; set; }
	public double? AltitudeKm { get; set; }
	public double? TrueAirspeedKph { get; set; }
	public double? FuelMassKg { get; set; }
}

public sealed class BudgetCostLine
{
	public BudgetCostLineKind Kind { get; set; }
	public string ItemId { get; set; } = string.Empty;
	public int Quantity { get; set; }
	public long UnitPriceUsd { get; set; }
	public long LineTotalUsd { get; set; }
}

public sealed class BudgetPurchasedUnitSnapshot
{
	public int UnitId { get; set; }
	public string DefinitionId { get; set; } = string.Empty;
	public List<LoadoutEntry> InitialLoadout { get; set; } = new();
	/// <summary>Immutable per-instance acquisition/grant value used for rewards; captured once, never recomputed from current prices.</summary>
	public long FrozenAssetValueUsd { get; set; }
}

/// <summary>
/// Append-only business event. AmountUsd is the balance delta; AssetValueUsd records
/// scenario-granted equipment without pretending that it was free or player-purchased.
/// </summary>
public sealed class BudgetLedgerEntry
{
	public string RequestId { get; set; } = string.Empty;
	public string RelatedRequestId { get; set; } = string.Empty;
	public BudgetLedgerEntryKind Kind { get; set; }
	public Faction Faction { get; set; }
	public long AmountUsd { get; set; }
	public long AssetValueUsd { get; set; }
	public int PricePolicyVersion { get; set; }
	public string PriceCatalogFingerprint { get; set; } = string.Empty;
	public string RequestFingerprint { get; set; } = string.Empty;
	public double SimulationSeconds { get; set; }
	public List<BudgetCostLine> Lines { get; set; } = new();
	public List<BudgetPurchasedUnitSnapshot> Units { get; set; } = new();
	/// <summary>Airport reservation for an aircraft production order; only set on AircraftOrder events.</summary>
	public int? AircraftOrderAirportUnitId { get; set; }
	public string AircraftOrderDefinitionId { get; set; } = string.Empty;
	public List<LoadoutEntry> AircraftOrderLoadout { get; set; } = new();
	public double AircraftOrderReadyAtSimulationSeconds { get; set; }
	/// <summary>Stable match-scoped victim identity for one-time kill/strategic reward transactions.</summary>
	public string RewardVictimInstanceId { get; set; } = string.Empty;
	public int RewardVictimUnitId { get; set; }
	public string RewardSourceInstanceId { get; set; } = string.Empty;
	public int RewardSourceUnitId { get; set; }
	public int RewardSourceProjectileId { get; set; }
	public string RewardWeaponDefinitionId { get; set; } = string.Empty;
	public string RewardRuleId { get; set; } = string.Empty;
	public long RewardBasisUsd { get; set; }
	public int RewardRatePercent { get; set; }
	public long RewardStrategicValueUsd { get; set; }
}

public sealed class SavedBudgetMatchState
{
	public string MatchInstanceId { get; set; } = string.Empty;
	public BudgetMatchRules Rules { get; set; } = new();
	public List<BudgetLedgerEntry> Ledger { get; set; } = new();
	public List<BudgetScenarioEventResolution> ReinforcementEventResolutions { get; set; } = new();
	public List<int> DestroyedUnitIds { get; set; } = new();
	public List<SavedBudgetTechnologyFactionState> TechnologyFactions { get; set; } = new();
}

public sealed class SavedBudgetTechnologyFactionState
{
	public Faction Faction { get; set; }
	public List<string> CompletedNodeIds { get; set; } = new();
	public string? ActiveNodeId { get; set; }
	public string? ActiveRequestId { get; set; }
	public double ProgressSeconds { get; set; }
}

public sealed class BudgetPurchaseQuote
{
	internal Guid WorldSessionId { get; }
	internal string RequestFingerprint { get; }
	public string DefinitionId { get; }
	public string? BatteryTemplateId { get; }
	public bool IsAirDefenseBattery => !string.IsNullOrWhiteSpace(BatteryTemplateId);
	public int BatteryUnitCount { get; }
	public int? AirportUnitId { get; }
	public bool IsAirportAircraftOrder => AirportUnitId.HasValue;
	public Faction Faction { get; }
	public double XKm { get; }
	public double YKm { get; }
	public IReadOnlyList<LoadoutEntry> InitialLoadout { get; }
	public IReadOnlyList<BudgetCostLine> Lines { get; }
	public long TotalUsd { get; }
	public int PricePolicyVersion { get; }
	public string PriceCatalogFingerprint { get; }

	internal BudgetPurchaseQuote(
		Guid worldSessionId,
		string requestFingerprint,
		string definitionId,
		Faction faction,
		double xKm,
		double yKm,
		IReadOnlyList<LoadoutEntry> initialLoadout,
		IReadOnlyList<BudgetCostLine> lines,
		long totalUsd,
		int pricePolicyVersion,
		string priceCatalogFingerprint,
		string? batteryTemplateId = null,
		int batteryUnitCount = 0,
		int? airportUnitId = null)
	{
		WorldSessionId = worldSessionId;
		RequestFingerprint = requestFingerprint;
		DefinitionId = definitionId;
		BatteryTemplateId = batteryTemplateId;
		BatteryUnitCount = batteryUnitCount;
		AirportUnitId = airportUnitId;
		Faction = faction;
		XKm = xKm;
		YKm = yKm;
		InitialLoadout = Array.AsReadOnly(initialLoadout.ToArray());
		Lines = Array.AsReadOnly(lines.Select(CloneLine).ToArray());
		TotalUsd = totalUsd;
		PricePolicyVersion = pricePolicyVersion;
		PriceCatalogFingerprint = priceCatalogFingerprint;
	}

	private static BudgetCostLine CloneLine(BudgetCostLine line) => new()
	{
		Kind = line.Kind,
		ItemId = line.ItemId,
		Quantity = line.Quantity,
		UnitPriceUsd = line.UnitPriceUsd,
		LineTotalUsd = line.LineTotalUsd
	};
}

public enum BudgetAircraftOrderStatus
{
	Pending,
	Fulfilled,
	Refunded
}

/// <summary>Read-only projection of the Core aircraft-order event stream for presentation.</summary>
public sealed record BudgetAircraftOrderSnapshot(
	string RequestId,
	int AirportUnitId,
	string DefinitionId,
	Faction Faction,
	IReadOnlyList<LoadoutEntry> InitialLoadout,
	long CostUsd,
	double OrderedAtSimulationSeconds,
	double ReadyAtSimulationSeconds,
	BudgetAircraftOrderStatus Status,
	int? FulfilledUnitId);

/// <summary>Read-only Core projection of an airport's aircraft-production eligibility and reserved parking.</summary>
public sealed record BudgetAircraftProductionAirportSnapshot(
	int AirportUnitId,
	string Label,
	bool IsAvailable,
	string UnavailableReason,
	int OccupiedParkingSlots,
	int ParkingCapacity,
	double ProductionSeconds);
