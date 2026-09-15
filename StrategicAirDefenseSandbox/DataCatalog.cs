namespace StrategicAirDefenseSandbox;

/// <summary>
/// 初始公开资料目录。它以型号公开的长度、射程、速度、载荷和服役期资料为参照；
/// 为了让战略地图在合理时间内运行，命中率、生命值和传感器效果是明确标出的游戏尺度参数。
/// </summary>
public static class DataCatalog
{
    public const string CatalogNotice = "本目录使用公开资料建立初始参数。不同批次、出口型和软件升级会改变真实能力；保密数据未被推断。射程/速度、交战通道、雷达跟踪数、高度、电子战与干扰弹效果用于游戏内可见模拟，命中率与伤害是基于公开因素的透明游戏模型，不是作战预测。";

    private const string PatriotSource = "https://www.rtx.com/raytheon/what-we-do/integrated-air-and-missile-defense/patriot";
    private const string ThaadSource = "https://www.lockheedmartin.com/en-us/products/thaad.html";
    private const string NasamsSource = "https://www.kongsberg.com/globalassets/kongsberg/1.-what-we-do/1.-defence-and-security/intergrated-air-and-missile-defence/nasams-air-defence-system/nasams_brochure_2026.pdf";
    private const string EurofighterSource = "https://www.eurofighter.com/the-aircraft/on-mission";
    private const string MissileThreatSource = "https://missilethreat.csis.org/";
    private const string MbdaSource = "https://www.mbda-systems.com/";
    private const string RosoboronexportSource = "https://roe.ru/eng/catalog/air-defense-systems/";
    private const string UscgSource = "https://www.af.mil/About-Us/Fact-Sheets/";
    private const string Fps117Source = "https://www.lockheedmartin.com/en-us/products/ground-based-air-surveillance-radars/fps-117.html";
    private const string Tpy4Source = "https://news.lockheedmartin.com/2022-05-04-Lockheed-Martins-First-TPY-4-Radar-Completes-Production-Bringing-Unmatched-Tracking-Precision-and-Speed-to-the-US-and-its-Allies";
    private const string AegisSource = "https://www.mda.mil/system/aegis_bmd.html";
    private const string ArrowSource = "https://www.iai.co.il/product/arrow-3/";
    private const string KoralSource = "https://www.aselsan.com/en/defence/product/312/koral-land-based-transportable-electronic-support-electronic-attack-system";
    private const string ElectronicWarfareSource = "https://roe.ru/eng/catalog/special-equipment/electronic-warfare/";
    private const string GmdSource = "https://www.mda.mil/system/gmd.html";
    private const string B52Source = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104465/b-52h-stratofortress/";
    private const string E3Source = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104504/e-3-sentry-awacs/";
    private const string RafaelSource = "https://mod.gov.il/en/press-releases/press-room/united-states-government-approves-the-procurement-of-the-israeli-davids-sling-weapon-system-to-finland";
    private const string IrisTSource = "https://new.diehl.com/defence/en/render-tab-content/31766";
    private const string CammSource = "https://www.mbda-systems.com/products/force-protection/camm-family/camm-er";
    private const string StingerSource = "https://www.rtx.com/raytheon/what-we-do/integrated-air-and-missile-defense/stinger-missile";
    private const string AvengerSource = "https://api.army.mil/e2/c/downloads/2024/03/08/b33ff3e4/2023-u-s-army-acquisition-portfolio.pdf";
    private const string CramSource = "https://www.army.mil/article/78724";
    private const string GiraffeSource = "https://www.saab.com/products/giraffe-4a";
    private const string F22Source = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104506/f22/f-22-raptor/";
    private const string F35Source = "https://www.afnwc.af.mil/About-Us/Fact-Sheets/Article/2074660/f-35a-lightning-ii/";
    private const string F18Source = "https://www.boeing.com/defense/fighters-and-bombers/fa-18-super-hornet-and-ea-18-growler";
    private const string GrowlerSource = "https://www.navair.navy.mil/product/EA-18G-Growler";
    private const string GripenSource = "https://www.saab.com/products/gripen-c-series";
    private const string Su7Source = "https://muzeumlotnictwa.pl/en/eksponaty/suchoj-su-7bkl-2/";
    private const string JapanSamSource = "https://www.mod.go.jp/atla/en/soubi_system.html";
    private const string IronDomeSource = "https://www.rafael.co.il/exhibitions/wp-content/uploads/2024/05/IRON-Dome_Brochure_new-2023b.pdf";
    private const string UsNavyDestroyerSource = "https://www.navy.mil/Resources/Fact-Files/Display-FactFiles/Article/2169871/destroyers-ddg-51/";
    private const string UsNavyCruiserSource = "https://www.surflant.usff.navy.mil/Organization/Operational-Forces/Cruisers/Ticonderoga-Class-Cruiser-CG-Info-Page/";
    private const string UsNavyCarrierSource = "https://www.navy.mil/Resources/Fact-Files/Display-FactFiles/Article/2169795/aircraft-carriers-cvn/";
    private const string Mk41Source = "https://www.navy.mil/Resources/Fact-Files/Display-FactFiles/Article/2167856/mk-41-vls/";
    private const string ChinaNavalSource = "https://chinapower.csis.org/china-naval-modernization/";
    private const string RoyalNavySource = "https://www.royalnavy.mod.uk/equipment/ships/destroyers/type-45-destroyers";
    private const string NavalWeaponsSource = "https://www.navy.mil/Resources/Fact-Files/";

    public static IReadOnlyList<WeaponDefinition> Weapons { get; } =
    [
        W("pac3_mse", "PAC-3 MSE", WeaponRole.SurfaceToAir, 35, 1.45, 24, .72, 7, true, "主动雷达", PatriotSource),
        W("mim104c", "MIM-104C PAC-2 GEM-T", WeaponRole.SurfaceToAir, 70, 1.20, 91, .62, 8, false, "半主动雷达", PatriotSource),
        W("48n6e2", "48N6E2", WeaponRole.SurfaceToAir, 200, 1.45, 143, .63, 10, false, "雷达制导", RosoboronexportSource),
        W("40n6", "40N6", WeaponRole.SurfaceToAir, 380, 1.70, 180, .60, 12, false, "主动/半主动雷达", RosoboronexportSource),
        W("thaad", "THAAD 拦截弹", WeaponRole.SurfaceToAir, 200, 2.50, 15, .76, 10, true, "红外动能拦截", ThaadSource),
        W("aster30", "Aster 30", WeaponRole.SurfaceToAir, 120, 1.35, 20, .68, 8, true, "主动雷达", MbdaSource),
        W("aster30_b1nt", "Aster 30 B1NT", WeaponRole.SurfaceToAir, 150, 1.50, 20, .76, 8, true, "主动雷达 / Ka 波段", MbdaSource),
        W("camm_er", "CAMM-ER", WeaponRole.SurfaceToAir, 45, 1.00, 10, .69, 6, false, "主动雷达 / 双向数据链", CammSource),
        W("sm3_iia", "SM-3 Block IIA", WeaponRole.SurfaceToAir, 2500, 3.20, 5, .79, 13, true, "动能拦截 / 红外", AegisSource),
        W("arrow3", "Arrow 3", WeaponRole.SurfaceToAir, 1500, 3.10, 5, .80, 12, true, "动能拦截 / 光电", ArrowSource),
        W("amraam_er", "AMRAAM-ER", WeaponRole.SurfaceToAir, 70, 1.10, 23, .66, 7, false, "主动雷达", NasamsSource),
        W("amraam", "AIM-120C AMRAAM", WeaponRole.AirToAir, 105, 1.20, 23, .68, 5, false, "主动雷达", UscgSource),
        W("aim9l", "AIM-9L Sidewinder", WeaponRole.AirToAir, 18, .80, 9.4, .62, 4, false, "红外", UscgSource),
        W("aim9x", "AIM-9X Sidewinder", WeaponRole.AirToAir, 35, .90, 9.4, .72, 4, false, "红外", UscgSource),
        W("aim7f", "AIM-7F Sparrow", WeaponRole.AirToAir, 70, 1.15, 39, .55, 5, false, "半主动雷达", UscgSource),
        W("aim54c", "AIM-54C Phoenix", WeaponRole.AirToAir, 190, 1.25, 60, .58, 7, false, "主动雷达", UscgSource),
        W("iris_t", "IRIS-T", WeaponRole.AirToAir, 25, .90, 11.4, .72, 4, false, "红外", MbdaSource),
        W("iris_t_slm", "IRIS-T SLM", WeaponRole.SurfaceToAir, 60, .90, 11.4, .70, 6, false, "成像红外 / 数据链", IrisTSource),
        W("iris_t_sls", "IRIS-T SLS", WeaponRole.SurfaceToAir, 12, .85, 11.4, .68, 5, false, "成像红外 / 数据链", IrisTSource),
        W("r27er", "R-27ER", WeaponRole.AirToAir, 120, 1.30, 39, .60, 5, false, "半主动雷达", RosoboronexportSource),
        W("r73", "R-73", WeaponRole.AirToAir, 30, .90, 7.4, .68, 4, false, "红外", RosoboronexportSource),
        W("r77", "R-77", WeaponRole.AirToAir, 80, 1.20, 22.5, .67, 5, false, "主动雷达", RosoboronexportSource),
        W("r3s", "R-3S", WeaponRole.AirToAir, 7, .55, 11, .40, 4, false, "红外", RosoboronexportSource),
        W("pl5", "PL-5", WeaponRole.AirToAir, 16, .75, 11, .56, 4, false, "红外", MissileThreatSource),
        W("meteor", "Meteor", WeaponRole.AirToAir, 180, 1.40, 20, .75, 6, false, "主动雷达", MbdaSource),
        W("mica", "MICA EM/IR", WeaponRole.AirToAir, 80, 1.15, 12, .69, 5, false, "雷达/红外", MbdaSource),
        W("kh29", "Kh-29", WeaponRole.AirToGround, 30, .25, 317, .72, 6, false, "电视/激光", RosoboronexportSource),
        W("kh23", "Kh-23 Grom", WeaponRole.AirToGround, 10, .35, 108, .54, 5, false, "无线电指令", Su7Source),
        W("kh31p", "Kh-31P", WeaponRole.AirToGround, 110, .80, 87, .66, 7, false, "反辐射", RosoboronexportSource),
        W("agm65", "AGM-65 Maverick", WeaponRole.AirToGround, 27, .30, 57, .72, 6, false, "电视/红外", UscgSource),
        W("agm88", "AGM-88 HARM", WeaponRole.AirToGround, 150, .75, 66, .64, 7, false, "反辐射", UscgSource),
        W("storm_shadow", "Storm Shadow", WeaponRole.AirToGround, 560, .25, 450, .74, 9, false, "惯导/GPS/地形匹配", MbdaSource),
        W("scalp", "SCALP-EG", WeaponRole.AirToGround, 560, .25, 450, .74, 9, false, "惯导/GPS/地形匹配", MbdaSource),
        W("aasm", "AASM Hammer", WeaponRole.AirToGround, 55, .25, 125, .70, 6, false, "惯导/GPS/激光", MbdaSource),
        W("hellfire", "AGM-114 Hellfire", WeaponRole.AirToGround, 8, .45, 9, .73, 4, false, "半主动激光", UscgSource),
        W("vikhr", "9K121 Vikhr", WeaponRole.AirToGround, 10, .55, 12, .70, 4, false, "激光驾束", RosoboronexportSource),
        W("shturm", "9M114 Shturm", WeaponRole.AirToGround, 5, .35, 5.3, .58, 4, false, "无线电指令", RosoboronexportSource),
        W("ac130_105", "AC-130 105mm", WeaponRole.Gun, 5, .35, 15, .64, 1.5, false, "火控瞄准", UscgSource),
        W("tunguska", "9M311 Tunguska", WeaponRole.SurfaceToAir, 8, .70, 9, .57, 4, false, "无线电指令", RosoboronexportSource),
        W("pantsir", "57E6 Pantsir", WeaponRole.SurfaceToAir, 20, .90, 20, .60, 4, false, "无线电指令", RosoboronexportSource),
        W("tor", "9M331 Tor", WeaponRole.SurfaceToAir, 15, .85, 15, .65, 5, false, "雷达指令", RosoboronexportSource),
        W("buk", "9M38M1 Buk", WeaponRole.SurfaceToAir, 35, 1.00, 70, .62, 6, false, "半主动雷达", RosoboronexportSource),
        W("hq9", "HQ-9", WeaponRole.SurfaceToAir, 125, 1.25, 180, .62, 8, false, "雷达制导", MissileThreatSource),
        W("hq16", "HQ-16", WeaponRole.SurfaceToAir, 40, .95, 70, .61, 6, false, "雷达制导", MissileThreatSource),
        W("tamir", "Tamir", WeaponRole.SurfaceToAir, 70, .90, 11, .68, 5, false, "主动雷达", IronDomeSource),
        W("f92_stinger", "FIM-92 Stinger", WeaponRole.SurfaceToAir, 8, .70, 3, .60, 5, false, "红外", StingerSource),
        W("type03_sam", "Type 03 Chu-SAM", WeaponRole.SurfaceToAir, 50, 1.00, 30, .64, 6, false, "雷达 / 网络化火控", JapanSamSource),
        W("km_sam", "Cheongung KM-SAM", WeaponRole.SurfaceToAir, 40, .95, 40, .66, 6, false, "主动雷达", MissileThreatSource),
        W("akash", "Akash", WeaponRole.SurfaceToAir, 30, .95, 60, .58, 6, false, "雷达制导", MissileThreatSource),
        W("gepard", "Gepard 35mm", WeaponRole.Gun, 4, 1.20, 1, .54, 1.2, false, "雷达火控", "https://www.kmweg.com/systems-products/tracked-vehicles/anti-aircraft-tanks/gepard/"),
        W("type87", "Type 87 35mm", WeaponRole.Gun, 4, 1.20, 1, .54, 1.2, false, "雷达火控", MissileThreatSource),
        W("df21", "DF-21A", WeaponRole.Ballistic, 2150, 2.50, 600, .62, 18, false, "惯性/末段修正", "https://missilethreat.csis.org/missile/df-21/"),
        W("pershing2", "Pershing II", WeaponRole.Ballistic, 1770, 2.30, 50, .66, 18, false, "惯性/雷达区域相关", MissileThreatSource),
        W("agni2", "Agni-II", WeaponRole.Ballistic, 2000, 2.40, 1000, .60, 20, false, "惯性/导航修正", MissileThreatSource),
        W("shahab3", "Shahab-3", WeaponRole.Ballistic, 1300, 2.00, 760, .55, 20, false, "惯性", MissileThreatSource),
        W("df26", "DF-26", WeaponRole.Ballistic, 4000, 2.70, 1200, .64, 22, false, "惯性/末段修正", MissileThreatSource),
        W("minuteman3", "LGM-30G Minuteman III", WeaponRole.Ballistic, 13000, 6.80, 300, .66, 24, false, "惯性/星光/末段修正", UscgSource),
        W("trident2", "UGM-133A Trident II D5", WeaponRole.Ballistic, 12000, 6.70, 300, .68, 24, false, "惯性/星光/GPS", UscgSource),
        W("df41", "DF-41", WeaponRole.Ballistic, 12000, 6.80, 300, .66, 24, false, "惯性/卫星/末段修正", MissileThreatSource),
        W("rs24_yars", "RS-24 Yars", WeaponRole.Ballistic, 11000, 6.60, 300, .65, 24, false, "惯性/星光/末段修正", MissileThreatSource),
        W("iskander_m", "9M723 Iskander-M", WeaponRole.Ballistic, 500, 2.00, 480, .62, 16, false, "惯性/光电末段修正", RosoboronexportSource),
        W("gbi", "Ground-Based Interceptor (GBI)", WeaponRole.SurfaceToAir, 5500, 4.50, 5, .79, 20, true, "外大气层动能拦截", GmdSource),
        W("arrow2", "Arrow 2 拦截弹", WeaponRole.SurfaceToAir, 90, 2.20, 20, .75, 10, true, "雷达/动能拦截", ArrowSource),
        W("stunner", "Stunner / David's Sling", WeaponRole.SurfaceToAir, 300, 1.45, 15, .73, 9, true, "双波段末制导", RafaelSource),
        W("gsh30_2", "GSh-30-2 30mm 机炮", WeaponRole.Gun, 3, 1.00, 1.2, .45, .35, false, "光电/弹道", RosoboronexportSource),
        W("gsh301", "GSh-30-1 30mm 机炮", WeaponRole.Gun, 3, 1.05, 1.1, .46, .35, false, "光电/弹道", RosoboronexportSource),
        W("gsh23l", "GSh-23L 23mm 机炮", WeaponRole.Gun, 2.5, .95, .8, .42, .35, false, "光电/弹道", RosoboronexportSource),
        W("nr30", "NR-30 30mm 机炮", WeaponRole.Gun, 2.5, .95, 1.2, .43, .35, false, "光电/弹道", Su7Source),
        W("m61a1", "M61A1 Vulcan 20mm 机炮", WeaponRole.Gun, 3, 1.05, .7, .45, .32, false, "火控/弹道", UscgSource),
        W("gau8a", "GAU-8/A Avenger 30mm 机炮", WeaponRole.Gun, 4, 1.10, 1.4, .55, .30, false, "火控/弹道", UscgSource),
        W("bk27", "BK-27 27mm 机炮", WeaponRole.Gun, 3, 1.05, 1.0, .46, .33, false, "火控/弹道", EurofighterSource),
        W("giate30", "GIAT 30M791 30mm 机炮", WeaponRole.Gun, 3, 1.05, 1.1, .47, .33, false, "火控/弹道", MbdaSource),
        W("m230", "M230 30mm 链炮", WeaponRole.Gun, 2, .85, 1.0, .47, .40, false, "头盔/光电瞄准", UscgSource),
        W("2a42", "2A42 30mm 机炮", WeaponRole.Gun, 2.5, .90, 1.1, .46, .40, false, "光电/弹道", RosoboronexportSource),
        W("pantsir_30mm", "Pantsir 2A38M 30mm 机炮", WeaponRole.Gun, 4, 1.10, 1.0, .52, .30, false, "雷达火控", RosoboronexportSource),
        W("tunguska_30mm", "Tunguska 2A38 30mm 机炮", WeaponRole.Gun, 3, 1.05, 1.0, .50, .32, false, "雷达火控", RosoboronexportSource),
        W("skyranger_30", "Skyranger 30 AHEAD", WeaponRole.Gun, 3, 1.10, 1.0, .54, .30, false, "雷达/光电火控", MbdaSource),
        W("cram_20mm", "Centurion C-RAM 20mm", WeaponRole.Gun, 2, 1.20, .7, .56, .20, false, "雷达/光电火控", CramSource),
        W("m3p_50cal", "M3P .50 机枪", WeaponRole.Gun, 1.8, .90, .2, .34, .25, false, "光电/弹道", AvengerSource),
        W("m61a2", "M61A2 Vulcan 20mm 机炮", WeaponRole.Gun, 3, 1.05, .7, .46, .32, false, "火控/弹道", F22Source),
        W("gau22a", "GAU-22/A 25mm 机炮", WeaponRole.Gun, 3, 1.05, .8, .47, .32, false, "火控/弹道", F35Source),
        W("gbu31", "GBU-31 JDAM", WeaponRole.AirToGround, 28, .24, 900, .76, 10, false, "GPS/惯导", F35Source),
        W("agm86c", "AGM-86C CALCM", WeaponRole.AirToGround, 1100, .24, 450, .74, 10, false, "惯导/GPS/地形匹配", UscgSource),
        W("jassm_er", "AGM-158B JASSM-ER", WeaponRole.AirToGround, 925, .24, 450, .75, 10, false, "惯导/GPS/红外末制导", UscgSource),
        W("kh55", "Kh-55SM", WeaponRole.AirToGround, 2500, .24, 200, .71, 11, false, "惯导/地形匹配", RosoboronexportSource),
        W("kh101", "Kh-101", WeaponRole.AirToGround, 2500, .24, 400, .74, 11, false, "惯导/地形匹配/光电", RosoboronexportSource),
        W("9m96e2", "9M96E2", WeaponRole.SurfaceToAir, 120, 1.30, 24, .69, 7, true, "主动雷达", RosoboronexportSource),
        W("77n6", "77N6-N / 77N6-N1", WeaponRole.SurfaceToAir, 600, 3.00, 5, .78, 13, true, "动能拦截 / 红外", RosoboronexportSource),
        W("9m317m", "9M317M", WeaponRole.SurfaceToAir, 70, 1.20, 70, .67, 6, false, "主动/半主动雷达", RosoboronexportSource),
        W("9m338", "9M338K", WeaponRole.SurfaceToAir, 16, .90, 9, .68, 5, false, "雷达指令", RosoboronexportSource),
        W("hq22_sam", "HQ-22 拦截弹", WeaponRole.SurfaceToAir, 170, 1.25, 180, .64, 8, false, "雷达制导", MissileThreatSource),
        W("hq17_sam", "HQ-17 拦截弹", WeaponRole.SurfaceToAir, 15, .85, 14, .66, 5, false, "雷达指令", MissileThreatSource),
        W("mistral3", "Mistral 3", WeaponRole.SurfaceToAir, 8, .78, 3, .70, 5, false, "成像红外", "https://www.mbda-systems.com/products/force-protection/mistral-family/mistral-3"),
        W("r37m", "R-37M", WeaponRole.AirToAir, 300, 1.55, 60, .67, 7, false, "主动雷达", RosoboronexportSource),
        W("aim120d", "AIM-120D AMRAAM", WeaponRole.AirToAir, 160, 1.32, 23, .73, 5, false, "主动雷达", UscgSource),
        W("pl12", "PL-12", WeaponRole.AirToAir, 75, 1.15, 20, .64, 5, false, "主动雷达", MissileThreatSource),
        W("pl15", "PL-15", WeaponRole.AirToAir, 180, 1.40, 20, .72, 6, false, "主动雷达", MissileThreatSource),
        W("pl10", "PL-10", WeaponRole.AirToAir, 25, .92, 11, .71, 4, false, "成像红外", MissileThreatSource),

        // 海上武器：射程/速度/战斗部仅取公开资料可见的量级，命中率和冷却为透明游戏参数。
        W("sm2mr", "RIM-66M SM-2MR", WeaponRole.SurfaceToAir, 170, 1.05, 62, .68, 7, false, "半主动雷达", Mk41Source),
        W("sm6", "RIM-174 SM-6", WeaponRole.SurfaceToAir, 240, 1.20, 64, .73, 7, true, "主动雷达", AegisSource),
        W("essm_blk2", "RIM-162 ESSM Block 2", WeaponRole.SurfaceToAir, 50, 1.00, 39, .70, 5, false, "主动雷达 / 数据链", Mk41Source),
        W("rim116", "RIM-116 RAM", WeaponRole.SurfaceToAir, 10, .85, 11, .72, 3, false, "红外/被动雷达", NavalWeaponsSource),
        W("phalanx_20", "Mk 15 Phalanx 20mm CIWS", WeaponRole.Gun, 2.2, 1.25, .20, .62, .18, false, "雷达火控", NavalWeaponsSource),
        W("mk45_127", "Mk 45 127mm 舰炮", WeaponRole.Gun, 18, .85, 3.2, .50, .65, false, "舰炮火控", UsNavyDestroyerSource),
        W("harpoon_blk2", "RGM-84L Harpoon Block II", WeaponRole.AntiShip, 124, .25, 221, .67, 9, false, "主动雷达 / 惯导", UsNavyDestroyerSource),
        W("nsm", "Naval Strike Missile (NSM)", WeaponRole.AntiShip, 185, .28, 125, .72, 9, false, "惯导/GPS/成像红外", "https://www.kongsberg.com/kda/what-we-do/defence-and-security/strike-missiles/nsm-naval-strike-missile-nsm/"),
        W("exocet_mm40", "Exocet MM40 Block 3", WeaponRole.AntiShip, 200, .28, 160, .67, 9, false, "惯导/GPS/主动雷达", MbdaSource),
        W("p800_oniks", "P-800 Oniks", WeaponRole.AntiShip, 300, .75, 250, .68, 10, false, "惯导/主动雷达", MissileThreatSource),
        W("yj18", "YJ-18", WeaponRole.AntiShip, 540, .27, 300, .68, 11, false, "惯导/主动雷达", ChinaNavalSource),
        W("3m54", "3M54 Kalibr", WeaponRole.AntiShip, 300, .27, 400, .66, 11, false, "惯导/主动雷达", RosoboronexportSource),
        W("mk48_mod7", "Mk 48 Mod 7 ADCAP", WeaponRole.Torpedo, 50, .028, 295, .75, 12, false, "声自导/线导", NavalWeaponsSource),
        W("mk54", "Mk 54 轻型鱼雷", WeaponRole.Torpedo, 14, .021, 44, .63, 10, false, "声自导", NavalWeaponsSource),
        W("rum139", "RUM-139 VL-ASROC", WeaponRole.Torpedo, 28, .30, 44, .66, 11, false, "惯导/声自导", Mk41Source),
        W("ugst", "UGST / Fizik-1 鱼雷", WeaponRole.Torpedo, 50, .026, 300, .72, 12, false, "声自导/线导", RosoboronexportSource),
        W("yu6", "Yu-6 鱼雷", WeaponRole.Torpedo, 45, .026, 300, .70, 12, false, "声自导/线导", ChinaNavalSource),
        W("agm158c", "AGM-158C LRASM", WeaponRole.AntiShip, 900, .24, 450, .73, 10, false, "惯导/GPS/红外末制导", UscgSource)
    ];

    public static IReadOnlyList<UnitDefinition> Units { get; } =
    [
        U("hq", "大本营 / 指挥节点", "通用", "1980–至今", UnitKind.Headquarters, 1000, 0, 80, 6.0, false, false, 0, [], [], "自由对抗中防守方的核心目标。", "https://www.nato.int/cps/en/natohq/topics_8206.htm"),
        U("airport", "军用机场 / 起降补给基地", "通用", "1980–至今", UnitKind.Airport, 520, 0, 100, 7.0, false, false, 0, [], [], "飞机和直升机的己方返场点；弹药耗尽后补给、受损后维修均在此完成（各 15 分钟模拟时间）。", UscgSource),

        U("patriot_pac3", "MIM-104 Patriot PAC-3", "美国", "2001–至今", UnitKind.LongRangeSam, 260, 0, 160, 3.0, false, false, 16, L(("pac3_mse", 12), ("mim104c", 4)), ["pac3_mse", "mim104c"], "远程防空/反导；可拦截弹道导弹。", PatriotSource, 8, 2),
        U("s300pmu2", "S-300PMU2 Favorit", "俄罗斯", "1997–至今", UnitKind.LongRangeSam, 280, 0, 250, 3.0, false, false, 12, L(("48n6e2", 12)), ["48n6e2"], "远程防空系统。", RosoboronexportSource, 6, 2),
        U("s400", "S-400 Triumf", "俄罗斯", "2007–至今", UnitKind.LongRangeSam, 300, 0, 300, 3.0, false, false, 12, L(("40n6", 8), ("48n6e2", 4)), ["40n6", "48n6e2"], "多层远程防空系统。", RosoboronexportSource, 8, 2),
        U("thaad_battery", "THAAD 发射单元", "美国", "2008–至今", UnitKind.LongRangeSam, 230, 0, 300, 2.6, false, false, 8, L(("thaad", 8)), ["thaad"], "末段高空区域拦截。", ThaadSource, 6, 2),
        U("hq9_battery", "HQ-9", "中国", "2000–至今", UnitKind.LongRangeSam, 270, 0, 220, 3.0, false, false, 8, L(("hq9", 8)), ["hq9"], "中远程地空导弹系统。", MissileThreatSource, 6, 2),
        U("samp_t", "SAMP/T (Aster 30)", "法国/意大利", "2008–至今", UnitKind.LongRangeSam, 250, 0, 180, 3.0, false, false, 8, L(("aster30", 8)), ["aster30"], "陆基 Aster 30 防空系统。", MbdaSource, 4, 2),
        U("samp_t_b1nt", "SAMP/T (Aster 30 B1NT)", "法国/意大利", "2020年代", UnitKind.LongRangeSam, 255, 0, 210, 3.0, false, false, 8, L(("aster30_b1nt", 8)), ["aster30_b1nt", "aster30"], "具备短/中程弹道导弹防御能力的 Aster 30 B1NT 版本；资料库参数采用公开产品说明的游戏化表示。", MbdaSource, 8, 2, 32),
        U("aegis_ashore", "Aegis Ashore (SM-3)", "美国/北约", "2016–至今", UnitKind.LongRangeSam, 310, 0, 560, 4.2, false, false, 24, L(("sm3_iia", 24)), ["sm3_iia"], "陆基宙斯盾反导单元；用于拦截中程弹道导弹威胁。", AegisSource, 12, 2, 80),
        U("arrow3_battery", "Arrow 3 发射单元", "以色列", "2017–至今", UnitKind.LongRangeSam, 270, 0, 480, 3.4, false, false, 6, L(("arrow3", 6)), ["arrow3"], "高层、外大气层反弹道导弹防御系统。", ArrowSource, 6, 2, 48),
        U("arrow2_battery", "Arrow 2 发射单元", "以色列", "1998–至今", UnitKind.LongRangeSam, 250, 0, 420, 3.2, false, false, 8, L(("arrow2", 8)), ["arrow2"], "中高层反弹道导弹防御发射单元。", ArrowSource, 6, 2, 40),
        U("gmd_fire_control", "GMD Ground-Based Interceptor", "美国", "2004–至今", UnitKind.LongRangeSam, 330, 0, 1200, 4.5, false, false, 20, L(("gbi", 20)), ["gbi"], "中段反导火力单元；用于拦截中远程及洲际弹道导弹的游戏化表示。", GmdSource, 20, 2, 120),
        U("davids_sling", "David's Sling", "以色列", "2017–至今", UnitKind.LongRangeSam, 230, 0, 260, 3.0, false, false, 12, L(("stunner", 12)), ["stunner"], "中程防空/战术弹道导弹拦截系统。", RafaelSource, 8, 2, 48),
        U("nasams", "NASAMS", "挪威/美国", "1998–至今", UnitKind.MediumRangeSam, 190, 0, 100, 2.5, false, false, 12, L(("amraam_er", 12)), ["amraam_er", "aim9x"], "网络化短中程系统，可使用多种拦截弹。", NasamsSource, 4, 2),
        U("buk_m1", "Buk-M1", "苏联/俄罗斯", "1983–至今", UnitKind.MediumRangeSam, 200, 0, 85, 2.8, false, false, 4, L(("buk", 4)), ["buk"], "自行中程防空系统。", RosoboronexportSource, 2, 2),
        U("buk_m2", "Buk-M2", "俄罗斯", "2008–至今", UnitKind.MediumRangeSam, 215, 0, 100, 2.8, false, false, 4, L(("buk", 4)), ["buk"], "Buk 系列改进型。", RosoboronexportSource, 4, 2),
        U("hq16_battery", "HQ-16", "中国", "2011–至今", UnitKind.MediumRangeSam, 185, 0, 90, 2.7, false, false, 12, L(("hq16", 12)), ["hq16"], "中程防空系统。", MissileThreatSource, 4, 2),
        U("iris_t_slm_battery", "IRIS-T SLM", "德国", "2022–至今", UnitKind.MediumRangeSam, 175, 0, 100, 2.4, false, false, 8, L(("iris_t_slm", 8)), ["iris_t_slm"], "短中程垂直发射系统；公开资料给出最高约 60 km 交战距离。", IrisTSource, 3, 2),
        U("grifo_camm_er", "GRIFO / CAMM-ER", "意大利", "2020年代–至今", UnitKind.MediumRangeSam, 180, 0, 85, 2.4, false, false, 12, L(("camm_er", 12)), ["camm_er"], "CAMM-ER 地面中程防空发射单元；具备多目标、高射速和网络化火控特征。", CammSource, 4, 2),
        U("type03_chu_sam", "Type 03 Chu-SAM（改良型）", "日本", "2003–至今", UnitKind.MediumRangeSam, 185, 0, 95, 2.5, false, false, 6, L(("type03_sam", 6)), ["type03_sam"], "03 式中程地空导弹改良型的游戏化火力单元；公开资料确认其网络化及针对低空/高速威胁的改进。", JapanSamSource, 3, 2),
        U("iron_dome", "Iron Dome", "以色列", "2011–至今", UnitKind.MediumRangeSam, 175, 0, 100, 2.2, false, false, 20, L(("tamir", 20)), ["tamir"], "短程防空/C-RAM 多目标区域防御系统。", IronDomeSource, 8, 2),
        U("km_sam_battery", "KM-SAM Cheongung", "韩国", "2017–至今", UnitKind.MediumRangeSam, 190, 0, 100, 2.6, false, false, 8, L(("km_sam", 8)), ["km_sam"], "中程防空系统。", MissileThreatSource, 4, 2),
        U("akash_battery", "Akash", "印度", "2009–至今", UnitKind.MediumRangeSam, 185, 0, 80, 2.8, false, false, 8, L(("akash", 8)), ["akash"], "中程防空系统。", MissileThreatSource, 2, 2),
        U("iris_t_sls_battery", "IRIS-T SLS", "德国", "2010年代–至今", UnitKind.ShortRangeSam, 150, 0, 45, 2.1, false, false, 8, L(("iris_t_sls", 8)), ["iris_t_sls"], "高机动近程防空系统；公开资料给出约 12 km 射程、6 km 高度覆盖。", IrisTSource, 2, 2),
        U("avenger_shorad", "AN/TWQ-1 Avenger", "美国/多国", "1989–至今", UnitKind.ShortRangeSam, 135, 90, 18, 2.1, false, false, 8, L(("f92_stinger", 8), ("m3p_50cal", 300)), ["f92_stinger", "m3p_50cal"], "车载 Stinger 近程防空单元，含 .50 机枪；可对固定翼、旋翼和无人机威胁交战。", AvengerSource, 1, 1),
        U("tor_m1", "Tor-M1", "俄罗斯", "1991–至今", UnitKind.ShortRangeSam, 150, 0, 35, 2.2, false, false, 8, L(("tor", 8)), ["tor"], "近程点防御系统。", RosoboronexportSource, 2, 2),
        U("pantsir_s1", "Pantsir-S1", "俄罗斯", "2012–至今", UnitKind.ShortRangeSam, 160, 0, 45, 2.3, false, false, 12, L(("pantsir", 12), ("pantsir_30mm", 300)), ["pantsir", "pantsir_30mm"], "弹炮合一近程系统；30mm 机炮可独立自动/手动交战。", RosoboronexportSource, 2, 1),
        U("tunguska", "2S6 Tunguska", "苏联/俄罗斯", "1982–至今", UnitKind.ShortRangeSam, 155, 65, 25, 2.8, false, false, 8, L(("tunguska", 8), ("tunguska_30mm", 300)), ["tunguska", "tunguska_30mm"], "自行弹炮合一近程防空系统；30mm 机炮可独立自动/手动交战。", RosoboronexportSource, 2, 1),
        U("gepard", "Flakpanzer Gepard", "德国", "1976–至今", UnitKind.Spaag, 170, 65, 18, 3.0, false, false, 0, L(("gepard", 120)), ["gepard"], "自行防空炮；1980 年代仍广泛服役。", "https://www.kmweg.com/systems-products/tracked-vehicles/anti-aircraft-tanks/gepard/", 1, 1),
        U("type87_spaag", "Type 87 SPAAG", "日本", "1987–至今", UnitKind.Spaag, 170, 60, 18, 3.0, false, false, 0, L(("type87", 120)), ["type87"], "双 35mm 自行防空炮。", MissileThreatSource, 1, 1),
        U("skyranger30", "Skyranger 30", "德国", "2020年代–至今", UnitKind.Spaag, 175, 80, 20, 2.5, false, false, 0, L(("skyranger_30", 300)), ["skyranger_30"], "现代自行近程防空炮塔；AHEAD 弹药可参与自动与手动攻击。", MbdaSource, 2, 1),
        U("centurion_cram", "Centurion C-RAM / 陆基 Phalanx", "美国", "2005–至今", UnitKind.Spaag, 165, 0, 25, 2.6, false, false, 0, L(("cram_20mm", 1200)), ["cram_20mm"], "陆基 20mm C-RAM 防御炮；公开资料说明其以六管炮对来袭目标进行高射速拦截。", CramSource, 2, 1),

        U("fps132", "AN/FPS-132 UEWR", "美国", "2000–至今", UnitKind.Radar, 200, 0, 500, 5.0, false, false, 0, [], [], "UHF 远程弹道导弹预警雷达；游戏中提供远距告警和并行建轨，不把预警航迹直接当作型号识别。", UscgSource, radarTrackChannels: 64, radarBand: RadarBand.Uhf, radarRecognition: RadarRecognitionCapability.TrackOnly),
        U("fps117", "AN/FPS-117", "美国/多国", "1983–至今", UnitKind.Radar, 185, 0, 402, 4.0, false, false, 0, [], [], "L 波段三维远程对空警戒雷达；公开资料给出约 250 英里（402 km）空中监视距离。游戏中可判别大类但不承诺精确型号识别。", Fps117Source, radarTrackChannels: 32, radarBand: RadarBand.L, radarRecognition: RadarRecognitionCapability.Classify),
        U("tpy4", "AN/TPY-4", "美国/多国", "2022–至今", UnitKind.Radar, 190, 0, 480, 4.0, false, false, 0, [], [], "新一代 S 波段远程防空警戒雷达；目录探测值为游戏地图尺度，可在足够信号质量下提供精确识别。", Tpy4Source, radarTrackChannels: 48, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify),
        U("tpy2", "AN/TPY-2", "美国/多国", "2004–至今", UnitKind.Radar, 190, 0, 1000, 4.2, false, false, 0, [], [], "X 波段弹道导弹防御雷达；探测值按公开用途做游戏地图尺度化处理，优先提供弹道类别与交战级航迹。", ThaadSource, radarTrackChannels: 96, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify),
        U("sbx", "Sea-Based X-Band Radar (SBX)", "美国", "2006–至今", UnitKind.Radar, 240, 0, 1600, 5.5, false, false, 0, [], [], "海基 X 波段反导跟踪雷达的陆上抽象部署项；以高精度反导跟踪为主，不把公开性能外推为完整目标型号库。", GmdSource, radarTrackChannels: 128, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify),
        U("nebo_m", "55Zh6M Nebo-M", "俄罗斯", "2011–至今", UnitKind.Radar, 185, 0, 450, 4.0, false, false, 0, [], [], "多波段（含 VHF 米波）预警雷达。游戏以 VHF 长波优势体现对低可探测目标的发现能力，但只提供类别判别。", RosoboronexportSource, radarTrackChannels: 36, radarBand: RadarBand.Vhf, radarRecognition: RadarRecognitionCapability.Classify),
        U("container", "29B6 Container OTH", "俄罗斯", "2019–至今", UnitKind.Radar, 190, 0, 700, 5.0, false, false, 0, [], [], "HF 短波超视距早期预警雷达的游戏化表示：可跨越常规雷达地平线远距发现，但有近距盲区且仅提供未知航迹。", MissileThreatSource, radarTrackChannels: 60, radarBand: RadarBand.Hf, radarRecognition: RadarRecognitionCapability.TrackOnly),
        U("jy27a", "JY-27A", "中国", "2010–至今", UnitKind.Radar, 175, 0, 400, 4.0, false, false, 0, [], [], "VHF 米波（长波）预警雷达；游戏中更有利于发现低可探测高空目标，但不替代精确火控识别。", MissileThreatSource, radarTrackChannels: 40, radarBand: RadarBand.Vhf, radarRecognition: RadarRecognitionCapability.Classify),
        U("sentinel", "AN/MPQ-64 Sentinel", "美国", "1997–至今", UnitKind.Radar, 145, 0, 75, 3.0, false, false, 0, [], [], "X 波段短中程三维雷达；在近距、足够高度与信号质量下可提供精确识别。", NasamsSource, radarTrackChannels: 16, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Identify),
        U("giraffe4a", "Giraffe 4A", "瑞典/多国", "2018–至今", UnitKind.Radar, 180, 0, 400, 3.8, false, false, 0, [], [], "S 波段 AESA 多任务远程警戒雷达；公开资料给出最高约 400 km 仪器化空中监视距离，并可为 GBAD 提供交战级航迹。", GiraffeSource, radarTrackChannels: 96, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify),
        U("giraffe_amb", "Giraffe AMB", "瑞典/多国", "2000年代–至今", UnitKind.Radar, 160, 0, 120, 3.1, false, false, 0, [], [], "C 波段机动三维短中程警戒雷达，适用于 VSHORAD/SHORAD 协同；接近目标时可提供交战级精确识别。", GiraffeSource, radarTrackChannels: 32, radarBand: RadarBand.C, radarRecognition: RadarRecognitionCapability.Identify),

        U("krasukha4", "Krasukha-4 电子战站", "俄罗斯", "2010年代–至今", UnitKind.ElectronicWarfare, 180, 45, 250, 3.5, false, false, 0, [], [], "机动地面电子战站；游戏中为友军提供雷达探测与制导压制覆盖。", ElectronicWarfareSource, electronicWarfareRadiusKm: 240, electronicWarfareEffect: .22),
        U("koral_ew", "KORAL 电子支援/攻击系统", "土耳其", "2016–至今", UnitKind.ElectronicWarfare, 170, 55, 200, 3.2, false, false, 0, [], [], "陆基可运输电子支援/电子攻击系统；游戏中为友军提供电子干扰覆盖。", KoralSource, electronicWarfareRadiusKm: 190, electronicWarfareEffect: .18),
        U("prophet_ew", "AN/MLQ-40 Prophet 电子战节点", "美国", "2000年代–至今", UnitKind.ElectronicWarfare, 150, 50, 110, 2.8, false, false, 0, [], [], "战术电子战/信号情报节点的游戏化表示，为邻近友军降低被发现与被制导命中的概率。", UscgSource, electronicWarfareRadiusKm: 100, electronicWarfareEffect: .12),

        // 弹道导弹不再作为 TEL/发射车单位：请通过“部署弹道导弹”直接指定目标。

        U("su25", "Su-25 Frogfoot", "苏联/俄罗斯", "1981–至今", UnitKind.Aircraft, 120, 975, 90, 2.8, true, false, 10, L(("kh29", 2), ("r73", 2), ("gsh30_2", 250)), ["kh29", "r73", "gsh30_2"], "近距支援攻击机，内置 30mm 双管机炮。", RosoboronexportSource, defaultAltitudeKm: 3, defaultCountermeasureCount: 24),
        U("su27", "Su-27 Flanker", "苏联/俄罗斯", "1985–至今", UnitKind.Aircraft, 115, 2500, 180, 2.2, true, false, 10, L(("r27er", 4), ("r73", 2), ("gsh301", 150)), ["r27er", "r73", "r77", "gsh301"], "重型制空战斗机，内置 30mm 机炮。", RosoboronexportSource, 2, 2, defaultAltitudeKm: 10),
        U("su30sm", "Su-30SM", "俄罗斯", "2012–至今", UnitKind.Aircraft, 125, 2120, 200, 2.4, true, true, 12, L(("r77", 4), ("r73", 2), ("kh31p", 2), ("gsh301", 150)), ["r77", "r73", "r27er", "kh31p", "kh29", "gsh301"], "多用途战斗机，内置 30mm 机炮。", RosoboronexportSource, 2, 2, defaultAltitudeKm: 10),
        U("su7bkl", "Su-7BKL Fitter-A", "苏联/华约", "1966–1986", UnitKind.Aircraft, 80, 2120, 35, 2.0, false, false, 6, L(("kh23", 2), ("nr30", 160)), ["kh23", "r3s", "nr30"], "早期超音速战斗轰炸机；公开博物馆资料列出约 2,120 km/h、6 个挂点/约 3,000 kg 外载与双 NR-30 机炮。Kh-23/R-3S 为可编辑的历史时期游戏化挂载。", Su7Source, defaultAltitudeKm: 6),
        U("j7e", "J-7E / 歼-7E", "中国", "1990–至今", UnitKind.Aircraft, 85, 2175, 70, 1.7, false, false, 5, L(("pl5", 2), ("gsh23l", 150)), ["pl5", "gsh23l"], "轻型战斗机，含机炮武器。", MissileThreatSource, defaultAltitudeKm: 9),
        U("su34", "Su-34 Fullback", "俄罗斯", "2014–至今", UnitKind.Aircraft, 145, 1900, 180, 3.1, true, true, 12, L(("kh29", 2), ("kh31p", 2), ("r73", 2), ("gsh301", 150)), ["kh29", "kh31p", "r73", "r77", "gsh301"], "战斗轰炸机，内置 30mm 机炮。", RosoboronexportSource, defaultAltitudeKm: 8),
        U("mig29", "MiG-29 Fulcrum", "苏联/俄罗斯", "1983–至今", UnitKind.Aircraft, 100, 2450, 110, 2.0, true, false, 6, L(("r27er", 2), ("r73", 2), ("gsh301", 150)), ["r27er", "r73", "r77", "gsh301"], "中型战斗机，内置 30mm 机炮。", RosoboronexportSource, 2, 2, defaultAltitudeKm: 9),
        U("mig21bis", "MiG-21bis", "苏联/多国", "1972–至今", UnitKind.Aircraft, 75, 2230, 45, 1.5, false, false, 4, L(("r3s", 2), ("gsh23l", 150)), ["r3s", "gsh23l"], "经典轻型截击机；1980 年代及以后仍广泛服役，含机炮武器。", RosoboronexportSource, defaultAltitudeKm: 9),
        U("f4e", "F-4E Phantom II", "美国/多国", "1967–至今", UnitKind.Aircraft, 130, 2370, 105, 2.9, true, false, 9, L(("aim7f", 4), ("aim9l", 4), ("agm65", 1), ("m61a1", 500)), ["aim7f", "aim9l", "agm65", "m61a1"], "多用途战斗轰炸机，内置 M61A1 机炮；默认非机炮挂载按 9 个武器位限制。", UscgSource, 2, 2, defaultAltitudeKm: 9, rwrDetectionKm: 110, rwrDetectableBands: [RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.MissileWarningOnly, rwrCoverageDegrees: 180),
        U("f14d", "F-14D Tomcat", "美国", "1991–2006", UnitKind.Aircraft, 135, 2485, 210, 3.2, true, true, 8, L(("aim54c", 4), ("aim7f", 2), ("aim9l", 2), ("m61a1", 500)), ["aim54c", "aim7f", "aim9l", "m61a1"], "舰载截击机，内置 M61A1 机炮。", UscgSource, 2, 2, defaultAltitudeKm: 10, rwrDetectionKm: 220, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category),
        U("f15c", "F-15C Eagle", "美国", "1979–至今", UnitKind.Aircraft, 120, 2655, 220, 2.4, true, true, 8, L(("amraam", 4), ("aim9x", 2), ("m61a1", 500)), ["amraam", "aim9x", "aim7f", "m61a1"], "制空战斗机，内置 M61A1 机炮。", UscgSource, 2, 2, defaultAltitudeKm: 11, rwrDetectionKm: 210, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category),
        U("f16c", "F-16C Fighting Falcon", "美国/多国", "1984–至今", UnitKind.Aircraft, 100, 2410, 160, 2.0, true, true, 9, L(("amraam", 4), ("aim9x", 2), ("agm88", 2), ("m61a1", 500)), ["amraam", "aim9x", "agm88", "agm65", "m61a1"], "多用途战斗机，内置 M61A1 机炮。", UscgSource, 2, 2, defaultAltitudeKm: 9, rwrDetectionKm: 190, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category),
        U("f22a", "F-22A Raptor", "美国", "2005–至今", UnitKind.Aircraft, 135, 2410, 225, .85, true, true, 8, L(("amraam", 6), ("aim9x", 2), ("m61a2", 480)), ["amraam", "aim9x", "m61a2"], "低可探测制空/多用途战斗机；公开资料列出 6 枚 AIM-120、2 枚 AIM-9 与 480 发 M61A2 的空优挂载。", F22Source, 2, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 72, rwrDetectionKm: 260, rwrDetectableBands: [RadarBand.Vhf, RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model),
        U("f35a", "F-35A Lightning II", "美国/多国", "2015–至今", UnitKind.Aircraft, 125, 1930, 210, .90, true, true, 6, L(("amraam", 2), ("gbu31", 2), ("gau22a", 182)), ["amraam", "aim9x", "gbu31", "gau22a"], "第五代多用途战斗机；公开资料列出内部 GAU-22/A、两枚 AIM-120 与两枚 GBU-31 的标准内部挂载示例。", F35Source, 2, 2, defaultAltitudeKm: 11, defaultCountermeasureCount: 72, rwrDetectionKm: 280, rwrDetectableBands: [RadarBand.Vhf, RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.AllAspect, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model),
        U("fa18ef", "F/A-18E/F Super Hornet", "美国/澳大利亚/科威特", "2001–至今", UnitKind.Aircraft, 115, 1900, 185, 2.5, true, true, 11, L(("amraam", 4), ("aim9x", 2), ("agm88", 2), ("m61a1", 570)), ["amraam", "aim9x", "agm88", "agm65", "m61a1"], "舰载多用途战斗机；公开资料给出马赫 1.6 级速度与多用途/网络化能力。", F18Source, 2, 2, defaultAltitudeKm: 10, defaultCountermeasureCount: 64, rwrDetectionKm: 215, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category),
        U("ea18g", "EA-18G Growler", "美国/澳大利亚", "2009–至今", UnitKind.Aircraft, 115, 1900, 220, 2.7, true, true, 5, L(("amraam", 2), ("agm88", 2)), ["amraam", "agm88"], "空中电子攻击机；电子战覆盖会降低附近友军被雷达发现及被制导命中的概率，仍可自卫和压制敌防空。", GrowlerSource, 2, 2, defaultAltitudeKm: 9, defaultCountermeasureCount: 96, electronicWarfareRadiusKm: 180, electronicWarfareEffect: .20, rwrDetectionKm: 320, rwrDetectableBands: [RadarBand.Vhf, RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.AllAspect, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model),
        U("ac130u", "AC-130U Spooky", "美国", "1995–至今", UnitKind.Aircraft, 180, 480, 80, 5.2, true, true, 0, L(("ac130_105", 80)), ["ac130_105"], "固定翼火力支援机。", UscgSource, defaultAltitudeKm: 4),
        U("a10c", "A-10C Thunderbolt II", "美国", "1977–至今", UnitKind.Aircraft, 140, 706, 100, 3.0, true, false, 11, L(("agm65", 4), ("aim9l", 2), ("gau8a", 800)), ["agm65", "aim9l", "gau8a"], "近距空中支援攻击机，内置 GAU-8/A 30mm 机炮。", UscgSource, defaultAltitudeKm: 3, rwrDetectionKm: 180, rwrDetectableBands: [RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.AllAspect, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category),
        U("typhoon", "Eurofighter Typhoon / EF-2000", "英国/德国/意大利/西班牙", "2003–至今", UnitKind.Aircraft, 110, 2495, 200, 2.0, true, true, 13, L(("meteor", 4), ("iris_t", 2), ("storm_shadow", 2), ("bk27", 150)), ["meteor", "iris_t", "amraam", "storm_shadow", "bk27"], "台风与 EF-2000 作为同一机型条目，内置 BK-27 机炮。", EurofighterSource, 2, 2, defaultAltitudeKm: 10, rwrDetectionKm: 245, rwrDetectableBands: [RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category),
        U("rafale_c", "Rafale C", "法国", "2004–至今", UnitKind.Aircraft, 105, 1912, 190, 2.0, true, true, 14, L(("mica", 4), ("aasm", 4), ("scalp", 2), ("giate30", 125)), ["mica", "aasm", "scalp", "giate30"], "多用途战斗机，内置 30mm 机炮。", MbdaSource, 2, 2, defaultAltitudeKm: 10, rwrDetectionKm: 250, rwrDetectableBands: [RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model),
        U("gripen_c", "JAS 39 Gripen C", "瑞典/多国", "2005–至今", UnitKind.Aircraft, 95, 2200, 175, 1.8, true, true, 8, L(("meteor", 2), ("iris_t", 2), ("agm65", 2), ("bk27", 120)), ["meteor", "iris_t", "aim9x", "amraam", "agm65", "bk27"], "单座多用途战斗机；Saab 公开资料列出 8 个挂点、BK-27 机炮，并确认 IRIS-T、Meteor 等武器整合。", GripenSource, 2, 2, defaultAltitudeKm: 10, defaultCountermeasureCount: 48, rwrDetectionKm: 250, rwrDetectableBands: [RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model),
        U("b52h", "B-52H Stratofortress", "美国", "1961–至今", UnitKind.Aircraft, 260, 1050, 380, 6.8, true, true, 20, L(("agm86c", 8)), ["agm86c", "jassm_er"], "远程重型战略轰炸机；公开资料给出约 31.5 吨混合弹药载荷。", B52Source, 4, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 80),
        U("b1b", "B-1B Lancer", "美国", "1986–至今", UnitKind.Aircraft, 230, 1448, 260, 5.8, true, true, 24, L(("jassm_er", 8)), ["jassm_er", "agm86c"], "远程超音速战略轰炸机。", UscgSource, 4, 2, defaultAltitudeKm: 11, defaultCountermeasureCount: 72),
        U("b2a", "B-2A Spirit", "美国", "1997–至今", UnitKind.Aircraft, 220, 1010, 220, 2.1, true, true, 16, L(("jassm_er", 8)), ["jassm_er"], "低可探测性战略轰炸机。", UscgSource, 4, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 64),
        U("tu95ms", "Tu-95MS Bear", "苏联/俄罗斯", "1981–至今", UnitKind.Aircraft, 250, 925, 360, 7.0, true, true, 16, L(("kh55", 8)), ["kh55", "kh101"], "远程战略轰炸机/巡航导弹载机。", RosoboronexportSource, 4, 2, defaultAltitudeKm: 10, defaultCountermeasureCount: 72),
        U("tu160m", "Tu-160M Blackjack", "苏联/俄罗斯", "1987–至今", UnitKind.Aircraft, 270, 2220, 380, 7.6, true, true, 20, L(("kh101", 8)), ["kh101", "kh55"], "超音速远程战略轰炸机。", RosoboronexportSource, 4, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 80),
        U("h6k", "H-6K", "中国", "2010–至今", UnitKind.Aircraft, 220, 1050, 280, 6.2, true, true, 12, L(("kh55", 6)), ["kh55", "kh101"], "远程轰炸机的公开资料游戏化条目。", MissileThreatSource, 3, 2, defaultAltitudeKm: 10, defaultCountermeasureCount: 64),
        U("e3_sentry", "E-3 Sentry AWACS", "美国/北约", "1977–至今", UnitKind.Aircraft, 180, 855, 650, 7.5, true, true, 0, [], [], "空中预警与指挥控制机；无默认攻击挂载，提供 S 波段远程传感器覆盖，空中平台高度会显著扩大低空航迹可见范围。", E3Source, defaultAltitudeKm: 10, defaultCountermeasureCount: 72, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 5, radarBeamWidthDegrees: 30),
        U("e7_wedgetail", "E-7 Wedgetail", "澳大利亚/多国", "2009–至今", UnitKind.Aircraft, 175, 900, 600, 6.5, true, true, 0, [], [], "空中预警与指挥控制机；使用 L 波段长程传感器抽象，空中高度会显著扩大低空航迹可见范围。", UscgSource, defaultAltitudeKm: 10, defaultCountermeasureCount: 64, radarBand: RadarBand.L, radarRecognition: RadarRecognitionCapability.Identify, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.5, radarBeamWidthDegrees: 32),
        U("a50u", "A-50U Mainstay", "俄罗斯", "2011–至今", UnitKind.Aircraft, 180, 800, 600, 7.2, true, true, 0, [], [], "空中预警与指挥控制机。", RosoboronexportSource, defaultAltitudeKm: 10, defaultCountermeasureCount: 64, radarBand: RadarBand.L, radarRecognition: RadarRecognitionCapability.Classify, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 5, radarBeamWidthDegrees: 30),
        U("kj500", "KJ-500", "中国", "2015–至今", UnitKind.Aircraft, 175, 660, 580, 6.8, true, true, 0, [], [], "空中预警与指挥控制机。", MissileThreatSource, defaultAltitudeKm: 9, defaultCountermeasureCount: 64, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.5, radarBeamWidthDegrees: 32),

        U("ah64d", "AH-64D Apache", "美国/多国", "1997–至今", UnitKind.Helicopter, 105, 293, 45, 2.6, true, true, 16, L(("hellfire", 16), ("m230", 300)), ["hellfire", "m230"], "攻击直升机，含 M230 30mm 链炮。", UscgSource, defaultAltitudeKm: .3, defaultCountermeasureCount: 30),
        U("ka52", "Ka-52 Alligator", "俄罗斯", "2011–至今", UnitKind.Helicopter, 110, 300, 50, 2.8, true, true, 12, L(("vikhr", 12), ("2a42", 300)), ["vikhr", "2a42"], "攻击/侦察直升机，含 30mm 机炮。", RosoboronexportSource, defaultAltitudeKm: .3, defaultCountermeasureCount: 24),
        U("mi24p", "Mi-24P Hind", "苏联/多国", "1981–至今", UnitKind.Helicopter, 125, 335, 35, 3.5, false, false, 8, L(("shturm", 8), ("gsh23l", 250)), ["shturm", "gsh23l"], "武装运输直升机，含 23mm 机炮。", RosoboronexportSource, defaultAltitudeKm: .25, defaultCountermeasureCount: 16),
        U("mi28nm", "Mi-28NM Havoc", "俄罗斯", "2019–至今", UnitKind.Helicopter, 115, 340, 55, 2.9, true, true, 16, L(("vikhr", 16), ("2a42", 250)), ["vikhr", "2a42"], "现代攻击直升机；以公开型号用途为基础的游戏化挂载，含 30mm 机炮。", RosoboronexportSource, defaultAltitudeKm: .30, defaultCountermeasureCount: 32),

        U("s350_vityaz", "S-350 Vityaz", "俄罗斯", "2019–至今", UnitKind.LongRangeSam, 285, 0, 250, 3.1, false, false, 12, L(("9m96e2", 12)), ["9m96e2"], "中远程、可多目标交战的防空单元；目录以公开型谱作游戏化表示。", RosoboronexportSource, 8, 2, 32, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 3, radarBeamWidthDegrees: 34),
        U("s500_prometey", "S-500 Prometey", "俄罗斯", "2020年代–至今", UnitKind.LongRangeSam, 320, 0, 650, 3.4, false, false, 10, L(("77n6", 10), ("40n6", 4)), ["77n6", "40n6"], "远程防空/反导火力单元；反导能力以公开资料与透明游戏参数表达。", RosoboronexportSource, 10, 2, 64, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 4, radarBeamWidthDegrees: 30),
        U("hq22_battery", "HQ-22", "中国", "2010年代–至今", UnitKind.LongRangeSam, 245, 0, 200, 2.9, false, false, 12, L(("hq22_sam", 12)), ["hq22_sam"], "中远程防空火力单元。", MissileThreatSource, 6, 2, 24, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 3.5, radarBeamWidthDegrees: 34),
        U("buk_m3", "Buk-M3", "俄罗斯", "2016–至今", UnitKind.MediumRangeSam, 225, 65, 120, 2.9, false, false, 6, L(("9m317m", 6)), ["9m317m"], "履带式中程防空系统；较早期 Buk 型号提高多目标交战能力的游戏化条目。", RosoboronexportSource, 4, 2, 18, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 2.8, radarBeamWidthDegrees: 38),
        U("tor_m2", "Tor-M2", "俄罗斯", "2016–至今", UnitKind.ShortRangeSam, 155, 65, 40, 2.2, false, false, 16, L(("9m338", 16)), ["9m338"], "自行近程点防御系统。", RosoboronexportSource, 4, 2, 12, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 1.8, radarBeamWidthDegrees: 42),
        U("hq17_battery", "HQ-17A", "中国", "2010年代–至今", UnitKind.ShortRangeSam, 150, 60, 35, 2.3, false, false, 8, L(("hq17_sam", 8)), ["hq17_sam"], "履带式近程点防御单元。", MissileThreatSource, 2, 2, 10, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 1.8, radarBeamWidthDegrees: 42),
        U("atlas_rc", "ATLAS-RC / Mistral 3", "法国", "2010年代–至今", UnitKind.ShortRangeSam, 130, 40, 18, 2.0, false, false, 4, L(("mistral3", 4)), ["mistral3"], "Mistral 3 车载近程防空发射单元；红外导引不依赖持续雷达照射。", "https://www.mbda-systems.com/products/force-protection/mistral-family/mistral-3", 2, 1, radarBand: RadarBand.C, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 2.2, radarBeamWidthDegrees: 55),
        U("2s38_derivatsiya", "2S38 Derivatsiya-PVO", "俄罗斯", "2020年代", UnitKind.Spaag, 175, 70, 25, 2.7, false, false, 0, L(("2a42", 300)), ["2a42"], "30/57mm 级自行防空炮的透明游戏化条目；以近距高射速火力覆盖低空威胁。", RosoboronexportSource, 2, 1, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 1.6, radarBeamWidthDegrees: 58),
        U("mpq53", "AN/MPQ-53 Patriot 雷达", "美国/多国", "1980年代–至今", UnitKind.Radar, 180, 0, 170, 3.6, false, false, 0, [], [], "Patriot 体系火控/搜索雷达的独立传感器节点，可向防空网络提供交战级航迹。", PatriotSource, radarTrackChannels: 48, radarBand: RadarBand.C, radarRecognition: RadarRecognitionCapability.Identify, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: 2.5, radarBeamWidthDegrees: 30),
        U("91n6e", "91N6E 远程警戒雷达", "俄罗斯", "2007–至今", UnitKind.Radar, 190, 0, 570, 4.1, false, false, 0, [], [], "远程预警雷达节点；型号性能仍以公开资料范围做游戏地图尺度化处理。", RosoboronexportSource, radarTrackChannels: 72, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 5, radarBeamWidthDegrees: 30),
        U("green_pine", "Green Pine / Super Green Pine", "以色列", "1990年代–至今", UnitKind.Radar, 195, 0, 700, 4.2, false, false, 0, [], [], "Arrow 反导体系预警/火控雷达的抽象传感器节点。", ArrowSource, radarTrackChannels: 80, radarBand: RadarBand.L, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 5.5, radarBeamWidthDegrees: 28),

        U("su35s", "Su-35S Flanker-E", "俄罗斯", "2014–至今", UnitKind.Aircraft, 130, 2500, 260, 2.5, true, true, 12, L(("r37m", 2), ("r77", 4), ("r73", 2), ("gsh301", 150)), ["r37m", "r77", "r73", "r27er", "kh31p", "kh29", "gsh301"], "重型多用途战斗机；默认前向机载雷达扇区用于限制自主发现。", RosoboronexportSource, 3, 2, defaultAltitudeKm: 11, defaultCountermeasureCount: 64, rwrDetectionKm: 260, rwrDetectableBands: [RadarBand.Vhf, RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .8),
        U("mig31bm", "MiG-31BM Foxhound", "俄罗斯", "2011–至今", UnitKind.Aircraft, 145, 3000, 320, 3.8, true, true, 8, L(("r37m", 4), ("r77", 2), ("gsh23l", 150)), ["r37m", "r77", "r27er", "gsh23l"], "高速远程截击机；对空搜索限定在前向雷达扫描扇区。", RosoboronexportSource, 3, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 56, rwrDetectionKm: 250, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .9),
        U("j10c", "J-10C", "中国", "2018–至今", UnitKind.Aircraft, 105, 2300, 190, 1.9, true, true, 11, L(("pl15", 4), ("pl10", 2), ("pl5", 2), ("gsh23l", 150)), ["pl15", "pl12", "pl10", "pl5", "gsh23l"], "单发多用途战斗机；载弹和传感器均使用公开资料的游戏化配置。", MissileThreatSource, 2, 2, defaultAltitudeKm: 10, defaultCountermeasureCount: 56, rwrDetectionKm: 220, rwrDetectableBands: [RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .85),
        U("j20", "J-20", "中国", "2017–至今", UnitKind.Aircraft, 135, 2100, 240, .95, true, true, 8, L(("pl15", 4), ("pl10", 2)), ["pl15", "pl10", "pl12"], "低可探测制空战斗机；不将游戏雷达/电子战参数等同于保密性能。", MissileThreatSource, 3, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 72, rwrDetectionKm: 270, rwrDetectableBands: [RadarBand.Vhf, RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .75),
        U("mirage2000_5", "Mirage 2000-5", "法国/多国", "1990年代–至今", UnitKind.Aircraft, 100, 2340, 150, 1.8, true, true, 9, L(("mica", 4), ("giate30", 125)), ["mica", "aim9l", "giate30"], "多用途战斗机，配备 30mm 机炮。", MbdaSource, 2, 2, defaultAltitudeKm: 10, defaultCountermeasureCount: 48, rwrDetectionKm: 210, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .9),
        U("f15ex", "F-15EX Eagle II", "美国", "2021–至今", UnitKind.Aircraft, 130, 2660, 250, 2.8, true, true, 12, L(("aim120d", 6), ("aim9x", 2), ("agm158c", 2), ("m61a1", 500)), ["aim120d", "amraam", "aim9x", "agm158c", "agm88", "m61a1"], "新一代 F-15 系列多用途战斗机；任务载荷为游戏化公开配置。", "https://www.boeing.com/defense/jadc2/army", 3, 2, defaultAltitudeKm: 11, defaultCountermeasureCount: 72, rwrDetectionKm: 260, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .75),
        U("tu22m3", "Tu-22M3 Backfire-C", "苏联/俄罗斯", "1983–至今", UnitKind.Aircraft, 245, 2300, 250, 6.1, true, true, 8, L(("kh55", 4), ("kh31p", 2), ("gsh23l", 250)), ["kh55", "kh101", "kh31p", "gsh23l"], "远程打击/海上打击平台的公开资料游戏化条目。", RosoboronexportSource, 3, 2, defaultAltitudeKm: 11, defaultCountermeasureCount: 72, radarAzimuthDegrees: 100, radarRotationPeriodSeconds: 1.1),
        U("e2d", "E-2D Advanced Hawkeye", "美国/日本/法国", "2014–至今", UnitKind.Aircraft, 160, 650, 520, 5.8, true, true, 0, [], [], "舰载空中预警机；旋转雷达显式采用 360° 搜索和较长重访周期。", UscgSource, defaultAltitudeKm: 9, defaultCountermeasureCount: 56, radarBand: RadarBand.Uhf, radarRecognition: RadarRecognitionCapability.Identify, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 5, radarBeamWidthDegrees: 30),
        U("z10me", "Z-10ME", "中国", "2010年代–至今", UnitKind.Helicopter, 105, 300, 48, 2.5, true, true, 16, L(("vikhr", 12), ("pl5", 2), ("2a42", 250)), ["vikhr", "pl5", "2a42"], "攻击直升机；低空飞行会受到高地、树林与气象的更强遮蔽影响。", MissileThreatSource, 2, 2, defaultAltitudeKm: .30, defaultCountermeasureCount: 28, radarAzimuthDegrees: 90, radarRotationPeriodSeconds: 1.0),

        // 水面舰艇、航母与潜艇。舷号按同型号、同阵营的部署次序从该舰级首号递增；
        // 公开参数用于分类、航速、武器与传感器量级，具体命中/交战通道仍是透明游戏尺度。
        U("ddg51_flight_iia", "Arleigh Burke Flight IIA", "美国", "1999–至今", UnitKind.Destroyer, 360, 56, 420, 6.3, true, true, 96, L(("sm2mr", 36), ("sm6", 12), ("essm_blk2", 32), ("harpoon_blk2", 8), ("rum139", 8), ("mk45_127", 500), ("phalanx_20", 1500)), ["sm2mr", "sm6", "essm_blk2", "harpoon_blk2", "rum139", "mk48_mod7", "mk45_127", "phalanx_20"], "宙斯盾多任务驱逐舰；公开资料列出 SM 系列、VLA、鱼雷、Mk 45 与 CIWS，并具备 AAW/ASW/ASuW 和 BMD 升级路径。", UsNavyDestroyerSource, 6, 2, 64, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, rwrDetectionKm: 320, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 3.5, radarBeamWidthDegrees: 28, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 55, passiveSonarDetectionKm: 82, sonarSignatureScale: 1.25, hullNumberPrefix: "DDG-", hullNumberStart: 51),
        U("type052d", "Type 052D / 旅洋 III", "中国", "2014–至今", UnitKind.Destroyer, 340, 56, 380, 5.9, true, true, 64, L(("hq16", 32), ("essm_blk2", 24), ("yj18", 8), ("yu6", 6), ("mk45_127", 420), ("phalanx_20", 1200)), ["hq16", "essm_blk2", "yj18", "yu6", "mk45_127", "phalanx_20"], "052D 型导弹驱逐舰的公开资料游戏化条目；相控阵防空、垂直发射、反舰与反潜能力均接入海上自动交战。", ChinaNavalSource, 5, 2, 48, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 280, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 3.8, radarBeamWidthDegrees: 30, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 46, passiveSonarDetectionKm: 70, sonarSignatureScale: 1.18, hullNumberPrefix: "DDG-", hullNumberStart: 172),
        U("type45", "Type 45 Daring", "英国", "2009–至今", UnitKind.Destroyer, 330, 54, 360, 5.7, true, true, 48, L(("aster30", 24), ("camm_er", 24), ("harpoon_blk2", 8), ("mk45_127", 420), ("phalanx_20", 1200)), ["aster30", "camm_er", "harpoon_blk2", "mk45_127", "phalanx_20"], "45 型防空驱逐舰；公开舰级资料所示主任务为区域防空，游戏中保留其舰炮、近防与反舰挂载。", RoyalNavySource, 4, 2, 40, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, rwrDetectionKm: 260, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4, radarBeamWidthDegrees: 30, sonarMode: SonarMode.HullMounted, activeSonarDetectionKm: 38, passiveSonarDetectionKm: 52, sonarSignatureScale: 1.10, hullNumberPrefix: "D", hullNumberStart: 32),

        U("ticonderoga", "Ticonderoga CG 47", "美国", "1983–至今", UnitKind.Cruiser, 410, 56, 430, 7.0, true, true, 122, L(("sm2mr", 56), ("sm6", 16), ("essm_blk2", 32), ("harpoon_blk2", 8), ("rum139", 12), ("mk45_127", 700), ("phalanx_20", 2200)), ["sm2mr", "sm6", "essm_blk2", "harpoon_blk2", "rum139", "mk48_mod7", "mk45_127", "phalanx_20"], "宙斯盾巡洋舰；公开资料列出 Mk 41、SM、VLA、战斧、Mk 46、Mk 45 与 Phalanx，游戏中添加公开反舰挂载。", UsNavyCruiserSource, 8, 2, 80, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, rwrDetectionKm: 340, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 3.2, radarBeamWidthDegrees: 26, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 52, passiveSonarDetectionKm: 78, sonarSignatureScale: 1.35, hullNumberPrefix: "CG-", hullNumberStart: 52),
        U("type055", "Type 055 Renhai", "中国", "2020–至今", UnitKind.Cruiser, 430, 56, 460, 7.2, true, true, 112, L(("hq16", 48), ("essm_blk2", 32), ("yj18", 12), ("yu6", 8), ("mk45_127", 620), ("phalanx_20", 1800)), ["hq16", "essm_blk2", "yj18", "yu6", "mk45_127", "phalanx_20"], "055 型大型导弹舰；按公开分类在战略图中作为巡洋舰级水面作战舰艇呈现。", ChinaNavalSource, 8, 2, 72, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, rwrDetectionKm: 330, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 3.4, radarBeamWidthDegrees: 28, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 55, passiveSonarDetectionKm: 84, sonarSignatureScale: 1.38, hullNumberPrefix: "CG-", hullNumberStart: 101),
        U("slava", "Project 1164 Slava", "苏联/俄罗斯", "1983–至今", UnitKind.Cruiser, 405, 59, 300, 7.4, true, true, 16, L(("48n6e2", 32), ("p800_oniks", 16), ("ugst", 6), ("mk45_127", 600), ("phalanx_20", 1600)), ["48n6e2", "p800_oniks", "ugst", "mk45_127", "phalanx_20"], "1164 型导弹巡洋舰的公开能力量级条目；重型反舰导弹、区域防空、舰炮与声纳均可参与自动交战。", RosoboronexportSource, 5, 2, 40, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 260, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.2, radarBeamWidthDegrees: 30, sonarMode: SonarMode.HullMounted, activeSonarDetectionKm: 36, passiveSonarDetectionKm: 55, sonarSignatureScale: 1.42, hullNumberPrefix: "CG-", hullNumberStart: 121),

        U("nimitz", "Nimitz CVN 68", "美国", "1975–至今", UnitKind.AircraftCarrier, 900, 56, 250, 13.0, true, true, 0, L(("rim116", 32), ("essm_blk2", 24), ("phalanx_20", 3000)), ["rim116", "essm_blk2", "phalanx_20"], "尼米兹级核动力航母；公开资料列出约 30 节以上航速、65+ 架舰载机及 Sea Sparrow/RAM/Phalanx 自卫配置。", UsNavyCarrierSource, 4, 2, 24, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 260, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.5, radarBeamWidthDegrees: 32, sonarMode: SonarMode.HullMounted, activeSonarDetectionKm: 22, passiveSonarDetectionKm: 34, sonarSignatureScale: 2.0, hullNumberPrefix: "CVN-", hullNumberStart: 68),
        U("liaoning", "Liaoning CV 16", "中国", "2012–至今", UnitKind.AircraftCarrier, 820, 54, 220, 12.0, true, true, 0, L(("hq16", 24), ("phalanx_20", 2600)), ["hq16", "phalanx_20"], "辽宁舰航母的公开资料游戏化条目；作为高价值海上目标和近程自卫平台接入舰队防空/反舰逻辑。", ChinaNavalSource, 3, 2, 20, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 230, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.6, radarBeamWidthDegrees: 34, sonarMode: SonarMode.HullMounted, activeSonarDetectionKm: 18, passiveSonarDetectionKm: 30, sonarSignatureScale: 1.85, hullNumberPrefix: "CV-", hullNumberStart: 16),
        U("queen_elizabeth", "Queen Elizabeth R08", "英国", "2017–至今", UnitKind.AircraftCarrier, 790, 51, 215, 11.2, true, true, 0, L(("phalanx_20", 2400), ("rim116", 24)), ["phalanx_20", "rim116"], "伊丽莎白女王级航空母舰；作为航母级高价值水面目标，具备公开可见的近程自卫量级。", "https://www.royalnavy.mod.uk/equipment/ships/aircraft-carriers/queen-elizabeth-class", 3, 2, 18, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 220, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.8, radarBeamWidthDegrees: 34, sonarMode: SonarMode.HullMounted, activeSonarDetectionKm: 16, passiveSonarDetectionKm: 28, sonarSignatureScale: 1.80, hullNumberPrefix: "R0", hullNumberStart: 8),

        U("virginia_ssn", "Virginia SSN 774", "美国", "2004–至今", UnitKind.Submarine, 270, 46, 0, .70, false, false, 0, L(("mk48_mod7", 24), ("harpoon_blk2", 8)), ["mk48_mod7", "harpoon_blk2"], "弗吉尼亚级攻击核潜艇；下潜状态只能由声纳建立航迹，默认装载 Mk 48 鱼雷与公开可见的反舰导弹能力。", "https://www.navy.mil/Resources/Fact-Files/Display-FactFiles/Article/2169558/attack-submarines-ssn/", 3, 2, radarBand: RadarBand.None, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 48, passiveSonarDetectionKm: 96, sonarSignatureScale: .55, hullNumberPrefix: "SSN-", hullNumberStart: 774, submergedDepthKm: .10),
        U("yasen_m", "Yasen-M / Project 885M", "俄罗斯", "2021–至今", UnitKind.Submarine, 285, 46, 0, .82, false, false, 0, L(("ugst", 24), ("3m54", 12), ("p800_oniks", 8)), ["ugst", "3m54", "p800_oniks"], "亚森-M 攻击核潜艇；水下接触、鱼雷与反舰巡航导弹均需先由自身或友军声纳建立航迹。", RosoboronexportSource, 3, 2, radarBand: RadarBand.None, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 46, passiveSonarDetectionKm: 92, sonarSignatureScale: .63, hullNumberPrefix: "K-", hullNumberStart: 560, submergedDepthKm: .11),
        U("type093a", "Type 093A Shang", "中国", "2010年代–至今", UnitKind.Submarine, 265, 45, 0, .88, false, false, 0, L(("yu6", 22), ("yj18", 10)), ["yu6", "yj18"], "093A 型攻击核潜艇的公开资料游戏化条目；下潜目标不产生常规雷达航迹，反潜交战依赖声纳。", ChinaNavalSource, 3, 2, radarBand: RadarBand.None, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 42, passiveSonarDetectionKm: 82, sonarSignatureScale: .68, hullNumberPrefix: "SSN-", hullNumberStart: 407, submergedDepthKm: .10)
    ];

    /// <summary>
    /// 预设以相对坐标描述，应用时会生成实际可编辑的地形/天气区。所有地形与天气仍可在
    /// 部署阶段继续叠加或清空；预设不会删除已部署单位。
    /// </summary>
    public static IReadOnlyList<BattlefieldPreset> BattlefieldPresets { get; } =
    [
        new BattlefieldPreset(
            "small_coast",
            "小型：首尔—京畿湾",
            200,
            140,
            "以 NASA SRTM 公开高程瓦片 N37E126 下采样的首尔—京畿湾实地起伏；西侧海湾与东部丘陵均参与雷达地平线、低空遮蔽和命中计算。",
            [
                new TerrainTemplate("北部林地", TerrainSurface.Forest, .60, .20, .18, .10, .70)
            ],
            [
                new WeatherTemplate("近海雨带", WeatherType.Rain, .25, .52, .18, .55)
            ],
            "seoul_gyeonggi"),
        new BattlefieldPreset(
            "medium_valley",
            "中型：朝鲜半岛中部东岸",
            300,
            180,
            "以 NASA SRTM 公开高程瓦片 N37E126/N37E127 下采样的连续实地高程。海岸、山脊与谷地全图每一点均有高程查询。",
            [
                new TerrainTemplate("中部林地", TerrainSurface.Forest, .54, .49, .23, .10, .78),
                new TerrainTemplate("北部林地", TerrainSurface.Forest, .72, .23, .17, .10, .70)
            ],
            [
                new WeatherTemplate("山谷浓雾", WeatherType.Fog, .45, .52, .17, .82),
                new WeatherTemplate("东部降雨", WeatherType.HeavyRain, .78, .48, .18, .62)
            ],
            "korean_east_coast"),
        new BattlefieldPreset(
            "large_theater",
            "大型：台湾海峡北段",
            500,
            240,
            "以 NASA SRTM 公开高程瓦片 N24E119/N24E120/N24E121 下采样的实地海峡—山地剖面；适合远程预警、反导与战略航空兵。",
            [
                new TerrainTemplate("东部山地林区", TerrainSurface.Forest, .76, .54, .22, .10, .82),
                new TerrainTemplate("南部林地", TerrainSurface.Forest, .58, .78, .17, .10, .70)
            ],
            [
                new WeatherTemplate("中央雷暴单体", WeatherType.Storm, .52, .46, .16, .78),
                new WeatherTemplate("东部降雪", WeatherType.Snow, .80, .30, .14, .58),
                new WeatherTemplate("西部海雾", WeatherType.Fog, .20, .56, .15, .68)
            ],
            "taiwan_strait"),
        new BattlefieldPreset(
            "large_korea_japan",
            "超大型：朝鲜半岛—日本海",
            1250,
            1000,
            "直接显示离线打包的 OpenTopoMap 地形底图；同一区域的公开 Terrarium 高程参与雷达地平线、低空遮蔽、搜索与命中计算。",
            [
                new TerrainTemplate("东部山地林区", TerrainSurface.Forest, .73, .47, .20, .10, .82),
                new TerrainTemplate("北部高地林区", TerrainSurface.Forest, .42, .21, .18, .10, .75)
            ],
            [
                new WeatherTemplate("日本海低压雨带", WeatherType.HeavyRain, .67, .42, .20, .68),
                new WeatherTemplate("北部山地积雪", WeatherType.Snow, .34, .20, .16, .60)
            ],
            "korea_japan_theater"),
        new BattlefieldPreset(
            "large_taiwan_south_china",
            "超大型：华南—台湾海峡",
            1100,
            760,
            "直接显示离线打包的 OpenTopoMap 地形底图；适合远程防空、反导、海峡方向航空兵和电子战设施的大范围部署。",
            [
                new TerrainTemplate("台湾山地林区", TerrainSurface.Forest, .73, .50, .18, .10, .86),
                new TerrainTemplate("华南丘陵林区", TerrainSurface.Forest, .27, .45, .18, .10, .72)
            ],
            [
                new WeatherTemplate("海峡季风雨带", WeatherType.HeavyRain, .51, .47, .19, .72),
                new WeatherTemplate("南部海雾", WeatherType.Fog, .48, .77, .16, .66)
            ],
            "taiwan_south_china_theater"),
        new BattlefieldPreset(
            "giant_east_asia_west_pacific",
            "巨型：东亚—西太平洋",
            3800,
            2600,
            "跨数千公里的公开地形底图与离线高程预设，用于远程预警、区域反导、战略轰炸机和洲际弹道导弹的完整战区推演。",
            [
                new TerrainTemplate("东北亚山地林区", TerrainSurface.Forest, .30, .24, .16, .10, .76),
                new TerrainTemplate("日本列岛林区", TerrainSurface.Forest, .74, .48, .16, .10, .80),
                new TerrainTemplate("华南山地林区", TerrainSurface.Forest, .22, .76, .15, .10, .70)
            ],
            [
                new WeatherTemplate("西太平洋台风区", WeatherType.Storm, .79, .67, .16, .86),
                new WeatherTemplate("黄海海雾", WeatherType.Fog, .48, .43, .14, .68),
                new WeatherTemplate("北部降雪", WeatherType.Snow, .31, .16, .16, .64)
            ],
            "east_asia_west_pacific"),
        new BattlefieldPreset(
            "russia_ukraine_theater",
            "战区：俄乌—黑海北部",
            1450,
            1080,
            "离线 1024×1024 数字高程战区；喀尔巴阡丘陵、第聂伯河谷、克里米亚与亚速海地形均进入雷达地平线、五线束遮蔽、近地反射和低空命中计算。",
            [
                new TerrainTemplate("西部林地", TerrainSurface.Forest, .19, .54, .18, .10, .72),
                new TerrainTemplate("南部沿岸林地", TerrainSurface.Forest, .64, .25, .16, .10, .58)
            ],
            [
                new WeatherTemplate("黑海海雾", WeatherType.Fog, .57, .13, .16, .70),
                new WeatherTemplate("第聂伯降雨", WeatherType.HeavyRain, .48, .49, .18, .62)
            ],
            "russia_ukraine_theater"),
        new BattlefieldPreset(
            "caucasus_mountains",
            "战区：高加索山脉",
            1350,
            850,
            "离线 1024×1024 数字高程战区；高加索主脊、山谷和黑海/里海低地按实际高程参与雷达地平线、地形遮蔽、反射杂波与飞行高度下限。",
            [
                new TerrainTemplate("西部山地林区", TerrainSurface.Forest, .24, .48, .19, .10, .82),
                new TerrainTemplate("东部山地林区", TerrainSurface.Forest, .70, .49, .18, .10, .68)
            ],
            [
                new WeatherTemplate("主脊风暴", WeatherType.Storm, .48, .50, .16, .78),
                new WeatherTemplate("黑海沿岸雾", WeatherType.Fog, .09, .35, .14, .64)
            ],
            "caucasus_mountains"),
        new BattlefieldPreset(
            "english_channel",
            "战区：英吉利海峡",
            950,
            520,
            "离线 1024×1024 数字高程战区；英格兰南岸、加来海峡、诺曼底丘陵与海峡水面纳入海上反射、低空遮蔽和雷达探测计算。",
            [
                new TerrainTemplate("英格兰南部林地", TerrainSurface.Forest, .29, .67, .16, .10, .65),
                new TerrainTemplate("法国北部林地", TerrainSurface.Forest, .70, .31, .16, .10, .62)
            ],
            [
                new WeatherTemplate("海峡海雾", WeatherType.Fog, .49, .48, .19, .78),
                new WeatherTemplate("西部雨带", WeatherType.Rain, .20, .52, .16, .60)
            ],
            "english_channel")
    ];

    private static readonly Dictionary<string, WeaponDefinition> WeaponById = Weapons.ToDictionary(weapon => weapon.Id, StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, UnitDefinition> UnitById = Units.ToDictionary(unit => unit.Id, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<WeaponDefinition> BallisticMissiles { get; } = Weapons.Where(weapon => weapon.Role == WeaponRole.Ballistic).ToArray();

    /// <summary>
    /// Deployment-catalogue view used by the game UI. Ballistic missiles remain a separate,
    /// target-designated deployment flow rather than a placeable launcher unit.
    /// </summary>
    public static IReadOnlyList<UnitDefinition> GetDeployableUnits(UnitKind? kind = null) => Units
        .Where(definition => definition.Kind != UnitKind.MrbmLauncher && (!kind.HasValue || definition.Kind == kind.Value))
        .OrderBy(definition => DisplayKind(definition.Kind))
        .ThenBy(definition => definition.Name)
        .ToArray();

    public static bool TryGetWeapon(string id, out WeaponDefinition weapon) => WeaponById.TryGetValue(id, out weapon!);
    public static bool TryGetUnit(string id, out UnitDefinition unit) => UnitById.TryGetValue(id, out unit!);
    public static WeaponDefinition GetWeapon(string id) => WeaponById[id];
    public static UnitDefinition GetUnit(string id) => UnitById[id];

    public static string DisplayKind(UnitKind kind) => kind switch
    {
        UnitKind.Headquarters => "核心 / 大本营",
        UnitKind.LongRangeSam => "远程防空",
        UnitKind.MediumRangeSam => "中程防空",
        UnitKind.ShortRangeSam => "近程防空",
        UnitKind.Radar => "预警雷达",
        UnitKind.ElectronicWarfare => "电子战设施",
        UnitKind.Spaag => "自行防空炮",
        UnitKind.Airport => "军用机场",
        UnitKind.Aircraft => "固定翼飞机",
        UnitKind.Helicopter => "直升机",
        UnitKind.Destroyer => "驱逐舰",
        UnitKind.Cruiser => "巡洋舰",
        UnitKind.AircraftCarrier => "航空母舰",
        UnitKind.Submarine => "潜艇",
        UnitKind.MrbmLauncher => "中程弹道导弹",
        _ => kind.ToString()
    };

    private static WeaponDefinition W(string id, string name, WeaponRole role, double range, double speed, double warhead, double pk, double cooldown, bool antiBallistic, string guidance, string source)
        => new(id, name, role, range, speed, warhead, pk, cooldown, antiBallistic, guidance, source);

    private static UnitDefinition U(string id, string name, string country, string service, UnitKind kind, double hp, double speed, double detection, double signature, bool rwr, bool ecm, int hardpoints, IReadOnlyList<LoadoutEntry> loadout, IReadOnlyList<string> compatible, string notes, string source, int autoEngagementChannels = 1, int autoMissilesPerTarget = 2, int radarTrackChannels = 0, double defaultAltitudeKm = 0, int defaultCountermeasureCount = 0, double electronicWarfareRadiusKm = 0, double electronicWarfareEffect = 0, RadarBand radarBand = RadarBand.None, RadarRecognitionCapability radarRecognition = RadarRecognitionCapability.Identify, double rwrDetectionKm = 0, IReadOnlyList<RadarBand>? rwrDetectableBands = null, RwrBearingResolution rwrBearingResolution = RwrBearingResolution.None, double rwrCoverageDegrees = 0, RwrEmitterRecognition rwrEmitterRecognition = RwrEmitterRecognition.None, double radarAzimuthDegrees = 0, double radarRotationPeriodSeconds = 0, double radarBeamWidthDegrees = 0, SonarMode sonarMode = SonarMode.None, double activeSonarDetectionKm = 0, double passiveSonarDetectionKm = 0, double sonarSignatureScale = 1, string? hullNumberPrefix = null, int hullNumberStart = 1, double submergedDepthKm = 0)
        => new(id, name, country, service, kind, hp, speed, detection, signature, rwr, ecm, hardpoints, loadout, compatible, notes, source, autoEngagementChannels, autoMissilesPerTarget, radarTrackChannels, defaultAltitudeKm, defaultCountermeasureCount, electronicWarfareRadiusKm, electronicWarfareEffect, radarBand, radarRecognition, rwrDetectionKm, rwrDetectableBands, rwrBearingResolution, rwrCoverageDegrees, rwrEmitterRecognition, radarAzimuthDegrees, radarRotationPeriodSeconds, radarBeamWidthDegrees, sonarMode, activeSonarDetectionKm, passiveSonarDetectionKm, sonarSignatureScale, hullNumberPrefix, hullNumberStart, submergedDepthKm);

    private static LoadoutEntry[] L(params (string Id, int Count)[] entries)
        => entries.Select(entry => new LoadoutEntry(entry.Id, entry.Count)).ToArray();
}
