namespace StrategicAirDefenseSandbox;

/// <summary>
/// 初始公开资料目录。它以型号公开的长度、射程、速度、载荷和服役期资料为参照；
/// 为了让战略地图在合理时间内运行，命中率、生命值和传感器效果是明确标出的游戏尺度参数。
/// </summary>
public static class DataCatalog
{
    public const string CatalogNotice = "本目录使用公开资料建立初始参数。不同批次、出口型和软件升级会改变真实能力；保密数据未被推断。射程/速度、交战通道、雷达跟踪数、高度、电子战与干扰弹效果用于游戏内可见模拟，命中率与伤害是基于公开因素的透明游戏模型，不是作战预测。";
    public const string PershingIiOperationalRangeSource = "https://hansard.parliament.uk/Commons/1983-05-05/debates/507a4368-667b-45f9-9da6-040138819910/PershingIi";
    public const string C130j30PublishedSpecificationsSourceUrl = "https://www.130aw.ang.af.mil/Portals/28/August%202024%20C-130J%20Fast%20Facts%20.pdf?ver=M9Ln0S_U1fjQEdCEGUperg%3D%3D";
    public const string Ch47fPublishedSpecificationsSourceUrl = "https://www.army.mil/article/137584/CH_47_CHINOOK_HELICOPTER/";
    private const string Ch47fArmyAviationManualSourceUrl = "https://rdl.train.army.mil/catalog-ws/view/100.ATSC/6896A0EF-5829-402C-A74D-4A2077812A09-1438345011901/fm3_04.pdf";
    private const string Ch47fEngineSourceUrl = "https://www.army.mil/article/199450/army_depot_honeywell_complete_1000_ch_47_engines";
    internal const double Ch47fPublishedEmptyMassKg = 24_578.0 * 0.45359237;
    internal const double Ch47fPublishedMaximumGrossMassKg = 50_000.0 * 0.45359237;
    internal const double Ch47fPublishedIntraTheaterPayloadKg = 16_000.0 * 0.45359237;
    internal const double Ch47fPublishedMainRotorDiameterM = 60.0 * 0.3048;

    private const string PatriotSource = "https://www.rtx.com/raytheon/what-we-do/integrated-air-and-missile-defense/patriot";
    private const string Mim104cMassSource = "https://asc.army.mil/docs/wsh2/1994-wsh.pdf";
    private const string PatriotRadarSource = "https://rdl.train.army.mil/catalog-ws/view/100.ATSC/506E5C6C-8213-41AC-8CC5-7E79A1DBB949-1396546559704/fm3_27.pdf";
    private const string Mep806bSource = "https://static.e-publishing.af.mil/production/1/af_a3_5/publication/afh10-222v2/afh10-222v2.pdf";
    private const string Aim120MassSource = "https://www.navair.navy.mil/product/AMRAAM";
    private const string Aim7MassSource = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104575/aim-7-sparrow/";
    private const string Aim54cMassSource = "https://www.navair.navy.mil/node/12701";
    private const string Aim9FamilyMassSource = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104557/aim-9-sidewinder/";
    private const string Aim120MotorArchitectureSource = "https://www.acc.af.mil/Portals/92/Docs/Fact%20Sheets%20-%202020%20Update/Facts%20Sheets%202022%20Final/AIM-120_final.pdf";
    private const string Aim7fMotorArchitectureSource = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104575/aim-7-sparrow/";
    private const string MeteorMotorArchitectureSource = "https://www.mbda-systems.com/products/air-dominance/meteor";
    private const string Aim9xMassSource = "https://www.navair.navy.mil/product/AIM-9X-Sidewinder";
    private const string Aim9xMotorArchitectureSource = "https://www.navair.navy.mil/product/AIM-9X-Sidewinder";
    private const string RvvAeMotorArchitectureSource = "https://roe.ru/pdfs/pdf_4709.pdf";
    private const string MicaMotorArchitectureSource = "https://www.mbda-systems.com/sites/mbda/files/2024-07/2022%20MICA%20datasheet.pdf";
    private const string MicaMassSource = "https://www.mbda-systems.com/products/air-dominance/mica-family/mica";
    private const double Aim7FamilyApproximateLaunchMassKg = 500.0 * 0.45359237;
    private const double Aim9FamilyApproximateLaunchMassKg = 190.0 * 0.45359237;
    private const double Aim120cC4PublishedLaunchMassKg = 348.0 * 0.45359237;
    private const double Aim120dPublishedLaunchMassKg = 358.0 * 0.45359237;
    private const double Mim104cPublishedLaunchMassKg = 2000.0 * 0.45359237;
    private const string Agm88MassSource = "https://www.govinfo.gov/content/pkg/GOVPUB-D301-PURL-LPS104451/pdf/GOVPUB-D301-PURL-LPS104451.pdf";
    private const string Agm65FactSheetSource = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104577/agm-65-maverick/";
    private const string Gbu38JdamFactSheetSource = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104572/joint-direct-attack-munition-gbu-313238/";
    private const string Gbu54JdamSource = "https://www.af.mil/News/Article-Display/Article/115416/airmen-make-impact-with-first-gbu-54-combat-drop-in-afghanistan/";
    private const double Agm65PublishedMediumAltitudeRangeKm = 13.0 * 1.852;
    private const string Pgu28MassSource = "https://media.defense.gov/2020/Jul/14/2002456822/-1/-1/0/JAX-FEIS-OEIS-VOL2-APPENDICES.PDF";
    // Lockheed Martin 的公开试验稿明确说明 PAC-3 MSE 从 M903 Patriot launching station 发射；
    // 因此目录不再把现代 PAC-3 发射架错标为早期 M901。
    private const string PatriotM903Source = "https://news.lockheedmartin.com/2023-05-11-lockheed-martins-pac-3-mse-interceptor-launched-from-german-patriot-launcher";
    private const string ThaadSource = "https://www.lockheedmartin.com/en-us/products/thaad.html";
    // 美国陆军公开 FM 3-01 将 THAAD 连明确列为：1 部 AN/TPY-2、6 辆发射车（每车
    // 最多 8 枚）、C2/通信与 battery support center。该来源足以支持下面的车辆级
    // 展开数量；未公开的具体线缆/发电/冷却车辆数不会被伪造成固定编制。
    private const string ThaadBatteryCompositionSource = "https://rdl.train.army.mil/catalog-ws/view/100.ATSC/C01CC9C1-DA1C-4D5E-A6EB-5FCFAE218DCD-1398170439966/fm3_01.pdf";
    private const string NasamsSource = "https://www.kongsberg.com/globalassets/kongsberg/1.-what-we-do/1.-defence-and-security/intergrated-air-and-missile-defence/nasams-air-defence-system/nasams_brochure_2026.pdf";
    private const string SentinelRadarSource = "https://www.rtx.com/raytheon/what-we-do/land/sentinel-radar";
    private const string NasamsLauncherSource = "https://www.kongsberg.com/kda/what-we-do/defence-and-security/integrated-air-and-missile-defence/nasams-air-defence-system/nasams-multi-missile-launcher/";
    private const string EurofighterSource = "https://www.eurofighter.com/the-aircraft/on-mission";
    private const string MissileThreatSource = "https://missilethreat.csis.org/";
    private const string Z10meSource = "https://www.mod.gov.cn/gfbw/wzll/kj/4829051_3.html";
    private const string Mi28nmSource = "https://rostec.ru/media/news/rostekh-razrabotal-noveyshiy-dvigatel-dlya-vertoleta-nochnoy-okhotnik/";
    private const string MbdaSource = "https://www.mbda-systems.com/";
    private const string RosoboronexportSource = "https://roe.ru/eng/catalog/air-defense-systems/";
    private const string PantsirS1TrackingSource = "https://roe.ru/pdfs/pdf_5558.pdf";
    private const string MiG29FamilySource = "https://odin.t2com.army.mil/WEG/Asset/8e5ee70c6f22f4df21b8514ebc3a68e9";
    private const string MiG21FamilySource = "https://odin.t2com.army.mil/WEG/Asset/MiG-21_(Fishbed)_Russian_Fighter_Aircraft";
    private const string R73eFactSheetSource = "https://roe.ru/pdfs/pdf_287.pdf";
    private const string Kh58UshkeFactSheetSource = "https://roe.ru/pdfs/pdf_2029.pdf";
    private const string Mi24pArmamentSource = "https://odin.t2com.army.mil/WEG/Asset/Mi-24_%28Hind%29_Russian_Attack_Helicopter";
    private const string Mi24pRotorSource = "https://www.airandspaceforces.com/app/uploads/1990/03/March1990.pdf";
    private const string RosoboronexportProductionSource = "https://www.roe.ru/zh/production/";
    // Rosoboronexport/Rostec 公开说明 Repellent-Patrol 是 20 km 级反无人机系统，
    // 压制的是无人机命令/遥测与导航，而不是通用军级战术数据链。
    private const string RepellentPatrolSource = "https://www.rostec.ru/en/media/news/rosoboronexport-to-present-a-new-integrated-counter-uav-system-at-idex-2021/";
    // 以下 ROE 官方新闻稿只证明公开展示、出口推广的型号与武器类别；游戏中的命中率、
    // 挂点数量、航程和火控数仍受 CatalogNotice 所述透明游戏尺度约束。
    private const string RoeDubai2023Source = "https://roe.ru/upload/pdf/11389_post.pdf";
    private const string RoeDubai2025Source = "https://roe.ru/upload/pdf/48231_post.pdf";
    private const string Mi35MSource = "https://roe.ru/pdfs/pdf_4678.pdf";
    internal const string Mi35MTechnicalSource = "https://generalequipment.info/FULL%20INFORMATION.pdf";
    internal const string Mi35MSerbianMoDSource = "https://www.mod.gov.rs/lat/22602/podeselon-helikopterskih-jedinica";
    // Mi-35M specification brochure authored by Russian Helicopters JSC; the public copy is re-hosted on Scribd.
    private const string Mi35MBrochureSource = "https://pt.scribd.com/document/676187468/Mi-35M-eng";
    internal const string Mi35MPublicSourceR608 = Mi35MSource + "; " + Mi35MTechnicalSource;
    internal const string Mi35MReferenceSourceR608 = Mi35MBrochureSource + "; " + Mi35MSource;
    private const string Ka52Source = "https://roe.ru/pdfs/pdf_4679.pdf";
    internal const double Ka52PublishedMaximumTakeoffMassKg = 10_800.0;
    internal const string Ka52DataStatusBeforeR605 = "Rosoboronexport publishes Ka-52 main rotor diameter 14.5 m and VK-2500 or VK-2500P takeoff power 2x2,400 hp; rotor useful-power fraction, ISA power lapse, reference mass and full flight envelope remain estimates or unknown";
    internal const string Ka52ReferenceConditionsBeforeR605 = "Rosoboronexport Ka-52 product data: normal takeoff weight 10,400 kg, max takeoff weight 10,800 kg, max payload 2,500 kg, max speed 300 km/h, max climb 16 m/s, service ceiling 5,500 m, hovering ceiling 4,000 m, main rotor diameter 14.5 m, VK-2500 or VK-2500P engines at 2x2,400 hp takeoff rating. The current catalog profile does not establish a measured loaded mass or propulsive/induced-power split; 0.65 useful-induced-power fraction and linear ISA-density power lapse are explicit estimates. The high-altitude fixed-step regression is a synthetic stress condition above the published service ceiling, not an operational-envelope calibration.";
    internal const string Ka52DataStatusR605 = "Rosoboronexport publishes Ka-52 main rotor diameter 14.5 m, VK-2500 or VK-2500P takeoff power 2x2,400 hp, and 10,800 kg maximum takeoff mass; only the published maximum gross mass cap is source-backed, while rotor useful-power fraction, ISA power lapse, reference mass, fuel capacity and full flight envelope remain estimates or unknown";
    internal const string Ka52ReferenceConditionsR605 = "Rosoboronexport Ka-52 product data: normal takeoff weight 10,400 kg, max takeoff weight 10,800 kg, max payload 2,500 kg, max speed 300 km/h, max climb 16 m/s, service ceiling 5,500 m, hovering ceiling 4,000 m, main rotor diameter 14.5 m, VK-2500 or VK-2500P engines at 2x2,400 hp takeoff rating. The published 10,800-kg maximum is wired only to AircraftConfig.MaximumTakeoffMassKg as a gross-mass cap; normal takeoff weight is not substituted for the estimated reference/empty mass. This source does not establish a measured loaded mass, configuration-specific fuel, all weapon-store masses, or the propulsive/induced-power split; 0.65 useful-induced-power fraction and linear ISA-density power lapse remain explicit estimates. The high-altitude fixed-step regression is a synthetic stress condition above the published service ceiling, not an operational-envelope calibration.";
    internal const double Ah64dPublishedMaximumGrossWeightPounds = 20_260.0;
    internal const double Ah64dPublishedMaximumGrossWeightKg = Ah64dPublishedMaximumGrossWeightPounds * 0.45359237;
    internal const string Ah64dDataStatusBeforeR606 = "U.S. Army publishes AH-64D/E rotor diameter and the T700-GE-701C/D engine power band; the 1,900-shp lower engine rating is used as an explicit source-bounded case. Reference mass, fuel, useful rotor-power fraction, altitude lapse and complete flight envelope remain estimates or unknown";
    internal const string Ah64dReferenceConditionsBeforeR606 = "U.S. Army AH-64D/E comparison: AH-64D combat-mission maximum speed 145 kt = 268.54 km/h; maximum gross weight 20,260 lb. The source does not give the maximum-speed point's altitude, temperature, test mass, stores or power setting. Maximum gross weight is not used as empty/reference mass. No altitude-specific PublicSpeedEnvelope point is inferred; calibration=NOT_PERFORMED. Supplementary public rotor sources: U.S. Army FM 3-04 gives a 48–49-ft AH-64D/E main-rotor diameter; this model uses the 48-ft published endpoint and derives circular disk area. U.S. Army reports T700-GE-701C/D output as 1,900/2,000 hp; the generic AH-64D catalog does not identify engine subvariant, so it uses the lower 1,900-shp-per-engine case (2 engines) rather than asserting a particular installation. A 0.65 useful-induced-power fraction and linear ISA-density power lapse are explicit estimates. Induced-power limiting uses actuator-disk momentum theory with forward flow normal to the disk; no matching hover-ceiling/performance chart is used to claim calibration.";
    internal const string Ah64dDataStatusR606 = "U.S. Army publishes AH-64D-specific 20,260-lb maximum gross weight plus AH-64D/E rotor diameter and T700-GE-701C/D power band; the exact SI conversion is used only as the existing maximum gross-mass cap. The 1,900-shp lower engine rating remains an explicit source-bounded case. Reference mass, fuel, useful rotor-power fraction, altitude lapse and complete flight envelope remain estimates or unknown";
    internal const string Ah64dReferenceConditionsR606 = "U.S. Army AH-64D/E comparison: AH-64D combat-mission maximum speed 145 kt = 268.54 km/h and AH-64D maximum gross weight 20,260 lb = 9,189.7814162 kg using 0.45359237 kg/lb. The gross-weight value is applied only to AircraftConfig.MaximumTakeoffMassKg as a gross-mass cap, not as empty or reference mass. The source does not give the maximum-speed point's altitude, temperature, test mass, stores or power setting. No altitude-specific PublicSpeedEnvelope point is inferred; calibration=NOT_PERFORMED. Supplementary public rotor sources: U.S. Army FM 3-04 gives a 48–49-ft AH-64D/E main-rotor diameter; this model uses the 48-ft published endpoint and derives circular disk area. U.S. Army reports T700-GE-701C/D output as 1,900/2,000 hp; the generic AH-64D catalog does not identify engine subvariant, so it uses the lower 1,900-shp-per-engine case (2 engines) rather than asserting a particular installation. A 0.65 useful-induced-power fraction and linear ISA-density power lapse are explicit estimates. Induced-power limiting uses actuator-disk momentum theory with forward flow normal to the disk; no matching hover-ceiling/performance chart is used to claim calibration.";
    internal const double Mi35MPublishedMaximumTakeoffMassKg = 11_500.0;
    internal const double Mi35MPublishedMaximumSpeedKph = 315.0;
    internal const double Mi35MPublishedEmptyMassKg = 8_360.0;
    // These generic Mi-35M profile estimates were initialized from the former 300-km/h
    // fallback. Keep them independent of the published maximum-speed bound so a catalog
    // source correction cannot silently alter mass, planform, fuel, or thrust estimates.
    internal const double Mi35MReferenceMassEstimateBeforeR610Kg = 5_000.0;
    internal const double Mi35MFuelCapacityEstimateKg = 1_200.0;
    internal const double Mi35MWingAreaEstimateM2 = 18.0;
    internal const double Mi35MMilitaryThrustEstimateNewton = 28_439.285;
    internal const string Mi35MUnitNotesBeforeR608 = "公开技术说明给出最大速度 300 km/h，并说明 OPS-24N 是电视/热像光电观瞄与激光测距系统；装甲目标识别约 5–6 km（日间）、3.5–4 km（夜间），测距工作区间 0.3–6.0 km。资料注明具体配置可随合同变化；6 km 是日间公开上界，游戏仍按目标尺度、天气和地形衰减，不将它伪装成主动雷达。";
    internal const string Mi35MUnitNotesR608 = "Rosoboronexport Mi-35M 产品表列最大速度 315 km/h；较早的初步技术说明列 300 km/h，具体构型与测量条件未明，差异保留。该说明将 OPS-24N 描述为电视/热像被动光电瞄准与激光测距系统；装甲目标识别约 5–6 km（日间）、3.5–4 km（夜间），测距区间 0.3–6.0 km。6 km 仅作公开日间上界，游戏仍按目标尺度、天气和地形衰减，不把它伪装成主动雷达。";
    internal const string Mi35MDataStatusBeforeR607 = "The Russian Helicopters Mi-35M brochure lists a 17.3-m main rotor and twin VK-2500-02 engines rated 2,200 hp each at takeoff. Rosoboronexport separately confirms the Mi-35M powerplant family as VK-2500. The manufacturer brochure is publicly mirrored on Scribd; its revision/configuration could not be independently verified. Rotor useful-power fraction, ISA power lapse, reference mass and complete flight envelope remain estimated or unknown";
    internal const string Mi35MReferenceConditionsBeforeR607 = "Russian Helicopters Mi-35M brochure: 17.3-m main rotor; 2x VK-2500-02 at 2,200 hp takeoff; normal/max takeoff mass 10,900/11,500 kg; service ceiling 5,400 m and hover ceiling 2,880 m. Rosoboronexport's Mi-35M sheet lists the VK-2500 family, 11,500-kg max takeoff mass, 5,700-m service ceiling and 3,100-m hover ceiling; the ceiling figures differ and are not used as a fitted envelope. Gross weights do not replace generic simulation reference mass. The existing shared power-limiter uses one main rotor disk (not the tail rotor), an estimated 0.65 useful induced-power fraction and an estimated linear ISA-density power lapse. The 10-km fixed-step scenario is a synthetic stress input above both brochures' published service ceilings, not an operational flight point or calibration.";
    internal const string Mi35MDataStatusR607 = "Rosoboronexport's Mi-35M product sheet lists an 11,500-kg maximum takeoff mass and confirms the VK-2500 powerplant family; the public mass is applied only to the existing AircraftConfig.MaximumTakeoffMassKg cap. The 17.3-m rotor and two VK-2500-02 2,200-hp takeoff engines are from a publicly mirrored manufacturer brochure whose revision/configuration could not be independently verified. Rotor useful-power fraction, ISA power lapse, reference mass and complete flight envelope remain estimated or unknown";
    internal const string Mi35MReferenceConditionsR607 = "Rosoboronexport Mi-35M product sheet: 11,500 kg maximum takeoff mass, 2,400-kg maximum external payload, 315-km/h maximum speed, 260-km/h cruise, 5,700-m service ceiling, 3,100-m hovering ceiling and VK-2500 powerplant. The 11,500-kg maximum takeoff mass is wired only to AircraftConfig.MaximumTakeoffMassKg as a gross-mass cap; it does not replace the estimated reference/empty mass or represent a matched flight-test condition. The product sheet's 315-km/h maximum speed is retained as a discrepancy with the current 300-km/h preliminary brochure value and is not applied as a fitted speed point. The manufacturer's brochure is publicly mirrored and lists a 17.3-m main rotor, two VK-2500-02 engines at 2,200 hp takeoff each, normal/max takeoff masses 10,900/11,500 kg, 5,400-m service ceiling and 2,880-m hover ceiling; its revision/configuration could not be independently verified. Ceiling differences are preserved and are not used as a fitted envelope. Rotor disk/power profile remains source-bounded only; rotor useful-power fraction, ISA power lapse, reference mass, fuel capacity, load/store mass coverage and complete flight envelope remain estimates or unknown. The 10-km fixed-step scenario is a synthetic stress input above both published service ceilings, not an operational flight point or calibration.";
    internal const string Mi35MDataStatusR608 = "Rosoboronexport's Mi-35M product sheet publishes an 11,500-kg maximum takeoff mass and 315-km/h maximum speed; the public takeoff mass feeds only the existing gross-mass cap, and the unconditioned maximum speed feeds the base UnitDefinition.MaxSpeedKph bound. The product sheet does not state the maximum-speed test altitude, mass, stores, temperature or measurement condition. An older preliminary technical description lists 300 km/h; that source/configuration discrepancy remains explicit. Rotor useful-power fraction, ISA power lapse, reference mass and complete flight envelope remain estimated or unknown";
    internal const string Mi35MReferenceConditionsR608 = "Rosoboronexport Mi-35M product sheet: maximum speed 315 km/h, cruise 260 km/h, maximum takeoff mass 11,500 kg and external payload 2,400 kg. Only the unconditioned 315-km/h maximum is used as the base UnitDefinition.MaxSpeedKph fallback bound; the sheet does not state the point's altitude, test mass, stores, temperature or measurement conditions, so it is not a matched flight-test result or altitude-envelope point. The older preliminary technical description lists 300 km/h; the configuration/condition discrepancy is retained rather than silently merged. The 11,500-kg value remains only the existing AircraftConfig.MaximumTakeoffMassKg gross-mass cap. The manufacturer's brochure's 17.3-m rotor and two VK-2500-02 engines at 2,200 hp takeoff each have unverified revision/configuration; 5,400/2,880-m brochure ceilings differ from the product sheet's 5,700/3,100-m values. No ceiling or speed endpoint is used to fit performance. Rotor useful-power fraction, ISA power lapse, reference/empty mass, fuel capacity, unquantified store mass, rotor RPM/inertia, profile/gearbox/thermal limits, ground effect and complete loaded-mass flight envelope remain estimates or unknown.";
    internal const string Mi35MUnitNotesR610 = "Rosoboronexport's Mi-35M product sheet lists a 315-km/h maximum; the preliminary technical description lists 300 km/h, while Serbia's Ministry of Defence lists 305 km/h for the grouped HB-47M/HB-47P (Mi-35M/35P) entry. Exact variant, configuration and test conditions are not reconciled, so the 315-km/h catalog bound is unchanged and none of these values is treated as a matched flight-test point. OPS-24N is a passive TV/thermal sight and laser rangefinder, not an active search radar; the preliminary description reports 5–6 km daytime and 3–4 km nighttime armored-target detection and 0.3–6.0 km laser ranging. The 6-km daytime value is only a published upper bound; game detection still depends on target scale, weather and terrain.";
    internal const string Mi35MDataStatusR610 = "A publicly mirrored preliminary Mi-35M technical description reports 8,360-kg empty helicopter weight, 10,900-kg normal takeoff weight and 11,500-kg maximum takeoff weight; the existing aircraft mass baseline now uses only the source-reported empty-weight figure. The document says its information is incomplete and may be clarified or supplemented during contract preparation, so the exact configuration and empty-weight convention remain unverified. Rosoboronexport separately publishes the 11,500-kg gross-mass cap. Rotor useful-power fraction, ISA power lapse, fuel/store mass coverage and complete loaded-mass flight envelope remain estimates or unknown";
    internal const string Mi35MReferenceConditionsR610 = "Preliminary Mi-35M technical description, page 7, reports empty helicopter weight 8,360 kg, normal takeoff weight 10,900 kg, maximum takeoff weight 11,500 kg, maximum combat payload 1,625 kg, 17.3-m main rotor, two VK-2500-02 engines at 2,200 hp takeoff each, maximum speed 300 km/h, 5,400-m service ceiling, 3,470-m out-of-ground-effect hovering ceiling, 460-km practical range and up-to-971-km ferry range. The existing AircraftConfig.ReferenceMassKg now uses the document's 8,360-kg empty-weight report as its baseline; the document explicitly says its information is preliminary/incomplete and subject to contract-stage clarification, so the exact customer configuration and empty-weight convention are unverified. Rosoboronexport separately lists 11,500-kg maximum takeoff mass, 315-km/h maximum speed, 260-km/h cruise, 5,700-m service ceiling and 3,100-m hovering ceiling. The 11,500-kg gross value remains only the existing AircraftConfig.MaximumTakeoffMassKg cap. Serbia's Ministry of Defence groups HB-47M/HB-47P (Mi-35M/35P) and lists 305 km/h maximum speed, 5,400-m dynamic ceiling and 460-km range without speed-test conditions; this does not resolve the 300/305/315-km/h discrepancy for the generic Mi-35M, and none of those speed figures is a matched flight-test point. A separate Russian Helicopters brochure mirror lists 5,400/2,880-m service/hover ceilings, but its revision/configuration remains unverified. No speed or ceiling endpoint is used to fit the flight model. Rotor disk/power profile remains source-bounded only; rotor useful-power fraction, ISA power lapse, fuel/loadout mass coverage, rotor RPM/inertia, profile/gearbox/thermal limits, ground effect and complete loaded-mass flight envelope remain estimates or unknown.";
    private const string Ka31Source = "https://roe.ru/pdfs/pdf_4686.pdf";
    private const string RoeAeroIndia2025Source = "https://roe.ru/upload/pdf/41765_post.pdf";
    private const string RoeIndoDefense2025Source = "https://roe.ru/upload/pdf/47003_post.pdf";
    private const string RoeEdex2025Source = "https://roe.ru/upload/pdf/48474_post.pdf";
    private const string GibkaSSource = "https://roe.ru/pdfs/pdf_6304.pdf";
    private const string IglaSSource = "https://roe.ru/pdfs/pdf_6306.pdf";
    // ROE 产品页确认 Gibka-S/Igla-S；Rostec 的公开技术介绍给出 9A332 的 4+4 装载、
    // 9S937 对最多 6 辆战车的控制，以及 8/17 km 运动/静止通信范围。该条目明确采用
    // 静止展开情景，绝不把该公开上限写成所有部队永久固定的唯一编制。
    private const string GibkaSCompositionSource = "https://rostec.ru/media/news/zalpom-iz-pzrk-kompleksy-dzhigit-i-gibka-s/";
    private const string BukM2Source = "https://roe.ru/pdfs/pdf_6284.pdf";
    // ROE 对 Viking（Buk-M3 型出口系统）公开给出 65 km 射程、每辆自行发射安装可
    // 同时射击 6 个目标，以及两辆战斗单元合计 18 枚待发弹。它没有在该新闻稿中给出
    // 一个固定的独立指挥车/搜索雷达/运输装填车数量，因此该型号的编组不能反向臆造。
    private const string VikingSource = "https://roe.ru/pdfs/pdf_5600.pdf";
    // ROE 公开确认 S-350E 的出口展示；以下美国陆军公开装备资料页用于核对可公开
    // 看到的 50K6/50N6/50P6 车辆分工和可变发射车数量，不把合同级编制当成通用事实。
    private const string S350CompositionSource = "https://odin.t2com.army.mil/WEG/Asset/a1be83e6c07352ec9e06dc4932f986df";
    private const string UscgSource = "https://www.af.mil/About-Us/Fact-Sheets/";
    private const string MinutemanIiiSource = "https://www.afgsc.af.mil/About/Fact-Sheets/Display/Article/630719/lgm-30g-minuteman-iii/";
    private const string TridentIiD5Source = "https://www.navy.mil/Resources/Fact-Files/Display-FactFiles/Article/2169285/trident-ii-d5-missile/trident-ii-d5-missile/";
    private const string DiaChinaMilitaryPower2019Source = "https://www.dia.mil/Portals/110/Images/News/Military_Powers_Publications/China_Military_Power.pdf";
    private const string Df26Source = DiaChinaMilitaryPower2019Source;
    private const string Df31Source = DiaChinaMilitaryPower2019Source;
    private const string DodChinaMilitaryPower2020Source = "https://media.defense.gov/2020/Sep/01/2002488689/-1/-1/1/2020-DOD-CHINA-MILITARY-POWER-REPORT-FINAL.PDF";
    private const string DodChinaMilitaryPower2024Source = "https://media.defense.gov/2024/Dec/18/2003615520/-1/-1/0/MILITARY-AND-SECURITY-DEVELOPMENTS-INVOLVING-THE-PEOPLES-REPUBLIC-OF-%20CHINA-2024.PDF";
    private const string Df41RangeSource = DodChinaMilitaryPower2020Source;
    private const string Df41ArchitectureSource = DodChinaMilitaryPower2024Source;
    private const string F15EagleFactSheetSource = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104501/f-15-eagle/";
    internal const string F15EStrikeEagleFactSheetSource = "https://www.af.mil/News/Article/104499/f-15e-strike-eagle/";
    private const string F16FightingFalconFactSheetSource = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104505/f-16-fighting-falcon/";
    private const string Fps117Source = "https://www.lockheedmartin.com/en-us/products/ground-based-air-surveillance-radars/fps-117.html";
    private const string Tpy4Source = "https://news.lockheedmartin.com/2021-09-13-TPY-4-Radar-Earns-Official-US-Government-Designation-Setting-New-Standard-in-Airspace-Threat-Detection";
    private const string AegisSource = "https://www.mda.mil/system/aegis_bmd.html";
    private const string ArrowSource = "https://www.iai.co.il/product/arrow-3/";
    private const string GreenPineSource = "https://www.iai.co.il/product/elm-2080c/";
    private const string KoralSource = "https://www.aselsan.com/en/defence/product/312/koral-land-based-transportable-electronic-support-electronic-attack-system";
    private const string ElectronicWarfareSource = "https://roe.ru/eng/catalog/special-equipment/electronic-warfare/";
    // S-500 的公开组成资料仍不完整。本目录只据公开可确认的指挥、雷达、77P6
    // 发射车和拦截弹型号拆分可见节点；未公开的后勤数量、波形和交战算法不推断。
    private const string S500ComponentsSource = "https://rmfkb.cq.gov.cn/rfzs/jstd/202109/t20210901_9647550_wap.html";
    private const string R934BSource = "https://roe.ru/pdfs/pdf_7364.pdf";
    private const string Ea6BSource = "https://www.history.navy.mil/content/history/museums/nnam/explore/collections/aircraft/e/ea-6b-prowler0.html";
    private const string Ea37BSource = "https://www.acc.af.mil/Portals/92/Docs/Fact%20Sheets%20-%202020%20Update/Facts%20Sheets%20-%202023%20Update/EA-37B%20Compass%20Call_NOV%202023.pdf?ver=4tdcNFx2xoqeNkUoGFg-qQ%3D%3D";
    private const string GmdSource = "https://www.mda.mil/system/gmd.html";
    private const string B52Source = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104465/b-52h-stratofortress/";
    private const string Agm86Source = "https://www.afnwc.af.mil/About-Us/Fact-Sheets/Article/2060308/agm-86b-missiles/";
    internal const double Agm86PublishedFamilyMassPounds = 3_150.0;
    internal const double Agm86PublishedFamilyMassKg = Agm86PublishedFamilyMassPounds * PoundsToKilograms;
    internal const double B52HPublishedFuelCapacityPounds = 312_197.0;
    internal const double B52HPublishedFuelCapacityKg = B52HPublishedFuelCapacityPounds * PoundsToKilograms;
    internal const int B1BPublishedEngineCount = 4;
    internal const double B1BPublishedAfterburnerThrustLowerBoundPoundsForcePerEngine = 30_000.0;
    internal const double B1BPublishedAfterburnerThrustLowerBoundNewton = B1BPublishedEngineCount
        * B1BPublishedAfterburnerThrustLowerBoundPoundsForcePerEngine * 4.4482216152605;
    internal const string B1BDataStatusBeforeR600 = "Approximate weight, MTOW, fuel and afterburning thrust published; area is an estimate for variable-sweep configuration";
    internal const string B1BReferenceConditionsBeforeR600 = "USAF B-1B: 86,183-kg weight, 216,634-kg MTOW, 120,326-kg fuel, 4x30,000-lbf-plus afterburning engines; wing sweep changes planform.";
    internal const string B1BDataStatusR600 = "USAF AFGSC publishes approximate weight, MTOW and fuel plus an afterburner thrust lower bound (>30,000 lbf per F101-GE-102 engine); the model uses the exact-converted lower-bound proxy, not a measured maximum. Military thrust, exact rated thrust above the bound, wing area, installed-thrust lapse and aerodynamic coefficients remain estimated or unmodeled";
    internal const string B1BReferenceConditionsR600 = "USAF AFGSC B-1B: approximately 86,183-kg weight, 216,634-kg MTOW, 120,326-kg fuel; four F101-GE-102 engines each produce 30,000-plus lbf with afterburner. The source gives no exact thrust above that lower bound, no dry/military rating, and no thrust measurement altitude, airspeed, installation or rating procedure. The model retains estimated 355,000-N military thrust and uses 4 x 30,000 lbf x 4.4482216152605 as a conservative afterburner lower-bound proxy; this is not the actual maximum rating or a matched flight-performance point. Wing area/aerodynamic coefficients remain estimated; variable wing sweep is not modeled.";
    internal const double B52HPublishedMaximumTakeoffMassPounds = 488_000.0;
    internal const double B52HPublishedMaximumTakeoffMassKg = B52HPublishedMaximumTakeoffMassPounds * PoundsToKilograms;
    internal const double B52HPublishedMaximumSpeedMph = 650.0;
    internal const double B52HPublishedMaximumSpeedKph = B52HPublishedMaximumSpeedMph * 1.609344;
    internal const double B52HPublishedWingAreaSquareFeet = 4_000.0;
    internal const double B52HPublishedWingAreaM2 = B52HPublishedWingAreaSquareFeet * 0.09290304;
    internal const int B52HPublishedEngineCount = 8;
    internal const double B52HPublishedMaximumThrustPoundsForcePerEngine = 17_000.0;
    internal const double B52HPublishedMilitaryThrustPoundsForcePerEngine = 16_500.0;
    internal const double B52HPublishedNormalThrustPoundsForcePerEngine = 14_500.0;
    internal const double B52HPublishedMaximumThrustNewton = B52HPublishedEngineCount
        * B52HPublishedMaximumThrustPoundsForcePerEngine * 4.448221615;
    internal const double B52HPublishedMilitaryThrustNewton = B52HPublishedEngineCount
        * B52HPublishedMilitaryThrustPoundsForcePerEngine * 4.448221615;
    internal const double B52HPublishedNormalThrustNewton = B52HPublishedEngineCount
        * B52HPublishedNormalThrustPoundsForcePerEngine * 4.448221615;
    internal const string B52HDataStatusR381 = "USAF-published fuel capacity, imperial maximum takeoff mass and speed; 1963 SAC publishes the TF33-P-3 maximum, military and normal ratings and the military rating is transferred exactly; baseline mass, separate takeoff/normal power modes and time limits, countermeasure mass, installed-thrust lapse and aerodynamic coefficients remain estimated or unmodeled";
    internal const string B52HDataStatusR382 = "USAF-published fuel capacity, imperial maximum takeoff mass and speed; 1963 SAC publishes the TF33-P-3 maximum, military and normal ratings; military rating drives airborne thrust and the sea-level takeoff rating is applied only during ground takeoff roll; the source's 59–100°F inlet-temperature window and 5-minute takeoff limit are not modeled; baseline mass, normal-power mode, countermeasure mass, installed-thrust lapse and aerodynamic coefficients remain estimated or unmodeled";
    internal const string B52HReferenceConditionsR382 = "USAF B-52H fact sheet publishes 312,197-lb fuel capacity and 488,000-lb maximum takeoff weight; simulation converts those imperial values to SI because its printed 219,600-kg MTOW does not convert from 488,000 lb. The 1963 USAF SAC B-52H Standard Aircraft Characteristics scan (pp. 17-19 of 38) lists eight TF33-P-3 engines: sea-level static maximum 17,000 lbf each for 5 min, identified as take-off thrust at 59–100°F inlet temperature; military 16,500 lbf each for 30 min; and normal 14,500 lbf each continuously. The model applies the 17,000-lbf-per-engine take-off rating only to ground takeoff roll and retains the 16,500-lbf-per-engine military rating for airborne thrust; it does not model inlet-temperature effects or the 5-minute rating limit, and does not simulate normal-power mode. Its Basic Mission I table at 488,000 lb reports 3,110 fpm sea-level climb at normal power and 8.0/14.3 min sea level to 20,000/30,000 ft at normal power; these prototype-era values have not yet been matched by the simulation. The same table reports maximum sea-level climb of 6,640 fpm at military power. The source footnote legend identifies 1 as take-off power, 2 as military power, and 3 as normal power. Performance is identified as estimated and substantiated by prototype flight test. Baseline remains approximate, MTOW fuel budget subtracts only quantified baseline/stores, and 80 countermeasure items remain unquantified.";
    internal const string B52HDataStatusR603 = "USAF-published nominal maximum speed (650 mph), fuel capacity, and imperial maximum takeoff mass; the exact speed-unit conversion does not imply more source measurement precision or an altitude/test condition. 1963 SAC publishes TF33-P-3 maximum, military, and normal ratings; military rating drives airborne thrust and sea-level takeoff rating is applied only during ground takeoff roll. The source's inlet-temperature window and 5-minute takeoff limit are not modeled; baseline mass, normal-power mode, countermeasure mass, installed-thrust lapse, and aerodynamic coefficients remain estimated or unmodeled";
    internal const string B52HReferenceConditionsR603 = "USAF B-52H fact sheet lists 650 mph; exact conversion is 650 × 1.609344 = 1,046.0736 km/h. Decimal digits reflect unit conversion only; the published value remains rounded to 650 mph, with no matched speed-test altitude, mass, stores, or power condition specified. It also publishes 312,197-lb fuel capacity and 488,000-lb maximum takeoff weight; simulation converts those imperial values to SI because its printed 219,600-kg MTOW does not convert from 488,000 lb. The 1963 USAF SAC B-52H Standard Aircraft Characteristics scan (pp. 17-19 of 38) lists eight TF33-P-3 engines: sea-level static maximum 17,000 lbf each for 5 min, identified as take-off thrust at 59–100°F inlet temperature; military 16,500 lbf each for 30 min; and normal 14,500 lbf each continuously. The model applies the 17,000-lbf-per-engine take-off rating only to ground takeoff roll and retains the 16,500-lbf-per-engine military rating for airborne thrust; it does not model inlet-temperature effects or the 5-minute rating limit, and does not simulate normal-power mode. Its Basic Mission I table at 488,000 lb reports 3,110 fpm sea-level climb at normal power and 8.0/14.3 min sea level to 20,000/30,000 ft at normal power; these prototype-era values have not yet been matched by the simulation. The same table reports maximum sea-level climb of 6,640 fpm at military power. The source footnote legend identifies 1 as take-off power, 2 as military power, and 3 as normal power. Performance is identified as estimated and substantiated by prototype flight test. Baseline remains approximate, MTOW fuel budget subtracts only quantified baseline/stores, and 80 countermeasure items remain unquantified.";
    internal const string B52HReferenceConditionsR381 = "USAF B-52H fact sheet publishes 312,197-lb fuel capacity and 488,000-lb maximum takeoff weight; simulation converts those imperial values to SI because its printed 219,600-kg MTOW does not convert from 488,000 lb. The 1963 USAF SAC B-52H Standard Aircraft Characteristics scan (pp. 17-19 of 38) lists eight TF33-P-3 engines: sea-level static maximum 17,000 lbf each (5 min), military 16,500 lbf each (30 min), and normal 14,500 lbf each (continuous). Only the military rating maps to the current scalar MilitaryThrustNewton: 8 × 16,500 × 4.448221615 = 587,165.25318 N; separate takeoff/normal modes and rating time limits are not modeled. Its Basic Mission I table at 488,000 lb reports 3,110 fpm sea-level climb at normal power and 8.0/14.3 min sea level to 20,000/30,000 ft at normal power; these prototype-era values have not yet been matched by the simulation. The same table reports maximum sea-level climb of 6,640 fpm at military power. The source footnote legend identifies 1 as take-off power, 2 as military power, and 3 as normal power. Performance is identified as estimated and substantiated by prototype flight test. Baseline remains approximate, MTOW fuel budget subtracts only quantified baseline/stores, and 80 countermeasure items remain unquantified.";
    internal const string B52HReferenceConditionsBeforeR381 = "USAF B-52H fact sheet publishes 312,197-lb fuel capacity and 488,000-lb maximum takeoff weight; simulation converts those imperial values to SI because its printed 219,600-kg MTOW does not convert from 488,000 lb. The 1963 USAF SAC B-52H Standard Aircraft Characteristics scan (pp. 17-19 of 38) lists eight TF33-P-3 engines: sea-level static maximum 17,000 lbf each (5 min), military 16,500 lbf each (30 min), and normal 14,500 lbf each (continuous). Only the military rating maps to the current scalar MilitaryThrustNewton: 8 × 16,500 × 4.448221615 = 587,165.25318 N; separate takeoff/normal modes and rating time limits are not modeled. Its Basic Mission I table at 488,000 lb reports 3,110 fpm sea-level climb at military power and 8.0/14.3 min sea level to 20,000/30,000 ft at normal power; these prototype-era values have not yet been matched by the simulation. Baseline remains approximate, MTOW fuel budget subtracts only quantified baseline/stores, and 80 countermeasure items remain unquantified.";
    private const string E3Source = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104504/e-3-sentry-awacs/";
    private const string RafaelSource = "https://mod.gov.il/en/press-releases/press-room/united-states-government-approves-the-procurement-of-the-israeli-davids-sling-weapon-system-to-finland";
    private const string IrisTSource = "https://new.diehl.com/defence/en/render-tab-content/31766";
    // Diehl 公开确认 IRIS-T SLM 火力单元由发射架、多功能雷达和 TOC 构成；发射架
    // 可远程控制且最多 8 枚。HENSOLDT 的公开资料确认 TRML-4D 是该系统的多功能
    // 雷达，并给出最高 250 km / 1,500 目标的传感器上限。以下组件化节点只落实这些
    // 已公开的角色和上限，未公开的标准车辆数量不作为事实写入模板。
    private const string IrisTSLMSystemSource = "https://new.diehl.com/defence/en/press-media/news/germany-procures-six-iris-t-slm-fire-units";
    private const string Trml4dSource = "https://annualreport2023.hensoldt.net/de/radar_in_use/";
    private const string CammSource = "https://www.mbda-systems.com/products/force-protection/camm-family/camm-er";
    private const string SkySabreSource = "https://www.army.mod.uk/learn-and-explore/equipment/artillery-and-air-defence/sky-sabre/";
    private const string LandCeptorSource = "https://www.army.mod.uk/learn-and-explore/equipment/artillery-and-air-defence/land-ceptor/";
    private const string MshoradSource = "https://asc.army.mil/docs/wsh2/2020-2021-wsh.pdf";
    private const string VlMicaSource = "https://www.mbda-systems.com/products/force-protection/vl-mica-family/vl-mica";
    private const string SpyderSource = "https://www.rafael.co.il/wp-content/uploads/2024/09/spyder-all-in-one-mobile-air-defense-system.pdf";
    private const string MeadsSource = "https://www.army.mil/article-amp/92109/meads_successfully_intercepts_air_breathing_target";
    private const string KorkutSource = "https://wwwcdn.aselsan.com/api/file/KORKUT_SSA_ENG.pdf";
    private const string Mq9Source = "https://www.navair.navy.mil/product/MQ-9A-Reaper";
    internal const string A10cFactSheetSource = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104490/a-10c-thunderbolt-ii/";
    internal const string Gau8aAmmunitionFactSheetSource = "https://almanaquemilitar.com/site/wp-content/uploads/2017/12/GAU-8A_Fact_Sheet.pdf";
    internal const double Gau8aPublishedFiveToOneMixAverageCartridgeMassKg = (5.0 * 0.694 + 0.681) / 6.0;
    internal const string Su35SManufacturerSourceUrl = "https://uacrussia.ru/en/aircraft/lineup/military/su-35/";
    internal const double Su35SPublishedInternalFuelCapacityKg = 11_300.0;
    internal const double Su35SPublishedDryThrustNewton = 2.0 * 8_800.0 * 9.80665;
    internal const double Su35SPublishedFullAfterburnerThrustNewton = 2.0 * 14_500.0 * 9.80665;
    internal const double Su35SPublishedAfterburnerThrustMultiplier = Su35SPublishedFullAfterburnerThrustNewton / Su35SPublishedDryThrustNewton;
    private const string A10FamilyGeometrySource = "https://ntrs.nasa.gov/citations/20000115606";
    private const string A10PreliminaryGeometrySource = "https://www.acc.af.mil/Portals/92/Docs/ACC%20SAFETY/COMBAT%20EDGE/TAC76_04.pdf";
    internal const double A10cPublishedMaximumSpeedKph = 420.0 * 1.609344;
    internal const string Ac130uFactSheetSourceUrl = "https://www.af.mil/About-Us/Fact-Sheets/Display/article/104486/ac-130u/";
    internal const double Ac130uPublishedMaximumSpeedMph = 300.0;
    internal const double Ac130uPublishedMaximumSpeedKph = Ac130uPublishedMaximumSpeedMph * 1.609344;
    internal const double A10cPublishedMilitaryThrustNewton = 2.0 * 9065.0 * 4.448221615;
    internal const double A10cPublishedFuelCapacityPounds = 11_000.0;
    internal const double PoundsToKilograms = 0.45359237;
    internal const double A10cPublishedFuelCapacityKg = A10cPublishedFuelCapacityPounds * PoundsToKilograms;
    internal const double LegacyA10cFuelMassBeforeR268Kg = 4_900.0;
    internal const string A10cPublishedFuelCapacitySourceUrl = "https://www.afsouth.af.mil/News/Photos/igphoto/2001778327/";
    internal const string F14dMuseumSourceUrl = "https://www.history.navy.mil/content/history/museums/nnam/explore/collections/aircraft/f/f-14d-tomcat.html";
    internal const string F14dLot19TableSourceUrl = "https://www.history.navy.mil/content/dam/nhhc/research/histories/naval-aviation/Naval%20Aviation%20News/1990/1997/may-june/hornet.pdf";
    internal const double F14dLot19WingAreaSquareFeet = 565.0;
    internal const double F14dLot19WingAreaM2 = F14dLot19WingAreaSquareFeet * 0.09290304;
    internal const double F14dLot19InternalFuelCapacityPounds = 16_000.0;
    internal const double F14dLot19InternalFuelCapacityKg = F14dLot19InternalFuelCapacityPounds * PoundsToKilograms;
    internal const double F14dLot19MaximumTakeoffMassPounds = 74_348.0;
    internal const double F14dLot19MaximumTakeoffMassKg = F14dLot19MaximumTakeoffMassPounds * PoundsToKilograms;
    internal const string Fa18efPublishedMaximumTakeoffMassSourceUrl = "https://www.navair.navy.mil/product/FA-18EF-Super-Hornet";
    internal const double Fa18efPublishedMaximumTakeoffMassPounds = 66_000.0;
    internal const double Fa18efPublishedMaximumTakeoffMassKg = Fa18efPublishedMaximumTakeoffMassPounds * PoundsToKilograms;
    internal const string F15ExPublishedSpecificationsSourceUrl = "https://www.boeing.com/defense/fighters-and-bombers/f-15ex-eagle";
    internal const string LegacyF15ExCatalogSourceUrlBeforeR558 = "https://www.boeing.com/defense/jadc2/army";
    internal const double F15ExPublishedMaximumTakeoffMassPounds = 81_000.0;
    internal const double F15ExPublishedMaximumTakeoffMassKg = F15ExPublishedMaximumTakeoffMassPounds * PoundsToKilograms;
    internal const double F15EPublishedMaximumTakeoffMassPounds = 81_000.0;
    internal const double F15EPublishedMaximumTakeoffMassKg = F15EPublishedMaximumTakeoffMassPounds * PoundsToKilograms;
    internal const double F15EPublishedMaximumSpeedKph = 1_875.0 * 1.609344;
    internal const string LegacyF14dDataStatusBeforeR380 = "Empty mass and max afterburning thrust published; area, fuel and dry-thrust split estimated";
    internal const string LegacyF14dReferenceConditionsBeforeR380 = "NHHC museum F-14D exhibit: 43,735 lb empty, two 27,800-lbf engines, 1,544 mph at 40,000 ft.";
    internal const double A10cFamilyWingAreaM2 = 506.0 * 0.09290304;
    internal const string A10cPublishedUnitNotes = "近距空中支援攻击机；USAF A-10C fact sheet 给最大速度 420 mph（675.92448 km/h），具体极速点工况未公开；内置 GAU-8/A 30mm 机炮，可挂 AN/ALQ-131(V) 电子战吊舱。";
    internal const string A10cFamilyGeometryDataStatus = "USAF publishes 420 mph maximum speed and 9,065 lbf per TF34 engine; exact unit conversions are retained. NASA Langley publishes 506 sq ft wing area for the A-10 family; applied only as a variant-neutral geometric reference, not an A-10C-specific measurement. A 1976 USAF preliminary A-10A production estimate reports 488 sq ft. Reference mass and fuel allocation remain estimated.";
    internal const string A10cFamilyGeometrySourceUrl = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104490/a-10c-thunderbolt-ii/; https://ntrs.nasa.gov/citations/20000115606; https://www.acc.af.mil/Portals/92/Docs/ACC%20SAFETY/COMBAT%20EDGE/TAC76_04.pdf";
    internal const string A10cFamilyGeometryConditions = "USAF A-10C fact sheet: each TF34 9,065 lbf, max speed 420 mph, MTOW 51,000 lb, ceiling 45,000 ft; exact conversions are 420 × 1.609344 = 675.92448 km/h and 2 × 9,065 lbf × 4.448221615 = 80,646.25787995 N. The source does not specify the maximum-speed point's altitude, test mass, stores or power setting. NASA/SP-2000-4519 lists 506 sq ft for the A-10 family (506 × 0.09290304 = 47.00893824 m²); the 1976 TAC ATTACK Fairchild A-10A table labels its production-version data estimated and lists 488 sq ft (45.33668352 m²), a difference of 18 sq ft. The sources do not establish the A-10C-specific reference area or reconcile the older estimate; 47.00893824 m² is a variant-neutral family geometry proxy, not an A-10C measurement or aerodynamic calibration. calibration=NOT_PERFORMED.";
    internal const string A10cPublishedDataStatus = "USAF publishes the A-10C 420 mph maximum-speed and 9,065-lbf-per-TF34 ratings; AFSOUTH publishes an 11,000-lb A-10C fuel capacity, converted exactly to kg and transferred to the existing aircraft fuel-capacity field. NASA publishes a 506-sq-ft A-10-family wing-area reference, applied only as a variant-neutral geometric reference and not as an A-10C-specific measurement; a 1976 USAF estimate lists 488 sq ft. Reference mass, fuel usability/configuration and aerodynamic/control envelope remain unverified or estimated.";
    internal const string A10cPublishedDataReferenceConditions = A10cFamilyGeometryConditions
        + " U.S. Air Force AFSOUTH publishes an A-10C fuel capacity of 11,000 lb; 11,000 × 0.45359237 = 4,989.51607 kg. The source does not specify usable-fuel reserves or an external-tank configuration; this is a published capacity transfer only and does not calibrate endurance or flight performance.";
    internal const string LegacyA10cGeometryDataStatus = "Thrust and 420 mph / MTOW / ceiling published; empty mass, area and fuel allocation estimated";
    internal const string LegacyA10cGeometrySourceUrl = "https://www.dm.af.mil/About-DM/Fact-Sheets/Article/2844049/a-10c-thunderbolt-ii/";
    internal const string LegacyA10cGeometryConditions = "USAF A-10C fact sheet: each TF34 9,065 lbf, max speed 420 mph, MTOW 51,000 lb, ceiling 45,000 ft.";
    internal const string LegacyA10cUnitNotes = "近距空中支援攻击机，内置 GAU-8/A 30mm 机炮；可挂 AN/ALQ-131(V) 电子战吊舱。";
    internal const string LegacyA10cUnitSourceUrl = "https://www.af.mil/About-Us/Fact-Sheets/";
    private const string StingerSource = "https://www.rtx.com/raytheon/what-we-do/integrated-air-and-missile-defense/stinger-missile";
    private const string StingerMassSource = "https://www.marines.mil/Portals/1/Publications/MCRP%2010-10D.1%20%28SECURED%29.pdf?ver=SCmorflLmuPoxZIWrnRpHA%3D%3D";
    private const string AvengerSource = "https://api.army.mil/e2/c/downloads/2024/03/08/b33ff3e4/2023-u-s-army-acquisition-portfolio.pdf";
    private const string OsaSource = "https://missilethreat.csis.org/missile/9k33-osa/";
    private const string CrotaleSource = "https://www.thalesgroup.com/en/markets/defence-and-security/air-defence/crotale";
    private const string RolandSource = "https://www.kmweg.com/systems-products/air-defence/roland/";
    private const string RapierSource = "https://www.baesystems.com/en/product/rapier";
    private const string HawkSource = "https://missilethreat.csis.org/system/mim-23-hawk/";
    private const string CramSource = "https://www.army.mil/article/78724";
    private const string GiraffeSource = "https://www.saab.com/products/giraffe-4a";
    private const string GiraffeAmbSource = "https://www.saab.com/newsroom/press-releases/2015/giraffe-radar-shows-enhanced-anti-uas-skills";
    private const string F22Source = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104506/f22/f-22-raptor/";
    private const string F35Source = "https://www.afnwc.af.mil/About-Us/Fact-Sheets/Article/2074660/f-35a-lightning-ii/";
    private const string F22Apg77RadarSource = "https://www.northropgrumman.com/what-we-do/mission-solutions/radars/an-apg-77-aesa";
    private const string F35Apg81RadarSource = "https://www.northropgrumman.com/what-we-do/mission-solutions/radars/an-apg-81-active-electronically-scanned-array-aesa-fire-control";
    private const string F15ExApg82RadarSource = "https://www.saffm.hq.af.mil/Portals/84/documents/FY26/FY26%20Air%20Force%20Aircraft%20Procurement%20Vol%20I.pdf";
    internal const string F35AFactSheetSourceUrl = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/478441/f-35a-lightning-ii/";
    internal const string F35AEngineSourceUrl = "https://app.prattwhitney.com/download/F135-CTOL.pdf";
    internal const double F35AThrustPoundsForceToNewton = 4.4482216152605;
    internal const double F35APublishedIntermediateThrustPoundsForce = 28_000.0;
    internal const double F35APublishedMaximumThrustPoundsForce = 43_000.0;
    internal const double F35APublishedIntermediateThrustNewton =
        F35APublishedIntermediateThrustPoundsForce * F35AThrustPoundsForceToNewton;
    internal const double F35APublishedMaximumThrustNewton =
        F35APublishedMaximumThrustPoundsForce * F35AThrustPoundsForceToNewton;
    internal const double F35AIntermediateToMaximumThrustClassRatio =
        F35APublishedMaximumThrustPoundsForce / F35APublishedIntermediateThrustPoundsForce;
    internal const string F35ADataStatusBeforeR604 = "MTOW class, fuel, thrust, Mach and 9g capability published; reference mass, area and dry-thrust split estimated";
    internal const string F35AReferenceConditionsBeforeR604 = "USAF F-35A page: 70,000-lb-class MTOW, 18,498-lb internal fuel, 43,000-lbf thrust, Mach 1.6; reference mass is an explicitly labeled estimate.";
    internal const string F35ADataStatusR604 = "USAF publishes F-35A 9g capability, fuel, MTOW and speed; Pratt & Whitney publishes F135-PW-100 thrust classes. The 28,000-lbf intermediate and 43,000-lbf maximum classes are transferred using the exact NIST conversion. Mapping the intermediate class to the existing military-thrust scalar and the class ratio to the afterburner multiplier is an explicit model inference; rating conditions, installed thrust, reference mass, wing area and full flight envelope remain estimated or unknown";
    internal const string F35AReferenceConditionsR604 = "Pratt & Whitney F135 CTOL/CV product card identifies the F135-PW-100 used by the F-35A and lists 28,000-lbf intermediate and 43,000-lbf maximum thrust classes. Exact SI conversions using 4.4482216152605 N/lbf are 124,550.205227294 N and 191,273.5294562015 N; the source gives thrust classes but no matched rating test condition or installed-aircraft thrust map. For the current model schema, the intermediate class is mapped to MilitaryThrustNewton and the 43,000/28,000 class ratio to the afterburner multiplier; this mapping is an explicit inference, not a claim that source rating labels equal game power modes. MilitaryThrustRatingCondition remains Unspecified. USAF F-35A fact sheet: 70,000-lb-class MTOW, 18,498-lb internal fuel, 43,000-lbf thrust, Mach 1.6; speed/test conditions are not matched to a published mass/stores/power point. Reference mass, area, installation, thrust lapse and aerodynamic/control envelope remain estimated or unknown.";
    private const string F18Source = "https://www.boeing.com/defense/fighters-and-bombers/fa-18-super-hornet-and-ea-18-growler";
    private const string GrowlerSource = "https://www.navair.navy.mil/product/EA-18G-Growler";
    // 以下吊舱资料只用于确认外置任务设备的型号、平台和公开任务类别。覆盖半径与
    // 效果系数仍受 CatalogNotice 约束，是可见的游戏尺度而不是保密功率/烧穿距离。
    private const string Alq131Source = "https://www.northropgrumman.com/what-we-do/mission-solutions/electronic-warfare/an-alq-131v-electronic-countermeasures-ecm-pod";
    private const string Alq99Source = "https://www.navair.navy.mil/product/ALQ-99-Tactical-Jamming-System";
    private const string NgjSource = "https://www.navair.navy.mil/product/Next-Generation-Jammer";
    private const string RussianAirborneEwSource = "https://roe.ru/eng/catalog/special-equipment/electronic-warfare/";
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
    new WeaponDefinition[]
    {
        W("pac3_mse", "PAC-3 MSE", WeaponRole.SurfaceToAir, 35, 1.45, 24, .72, 7, true, "主动雷达", PatriotSource),
        W("mim104c", "MIM-104C PAC-2 GEM-T", WeaponRole.SurfaceToAir, 70, 1.20, 91, .62, 8, false, "半主动雷达", PatriotSource,
            carriedMassKg: Mim104cPublishedLaunchMassKg,
            carriedMassDataStatus: "U.S. Army Weapon Systems Handbook PAC-2 launch weight 2,000 lb converted using 0.45359237 kg/lb; used for MIM-104C PAC-2 GEM-T as a family-level published value",
            carriedMassSourceUrl: Mim104cMassSource),
        W("48n6e2", "48N6E2", WeaponRole.SurfaceToAir, 200, 1.45, 143, .63, 10, false, "雷达制导", RosoboronexportSource),
        W("40n6", "40N6", WeaponRole.SurfaceToAir, 380, 1.70, 180, .60, 12, false, "主动/半主动雷达", RosoboronexportSource),
        W("thaad", "THAAD 拦截弹", WeaponRole.SurfaceToAir, 200, 2.50, 15, .76, 10, true, "红外动能拦截", ThaadSource),
        W("aster30", "Aster 30", WeaponRole.SurfaceToAir, 120, 1.35, 20, .68, 8, true, "主动雷达", MbdaSource),
        W("aster30_b1nt", "Aster 30 B1NT", WeaponRole.SurfaceToAir, 150, 1.50, 20, .76, 8, true, "主动雷达 / Ka 波段", MbdaSource),
        W("camm", "CAMM / Land Ceptor", WeaponRole.SurfaceToAir, 25, 1.00, 10, .68, 6, false, "主动雷达 / 双向数据链", LandCeptorSource),
        W("camm_er", "CAMM-ER", WeaponRole.SurfaceToAir, 45, 1.00, 10, .69, 6, false, "主动雷达 / 双向数据链", CammSource),
        W("sm3_iia", "SM-3 Block IIA", WeaponRole.SurfaceToAir, 2500, 3.20, 5, .79, 13, true, "动能拦截 / 红外", AegisSource),
        W("arrow3", "Arrow 3", WeaponRole.SurfaceToAir, 1500, 3.10, 5, .80, 12, true, "动能拦截 / 光电", ArrowSource),
        W("amraam_er", "AMRAAM-ER", WeaponRole.SurfaceToAir, 70, 1.10, 23, .66, 7, false, "主动雷达", NasamsSource),
        W("amraam", "AIM-120C/C-4 AMRAAM", WeaponRole.AirToAir, 105, 1.20, 23, .68, 5, false, "主动雷达", UscgSource,
            carriedMassKg: Aim120cC4PublishedLaunchMassKg, carriedMassDataStatus: "Published NAVAIR AIM-120C/C-4 group launch weight (348 lb); AIM-120C-5/6/7 are a separate 356 lb group", carriedMassSourceUrl: Aim120MassSource,
            propulsionType: WeaponPropulsionType.SolidRocketBoostSustain, propulsionTypeDataStatus: "Published", propulsionTypeSourceUrl: Aim120MotorArchitectureSource),
        W("aim9l", "AIM-9L Sidewinder", WeaponRole.AirToAir, 18, .80, 9.4, .62, 4, false, "红外", UscgSource,
            carriedMassKg: Aim9FamilyApproximateLaunchMassKg, carriedMassDataStatus: "Published approximate Sidewinder-family launch weight (USAF 190 lb); AIM-9L-specific weight not stated", carriedMassSourceUrl: Aim9FamilyMassSource),
        W("aim9x", "AIM-9X Sidewinder", WeaponRole.AirToAir, 35, .90, 9.4, .72, 4, false, "红外", UscgSource,
            carriedMassKg: 84.37, carriedMassDataStatus: "Published launch mass (NAVAIR 186 lb)", carriedMassSourceUrl: Aim9xMassSource,
            propulsionType: WeaponPropulsionType.SolidRocketMotor, propulsionTypeDataStatus: "Published", propulsionTypeSourceUrl: Aim9xMotorArchitectureSource),
        // The USAF Sparrow fact sheet gives the AIM-7F service entry and lists a solid-propellant
        // Hercules MK-58 motor for the Sparrow family. DoD 4120.15-L identifies RIM-7F as the
        // surface-launched version of AIM-7F and lists MK-58 or MK-65 for that derivative; it does
        // not establish which motor is installed in each AIM-7F. Record only the family-level
        // solid-rocket class; the exact motor and all variant-specific performance remain unknown.
        W("aim7f", "AIM-7F Sparrow", WeaponRole.AirToAir, 70, 1.15, 39, .55, 5, false, "半主动雷达", UscgSource,
            carriedMassKg: Aim7FamilyApproximateLaunchMassKg, carriedMassDataStatus: "Published approximate Sparrow-family launch weight (USAF 500 lb); F-model-specific weight not stated", carriedMassSourceUrl: Aim7MassSource,
            propulsionType: WeaponPropulsionType.SolidRocketMotor, propulsionTypeDataStatus: "Published family-level", propulsionTypeSourceUrl: Aim7fMotorArchitectureSource),
        W("aim54c", "AIM-54C Phoenix", WeaponRole.AirToAir, 190, 1.25, 60, .58, 7, false, "主动雷达", UscgSource,
            carriedMassKg: 463.0, carriedMassDataStatus: "Published AIM-54C launch weight", carriedMassSourceUrl: Aim54cMassSource),
        W("iris_t", "IRIS-T", WeaponRole.AirToAir, 25, .90, 11.4, .72, 4, false, "红外", MbdaSource),
        W("iris_t_slm", "IRIS-T SLM", WeaponRole.SurfaceToAir, 40, .90, 11.4, .70, 6, false, "成像红外 / 数据链", IrisTSLMSystemSource),
        W("iris_t_sls", "IRIS-T SLS", WeaponRole.SurfaceToAir, 12, .85, 11.4, .68, 5, false, "成像红外 / 数据链", IrisTSource),
        W("r27er", "R-27ER", WeaponRole.AirToAir, 120, 1.30, 39, .60, 5, false, "半主动雷达", RosoboronexportSource),
        W("r73", "R-73", WeaponRole.AirToAir, 30, .90, 7.4, .68, 4, false, "红外", RosoboronexportSource),
        // ROE publishes R-73E launch mass, warhead, maximum launch range and passive-IR guidance.
        // Speed/hit probability remain game estimates; its detailed propulsion architecture is unknown.
        W("r73e", "R-73E", WeaponRole.AirToAir, 30, .90, 8.0, .68, 4, false, "全向被动红外", R73eFactSheetSource,
            carriedMassKg: 105.0, carriedMassDataStatus: "Published R-73E launch mass (105 kg)",
            carriedMassSourceUrl: R73eFactSheetSource),
        W("r77", "R-77", WeaponRole.AirToAir, 80, 1.20, 22.5, .67, 5, false, "主动雷达", RosoboronexportSource,
            propulsionType: WeaponPropulsionType.SolidRocketMotor, propulsionTypeDataStatus: "Published", propulsionTypeSourceUrl: RvvAeMotorArchitectureSource),
        // ROE 在 2025 Aero India 公开列出 RVV-MD2 与 RVV-BD 为空对空武器；下列射程、
        // 速度与命中率是目录已声明的游戏尺度，不代表未公开的导引头或能量包线。
        W("rvv_md2", "RVV-MD2", WeaponRole.AirToAir, 40, .95, 8, .72, 4, false, "成像红外", RoeAeroIndia2025Source),
        W("rvv_bd", "RVV-BD", WeaponRole.AirToAir, 200, 1.45, 60, .70, 7, false, "主动雷达", RoeAeroIndia2025Source),
        W("r3s", "R-3S", WeaponRole.AirToAir, 7, .55, 11, .40, 4, false, "红外", RosoboronexportSource),
        W("pl5", "PL-5", WeaponRole.AirToAir, 16, .75, 11, .56, 4, false, "红外", MissileThreatSource),
        W("meteor", "Meteor", WeaponRole.AirToAir, 180, 1.40, 20, .75, 6, false, "主动雷达", MbdaSource,
            carriedMassKg: 190.0, carriedMassDataStatus: "Published", carriedMassSourceUrl: MeteorMotorArchitectureSource,
            propulsionType: WeaponPropulsionType.ThrottleableDuctedRocket, propulsionTypeDataStatus: "Published", propulsionTypeSourceUrl: MeteorMotorArchitectureSource),
        W("mica", "MICA EM/IR", WeaponRole.AirToAir, 80, 1.15, 12, .69, 5, false, "雷达/红外", MbdaSource,
            carriedMassKg: 112.0, carriedMassDataStatus: "Published MICA RF/IR family weight", carriedMassSourceUrl: MicaMassSource,
            propulsionType: WeaponPropulsionType.SolidRocketMotor, propulsionTypeDataStatus: "Published", propulsionTypeSourceUrl: MicaMotorArchitectureSource),
        W("kh29", "Kh-29", WeaponRole.AirToGround, 30, .25, 317, .72, 6, false, "电视/激光", RosoboronexportSource),
        W("kh23", "Kh-23 Grom", WeaponRole.AirToGround, 10, .35, 108, .54, 5, false, "无线电指令", Su7Source),
        W("kh31p", "Kh-31P", WeaponRole.AntiRadiation, 110, .80, 87, .66, 7, false, "反辐射", RosoboronexportSource),
        // ROE publishes 4,200 km/h maximum speed, 650 kg launch mass / 149 kg warhead,
        // and a 76–245 km maximum range conditional on max speed and 0.2–20 km altitude.
        // The carrier Mach/altitude bounds are source-backed. Range-vs-condition and in-flight trajectory remain unknown.
        W("kh58ushke", "Kh-58UShKE", WeaponRole.AntiRadiation, 245, 4200.0 / 3600.0, 149, .68, 9, false,
            "反辐射（宽频被动雷达 / 捷联惯导）", Kh58UshkeFactSheetSource,
            carriedMassKg: 650.0, carriedMassDataStatus: "Published Kh-58UShKE launch mass (650 kg)",
            carriedMassSourceUrl: Kh58UshkeFactSheetSource,
            aircraftLaunchEnvelope: new AircraftWeaponLaunchEnvelope
            {
                MinimumAltitudeKm = 0.2,
                MinimumMach = 0.47,
                MaximumMach = 1.5,
                MinimumTargetRangeKm = 12.0,
                MinimumTargetRangeConditionAltitudeKm = 0.2,
                Conditions = "ROE states aircraft Mach 0.47–1.5 and altitude 0.2 km to operational ceiling; altitude datum and numeric ceiling are not stated. The simulation maps altitude to its world-altitude coordinate. ROE gives minimum firing range 10–12 km from 0.2 km altitude; the model conservatively uses the interval's 12 km upper bound only at that stated altitude. The published 76–245 km maximum range interval at maximum speed and 0.2–20 km is not a continuous range curve and is not reconstructed.",
                DataStatus = "Published manufacturer aircraft release envelope; altitude datum and upper ceiling unspecified",
                SourceUrl = Kh58UshkeFactSheetSource
            }),
        W("kh38mle", "Kh-38MLE", WeaponRole.AirToGround, 40, .35, 250, .73, 6, false, "激光/惯导", RoeAeroIndia2025Source),
        W("kh69", "Kh-69", WeaponRole.AirToGround, 300, .25, 300, .73, 10, false, "惯导/地形匹配/光电", RoeAeroIndia2025Source),
        W("grom_e1", "Grom-E1", WeaponRole.AirToGround, 180, .28, 300, .70, 9, false, "惯导/卫星/光电", RoeDubai2025Source),
        W("kh35ue", "Kh-35UE", WeaponRole.AntiShip, 260, .27, 145, .68, 9, false, "惯导/主动雷达", RoeIndoDefense2025Source),
        W("agm65", "AGM-65 Maverick", WeaponRole.AirToGround, Agm65PublishedMediumAltitudeRangeKm, .30, 57, .72, 6, false, "电视/红外", Agm65FactSheetSource,
            carriedMassDataStatus: "Unknown: the generic catalog entry merges B/H/D/E/F/G/K variants whose published launch masses differ",
            propulsionType: WeaponPropulsionType.SolidRocketMotor,
            propulsionTypeDataStatus: "Published",
            propulsionTypeSourceUrl: Agm65FactSheetSource),
        // The USAF fact sheet's table marks range/speed classified, while its narrative gives up to 13 nmi at
        // medium altitude. Use that only as a family-level static range cap; .30 km/s, hit chance and release
        // interval remain explicit game estimates. Per-variant weights and motor/guidance architecture are sourced.
        Agm65Variant("agm65b", "AGM-65B Maverick", "B/H", 462, 125, "电视制导"),
        Agm65Variant("agm65h", "AGM-65H Maverick", "B/H", 462, 125, "电视制导"),
        Agm65Variant("agm65d", "AGM-65D Maverick", "D", 485, 125, "成像红外制导"),
        Agm65Variant("agm65e", "AGM-65E Maverick", "E", 777, 300, "激光制导"),
        Agm65Variant("agm65f", "AGM-65F Maverick", "F", 804, 300, "成像红外制导"),
        Agm65Variant("agm65g", "AGM-65G Maverick", "G", 670, 300, "成像红外制导"),
        Agm65Variant("agm65k", "AGM-65K Maverick", "K", 793, 300, "电视制导"),
        W("agm88", "AGM-88 HARM", WeaponRole.AntiRadiation, 150, .75, 66, .64, 7, false, "反辐射", UscgSource,
            carriedMassKg: 360.0, carriedMassDataStatus: "Published launch mass (USAF 800 lb)", carriedMassSourceUrl: Agm88MassSource),
        W("storm_shadow", "Storm Shadow", WeaponRole.AirToGround, 560, .25, 450, .74, 9, false, "惯导/GPS/地形匹配", MbdaSource),
        W("scalp", "SCALP-EG", WeaponRole.AirToGround, 560, .25, 450, .74, 9, false, "惯导/GPS/地形匹配", MbdaSource),
        W("aasm", "AASM Hammer", WeaponRole.AirToGround, 55, .25, 125, .70, 6, false, "惯导/GPS/激光", MbdaSource),
        W("hellfire", "AGM-114 Hellfire", WeaponRole.AirToGround, 8, .45, 9, .73, 4, false, "半主动激光", UscgSource),
        W("agm114k2", "AGM-114K2 Hellfire II", WeaponRole.AirToGround, 8, .45, 9, .73, 4, false,
            "半主动激光", "https://asc.army.mil/docs/wsh2/2007-wsh.pdf",
            carriedMassKg: 100.0 * 0.45359237,
            carriedMassDataStatus: "Published：U.S. Army Weapon Systems Handbook 2007–2008 将 AGM-114K/K2 Hellfire II 列为100 lb、64 in；按精确磅-千克换算。目录沿用通用Hellfire的8 km家族射程上限和现有游戏战斗部/速度/命中/射击间隔，不代表K2实测飞行动力学或伤害参数。",
            carriedMassSourceUrl: "https://asc.army.mil/docs/wsh2/2007-wsh.pdf"),
        W("agm114l5", "AGM-114L-5 Longbow Hellfire", WeaponRole.AirToGround, 8, .45, 9, .73, 4, false,
            "主动毫米波雷达", "https://asc.army.mil/docs/wsh2/2007-wsh.pdf",
            carriedMassKg: 108.0 * 0.45359237,
            carriedMassDataStatus: "Derived Proxy：U.S. Army Weapon Systems Handbook 给出 Longbow AGM-114L 家族 108 lb；未说明该值专属于 L-5。按精确磅-千克换算作为 AGM-114L-5 携行质量代理。射程上限取公开 Longbow 家族 8 km；飞行速度、战斗部游戏数值、命中率与射击间隔为共享模型估值，不是该手册公布的型号参数。",
            carriedMassSourceUrl: "https://asc.army.mil/docs/wsh2/2007-wsh.pdf"),
        W("agm114n5", "AGM-114N-5 Hellfire II MAC", WeaponRole.AirToGround, 8, .45, 9, .73, 4, false,
            "半主动激光", "https://www.secnav.navy.mil/doni/SECNAV%20Manuals1/8000.16.pdf",
            carriedMassKg: 106.0 * 0.45359237,
            carriedMassDataStatus: "Derived Proxy：公开资料确认 AGM-114N-5 为带轨迹整形软件与金属增强装药战斗部的 Hellfire II；N-5 专属发射质量未公开。采用美国海军环境影响评估附录所列 AGM-114N 106 lb 作为前代近似质量，并精确换算。8 km射程及速度、游戏战斗部/命中/射速沿用现有Hellfire家族模型代理；本模拟未单独实现N-5轨迹整形算法或MAC压力/温度效应，不能视为型号级实测。",
            carriedMassSourceUrl: "https://www.nepa.navy.mil/Portals/20/Documents/aftteis1/virginia-capes/nepa-eo/vacapes-feis-vol2-appendices-full.pdf"),
        W("vikhr", "9K121 Vikhr", WeaponRole.AirToGround, 10, .55, 12, .70, 4, false, "激光驾束", RosoboronexportSource),
        W("shturm", "9M114 Shturm", WeaponRole.AirToGround, 5, .35, 5.3, .58, 4, false, "无线电指令", RosoboronexportSource),
        W("ataka", "9M120 Ataka", WeaponRole.AirToGround, 8, .42, 7.4, .64, 4, false, "无线电指令", RosoboronexportSource),
        W("ac130_105", "AC-130 105mm", WeaponRole.Gun, 5, .35, 15, .64, 1.5, false, "火控瞄准", UscgSource),
        W("tunguska", "9M311 Tunguska", WeaponRole.SurfaceToAir, 8, .70, 9, .57, 4, false, "无线电指令", RosoboronexportSource),
        W("pantsir", "57E6 Pantsir", WeaponRole.SurfaceToAir, 20, .90, 20, .60, 4, false, "无线电指令", RosoboronexportSource),
        W("tor", "9M331 Tor", WeaponRole.SurfaceToAir, 15, .85, 15, .65, 5, false, "雷达指令", RosoboronexportSource),
        W("buk", "9M38M1 Buk", WeaponRole.SurfaceToAir, 35, 1.00, 70, .62, 6, false, "半主动雷达", RosoboronexportSource),
        W("hq9", "HQ-9", WeaponRole.SurfaceToAir, 125, 1.25, 180, .62, 8, false, "雷达制导", MissileThreatSource),
        W("hq16", "HQ-16", WeaponRole.SurfaceToAir, 40, .95, 70, .61, 6, false, "雷达制导", MissileThreatSource),
        W("tamir", "Tamir", WeaponRole.SurfaceToAir, 70, .90, 11, .68, 5, false, "主动雷达", IronDomeSource),
        W("f92_stinger", "FIM-92 Stinger", WeaponRole.SurfaceToAir, 8, .70, 3, .60, 5, false, "红外", StingerSource,
            carriedMassKg: 10.4,
            carriedMassDataStatus: "Published FIM-92A Basic Stinger total missile weight: 10.4 kg (ATP 4-32.2/MCRP 10-10D.1, Figure 22). The generic FIM-92 catalog entry uses the basic variant as a baseline mass proxy; this is not a published mass for every later block.",
            carriedMassSourceUrl: StingerMassSource),
        W("verba", "9K333 Verba", WeaponRole.SurfaceToAir, 6, .70, 1.5, .66, 5, false, "三光谱红外", RoeEdex2025Source),
        W("type03_sam", "Type 03 Chu-SAM", WeaponRole.SurfaceToAir, 50, 1.00, 30, .64, 6, false, "雷达 / 网络化火控", JapanSamSource),
        W("km_sam", "Cheongung KM-SAM", WeaponRole.SurfaceToAir, 40, .95, 40, .66, 6, false, "主动雷达", MissileThreatSource),
        W("akash", "Akash", WeaponRole.SurfaceToAir, 30, .95, 60, .58, 6, false, "雷达制导", MissileThreatSource),
        W("gepard", "Gepard 35mm", WeaponRole.Gun, 4, 1.20, 1, .54, 1.2, false, "雷达火控", "https://www.kmweg.com/systems-products/tracked-vehicles/anti-aircraft-tanks/gepard/"),
        W("type87", "Type 87 35mm", WeaponRole.Gun, 4, 1.20, 1, .54, 1.2, false, "雷达火控", MissileThreatSource),
        W("df21", "DF-21A", WeaponRole.Ballistic, 2150, 2.50, 600, .62, 18, false, "惯性/末段修正", "https://missilethreat.csis.org/missile/df-21/"),
        W("pershing2", "Pershing II", WeaponRole.Ballistic, 1800.0, 2.30, 50, .66, 18, false, "惯性/雷达区域相关", PershingIiOperationalRangeSource,
            propulsionType: WeaponPropulsionType.SolidRocketMotor,
            propulsionTypeDataStatus: "Published",
            propulsionTypeSourceUrl: "https://missilethreat.csis.org/missile/mgm-31b-pershing-2/"),
        W("agni2", "Agni-II", WeaponRole.Ballistic, 2000, 2.40, 1000, .60, 20, false, "惯性/导航修正", MissileThreatSource),
        W("shahab3", "Shahab-3", WeaponRole.Ballistic, 1300, 2.00, 760, .55, 20, false, "惯性", MissileThreatSource),
        // DIA confirms the 4,000 km maximum range and solid propellant. Speed, warhead mass,
        // hit probability, and cooldown below remain gameplay estimates, not DIA-published data.
        W("df26", "DF-26", WeaponRole.Ballistic, 4000, 2.70, 1200, .64, 22, false, "惯性/末段修正", Df26Source,
            propulsionType: WeaponPropulsionType.SolidRocketMotor,
            propulsionTypeDataStatus: "Published",
            propulsionTypeSourceUrl: Df26Source),
        W("minuteman3", "LGM-30G Minuteman III", WeaponRole.Ballistic, 13000, 6.80, 300, .66, 24, false, "惯性/星光/末段修正", MinutemanIiiSource,
            propulsionType: WeaponPropulsionType.SolidRocketMotor,
            propulsionTypeDataStatus: "Published",
            propulsionTypeSourceUrl: MinutemanIiiSource),
        W("trident2", "UGM-133A Trident II D5", WeaponRole.Ballistic, 7360, 6.70, 300, .68, 24, false, "惯性/星光/GPS", TridentIiD5Source,
            propulsionType: WeaponPropulsionType.SolidRocketMotor,
            propulsionTypeDataStatus: "Published",
            propulsionTypeSourceUrl: TridentIiD5Source),
        W("df41", "DF-41", WeaponRole.Ballistic, 12000, 6.80, 300, .66, 24, false, "惯性/卫星/末段修正", Df41RangeSource,
            propulsionType: WeaponPropulsionType.SolidRocketMotor,
            propulsionTypeDataStatus: "Published",
            propulsionTypeSourceUrl: Df41ArchitectureSource),
        // DIA's 2019 table gives CSS-10/DF-31 a 7,200–11,200 km range band and identifies it
        // as solid-propellant and mobile. RangeKm uses only the published upper bound; speed,
        // warhead mass, hit probability, and cooldown below remain gameplay estimates.
        W("df31", "CSS-10/DF-31", WeaponRole.Ballistic, 11200, 6.40, 300, .66, 24, false, "惯性/星光/末段修正", Df31Source,
            propulsionType: WeaponPropulsionType.SolidRocketMotor,
            propulsionTypeDataStatus: "Published",
            propulsionTypeSourceUrl: Df31Source),
        W("rs24_yars", "RS-24 Yars", WeaponRole.Ballistic, 11000, 6.60, 300, .65, 24, false, "惯性/星光/末段修正", MissileThreatSource),
        W("iskander_m", "9M723 Iskander-M", WeaponRole.Ballistic, 500, 2.00, 480, .62, 16, false, "惯性/光电末段修正", RosoboronexportSource),
        W("gbi", "Ground-Based Interceptor (GBI)", WeaponRole.SurfaceToAir, 5500, 4.50, 5, .79, 20, true, "外大气层动能拦截", GmdSource),
        W("arrow2", "Arrow 2 拦截弹", WeaponRole.SurfaceToAir, 90, 2.20, 20, .75, 10, true, "雷达/动能拦截", ArrowSource),
        W("stunner", "Stunner / David's Sling", WeaponRole.SurfaceToAir, 300, 1.45, 15, .73, 9, true, "双波段末制导", RafaelSource),
        W("gsh30_2", "GSh-30-2 30mm 机炮", WeaponRole.Gun, 3, 1.00, 1.2, .45, .35, false, "光电/弹道", RosoboronexportSource),
        W("gsh30_2k", "GSh-30-2K 30mm 机炮", WeaponRole.Gun, 3, 1.00, 1.2, .45, .35, false, "光电/弹道", Mi24pArmamentSource),
        W("gsh301", "GSh-30-1 30mm 机炮", WeaponRole.Gun, 3, 1.05, 1.1, .46, .35, false, "光电/弹道", RosoboronexportSource),
        W("gsh23l", "GSh-23L 23mm 机炮", WeaponRole.Gun, 2.5, .95, .8, .42, .35, false, "光电/弹道", RosoboronexportSource),
        W("nr30", "NR-30 30mm 机炮", WeaponRole.Gun, 2.5, .95, 1.2, .43, .35, false, "光电/弹道", Su7Source),
        W("m61a1", "M61A1 Vulcan 20mm 机炮", WeaponRole.Gun, 3, 1.05, .7, .45, .32, false, "火控/弹道", UscgSource,
            carriedMassDataStatus: "Unknown: a 3,900-grain PGU-28/B reference exists, but the F-16 fact sheet does not identify its carried round type or whether its no-fuel baseline includes ammunition", carriedMassSourceUrl: Pgu28MassSource),
        W("gau8a", "GAU-8/A Avenger 30mm 机炮", WeaponRole.Gun, 4, 1.10, 1.4, .55, .30, false, "火控/弹道", UscgSource,
            carriedMassKg: Gau8aPublishedFiveToOneMixAverageCartridgeMassKg,
            carriedMassDataStatus: "Derived：GAU-8/A 混合弹链按美国陆军 CAPULDI 公开的 5×PGU-14 API + 1×PGU-13 HEI；制造商弹药表列出完整弹药筒质量分别为 694 g 与 681 g，按 5:1 加权平均。该值是单发完整弹药筒质量，不是弹丸质量或机炮系统质量。",
            carriedMassSourceUrl: Gau8aAmmunitionFactSheetSource),
        W("bk27", "BK-27 27mm 机炮", WeaponRole.Gun, 3, 1.05, 1.0, .46, .33, false, "火控/弹道", EurofighterSource),
        W("giate30", "GIAT 30M791 30mm 机炮", WeaponRole.Gun, 3, 1.05, 1.1, .47, .33, false, "火控/弹道", MbdaSource),
        W("m230", "M230 30mm 链炮", WeaponRole.Gun, 2, .85, 1.0, .47, .40, false, "头盔/光电瞄准", UscgSource),
        W("xm914_30mm", "XM914 30mm 机关炮", WeaponRole.Gun, 3, 1.00, 1.0, .50, .28, false, "多任务雷达/光电火控", MshoradSource),
        W("m240_762", "M240 7.62mm 机枪", WeaponRole.Gun, 1.5, .82, .16, .30, .20, false, "光电/弹道", MshoradSource),
        W("korkut_35mm", "KORKUT 双联装 35mm ATOM/高爆弹", WeaponRole.Gun, 4, 1.10, 1.0, .56, .055, false, "雷达/光电火控 / 可编程空炸", KorkutSource),
        W("2a42", "2A42 30mm 机炮", WeaponRole.Gun, 2.5, .90, 1.1, .46, .40, false, "光电/弹道", RosoboronexportSource),
        W("pantsir_30mm", "Pantsir 2A38M 30mm 机炮", WeaponRole.Gun, 4, 1.10, 1.0, .52, .30, false, "雷达火控", RosoboronexportSource),
        W("tunguska_30mm", "Tunguska 2A38 30mm 机炮", WeaponRole.Gun, 3, 1.05, 1.0, .50, .32, false, "雷达火控", RosoboronexportSource),
        W("skyranger_30", "Skyranger 30 AHEAD", WeaponRole.Gun, 3, 1.10, 1.0, .54, .30, false, "雷达/光电火控", MbdaSource),
        W("cram_20mm", "Centurion C-RAM 20mm", WeaponRole.Gun, 2, 1.20, .7, .56, .20, false, "雷达/光电火控", CramSource),
        W("m3p_50cal", "M3P .50 机枪", WeaponRole.Gun, 1.8, .90, .2, .34, .25, false, "光电/弹道", AvengerSource),
        W("m61a2", "M61A2 Vulcan 20mm 机炮", WeaponRole.Gun, 3, 1.05, .7, .46, .32, false, "火控/弹道", F22Source),
        W("gau22a", "GAU-22/A 25mm 机炮", WeaponRole.Gun, 3, 1.05, .8, .47, .32, false, "火控/弹道", F35Source),
        W("gbu31", "GBU-31 JDAM", WeaponRole.AirToGround, 28, .24, 900, .76, 10, false, "GPS/惯导", F35Source),
        W("gbu38", "GBU-38 JDAM", WeaponRole.AirToGround, 24.14016, .24, 226.796185, .76, 10, false, "GPS/惯导", Gbu38JdamFactSheetSource,
            carriedMassKg: 253.10454246,
            carriedMassDataStatus: "Published USAF GBU-38 launch weight (558 lb converted using 0.45359237 kg/lb; the source page's paired 253.6-kg display is inconsistent with this conversion)",
            carriedMassSourceUrl: Gbu38JdamFactSheetSource),
        // USAF's GBU-54 source identifies a 500-lb GPS/laser moving-target weapon but does not publish a release-range or launch-weight figure.
        // The game therefore uses GBU-38's published JDAM-family 15-mile range and 558-lb launch mass as explicit proxies, not GBU-54 specifications.
        W("gbu54", "GBU-54 Laser JDAM", WeaponRole.AirToGround, 24.14016, .24, 226.796185, .75, 10, false, "GPS/惯导/激光", Gbu54JdamSource,
            carriedMassKg: 253.10454246,
            carriedMassDataStatus: "GBU-38 family proxy: 558 lb converted using 0.45359237 kg/lb; USAF GBU-54 source publishes 500-lb class but not exact launch weight",
            carriedMassSourceUrl: Gbu54JdamSource),
        W("agm86c", "AGM-86C CALCM", WeaponRole.AirToGround, 1100, .24, 450, .74, 10, false, "惯导/GPS/地形匹配", Agm86Source,
            carriedMassKg: Agm86PublishedFamilyMassKg,
            carriedMassDataStatus: "Published family mass; AGM-86C/D-specific value is not separately stated",
            carriedMassSourceUrl: Agm86Source),
        W("jassm_er", "AGM-158B JASSM-ER", WeaponRole.AirToGround, 925, .24, 450, .75, 10, false, "惯导/GPS/红外末制导", UscgSource),
        W("kh55", "Kh-55SM", WeaponRole.AirToGround, 2500, .24, 200, .71, 11, false, "惯导/地形匹配", RosoboronexportSource),
        W("kh101", "Kh-101", WeaponRole.AirToGround, 2500, .24, 400, .74, 11, false, "惯导/地形匹配/光电", RosoboronexportSource),
        W("9m96e2", "9M96E2", WeaponRole.SurfaceToAir, 120, 1.30, 24, .69, 7, true, "主动雷达", RosoboronexportSource),
        W("77n6", "77N6-N / 77N6-N1", WeaponRole.SurfaceToAir, 600, 3.00, 5, .78, 13, true, "动能拦截 / 红外", RosoboronexportSource),
        W("77n6n", "77N6-N 拦截弹", WeaponRole.SurfaceToAir, 600, 3.00, 5, .78, 13, true, "动能拦截 / 反弹道", S500ComponentsSource),
        W("77n6n1", "77N6-N1 拦截弹", WeaponRole.SurfaceToAir, 600, 3.00, 5, .79, 13, true, "动能拦截 / 反弹道", S500ComponentsSource),
        // ROE 对 Buk-M2E 与 Viking 公布的是不同系统包线，不能把它们错误地共用一枚
        // 70 km 游戏导弹。资料没有在同一页公开全部导引头/战斗部细节时，保留透明的
        // 游戏速度、战斗部和命中率，而不伪造更精细的保密参数。
        W("buk_m2e_sam", "Buk-M2E 防空导弹（公开 45 km 配置）", WeaponRole.SurfaceToAir, 45, 1.05, 70, .64, 6, false, "雷达制导（公开资料未细化导引头）", BukM2Source),
        W("viking_sam", "Viking 防空导弹（公开 65 km 配置）", WeaponRole.SurfaceToAir, 65, 1.20, 70, .67, 6, false, "公开资料未细化导引头", VikingSource),
        W("9m338", "9M338K", WeaponRole.SurfaceToAir, 16, .90, 9, .68, 5, false, "雷达指令", RosoboronexportSource),
        W("hq22_sam", "HQ-22 拦截弹", WeaponRole.SurfaceToAir, 170, 1.25, 180, .64, 8, false, "雷达制导", MissileThreatSource),
        W("hq17_sam", "HQ-17 拦截弹", WeaponRole.SurfaceToAir, 15, .85, 14, .66, 5, false, "雷达指令", MissileThreatSource),
        W("mistral3", "Mistral 3", WeaponRole.SurfaceToAir, 8, .78, 3, .70, 5, false, "成像红外", "https://www.mbda-systems.com/products/force-protection/mistral-family/mistral-3"),
        W("vl_mica_rf", "VL MICA RF", WeaponRole.SurfaceToAir, 20, 1.15, 12, .70, 6, false, "主动雷达 / 数据链", VlMicaSource,
            propulsionType: WeaponPropulsionType.SolidRocketMotor, propulsionTypeDataStatus: "Published", propulsionTypeSourceUrl: MicaMotorArchitectureSource),
        W("vl_mica_ir", "VL MICA IR", WeaponRole.SurfaceToAir, 20, 1.00, 12, .68, 6, false, "成像红外 / 数据链", VlMicaSource,
            propulsionType: WeaponPropulsionType.SolidRocketMotor, propulsionTypeDataStatus: "Published", propulsionTypeSourceUrl: MicaMotorArchitectureSource),
        W("i_derby_sr", "I-Derby SR", WeaponRole.SurfaceToAir, 15, 1.10, 10, .67, 5, false, "主动雷达", SpyderSource),
        W("python5_sam", "Python-5 地空配置", WeaponRole.SurfaceToAir, 12, .95, 10, .70, 5, false, "成像红外 / 双向数据链", SpyderSource),
        W("r37m", "R-37M", WeaponRole.AirToAir, 300, 1.55, 60, .67, 7, false, "主动雷达", RosoboronexportSource),
        W("aim120d", "AIM-120D AMRAAM", WeaponRole.AirToAir, 160, 1.32, 23, .73, 5, false, "主动雷达", UscgSource,
            carriedMassKg: Aim120dPublishedLaunchMassKg, carriedMassDataStatus: "Published NAVAIR AIM-120D launch weight (358 lb)", carriedMassSourceUrl: Aim120MassSource,
            propulsionType: WeaponPropulsionType.SolidRocketBoostSustain, propulsionTypeDataStatus: "Published", propulsionTypeSourceUrl: Aim120MotorArchitectureSource),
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
        W("agm158c", "AGM-158C LRASM", WeaponRole.AntiShip, 900, .24, 450, .73, 10, false, "惯导/GPS/红外末制导", UscgSource),
        // 吊舱不携带可发射战斗部：Range/Speed/Warhead/Cooldown 均为 0，核心只读取
        // 它们明确给出的电子战字段。这样它们在自定义挂载中会占用一个挂点，但不会
        // 被自动/手动攻击逻辑误选为导弹。
        W("alq131v", "AN/ALQ-131(V) ECM 吊舱", WeaponRole.ElectronicWarfarePod, 0, 0, 0, 0, 0, false, "外置电子对抗 / DRFM", Alq131Source,
            electronicWarfareFunctions: ElectronicWarfareFunction.RadarNoiseJamming | ElectronicWarfareFunction.RadarDeceptionJamming | ElectronicWarfareFunction.ElectronicSupport,
            radarJammingRadiusKm: 90, radarJammingEffect: .22, providesEcm: true,
            carriedMassDataStatus: "Unknown: public references disagree across pod configurations (535 lb low-drag vs 600 lb museum entry) and the catalog does not identify a block/configuration"),
        W("alq99", "AN/ALQ-99 战术干扰吊舱", WeaponRole.ElectronicWarfarePod, 0, 0, 0, 0, 0, false, "外置空中电子攻击 / 雷达与通信压制", Alq99Source,
            electronicWarfareFunctions: ElectronicWarfareFunction.RadarNoiseJamming | ElectronicWarfareFunction.CommunicationsJamming | ElectronicWarfareFunction.ElectronicSupport,
            radarJammingRadiusKm: 180, radarJammingEffect: .28, communicationJammingRadiusKm: 125, communicationJammingEffect: .20, providesEcm: true),
        W("alq249_ngj_mb", "AN/ALQ-249 NGJ-MB 吊舱", WeaponRole.ElectronicWarfarePod, 0, 0, 0, 0, 0, false, "外置有源电子攻击 / 中频段", NgjSource,
            electronicWarfareFunctions: ElectronicWarfareFunction.RadarNoiseJamming | ElectronicWarfareFunction.RadarDeceptionJamming | ElectronicWarfareFunction.CommunicationsJamming | ElectronicWarfareFunction.ElectronicSupport,
            radarJammingRadiusKm: 230, radarJammingEffect: .36, communicationJammingRadiusKm: 165, communicationJammingEffect: .27, providesEcm: true),
        W("sap518", "SAP-518 电子战吊舱", WeaponRole.ElectronicWarfarePod, 0, 0, 0, 0, 0, false, "外置雷达告警/电子压制", RussianAirborneEwSource,
            electronicWarfareFunctions: ElectronicWarfareFunction.RadarNoiseJamming | ElectronicWarfareFunction.RadarDeceptionJamming | ElectronicWarfareFunction.ElectronicSupport,
            radarJammingRadiusKm: 115, radarJammingEffect: .26, providesEcm: true),
        W("khibiny_l175v", "L-175V Khibiny 电子战吊舱", WeaponRole.ElectronicWarfarePod, 0, 0, 0, 0, 0, false, "外置雷达告警/自卫干扰", RussianAirborneEwSource,
            electronicWarfareFunctions: ElectronicWarfareFunction.RadarNoiseJamming | ElectronicWarfareFunction.RadarDeceptionJamming | ElectronicWarfareFunction.ElectronicSupport,
            radarJammingRadiusKm: 125, radarJammingEffect: .29, providesEcm: true)
    }.Concat(CreateRosoboronexportExpansionWeapons())
      .Concat(CreateLegacyAirDefenseExpansionWeapons())
      .ToArray();

    public static IReadOnlyList<UnitDefinition> Units { get; } =
    new UnitDefinition[]
    {
        U("hq", "大本营 / 指挥节点", "通用", "1980–至今", UnitKind.Headquarters, 1000, 0, 80, 6.0, false, false, 0, [], [], "自由对抗中防守方的核心目标，也是己方战术数据链根节点；被通信压制时，未具备足够抗干扰能力的其他同阵营单位会从态势图失联，离开压制后会自动恢复。", "https://www.nato.int/cps/en/natohq/topics_8206.htm", dataLinkJammingResistance: .10),
        U("airport", "军用机场 / 起降补给基地", "通用", "1980–至今", UnitKind.Airport, 520, 0, 100, 7.0, false, false, 0, [], [], "飞机和直升机的己方返场点；弹药耗尽后补给、受损后维修均在此完成（各 15 分钟模拟时间）。", UscgSource),
        U("mep806b_generator", "MEP-806B 60 kW 发电机组", "美国", "2000年代–至今", UnitKind.LogisticsVehicle, 125, 35, 0, 2.5, false, false, 0, [], [], "可部署的独立发电机组。USAF 手册列出 60 kW（60 Hz）、50 Hz 时降额以及约 43 US gal 油箱、满载约 5.06 US gal/h；游戏按 0.80 kg/L 折算满载燃油质量耗率，接线半径 0.25 km、初始燃油质量与容量为明确游戏代理，不声称为公开电气规范。发电仅在连接负载、机组完好、静止且有可用 JP-8 库存时发生。", Mep806bSource) with
        {
            PowerSupplyMode = UnitPowerSupplyMode.ExternalPowerSource,
            PowerGenerationKw = 60.0,
            PowerConnectionRangeKm = 0.25,
            PowerFuelConsumptionKgPerHourAtRatedOutput = 15.33,
            PowerFuelCapacityKg = 130.0,
            PowerInitialFuelKg = 130.0,
            PowerFuelMaterialId = LogisticsMaterialCatalog.AviationFuelTenthKg,
            PowerProfileDataStatus = "USAF公开额定输出、油箱和加仑/小时燃耗；kg/h按0.80 kg/L估算折算，接线距离/起始燃油为透明游戏代理值。",
            PowerProfileSourceUrl = Mep806bSource
        },

        // 通用后勤与通信车辆不是不可摧毁的全局开关：它们有独立耐久、移动、保存和
        // NATO 军标。后勤车只在覆盖半径内修复地面单位并缩短地面补弹时间；通信车只
        // 扩展战术数据链并提供抗通信压制加成，不会凭空增加雷达探测能力。
        U("m1075_pls", "M1075 PLS 弹药/维修保障车", "美国", "1990年代–至今", UnitKind.LogisticsVehicle, 165, 80, 0, 3.1, false, false, 0, [], [], "重型模块化装载系统的游戏化后勤条目；可为附近地面单位提供弹药转运和野战维修。公开资料未给出统一跨军种补弹时间，因此倍率、半径和修复速度是透明游戏参数。", UscgSource, dataLinkJammingResistance: .38, resupplyTimeMultiplier: .45, maintenanceRadiusKm: 35, maintenanceRateHitPointsPerMinute: 12, maximumCargoMassKg: 14969, maximumCargoMassDataStatus: "Oshkosh Defense M1075A1 平板架公开载荷能力 16.5 short tons / 14,969 kg；此处对 M1075 PLS 条目作为明确的 A1 载荷代理，不表示早期 M1075 任务状态。", maximumCargoMassSourceUrl: "https://oshkoshdefense.com/wp-content/uploads/2018/12/17392_PLS-M1075A1_LowRes_4.29.2015.pdf"),
        U("kamaz_6560_reload", "KAMAZ-6560 运输/装填保障车", "俄罗斯", "2000年代–至今", UnitKind.LogisticsVehicle, 150, 65, 0, 3.0, false, false, 0, [], [], "俄罗斯轮式防空/导弹部队通用运输装填车的游戏化节点；可对附近地面发射车进行弹药补充和战场维修。", RosoboronexportProductionSource, dataLinkJammingResistance: .30, resupplyTimeMultiplier: .55, maintenanceRadiusKm: 28, maintenanceRateHitPointsPerMinute: 9),
        U("m992a3_fa", "M992A3 FAASV 弹药补给车", "美国", "1990年代–至今", UnitKind.LogisticsVehicle, 145, 65, 0, 2.8, false, false, 0, [], [], "履带式火力支援弹药车的游戏化条目；用于近距离补弹和抢修地面节点，不能替代防空系统的指挥/雷达组件。", UscgSource, dataLinkJammingResistance: .32, resupplyTimeMultiplier: .60, maintenanceRadiusKm: 25, maintenanceRateHitPointsPerMinute: 8),
        U("m142_jnn", "AN/TSC-154 JNN 通信中继节点", "美国", "2000年代–至今", UnitKind.CommunicationsVehicle, 130, 70, 0, 2.6, false, false, 0, [], [], "战术通信节点的公开功能级游戏化表示；可延伸大本营—部队数据链、作为中继绕开地形断链，并在覆盖内提高单位抗通信压制能力。通信距离和抗干扰加成为透明游戏尺度。", UscgSource, dataLinkJammingResistance: .82, communicationRelayRangeKm: 500, dataLinkJammingResistanceBonus: .30),
        U("r149ma", "R-149MA 通信指挥车", "俄罗斯", "2000年代–至今", UnitKind.CommunicationsVehicle, 125, 70, 0, 2.5, false, false, 0, [], [], "俄方机动通信/指挥节点的功能级游戏化表示；提供战术数据链中继和局部抗干扰加成，不伪造具体波形或密码参数。", RosoboronexportProductionSource, dataLinkJammingResistance: .78, communicationRelayRangeKm: 420, dataLinkJammingResistanceBonus: .26),
        U("type2_comm_shelter", "Type 2 战术通信方舱", "中国", "2010年代–至今", UnitKind.CommunicationsVehicle, 135, 60, 0, 2.7, false, false, 0, [], [], "机动战术通信方舱的公开功能级游戏化条目；为防空、雷达和航空节点提供中继，并在距离衰减后提供有限抗干扰能力。", MissileThreatSource, dataLinkJammingResistance: .80, communicationRelayRangeKm: 450, dataLinkJammingResistanceBonus: .28),

        U("s300pmu2_83m6e_cp", "S-300PMU2 83M6E 指挥节点", "俄罗斯", "1997–至今", UnitKind.CommandVehicle, 180, 55, 0, 3.0, false, false, 0, [], [], "S-300PMU2 的指挥/火力分配节点；不携带导弹。", RosoboronexportSource, dataLinkJammingResistance: .54, airDefenseSystemId: "s300pmu2", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("s300pmu2_64n6e_search", "S-300PMU2 64N6E 搜索雷达", "俄罗斯", "1997–至今", UnitKind.Radar, 195, 50, 300, 3.8, false, false, 0, [], [], "S-300PMU2 的远程获取/预警雷达节点；距离与通道均是透明游戏尺度。", RosoboronexportSource, radarTrackChannels: 40, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.MissileWarning | RadarFunction.BallisticTracking, airDefenseSystemId: "s300pmu2", airDefenseRole: AirDefenseComponentRole.SearchRadar),
        U("s300pmu2_30n6e2_track", "S-300PMU2 30N6E2 跟踪/火控雷达", "俄罗斯", "1997–至今", UnitKind.Radar, 185, 50, 200, 3.4, false, false, 0, [], [], "S-300PMU2 的跟踪/火控节点；不能被折叠进发射车。", RosoboronexportSource, radarTrackChannels: 12, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.FireControl | RadarFunction.BallisticTracking | RadarFunction.Identification, airDefenseSystemId: "s300pmu2", airDefenseRole: AirDefenseComponentRole.TrackingRadar),
        U("s300pmu2_5p85se2_tel", "S-300PMU2 5P85SE2 发射车", "俄罗斯", "1997–至今", UnitKind.LongRangeSam, 165, 55, 0, 2.9, false, false, 4, L(("48n6e2", 4)), ["48n6e2"], "S-300PMU2 独立发射车；弹药、损伤和补给独立，交战依赖同系统指挥、搜索和火控节点。", RosoboronexportSource, 3, 2, airDefenseSystemId: "s300pmu2", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("thaad_battery", "THAAD 8 弹发射车", "美国", "2008–至今", UnitKind.LongRangeSam, 230, 55, 0, 2.6, false, false, 8, L(("thaad", 8)), ["thaad"], "美国陆军公开资料列出 THAAD 连有 6 辆发射车、每辆最多 8 枚拦截弹。此原有 ID 现在明确代表一辆物理发射车：它独立承受损伤/耗弹，但交战必须接入同系统 TFCC 与 AN/TPY-2；不会再把整套 THAAD 连错误伪装成一辆车。", ThaadBatteryCompositionSource, 6, 2, airDefenseSystemId: "thaad", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("hq9_cp", "HQ-9 指挥/火力分配节点", "中国", "2000–至今", UnitKind.CommandVehicle, 175, 55, 0, 3.0, false, false, 0, [], [], "HQ-9 的独立指挥/火力分配节点。", MissileThreatSource, dataLinkJammingResistance: .52, airDefenseSystemId: "hq9", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("hq9_ht233_radar", "HQ-9 HT-233 多功能雷达", "中国", "2000–至今", UnitKind.Radar, 195, 50, 220, 3.3, false, false, 0, [], [], "HQ-9 的物理搜索/跟踪/火控雷达节点；公开细节不足的频段和抗干扰参数不作现实断言。", MissileThreatSource, radarTrackChannels: 24, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.MissileWarning | RadarFunction.FireControl | RadarFunction.BallisticTracking, airDefenseSystemId: "hq9", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("hq9_tel", "HQ-9 发射车", "中国", "2000–至今", UnitKind.LongRangeSam, 165, 55, 0, 2.8, false, false, 8, L(("hq9", 8)), ["hq9"], "HQ-9 独立发射车；交战依赖同系统指挥和 HT-233 雷达。", MissileThreatSource, 4, 2, airDefenseSystemId: "hq9", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("arrow_c2", "Arrow 武器系统指挥/火控节点", "以色列", "1998–至今", UnitKind.CommandVehicle, 230, 0, 0, 3.2, false, false, 0, [], [], "Arrow 反导系统的 C2/火控节点；不将其内部软件或未公开子系统伪造成独立车辆。", ArrowSource, dataLinkJammingResistance: .62, airDefenseSystemId: "arrow", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("arrow_green_pine", "Arrow Green Pine 弹道导弹预警/火控雷达", "以色列", "1998–至今", UnitKind.Radar, 260, 0, 520, 3.7, false, false, 0, [], [], "IAI 公开确认 Green Pine 是 Arrow Weapon System 的 L 波段弹道导弹预警、跟踪、分类与反导火控支援雷达；距离/通道是透明游戏尺度。", GreenPineSource, radarTrackChannels: 48, radarBand: RadarBand.L, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.MissileWarning | RadarFunction.BallisticTracking | RadarFunction.FireControl, radarRotationPeriodSeconds: 2.0, radarBeamWidthDegrees: 24, dataLinkJammingResistance: .60, airDefenseSystemId: "arrow", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("arrow2_launcher", "Arrow 2 发射单元", "以色列", "1998–至今", UnitKind.LongRangeSam, 250, 0, 0, 3.2, false, false, 8, L(("arrow2", 8)), ["arrow2"], "Arrow 2 的独立发射单元；导弹、损伤与补给独立计算，交战依赖同系统 C2 与 Green Pine。", ArrowSource, 6, 2, dataLinkJammingResistance: .48, airDefenseSystemId: "arrow", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("arrow3_launcher", "Arrow 3 发射单元", "以色列", "2017–至今", UnitKind.LongRangeSam, 270, 0, 0, 3.4, false, false, 6, L(("arrow3", 6)), ["arrow3"], "Arrow 3 的独立发射单元；外大气层拦截弹库存、损伤与补给按节点保存，交战依赖同系统 C2 与 Green Pine。", ArrowSource, 6, 2, dataLinkJammingResistance: .50, airDefenseSystemId: "arrow", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("gmd_gfc", "GMD Fire Control 指挥/火控节点", "美国", "2004–至今", UnitKind.CommandVehicle, 290, 0, 0, 4.0, false, false, 0, [], [], "MDA 公开说明 GMD Fire Control 接收卫星和地面雷达数据、完成 C2/BMC 并支援 GBI 拦截；它不被伪造为一部不存在的搜索雷达。", GmdSource, dataLinkJammingResistance: .68, airDefenseSystemId: "gmd", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("gmd_sensor_gateway", "GMD 地面传感器/通信接入节点", "美国", "2004–至今", UnitKind.Radar, 260, 0, 1000, 4.2, false, false, 0, [], [], "GMD 的 Ground Support & Fire Control 系统将全球部署的传感器、通信网络和火控节点接入拦截链。本节点只表现该可受损的地面接入功能；探测/通道是游戏尺度，绝不声称单一专属雷达的保密指标。", GmdSource, radarTrackChannels: 96, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.MissileWarning | RadarFunction.BallisticTracking | RadarFunction.FireControl, radarRotationPeriodSeconds: 1.4, radarBeamWidthDegrees: 18, dataLinkJammingResistance: .66, airDefenseSystemId: "gmd", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("gmd_gbi_silo", "GMD Ground-Based Interceptor 发射井组", "美国", "2004–至今", UnitKind.LongRangeSam, 330, 0, 0, 4.5, false, false, 10, L(("gbi", 10)), ["gbi"], "GBI 井组作为独立可受损发射节点；默认十枚只是可编辑的游戏部署组，并非对任何基地固定井数的断言。交战依赖 GFC 与传感器接入节点。", GmdSource, 10, 2, dataLinkJammingResistance: .54, airDefenseSystemId: "gmd", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("davids_sling_c2", "David's Sling 指挥控制中心", "以色列", "2017–至今", UnitKind.CommandVehicle, 185, 0, 0, 2.8, false, false, 0, [], [], "Rafael 公开说明 David's Sling 由雷达、任务规划用指挥控制系统与发射架组成；此条目为其中 C2 节点。", "https://www.rafael.co.il/wp-content/uploads/2025/02/Refael_ENGLISH100225MINA_All_compressed.pdf", dataLinkJammingResistance: .56, airDefenseSystemId: "davids_sling", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("davids_sling_radar", "David's Sling 探测/跟踪雷达", "以色列", "2017–至今", UnitKind.Radar, 210, 0, 260, 3.0, false, false, 0, [], [], "Rafael 公开说明该系统包含用于威胁发现与跟踪的雷达；型号与保密细节不作推断，距离与通道是游戏尺度。", "https://www.rafael.co.il/wp-content/uploads/2025/02/Refael_ENGLISH100225MINA_All_compressed.pdf", radarTrackChannels: 48, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.MissileWarning | RadarFunction.BallisticTracking | RadarFunction.FireControl, radarRotationPeriodSeconds: 1.8, radarBeamWidthDegrees: 28, dataLinkJammingResistance: .54, airDefenseSystemId: "davids_sling", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("davids_sling_launcher", "David's Sling Stunner 发射架", "以色列", "2017–至今", UnitKind.LongRangeSam, 230, 0, 0, 3.0, false, false, 12, L(("stunner", 12)), ["stunner"], "Stunner 发射架独立保存弹药和受损状态；自动交战依赖同系统指挥中心与雷达。", RafaelSource, 8, 2, dataLinkJammingResistance: .44, airDefenseSystemId: "davids_sling", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("buk_m1", "Buk-M1", "苏联/俄罗斯", "1983–至今", UnitKind.MediumRangeSam, 200, 65, 85, 2.8, false, false, 4, L(("buk", 4)), ["buk"], "自行中程防空系统；该条目限定为带本车雷达/火控的 TELAR 自主火力单元，而不是整套营。公开底盘道路机动量级用于手动航路。", RosoboronexportSource, 2, 2, airDefenseSystemId: "buk_m1", airDefenseRole: AirDefenseComponentRole.AutonomousFireUnit),
        U("hq16_cp", "HQ-16 指挥/火力分配节点", "中国", "2011–至今", UnitKind.CommandVehicle, 155, 55, 0, 2.6, false, false, 0, [], [], "HQ-16 的独立指挥/火力分配节点。", MissileThreatSource, dataLinkJammingResistance: .48, airDefenseSystemId: "hq16", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("hq16_mfr", "HQ-16 多功能雷达节点", "中国", "2011–至今", UnitKind.Radar, 175, 50, 90, 2.9, false, false, 0, [], [], "HQ-16 的物理搜索/火控雷达节点；未公开的具体型号、频段与算法不被伪造。", MissileThreatSource, radarTrackChannels: 18, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl | RadarFunction.MissileWarning, airDefenseSystemId: "hq16", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("hq16_tel", "HQ-16 发射车", "中国", "2011–至今", UnitKind.MediumRangeSam, 150, 55, 0, 2.5, false, false, 12, L(("hq16", 12)), ["hq16"], "HQ-16 独立发射车；每车独立耗弹与受损，发射依赖同系统 C2 和多功能雷达。", MissileThreatSource, 4, 2, airDefenseSystemId: "hq16", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("grifo_c2", "GRIFO/CAMM-ER 指挥控制节点", "意大利", "2020年代–至今", UnitKind.CommandVehicle, 155, 55, 0, 2.5, false, false, 0, [], [], "GRIFO/CAMM-ER 网络化火力单元的 C2 节点。", CammSource, dataLinkJammingResistance: .50, airDefenseSystemId: "grifo_camm_er", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("grifo_radar", "GRIFO/CAMM-ER 搜索/火控雷达", "意大利", "2020年代–至今", UnitKind.Radar, 170, 50, 85, 2.8, false, false, 0, [], [], "GRIFO/CAMM-ER 的物理传感器/火控节点；未公开的雷达具体型号不作为事实填充。", CammSource, radarTrackChannels: 20, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, airDefenseSystemId: "grifo_camm_er", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("grifo_camm_er_launcher", "GRIFO/CAMM-ER 独立发射架", "意大利", "2020年代–至今", UnitKind.MediumRangeSam, 150, 55, 0, 2.4, false, false, 12, L(("camm_er", 12)), ["camm_er"], "CAMM-ER 独立发射架；多目标交战由存活的同系统 C2/雷达分配，单架自行保存弹药。", CammSource, 4, 2, airDefenseSystemId: "grifo_camm_er", airDefenseRole: AirDefenseComponentRole.Launcher),

        // 英国 Sky Sabre 的公开描述明确区分 Giraffe 雷达、BMC4I 指挥中心、
        // Land Ceptor 发射车和两辆火力单元保障车。CAMM 与 CAMM-ER 分开建模，
        // 避免把 25 km 级 Land Ceptor 误标为 45 km 级 CAMM-ER。
        U("sky_sabre_bmc4i", "Sky Sabre BMC4I 指挥/通信车", "英国", "2021–至今", UnitKind.CommandVehicle, 160, 55, 0, 2.8, false, false, 0, [], [], "英国陆军公开描述的 Sky Sabre Battle Management and C4I 节点；连接 Giraffe 雷达与 Land Ceptor 发射车，提供公开的战术数据链协同能力，不携带导弹。", SkySabreSource, dataLinkJammingResistance: .60, airDefenseSystemId: "sky_sabre", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("sky_sabre_giraffe", "Sky Sabre Giraffe Agile Multi Beam 雷达车", "英国/瑞典", "2021–至今", UnitKind.Radar, 175, 45, 120, 3.2, false, false, 0, [], [], "英国陆军公开说明 Sky Sabre 的 Giraffe Agile Multi Beam 3D 雷达可 360° 搜索约 120 km，并为低空目标提供抬高桅杆的视线优势；精确波形和抗干扰门限不作推断。", SkySabreSource, radarTrackChannels: 24, radarBand: RadarBand.C, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.MissileWarning | RadarFunction.FireControl, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.0, radarBeamWidthDegrees: 30, dataLinkJammingResistance: .54, airDefenseSystemId: "sky_sabre", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("sky_sabre_land_ceptor", "Sky Sabre Land Ceptor 发射车", "英国", "2021–至今", UnitKind.MediumRangeSam, 145, 55, 0, 2.3, false, false, 8, L(("camm", 8)), ["camm", "camm_er"], "Land Ceptor 独立发射车；默认八枚 CAMM，挂载编辑器允许切换到兼容的 CAMM-ER。每辆车独立保存耐久与弹药，交战依赖同系统 BMC4I 与 Giraffe 雷达。", LandCeptorSource, 4, 2, dataLinkJammingResistance: .44, airDefenseSystemId: "sky_sabre", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("sky_sabre_support", "Sky Sabre Land Ceptor 火力保障车", "英国", "2021–至今", UnitKind.LogisticsVehicle, 125, 55, 0, 2.4, false, false, 0, [], [], "英国陆军公开说明 Land Ceptor 火力单元包含两辆 support vehicle；这里将其作为独立可受损、可保存的补给节点，不进一步虚构未公开的下属车辆。", LandCeptorSource, dataLinkJammingResistance: .32, airDefenseSystemId: "sky_sabre", airDefenseRole: AirDefenseComponentRole.Logistics),
        // MBDA 公开的 VL MICA 典型单元由 TOC、独立三维雷达和 3–6 架垂直发射架组成；
        // 公开资料没有固定的保障车数量，因此这里拆出真实公开的三类作战节点，不凭空
        // 增加后勤编制。RF/IR 两种 MICA 导引头也作为可编辑的不同地空弹药保留。
        U("vl_mica_toc", "VL MICA 战术作战中心（TOC）", "法国/多国", "2000年代–至今", UnitKind.CommandVehicle, 155, 55, 0, 2.7, false, false, 0, [], [], "VL MICA 的车辆式 TOC/排指挥所，负责火力分配、任务规划和发射架/雷达协调，不携带拦截弹。", VlMicaSource, dataLinkJammingResistance: .56, airDefenseSystemId: "vl_mica", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("vl_mica_radar", "VL MICA 三维搜索/火控雷达车", "法国/多国", "2000年代–至今", UnitKind.Radar, 165, 55, 120, 3.0, false, false, 0, [], [], "VL MICA 公开架构中的独立三维雷达车；具体用户可选不同雷达型号，游戏只保留公开的独立传感器角色和 360° 交战链。", VlMicaSource, radarTrackChannels: 24, radarBand: RadarBand.C, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl | RadarFunction.MissileWarning, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 2.4, radarBeamWidthDegrees: 32, dataLinkJammingResistance: .50, airDefenseSystemId: "vl_mica", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("vl_mica_launcher", "VL MICA 垂直发射车", "法国/多国", "2000年代–至今", UnitKind.MediumRangeSam, 140, 65, 0, 2.4, false, false, 4, L(("vl_mica_rf", 2), ("vl_mica_ir", 2)), ["vl_mica_rf", "vl_mica_ir"], "独立车辆式 VL MICA 垂直发射架；默认混装两枚 RF 和两枚 IR，发射架、弹药和损伤单独保存，交战依赖同系统 TOC 与三维雷达。", VlMicaSource, 4, 1, dataLinkJammingResistance: .43, airDefenseSystemId: "vl_mica", airDefenseRole: AirDefenseComponentRole.Launcher),
        // Rafael 的公开资料把 SPYDER All-in-One 明确描述为雷达与发射器集成在同一车体；
        // 因此它作为一辆 IntegratedFireUnit 保留，不把同一辆车拆成虚构 C2/雷达车。
        U("spyder_all_in_one", "SPYDER All-in-One 轮式近程防空车", "以色列", "2020年代–至今", UnitKind.ShortRangeSam, 155, 90, 50, 2.6, false, false, 4, L(("i_derby_sr", 2), ("python5_sam", 2)), ["i_derby_sr", "python5_sam"], "Rafael 公开的 All-in-One 方案：车顶雷达和导弹发射器集成在同一机动平台，可在行进中工作。它保留为单车集成火力单元，能独立搜索、跟踪和发射；该车不被假设具备电子攻击吊舱。", SpyderSource, 2, 1, 8, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 1.7, radarBeamWidthDegrees: 36, dataLinkJammingResistance: .40, airDefenseSystemId: "spyder_aio", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        // 美国陆军公开的 MEADS 试验配置明确列出战斗管理、360° 搜索雷达、360° MFCR
        // 和轻型发射车；这些是不同物理节点，因此逐车建模。PAC-3 MSE 是现有弹药条目。
        U("meads_toc", "MEADS 战术作战中心", "美国/德国/意大利", "2010年代–至今", UnitKind.CommandVehicle, 165, 85, 0, 2.8, false, false, 0, [], [], "MEADS 分布式战斗管理与通信节点；接收搜索/MFCR 航迹并向轻型发射车分配 PAC-3 MSE 交战任务。", MeadsSource, dataLinkJammingResistance: .64, airDefenseSystemId: "meads", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("meads_surveillance_radar", "MEADS 360° 监视雷达", "美国/德国/意大利", "2010年代–至今", UnitKind.Radar, 190, 85, 300, 3.8, false, false, 0, [], [], "MEADS 独立 360° 监视雷达，负责远距搜索和弹道/低空威胁预警；频段细节未公开，游戏不伪造具体波形。", MeadsSource, radarTrackChannels: 40, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.MissileWarning | RadarFunction.BallisticTracking, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 3.0, radarBeamWidthDegrees: 30, dataLinkJammingResistance: .54, airDefenseSystemId: "meads", airDefenseRole: AirDefenseComponentRole.SearchRadar),
        U("meads_mfcr", "MEADS 多功能火控雷达（MFCR）", "美国/德国/意大利", "2010年代–至今", UnitKind.Radar, 185, 85, 180, 3.5, false, false, 0, [], [], "MEADS 360° 多功能火控雷达；公开试验资料说明其可在监视雷达未接入时承担搜索与火控，因此独立作为多功能雷达节点。", MeadsSource, radarTrackChannels: 24, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl | RadarFunction.BallisticTracking | RadarFunction.Identification, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 1.5, radarBeamWidthDegrees: 24, dataLinkJammingResistance: .56, airDefenseSystemId: "meads", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("meads_launcher", "MEADS 轻型 PAC-3 MSE 发射车", "美国/德国/意大利", "2010年代–至今", UnitKind.LongRangeSam, 155, 85, 0, 2.7, false, false, 8, L(("pac3_mse", 8)), ["pac3_mse"], "MEADS 轻型机动发射车；默认八枚 PAC-3 MSE，弹药和损伤独立保存，交战依赖同系统 TOC 与搜索/MFCR 节点。", MeadsSource, 4, 2, dataLinkJammingResistance: .48, airDefenseSystemId: "meads", airDefenseRole: AirDefenseComponentRole.Launcher),
        // ASELSAN 公开资料给出 KORKUT 的双联 35mm 炮塔与 KKA/SSA 两类车辆；SSA
        // 自带跟踪雷达/光电，因此归为 NetworkedFireUnit，KKA 被毁后仍保留本车自卫。
        U("korkut_kka", "KORKUT KKA 指挥/搜索车", "土耳其", "2010年代–至今", UnitKind.CommandVehicle, 145, 65, 40, 3.1, false, false, 0, [], [], "KORKUT 编组的指挥与三维搜索节点，向最多三辆 SSA 分配目标；本条目不携带 35mm 炮。", KorkutSource, radarTrackChannels: 12, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 2.5, radarBeamWidthDegrees: 40, dataLinkJammingResistance: .44, airDefenseSystemId: "korkut", airDefenseRole: AirDefenseComponentRole.CommandPost, airDefenseCoordinationRangeKm: 17),
        U("korkut_ssa", "KORKUT SSA 双联 35mm 自行防空炮车", "土耳其", "2010年代–至今", UnitKind.Spaag, 170, 65, 25, 3.0, false, false, 0, L(("korkut_35mm", 1100)), ["korkut_35mm"], "KORKUT SSA 采用双联 35mm 炮塔、跟踪雷达和光电传感器；公开资料给出每管约 550 发/分，默认 1100 发表示两管的可见弹药池。该车既可接收 KKA 目标分配，也保留本车独立跟踪/射击能力。", KorkutSource, 2, 1, 8, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 1.3, radarBeamWidthDegrees: 35, dataLinkJammingResistance: .32, airDefenseSystemId: "korkut", airDefenseRole: AirDefenseComponentRole.NetworkedFireUnit, airDefenseCoordinationRangeKm: 17),
        // MQ-9A 公开最大空速为 240 KTAS；这里按 444 km/h 写入，而不是把无人机误当作
        // 近音速战斗机。武器仅使用公开的 Hellfire 任务挂载，燃油续航仍是游戏可见预算。
        U("mq9a", "MQ-9A Reaper", "美国/多国", "2007–至今", UnitKind.Aircraft, 92, 444, 165, 1.55, true, false, 7, L(("hellfire", 4)), ["hellfire"], "远程察打一体无人机；NAVAIR 公开资料给出 240 KTAS 最大空速。游戏保留四枚 Hellfire 的公开任务级示例，不虚构未公开的传感器细节。", Mq9Source, 1, 1, defaultAltitudeKm: 7.6, defaultCountermeasureCount: 24, rwrDetectionKm: 150, rwrDetectableBands: [RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 270, rwrEmitterRecognition: RwrEmitterRecognition.Category, fuelEnduranceMinutes: 900, dataLinkJammingResistance: .38),
        U("type03_cp", "03式 Chu-SAM 指挥节点", "日本", "2003–至今", UnitKind.CommandVehicle, 155, 55, 0, 2.4, false, false, 0, [], [], "03式网络化防空系统的独立指挥/火力分配节点。", JapanSamSource, airDefenseSystemId: "type03", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("type03_mfr", "03式 Chu-SAM 多功能雷达", "日本", "2003–至今", UnitKind.Radar, 175, 50, 95, 2.7, false, false, 0, [], [], "03式独立搜索/火控雷达节点；细化性能采用游戏尺度。", JapanSamSource, radarTrackChannels: 18, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, airDefenseSystemId: "type03", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("type03_tel", "03式 Chu-SAM 发射车", "日本", "2003–至今", UnitKind.MediumRangeSam, 150, 55, 0, 2.4, false, false, 6, L(("type03_sam", 6)), ["type03_sam"], "03式独立发射车，依赖同系统指挥与雷达。", JapanSamSource, 3, 2, airDefenseSystemId: "type03", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("kmsam_cp", "KM-SAM 指挥节点", "韩国", "2017–至今", UnitKind.CommandVehicle, 160, 55, 0, 2.5, false, false, 0, [], [], "KM-SAM/Cheongung 的指挥火力分配节点。", MissileThreatSource, airDefenseSystemId: "km_sam", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("kmsam_mfr", "KM-SAM 多功能雷达", "韩国", "2017–至今", UnitKind.Radar, 180, 50, 100, 2.8, false, false, 0, [], [], "KM-SAM 的独立搜索/火控雷达节点。", MissileThreatSource, radarTrackChannels: 20, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.FireControl | RadarFunction.MissileWarning, airDefenseSystemId: "km_sam", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("kmsam_tel", "KM-SAM 发射车", "韩国", "2017–至今", UnitKind.MediumRangeSam, 155, 55, 0, 2.5, false, false, 8, L(("km_sam", 8)), ["km_sam"], "KM-SAM 独立发射车，弹药和损伤按车保存。", MissileThreatSource, 4, 2, airDefenseSystemId: "km_sam", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("akash_cp", "Akash 指挥节点", "印度", "2009–至今", UnitKind.CommandVehicle, 150, 55, 0, 2.6, false, false, 0, [], [], "Akash 的独立 C2 节点。", MissileThreatSource, airDefenseSystemId: "akash", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("akash_radar", "Akash 搜索/火控雷达", "印度", "2009–至今", UnitKind.Radar, 175, 50, 80, 2.9, false, false, 0, [], [], "Akash 的物理搜索/火控雷达节点；雷达细节为透明游戏尺度。", MissileThreatSource, radarTrackChannels: 12, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.FireControl, airDefenseSystemId: "akash", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("akash_tel", "Akash 发射车", "印度", "2009–至今", UnitKind.MediumRangeSam, 150, 55, 0, 2.6, false, false, 8, L(("akash", 8)), ["akash"], "Akash 独立发射车，交战依赖存活的同系统指挥和雷达。", MissileThreatSource, 2, 2, airDefenseSystemId: "akash", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("iris_t_sls_battery", "IRIS-T SLS", "德国", "2010年代–至今", UnitKind.ShortRangeSam, 150, 70, 45, 2.1, false, false, 8, L(("iris_t_sls", 8)), ["iris_t_sls"], "高机动近程防空火力单元；此条目限定为完整车载火力单元，不再代表整套未拆分的营。公开轮式底盘道路机动量级用于手动航路。", IrisTSource, 2, 2, airDefenseSystemId: "iris_t_sls", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("avenger_shorad", "AN/TWQ-1 Avenger", "美国/多国", "1989–至今", UnitKind.ShortRangeSam, 135, 90, 18, 2.1, false, false, 8, L(("f92_stinger", 8), ("m3p_50cal", 300)), ["f92_stinger", "m3p_50cal"], "车载 Stinger 近程防空单元，含 .50 机枪；搜索、瞄准、导弹和机枪由同一物理车组集成。", AvengerSource, 1, 1, airDefenseSystemId: "avenger", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("tor_m1", "Tor-M1", "俄罗斯", "1991–至今", UnitKind.ShortRangeSam, 150, 65, 35, 2.2, false, false, 8, L(("tor", 8)), ["tor"], "近程点防御系统；搜索、跟踪、导弹与火控由一辆履带式战车集成，底盘道路机动量级用于手动航路。", RosoboronexportSource, 2, 2, airDefenseSystemId: "tor_m1", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("pantsir_s1", "Pantsir-S1", "俄罗斯", "2012–至今", UnitKind.ShortRangeSam, 160, 65, 45, 2.3, false, false, 12, L(("pantsir", 12), ("pantsir_30mm", 300)), ["pantsir", "pantsir_30mm"], "弹炮合一近程系统；公开资料确认目标获取雷达可跟踪至多40个目标、具备多功能跟踪雷达与光电系统、最多同时攻击4个目标；只将4映射为同时交战通道，不把搜索航迹数混作火控通道。未公开雷达频段，保留未知；导弹与30mm机炮集成在单车内。", PantsirS1TrackingSource, 4, 1, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, airDefenseSystemId: "pantsir_s1", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("tor_e2", "Tor-E2", "俄罗斯", "2020年代–至今", UnitKind.ShortRangeSam, 158, 65, 42, 2.2, false, false, 16, L(("9m338", 16)), ["9m338"], "ROE 公开展出的近程点防御出口型。搜索、跟踪和发射均为单车集成，因此保留为可独立交战的火力节点；交战通道和雷达数值为透明游戏尺度。", RoeDubai2023Source, 4, 2, 12, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, radarRotationPeriodSeconds: 1.8, radarBeamWidthDegrees: 42, airDefenseSystemId: "tor_e2", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("pantsir_s1m", "Pantsir-S1M", "俄罗斯", "2020年代–至今", UnitKind.ShortRangeSam, 165, 65, 50, 2.3, false, false, 12, L(("pantsir", 12), ("pantsir_30mm", 360)), ["pantsir", "pantsir_30mm"], "ROE 公开展示的弹炮合一近程防空出口型。导弹与 30mm 机炮均可加入自动/手动交战；本条目的数量、通道与耐久是公开用途下的游戏化配置。", RoeIndoDefense2025Source, 3, 1, 10, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, radarRotationPeriodSeconds: 1.7, radarBeamWidthDegrees: 40, airDefenseSystemId: "pantsir_s1m", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("verba_manpads", "Verba 便携式防空小组", "俄罗斯", "2010年代–至今", UnitKind.ShortRangeSam, 72, 14, 7, 1.1, false, false, 4, L(("verba", 4)), ["verba"], "ROE 公开说明的三光谱红外便携式防空系统；一组人员、观察器材和导弹是不可再拆的集成火力单元。", RoeEdex2025Source, 1, 1, airDefenseSystemId: "verba", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("tunguska", "2S6 Tunguska", "苏联/俄罗斯", "1982–至今", UnitKind.ShortRangeSam, 155, 65, 25, 2.8, false, false, 8, L(("tunguska", 8), ("tunguska_30mm", 300)), ["tunguska", "tunguska_30mm"], "自行弹炮合一近程防空系统；雷达、导弹和 30mm 机炮都由同一战车集成。", RosoboronexportSource, 2, 1, airDefenseSystemId: "tunguska", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("gepard", "Flakpanzer Gepard", "德国", "1976–至今", UnitKind.Spaag, 170, 65, 18, 3.0, false, false, 0, L(("gepard", 120)), ["gepard"], "自行防空炮；雷达、火控和双炮均为同一车组的集成火力单元。", "https://www.kmweg.com/systems-products/tracked-vehicles/anti-aircraft-tanks/gepard/", 1, 1, airDefenseSystemId: "gepard", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("type87_spaag", "Type 87 SPAAG", "日本", "1987–至今", UnitKind.Spaag, 170, 60, 18, 3.0, false, false, 0, L(("type87", 120)), ["type87"], "双 35mm 自行防空炮，按本车传感器、火控和火炮一体的集成火力单元部署。", MissileThreatSource, 1, 1, airDefenseSystemId: "type87", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("skyranger30", "Skyranger 30", "德国", "2020年代–至今", UnitKind.Spaag, 175, 80, 20, 2.5, false, false, 0, L(("skyranger_30", 300)), ["skyranger_30"], "现代自行近程防空炮塔；传感器、火控和 AHEAD 炮塔以单车集成火力单元部署。", MbdaSource, 2, 1, airDefenseSystemId: "skyranger30", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("centurion_cram", "Centurion C-RAM / 陆基 Phalanx", "美国", "2005–至今", UnitKind.Spaag, 165, 0, 25, 2.6, false, false, 0, L(("cram_20mm", 1200)), ["cram_20mm"], "陆基 20mm C-RAM 防御炮；搜索/跟踪、火控和六管炮作为一套集成火力单元。", CramSource, 2, 1, airDefenseSystemId: "centurion_cram", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),

        // 车辆级防空编组：以下条目保持独立耐久、弹药和地图符号；完整编组模板会以公开
        // 出口/展示构成一次部署它们。单车部署默认不关联，玩家可在部署时明确选择指挥根。
        U("s400_55k6e_cp", "S-400 55K6E 指挥车", "俄罗斯", "2007–至今", UnitKind.CommandVehicle, 170, 60, 0, 3.0, false, false, 0, [], [], "S-400 编组指挥节点。自身没有拦截弹；发射车需要同系统指挥、搜索和跟踪雷达均存活后才可交战。", RosoboronexportProductionSource, dataLinkJammingResistance: .58, airDefenseSystemId: "s400", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("s400_91n6e_search", "S-400 91N6E 搜索雷达", "俄罗斯", "2007–至今", UnitKind.Radar, 190, 50, 600, 4.4, false, false, 0, [], [], "远程空情/弹道预警搜索雷达；提供搜索与反导预警，不取代编组的 92N6E 火控跟踪职责。", RosoboronexportProductionSource, radarTrackChannels: 48, radarBand: RadarBand.L, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.MissileWarning | RadarFunction.BallisticTracking, dataLinkJammingResistance: .46, airDefenseSystemId: "s400", airDefenseRole: AirDefenseComponentRole.SearchRadar, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("s400_92n6e_track", "S-400 92N6E 跟踪/火控雷达", "俄罗斯", "2007–至今", UnitKind.Radar, 185, 50, 400, 3.8, false, false, 0, [], [], "S-400 编组交战级跟踪/火控雷达；它和指挥车、搜索雷达共同决定发射车是否可交战。", RosoboronexportProductionSource, radarTrackChannels: 12, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.FireControl | RadarFunction.BallisticTracking | RadarFunction.Identification, dataLinkJammingResistance: .54, airDefenseSystemId: "s400", airDefenseRole: AirDefenseComponentRole.TrackingRadar, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("s400_5p85te2_tel", "S-400 5P85TE2 发射车", "俄罗斯", "2007–至今", UnitKind.LongRangeSam, 150, 60, 0, 2.8, false, false, 4, L(("40n6", 2), ("48n6e2", 2)), ["40n6", "48n6e2"], "单独计血量与弹药的 4 联装发射车；必须与同系统指挥车、搜索雷达和火控跟踪雷达联动。", RosoboronexportProductionSource, 2, 2, dataLinkJammingResistance: .42, airDefenseSystemId: "s400", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("s400_22t6e_tl", "S-400 22T6E 运输装填车", "俄罗斯", "2007–至今", UnitKind.LogisticsVehicle, 135, 60, 0, 2.6, false, false, 0, [], [], "S-400 编组保障车辆。编组内至少一辆存活时，耗尽弹药的发射车才可按 10 分钟规则恢复。", RosoboronexportProductionSource, dataLinkJammingResistance: .30, airDefenseSystemId: "s400", airDefenseRole: AirDefenseComponentRole.Logistics),

        // S-500 不能继续作为一个把指挥、预警、空防火控、反导火控和发射车折叠在一起的
        // 图标。公开资料能够识别两辆指挥车、两部获取雷达、两部交战雷达和 77P6 发射车；
        // 下列节点均独立受击、移动、保存及在 NATO 符号系统中显示。
        U("s500_55k6ma_cp", "S-500 55K6MA 指挥车", "俄罗斯", "2020年代–至今", UnitKind.CommandVehicle, 175, 60, 0, 3.1, false, false, 0, [], [], "S-500 的公开指挥/战斗管理节点。它不携带拦截弹，提供编组级指挥联动；保密的任务软件、波形和数据链细节不在游戏中伪造。", S500ComponentsSource, dataLinkJammingResistance: .58, airDefenseSystemId: "s500", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("s500_85zh6_2_cp", "S-500 85Zh6-2 反导指挥车", "俄罗斯", "2020年代–至今", UnitKind.CommandVehicle, 170, 60, 0, 3.0, false, false, 0, [], [], "S-500 公开组成中的反导指挥/控制节点；与 77T6、77P6 组成反导交战链。它作为可独立受击的第二指挥车，而非凭空增加未公开的作战能力。", S500ComponentsSource, dataLinkJammingResistance: .55, airDefenseSystemId: "s500", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("s500_91n6am_search", "S-500 91N6A(M) 远程警戒/战管雷达", "俄罗斯", "2020年代–至今", UnitKind.Radar, 195, 55, 700, 4.5, false, false, 0, [], [], "公开资料列为 S-500 的远程获取与战斗管理雷达，负责远距离空中/弹道预警；距离、通道和判别能力均为透明游戏尺度，不代表保密性能。", S500ComponentsSource, radarTrackChannels: 72, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.MissileWarning | RadarFunction.BallisticTracking, radarRotationPeriodSeconds: 4.8, radarBeamWidthDegrees: 28, dataLinkJammingResistance: .48, airDefenseSystemId: "s500", airDefenseRole: AirDefenseComponentRole.SearchRadar),
        U("s500_96l6tsp_search", "S-500 96L6-TsP 低空获取雷达", "俄罗斯", "2020年代–至今", UnitKind.Radar, 185, 55, 320, 3.8, false, false, 0, [], [], "公开资料列为 S-500 的补充获取雷达，承担中近程及低空警戒。该节点与 91N6A(M) 分开保存；二者任一存活即可满足本游戏的搜索链要求。", S500ComponentsSource, radarTrackChannels: 36, radarBand: RadarBand.C, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.MissileWarning, radarRotationPeriodSeconds: 3.1, radarBeamWidthDegrees: 36, dataLinkJammingResistance: .43, airDefenseSystemId: "s500", airDefenseRole: AirDefenseComponentRole.SearchRadar),
        U("s500_76t6_track", "S-500 76T6 多模式交战雷达", "俄罗斯", "2020年代–至今", UnitKind.Radar, 185, 55, 480, 4.0, false, false, 0, [], [], "公开资料列为针对空气动力学目标的多模式交战/火控雷达。它可打开雷达控制台，并作为独立火控节点决定 77P6 发射车是否可交战。", S500ComponentsSource, radarTrackChannels: 12, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.FireControl | RadarFunction.Identification | RadarFunction.BallisticTracking, radarRotationPeriodSeconds: 1.2, radarBeamWidthDegrees: 12, dataLinkJammingResistance: .55, airDefenseSystemId: "s500", airDefenseRole: AirDefenseComponentRole.TrackingRadar),
        U("s500_77t6_abm_track", "S-500 77T6 反导交战雷达", "俄罗斯", "2020年代–至今", UnitKind.Radar, 190, 55, 600, 4.2, false, false, 0, [], [], "公开资料列为 S-500 的反弹道导弹交战雷达。它与 76T6 分开建模、可被单独摧毁；雷达工作细节未公开，因此只模拟可见的反导建轨/火控职责。", S500ComponentsSource, radarTrackChannels: 16, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.MissileWarning | RadarFunction.BallisticTracking | RadarFunction.FireControl, radarRotationPeriodSeconds: 1.0, radarBeamWidthDegrees: 10, dataLinkJammingResistance: .58, airDefenseSystemId: "s500", airDefenseRole: AirDefenseComponentRole.TrackingRadar),
        U("s500_77p6_tel", "S-500 77P6 运输发射车", "俄罗斯", "2020年代–至今", UnitKind.LongRangeSam, 165, 60, 0, 2.9, false, false, 2, L(("77n6n1", 2)), ["77n6n", "77n6n1", "40n6"], "77P6 是公开资料可识别的两筒运输发射车。默认装载两枚 77N6-N1 反导拦截弹；在部署前挂载/参数编辑中可切换至 77N6-N 或 40N6。每辆车的损伤、剩弹和 10 分钟地面补给独立计算，发射依赖存活的同系统指挥、获取与交战雷达。", S500ComponentsSource, 2, 2, dataLinkJammingResistance: .44, airDefenseSystemId: "s500", airDefenseRole: AirDefenseComponentRole.Launcher),

        // NASAMS 采用分布式 FDC—Sentinel—发射架结构。只有以下可单独部署、受损
        // 和保存的组件化版本；不再提供一个把整个火力单元压缩成单个图标的旧条目。
        U("nasams_fdc", "NASAMS Fire Distribution Center（FDC）", "挪威/美国", "1998–至今", UnitKind.CommandVehicle, 155, 55, 0, 2.8, false, false, 0, [], [], "KONGSBERG Fire Distribution Center 是 NASAMS 的公开 C2 节点，承担传感器/发射架目标分配与数据链协调。它不携带导弹；未公开的波形、软件和抗干扰细节不被伪造。", NasamsSource, dataLinkJammingResistance: .58, airDefenseSystemId: "nasams", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("nasams_mpq64f1", "NASAMS AN/MPQ-64F1 Sentinel 雷达", "美国/挪威", "2000年代–至今", UnitKind.Radar, 150, 45, 75, 3.1, false, false, 0, [], [], "NASAMS 的公开三维 Sentinel 主动雷达节点：探测、跟踪、识别并向火力分配中心/发射架提供火控数据。它是物理多功能雷达，同时满足搜索和火控职责。", NasamsSource, radarTrackChannels: 16, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl | RadarFunction.Identification, radarRotationPeriodSeconds: 2.0, radarBeamWidthDegrees: 40, dataLinkJammingResistance: .52, airDefenseSystemId: "nasams", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("nasams_mml", "NASAMS 多导弹发射架（MML）", "挪威/美国", "2000年代–至今", UnitKind.MediumRangeSam, 135, 55, 0, 2.3, false, false, 6, L(("amraam_er", 4), ("aim9x", 2)), ["amraam", "amraam_er", "aim9x"], "KONGSBERG 公开的 NASAMS MML 可混装 AMRAAM、AMRAAM-ER 与 AIM-9X，单架最多 6 枚待发，并由 FDC 远程控制。这里默认以 4 枚 AMRAAM-ER 与 2 枚 AIM-9X 表示分层挂载；每架独立受击/耗弹，交战依赖存活 FDC 与 Sentinel。", NasamsLauncherSource, 3, 2, dataLinkJammingResistance: .42, airDefenseSystemId: "nasams", airDefenseRole: AirDefenseComponentRole.Launcher),

        // IRIS-T SLM 的三类公开火力单元组件：TOC、TRML-4D 与每辆发射架均为可部署、
        // 可受损、可保存的节点；不再提供折叠所有角色的抽象火力单元。
        U("iris_t_slm_toc", "IRIS-T SLM 战术作战中心（TOC）", "德国", "2022–至今", UnitKind.CommandVehicle, 155, 55, 0, 2.8, false, false, 0, [], [], "IRIS-T SLM 的公开 TOC 指挥节点，负责把传感器、发射架和拦截弹纳入火力分配；它不携带导弹。未公开的 IBMS-FC 内部波形、算法和抗干扰细节不被伪造。", IrisTSLMSystemSource, dataLinkJammingResistance: .58, airDefenseSystemId: "iris_t_slm", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("iris_t_slm_trml4d", "IRIS-T SLM TRML-4D 多功能雷达", "德国", "2022–至今", UnitKind.Radar, 175, 45, 250, 3.4, false, false, 0, [], [], "HENSOLDT 公开的 TRML-4D 是 IRIS-T SLM 的 AESA 多功能雷达：可三维探测、跟踪、识别与分类，公开上限为 250 km / 约 1,500 个目标。它是一个物理雷达节点，同时承担搜索和火控，避免生成虚构的第二部雷达。", Trml4dSource, radarTrackChannels: 32, radarBand: RadarBand.C, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl | RadarFunction.MissileWarning | RadarFunction.Identification, radarRotationPeriodSeconds: 2.0, radarBeamWidthDegrees: 36, dataLinkJammingResistance: .55, airDefenseSystemId: "iris_t_slm", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("iris_t_slm_launcher", "IRIS-T SLM 独立垂直发射架", "德国", "2022–至今", UnitKind.MediumRangeSam, 140, 55, 0, 2.3, false, false, 8, L(("iris_t_slm", 8)), ["iris_t_slm"], "Diehl 公开的网络化、可远程控制独立发射架，最多 8 枚待发。导弹数量、受损和 10 分钟地面补给均按每架独立计算；交战依赖同系统存活 TOC 与 TRML-4D。", IrisTSLMSystemSource, 3, 2, dataLinkJammingResistance: .44, airDefenseSystemId: "iris_t_slm", airDefenseRole: AirDefenseComponentRole.Launcher),

        // MBDA 公开将 SAMP/T NG 列为移动指挥、传感器和最多六架八联装发射架。目录
        // 不再保留把整套 Aster 系统压缩成一辆发射车的 SAMP/T 旧条目。
        U("sampt_ng_mcu", "SAMP/T NG 移动控制单元", "法国/意大利", "2020年代–至今", UnitKind.CommandVehicle, 160, 55, 0, 2.8, false, false, 0, [], [], "MBDA 公开的 SAMP/T NG 移动控制单元；它是火力分配/C2 节点，不携带拦截弹。", "https://www.mbda-systems.com/products/area-protection/aster-family/sampt-ng", dataLinkJammingResistance: .60, airDefenseSystemId: "sampt_ng", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("sampt_ng_mfr", "SAMP/T NG 多功能 AESA 雷达", "法国/意大利", "2020年代–至今", UnitKind.Radar, 185, 45, 210, 3.6, false, false, 0, [], [], "MBDA 公开的 360 度旋转 AESA 多功能传感器单元；未公开的精确频段、通道和抗干扰门限不作为现实参数，目录数值为可见游戏尺度。", "https://www.mbda-systems.com/occar-contracts-eurosam-sampt-ng-systems", radarTrackChannels: 32, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl | RadarFunction.MissileWarning | RadarFunction.BallisticTracking | RadarFunction.Identification, radarRotationPeriodSeconds: 2.1, radarBeamWidthDegrees: 32, dataLinkJammingResistance: .58, airDefenseSystemId: "sampt_ng", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("sampt_ng_launcher", "SAMP/T NG Aster 垂直发射架", "法国/意大利", "2020年代–至今", UnitKind.LongRangeSam, 150, 55, 0, 2.7, false, false, 8, L(("aster30_b1nt", 8)), ["aster30", "aster30_b1nt"], "MBDA 公开说明的八枚待发 Aster 垂直发射架。每架受损、耗弹和补给独立计算，发射依赖同系统移动控制单元和多功能雷达。", "https://www.mbda-systems.com/products/area-protection/aster-family/sampt-ng", 4, 2, dataLinkJammingResistance: .46, airDefenseSystemId: "sampt_ng", airDefenseRole: AirDefenseComponentRole.Launcher),

        // MDA 明确列出 Aegis Ashore 的 SPY-1、火控、垂发与甲板室。这里将它们展开成
        // 独立节点；三个八单元 VLS 只是保留原 24 枚游戏库存的可编辑示例，不宣称为
        // 任何已部署基地的固定真实单元数。
        U("aegis_ashore_deckhouse", "Aegis Ashore 甲板室 / 火控节点", "美国/北约", "2016–至今", UnitKind.CommandVehicle, 290, 0, 0, 4.0, false, false, 0, [], [], "陆基宙斯盾甲板室的战斗管理、显示、处理和火控节点。MDA 公开确认 Aegis Ashore 使用舰载宙斯盾同类组件；内部软件/冷却/供电细节不被伪造。", "https://www.mda.mil/news/gallery_aegis.html", dataLinkJammingResistance: .68, airDefenseSystemId: "aegis_ashore", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("aegis_ashore_spy1", "Aegis Ashore AN/SPY-1D(V) 雷达阵列", "美国/北约", "2016–至今", UnitKind.Radar, 240, 0, 560, 4.3, false, false, 0, [], [], "MDA 公开确认波兰 Aegis Ashore 安装四面 SPY-1D(V) 阵列和火控照射器。它在地图上是一个具 360 度覆盖的物理雷达/火控节点，而不是另造四辆雷达车。", "https://www.mda.mil/news/21news0008.html", radarTrackChannels: 80, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.AirSearch | RadarFunction.FireControl | RadarFunction.MissileWarning | RadarFunction.BallisticTracking | RadarFunction.Identification, radarRotationPeriodSeconds: 1.0, radarBeamWidthDegrees: 18, dataLinkJammingResistance: .64, airDefenseSystemId: "aegis_ashore", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("aegis_ashore_mk41", "Aegis Ashore Mk 41 垂直发射模块", "美国/北约", "2016–至今", UnitKind.LongRangeSam, 180, 0, 0, 3.1, false, false, 8, L(("sm3_iia", 8)), ["sm3_iia"], "Aegis Ashore 的垂直发射节点；每个可编辑模块默认八枚 SM-3 Block IIA。导弹库存/损伤按模块独立计算，发射依赖同系统甲板室与 SPY-1 雷达。", "https://www.mda.mil/news/gallery_aegis.html", 4, 2, dataLinkJammingResistance: .52, airDefenseSystemId: "aegis_ashore", airDefenseRole: AirDefenseComponentRole.Launcher),

        // Rafael 公开资料将 Iron Dome 组成描述为雷达、指挥控制中心和每架 20 枚 Tamir
        // 的发射架。模板车数保持可编辑示例，避免假称所有部队拥有相同的发射阵地规模。
        U("iron_dome_bmc", "Iron Dome 战斗管理中心", "以色列", "2011–至今", UnitKind.CommandVehicle, 150, 55, 0, 2.7, false, false, 0, [], [], "Iron Dome 的公开战斗管理/控制中心：接收雷达航迹、判定受保护区威胁并分配 Tamir。", "https://he.rafael.co.il/wp-content/uploads/2024/01/Refael_Imud_ENGLISH_271223_compressed.pdf", dataLinkJammingResistance: .57, airDefenseSystemId: "iron_dome", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("iron_dome_radar", "Iron Dome 雷达单元", "以色列", "2011–至今", UnitKind.Radar, 175, 45, 100, 3.3, false, false, 0, [], [], "Iron Dome 的公开雷达节点，负责快速发现、识别和分类来袭威胁，并将航迹传给战斗管理中心。精确雷达型号/频段未在此处作为推定事实。", "https://he.rafael.co.il/wp-content/uploads/2024/01/Refael_Imud_ENGLISH_271223_compressed.pdf", radarTrackChannels: 48, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl | RadarFunction.MissileWarning, radarRotationPeriodSeconds: 2.2, radarBeamWidthDegrees: 38, dataLinkJammingResistance: .50, airDefenseSystemId: "iron_dome", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("iron_dome_tamir_launcher", "Iron Dome Tamir 发射架", "以色列", "2011–至今", UnitKind.MediumRangeSam, 145, 55, 0, 2.3, false, false, 20, L(("tamir", 20)), ["tamir"], "Rafael 公开说明每架发射器携带 20 枚拦截弹。每架发射架独立耗弹/受损，交战依赖同系统战斗管理中心和雷达。", "https://he.rafael.co.il/wp-content/uploads/2024/01/Refael_Imud_ENGLISH_271223_compressed.pdf", 8, 2, dataLinkJammingResistance: .42, airDefenseSystemId: "iron_dome", airDefenseRole: AirDefenseComponentRole.Launcher),

        U("patriot_ecs_cp", "Patriot ECS 交战控制站", "美国", "1984–至今", UnitKind.CommandVehicle, 165, 55, 0, 3.0, false, false, 0, [], [], "Patriot 火力单元的交战控制节点；与 MPQ-65 雷达、M903 发射架和保障车分别计算损伤。", PatriotSource, dataLinkJammingResistance: .62, airDefenseSystemId: "patriot", airDefenseRole: AirDefenseComponentRole.CommandPost),
        // MPQ-65 是一个物理雷达节点，不应为了满足“搜索+火控”的规则而在地图上再生成
        // 一部不存在的搜索雷达。MultifunctionRadar 让它以一辆车同时提供两种职责。
        U("patriot_mpq65", "Patriot AN/MPQ-65 搜索/火控雷达", "美国", "1990年代–至今", UnitKind.Radar, 185, 45, 170, 3.6, false, false, 0, [], [], "Patriot 的单部组合式搜索、跟踪和火控雷达；它作为一个真实车辆级节点，同时满足编组的搜索与火控依赖，不会在地图上拆成两部虚构雷达。供电负载 45 kW 与 0.25 km 接入距离是本游戏的透明代理值（公开资料未提供可直接采用的该雷达输入功率），必须与电源直接连接；掉电时不产生新有源雷达测量。", PatriotSource, radarTrackChannels: 32, radarBand: RadarBand.C, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.AirSearch | RadarFunction.FireControl | RadarFunction.BallisticTracking | RadarFunction.Identification, dataLinkJammingResistance: .60, airDefenseSystemId: "patriot", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true) with
        {
            PowerSupplyMode = UnitPowerSupplyMode.ExternalPowerRequired,
            PowerDemandKw = 45.0,
            PowerConnectionRangeKm = 0.25,
            PowerConsumerSystems = PowerConsumerSystem.ActiveRadar | PowerConsumerSystem.FireControl,
            PowerLoadPriority = 100,
            PowerProfileDataStatus = "45 kW 和 0.25 km 为透明游戏代理值；0.05 kWh备用储能与2 kW回充功率是明确游戏代理，公开资料未提供可直接采用的AN/MPQ-65输入功率或UPS参数。",
            PowerBackupCapacityKwh = 0.05,
            PowerInitialBackupKwh = 0.05,
            PowerBackupRechargeKw = 2.0
        },
        U("patriot_m903_pac3", "Patriot M903 PAC-3 MSE 发射架", "美国", "2001–至今", UnitKind.LongRangeSam, 145, 55, 0, 2.6, false, false, 12, L(("pac3_mse", 12)), ["pac3_mse", "mim104c"], "M903 Patriot 发射站单独计算耐久与弹药；公开资料显示其可发射 PAC-3 MSE。本游戏采用 12 枚 MSE 的公开装载上限作为该单车默认方案；其交战仍依赖同系统 ECS 与 MPQ-65 的组合火控能力。", PatriotM903Source, 2, 2, dataLinkJammingResistance: .50, airDefenseSystemId: "patriot", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("patriot_m985_tl", "Patriot M985 运输装填车", "美国", "1984–至今", UnitKind.LogisticsVehicle, 135, 55, 0, 2.7, false, false, 0, [], [], "Patriot 发射单元的运输/装填保障车。其存活是组件级弹药恢复的前提。", PatriotSource, dataLinkJammingResistance: .36, airDefenseSystemId: "patriot", airDefenseRole: AirDefenseComponentRole.Logistics),

        // THAAD 是由火控/通信、X 波段雷达、发射车与保障中心组成的反导连。它不是
        // 可以把“整连”折叠成一个图标的集成车；每个节点以下均可独立部署并保存。
        U("thaad_tfcc", "THAAD TFCC 火控与通信节点", "美国", "2008–至今", UnitKind.CommandVehicle, 170, 55, 0, 3.0, false, false, 0, [], [], "THAAD Tactical Fire Control and Communications（TFCC）是公开资料中的火控、通信和数据管理骨干：连接雷达、发射车与外部指挥节点并生成拦截解算。它不携带导弹；公开资料未给出保密抗干扰波形，因此本游戏不虚构该参数。", ThaadBatteryCompositionSource, airDefenseSystemId: "thaad", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("thaad_bsc", "THAAD Battery Support Center 保障节点", "美国", "2008–至今", UnitKind.LogisticsVehicle, 140, 50, 0, 2.7, false, false, 0, [], [], "美国陆军公开编组中的 battery support center。它作为一个可受击、可单独部署的后勤节点，使完整 THAAD 连的 10 分钟地面补给有真实的保障前提；公开资料没有把其下属发电、冷却和线缆车辆逐一给出固定数量，因此不会凭空拆成更多车辆。", ThaadBatteryCompositionSource, airDefenseSystemId: "thaad", airDefenseRole: AirDefenseComponentRole.Logistics),

        U("bukm2_9s510_cp", "Buk-M2 9S510 指挥车", "俄罗斯", "2008–至今", UnitKind.CommandVehicle, 160, 65, 0, 2.9, false, false, 0, [], [], "Buk-M2 编组指挥车；与搜索雷达、火控雷达和自行发射车建立车辆级联动。", RosoboronexportProductionSource, dataLinkJammingResistance: .48, airDefenseSystemId: "buk_m2", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("bukm2_9s18m1_search", "Buk-M2 9S18M1-3 搜索雷达", "俄罗斯", "2008–至今", UnitKind.Radar, 175, 65, 140, 3.4, false, false, 0, [], [], "Buk-M2 的三维搜索雷达；负责空情发现与低空威胁预警，不单独发射导弹。", RosoboronexportProductionSource, radarTrackChannels: 24, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.MissileWarning, dataLinkJammingResistance: .40, airDefenseSystemId: "buk_m2", airDefenseRole: AirDefenseComponentRole.SearchRadar),
        U("bukm2_9s36_track", "Buk-M2 9S36 跟踪/照射雷达", "俄罗斯", "2008–至今", UnitKind.Radar, 170, 65, 95, 3.1, false, false, 0, [], [], "Buk-M2 的交战级跟踪/照射节点；它为成编部署提供更远的精确交战航迹和目标分配，但不把具备自身雷达的 9A317 自行火力车虚构成必须依附该车才能点火。", BukM2Source, radarTrackChannels: 8, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.FireControl | RadarFunction.Identification, dataLinkJammingResistance: .45, airDefenseSystemId: "buk_m2", airDefenseRole: AirDefenseComponentRole.TrackingRadar),
        U("bukm2_9a317_tel", "Buk-M2 9A317 自行火力车", "俄罗斯", "2008–至今", UnitKind.MediumRangeSam, 150, 65, 75, 2.8, false, false, 4, L(("buk_m2e_sam", 4)), ["buk_m2e_sam"], "ROE 的 Buk-M2E 产品资料明确说明可自主使用带雷达的自行发射火力系统，并给出 3–45 km 的交战包线。因此本条目保留每车独立耐久、4 枚导弹、搜索/火控和本机交战；75 km 搜索、通道、扫描与耐久为透明游戏尺度，而不是未公开的雷达性能。成编时它仍可接受指挥/搜索/跟踪节点的共享航迹，且耗尽导弹后的 10 分钟恢复需要存活的 9T229 保障车。", BukM2Source, 2, 2, 4, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, radarRotationPeriodSeconds: 2.1, radarBeamWidthDegrees: 40, dataLinkJammingResistance: .35, airDefenseSystemId: "buk_m2", airDefenseRole: AirDefenseComponentRole.AutonomousFireUnit) with
        {
            PowerSupplyMode = UnitPowerSupplyMode.SelfPowered,
            PowerProfileDataStatus = "游戏将该自行火力车按自带供电独立运行；具体车载发电与备用储能规格未公开，备用电量未建模。",
            PowerProfileSourceUrl = BukM2Source
        },
        U("bukm2_9t229_tl", "Buk-M2 9T229 运输装填车", "俄罗斯", "2008–至今", UnitKind.LogisticsVehicle, 130, 60, 0, 2.5, false, false, 0, [], [], "Buk-M2 运输/装填保障车辆；完整车辆级展开中的 9A317 自主火力车虽可本机交战，但自动补弹仍依赖这类存活保障节点。", BukM2Source, dataLinkJammingResistance: .28, airDefenseSystemId: "buk_m2", airDefenseRole: AirDefenseComponentRole.Logistics),

        // S-350E 的 50N6E 是一部物理的多功能雷达：公开资料描述其同时承担搜索、
        // 跟踪与导引职责。用 MultifunctionRadar 明确保留这个事实，避免用两个重叠
        // 图标伪造出不存在的“独立搜索车 + 独立火控车”。
        U("s350_50k6e_cp", "S-350E 50K6E 指挥车", "俄罗斯", "2010年代–至今", UnitKind.CommandVehicle, 165, 60, 0, 3.0, false, false, 0, [], [], "S-350E 公开编组的指挥控制节点；不携带拦截弹。", S350CompositionSource, dataLinkJammingResistance: .52, airDefenseSystemId: "s350e", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("s350_50n6e_mfr", "S-350E 50N6E 多功能雷达", "俄罗斯", "2010年代–至今", UnitKind.Radar, 190, 55, 250, 3.9, false, false, 0, [], [], "S-350E 的单部多功能相控阵雷达，公开资料将其描述为搜索、跟踪和导引一体节点；它在编组内同时满足搜索与火控职责。", S350CompositionSource, radarTrackChannels: 16, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl | RadarFunction.BallisticTracking, dataLinkJammingResistance: .56, airDefenseSystemId: "s350e", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("s350_50p6e_tel", "S-350E 50P6E 发射车", "俄罗斯", "2010年代–至今", UnitKind.MediumRangeSam, 150, 60, 0, 2.7, false, false, 12, L(("9m96e2", 12)), ["9m96e2"], "S-350E 12 联装发射车；耐久与弹药独立，交战需要同系统 50K6E 和存活的 50N6E 多功能雷达。", S350CompositionSource, 4, 2, dataLinkJammingResistance: .42, airDefenseSystemId: "s350e", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("s350_50c6e_support", "S-350E 技术保障车", "俄罗斯", "2010年代–至今", UnitKind.LogisticsVehicle, 135, 60, 0, 2.5, false, false, 0, [], [], "S-350E 编组的技术/装填保障节点；至少一辆存活时，发射车才可按全局 10 分钟规则恢复耗尽的拦截弹。", S350CompositionSource, dataLinkJammingResistance: .30, airDefenseSystemId: "s350e", airDefenseRole: AirDefenseComponentRole.Logistics),

        U("fps132", "AN/FPS-132 UEWR", "美国", "2000–至今", UnitKind.Radar, 200, 0, 500, 5.0, false, false, 0, [], [], "UHF 远程弹道导弹预警雷达；游戏中提供远距告警和并行建轨，不把预警航迹直接当作型号识别。", UscgSource, radarTrackChannels: 64, radarBand: RadarBand.Uhf, radarRecognition: RadarRecognitionCapability.TrackOnly, radarFunctions: RadarFunction.MissileWarning | RadarFunction.BallisticTracking),
        U("fps117", "AN/FPS-117", "美国/多国", "1983–至今", UnitKind.Radar, 185, 0, 402, 4.0, false, false, 0, [], [], "L 波段三维远程对空警戒雷达；公开资料给出约 250 英里（402 km）空中监视距离。游戏中可判别大类但不承诺精确型号识别。", Fps117Source, radarTrackChannels: 32, radarBand: RadarBand.L, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch),
        U("tpy4", "AN/TPY-4", "美国/多国", "2022–至今", UnitKind.Radar, 190, 0, 480, 4.0, false, false, 0, [], [], "新一代 S 波段远程防空警戒雷达；目录探测值为游戏地图尺度，可在足够信号质量下提供精确识别。", Tpy4Source, radarTrackChannels: 48, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.AirSearch | RadarFunction.MissileWarning | RadarFunction.BallisticTracking, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("tpy2", "AN/TPY-2（THAAD/BMD 雷达）", "美国/多国", "2004–至今", UnitKind.Radar, 190, 0, 1000, 4.2, false, false, 0, [], [], "AN/TPY-2 是 THAAD 连的 X 波段搜索、跟踪和目标判别雷达，并向拦截弹提供更新航迹。公开资料没有给出可公开直接套用的探测距离、通道或抗干扰门限，因此这些仍是透明游戏尺度；该物理雷达在 THAAD 编组内同时满足搜索与火控职责，不拆成两部虚构雷达。", ThaadBatteryCompositionSource, radarTrackChannels: 96, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.MissileWarning | RadarFunction.BallisticTracking | RadarFunction.FireControl, airDefenseSystemId: "thaad", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("sbx", "Sea-Based X-Band Radar (SBX)", "美国", "2006–至今", UnitKind.Radar, 240, 0, 1600, 5.5, false, false, 0, [], [], "海基 X 波段反导跟踪雷达的陆上抽象部署项；以高精度弹道预警/火控跟踪为主，不把公开性能外推为完整目标型号库。", GmdSource, radarTrackChannels: 128, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.MissileWarning | RadarFunction.BallisticTracking | RadarFunction.FireControl),
        U("nebo_m", "55Zh6M Nebo-M", "俄罗斯", "2011–至今", UnitKind.Radar, 185, 0, 450, 4.0, false, false, 0, [], [], "多波段（含 VHF 米波）预警雷达。游戏以 VHF 长波优势体现对低可探测目标的发现能力，但只提供类别判别。", RosoboronexportSource, radarTrackChannels: 36, radarBand: RadarBand.Vhf, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.MissileWarning),
        U("container", "29B6 Container OTH", "俄罗斯", "2019–至今", UnitKind.Radar, 190, 0, 700, 5.0, false, false, 0, [], [], "HF 短波超视距早期预警雷达的游戏化表示：可跨越常规雷达地平线远距发现，但有近距盲区且仅提供未知航迹。", MissileThreatSource, radarTrackChannels: 60, radarBand: RadarBand.Hf, radarRecognition: RadarRecognitionCapability.TrackOnly, radarFunctions: RadarFunction.AirSearch | RadarFunction.MissileWarning),
        U("jy27a", "JY-27A", "中国", "2010–至今", UnitKind.Radar, 175, 0, 400, 4.0, false, false, 0, [], [], "VHF 米波（长波）预警雷达；游戏中更有利于发现低可探测高空目标，但不替代精确火控识别。", MissileThreatSource, radarTrackChannels: 40, radarBand: RadarBand.Vhf, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch),
        U("sentinel", "AN/MPQ-64 Sentinel", "美国", "1997–至今", UnitKind.Radar, 145, 0, 75, 3.0, false, false, 0, [], [], "X 波段短中程三维雷达；在近距、足够高度与信号质量下可提供精确识别。", SentinelRadarSource, radarTrackChannels: 16, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.AirSearch | RadarFunction.FireControl | RadarFunction.MissileWarning),
        U("giraffe4a", "Giraffe 4A", "瑞典/多国", "2018–至今", UnitKind.Radar, 180, 0, 400, 3.8, false, false, 0, [], [], "S 波段 AESA 多任务远程警戒雷达；公开资料给出最高约 400 km 仪器化空中监视距离，并可为 GBAD 提供交战级航迹。", GiraffeSource, radarTrackChannels: 96, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl | RadarFunction.MissileWarning, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("giraffe_amb", "Giraffe AMB", "瑞典/多国", "2000年代–至今", UnitKind.Radar, 160, 0, 120, 3.1, false, false, 0, [], [], "C 波段机动三维短中程警戒雷达，适用于 VSHORAD/SHORAD 协同；接近目标时可提供交战级精确识别。", GiraffeAmbSource, radarTrackChannels: 32, radarBand: RadarBand.C, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch),

        U("krasukha4", "Krasukha-4 雷达干扰站", "俄罗斯", "2010年代–至今", UnitKind.ElectronicWarfare, 180, 45, 250, 3.5, false, false, 0, [], [], "机动地面雷达电子压制站；游戏中降低受覆盖友军被雷达发现、被雷达制导和被命中的概率，不会造成通信符号失联。", ElectronicWarfareSource, electronicWarfareRadiusKm: 240, electronicWarfareEffect: .22, electronicWarfareFunctions: ElectronicWarfareFunction.RadarNoiseJamming | ElectronicWarfareFunction.ElectronicSupport),
        U("koral_ew", "KORAL 雷达电子攻击系统", "土耳其", "2016–至今", UnitKind.ElectronicWarfare, 170, 55, 200, 3.2, false, false, 0, [], [], "陆基可运输电子支援/雷达电子攻击系统；本游戏将公开电子攻击能力建模为雷达压制覆盖，而非通信符号消失。", KoralSource, electronicWarfareRadiusKm: 190, electronicWarfareEffect: .18, electronicWarfareFunctions: ElectronicWarfareFunction.RadarNoiseJamming | ElectronicWarfareFunction.RadarDeceptionJamming | ElectronicWarfareFunction.ElectronicSupport),
        U("prophet_ew", "AN/MLQ-40 Prophet 雷达电子战节点", "美国", "2000年代–至今", UnitKind.ElectronicWarfare, 150, 50, 110, 2.8, false, false, 0, [], [], "战术电子战/信号情报节点的游戏化表示；本条目提供较小的雷达压制覆盖，不替代通信干扰站。", UscgSource, electronicWarfareRadiusKm: 100, electronicWarfareEffect: .12, electronicWarfareFunctions: ElectronicWarfareFunction.RadarNoiseJamming | ElectronicWarfareFunction.ElectronicSupport),
        U("r330zh", "R-330Zh Zhitel 通信干扰站", "俄罗斯", "2008–至今", UnitKind.ElectronicWarfare, 145, 90, 55, 2.9, false, false, 0, [], [], "移动通信/数据链干扰站。游戏中在公开能力范围的透明抽象下压制敌方战术数据链：覆盖内敌方友军符号会在指挥地图上失联；同时降低覆盖内 GPS/卫星辅助坐标制导弹药的命中率；它不削弱雷达回波。", ElectronicWarfareSource, communicationJammingRadiusKm: 50, communicationJammingEffect: .82, navigationJammingRadiusKm: 50, navigationJammingEffect: .82, electronicWarfareFunctions: ElectronicWarfareFunction.CommunicationsJamming | ElectronicWarfareFunction.NavigationJamming | ElectronicWarfareFunction.ElectronicSupport),
        U("r934b", "R-934B 通信干扰站", "俄罗斯", "1980年代–至今", UnitKind.ElectronicWarfare, 150, 100, 70, 3.1, false, false, 0, [], [], "公开资料描述为 VHF 通信侦察/干扰站。游戏中提供较大范围的通信压制，令覆盖内敌方战术地图的友军单位符号失联；不作为雷达压制器。", R934BSource, communicationJammingRadiusKm: 80, communicationJammingEffect: .76, electronicWarfareFunctions: ElectronicWarfareFunction.CommunicationsJamming | ElectronicWarfareFunction.ElectronicSupport),
        U("borisoglebsk2", "Borisoglebsk-2 通信电子战综合体", "俄罗斯", "2010年代–至今", UnitKind.ElectronicWarfare, 175, 70, 95, 3.4, false, false, 0, [], [], "多站协同的战术通信电子战综合体游戏化条目；其通信压制只影响敌方指挥地图态势符号，不擅自推断或模拟保密电磁参数。", ElectronicWarfareSource, communicationJammingRadiusKm: 100, communicationJammingEffect: .70, electronicWarfareFunctions: ElectronicWarfareFunction.CommunicationsJamming | ElectronicWarfareFunction.ElectronicSupport),
        U("pole21e", "Pole-21E 导航/通信压制站", "俄罗斯", "2010年代–至今", UnitKind.ElectronicWarfare, 135, 45, 70, 2.6, false, false, 0, [], [], "公开出口目录中的区域电子战/导航压制条目。游戏中将其明确区分为通信与导航压制：它影响敌方数据链覆盖，并降低覆盖内 GPS/卫星辅助坐标制导弹药命中率；不冒充雷达噪声干扰器。", RosoboronexportProductionSource, communicationJammingRadiusKm: 65, communicationJammingEffect: .68, navigationJammingRadiusKm: 65, navigationJammingEffect: .68, electronicWarfareFunctions: ElectronicWarfareFunction.CommunicationsJamming | ElectronicWarfareFunction.NavigationJamming),
        U("repellent_patrol", "Repellent-Patrol 反无人机电子战站", "俄罗斯", "2020年代–至今", UnitKind.ElectronicWarfare, 140, 55, 45, 2.4, false, false, 0, [], [], "Rosoboronexport/Rostec 公开说明 Repellent-Patrol 用于压制无人机命令/遥测和卫星导航通道，公开干扰距离为最多 20 km。它不是广域军级数据链干扰站：游戏中只降低覆盖内 GPS/卫星辅助制导弹药的命中率，并保留反无人机控制压制这一独立功能标签；不会让大本营与有人机或地面防空节点整体失联。由于当前目录不把无人机单列成可部署机型，未公开的协议、频段、算法和对无人机的具体效能不被伪造。", RepellentPatrolSource, navigationJammingRadiusKm: 20, navigationJammingEffect: .52, electronicWarfareFunctions: ElectronicWarfareFunction.CounterUavControlJamming | ElectronicWarfareFunction.NavigationJamming | ElectronicWarfareFunction.ElectronicSupport),
        U("gamma_de", "Gamma-DE 三坐标预警雷达", "俄罗斯", "2000年代–至今", UnitKind.Radar, 175, 0, 360, 3.7, false, false, 0, [], [], "公开出口目录中的远程三坐标警戒雷达。它在游戏中负责远程空情搜索和类别级航迹，而不是替代火控跟踪雷达。", RosoboronexportProductionSource, radarTrackChannels: 40, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.MissileWarning),
        U("kasta_2e2", "Kasta-2E2 低空警戒雷达", "俄罗斯", "1980年代–至今", UnitKind.Radar, 145, 55, 95, 3.0, false, false, 0, [], [], "公开出口目录中的低空警戒雷达。游戏中重点提供近地/低空搜索，树林、山脊和雨雾仍会显著压低其航迹质量。", RosoboronexportProductionSource, radarTrackChannels: 20, radarBand: RadarBand.Uhf, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch),
        U("p18_2", "P-18-2 米波预警雷达", "俄罗斯", "2000年代–至今", UnitKind.Radar, 150, 45, 280, 3.6, false, false, 0, [], [], "公开出口目录中的米波预警雷达。VHF 长波模型更有利于远距存在发现，但只输出发现/类别级航迹，不承担精确火控。", RosoboronexportProductionSource, radarTrackChannels: 28, radarBand: RadarBand.Vhf, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.MissileWarning),
        U("antey4000_cp", "Antey-4000 指挥节点", "俄罗斯", "2020年代–至今", UnitKind.CommandVehicle, 185, 55, 0, 3.1, false, false, 0, [], [], "Antey-4000 的独立指挥/火力分配节点。", RosoboronexportProductionSource, airDefenseSystemId: "antey4000", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("antey4000_mfr", "Antey-4000 搜索/火控雷达", "俄罗斯", "2020年代–至今", UnitKind.Radar, 205, 50, 350, 3.4, false, false, 0, [], [], "Antey-4000 的物理搜索/火控雷达节点；公开参数未完整覆盖的细节保留为游戏尺度。", RosoboronexportProductionSource, radarTrackChannels: 36, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.FireControl | RadarFunction.BallisticTracking | RadarFunction.MissileWarning, airDefenseSystemId: "antey4000", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("antey4000_tel", "Antey-4000 发射车", "俄罗斯", "2020年代–至今", UnitKind.LongRangeSam, 175, 55, 0, 3.0, false, false, 6, L(("77n6", 3), ("48n6e2", 3)), ["77n6", "48n6e2"], "Antey-4000 独立发射车；导弹、损伤和补给独立保存。", RosoboronexportProductionSource, 4, 2, airDefenseSystemId: "antey4000", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("viking_buk", "Viking 自主中程防空战斗单元", "俄罗斯", "2010年代–至今", UnitKind.MediumRangeSam, 215, 55, 120, 2.8, false, false, 9, L(("viking_sam", 9)), ["viking_sam"], "ROE 公开说明 Viking（Buk-M3 型出口系统）射程可达 65 km；每辆自行发射安装可同时射击 6 个目标，两个战斗单元组成的火力阵地合计有 18 枚待发导弹，并可自主使用。公开新闻稿没有给出固定雷达频段或独立指挥/搜索/后勤车辆数量，因此本条目不为 RWR 伪造频率，也不把未公开车辆编入模板。探测距离、耐久和速度为透明游戏尺度。", VikingSource, 6, 2, 6, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.FireControl, radarRotationPeriodSeconds: 2.4, radarBeamWidthDegrees: 40, dataLinkJammingResistance: .38, airDefenseSystemId: "viking", airDefenseRole: AirDefenseComponentRole.AutonomousFireUnit),

        // 弹道导弹不再作为 TEL/发射车单位：请通过“部署弹道导弹”直接指定目标。

        U("su25", "Su-25 Frogfoot", "苏联/俄罗斯", "1981–至今", UnitKind.Aircraft, 120, 975, 90, 2.8, true, false, 10, L(("kh29", 2), ("r73", 2), ("gsh30_2", 250)), ["kh29", "r73", "gsh30_2"], "近距支援攻击机，内置 30mm 双管机炮。", RosoboronexportSource, defaultAltitudeKm: 3, defaultCountermeasureCount: 24, loadoutPresets: [P("cas", "近距支援", "以 Kh-29 与近距自卫弹为主。", ("kh29", 4), ("r73", 2), ("gsh30_2", 250)), P("self_defense", "自卫", "减少对地挂载、保留近距空战自卫。", ("kh29", 2), ("r73", 4), ("gsh30_2", 250)), P("strike", "精确打击", "最大化战术对地导弹的挂载。", ("kh29", 6), ("gsh30_2", 250))], sensorModality: SensorModality.PassiveElectroOptical),
        U("su27", "Su-27 Flanker", "苏联/俄罗斯", "1985–至今", UnitKind.Aircraft, 115, 2500, 180, 2.2, true, false, 10, L(("r27er", 4), ("r73", 2), ("gsh301", 150)), ["r27er", "r73", "r77", "gsh301"], "重型制空战斗机，内置 30mm 机炮。", RosoboronexportSource, 2, 2, defaultAltitudeKm: 10, loadoutPresets: [P("intercept", "远程截击", "半主动雷达中程弹与红外近程弹组合。", ("r27er", 6), ("r73", 4), ("gsh301", 150)), P("air_to_air", "主动制空", "以 R-77 为主的多目标对空挂载。", ("r77", 6), ("r73", 4), ("gsh301", 150)), P("balanced", "均衡对空", "主动/半主动雷达弹混合。", ("r27er", 4), ("r77", 2), ("r73", 4), ("gsh301", 150))]),
        U("su30sm", "Su-30SM", "俄罗斯", "2012–至今", UnitKind.Aircraft, 125, 2120, 200, 2.4, true, true, 12, L(("r77", 4), ("r73", 2), ("kh31p", 2), ("sap518", 1), ("gsh301", 150)), ["r77", "r73", "r27er", "kh31p", "kh29", "sap518", "gsh301"], "多用途战斗机，内置 30mm 机炮；可在挂载编辑器中保留 SAP-518 电子战吊舱。", RosoboronexportSource, 2, 2, defaultAltitudeKm: 10, loadoutPresets: [P("multirole", "多功能", "对空、自卫、压制与电子战吊舱混合挂载。", ("r77", 4), ("r73", 2), ("kh31p", 2), ("sap518", 1), ("gsh301", 150)), P("air_to_air", "对空", "制空挂载。", ("r77", 6), ("r73", 4), ("gsh301", 150)), P("air_to_ground", "对地", "对地打击挂载。", ("kh29", 4), ("r73", 2), ("sap518", 1), ("gsh301", 150)), P("sead", "SEAD", "反辐射压制与电子战自卫挂载。", ("kh31p", 4), ("r77", 2), ("r73", 2), ("sap518", 1), ("gsh301", 150))], fuelEnduranceMinutes: 185, dataLinkJammingResistance: .28),
        U("su7bkl", "Su-7BKL Fitter-A", "苏联/华约", "1966–1986", UnitKind.Aircraft, 80, 2120, 35, 2.0, false, false, 6, L(("kh23", 2), ("nr30", 160)), ["kh23", "r3s", "nr30"], "早期超音速战斗轰炸机；公开博物馆资料列出约 2,120 km/h、6 个挂点/约 3,000 kg 外载与双 NR-30 机炮。Kh-23/R-3S 为可编辑的历史时期游戏化挂载。", Su7Source, defaultAltitudeKm: 6),
        U("j7e", "J-7E / 歼-7E", "中国", "1990–至今", UnitKind.Aircraft, 85, 2175, 70, 1.7, false, false, 5, L(("pl5", 2), ("gsh23l", 150)), ["pl5", "gsh23l"], "轻型战斗机，含机炮武器。", MissileThreatSource, defaultAltitudeKm: 9, loadoutPresets: [P("intercept", "截击", "全挂近距红外导弹。", ("pl5", 4), ("gsh23l", 150)), P("patrol", "巡逻", "保留机炮与轻量自卫导弹。", ("pl5", 2), ("gsh23l", 150))]),
        U("su34", "Su-34 Fullback", "俄罗斯", "2014–至今", UnitKind.Aircraft, 145, 1900, 180, 3.1, true, true, 12, L(("kh29", 2), ("kh31p", 2), ("r73", 2), ("khibiny_l175v", 1), ("gsh301", 150)), ["kh29", "kh31p", "r73", "r77", "khibiny_l175v", "gsh301"], "战斗轰炸机，内置 30mm 机炮；可在挂载编辑器中保留 Khibiny 电子战吊舱。", RosoboronexportSource, defaultAltitudeKm: 8, loadoutPresets: [P("multirole", "多功能", "对地、自卫与电子战吊舱混合挂载。", ("kh29", 4), ("kh31p", 2), ("r73", 2), ("khibiny_l175v", 1), ("gsh301", 150)), P("air_to_ground", "对地", "对地打击与电子自卫挂载。", ("kh29", 6), ("r73", 2), ("khibiny_l175v", 1), ("gsh301", 150)), P("sead", "SEAD", "反辐射压制与电子自卫挂载。", ("kh31p", 4), ("r77", 2), ("r73", 2), ("khibiny_l175v", 1), ("gsh301", 150))], fuelEnduranceMinutes: 205, dataLinkJammingResistance: .30, radarFunctions: RadarFunction.AirSearch | RadarFunction.GroundSearch | RadarFunction.FireControl),
        U("mig29", "MiG-29 Fulcrum", "苏联/俄罗斯", "1983–至今", UnitKind.Aircraft, 100, 2450, 110, 2.0, true, false, 6, L(("r27er", 2), ("r73", 2), ("gsh301", 150)), ["r27er", "r73", "r77", "gsh301"], "中型战斗机，内置 30mm 机炮。", MiG29FamilySource, 2, 2, defaultAltitudeKm: 9, loadoutPresets: [P("intercept", "截击", "R-27ER 与 R-73 的传统截击挂载。", ("r27er", 4), ("r73", 2), ("gsh301", 150)), P("active_air_to_air", "主动制空", "R-77 为主的对空挂载。", ("r77", 4), ("r73", 2), ("gsh301", 150)), P("mixed", "混合对空", "主动、半主动与红外导弹混合。", ("r27er", 2), ("r77", 2), ("r73", 2), ("gsh301", 150))]),
        U("mig21bis", "MiG-21bis", "苏联/多国", "1972–至今", UnitKind.Aircraft, 75, 2230, 45, 1.5, false, false, 4, L(("r3s", 2), ("gsh23l", 150)), ["r3s", "gsh23l"], "经典轻型截击机；1980 年代及以后仍广泛服役，含机炮武器。", MiG21FamilySource, defaultAltitudeKm: 9, loadoutPresets: [P("intercept", "截击", "四枚 R-3S 的最大对空配置。", ("r3s", 4), ("gsh23l", 150)), P("patrol", "巡逻", "轻挂载近距截击配置。", ("r3s", 2), ("gsh23l", 150))]),
        U("f4e", "F-4E Phantom II", "美国/多国", "1967–至今", UnitKind.Aircraft, 130, 2370, 105, 2.9, true, false, 9, L(("aim7f", 4), ("aim9l", 4), ("agm65", 1), ("m61a1", 500)), ["aim7f", "aim9l", "agm65", "m61a1"], "多用途战斗轰炸机，内置 M61A1 机炮；默认非机炮挂载按 9 个武器位限制。", UscgSource, 2, 2, defaultAltitudeKm: 9, rwrDetectionKm: 110, rwrDetectableBands: [RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.MissileWarningOnly, rwrCoverageDegrees: 180, loadoutPresets: [P("intercept", "截击", "AIM-7F 与 AIM-9L 的最大对空组合。", ("aim7f", 4), ("aim9l", 4), ("m61a1", 500)), P("strike", "对地", "Maverick 为主、保留近距自卫。", ("agm65", 5), ("aim9l", 2), ("m61a1", 500)), P("escort", "护航", "中程、近程对空弹混合。", ("aim7f", 4), ("aim9l", 4), ("m61a1", 500))]),
        U("f14d", "F-14D Tomcat", "美国", "1991–2006", UnitKind.Aircraft, 135, 2485, 210, 3.2, true, true, 8, L(("aim54c", 4), ("aim7f", 2), ("aim9l", 2), ("m61a1", 500)), ["aim54c", "aim7f", "aim9l", "m61a1"], "舰载截击机，内置 M61A1 机炮。", UscgSource, 2, 2, defaultAltitudeKm: 10, rwrDetectionKm: 220, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, loadoutPresets: [P("fleet_defense", "舰队防空", "AIM-54C 为主的远距舰队截击。", ("aim54c", 6), ("aim9l", 2), ("m61a1", 500)), P("intercept", "分层截击", "Phoenix、Sparrow 与 Sidewinder 分层组合。", ("aim54c", 4), ("aim7f", 2), ("aim9l", 2), ("m61a1", 500)), P("medium_range", "中程空优", "减少 Phoenix、增加 Sparrow。", ("aim54c", 2), ("aim7f", 4), ("aim9l", 2), ("m61a1", 500))]),
        U("f15c", "F-15C Eagle", "美国", "1979–至今", UnitKind.Aircraft, 120, 3018, 220, 2.4, true, true, 8, L(("amraam", 4), ("aim9x", 2), ("alq131v", 1), ("m61a1", 500)), ["amraam", "aim9x", "aim7f", "alq131v", "m61a1"], "制空战斗机，内置 M61A1 机炮；可挂 AN/ALQ-131(V) 电子战吊舱。", F15EagleFactSheetSource, 2, 2, defaultAltitudeKm: 11, rwrDetectionKm: 210, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, loadoutPresets: [P("air_superiority", "制空", "AMRAAM 与 AIM-9X 的最大对空组合。", ("amraam", 6), ("aim9x", 2), ("m61a1", 500)), P("intercept", "截击", "AIM-7F 和 AMRAAM 的分层截击组合。", ("aim7f", 4), ("amraam", 2), ("aim9x", 2), ("m61a1", 500)), P("ecm_patrol", "电子自卫巡逻", "保留电子战吊舱的巡逻配置。", ("amraam", 4), ("aim9x", 2), ("alq131v", 1), ("m61a1", 500))], supportsAutomaticCountermeasureProgram: true),
        U("f15e", "F-15E Strike Eagle", "美国", "1989–至今", UnitKind.Aircraft, 130, F15EPublishedMaximumSpeedKph, 150, 2.7, true, true, 15, L(("amraam", 8), ("m61a1", 500)), ["amraam", "aim120d", "aim9l", "aim9x", "aim7f", "agm65", "agm88", "agm158c", "jassm_er", "gbu31", "gbu38", "gbu54", "m61a1"], "双座远程双用途战斗机，内置20毫米机炮。USAF事实表列出8枚AIM-120或4枚AIM-9加4枚AIM-120；默认使用8枚AMRAAM并保留500发机炮弹药。现有目录没有AIM-9M专用型号，AIM-9L预设仅是可编辑的游戏代表配置。雷达探测距离、生命值、雷达反射特征及RWR距离/方向分辨率均为游戏估值，不是公开实机参数；雷达基线采用机械扫描APG-70。", F15EStrikeEagleFactSheetSource, 2, 2, defaultAltitudeKm: 11, defaultCountermeasureCount: 48, rwrDetectionKm: 160, rwrDetectableBands: [RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: 1.5, radarScanMechanism: RadarScanMechanism.Mechanical, supportsTws: true, supportsAutomaticCountermeasureProgram: true, loadoutPresets: [P("air_superiority", "制空", "USAF公开事实表允许8枚AMRAAM；目录以现有AMRAAM条目表达未指定子型的公开载荷。", ("amraam", 8), ("m61a1", 500)), P("mixed_air", "混合空战", "AIM-9L是现有目录可用的Sidewinder代表型号；公开事实表没有说明对应子型。", ("amraam", 4), ("aim9l", 4), ("m61a1", 500)), P("strike", "对地打击", "USAF称可携带空军库存中的多数对地武器；此预设使用目录中已有的AGM-65游戏模型。", ("agm65", 6), ("aim9l", 2), ("m61a1", 500))], supportsLaserDesignation: true, laserDesignationRangeKm: 20),
        U("f16c", "F-16C Fighting Falcon", "美国/多国", "1984–至今", UnitKind.Aircraft, 100, 2410, 160, 2.0, true, true, 9, L(("amraam", 4), ("aim9x", 2), ("agm88", 2), ("m61a1", 500)), ["amraam", "aim9x", "agm88", "agm65", "agm65b", "agm65h", "agm65d", "agm65e", "agm65f", "agm65g", "agm65k", "alq131v", "m61a1"], "多用途战斗机，内置 M61A1 机炮；可在电子战方案或自定义挂载中选择 AN/ALQ-131(V) 吊舱及公开列出的 AGM-65 分型。", F16FightingFalconFactSheetSource, 2, 2, defaultAltitudeKm: 9, rwrDetectionKm: 190, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, loadoutPresets: [P("multirole", "多功能", "对空、自卫与防空压制混合挂载。", ("amraam", 4), ("aim9x", 2), ("agm88", 2), ("m61a1", 500)), P("air_to_air", "对空", "制空挂载。", ("amraam", 6), ("aim9x", 2), ("m61a1", 500)), P("air_to_ground", "对地", "对地打击与电子自卫挂载。", ("agm65", 4), ("amraam", 2), ("aim9x", 2), ("alq131v", 1), ("m61a1", 500)), P("sead", "SEAD", "防空压制与电子自卫挂载。", ("agm88", 4), ("amraam", 2), ("aim9x", 2), ("alq131v", 1), ("m61a1", 500))], fuelEnduranceMinutes: 145, dataLinkJammingResistance: .26, supportsAutomaticCountermeasureProgram: true),
        U("f22a", "F-22A Raptor", "美国", "2005–至今", UnitKind.Aircraft, 135, 2410, 225, .85, true, true, 8, L(("amraam", 6), ("aim9x", 2), ("m61a2", 480)), ["amraam", "aim9x", "m61a2"], "低可探测制空/多用途战斗机；公开资料列出 6 枚 AIM-120、2 枚 AIM-9 与 480 发 M61A2 的空优挂载。AN/APG-77 为 AESA；公开资料确认可跟踪并攻击多个威胁目标。扫描扇区、重访、波束宽度与通道数仍是游戏尺度/未公开能力，不据此宣称实机数值。", F22Source, 2, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 72, rwrDetectionKm: 260, rwrDetectableBands: [RadarBand.Vhf, RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("f35a", "F-35A Lightning II", "美国/多国", "2015–至今", UnitKind.Aircraft, 125, 1930, 210, .90, true, true, 6, L(("amraam", 2), ("gbu31", 2), ("gau22a", 182)), ["amraam", "aim9x", "gbu31", "gau22a"], "第五代多用途战斗机；公开资料列出内部 GAU-22/A、两枚 AIM-120 与两枚 GBU-31 的标准内部挂载示例。AN/APG-81 为 AESA；公开资料确认其可探测、跟踪、识别并攻击多个威胁目标。扫描扇区、重访、波束宽度与通道数仍是游戏尺度/未公开能力，不据此宣称实机数值。", F35Source, 2, 2, defaultAltitudeKm: 11, defaultCountermeasureCount: 72, rwrDetectionKm: 280, rwrDetectableBands: [RadarBand.Vhf, RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.AllAspect, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("fa18ef", "F/A-18E/F Super Hornet", "美国/澳大利亚/科威特", "2001–至今", UnitKind.Aircraft, 115, 1900, 185, 2.5, true, true, 11, L(("amraam", 4), ("aim9x", 2), ("agm88", 2), ("m61a1", 570)), ["amraam", "aim9x", "agm88", "agm65", "m61a1"], "舰载多用途战斗机；公开资料给出马赫 1.6 级速度与多用途/网络化能力。", F18Source, 2, 2, defaultAltitudeKm: 10, defaultCountermeasureCount: 64, rwrDetectionKm: 215, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("ea18g", "EA-18G Growler", "美国/澳大利亚", "2009–至今", UnitKind.Aircraft, 115, 1900, 220, 2.7, true, true, 5, L(("amraam", 2), ("agm88", 2), ("alq99", 1)), ["amraam", "agm88", "alq99", "alq249_ngj_mb"], "空中电子攻击机；公开资料确认其可挂载 ALQ-99 与后续 NGJ-MB。当前传感器配置采用 APG-79 能力：公开资料确认 SAR 对地成像/目标定位，因此仅在显式 GroundSearch 模式下允许对地接触；精确对地探测距离未公开，目录距离仍为游戏尺度。", GrowlerSource, 2, 2, defaultAltitudeKm: 9, defaultCountermeasureCount: 96, electronicWarfareRadiusKm: 180, electronicWarfareEffect: .20, rwrDetectionKm: 320, rwrDetectableBands: [RadarBand.Vhf, RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.AllAspect, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model, loadoutPresets: [P("electronic_warfare", "电子战", "ALQ-99 电子攻击、自卫与压制挂载。", ("alq99", 1), ("agm88", 2), ("amraam", 2)), P("ngj", "NGJ-MB", "AN/ALQ-249 中频段电子攻击与自卫挂载。", ("alq249_ngj_mb", 1), ("agm88", 2), ("amraam", 2)), P("sead", "SEAD", "防空压制挂载。", ("agm88", 4), ("alq99", 1))], fuelEnduranceMinutes: 150, dataLinkJammingResistance: .72, electronicWarfareFunctions: ElectronicWarfareFunction.RadarNoiseJamming | ElectronicWarfareFunction.RadarDeceptionJamming | ElectronicWarfareFunction.ElectronicSupport | ElectronicWarfareFunction.AntiRadiationSupport, radarFunctions: RadarFunction.AirSearch | RadarFunction.FireControl | RadarFunction.GroundSearch, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("ea6b", "EA-6B Prowler", "美国", "1971–2019", UnitKind.Aircraft, 145, 982, 180, 5.1, true, true, 5, L(("agm88", 2), ("alq99", 3)), ["agm88", "alq99"], "舰载/陆基战术电子攻击机。公开海军资料记录其 AN/ALQ-99 高功率电子攻击系统和 AGM-88 HARM 兼容性；游戏中作为覆盖友军的雷达/通信压制平台。", Ea6BSource, 2, 2, defaultAltitudeKm: 8, defaultCountermeasureCount: 88, electronicWarfareRadiusKm: 200, electronicWarfareEffect: .25, rwrDetectionKm: 285, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.AllAspect, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, fuelEnduranceMinutes: 175, dataLinkJammingResistance: .60, electronicWarfareFunctions: ElectronicWarfareFunction.RadarNoiseJamming | ElectronicWarfareFunction.ElectronicSupport | ElectronicWarfareFunction.AntiRadiationSupport),
        U("ea37b", "EA-37B Compass Call", "美国", "2024–至今", UnitKind.Aircraft, 175, 941, 260, 4.6, true, true, 0, [], [], "宽域空中电磁攻击平台。公开资料明确其可拒止、降级和扰乱通信、信息处理、导航与雷达；游戏中主能力为敌方通信地图失联，并附带有限雷达压制，不对保密任务系统作推断。", Ea37BSource, 2, 2, defaultAltitudeKm: 11, defaultCountermeasureCount: 104, electronicWarfareRadiusKm: 160, electronicWarfareEffect: .12, rwrDetectionKm: 350, rwrDetectableBands: [RadarBand.Hf, RadarBand.Vhf, RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.AllAspect, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model, communicationJammingRadiusKm: 300, communicationJammingEffect: .82, navigationJammingRadiusKm: 300, navigationJammingEffect: .82, fuelEnduranceMinutes: 220, dataLinkJammingResistance: .82, electronicWarfareFunctions: ElectronicWarfareFunction.RadarNoiseJamming | ElectronicWarfareFunction.CommunicationsJamming | ElectronicWarfareFunction.NavigationJamming | ElectronicWarfareFunction.ElectronicSupport),
        U("ac130u", "AC-130U Spooky", "美国", "1995–至今", UnitKind.Aircraft, 180, Ac130uPublishedMaximumSpeedKph, 80, 5.2, true, true, 0, L(("ac130_105", 80)), ["ac130_105"], "固定翼火力支援机。", Ac130uFactSheetSourceUrl, defaultAltitudeKm: 4),
        U("a10c", "A-10C Thunderbolt II", "美国", "1977–至今", UnitKind.Aircraft, 140, A10cPublishedMaximumSpeedKph, 100, 3.0, true, false, 11, L(("agm65", 4), ("aim9l", 2), ("alq131v", 1), ("gau8a", 800)), ["agm65", "agm65b", "agm65h", "agm65d", "agm65e", "agm65f", "agm65g", "agm65k", "aim9l", "alq131v", "gau8a"], A10cPublishedUnitNotes, A10cFactSheetSource, defaultAltitudeKm: 3, rwrDetectionKm: 180, rwrDetectableBands: [RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.AllAspect, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, loadoutPresets: [P("cas", "近距支援", "Maverick、近距自卫弹与 GAU-8/A 的均衡配置。", ("agm65", 6), ("aim9l", 2), ("gau8a", 800)), P("ecm_cas", "电子自卫支援", "保留 ALQ-131(V) 的近距支援配置。", ("agm65", 4), ("aim9l", 2), ("alq131v", 1), ("gau8a", 800)), P("tank_hunt", "反装甲", "最大化 AGM-65 的反装甲挂载；选择具有公开发射质量的 AGM-65B 子型以支持有限机场弹药补给。", ("agm65b", 9), ("gau8a", 800))], sensorModality: SensorModality.PassiveElectroOptical),
        U("typhoon", "Eurofighter Typhoon / EF-2000", "英国/德国/意大利/西班牙", "2003–至今", UnitKind.Aircraft, 110, 2495, 200, 2.0, true, true, 13, L(("meteor", 4), ("iris_t", 2), ("storm_shadow", 2), ("bk27", 150)), ["meteor", "iris_t", "amraam", "storm_shadow", "bk27"], "台风与 EF-2000 作为同一机型条目，内置 BK-27 机炮。", EurofighterSource, 2, 2, defaultAltitudeKm: 10, rwrDetectionKm: 245, rwrDetectableBands: [RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, loadoutPresets: [P("air_superiority", "制空", "Meteor、AMRAAM 与 IRIS-T 的远近程组合。", ("meteor", 6), ("amraam", 4), ("iris_t", 2), ("bk27", 150)), P("deep_strike", "远程对地", "Storm Shadow 与近距自卫弹组合。", ("storm_shadow", 4), ("meteor", 2), ("iris_t", 2), ("bk27", 150)), P("swing_role", "多用途", "对空与远程对地混合挂载。", ("meteor", 4), ("iris_t", 2), ("storm_shadow", 2), ("bk27", 150))]),
        U("rafale_c", "Rafale C", "法国", "2004–至今", UnitKind.Aircraft, 105, 1912, 190, 2.0, true, true, 14, L(("mica", 4), ("aasm", 4), ("scalp", 2), ("giate30", 125)), ["mica", "aasm", "scalp", "giate30"], "多用途战斗机，内置 30mm 机炮。", MbdaSource, 2, 2, defaultAltitudeKm: 10, rwrDetectionKm: 250, rwrDetectableBands: [RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model, loadoutPresets: [P("air_superiority", "制空", "MICA 的全对空挂载。", ("mica", 10), ("giate30", 125)), P("deep_strike", "远程对地", "SCALP-EG、AASM 与 MICA 自卫组合。", ("scalp", 4), ("aasm", 6), ("mica", 2), ("giate30", 125)), P("multirole", "多功能", "空战、制导炸弹与巡航导弹混合。", ("mica", 4), ("aasm", 6), ("scalp", 2), ("giate30", 125))], radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("gripen_c", "JAS 39 Gripen C", "瑞典/多国", "2005–至今", UnitKind.Aircraft, 95, 2200, 175, 1.8, true, true, 8, L(("meteor", 2), ("iris_t", 2), ("agm65", 2), ("bk27", 120)), ["meteor", "iris_t", "aim9x", "amraam", "agm65", "bk27"], "单座多用途战斗机；Saab 公开资料列出 8 个挂点、BK-27 机炮，并确认 IRIS-T、Meteor 等武器整合。", GripenSource, 2, 2, defaultAltitudeKm: 10, defaultCountermeasureCount: 48, rwrDetectionKm: 250, rwrDetectableBands: [RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model),
        U("b52h", "B-52H Stratofortress", "美国", "1961–至今", UnitKind.Aircraft, 260, B52HPublishedMaximumSpeedKph, 380, 6.8, true, true, 20, L(("agm86c", 8)), ["agm86c", "jassm_er"], "远程重型战略轰炸机；公开资料给出约 31.5 吨混合弹药载荷。", B52Source, 4, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 80),
        U("b1b", "B-1B Lancer", "美国", "1986–至今", UnitKind.Aircraft, 230, 1448, 260, 5.8, true, true, 24, L(("jassm_er", 8)), ["jassm_er", "agm86c"], "远程超音速战略轰炸机。", UscgSource, 4, 2, defaultAltitudeKm: 11, defaultCountermeasureCount: 72),
        U("b2a", "B-2A Spirit", "美国", "1997–至今", UnitKind.Aircraft, 220, 1010, 220, 2.1, true, true, 16, L(("jassm_er", 8)), ["jassm_er"], "低可探测性战略轰炸机。", UscgSource, 4, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 64),
        U("tu95ms", "Tu-95MS Bear", "苏联/俄罗斯", "1981–至今", UnitKind.Aircraft, 250, 925, 360, 7.0, true, true, 16, L(("kh55", 8)), ["kh55", "kh101"], "远程战略轰炸机/巡航导弹载机。", RosoboronexportSource, 4, 2, defaultAltitudeKm: 10, defaultCountermeasureCount: 72),
        U("tu160m", "Tu-160M Blackjack", "苏联/俄罗斯", "1987–至今", UnitKind.Aircraft, 270, 2000, 380, 7.6, true, true, 20, L(("kh101", 8)), ["kh101", "kh55"], "超音速远程战略轰炸机。", "https://rostec.ru/en/media/news/tu-160m-makes-first-flight-with-new-engines/", 4, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 80),
        U("c130j30", "C-130J-30 Super Hercules", "美国/多国", "1999–至今", UnitKind.Aircraft, 210, 675, 0, 4.8, false, false, 0, [], [], "固定翼战术运输机。美国空军国民警卫队 2024 年公开规格给出 C-130J-30 最大载荷 46,700 lb（21,183 kg）、最大起飞质量 164,000 lb（74,389 kg）、空重 88,252 lb（40,030 kg）及最大巡航速度 365 KTAS（675 km/h）；本条目仅把公开最大载荷作为货舱上限，燃油/气动/性能曲线仍标为估算。", C130j30PublishedSpecificationsSourceUrl, defaultAltitudeKm: 7.5, maximumCargoMassKg: 21183, maximumCargoMassDataStatus: "Published maximum payload for C-130J-30: 46,700 lb = 21,183 kg; this is the aircraft's public maximum-payload figure, not a claim that all payload/fuel/runway combinations can simultaneously reach it.", maximumCargoMassSourceUrl: C130j30PublishedSpecificationsSourceUrl),
        U("h6k", "H-6K", "中国", "2010–至今", UnitKind.Aircraft, 220, 1050, 280, 6.2, true, true, 12, L(("kh55", 6)), ["kh55", "kh101"], "远程轰炸机的公开资料游戏化条目。", MissileThreatSource, 3, 2, defaultAltitudeKm: 10, defaultCountermeasureCount: 64),
        U("e3_sentry", "E-3 Sentry AWACS", "美国/北约", "1977–至今", UnitKind.Aircraft, 180, 855, 650, 7.5, true, true, 0, [], [], "空中预警与指挥控制机；无默认攻击挂载，提供 S 波段远程传感器覆盖，空中平台高度会显著扩大低空航迹可见范围。", E3Source, defaultAltitudeKm: 10, defaultCountermeasureCount: 72, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 5, radarBeamWidthDegrees: 30),
        U("e7_wedgetail", "E-7 Wedgetail", "澳大利亚/多国", "2009–至今", UnitKind.Aircraft, 175, 900, 600, 6.5, true, true, 0, [], [], "空中预警与指挥控制机；使用 L 波段长程传感器抽象，空中高度会显著扩大低空航迹可见范围。", UscgSource, defaultAltitudeKm: 10, defaultCountermeasureCount: 64, radarBand: RadarBand.L, radarRecognition: RadarRecognitionCapability.Identify, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.5, radarBeamWidthDegrees: 32),
        U("a50u", "A-50U Mainstay", "俄罗斯", "2011–至今", UnitKind.Aircraft, 180, 800, 600, 7.2, true, true, 0, [], [], "空中预警与指挥控制机。", RosoboronexportSource, defaultAltitudeKm: 10, defaultCountermeasureCount: 64, radarBand: RadarBand.L, radarRecognition: RadarRecognitionCapability.Classify, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 5, radarBeamWidthDegrees: 30),
        U("kj500", "KJ-500", "中国", "2015–至今", UnitKind.Aircraft, 175, 660, 580, 6.8, true, true, 0, [], [], "空中预警与指挥控制机。", MissileThreatSource, defaultAltitudeKm: 9, defaultCountermeasureCount: 64, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.5, radarBeamWidthDegrees: 32),

        U("ah64d", "AH-64D Apache", "美国/多国", "1997–至今", UnitKind.Helicopter, 105, 268.54, 45, 2.6, true, true, 16, L(("hellfire", 16), ("m230", 300)), ["hellfire", "agm114k2", "agm114l5", "agm114n5", "m230"], "美国陆军列出的 AH-64D 作战任务最大速度为 145 kt（268.54 km/h）；未给出对应高度/测试质量条件。含 M230 30mm 链炮。AGM-114K2、AGM-114L-5 与 AGM-114N-5 作为独立型号提供手动挂载选择；默认挂载仍为泛型半主动激光 Hellfire。", "https://www.army.mil/article/137579/AH_64E_APACHE_ATTACK_HELICOPTER/", defaultAltitudeKm: .3, defaultCountermeasureCount: 30),
        U("ka52", "Ka-52 Alligator", "俄罗斯", "2011–至今", UnitKind.Helicopter, 110, 300, 50, 2.8, true, true, 12, L(("vikhr", 8), ("s8_rocket_pod", 2), ("2a42", 460)), ["vikhr", "ataka", "s8_rocket_pod", "2a42"], "ROE 公开 Ka-52 资料列出最多 12 枚 Ataka 或 Vikhr-1、最多 80 枚 S-8、30mm 2A42（460 发）及自卫系统。下列挂载保留这些公开上限；混合方案仅是可见的游戏化挂点配置。", Ka52Source, 2, 2, defaultAltitudeKm: .3, defaultCountermeasureCount: 24, rwrDetectionKm: 145, rwrDetectableBands: [RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 100, radarRotationPeriodSeconds: 1.1, loadoutPresets: [P("multirole", "多功能", "Vikhr-1、S-8 火箭与 30mm 机炮混合挂载。", ("vikhr", 8), ("s8_rocket_pod", 2), ("2a42", 460)), P("air_to_ground", "对地", "最多四个 S-8 火箭弹舱与 Vikhr-1 混合挂载。", ("vikhr", 8), ("s8_rocket_pod", 4), ("2a42", 460)), P("anti_armor", "反装甲", "12 枚 Ataka 反装甲导弹和 30mm 机炮。", ("ataka", 12), ("2a42", 460))], fuelEnduranceMinutes: 140, dataLinkJammingResistance: .24),
        U("mi24p", "Mi-24P Hind", "苏联/多国", "1981–至今", UnitKind.Helicopter, 125, 335, 35, 3.5, false, false, 8, L(("shturm", 8), ("gsh30_2k", 250)), ["shturm", "gsh30_2k"], "固定侧置双管 30mm GSh-30-2K。公开资料未给出本机炮弹药量；目录中的 250 发为游戏化估值，弹道/射程也未作型号级校准。", RosoboronexportSource, defaultAltitudeKm: .25, defaultCountermeasureCount: 16),
        U("mi28nm", "Mi-28NM Havoc", "俄罗斯", "2019–至今", UnitKind.Helicopter, 115, 340, 55, 2.9, true, true, 16, L(("vikhr", 16), ("2a42", 250)), ["vikhr", "2a42"], "Rostec 将 VK-2500P 作为 Mi-28NM 的新动力项目，公布发动机起飞功率 2500 hp、应急功率 2800 hp；未给出本机主旋翼直径或匹配飞行包线。游戏挂载为估值，不代表实机配置或校准。", Mi28nmSource, defaultAltitudeKm: .30, defaultCountermeasureCount: 32),
        U("ch47f", "CH-47F Chinook", "美国/多国", "2007–至今", UnitKind.Helicopter, 150, 160.0 * 1.852, 0, 1.2, false, false, 0, [], [], "CH-47F 重型运输直升机。美国陆军公开资料给出最大巡航 160 kt、空重 24,578 lb、最大总重 50,000 lb，并称可在高温高原环境运送最高 16,000 lb 舱内载荷；该载荷仅作为货舱上限，实际油料/载荷组合仍受最大总重约束。燃油质量、旋翼有效功率比例和完整飞行包线为明确估算。", Ch47fPublishedSpecificationsSourceUrl, defaultAltitudeKm: .3, maximumCargoMassKg: Ch47fPublishedIntraTheaterPayloadKg, maximumCargoMassDataStatus: "Published CH-47F intra-theater payload up to 16,000 lb in high/hot environments; used only as a cargo upper bound, not a guarantee at every fuel/temperature/altitude combination.", maximumCargoMassSourceUrl: Ch47fPublishedSpecificationsSourceUrl, fuelEnduranceMinutes: 150),

        U("hq22_cp", "HQ-22 指挥节点", "中国", "2010年代–至今", UnitKind.CommandVehicle, 165, 55, 0, 2.8, false, false, 0, [], [], "HQ-22 独立指挥/火力分配节点。", MissileThreatSource, airDefenseSystemId: "hq22", airDefenseRole: AirDefenseComponentRole.CommandPost),
        U("hq22_mfr", "HQ-22 搜索/火控雷达", "中国", "2010年代–至今", UnitKind.Radar, 185, 50, 200, 3.0, false, false, 0, [], [], "HQ-22 物理搜索/火控雷达节点。", MissileThreatSource, radarTrackChannels: 24, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.FireControl | RadarFunction.MissileWarning, airDefenseSystemId: "hq22", airDefenseRole: AirDefenseComponentRole.MultifunctionRadar),
        U("hq22_tel", "HQ-22 发射车", "中国", "2010年代–至今", UnitKind.LongRangeSam, 160, 55, 0, 2.7, false, false, 12, L(("hq22_sam", 12)), ["hq22_sam"], "HQ-22 独立发射车，交战依赖同系统 C2 和雷达。", MissileThreatSource, 4, 2, airDefenseSystemId: "hq22", airDefenseRole: AirDefenseComponentRole.Launcher),
        U("buk_m3", "Buk-M3", "俄罗斯", "2016–至今", UnitKind.MediumRangeSam, 225, 65, 120, 2.9, false, false, 9, L(("viking_sam", 9)), ["viking_sam"], "履带式中程防空自主火力单元；此条目限定为带本车雷达/火控的战斗车，不将出口资料未披露的国内编制伪造成完整营。", VikingSource, 6, 2, 6, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 2.8, radarBeamWidthDegrees: 38, airDefenseSystemId: "buk_m3", airDefenseRole: AirDefenseComponentRole.AutonomousFireUnit),
        U("tor_m2", "Tor-M2", "俄罗斯", "2016–至今", UnitKind.ShortRangeSam, 155, 65, 40, 2.2, false, false, 16, L(("9m338", 16)), ["9m338"], "自行近程点防御系统，搜索、跟踪和发射集成于同一战车。", RosoboronexportSource, 4, 2, 12, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 1.8, radarBeamWidthDegrees: 42, airDefenseSystemId: "tor_m2", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("hq17_battery", "HQ-17A", "中国", "2010年代–至今", UnitKind.ShortRangeSam, 150, 60, 35, 2.3, false, false, 8, L(("hq17_sam", 8)), ["hq17_sam"], "履带式近程点防御单元，搜索、跟踪和发射集成于同一车辆。", MissileThreatSource, 2, 2, 10, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 1.8, radarBeamWidthDegrees: 42, airDefenseSystemId: "hq17", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("atlas_rc", "ATLAS-RC / Mistral 3", "法国", "2010年代–至今", UnitKind.ShortRangeSam, 130, 40, 18, 2.0, false, false, 4, L(("mistral3", 4)), ["mistral3"], "Mistral 3 车载近程防空火力单元；光电瞄准与红外导弹均在本车集成。", "https://www.mbda-systems.com/products/force-protection/mistral-family/mistral-3", 2, 1, radarBand: RadarBand.C, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 2.2, radarBeamWidthDegrees: 55, airDefenseSystemId: "atlas_rc", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("2s38_derivatsiya", "2S38 Derivatsiya-PVO", "俄罗斯", "2020年代", UnitKind.Spaag, 175, 70, 25, 2.7, false, false, 0, L(("2a42", 300)), ["2a42"], "30/57mm 级自行防空炮；本车的传感器、火控与炮塔以集成火力单元保存。", RosoboronexportSource, 2, 1, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarRotationPeriodSeconds: 1.6, radarBeamWidthDegrees: 58, airDefenseSystemId: "2s38", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),

        // M-SHORAD 的公开资料将 Stryker、MHR 雷达、Stinger、XM914 30 mm 和 M240
        // 机枪列为同一套机动短程防空平台。它们都安装在一辆真实车体/炮塔上，
        // 因此保留为一个 IntegratedFireUnit，而不是把同一辆车拆成虚构的四辆节点。
        U("m1265_mshorad", "M1265A1 Stryker M-SHORAD", "美国", "2020年代–至今", UnitKind.ShortRangeSam, 180, 95, 35, 2.9, false, false, 4, L(("f92_stinger", 4), ("xm914_30mm", 300), ("m240_762", 600)), ["f92_stinger", "xm914_30mm", "m240_762", "hellfire"], "美国陆军公开装备资料列出 M-SHORAD 在 Stryker A1/DVH 平台上集成 MHR 多任务雷达、4 枚 Stinger、XM914 30 mm 机关炮和 M240 机枪；本条目把这些真实集成设备作为一辆可独立受击、耗弹和补给的近程防空车。", MshoradSource, 2, 1, 8, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 1.6, radarBeamWidthDegrees: 34, dataLinkJammingResistance: .38, airDefenseSystemId: "mshorad", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("mpq53", "AN/MPQ-53 Patriot 雷达", "美国/多国", "1980年代–至今", UnitKind.Radar, 180, 0, 170, 3.6, false, false, 0, [], [], "Patriot 体系火控/搜索雷达的独立传感器节点，可向防空网络提供交战级航迹。", PatriotRadarSource, radarTrackChannels: 48, radarBand: RadarBand.C, radarRecognition: RadarRecognitionCapability.Identify, radarFunctions: RadarFunction.AirSearch | RadarFunction.FireControl | RadarFunction.MissileWarning | RadarFunction.BallisticTracking | RadarFunction.Identification, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: 2.5, radarBeamWidthDegrees: 30),
        U("91n6e", "91N6E 远程警戒雷达", "俄罗斯", "2007–至今", UnitKind.Radar, 190, 0, 570, 4.1, false, false, 0, [], [], "远程预警雷达节点；型号性能仍以公开资料范围做游戏地图尺度化处理。", RosoboronexportSource, radarTrackChannels: 72, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch, radarRotationPeriodSeconds: 5, radarBeamWidthDegrees: 30),
        U("green_pine", "Green Pine / Super Green Pine", "以色列", "1990年代–至今", UnitKind.Radar, 195, 0, 700, 4.2, false, false, 0, [], [], "Arrow 反导体系预警/火控雷达的抽象传感器节点。", GreenPineSource, radarTrackChannels: 80, radarBand: RadarBand.L, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.MissileWarning | RadarFunction.BallisticTracking | RadarFunction.FireControl, radarRotationPeriodSeconds: 5.5, radarBeamWidthDegrees: 28),

        U("su35s", "Su-35S Flanker-E", "俄罗斯", "2014–至今", UnitKind.Aircraft, 130, 2500, 260, 2.5, true, true, 12, L(("r37m", 2), ("r77", 4), ("r73", 2), ("gsh301", 150)), ["r37m", "r77", "r73", "r73e", "r27er", "kh31p", "kh29", "gsh301"], "重型多用途战斗机；默认前向机载雷达扇区用于限制自主发现。", RosoboronexportSource, 3, 2, defaultAltitudeKm: 11, defaultCountermeasureCount: 64, rwrDetectionKm: 260, rwrDetectableBands: [RadarBand.Vhf, RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .8, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("mig31bm", "MiG-31BM Foxhound", "俄罗斯", "2011–至今", UnitKind.Aircraft, 145, 3000, 320, 3.8, true, true, 8, L(("r37m", 4), ("r77", 2), ("gsh23l", 150)), ["r37m", "r77", "r27er", "gsh23l"], "高速远程截击机；对空搜索限定在前向雷达扫描扇区。", RosoboronexportSource, 3, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 56, rwrDetectionKm: 250, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .9),
        U("j10c", "J-10C", "中国", "2018–至今", UnitKind.Aircraft, 105, 2300, 190, 1.9, true, true, 11, L(("pl15", 4), ("pl10", 2), ("pl5", 2), ("gsh23l", 150)), ["pl15", "pl12", "pl10", "pl5", "gsh23l"], "单发多用途战斗机；载弹和传感器均使用公开资料的游戏化配置。", MissileThreatSource, 2, 2, defaultAltitudeKm: 10, defaultCountermeasureCount: 56, rwrDetectionKm: 220, rwrDetectableBands: [RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .85),
        U("j20", "J-20", "中国", "2017–至今", UnitKind.Aircraft, 135, 2100, 240, .95, true, true, 8, L(("pl15", 4), ("pl10", 2)), ["pl15", "pl10", "pl12"], "低可探测制空战斗机；不将游戏雷达/电子战参数等同于保密性能。", MissileThreatSource, 3, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 72, rwrDetectionKm: 270, rwrDetectableBands: [RadarBand.Vhf, RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .75),
        U("mirage2000_5", "Mirage 2000-5", "法国/多国", "1990年代–至今", UnitKind.Aircraft, 100, 2340, 150, 1.8, true, true, 9, L(("mica", 4), ("giate30", 125)), ["mica", "aim9l", "giate30"], "多用途战斗机，配备 30mm 机炮。", MbdaSource, 2, 2, defaultAltitudeKm: 10, defaultCountermeasureCount: 48, rwrDetectionKm: 210, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .9),
        U("f15ex", "F-15EX Eagle II", "美国", "2021–至今", UnitKind.Aircraft, 130, 2660, 250, 2.8, true, true, 12, L(("aim120d", 6), ("aim9x", 2), ("agm158c", 2), ("m61a1", 500)), ["aim120d", "amraam", "aim9x", "agm158c", "agm88", "m61a1"], "新一代 F-15 系列多用途战斗机；任务载荷为游戏化公开配置。F-15EX 使用 APG-82 AESA；同型 APG-82 公开资料说明可同时跟踪多个目标。扫描扇区、重访、波束宽度与通道数仍是游戏尺度/未公开能力，不据此宣称实机数值。", F15ExPublishedSpecificationsSourceUrl, 3, 2, defaultAltitudeKm: 11, defaultCountermeasureCount: 72, rwrDetectionKm: 260, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .75, radarScanMechanism: RadarScanMechanism.PhasedArray, supportsTws: true),
        U("tu22m3", "Tu-22M3 Backfire-C", "苏联/俄罗斯", "1983–至今", UnitKind.Aircraft, 245, 2300, 250, 6.1, true, true, 8, L(("kh55", 4), ("kh31p", 2), ("gsh23l", 250)), ["kh55", "kh101", "kh31p", "gsh23l"], "远程打击/海上打击平台的公开资料游戏化条目。", RosoboronexportSource, 3, 2, defaultAltitudeKm: 11, defaultCountermeasureCount: 72, radarAzimuthDegrees: 100, radarRotationPeriodSeconds: 1.1),
        U("e2d", "E-2D Advanced Hawkeye", "美国/日本/法国", "2014–至今", UnitKind.Aircraft, 160, 650, 520, 5.8, true, true, 0, [], [], "舰载空中预警机；旋转雷达显式采用 360° 搜索和较长重访周期。", UscgSource, defaultAltitudeKm: 9, defaultCountermeasureCount: 56, radarBand: RadarBand.Uhf, radarRecognition: RadarRecognitionCapability.Identify, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 5, radarBeamWidthDegrees: 30),
        U("z10me", "Z-10ME", "中国", "2010年代–至今", UnitKind.Helicopter, 105, 300, 48, 2.5, true, true, 16, L(("vikhr", 12), ("pl5", 2), ("2a42", 250)), ["vikhr", "pl5", "2a42"], "攻击直升机；国防部该页确认双涡轴与球柔性旋翼等定性信息，但未公开本目录所列的数值飞行/探测/挂载参数；这些仍为游戏尺度估值。低空飞行会受到高地、树林与气象的更强遮蔽影响。", Z10meSource, 2, 2, defaultAltitudeKm: .30, defaultCountermeasureCount: 28, radarAzimuthDegrees: 90, radarRotationPeriodSeconds: 1.0),

        // 水面舰艇、航母与潜艇。舷号按同型号、同阵营的部署次序从该舰级首号递增；
        // 公开参数用于分类、航速、武器与传感器量级，具体命中/交战通道仍是透明游戏尺度。
        U("ddg51_flight_iia", "Arleigh Burke Flight IIA", "美国", "1999–至今", UnitKind.Destroyer, 360, 56, 420, 6.3, true, true, 96, L(("sm2mr", 36), ("sm6", 12), ("essm_blk2", 32), ("harpoon_blk2", 8), ("rum139", 8), ("mk45_127", 500), ("phalanx_20", 1500)), ["sm2mr", "sm6", "essm_blk2", "harpoon_blk2", "rum139", "mk48_mod7", "mk45_127", "phalanx_20"], "宙斯盾多任务驱逐舰；公开资料列出 SM 系列、VLA、鱼雷、Mk 45 与 CIWS，并具备 AAW/ASW/ASuW 和 BMD 升级路径。", UsNavyDestroyerSource, 6, 2, 64, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, rwrDetectionKm: 320, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 3.5, radarBeamWidthDegrees: 28, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 55, passiveSonarDetectionKm: 82, sonarSignatureScale: 1.25, hullNumberPrefix: "DDG-", hullNumberStart: 51),
        U("type052d", "Type 052D / 旅洋 III", "中国", "2014–至今", UnitKind.Destroyer, 340, 56, 380, 5.9, true, true, 64, L(("hq16", 32), ("essm_blk2", 24), ("yj18", 8), ("yu6", 6), ("mk45_127", 420), ("phalanx_20", 1200)), ["hq16", "essm_blk2", "yj18", "yu6", "mk45_127", "phalanx_20"], "052D 型导弹驱逐舰的公开资料游戏化条目；相控阵防空、垂直发射、反舰与反潜能力均接入海上自动交战。", ChinaNavalSource, 5, 2, 48, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 280, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 3.8, radarBeamWidthDegrees: 30, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 46, passiveSonarDetectionKm: 70, sonarSignatureScale: 1.18, hullNumberPrefix: "DDG-", hullNumberStart: 172),
        U("type45", "Type 45 Daring", "英国", "2009–至今", UnitKind.Destroyer, 330, 54, 360, 5.7, true, true, 48, L(("aster30", 24), ("camm_er", 24), ("harpoon_blk2", 8), ("mk45_127", 420), ("phalanx_20", 1200)), ["aster30", "camm_er", "harpoon_blk2", "mk45_127", "phalanx_20"], "45 型防空驱逐舰；公开舰级资料所示主任务为区域防空，游戏中保留其舰炮、近防与反舰挂载。", RoyalNavySource, 4, 2, 40, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, rwrDetectionKm: 260, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4, radarBeamWidthDegrees: 30, sonarMode: SonarMode.HullMounted, activeSonarDetectionKm: 38, passiveSonarDetectionKm: 52, sonarSignatureScale: 1.10, hullNumberPrefix: "D", hullNumberStart: 32),
        U("atago", "Atago DDG 177", "日本", "2007–至今", UnitKind.Destroyer, 355, 56, 405, 6.2, true, true, 96, L(("sm2mr", 40), ("sm6", 12), ("essm_blk2", 32), ("harpoon_blk2", 8), ("rum139", 8), ("mk45_127", 500), ("phalanx_20", 1500)), ["sm2mr", "sm6", "essm_blk2", "harpoon_blk2", "rum139", "mk48_mod7", "mk45_127", "phalanx_20"], "爱宕级宙斯盾驱逐舰；以公开的区域防空、弹道导弹防御升级、反舰和反潜任务作为游戏化舰队防空平台。具体弹药分配与传感器数值是明确标注的游戏尺度。", Mk41Source, 6, 2, 64, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, rwrDetectionKm: 315, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 3.4, radarBeamWidthDegrees: 28, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 52, passiveSonarDetectionKm: 80, sonarSignatureScale: 1.24, hullNumberPrefix: "DDG-", hullNumberStart: 177),
        U("project22350", "Project 22350 Admiral Gorshkov", "俄罗斯", "2018–至今", UnitKind.Destroyer, 315, 54, 300, 5.1, true, true, 32, L(("9m96e2", 16), ("p800_oniks", 8), ("3m54", 8), ("ugst", 4), ("phalanx_20", 1000)), ["9m96e2", "p800_oniks", "3m54", "ugst", "phalanx_20"], "22350 型多用途护卫舰；在战略图中按可独立部署的导弹驱逐舰级水面作战单元呈现。其防空、反舰巡航导弹和反潜鱼雷能力共用既有海上自动交战链。", RosoboronexportSource, 4, 2, 32, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 245, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.0, radarBeamWidthDegrees: 32, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 42, passiveSonarDetectionKm: 68, sonarSignatureScale: 1.02, hullNumberPrefix: "F", hullNumberStart: 417),

        U("ticonderoga", "Ticonderoga CG 47", "美国", "1983–至今", UnitKind.Cruiser, 410, 56, 430, 7.0, true, true, 122, L(("sm2mr", 56), ("sm6", 16), ("essm_blk2", 32), ("harpoon_blk2", 8), ("rum139", 12), ("mk45_127", 700), ("phalanx_20", 2200)), ["sm2mr", "sm6", "essm_blk2", "harpoon_blk2", "rum139", "mk48_mod7", "mk45_127", "phalanx_20"], "宙斯盾巡洋舰；公开资料列出 Mk 41、SM、VLA、战斧、Mk 46、Mk 45 与 Phalanx，游戏中添加公开反舰挂载。", UsNavyCruiserSource, 8, 2, 80, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, rwrDetectionKm: 340, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 3.2, radarBeamWidthDegrees: 26, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 52, passiveSonarDetectionKm: 78, sonarSignatureScale: 1.35, hullNumberPrefix: "CG-", hullNumberStart: 52),
        U("type055", "Type 055 Renhai", "中国", "2020–至今", UnitKind.Cruiser, 430, 56, 460, 7.2, true, true, 112, L(("hq16", 48), ("essm_blk2", 32), ("yj18", 12), ("yu6", 8), ("mk45_127", 620), ("phalanx_20", 1800)), ["hq16", "essm_blk2", "yj18", "yu6", "mk45_127", "phalanx_20"], "055 型大型导弹舰；按公开分类在战略图中作为巡洋舰级水面作战舰艇呈现。", ChinaNavalSource, 8, 2, 72, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Identify, rwrDetectionKm: 330, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 3.4, radarBeamWidthDegrees: 28, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 55, passiveSonarDetectionKm: 84, sonarSignatureScale: 1.38, hullNumberPrefix: "CG-", hullNumberStart: 101),
        U("slava", "Project 1164 Slava", "苏联/俄罗斯", "1983–至今", UnitKind.Cruiser, 405, 59, 300, 7.4, true, true, 16, L(("48n6e2", 32), ("p800_oniks", 16), ("ugst", 6), ("mk45_127", 600), ("phalanx_20", 1600)), ["48n6e2", "p800_oniks", "ugst", "mk45_127", "phalanx_20"], "1164 型导弹巡洋舰的公开能力量级条目；重型反舰导弹、区域防空、舰炮与声纳均可参与自动交战。", RosoboronexportSource, 5, 2, 40, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 260, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.2, radarBeamWidthDegrees: 30, sonarMode: SonarMode.HullMounted, activeSonarDetectionKm: 36, passiveSonarDetectionKm: 55, sonarSignatureScale: 1.42, hullNumberPrefix: "CG-", hullNumberStart: 121),
        U("kirov", "Project 1144 Kirov", "苏联/俄罗斯", "1980年代–至今", UnitKind.Cruiser, 470, 58, 360, 9.0, true, true, 20, L(("48n6e2", 48), ("9m96e2", 32), ("p800_oniks", 20), ("ugst", 8), ("mk45_127", 700), ("phalanx_20", 2200)), ["48n6e2", "9m96e2", "p800_oniks", "ugst", "mk45_127", "phalanx_20"], "1144 型重型核动力导弹巡洋舰的公开任务类别游戏化条目：远程区域防空、近程点防御、重型反舰与反潜。未公开或舰艏改装差异没有被当作精确实装表。", RosoboronexportSource, 8, 2, 72, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 335, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwentyFourDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 3.8, radarBeamWidthDegrees: 28, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 54, passiveSonarDetectionKm: 84, sonarSignatureScale: 1.68, hullNumberPrefix: "CG-", hullNumberStart: 1144),

        U("nimitz", "Nimitz CVN 68", "美国", "1975–至今", UnitKind.AircraftCarrier, 900, 56, 250, 13.0, true, true, 0, L(("rim116", 32), ("essm_blk2", 24), ("phalanx_20", 3000)), ["rim116", "essm_blk2", "phalanx_20"], "尼米兹级核动力航母；公开资料列出约 30 节以上航速、65+ 架舰载机及 Sea Sparrow/RAM/Phalanx 自卫配置。", UsNavyCarrierSource, 4, 2, 24, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 260, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.5, radarBeamWidthDegrees: 32, sonarMode: SonarMode.HullMounted, activeSonarDetectionKm: 22, passiveSonarDetectionKm: 34, sonarSignatureScale: 2.0, hullNumberPrefix: "CVN-", hullNumberStart: 68),
        U("liaoning", "Liaoning CV 16", "中国", "2012–至今", UnitKind.AircraftCarrier, 820, 54, 220, 12.0, true, true, 0, L(("hq16", 24), ("phalanx_20", 2600)), ["hq16", "phalanx_20"], "辽宁舰航母的公开资料游戏化条目；作为高价值海上目标和近程自卫平台接入舰队防空/反舰逻辑。", ChinaNavalSource, 3, 2, 20, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 230, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.6, radarBeamWidthDegrees: 34, sonarMode: SonarMode.HullMounted, activeSonarDetectionKm: 18, passiveSonarDetectionKm: 30, sonarSignatureScale: 1.85, hullNumberPrefix: "CV-", hullNumberStart: 16),
        U("queen_elizabeth", "Queen Elizabeth R08", "英国", "2017–至今", UnitKind.AircraftCarrier, 790, 51, 215, 11.2, true, true, 0, L(("phalanx_20", 2400), ("rim116", 24)), ["phalanx_20", "rim116"], "伊丽莎白女王级航空母舰；作为航母级高价值水面目标，具备公开可见的近程自卫量级。", "https://www.royalnavy.mod.uk/equipment/ships/aircraft-carriers/queen-elizabeth-class", 3, 2, 18, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 220, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.8, radarBeamWidthDegrees: 34, sonarMode: SonarMode.HullMounted, activeSonarDetectionKm: 16, passiveSonarDetectionKm: 28, sonarSignatureScale: 1.80, hullNumberPrefix: "R0", hullNumberStart: 8),
        U("gerald_r_ford", "Gerald R. Ford CVN 78", "美国", "2017–至今", UnitKind.AircraftCarrier, 930, 56, 270, 13.4, true, true, 0, L(("rim116", 32), ("essm_blk2", 24), ("phalanx_20", 3200)), ["rim116", "essm_blk2", "phalanx_20"], "福特级核动力航母；作为可部署航空兵投送与高价值海上目标平台，其自卫仅采用公开可见的近程防空/近防游戏尺度。", UsNavyCarrierSource, 4, 2, 26, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, rwrDetectionKm: 270, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 4.3, radarBeamWidthDegrees: 31, sonarMode: SonarMode.HullMounted, activeSonarDetectionKm: 24, passiveSonarDetectionKm: 36, sonarSignatureScale: 2.12, hullNumberPrefix: "CVN-", hullNumberStart: 78),

        U("virginia_ssn", "Virginia SSN 774", "美国", "2004–至今", UnitKind.Submarine, 270, 46, 0, .70, false, false, 0, L(("mk48_mod7", 24), ("harpoon_blk2", 8)), ["mk48_mod7", "harpoon_blk2"], "弗吉尼亚级攻击核潜艇；下潜状态只能由声纳建立航迹，默认装载 Mk 48 鱼雷与公开可见的反舰导弹能力。", "https://www.navy.mil/Resources/Fact-Files/Display-FactFiles/Article/2169558/attack-submarines-ssn/", 3, 2, radarBand: RadarBand.None, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 48, passiveSonarDetectionKm: 96, sonarSignatureScale: .55, hullNumberPrefix: "SSN-", hullNumberStart: 774, submergedDepthKm: .10),
        U("yasen_m", "Yasen-M / Project 885M", "俄罗斯", "2021–至今", UnitKind.Submarine, 285, 46, 0, .82, false, false, 0, L(("ugst", 24), ("3m54", 12), ("p800_oniks", 8)), ["ugst", "3m54", "p800_oniks"], "亚森-M 攻击核潜艇；水下接触、鱼雷与反舰巡航导弹均需先由自身或友军声纳建立航迹。", RosoboronexportSource, 3, 2, radarBand: RadarBand.None, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 46, passiveSonarDetectionKm: 92, sonarSignatureScale: .63, hullNumberPrefix: "K-", hullNumberStart: 560, submergedDepthKm: .11),
        U("kilo6363", "Project 636.3 Kilo", "俄罗斯/多国", "1990年代–至今", UnitKind.Submarine, 220, 38, 0, .76, false, false, 0, L(("ugst", 18), ("3m54", 8)), ["ugst", "3m54"], "636.3 型常规攻击潜艇；下潜时以被动声纳为主，鱼雷和反舰导弹均须先建立声纳接触。", RosoboronexportSource, 2, 2, radarBand: RadarBand.None, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 36, passiveSonarDetectionKm: 76, sonarSignatureScale: .50, hullNumberPrefix: "B-", hullNumberStart: 261, submergedDepthKm: .12),
        U("astute_ssn", "Astute SSN", "英国", "2010年代–至今", UnitKind.Submarine, 255, 54, 0, .62, false, false, 0, L(("mk48_mod7", 24), ("harpoon_blk2", 8)), ["mk48_mod7", "harpoon_blk2"], "机敏级攻击核潜艇；以长程被动声纳接触、重型鱼雷和反舰导弹构成英方水下作战取向的游戏化条目。", RoyalNavySource, 3, 2, radarBand: RadarBand.None, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 46, passiveSonarDetectionKm: 94, sonarSignatureScale: .52, hullNumberPrefix: "S", hullNumberStart: 119, submergedDepthKm: .11),
        U("type093a", "Type 093A Shang", "中国", "2010年代–至今", UnitKind.Submarine, 265, 45, 0, .88, false, false, 0, L(("yu6", 22), ("yj18", 10)), ["yu6", "yj18"], "093A 型攻击核潜艇的公开资料游戏化条目；下潜目标不产生常规雷达航迹，反潜交战依赖声纳。", ChinaNavalSource, 3, 2, radarBand: RadarBand.None, sonarMode: SonarMode.HullAndTowed, activeSonarDetectionKm: 42, passiveSonarDetectionKm: 82, sonarSignatureScale: .68, hullNumberPrefix: "SSN-", hullNumberStart: 407, submergedDepthKm: .10)
    }.Concat(CreateRosoboronexportExpansionUnits())
      .Concat(CreateLegacyAirDefenseExpansionUnits())
      .SelectMany(definition => string.Equals(definition.Id, "f16c", StringComparison.OrdinalIgnoreCase)
          ? new[]
          {
              definition,
              CreateF16Pw229Variant(definition),
              CreateF16Ge129Variant(definition)
          }
          : new[] { definition })
      .ToArray();

    /// <summary>
    /// 预设以相对坐标描述，应用时会生成实际可编辑的地形/天气区。所有地形与天气仍可在
    /// 部署阶段继续叠加或清空；预设不会删除已部署单位。
    /// </summary>
    /// <summary>
    /// 车辆级防空编组。数量是本资料库采用的公开出口/系统构成示例，不把不同国家、
    /// 年份和采购合同的实际编制伪装成一个永远不变的秘密表；部署后每辆车均独立保存、
    /// 受损和补给，并由核心实时检查其联动关系。
    /// </summary>
    public static IReadOnlyList<AirDefenseBatteryTemplate> AirDefenseBatteryTemplates { get; } =
    [
        new AirDefenseBatteryTemplate(
            "s300pmu2_component_fire_unit", "S-300PMU2 组件化火力单元示例", "俄罗斯",
            "一个 83M6E 指挥节点、一部 64N6E 搜索雷达、一部 30N6E2 火控雷达和四辆 5P85SE2 发射车的可编辑示例；不主张为所有实际部队的固定编制。", RosoboronexportSource,
            [new AirDefenseBatteryComponent("s300pmu2_83m6e_cp", 1, 3), new AirDefenseBatteryComponent("s300pmu2_64n6e_search", 1, 5), new AirDefenseBatteryComponent("s300pmu2_30n6e2_track", 1, 7), new AirDefenseBatteryComponent("s300pmu2_5p85se2_tel", 4, 14)], RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "hq9_component_fire_unit", "HQ-9 组件化火力单元示例", "中国",
            "一个指挥节点、一部 HT-233 多功能雷达和四辆独立发射车的可编辑部署示例。", MissileThreatSource,
            [new AirDefenseBatteryComponent("hq9_cp", 1, 3), new AirDefenseBatteryComponent("hq9_ht233_radar", 1, 5), new AirDefenseBatteryComponent("hq9_tel", 4, 14)], RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "hq16_component_fire_unit", "HQ-16 组件化火力单元示例", "中国",
            "一个 C2、一部多功能雷达和三辆独立发射车的可编辑部署示例。", MissileThreatSource,
            [new AirDefenseBatteryComponent("hq16_cp", 1, 3), new AirDefenseBatteryComponent("hq16_mfr", 1, 5), new AirDefenseBatteryComponent("hq16_tel", 3, 13)], RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "grifo_camm_er_component_fire_unit", "GRIFO/CAMM-ER 组件化火力单元示例", "意大利",
            "一个 C2、一部传感器/火控雷达和三架 CAMM-ER 发射架的可编辑部署示例。", CammSource,
            [new AirDefenseBatteryComponent("grifo_c2", 1, 3), new AirDefenseBatteryComponent("grifo_radar", 1, 5), new AirDefenseBatteryComponent("grifo_camm_er_launcher", 3, 13)], RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "sky_sabre_component_fire_unit", "Sky Sabre 组件化火力单元示例", "英国",
            "英国陆军公开结构中的 BMC4I、Giraffe Agile Multi Beam、Land Ceptor 发射车与两辆火力保障车。模板采用 1 个指挥节点、1 部雷达、3 辆各 8 枚 CAMM 的发射车和 2 辆保障车，表示可编辑火力单元示例而非所有部队固定编制。", SkySabreSource,
            [
                new AirDefenseBatteryComponent("sky_sabre_bmc4i", 1, 3),
                new AirDefenseBatteryComponent("sky_sabre_giraffe", 1, 5),
                new AirDefenseBatteryComponent("sky_sabre_land_ceptor", 3, 13),
                new AirDefenseBatteryComponent("sky_sabre_support", 2, 16)
            ]),
        new AirDefenseBatteryTemplate(
            "vl_mica_component_fire_unit", "VL MICA 组件化火力单元示例", "法国/多国",
            "MBDA 公开的典型 VL MICA 单元由一个车辆式 TOC、一个独立三维雷达和 3–6 架垂直发射架组成。模板采用 1 个 TOC、1 部雷达和 3 架各 4 枚混合 RF/IR 导弹的发射车；公开入口没有统一固定保障车辆数，因此不凭空加入后勤车，补给按全局地面规则处理。", VlMicaSource,
            [
                new AirDefenseBatteryComponent("vl_mica_toc", 1, 3),
                new AirDefenseBatteryComponent("vl_mica_radar", 1, 5),
                new AirDefenseBatteryComponent("vl_mica_launcher", 3, 13)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "meads_component_fire_unit", "MEADS 组件化火力单元示例", "美国/德国/意大利",
            "美国陆军公开试验配置列出战斗管理、360° 监视雷达、360° MFCR 与轻型 PAC-3 MSE 发射车。模板部署 1 个 TOC、1 部搜索雷达、1 部 MFCR 和 4 辆各 8 枚的发射车；不把未公开的固定后勤车数写成事实。", MeadsSource,
            [
                new AirDefenseBatteryComponent("meads_toc", 1, 3),
                new AirDefenseBatteryComponent("meads_surveillance_radar", 1, 5),
                new AirDefenseBatteryComponent("meads_mfcr", 1, 7),
                new AirDefenseBatteryComponent("meads_launcher", 4, 14)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "korkut_three_vehicle_platoon", "KORKUT 三炮车编组示例", "土耳其",
            "ASELSAN 公开资料区分 KKA 指挥/搜索车和 SSA 双联 35mm 炮车；模板采用 1 辆 KKA 与 3 辆 SSA，编组内每辆 SSA 仍保留本车雷达/光电自主交战能力。公开入口没有统一固定装填车数量，因此补给按全局地面规则处理。", KorkutSource,
            [
                new AirDefenseBatteryComponent("korkut_kka", 1, 3),
                new AirDefenseBatteryComponent("korkut_ssa", 3, 8)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate("type03_component_fire_unit", "03式 Chu-SAM 组件化火力单元示例", "日本", "一个指挥节点、一部多功能雷达和三辆发射车的可编辑示例。", JapanSamSource,
            [new AirDefenseBatteryComponent("type03_cp", 1, 3), new AirDefenseBatteryComponent("type03_mfr", 1, 5), new AirDefenseBatteryComponent("type03_tel", 3, 13)], RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate("kmsam_component_fire_unit", "KM-SAM 组件化火力单元示例", "韩国", "一个指挥节点、一部多功能雷达和三辆发射车的可编辑示例。", MissileThreatSource,
            [new AirDefenseBatteryComponent("kmsam_cp", 1, 3), new AirDefenseBatteryComponent("kmsam_mfr", 1, 5), new AirDefenseBatteryComponent("kmsam_tel", 3, 13)], RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate("akash_component_fire_unit", "Akash 组件化火力单元示例", "印度", "一个指挥节点、一部搜索/火控雷达和三辆发射车的可编辑示例。", MissileThreatSource,
            [new AirDefenseBatteryComponent("akash_cp", 1, 3), new AirDefenseBatteryComponent("akash_radar", 1, 5), new AirDefenseBatteryComponent("akash_tel", 3, 13)], RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate("antey4000_component_fire_unit", "Antey-4000 组件化火力单元示例", "俄罗斯", "一个指挥节点、一部搜索/火控雷达和三辆发射车的可编辑示例。", RosoboronexportProductionSource,
            [new AirDefenseBatteryComponent("antey4000_cp", 1, 3), new AirDefenseBatteryComponent("antey4000_mfr", 1, 5), new AirDefenseBatteryComponent("antey4000_tel", 3, 13)], RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate("hq22_component_fire_unit", "HQ-22 组件化火力单元示例", "中国", "一个指挥节点、一部搜索/火控雷达和三辆发射车的可编辑示例。", MissileThreatSource,
            [new AirDefenseBatteryComponent("hq22_cp", 1, 3), new AirDefenseBatteryComponent("hq22_mfr", 1, 5), new AirDefenseBatteryComponent("hq22_tel", 3, 13)], RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "s400_export_battery",
            "S-400 公开出口编组示例",
            "俄罗斯",
            "1 辆 55K6E 指挥车、1 部 91N6E 搜索雷达、1 部 92N6E 跟踪/火控雷达、8 辆 5P85TE2 发射车和 4 辆 22T6E 保障车。各组件以公开系统资料的游戏化展开关系部署。",
            RosoboronexportProductionSource,
            [
                new AirDefenseBatteryComponent("s400_55k6e_cp", 1, 3),
                new AirDefenseBatteryComponent("s400_91n6e_search", 1, 5),
                new AirDefenseBatteryComponent("s400_92n6e_track", 1, 6),
                new AirDefenseBatteryComponent("s400_5p85te2_tel", 8, 14),
                new AirDefenseBatteryComponent("s400_22t6e_tl", 4, 18)
            ]),
        new AirDefenseBatteryTemplate(
            "s350e_public_4_tel_battery",
            "S-350E Vityaz 公开四发射车编组",
            "俄罗斯",
            "1 辆 50K6E 指挥车、1 部 50N6E 多功能搜索/火控雷达、4 辆 50P6E 发射车和 1 辆技术保障车。公开资料显示该系统可按任务配置 1–8 辆发射车；此处选用可审计的四车示例，而非声称所有用户均采用同一编制。",
            S350CompositionSource,
            [
                new AirDefenseBatteryComponent("s350_50k6e_cp", 1, 3),
                new AirDefenseBatteryComponent("s350_50n6e_mfr", 1, 5),
                new AirDefenseBatteryComponent("s350_50p6e_tel", 4, 13),
                new AirDefenseBatteryComponent("s350_50c6e_support", 1, 17)
            ]),
        new AirDefenseBatteryTemplate(
            "s500_public_component_battery",
            "S-500 Prometey 公开组件化火力阵地",
            "俄罗斯",
            "公开资料可识别 55K6MA、85Zh6-2、91N6A(M)、96L6-TsP、76T6、77T6 和 77P6 等组件，但未公布可作为通用事实的固定发射车/后勤车数量。模板因此采用可编辑的四辆 77P6 火力阵地示例：2 个指挥节点、2 部搜索雷达、2 部交战雷达和 4 辆发射车。它不会把未公开的运输/装填车数量编造成事实，故耗尽后的补给遵循全局 10 分钟地面规则。",
            S500ComponentsSource,
            [
                new AirDefenseBatteryComponent("s500_55k6ma_cp", 1, 3),
                new AirDefenseBatteryComponent("s500_85zh6_2_cp", 1, 4),
                new AirDefenseBatteryComponent("s500_91n6am_search", 1, 6),
                new AirDefenseBatteryComponent("s500_96l6tsp_search", 1, 8),
                new AirDefenseBatteryComponent("s500_76t6_track", 1, 7),
                new AirDefenseBatteryComponent("s500_77t6_abm_track", 1, 9),
                new AirDefenseBatteryComponent("s500_77p6_tel", 4, 17)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "patriot_pac3_fire_unit",
            "Patriot PAC-3 火力单元示例",
            "美国",
            "1 个 ECS 交战控制站、1 部 AN/MPQ-65 搜索/火控雷达、8 个 M903 PAC-3 MSE 发射架和 4 辆 M985 运输装填车。M903/12 枚 MSE 装载来自公开资料；本条目的车数是可编辑的火力单元示例。发射架依赖 ECS 与雷达，补弹依赖存活保障车。",
            PatriotSource,
            [
                new AirDefenseBatteryComponent("patriot_ecs_cp", 1, 3),
                new AirDefenseBatteryComponent("patriot_mpq65", 1, 5),
                new AirDefenseBatteryComponent("patriot_m903_pac3", 8, 13),
                new AirDefenseBatteryComponent("patriot_m985_tl", 4, 17)
            ]),
        new AirDefenseBatteryTemplate(
            "nasams_component_fire_unit",
            "NASAMS 组件化火力单元示例",
            "挪威/美国",
            "公开 NASAMS 架构由 Fire Distribution Center、AN/MPQ-64F1 Sentinel 雷达、发射架及 AMRAAM / AMRAAM-ER / AIM-9X 等弹药组成；MML 单架最多 6 枚待发，但公开资料没有规定所有用户的固定火力单元车数。模板采用 1 个 FDC、1 部 Sentinel 与 3 架混装 MML 的可编辑示例。公开入口未列出固定保障车数量，因此补给按全局 10 分钟地面规则处理。",
            NasamsSource,
            [
                new AirDefenseBatteryComponent("nasams_fdc", 1, 3),
                new AirDefenseBatteryComponent("nasams_mpq64f1", 1, 5),
                new AirDefenseBatteryComponent("nasams_mml", 3, 13)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "iris_t_slm_component_fire_unit",
            "IRIS-T SLM 组件化火力单元示例",
            "德国",
            "Diehl 公开将一套 IRIS-T SLM 火力单元描述为发射架、多功能雷达与 TOC，并确认发射架最多 8 枚待发；HENSOLDT 公开确认 TRML-4D 是该系统的多功能雷达。公开入口未规定所有用户共用的固定发射架或保障车辆数量，模板因此以 1 个 TOC、1 部 TRML-4D 和 3 架各 8 枚 SLM 的可编辑示例呈现，不伪造固定后勤车。",
            IrisTSLMSystemSource,
            [
                new AirDefenseBatteryComponent("iris_t_slm_toc", 1, 3),
                new AirDefenseBatteryComponent("iris_t_slm_trml4d", 1, 5),
                new AirDefenseBatteryComponent("iris_t_slm_launcher", 3, 13)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "sampt_ng_component_fire_unit",
            "SAMP/T NG 组件化火力单元示例",
            "法国/意大利",
            "MBDA 公开说明 SAMP/T NG 有移动控制单元、多功能传感器和最多六架各八枚 Aster 的垂直发射架。模板据此部署全部三类节点与六架发射架；不虚构未公开固定保障车。",
            "https://www.mbda-systems.com/products/area-protection/aster-family/sampt-ng",
            [
                new AirDefenseBatteryComponent("sampt_ng_mcu", 1, 3),
                new AirDefenseBatteryComponent("sampt_ng_mfr", 1, 5),
                new AirDefenseBatteryComponent("sampt_ng_launcher", 6, 14)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "aegis_ashore_component_site",
            "Aegis Ashore 组件化反导阵地示例",
            "美国/北约",
            "MDA 公开确认 Aegis Ashore 使用甲板室/火控、SPY-1 雷达与垂直发射系统。模板以一个甲板室、一个物理雷达节点和三个各八枚的可编辑 Mk 41 模块表达原先 24 枚游戏库存，而不声称为固定基地编制。",
            "https://www.mda.mil/news/gallery_aegis.html",
            [
                new AirDefenseBatteryComponent("aegis_ashore_deckhouse", 1, 3),
                new AirDefenseBatteryComponent("aegis_ashore_spy1", 1, 5),
                new AirDefenseBatteryComponent("aegis_ashore_mk41", 3, 14)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "iron_dome_component_fire_unit",
            "Iron Dome 组件化火力单元示例",
            "以色列",
            "Rafael 公开说明 Iron Dome 包含雷达、指挥控制中心和每架 20 枚 Tamir 的发射架。公开资料未规定通用固定发射架数，模板采用一座战斗管理中心、一部雷达和三架发射架的可编辑示例。",
            "https://he.rafael.co.il/wp-content/uploads/2024/01/Refael_Imud_ENGLISH_271223_compressed.pdf",
            [
                new AirDefenseBatteryComponent("iron_dome_bmc", 1, 3),
                new AirDefenseBatteryComponent("iron_dome_radar", 1, 5),
                new AirDefenseBatteryComponent("iron_dome_tamir_launcher", 3, 13)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "arrow_component_site",
            "Arrow 2/3 组件化反导阵地示例",
            "以色列",
            "由一个 C2 节点、一部 Green Pine 雷达、两座 Arrow 2 与两座 Arrow 3 发射单元组成的可编辑游戏示例；不声称为现实固定阵地编制。",
            "https://www.iai.co.il/product/elm-2080c/",
            [
                new AirDefenseBatteryComponent("arrow_c2", 1, 3),
                new AirDefenseBatteryComponent("arrow_green_pine", 1, 5),
                new AirDefenseBatteryComponent("arrow2_launcher", 2, 13),
                new AirDefenseBatteryComponent("arrow3_launcher", 2, 15)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "gmd_component_site",
            "GMD 组件化反导阵地示例",
            "美国",
            "由 GFC、地面传感器/通信接入节点与四个可编辑 GBI 井组组成。MDA 公开确认 GMD 的 GBI、火控、传感器和通信网络关系，但未给出可作为通用事实的单一基地固定井组数。",
            GmdSource,
            [
                new AirDefenseBatteryComponent("gmd_gfc", 1, 3),
                new AirDefenseBatteryComponent("gmd_sensor_gateway", 1, 5),
                new AirDefenseBatteryComponent("gmd_gbi_silo", 4, 16)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "davids_sling_component_fire_unit",
            "David's Sling 组件化火力单元示例",
            "以色列",
            "Rafael 公开的雷达、指挥控制与发射架结构；模板使用一套 C2、一部雷达和三架发射架作为可编辑部署示例。",
            "https://www.rafael.co.il/wp-content/uploads/2025/02/Refael_ENGLISH100225MINA_All_compressed.pdf",
            [
                new AirDefenseBatteryComponent("davids_sling_c2", 1, 3),
                new AirDefenseBatteryComponent("davids_sling_radar", 1, 5),
                new AirDefenseBatteryComponent("davids_sling_launcher", 3, 13)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "thaad_six_launcher_battery",
            "THAAD 公开六发射车反导连",
            "美国",
            "美国陆军公开资料列出：1 部 AN/TPY-2 雷达、6 辆发射车（每辆最多 8 枚 THAAD 拦截弹）、THAAD TFCC 火控与通信设备、C2/通信和 1 个 battery support center。模板因此部署 1 个 TFCC、1 部物理多功能雷达、6 辆各 8 枚拦截弹的发射车与 1 个保障节点（共 48 枚待发）。公开资料未逐项规定保障中心下属发电、冷却或线缆车辆数量，故不伪造这些细分车辆。",
            ThaadBatteryCompositionSource,
            [
                new AirDefenseBatteryComponent("thaad_tfcc", 1, 3),
                new AirDefenseBatteryComponent("tpy2", 1, 5),
                new AirDefenseBatteryComponent("thaad_battery", 6, 16),
                new AirDefenseBatteryComponent("thaad_bsc", 1, 19)
            ]),
        new AirDefenseBatteryTemplate(
            "buk_m2_battery",
            "Buk-M2 车辆级编组示例",
            "俄罗斯",
            "1 辆 9S510 指挥车、1 部 9S18M1-3 搜索雷达、1 部 9S36 跟踪/照射雷达、6 辆 9A317 自行火力车和 3 辆 9T229 运输装填车。ROE 公开确认 9A317 类带雷达自行火力系统可以自主使用；六车/三保障的可编辑展开仅是本游戏车辆级示例，不宣称为所有用户的固定编制。",
            BukM2Source,
            [
                new AirDefenseBatteryComponent("bukm2_9s510_cp", 1, 3),
                new AirDefenseBatteryComponent("bukm2_9s18m1_search", 1, 5),
                new AirDefenseBatteryComponent("bukm2_9s36_track", 1, 6),
                new AirDefenseBatteryComponent("bukm2_9a317_tel", 6, 11),
                new AirDefenseBatteryComponent("bukm2_9t229_tl", 3, 15)
            ]),
        new AirDefenseBatteryTemplate(
            "viking_two_combat_unit_fire_position",
            "Viking 公开双战斗单元火力阵地",
            "俄罗斯",
            "ROE 公开说明：两个战斗单元组成的 Viking 火力阵地共有 18 枚待发导弹；每辆自行发射安装可同时射击 6 个目标，并可自主使用。模板因此准确部署两辆、各 9 枚待发弹的独立战斗单元。该公开新闻稿没有列出固定的独立指挥车、搜索雷达或运输装填车数量；本模板不编造这些节点，耗弹后按游戏全局 10 分钟地面补给规则恢复，不能将其误读为 ROE 公布的后勤编制。",
            VikingSource,
            [
                new AirDefenseBatteryComponent("viking_buk", 2, 9)
            ],
            RequiresDedicatedLogisticsForResupply: false),
        new AirDefenseBatteryTemplate(
            "tor_e2_four_vehicle_battery",
            "Tor-E2 四战车连队示例",
            "俄罗斯",
            "ROE 公开资料说明一套四通道 Tor-M2E 连队由四辆发射战车组成。每辆战车将搜索、跟踪/火控与发射集成在同一车辆内，因此不会人为拆成不存在的独立雷达或指挥车；每辆仍独立受击、耗弹和补给。",
            "https://roe.ru/pdfs/pdf_2699.pdf",
            [
                new AirDefenseBatteryComponent("tor_e2", 4, 8)
            ]),
        new AirDefenseBatteryTemplate(
            "gibka_s_six_vehicle_platoon",
            "Gibka-S 公开六车排级示例",
            "俄罗斯",
            "1 辆 9S937 侦察与指挥车、6 辆 9A332 防空小组战车。公开资料说明 9S937 可同时控制最多 6 辆战车；每辆 9A332 有 4 枚待发与 4 枚车内备弹，并保留本机无源光电交战能力。模板按公开的静止 17 km 指挥半径在近距展开，不能把这个最大能力误写成所有用户的固定编制。",
            GibkaSCompositionSource,
            [
                new AirDefenseBatteryComponent("gibka_s_9s937_mruk", 1, 2.5),
                new AirDefenseBatteryComponent("gibka_s_9a332_bmo", 6, 6)
            ])
    ];

    // Forest templates describe vegetation/clutter coverage only. Ground relief is
    // supplied by the DEM or explicit Highland zones, not a circular 100 m forest mound.
    public static IReadOnlyList<BattlefieldPreset> BattlefieldPresets { get; } =
    [
        new BattlefieldPreset(
            "small_coast",
            "小型：首尔—京畿湾",
            200,
            140,
            "以 NASA SRTM 公开高程瓦片 N37E126 下采样的首尔—京畿湾实地起伏；西侧海湾与东部丘陵均参与雷达地平线、低空遮蔽和命中计算。",
            [
                new TerrainTemplate("北部林地", TerrainSurface.Forest, .60, .20, .18, 0, .70)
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
                new TerrainTemplate("中部林地", TerrainSurface.Forest, .54, .49, .23, 0, .78),
                new TerrainTemplate("北部林地", TerrainSurface.Forest, .72, .23, .17, 0, .70)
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
                new TerrainTemplate("东部山地林区", TerrainSurface.Forest, .76, .54, .22, 0, .82),
                new TerrainTemplate("南部林地", TerrainSurface.Forest, .58, .78, .17, 0, .70)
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
                new TerrainTemplate("东部山地林区", TerrainSurface.Forest, .73, .47, .20, 0, .82),
                new TerrainTemplate("北部高地林区", TerrainSurface.Forest, .42, .21, .18, 0, .75)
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
                new TerrainTemplate("台湾山地林区", TerrainSurface.Forest, .73, .50, .18, 0, .86),
                new TerrainTemplate("华南丘陵林区", TerrainSurface.Forest, .27, .45, .18, 0, .72)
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
                new TerrainTemplate("东北亚山地林区", TerrainSurface.Forest, .30, .24, .16, 0, .76),
                new TerrainTemplate("日本列岛林区", TerrainSurface.Forest, .74, .48, .16, 0, .80),
                new TerrainTemplate("华南山地林区", TerrainSurface.Forest, .22, .76, .15, 0, .70)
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
                new TerrainTemplate("西部林地", TerrainSurface.Forest, .19, .54, .18, 0, .72),
                new TerrainTemplate("南部沿岸林地", TerrainSurface.Forest, .64, .25, .16, 0, .58)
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
                new TerrainTemplate("西部山地林区", TerrainSurface.Forest, .24, .48, .19, 0, .82),
                new TerrainTemplate("东部山地林区", TerrainSurface.Forest, .70, .49, .18, 0, .68)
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
                new TerrainTemplate("英格兰南部林地", TerrainSurface.Forest, .29, .67, .16, 0, .65),
                new TerrainTemplate("法国北部林地", TerrainSurface.Forest, .70, .31, .16, 0, .62)
            ],
            [
                new WeatherTemplate("海峡海雾", WeatherType.Fog, .49, .48, .19, .78),
                new WeatherTemplate("西部雨带", WeatherType.Rain, .20, .52, .16, .60)
            ],
            "english_channel")
    ];

    private static readonly Dictionary<string, WeaponDefinition> WeaponById = Weapons.ToDictionary(weapon => weapon.Id, StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, UnitDefinition> UnitById = Units.ToDictionary(unit => unit.Id, StringComparer.OrdinalIgnoreCase);
    // 已发布的本地存档只存型号 ID。修正公开型号名称时保留旧 ID 的读取别名，避免用户
    // 现有战场因目录勘误而无法加载；下一次保存会自然写回当前的 M903 ID。
    private static readonly IReadOnlyDictionary<string, string> LegacyUnitIdAliases =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["patriot_m901_pac3"] = "patriot_m903_pac3"
        };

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

    /// <summary>
    /// 部署前挂载下拉菜单的数据源。资料库优先返回手工核对的型号方案；没有独立
    /// 条目的旧型号也会根据已公开的兼容武器生成保守的对空/对地/SEAD 备选，随后
    /// 仍由核心的挂点和兼容性校验兜底。自定义不在这里伪造为“真实方案”。
    /// </summary>
    public static IReadOnlyList<LoadoutPreset> GetLoadoutPresets(UnitDefinition definition)
    {
        if (definition is null || definition.Kind is not (UnitKind.Aircraft or UnitKind.Helicopter))
        {
            return [];
        }

        var presets = new List<LoadoutPreset>
        {
            new("default", "默认挂载", "该型号目录的默认公开游戏化挂载。", definition.DefaultLoadout)
        };
        foreach (var preset in definition.AvailableLoadoutPresets)
        {
            if (!string.IsNullOrWhiteSpace(preset.Id)
                && !presets.Any(existing => string.Equals(existing.Id, preset.Id, StringComparison.OrdinalIgnoreCase)))
            {
                presets.Add(preset);
            }
        }

        AddGeneratedPresetIfUseful(presets, definition, "multirole", "多功能", "按兼容武器生成的保守多用途方案。", WeaponRole.AirToAir, WeaponRole.AirToGround);
        AddGeneratedPresetIfUseful(presets, definition, "air_to_air", "对空", "按公开兼容武器生成的对空方案。", WeaponRole.AirToAir);
        AddGeneratedPresetIfUseful(presets, definition, "air_to_ground", "对地", "按公开兼容武器生成的对地方案。", WeaponRole.AirToGround);
        AddGeneratedPresetIfUseful(presets, definition, "sead", "SEAD", "按公开兼容反辐射武器生成的防空压制方案。", WeaponRole.AntiRadiation);
        var supportsExternalEwPod = definition.CompatibleWeaponIds.Any(id => TryGetWeapon(id, out var weapon)
            && weapon.Role == WeaponRole.ElectronicWarfarePod);
        if (definition.EffectiveElectronicWarfareFunctions != ElectronicWarfareFunction.None || supportsExternalEwPod)
        {
            AddGeneratedPresetIfUseful(presets, definition, "electronic_warfare", "电子战", "保留电子战吊舱、自卫与压制挂载。", WeaponRole.ElectronicWarfarePod, WeaponRole.AntiRadiation, WeaponRole.AirToAir);
            // 例如 EA-37B 的公开任务设备本身就是平台的一部分，并不以一枚外部武器
            // 表示。此前它会因为没有可筛出的武器而缺少“电子战”选项，造成部署菜单
            // 和实际平台职责不一致。空条目在核心中是合法的，它明确表示选择内置任务
            // 套件，而不是把不存在的吊舱或导弹编造成真实挂载。
            if (!presets.Any(preset => string.Equals(preset.Id, "electronic_warfare", StringComparison.OrdinalIgnoreCase)))
            {
                presets.Add(new LoadoutPreset(
                    "electronic_warfare",
                    "电子战",
                    "使用机载内置电子战/通信压制任务设备；不额外挂载虚构武器。",
                    []));
            }
        }
        return presets;
    }

    private static void AddGeneratedPresetIfUseful(List<LoadoutPreset> presets, UnitDefinition definition, string id, string name, string description, params WeaponRole[] roles)
    {
        if (presets.Any(preset => string.Equals(preset.Id, id, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var entries = new List<LoadoutEntry>();
        var remainingStores = Math.Max(0, definition.Hardpoints);
        foreach (var weaponId in definition.CompatibleWeaponIds)
        {
            if (!TryGetWeapon(weaponId, out var weapon))
            {
                continue;
            }
            if (weapon.Role == WeaponRole.Gun)
            {
                var rounds = definition.DefaultLoadout.FirstOrDefault(entry => string.Equals(entry.WeaponId, weapon.Id, StringComparison.OrdinalIgnoreCase))?.Count ?? 0;
                if (rounds > 0)
                {
                    entries.Add(new LoadoutEntry(weapon.Id, rounds));
                }
                continue;
            }
            if (!roles.Contains(weapon.Role) || remainingStores <= 0)
            {
                continue;
            }
            var catalogueCount = definition.DefaultLoadout.FirstOrDefault(entry => string.Equals(entry.WeaponId, weapon.Id, StringComparison.OrdinalIgnoreCase))?.Count ?? 2;
            var count = Math.Clamp(catalogueCount, 1, remainingStores);
            entries.Add(new LoadoutEntry(weapon.Id, count));
            remainingStores -= count;
        }

        if (entries.Any(entry => TryGetWeapon(entry.WeaponId, out var weapon) && weapon.Role != WeaponRole.Gun))
        {
            presets.Add(new LoadoutPreset(id, name, description, entries));
        }
    }

    public static bool TryGetWeapon(string id, out WeaponDefinition weapon) => WeaponById.TryGetValue(id, out weapon!);
    public static bool TryGetUnit(string id, out UnitDefinition unit)
    {
        if (!string.IsNullOrWhiteSpace(id) && UnitById.TryGetValue(id, out unit!))
        {
            return true;
        }
        if (!string.IsNullOrWhiteSpace(id)
            && LegacyUnitIdAliases.TryGetValue(id, out var replacement)
            && UnitById.TryGetValue(replacement, out unit!))
        {
            return true;
        }
        unit = null!;
        return false;
    }
    public static WeaponDefinition GetWeapon(string id) => WeaponById[id];
    public static UnitDefinition GetUnit(string id) => TryGetUnit(id, out var unit)
        ? unit
        : throw new KeyNotFoundException($"当前资料库找不到单位型号：{id}");

    public static string DisplayKind(UnitKind kind) => kind switch
    {
        UnitKind.Headquarters => "核心 / 大本营",
        UnitKind.LongRangeSam => "远程防空",
        UnitKind.MediumRangeSam => "中程防空",
        UnitKind.ShortRangeSam => "近程防空",
        UnitKind.Radar => "预警雷达",
        UnitKind.ElectronicWarfare => "电子战设施",
        UnitKind.Spaag => "自行防空炮",
        UnitKind.CommandVehicle => "防空指挥车",
        UnitKind.LogisticsVehicle => "防空后勤车",
        UnitKind.CommunicationsVehicle => "通信中继车",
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

    private static IReadOnlyList<WeaponDefinition> CreateRosoboronexportExpansionWeapons() =>
    [
        // ROE 公开给出 Igla-S 的 0.5–6 km、10–3500 m 包线和双波段被动红外导引。
        // 2.5 kg 战斗部质量来自公开装备资料；命中率仍是 CatalogNotice 所述游戏模型。
        W("igla_s", "9M342 Igla-S", WeaponRole.SurfaceToAir, 6, .70, 2.5, .58, 5, false, "双波段被动红外", IglaSSource, maximumEngagementAltitudeKm: 3.5),
        // ROE 的 Mi-35M 产品页公开确认“最多 80 枚 S-8”与 23 mm/12.7 mm 机枪配置。
        // 每个火箭弹舱条目代表一次 20 枚弹舱齐射的游戏化发射事件；速度、命中率和伤害
        // 仍遵循 CatalogNotice 的透明尺度，绝非实弹散布或毁伤预测。
        W("s8_rocket_pod", "S-8 80mm 火箭弹舱（20 枚）", WeaponRole.AirToGround, 4, .42, 2.4, .31, 1.2, false, "非制导火箭", Mi35MSource),
        W("kord_127", "Kord 12.7mm 机枪", WeaponRole.Gun, 1.8, .90, .20, .34, .28, false, "光电/弹道", Mi35MSource),
        // ROE Dubai 2025 公开确认 Yak-130M 可使用这些制导炸弹。KAB-250LG-E 的“LG”
        // 挂载在游戏里使用激光/惯导类别；K08BE 的资料页未在该来源细化导引头，故明确
        // 采用保守的发射瞬间目标点模型，而不伪造全程追踪能力。
        W("kab250lge", "KAB-250LG-E", WeaponRole.AirToGround, 15, .20, 250, .68, 6, false, "激光/惯导", RoeDubai2025Source),
        W("k08be", "K08BE 制导炸弹", WeaponRole.AirToGround, 12, .18, 250, .58, 6, false, "公开制导方式未细化", RoeDubai2025Source)
    ];

    private static IReadOnlyList<WeaponDefinition> CreateLegacyAirDefenseExpansionWeapons() =>
    [
        // 这些条目把 1980 年代至 2000 年代仍在广泛服役的地空弹药补齐。射程、速度、
        // 战斗部和高度包线采用公开出口/军方资料的量级；命中率与冷却仍是目录声明的
        // 透明游戏参数，不把未公开的制导软件或抗干扰门限当成事实。
        W("9m33m3_osa", "9M33M3 Osa-AKM", WeaponRole.SurfaceToAir, 10, .75, 15, .60, 5, false, "无线电指令", OsaSource, maximumEngagementAltitudeKm: 5),
        W("vt1_crotale", "VT1 Crotale NG", WeaponRole.SurfaceToAir, 11, 1.25, 13, .70, 5, false, "无线电指令 / 光学", CrotaleSource, maximumEngagementAltitudeKm: 6),
        W("roland3_sam", "Roland 3", WeaponRole.SurfaceToAir, 8, .83, 9, .63, 5, false, "无线电指令 / 光学", RolandSource, maximumEngagementAltitudeKm: 6),
        W("rapier_mk2", "Rapier Mk 2", WeaponRole.SurfaceToAir, 8, .85, 4.5, .63, 3, false, "半主动/光学跟踪", RapierSource, maximumEngagementAltitudeKm: 5),
        W("mim23k", "MIM-23K Improved Hawk", WeaponRole.SurfaceToAir, 40, .75, 54, .60, 8, false, "半主动雷达", HawkSource, maximumEngagementAltitudeKm: 18),
        W("type81_sam", "Type 81 Tan-SAM", WeaponRole.SurfaceToAir, 14, .95, 9, .65, 5, false, "半主动雷达 / 光学", JapanSamSource, maximumEngagementAltitudeKm: 9)
    ];

    private static IReadOnlyList<UnitDefinition> CreateRosoboronexportExpansionUnits() =>
    [
        U("su57e", "Su-57E", "俄罗斯", "2020年代–至今", UnitKind.Aircraft, 138, 2600, 245, .95, true, true, 10, L(("rvv_bd", 2), ("rvv_md2", 2), ("kh38mle", 2), ("gsh301", 150)), ["rvv_bd", "rvv_md2", "r77", "r73", "kh38mle", "kh58ushke", "kh69", "grom_e1", "gsh301"], "ROE 在公开展会资料中展示 Su-57E 及 RVV-MD2、RVV-BD、Kh-38MLE、Kh-58UShKE、Kh-69、Grom-E1 等武器类别。下拉挂载的数量、挂点和传感器数值是透明游戏尺度，未把保密的内部舱位、软件批次或武器整合认证伪造成公开事实。", RoeAeroIndia2025Source, 3, 2, defaultAltitudeKm: 12, defaultCountermeasureCount: 72, rwrDetectionKm: 275, rwrDetectableBands: [RadarBand.Vhf, RadarBand.Uhf, RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.AllAspect, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Model, radarAzimuthDegrees: 120, radarRotationPeriodSeconds: .72, loadoutPresets: [P("multirole", "多功能", "远距对空、对地与自卫混合挂载。", ("rvv_bd", 2), ("rvv_md2", 2), ("kh38mle", 2), ("kh69", 2), ("gsh301", 150)), P("air_to_air", "对空", "远距/近距空战挂载。", ("rvv_bd", 4), ("rvv_md2", 4), ("gsh301", 150)), P("air_to_ground", "对地", "远程/战术对地混合挂载。", ("kh38mle", 4), ("kh69", 2), ("grom_e1", 2), ("rvv_md2", 2), ("gsh301", 150)), P("sead", "SEAD", "反辐射压制与空战自卫挂载。", ("kh58ushke", 4), ("rvv_bd", 2), ("rvv_md2", 2), ("gsh301", 150))], fuelEnduranceMinutes: 205, dataLinkJammingResistance: .58),
        U("ka31", "Ka-31 雷达警戒直升机", "俄罗斯", "1990年代–至今", UnitKind.Helicopter, 150, 220, 260, 4.8, false, false, 0, [], [], "ROE 产品资料明确说明：Ka-31 用机腹下 6 米平板天线以 6 转/分做水平扫描，可发现、跟踪和识别空中（含低空）与水面目标，并自动向地面/舰艇指挥所传输数据；最大巡逻高度 3500 m、续航 2.5 小时、最大速度 220 km/h。公开资料没有给出工作频段或统一空中目标距离，因此 260 km 基础探测、耐久和抗干扰为透明游戏尺度；其未公开频段不会向 RWR 伪造告警。", Ka31Source, radarRecognition: RadarRecognitionCapability.Identify, defaultAltitudeKm: 3.2, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 10, radarBeamWidthDegrees: 18, fuelEnduranceMinutes: 150, dataLinkJammingResistance: .42, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.Identification),
        U("mi35m", "Mi-35M Hind-E", "俄罗斯", "2010年代–至今", UnitKind.Helicopter, 128, Mi35MPublishedMaximumSpeedKph, 6.0, 3.6, true, true, 8, L(("ataka", 8), ("gsh23l", 450)), ["ataka", "shturm", "s8_rocket_pod", "kord_127", "gsh23l"], Mi35MUnitNotesR610, Mi35MPublicSourceR608 + "; " + Mi35MSerbianMoDSource, defaultAltitudeKm: .28, defaultCountermeasureCount: 28, loadoutPresets: [P("multirole", "多功能", "反装甲、火箭与固定火力混合挂载。", ("ataka", 4), ("s8_rocket_pod", 2), ("gsh23l", 450), ("kord_127", 2)), P("air_to_ground", "对地", "80 枚 S-8 火箭的四弹舱近距火力支援挂载。", ("s8_rocket_pod", 4), ("gsh23l", 450), ("kord_127", 2)), P("anti_armor", "反装甲", "8 枚 Ataka 或 Shturm 等效反装甲挂载。", ("ataka", 8), ("gsh23l", 450))], fuelEnduranceMinutes: 150, dataLinkJammingResistance: .22, sensorModality: SensorModality.PassiveElectroOptical),
        U("yak130m", "Yak-130M", "俄罗斯", "2020年代–至今", UnitKind.Aircraft, 98, 1050, 115, 1.8, true, true, 9, L(("rvv_md2", 2), ("kab250lge", 2), ("k08be", 2)), ["rvv_md2", "kab250lge", "k08be"], "ROE Dubai 2025 公开说明 Yak-130M 配有机载雷达、瞄准吊舱与 President-S130 自卫系统，并列出 RVV-MD、KAB-250LG-E、K08BE。公开材料未给出统一出口挂架认证表，因此数量、探测和燃油为透明游戏尺度，不冒充实装清单。", RoeDubai2025Source, 2, 2, defaultAltitudeKm: 7, defaultCountermeasureCount: 48, rwrDetectionKm: 165, rwrDetectableBands: [RadarBand.L, RadarBand.S, RadarBand.C, RadarBand.X, RadarBand.Ku], rwrBearingResolution: RwrBearingResolution.TwelveDirections, rwrCoverageDegrees: 360, rwrEmitterRecognition: RwrEmitterRecognition.Category, radarAzimuthDegrees: 110, radarRotationPeriodSeconds: .9, loadoutPresets: [P("multirole", "多功能", "近距对空自卫与制导对地混合挂载。", ("rvv_md2", 2), ("kab250lge", 2), ("k08be", 2)), P("air_to_air", "对空", "近距空战自卫挂载。", ("rvv_md2", 4)), P("air_to_ground", "对地", "KAB-250LG-E 与 K08BE 制导炸弹挂载。", ("kab250lge", 4), ("k08be", 2))], fuelEnduranceMinutes: 130, dataLinkJammingResistance: .30),
        U("gibka_s_9s937_mruk", "Gibka-S 9S937 侦察与指挥车", "俄罗斯", "2010年代–至今", UnitKind.CommandVehicle, 118, 110, 40, 2.2, false, false, 0, [], [], "9S937（MRUK）是 Gibka-S 的侦察/指挥节点：公开资料说明其以小型雷达搜索空情，并在静止时向 17 km 内最多 6 辆 9A332 提供自动化目标分配（运动时公开保证距离为 8 km）。公开资料未给出该小型雷达具体波段，因此本游戏保留 40 km/360° 搜索而不为 RWR 伪造频率；扫描重访、耐久和抗干扰数值均为透明游戏尺度。", GibkaSSource, radarTrackChannels: 0, radarRecognition: RadarRecognitionCapability.TrackOnly, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 5.5, radarBeamWidthDegrees: 28, dataLinkJammingResistance: .44, airDefenseSystemId: "gibka_s", airDefenseRole: AirDefenseComponentRole.CommandPost, airDefenseCoordinationRangeKm: 17),
        U("gibka_s_9a332_bmo", "Gibka-S 9A332 防空小组战车", "俄罗斯", "2010年代–至今", UnitKind.ShortRangeSam, 112, 110, 15, 1.9, false, false, 8, L(("igla_s", 8)), ["igla_s", "verba"], "9A332 采用无源电视/红外光电站，而不是虚构的车载搜索雷达：公开量级为飞机 15 km、直升机 10 km、巡航导弹/无人机 6 km。默认 8 枚 Igla-S 由 4 枚待发和 4 枚车内备弹构成；可兼容 Verba。公开资料列出 3 个火力通道。成编时由 9S937 分发航迹；其损失后本车仍可用自身光电与被动红外导弹近程自主交战，不能继续读取编组共享航迹。", GibkaSCompositionSource, 3, 1, radarRecognition: RadarRecognitionCapability.Classify, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 2.0, radarBeamWidthDegrees: 360, dataLinkJammingResistance: .34, airDefenseSystemId: "gibka_s", airDefenseRole: AirDefenseComponentRole.NetworkedFireUnit, sensorModality: SensorModality.PassiveElectroOptical, airDefenseCoordinationRangeKm: 17)
    ];

    private static IReadOnlyList<UnitDefinition> CreateLegacyAirDefenseExpansionUnits() =>
    [
        // Osa、Crotale、Roland、Rapier、I-Hawk 和 Tan-SAM 都曾以独立火力单元或
        // 车载火控节点投入使用。这里保留“单车可部署”的游戏边界，同时在备注中明确
        // 它不是把现实中的整营编制压成一个神秘图标；需要更细的营级关系时可继续用
        // AirDefenseBatteryTemplate 组合这些单元。
        U("osa_akm_9a33", "9K33 Osa-AKM 9A33BM2", "苏联/俄罗斯/多国", "1980年代–至今", UnitKind.ShortRangeSam, 145, 60, 30, 2.5, false, false, 6, L(("9m33m3_osa", 6)), ["9m33m3_osa"], "Osa-AKM 履带式导弹近程防空战车；搜索雷达、跟踪/制导和六枚待发导弹安装在同一 9A33 车体。公开资料给出的 9M33M3 约 10 km 射程与约 5 km 高度上限用于目录参数；频段和抗干扰门限不作保密推断。", OsaSource, 2, 2, 8, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 2.5, radarBeamWidthDegrees: 30, dataLinkJammingResistance: .30, airDefenseSystemId: "osa_akm", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("crotale_ng", "Crotale NG", "法国", "1990年代–至今", UnitKind.ShortRangeSam, 135, 80, 20, 2.2, false, false, 8, L(("vt1_crotale", 8)), ["vt1_crotale"], "Thales Crotale NG 轮式近程防空火力单元；搜索/跟踪雷达、光电和八枚 VT1 发射筒由同一火力车组集成。VT1 的公开量级约 11 km 射程、Mach 3 级速度。", CrotaleSource, 2, 2, 8, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 1.8, radarBeamWidthDegrees: 32, dataLinkJammingResistance: .38, airDefenseSystemId: "crotale_ng", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("roland3", "Roland 3 火力单元", "德国/法国", "1990年代–至今", UnitKind.ShortRangeSam, 140, 60, 16, 2.4, false, false, 10, L(("roland3_sam", 10)), ["roland3_sam"], "Roland 3 车载全天候近程防空系统；采用搜索/跟踪雷达、光学通道和十枚待发导弹的单车火力单元表示，未把未公开的营级车辆数量写成事实。", RolandSource, 2, 2, 8, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 2.0, radarBeamWidthDegrees: 34, dataLinkJammingResistance: .34, airDefenseSystemId: "roland3", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("rapier_fsc", "Rapier FSC", "英国", "1996–至今", UnitKind.ShortRangeSam, 130, 80, 15, 2.0, false, false, 8, L(("rapier_mk2", 8)), ["rapier_mk2"], "英国 Rapier FSC 近程防空火力单元；Dagger/Blindfire 传感器与八枚 Rapier Mk 2 发射架以一个可部署节点表示，真实编组车数仍可在模板层自由编辑。", RapierSource, 2, 2, 8, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 2.2, radarBeamWidthDegrees: 36, dataLinkJammingResistance: .36, airDefenseSystemId: "rapier_fsc", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("improved_hawk_m192", "Improved HAWK M192 发射单元", "美国/多国", "1980年代–至今", UnitKind.MediumRangeSam, 155, 55, 75, 3.3, false, false, 3, L(("mim23k", 3)), ["mim23k"], "Improved HAWK 的 M192 三联装发射单元；目录把一辆发射/交战单元作为可部署节点，公开 HAWK 搜索/照射雷达可在更大编组中另行模拟。它不是把整套 HAWK 营固定成一辆车。", HawkSource, 3, 2, 12, radarBand: RadarBand.S, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.FireControl | RadarFunction.MissileWarning, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 3.0, radarBeamWidthDegrees: 28, dataLinkJammingResistance: .32, airDefenseSystemId: "improved_hawk", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit),
        U("type81_tansam", "Type 81 Tan-SAM", "日本", "1982–至今", UnitKind.ShortRangeSam, 130, 100, 20, 2.0, false, false, 6, L(("type81_sam", 6)), ["type81_sam"], "日本 Type 81 Tan-SAM 机动近程防空单元；搜索/跟踪与六枚导弹的单车表示用于自由部署，公开资料没有统一固定的营级车辆数量，因此不在这里臆造编制。", JapanSamSource, 2, 2, 8, radarBand: RadarBand.X, radarRecognition: RadarRecognitionCapability.Classify, radarFunctions: RadarFunction.AirSearch | RadarFunction.LowAltitudeSearch | RadarFunction.FireControl, radarAzimuthDegrees: 360, radarRotationPeriodSeconds: 2.3, radarBeamWidthDegrees: 34, dataLinkJammingResistance: .40, airDefenseSystemId: "type81_tansam", airDefenseRole: AirDefenseComponentRole.IntegratedFireUnit)
    ];

    private static WeaponDefinition Agm65Variant(
        string id, string name, string publishedVariantGroup, int launchWeightPounds,
        int warheadWeightPounds, string guidance)
    {
        const double poundsToKilograms = 0.45359237;
        return W(id, name, WeaponRole.AirToGround, Agm65PublishedMediumAltitudeRangeKm, .30,
            warheadWeightPounds * poundsToKilograms, .72, 6, false, guidance, Agm65FactSheetSource,
            carriedMassKg: launchWeightPounds * poundsToKilograms,
            carriedMassDataStatus: $"Published USAF AGM-65 {publishedVariantGroup} launch weight ({launchWeightPounds} lb; converted with 0.45359237 kg/lb)",
            carriedMassSourceUrl: Agm65FactSheetSource,
            propulsionType: WeaponPropulsionType.SolidRocketMotor,
            propulsionTypeDataStatus: "Published",
            propulsionTypeSourceUrl: Agm65FactSheetSource);
    }

    private static WeaponDefinition W(string id, string name, WeaponRole role, double range, double speed, double warhead, double pk, double cooldown, bool antiBallistic, string guidance, string source, double maximumEngagementAltitudeKm = 0, ElectronicWarfareFunction electronicWarfareFunctions = ElectronicWarfareFunction.None, double radarJammingRadiusKm = 0, double radarJammingEffect = 0, double communicationJammingRadiusKm = 0, double communicationJammingEffect = 0, double navigationJammingRadiusKm = 0, double navigationJammingEffect = 0, bool providesEcm = false, double? carriedMassKg = null, string carriedMassDataStatus = "Unknown", string carriedMassSourceUrl = "", WeaponPropulsionType propulsionType = WeaponPropulsionType.Unknown, string propulsionTypeDataStatus = "Unknown", string propulsionTypeSourceUrl = "", AircraftWeaponLaunchEnvelope? aircraftLaunchEnvelope = null)
    {
        if (carriedMassKg.HasValue && (!double.IsFinite(carriedMassKg.Value) || carriedMassKg.Value < 0.0))
        {
            throw new ArgumentOutOfRangeException(nameof(carriedMassKg), carriedMassKg, "Carried mass must be a finite non-negative kg value.");
        }
        if (carriedMassKg.HasValue && (string.IsNullOrWhiteSpace(carriedMassDataStatus) || string.IsNullOrWhiteSpace(carriedMassSourceUrl)))
        {
            throw new ArgumentException("A populated carried-mass value requires an explicit status and source URL.");
        }

        return new WeaponDefinition(id, name, role, range, speed, warhead, pk, cooldown, antiBallistic, guidance, source,
            maximumEngagementAltitudeKm, electronicWarfareFunctions, radarJammingRadiusKm, radarJammingEffect,
            communicationJammingRadiusKm, communicationJammingEffect, navigationJammingRadiusKm,
            navigationJammingEffect, providesEcm)
        {
            CarriedMassKg = carriedMassKg,
            CarriedMassDataStatus = carriedMassDataStatus,
            CarriedMassSourceUrl = carriedMassSourceUrl,
            PropulsionType = propulsionType,
            PropulsionTypeDataStatus = propulsionTypeDataStatus,
            PropulsionTypeSourceUrl = propulsionTypeSourceUrl,
            AircraftLaunchEnvelope = aircraftLaunchEnvelope
        };
    }

    private static UnitDefinition U(string id, string name, string country, string service, UnitKind kind, double hp, double speed, double detection, double signature, bool rwr, bool ecm, int hardpoints, IReadOnlyList<LoadoutEntry> loadout, IReadOnlyList<string> compatible, string notes, string source, int autoEngagementChannels = 1, int autoMissilesPerTarget = 2, int radarTrackChannels = 0, double defaultAltitudeKm = 0, int defaultCountermeasureCount = 0, double electronicWarfareRadiusKm = 0, double electronicWarfareEffect = 0, RadarBand radarBand = RadarBand.None, RadarRecognitionCapability radarRecognition = RadarRecognitionCapability.Identify, double rwrDetectionKm = 0, IReadOnlyList<RadarBand>? rwrDetectableBands = null, RwrBearingResolution rwrBearingResolution = RwrBearingResolution.None, double rwrCoverageDegrees = 0, RwrEmitterRecognition rwrEmitterRecognition = RwrEmitterRecognition.None, double radarAzimuthDegrees = 0, double radarRotationPeriodSeconds = 0, double radarBeamWidthDegrees = 0, SonarMode sonarMode = SonarMode.None, double activeSonarDetectionKm = 0, double passiveSonarDetectionKm = 0, double sonarSignatureScale = 1, string? hullNumberPrefix = null, int hullNumberStart = 1, double submergedDepthKm = 0, double communicationJammingRadiusKm = 0, double communicationJammingEffect = 0, IReadOnlyList<LoadoutPreset>? loadoutPresets = null, double fuelEnduranceMinutes = 0, double dataLinkJammingResistance = 0, ElectronicWarfareFunction electronicWarfareFunctions = ElectronicWarfareFunction.None, RadarFunction radarFunctions = RadarFunction.None, string? airDefenseSystemId = null, AirDefenseComponentRole airDefenseRole = AirDefenseComponentRole.None, SensorModality sensorModality = SensorModality.ActiveRadar, double airDefenseCoordinationRangeKm = 45, double navigationJammingRadiusKm = 0, double navigationJammingEffect = 0, double resupplyTimeMultiplier = 1, double maintenanceRadiusKm = 0, double maintenanceRateHitPointsPerMinute = 0, double communicationRelayRangeKm = 0, double dataLinkJammingResistanceBonus = 0, RadarScanMechanism radarScanMechanism = RadarScanMechanism.Mechanical, bool? supportsTws = null, bool supportsAutomaticCountermeasureProgram = false, double infraredSignatureScale = 1, double maximumCargoMassKg = 0, string? maximumCargoMassDataStatus = null, string? maximumCargoMassSourceUrl = null, bool supportsLaserDesignation = false, double laserDesignationRangeKm = 0)
    {
        var definition = new UnitDefinition(id, name, country, service, kind, hp, speed, detection, signature, rwr, ecm,
            hardpoints, loadout, compatible, notes, source, autoEngagementChannels, autoMissilesPerTarget, radarTrackChannels,
            defaultAltitudeKm, defaultCountermeasureCount, electronicWarfareRadiusKm, electronicWarfareEffect, radarBand,
            radarRecognition, rwrDetectionKm, rwrDetectableBands, rwrBearingResolution, rwrCoverageDegrees,
            rwrEmitterRecognition, radarAzimuthDegrees, radarRotationPeriodSeconds, radarBeamWidthDegrees, sonarMode,
            activeSonarDetectionKm, passiveSonarDetectionKm, sonarSignatureScale, hullNumberPrefix, hullNumberStart,
            submergedDepthKm, communicationJammingRadiusKm, communicationJammingEffect, loadoutPresets,
            fuelEnduranceMinutes, dataLinkJammingResistance, electronicWarfareFunctions, radarFunctions, airDefenseSystemId,
            airDefenseRole, sensorModality, airDefenseCoordinationRangeKm, navigationJammingRadiusKm,
            navigationJammingEffect, resupplyTimeMultiplier, maintenanceRadiusKm, maintenanceRateHitPointsPerMinute,
            communicationRelayRangeKm, dataLinkJammingResistanceBonus, null, radarScanMechanism, supportsTws);

        definition = definition with
        {
            SupportsAutomaticCountermeasureProgram = supportsAutomaticCountermeasureProgram,
            InfraredSignatureScale = Math.Clamp(infraredSignatureScale, 0.05, 10.0),
            MaximumCargoMassKg = maximumCargoMassKg,
            MaximumCargoMassDataStatus = maximumCargoMassDataStatus,
            MaximumCargoMassSourceUrl = maximumCargoMassSourceUrl,
            SupportsLaserDesignation = supportsLaserDesignation,
            LaserDesignationRangeKm = laserDesignationRangeKm
        };

        if (kind is UnitKind.Aircraft or UnitKind.Helicopter)
        {
            // The existing UnitDefinition.AircraftConfig is the physics input owner.
            // Populate it once from the catalogue; do not derive mass from speed on every step.
            definition = definition with { AircraftConfig = CreateAircraftConfig(definition) };
        }

        return definition;
    }

    private static UnitDefinition CreateF16Pw229Variant(UnitDefinition genericF16)
    {
        return CreateF16EngineVariant(genericF16, "f16c_pw229",
            "F-16C/D Block 50/52+ (F100-PW-229)", "F100-PW-229");
    }

    private static UnitDefinition CreateF16Ge129Variant(UnitDefinition genericF16)
    {
        return CreateF16EngineVariant(genericF16, "f16c_ge129",
            "F-16C/D Block 50/52+ (F110-GE-129)", "F110-GE-129");
    }

    private static UnitDefinition CreateF16EngineVariant(UnitDefinition genericF16,
        string id, string name, string engineVariant)
    {
        AircraftConfig genericConfig = genericF16.AircraftConfig
            ?? throw new InvalidOperationException("The generic F-16C definition must be configured before its engine-specific variant is derived.");
        return genericF16 with
        {
            Id = id,
            Name = name,
            Notes = genericF16.Notes + $" 本条目保留发动机型号身份（{engineVariant}）；燃油消耗使用共享估算模型，不应用该变型专属曲线。",
            AircraftConfig = genericConfig with
            {
                EngineFuelFlowProfile = null,
                DataStatus = genericConfig.DataStatus + "; engine-variant-specific fuel flow is not source-verified for this catalog entry and uses the shared estimated fallback",
                ReferenceConditions = genericConfig.ReferenceConditions + $" Engine identity retained: {engineVariant}; no variant-specific fuel-flow curve is applied."
            }
        };
    }

    private static AircraftConfig CreateAircraftConfig(UnitDefinition definition)
    {
        AircraftConfig estimate = SimulationWorld.GetAircraftConfig(definition);
        return definition.Id switch
        {
            "mig21bis" => estimate with
            {
                PositiveGLimit = 8.5,
                DataStatus = "U.S. Army ODIN WEG lists MiG-21bis Fishbed-L/N and states the MiG-21 family G-limit increased from +7G in early variants to +8.5G in the latest variants. The catalog applies +8.5G only as an explicit family-level positive limit for this bis representation; the source does not assign the limit to a named test subtype or provide its test configuration/conditions. Negative G, mass, fuel, thrust, aerodynamic coefficients and the complete flight envelope remain estimated or unknown",
                ReferenceSourceUrl = MiG21FamilySource,
                ReferenceConditions = "No matching test mass, stores, altitude, speed, power setting, duration or measurement method is stated for the family +8.5G limit. Applying the latest-variant family boundary to MiG-21bis is an explicit family-to-variant assumption, not a matched-condition flight-envelope calibration; the negative-G boundary remains estimated."
            },
            "ah64d" => estimate with
            {
                // Army's AH-64D/E comparison explicitly distinguishes D and E gross weights;
                // this D-model catalog entry uses only the D-specific published cap.
                MaximumTakeoffMassKg = Ah64dPublishedMaximumGrossWeightKg,
                RotorDiskAreaM2 = Math.PI * Math.Pow(48.0 * 0.3048 * 0.5, 2.0),
                MaximumRotorShaftPowerWatts = 2.0 * 1900.0 * 745.69987158227022,
                RotorUsefulPowerFractionEstimate = 0.65,
                DataStatus = Ah64dDataStatusR606,
                ReferenceSourceUrl = "https://www.army.mil/article/137579/AH_64E_APACHE_ATTACK_HELICOPTER/",
                ReferenceConditions = Ah64dReferenceConditionsR606
            },
            "ka52" => estimate with
            {
                MaximumTakeoffMassKg = Ka52PublishedMaximumTakeoffMassKg,
                RotorDiskAreaM2 = Math.PI * Math.Pow(14.5 * 0.5, 2.0),
                MaximumRotorShaftPowerWatts = 2.0 * 2400.0 * 745.69987158227022,
                RotorUsefulPowerFractionEstimate = 0.65,
                DataStatus = Ka52DataStatusR605,
                ReferenceSourceUrl = Ka52Source,
                ReferenceConditions = Ka52ReferenceConditionsR605
            },
            "ka31" => estimate with
            {
                RotorDiskAreaM2 = Math.PI * Math.Pow(15.9 * 0.5, 2.0),
                MaximumRotorShaftPowerWatts = 2.0 * 2200.0 * 745.69987158227022,
                RotorUsefulPowerFractionEstimate = 0.65,
                DataStatus = "The 2011 U.S. Army WEG Ka-31 entry lists a 15.9-m main rotor and twin 2,200-shp Isotov TV3-117KM engines. Rosoboronexport separately lists 12,500-kg takeoff weight while the WEG lists 10,700/11,000-kg normal/maximum takeoff weight; this mass conflict is not resolved or transferred. Rotor useful-power fraction, ISA power lapse and full flight envelope remain estimates or unknown",
                ReferenceSourceUrl = Ka31Source + "; https://cgsc.contentdm.oclc.org/digital/api/collection/p4013coll11/id/2090/download",
                ReferenceConditions = "U.S. Army WEG 2011 Vol. 2 Ka-31 entry: main rotor diameter 15.9 m; 2x2,200 shp Isotov TV3-117KM; normal/maximum takeoff weights 10,700/11,000 kg. Rosoboronexport Ka-31 product sheet separately lists 12,500 kg takeoff weight, 220 km/h maximum speed, 3,500 m maximum patrol altitude and 2.5 h patrol endurance. The conflicting takeoff masses are retained as a source discrepancy; the existing catalog mass/fuel estimates are not overwritten. One projected disk area is used for the overlapping coaxial rotor system. The 0.65 useful-induced-power fraction and linear ISA-density power lapse are estimates. The 10-km fixed-step test is synthetic and above the published patrol altitude; it is not a ceiling or flight-envelope calibration."
            },
            "mi35m" => estimate with
            {
                WingAreaM2 = Mi35MWingAreaEstimateM2,
                ReferenceMassKg = Mi35MPublishedEmptyMassKg,
                FuelMassKg = Mi35MFuelCapacityEstimateKg,
                MilitaryThrustNewton = Mi35MMilitaryThrustEstimateNewton,
                RotorDiskAreaM2 = Math.PI * Math.Pow(17.3 * 0.5, 2.0),
                MaximumRotorShaftPowerWatts = 2.0 * 2200.0 * 745.69987158227022,
                RotorUsefulPowerFractionEstimate = 0.65,
                MaximumTakeoffMassKg = Mi35MPublishedMaximumTakeoffMassKg,
                DataStatus = Mi35MDataStatusR610,
                ReferenceSourceUrl = Mi35MBrochureSource + "; " + Mi35MSource + "; " + Mi35MTechnicalSource + "; " + Mi35MSerbianMoDSource,
                ReferenceConditions = Mi35MReferenceConditionsR610
            },
            "mi24p" => ApplyMi24pRotorPowerProfile(estimate),
            "mq9a" => estimate with
            {
                ReferenceMassKg = 2200,
                FuelMassKg = 1800,
                WingAreaM2 = 20.0,
                MilitaryThrustNewton = 18_000,
                AfterburnerThrustMultiplier = 1.0,
                PropulsionKind = AircraftPropulsionKind.Turboprop,
                MaximumShaftPowerWatts = 900.0 * 745.69987158227022,
                PropellerEfficiencyEstimate = 0.8,
                MinimumPowerSpeedMetersPerSecond = 40.0,
                DataStatus = "USAF MQ-9 fact sheet publishes 900 shp and NAVAIR publishes 240 KTAS; mass, area, propeller efficiency, power lapse and aerodynamic coefficients remain estimates; legacy jet-equivalent thrust is not used by the turboprop model",
                ReferenceSourceUrl = Mq9Source + "; https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104470/mq-9-reaper/",
                ReferenceConditions = "NAVAIR MQ-9A Block V: Honeywell TPE331-10, 240 KTAS, 10,500 lb MTOW and 3,900 lb fuel; USAF MQ-9 fact sheet: TPE331-10GD at 900 shaft horsepower. Engine designation/variant differs by suffix. The model uses published shaft power with an explicit estimated 0.80 propulsive-efficiency factor, the shared estimated density power lapse and a 40 m/s low-speed denominator floor; this is a powered-flight approximation, not a measured thrust curve or independent envelope validation."
            },
            "c130j30" => estimate with
            {
                WingAreaM2 = 162.1,
                ReferenceMassKg = 40_030.0,
                FuelMassKg = 12_000.0,
                MilitaryThrustNewton = 0.0,
                MaximumTakeoffMassKg = 74_389.0,
                AfterburnerThrustMultiplier = 1.0,
                AfterburnerFuelMultiplier = 1.0,
                PropulsionKind = AircraftPropulsionKind.Turboprop,
                MaximumShaftPowerWatts = 4.0 * 4_700.0 * 745.69987158227022,
                PropellerEfficiencyEstimate = 0.8,
                MinimumPowerSpeedMetersPerSecond = 40.0,
                DataStatus = "USAF ANG 2024 C-130J-30 Fast Facts publishes 40,030-kg operating empty mass, 74,389-kg maximum takeoff mass, four AE 2100D3 engines and 365 KTAS maximum cruise. Wing area, fuel mass, propulsive efficiency, minimum power speed, density lapse and aerodynamic/control coefficients are explicit model estimates; shaft power uses the published 4,700-shp-per-engine AE 2100D3 rating from the same public specification set.",
                ReferenceSourceUrl = C130j30PublishedSpecificationsSourceUrl + "; https://www.af.mil/About-Us/Fact-Sheets/Display/Article/1555054/c-130-hercules/",
                ReferenceConditions = "C-130J-30 public facts: 132 ft 7 in span, 40.41 m; maximum payload 46,700 lb/21,183 kg; maximum takeoff weight 164,000 lb/74,389 kg; operating empty weight 88,252 lb/40,030 kg; four Rolls-Royce AE 2100D3 engines with R391 propellers; 365 KTAS/675 km/h maximum cruise. Public maximum payload is not assumed simultaneous with every fuel/runway configuration. The powered-flight model uses the published aggregate shaft rating and explicit 0.80 propulsive-efficiency, ISA density lapse, and 40 m/s denominator-floor estimates; it is not a measured thrust curve or independent envelope validation."
            },
            "ch47f" => estimate with
            {
                ReferenceMassKg = Ch47fPublishedEmptyMassKg,
                MaximumTakeoffMassKg = Ch47fPublishedMaximumGrossMassKg,
                RotorDiskAreaM2 = Math.PI * Math.Pow(Ch47fPublishedMainRotorDiameterM * 0.5, 2.0),
                MaximumRotorShaftPowerWatts = 2.0 * 4_000.0 * 745.69987158227022,
                RotorUsefulPowerFractionEstimate = 0.65,
                DataStatus = "The U.S. Army publishes CH-47F empty and maximum gross weights, a 60-ft main-rotor diameter, 160-kt maximum cruise and T55-GA-714A engine output of 4,000 shp each. Empty mass, maximum gross mass, rotor disk area and aggregate rated shaft power are source-backed; fuel mass, rotor useful-power fraction, density lapse and full flight envelope remain estimates.",
                ReferenceSourceUrl = Ch47fPublishedSpecificationsSourceUrl + "; " + Ch47fArmyAviationManualSourceUrl + "; " + Ch47fEngineSourceUrl,
                ReferenceConditions = "U.S. Army CH-47F data: 24,578-lb empty weight; 50,000-lb maximum gross weight; 160-kt maximum cruise; up to 16,000-lb intra-theater payload in high/hot conditions. Army Aviation FM 3-04 lists a 60-ft main rotor and normal fuel endurance of about 2.5–3 hours; a separate Army engine article gives two T55-GA-714A engines at 4,000 shp each. The 16,000-lb payload is a cargo ceiling, not a fuel-independent allowance; the simulation separately enforces the 50,000-lb gross-mass limit. Generic fuel mass, 0.65 useful rotor-power fraction and ISA-density power lapse are estimates, not published calibration."
            },
            "a10c" => estimate with
            {
                ReferenceMassKg = 11_300,
                FuelMassKg = A10cPublishedFuelCapacityKg,
                WingAreaM2 = A10cFamilyWingAreaM2,
                MilitaryThrustNewton = A10cPublishedMilitaryThrustNewton,
                AfterburnerThrustMultiplier = 1.0,
                DataStatus = A10cPublishedDataStatus,
                ReferenceSourceUrl = A10cFamilyGeometrySourceUrl + "; " + A10cPublishedFuelCapacitySourceUrl,
                ReferenceConditions = A10cPublishedDataReferenceConditions
            },
            "su25" => estimate with
            {
                MilitaryThrustNewton = 2.0 * 4_100.0 * 9.80665,
                AfterburnerThrustMultiplier = 1.0,
                AfterburnerFuelMultiplier = 1.0,
                DataStatus = "Rostec publishes two R-95Sh engines at 4,100 kgf each; the Taiwan Ministry of National Defense identifies early-production Su-25 as using non-afterburning R-95Sh. This profile applies only to the base/early Su-25 representation; later derivatives, engine variants and all airframe/aerodynamic quantities remain estimated",
                ReferenceSourceUrl = "https://www.rostec.ru/media/news/grachi-prileteli-polveka-pervomu-poletu-su-25/; https://www.mnd.gov.tw/en/informationservices/publication/68487",
                ReferenceConditions = "Rostec reports R-95Sh thrust of 4,100 kgf per engine; 2 × 4,100 × 9.80665 = 80,414.53 N. Taiwan MND states early production Su-25 aircraft used non-afterburning R-95Sh engines; this is not a thrust curve, altitude correction or a value for Su-25SM/T/TM derivatives. Reference mass, fuel, wing area, rating conditions and aerodynamic/control coefficients remain estimates."
            },
            "ea6b" => estimate with
            {
                MilitaryThrustNewton = 2.0 * 11_200.0 * 4.448221615,
                MilitaryThrustRatingCondition = AircraftThrustRatingCondition.SeaLevelStatic,
                AfterburnerThrustMultiplier = 1.0,
                AfterburnerFuelMultiplier = 1.0,
                DataStatus = "The U.S. Naval History and Heritage Command publishes two Pratt & Whitney J52-P-408 engines at 11,200 lbf static thrust each; only this single non-augmented rating is modeled. Reference mass, fuel, area and aerodynamic/control coefficients remain estimated",
                ReferenceSourceUrl = Ea6BSource + "; https://www.navair.navy.mil/node/19256",
                ReferenceConditions = "NHHC EA-6B specifications: two J52-P-408 engines at 11,200 lbf static thrust each; 2 × 11,200 × 4.448221615 = 99,640.164176 N. NAVAIR confirms J52-P-408A powers EA-6B. The published static rating is used as the model's unaugmented engine rating; no separate afterburning setting is assumed. Reference mass, fuel, wing area, altitude/speed lapse and aerodynamic/control coefficients remain estimates."
            },
            "ea37b" => estimate with
            {
                MilitaryThrustNewton = 2.0 * 15_385.0 * 4.448221615,
                AfterburnerThrustMultiplier = 1.0,
                AfterburnerFuelMultiplier = 1.0,
                DataStatus = "The U.S. Air Force ACC EA-37B fact sheet publishes two Rolls-Royce BR700-710 C4-11 engines at 15,385 lbf each; the profile models the published single rating and does not create an undocumented afterburner mode. Reference mass, fuel, area and aerodynamic/control coefficients remain estimated",
                ReferenceSourceUrl = Ea37BSource + "; https://www.offutt.af.mil/News/Article-Display/Article/3589539/ec-37b-mission-design-series-designation-change-to-ea-37b/; https://www.rolls-royce.com/products-and-services/civil-aerospace/business-aviation/br710.aspx",
                ReferenceConditions = "ACC EA-37B fact sheet: two BR700-710 C4-11 engines at 15,385 lbf each; 2 × 15,385 × 4.448221615 = 136,871.77909355 N. The engine source gives one published thrust rating and no afterburning thrust schedule; no augmented mode is inferred. Reference mass, fuel, wing area, rating condition, altitude/speed lapse and aerodynamic/control coefficients remain estimates."
            },
            "yak130m" => estimate with
            {
                MilitaryThrustNewton = 2.0 * 2_500.0 * 9.80665,
                AfterburnerThrustMultiplier = 1.0,
                AfterburnerFuelMultiplier = 1.0,
                DataStatus = "UEC publishes the AI-222-25 maximum-mode rating of 2,500 kgf and identifies Yak-130 application; UEC describes the AI-222-25 installation on Yak-130M as a non-afterburning turbofan. The aircraft mass, fuel, area and aerodynamic/control coefficients remain estimated",
                ReferenceSourceUrl = "https://www.uecrus.com/products-and-services/products/boevaya-aviatsiya/dvigatel-ai-222-25/; https://uecrus.com/press/opytnyy-samolet-yak-130m-s-dvigatelyami-ai-222-25-vypolnil-pervyy-polet/",
                ReferenceConditions = "UEC AI-222-25 product data: maximum-mode thrust 2,500 kgf per engine; Yak-130M first-flight release identifies two AI-222-25 installations and calls the engine non-afterburning. 2 × 2,500 × 9.80665 = 49,033.25 N. The rating altitude/airspeed, installation losses and flight-envelope lapse are not given; aircraft mass, fuel, area and aerodynamic/control coefficients remain estimates."
            },
            "f14d" => estimate with
            {
                ReferenceMassKg = 19_838,
                FuelMassKg = F14dLot19InternalFuelCapacityKg,
                WingAreaM2 = F14dLot19WingAreaM2,
                MaximumTakeoffMassKg = F14dLot19MaximumTakeoffMassKg,
                MilitaryThrustNewton = 165_000,
                AfterburnerThrustMultiplier = 1.50,
                DataStatus = "NHHC museum exhibit: empty mass and max afterburning thrust published. F-14D Lot 19 table: wing area, internal fuel and maximum takeoff gross published. The sources disagree on empty mass (40,104 lb Lot 19 table versus 43,735 lb museum exhibit); the model retains the museum value. Dry-thrust split estimated; aerodynamic/control coefficients remain estimated.",
                ReferenceSourceUrl = F14dMuseumSourceUrl + "; " + F14dLot19TableSourceUrl,
                ReferenceConditions = "NHHC F-14D Lot 19 table: wing area 565 sq ft (565 × 0.09290304 = 52.4902176 m²), internal fuel 16,000 lb (16,000 × 0.45359237 = 7,257.47792 kg), maximum takeoff gross 74,348 lb (74,348 × 0.45359237 = 33,723.68552476 kg), and external fuel 4,000 lb, which is not modeled. That table lists 40,104 lb empty; the separate NHHC museum exhibit lists 43,735 lb empty, two 27,800-lbf engines, and 1,544 mph at 40,000 ft. The model retains the museum empty-mass value and does not claim the Lot 19 mass entries are a matched test configuration. The museum exhibit's 74,350-lb gross figure differs from the Lot 19 table's 74,348-lb maximum takeoff gross by 2 lb.",
            },
            "f15c" => estimate with { ReferenceMassKg = 14_379, FuelMassKg = 6_000, WingAreaM2 = 56.5, MilitaryThrustNewton = 145_000, AfterburnerThrustMultiplier = 1.45, DataStatus = "Engine thrust, wingspan, speed and ceiling published; mass interpretation, area, fuel and dry-thrust split estimated", ReferenceSourceUrl = F15EagleFactSheetSource, ReferenceConditions = "USAF F-15 C/D data: 23,450 lbf per engine, 31,700-lb weight, 68,000-lb MTOW, 1,875 mph and 65,000-ft ceiling." },
            "f15e" => estimate with
            {
                MaximumTakeoffMassKg = F15EPublishedMaximumTakeoffMassKg,
                DataStatus = "USAF F-15E fact sheet publishes maximum takeoff weight and maximum speed; reference mass, internal fuel, wing area, engine rating split, aerodynamic/control parameters and full envelope remain estimates.",
                ReferenceSourceUrl = F15EStrikeEagleFactSheetSource,
                ReferenceConditions = "USAF F-15E fact sheet lists 81,000 lb maximum takeoff weight (36,450 kg rounded on the page; exact conversion of the imperial source value 81,000 × 0.45359237 = 36,740.98197 kg) and 1,875 mph (1,875 × 1.609344 = 3,017.52 km/h). Its 37,500-lb weight is not labeled empty/basic weight or tied to a test condition and is not used as reference mass. The listed 35,550-lb fuel capacity includes three external tanks and conformal tanks, so it is not used as internal fuel. The sheet lists engines with differing 25,000–29,000-lbf thrust ratings but no matched operating condition; the model does not infer an installed thrust curve."
            },
            "f15ex" => estimate with
            {
                MaximumTakeoffMassKg = F15ExPublishedMaximumTakeoffMassKg,
                DataStatus = "Boeing publishes F-15EX maximum takeoff weight; only the existing maximum-takeoff-mass limit is source-backed here. Reference mass, fuel, wing area, propulsion ratings, and aerodynamic/control parameters remain estimates.",
                ReferenceSourceUrl = F15ExPublishedSpecificationsSourceUrl,
                ReferenceConditions = "Boeing F-15EX specifications list maximum takeoff weight 81,000 lb (their rounded metric display is 36,741 kg) and maximum speed Mach 2.5. The model transfers only 81,000 × 0.45359237 = 36,740.98197 kg into MaximumTakeoffMassKg as a gross-mass cap; this does not replace the generic estimated reference mass or fuel and does not provide an engine rating or a matched speed-test condition. Other flight-model fields remain estimated; no F-15C/D or F-15E mass, engine, or aerodynamic values are substituted."
            },
            "f16c" => estimate with
            {
                ReferenceMassKg = 8_936,
                FuelMassKg = 3_175,
                WingAreaM2 = 27.870912,
                MilitaryThrustNewton = 80_000,
                AfterburnerThrustMultiplier = 1.50,
                InducedDragFactor = 0.047,
                PositiveGLimit = 9,
                NegativeGLimit = -3,
                DataStatus = "NASA NESC generic F-16 reference wing area published as a variant-neutral geometric reference; USAF publishes weight without fuel, internal fuel, MTOW, maximum thrust, speed, ceiling and full-internal-fuel +9G capability; dry-thrust split, zero-lift drag, reduced-order lift/drag polar, control derivatives, stall/AoA response, fuel flow and full maneuver envelope estimated; complete aircraft calibration remains outstanding",
                ReferenceSourceUrl = "https://www.jba.af.mil/About/Fact-Sheets/Display/Article/4282145/f-16c-fighting-falcon/",
                ReferenceConditions = "USAF F-16C fact sheet: with a full load of internal fuel, the aircraft can withstand up to nine G; 19,700 lb weight without fuel, 7,000 lb internal fuel and 37,500 lb MTOW. The page does not define this no-fuel mass as empty/basic mass or state whether gun ammunition is included. Engine options span PW/GE; maximum speed is 1,500 mph / Mach 2 at altitude. NASA NESC 6DOF generic F-16 reference model lists S=300 ft^2 (27.870912 m^2); adopted as a variant-neutral geometric reference only, not a block-specific wing-area declaration. The generic DAVE-ML model applies near 10,000 ft MSL and 287.8 KEAS (about Mach 0.5); its coefficients are not applied to the F-16C reduced-order model. Fuel flow uses the shared estimated fallback across the generic and engine-identity entries because no condition-matched variant-specific curve is applied. The full aircraft envelope remains uncalibrated.",
            },
            "f22a" => estimate with { ReferenceMassKg = 19_700, FuelMassKg = 8_200, WingAreaM2 = 78.0, MilitaryThrustNewton = 210_000, AfterburnerThrustMultiplier = 1.48, DataStatus = "Empty mass, internal fuel, MTOW and engine thrust class published; area and dry-thrust split estimated", ReferenceSourceUrl = "https://www.af.mil/About-Us/Fact-Sheets/Display/Article/104506/f22/f-22-raptor/", ReferenceConditions = "USAF F-22A fact sheet; each F119 is 35,000-lbf class; speed stated as Mach 2 class, not a single tested value." },
            "f35a" => estimate with
            {
                ReferenceMassKg = 14_500,
                FuelMassKg = 8_391,
                WingAreaM2 = 42.7,
                MilitaryThrustNewton = F35APublishedIntermediateThrustNewton,
                AfterburnerThrustMultiplier = F35AIntermediateToMaximumThrustClassRatio,
                PositiveGLimit = 9,
                MilitaryThrustRatingCondition = AircraftThrustRatingCondition.Unspecified,
                DataStatus = F35ADataStatusR604,
                ReferenceSourceUrl = F35AFactSheetSourceUrl + "; " + F35AEngineSourceUrl,
                ReferenceConditions = F35AReferenceConditionsR604
            },
            "fa18ef" => estimate with
            {
                ReferenceMassKg = 14_500,
                FuelMassKg = 6_000,
                WingAreaM2 = 46.5,
                MaximumTakeoffMassKg = Fa18efPublishedMaximumTakeoffMassKg,
                MilitaryThrustNewton = 130_000,
                AfterburnerThrustMultiplier = 1.50,
                EngineMaximumAfterburningThrustProfile = AircraftEngineThrustCatalog.F414Ge400MaximumAfterburning,
                DataStatus = "NAVAIR publishes the F/A-18E/F 66,000-lb maximum takeoff gross weight, transferred to the existing takeoff-mass limit using exact pound-to-kilogram conversion; NAVAIR also publishes the twin-engine static-thrust class. GAO F414 maximum-thrust samples are mapped to the afterburner command only as an explicit inference. Reference mass, fuel capacity, wing area, military-thrust curve, and airframe aerodynamics remain estimated.",
                ReferenceSourceUrl = Fa18efPublishedMaximumTakeoffMassSourceUrl + "; " + AircraftEngineThrustCatalog.F414Ge400SourceUrl,
                ReferenceConditions = "NAVAIR F/A-18E/F lists 66,000 lb MTOW (29,932 kg); the paired metric value differs from the exact imperial conversion, 66,000 × 0.45359237 = 29,937.09642 kg, so the simulation uses the published 66,000-lb value converted exactly. The converted limit is applied by the existing aircraft mass/fuel-budget owner; it does not establish empty mass, usable fuel, or a matched combat load. GAO Appendix III Table III.1 labels F414-GE-400 values engine maximum thrust, but does not explicitly state afterburner setting; this simulation maps that maximum setting to its afterburner command as an inference. Source coverage: SLS/5,000 ft at Mach 0.8/0.9/1.0/1.2; 20,000 ft additionally at Mach 1.4; 40,000 ft additionally at Mach 1.4/1.6. It is per-engine thrust, not installed-aircraft or military-power data. Military-power thrust remains estimated; table-edge holds outside source coverage are estimates."
            },
            "ea18g" => estimate with
            {
                ReferenceMassKg = 15_011,
                FuelMassKg = 5_000,
                WingAreaM2 = 46.5,
                MilitaryThrustNewton = 130_000,
                AfterburnerThrustMultiplier = 1.50,
                EngineMaximumAfterburningThrustProfile = AircraftEngineThrustCatalog.F414Ge400MaximumAfterburning,
                DataStatus = "EA-18G-specific public empty/recovery weight, engine class, wingspan and ceiling; common F414-GE-400 maximum-thrust engine table (mapped to afterburner as an explicit inference); area, fuel allocation, military-thrust curve and airframe aerodynamics remain estimated",
                ReferenceSourceUrl = "https://www.navair.navy.mil/product/EA-18G-Growler; " + AircraftEngineThrustCatalog.F414Ge400SourceUrl,
                ReferenceConditions = "NAVAIR: 33,094-lb empty, 48,000-lb recovery weight, two F414 at 22,000 lbf static thrust each, 50,000-ft ceiling. GAO Appendix III Table III.1 labels the common F414-GE-400 values engine maximum thrust, but does not explicitly state afterburner setting; this simulation maps that maximum setting to its afterburner command as an inference. Source coverage: SLS/5,000 ft at Mach 0.8/0.9/1.0/1.2; 20,000 ft additionally at Mach 1.4; 40,000 ft additionally at Mach 1.4/1.6. It is per-engine thrust, not installed-aircraft or military-power data. Military-power thrust remains estimated; table-edge holds outside source coverage are estimates."
            },
            "typhoon" => estimate with { ReferenceMassKg = 11_000, FuelMassKg = 4_500, WingAreaM2 = 50.0, MilitaryThrustNewton = 120_000, AfterburnerThrustMultiplier = 1.50, DataStatus = "Wing area, empty mass and dry/afterburning engine thrust published; fuel and aero/controls estimated", ReferenceSourceUrl = "https://www.bundeswehr.de/en/organization/german-air-force/eurofighter", ReferenceConditions = "German Air Force: empty 11 t, wing area 50 m2, two EJ200 at 60/90 kN each; other partners publish variant/range differences." },
            "rafale_c" => estimate with { ReferenceMassKg = 10_000, FuelMassKg = 4_700, WingAreaM2 = 45.7, MilitaryThrustNewton = 97_600, AfterburnerThrustMultiplier = 1.51, PositiveGLimit = 9, NegativeGLimit = -3.2, DataStatus = "Empty-mass class, internal fuel, MTOW, max thrust, max speed and g limits published; area estimated", ReferenceSourceUrl = "https://www.dassault-aviation.com/en/defense/rafale/specifications-and-performance-data/", ReferenceConditions = "Dassault Rafale: 10-t empty class, 24.5-t MTOW, 4.7-t internal fuel, 2x7.5-tf max thrust; area estimated." },
            "gripen_c" => estimate with { ReferenceMassKg = 6_800, FuelMassKg = 2_400, WingAreaM2 = 30.0, MilitaryThrustNewton = 54_000, AfterburnerThrustMultiplier = 1.49, PositiveGLimit = 9, NegativeGLimit = -3, DataStatus = "Empty mass, internal fuel, MTOW, max thrust, speed and g limits published; area and dry-thrust split estimated", ReferenceSourceUrl = "https://www.saab.com/globalassets/markets/ukraine/docs/gripen-c-factsheet.pdf", ReferenceConditions = "Saab Gripen C: 6,800-kg empty, >2,400-kg internal fuel, 14-t MTOW, 80.5-kN max thrust, -3/+9g." },
            "mirage2000_5" => estimate with
            {
                PositiveGLimit = 9,
                NegativeGLimit = -3.2,
                DataStatus = "French MoD publishes Mirage 2000-5F maximum load factor −3.2/+9 g; Taiwan MND publishes 2000-5EI/DI G limits of 9 G and 3.2 G but does not state the latter sign. These are family-level published bounds only; mass, area, thrust, and the complete flight envelope remain estimated",
                ReferenceSourceUrl = "https://www.defense.gouv.fr/en/node/14361; https://www.mnd.gov.tw/en/informationservices/publication/13448",
                ReferenceConditions = "French MoD Mirage 2000-5F: maximum load factor −3.2/+9 g; test mass, speed, altitude, stores, and duration are unspecified. Taiwan MND Mirage 2000-5EI/DI: G limit is stated as 9 G and 3.2 G, without assigning a sign to the latter. The catalog row remains a multi-variant Mirage 2000-5 alias, so this common-bound transfer is explicit; it is not subtype-specific maneuver or full-envelope calibration."
            },
            "su30sm" => estimate with { ReferenceMassKg = 18_000, FuelMassKg = 6_000, WingAreaM2 = 62.0, MilitaryThrustNewton = 220_000, AfterburnerThrustMultiplier = 1.35, DataStatus = "Mass, area, thrust and fuel are estimated; public Su-30SME sibling data are not substituted for SM", ReferenceSourceUrl = "https://roe.ru/pdfs/pdf_6932.pdf", ReferenceConditions = "ROE Su-30SME is a related export derivative only (34-t MTOW, Mach 1.75, 16,100-m ceiling); this profile remains estimated for SM." },
            "su34" => estimate with { ReferenceMassKg = 22_000, FuelMassKg = 11_250, WingAreaM2 = 62.0, MilitaryThrustNewton = 220_000, AfterburnerThrustMultiplier = 1.35, DataStatus = "Internal fuel, MTOW, speed and ceiling published for Su-34E; reference mass, area and thrust estimated", ReferenceSourceUrl = "https://roe.ru/pdfs/pdf_1959.pdf", ReferenceConditions = "ROE Su-34E: 45.1-t MTOW, 11.25-t internal fuel, Mach 1.5, ceiling 15,350 m; export variant caveat." },
            "tu160m" => estimate with { DataStatus = "Rostec reports Tu-160M maximum speed up to 2,000 km/h; mass, wing area, thrust split and remaining flight-model parameters are estimated", ReferenceSourceUrl = "https://rostec.ru/en/media/news/tu-160m-makes-first-flight-with-new-engines/", ReferenceConditions = "Rostec Tu-160M source: speed up to 2,000 km/h; altitude, test mass, stores and measurement conditions are not stated. Catalog MaxSpeedKph is an unconditioned global speed bound, not a measured altitude-envelope point; all unsourced AircraftConfig fields remain estimates." },
            "su35s" => estimate with
            {
                ReferenceMassKg = 18_500,
                FuelMassKg = Su35SPublishedInternalFuelCapacityKg,
                WingAreaM2 = 62.0,
                MilitaryThrustNewton = Su35SPublishedDryThrustNewton,
                AfterburnerThrustMultiplier = Su35SPublishedAfterburnerThrustMultiplier,
                PositiveGLimit = 9,
                SupersonicDragIncrementEstimate = 0.01844,
                DataStatus = "Maximum internal fuel capacity, dry thrust, and full-afterburner special-mode thrust published by UAC; engine altitude/speed lapse, installation losses, empty mass/area, and aerodynamic/control coefficients remain estimated; transonic drag increment 0.01844 is a legacy two-point estimate (not published) derived under the former exponential density approximation and is not validated under ISA density",
                ReferenceSourceUrl = "https://roe.ru/pdfs/pdf_4667.pdf; " + Su35SManufacturerSourceUrl,
                ReferenceConditions = "ROE Su-35: 25.3-t normal takeoff with stated 2×RVV-AE + 2×R-73E load; 34.5-t MTOW; 1,400 km/h at 200 m and Mach 2.25 at 11,000 m. UAC publishes a maximum internal fuel capacity of 11,300 kg; this is modeled as full-tank FuelMassKg capacity. ROE does not state the fuel quantity for its 25.3-t normal-takeoff loadout, so that figure is not used to infer full internal fuel capacity. UAC Su-35/Su-35S specification lists two 117S engines, maximum dry thrust 2×8,800 kgf = 172,597.04 N, and full-afterburner special mode 2×14,500 kgf = 284,392.85 N; the model preserves their ratio without rounding. UAC does not state the engine rating altitude, airspeed, installation losses, or thrust lapse, so these rated values anchor the configuration only; production altitude/speed thrust factors remain model estimates. SupersonicDragIncrementEstimate=0.01844 is a legacy force-balance estimate derived under the former exponential density approximation; it is not published aerodynamic data and has not been revalidated after switching the force model to ISA density. The source does not publish aerodynamic drag coefficients, so the same two speed anchors cannot serve as independent validation. Altitude intervals are linearly interpolated; endpoint hold outside the published interval is an explicit model assumption.",
                PublicSpeedEnvelope = Array.AsReadOnly(new[]
                {
                    new AircraftSpeedEnvelopePoint(0.2, 1400.0, null, "ROE: max horizontal-flight airspeed at H=200 m is 1,400 km/h."),
                    new AircraftSpeedEnvelopePoint(11.0, null, 2.25, "ROE: max horizontal-flight airspeed at H=11,000 m is Mach 2.25; converted to TAS with ISA temperature at 11 km.")
                })
            },
            "ac130u" => estimate with
            {
                ReferenceMassKg = 34_000,
                FuelMassKg = 20_000,
                WingAreaM2 = 162.0,
                MilitaryThrustNewton = 100_000,
                AfterburnerThrustMultiplier = 1.0,
                PropulsionKind = AircraftPropulsionKind.Turboprop,
                MaximumShaftPowerWatts = 4.0 * 4_300.0 * 745.69987158227022,
                PropellerEfficiencyEstimate = 0.8,
                MinimumPowerSpeedMetersPerSecond = 40.0,
                DataStatus = "USAF publishes 4x4,300 shp, 300 mph at sea level, MTOW and ceiling; mass, wing area, propeller efficiency, power lapse and aerodynamic coefficients remain estimates; legacy jet-equivalent thrust is not used by the turboprop model",
                ReferenceSourceUrl = Ac130uFactSheetSourceUrl,
                ReferenceConditions = "USAF AC-130U: four T56-A-15 at 4,300 shaft horsepower each, maximum speed 300 mph at sea level, 155,000-lb MTOW and 25,000-ft ceiling. Catalog speed stores the exact unit conversion 300 x 1.609344 = 482.8032 km/h; the source precision remains 300 mph, so the decimal places reflect conversion precision, not a more precise measured speed. The model uses the published aggregate shaft power with explicit estimated 0.80 propulsive efficiency, shared estimated density power lapse and 40 m/s low-speed denominator floor; this is not a measured thrust curve or independent envelope validation."
            },
            "b52h" => estimate with
            {
                ReferenceMassKg = 83_250,
                FuelMassKg = B52HPublishedFuelCapacityKg,
                WingAreaM2 = B52HPublishedWingAreaM2,
                MilitaryThrustNewton = B52HPublishedMilitaryThrustNewton,
                MilitaryThrustRatingCondition = AircraftThrustRatingCondition.SeaLevelStatic,
                AfterburnerThrustMultiplier = 1.0,
                PositiveGLimit = 2.5,
                NegativeGLimit = -1.0,
                MaximumTakeoffMassKg = B52HPublishedMaximumTakeoffMassKg,
                TakeoffThrustNewton = B52HPublishedMaximumThrustNewton,
                DataStatus = B52HDataStatusR603,
                ReferenceSourceUrl = B52Source + "; https://www.generalstaff.org/CDA/Air/B-52/B-52H_Stratofortress_SAC_FEB-1963.pdf",
                ReferenceConditions = B52HReferenceConditionsR603
            },
            "b1b" => estimate with { ReferenceMassKg = 86_183, FuelMassKg = 120_326, WingAreaM2 = 181.0, MilitaryThrustNewton = 355_000, AfterburnerThrustMultiplier = B1BPublishedAfterburnerThrustLowerBoundNewton / 355_000.0, PositiveGLimit = 2.5, NegativeGLimit = -1.0, DataStatus = B1BDataStatusR600, ReferenceSourceUrl = "https://www.afgsc.af.mil/About/Fact-Sheets/Article/630718/b-1b-lancer/", ReferenceConditions = B1BReferenceConditionsR600 },
            "b2a" => estimate with
            {
                ReferenceMassKg = 72_575,
                FuelMassKg = 75_750,
                WingAreaM2 = 460.0,
                MilitaryThrustNewton = 4.0 * 17_300.0 * 4.448221615,
                AfterburnerThrustMultiplier = 1.0,
                AfterburnerFuelMultiplier = 1.0,
                PositiveGLimit = 2.5,
                NegativeGLimit = -1.0,
                DataStatus = "USAF Global Strike Command publishes B-2A installed thrust per engine and GE identifies four F118-100 engines as non-afterburning. The manufacturer lists a separate 19,000-lbf F118-100 rating, while the aircraft fact sheet lists 17,300 lbf per engine; this model uses the aircraft-level figure and preserves the unresolved rating/source difference. Wing area, mass interpretation, fuel allocation and aerodynamic/control coefficients remain estimated",
                ReferenceSourceUrl = "https://www.afgsc.af.mil/About-Us/Fact-Sheets/Article/630717/b-2-spirit/; https://www.geaerospace.com/sites/default/files/datasheet-F118.pdf",
                ReferenceConditions = "AFGSC B-2A fact sheet: four engines at 17,300 lbf each; GE states B-2A is powered by four F118-100 engines and that the F118 has no afterburner, while its datasheet lists 19,000 lbf for F118-100. The published figures differ and do not provide matched measurement conditions; 4 × 17,300 × 4.448221615 = 307,816.935758 N is retained from the aircraft-level source rather than mixing ratings. B-2A weight 72,575 kg, MTOW 152,634 kg and fuel 75,750 kg are from the USAF aircraft sheet; wing area, fuel allocation and flight-envelope/aerodynamic coefficients remain estimated."
            },
            "e3_sentry" => estimate with
            {
                ReferenceMassKg = 92_986,
                FuelMassKg = 45_000,
                WingAreaM2 = 283.0,
                MilitaryThrustNewton = 4.0 * 20_500.0 * 4.4482216152605,
                MilitaryThrustRatingCondition = AircraftThrustRatingCondition.Unspecified,
                AfterburnerThrustMultiplier = 1.0,
                PositiveGLimit = 2.5,
                NegativeGLimit = -1.0,
                DataStatus = "USAF publishes the E-3 zero-fuel weight, MTOW, per-engine sea-level thrust, optimum cruise speed and ceiling; the published engine rating mode/static-speed condition is unspecified; wing area/fuel split/aerodynamic coefficients remain estimated",
                ReferenceSourceUrl = E3Source,
                ReferenceConditions = "USAF E-3: zero-fuel weight 205,000 lb (published metric 92,986 kg); MTOW 325,000 lb (published metric 147,418 kg); 4 x 20,500 lbf per engine at sea level = 364,754.172451361 N total using the NIST SP 811 footnote-23 exact lbf-to-newton factor. The source does not specify engine rating mode or static-speed condition, so MilitaryThrustRatingCondition remains Unspecified; this scalar is not an installed in-flight thrust map. Optimum cruise is published as 360 mph/Mach 0.48, not maximum speed, but cruise altitude, mass/stores and power condition are absent. Fuel capacity is published as 21,000 US gal (79,494 L), but fuel mass conversion and loading remain estimates; wing area/aerodynamic coefficients, installation loss and speed/altitude thrust lapse remain estimated."
            },
            "a50u" => estimate with { ReferenceMassKg = 90_000, FuelMassKg = 40_000, WingAreaM2 = 300.0, MilitaryThrustNewton = 390_000, AfterburnerThrustMultiplier = 1.0, PositiveGLimit = 2.5, NegativeGLimit = -1.0, DataStatus = "A-50U-specific mass, wing area, fuel, thrust and full flight envelope not published in an adopted authoritative source; all AircraftConfig performance values below are explicit estimates; related Il-76MD-90A is context only", ReferenceSourceUrl = "https://uacrussia.ru/en/aircraft/lineup/l/IL-76MD-90A/", ReferenceConditions = "UAC Il-76MD-90A family context only: 50.5-m span, 210-t MTOW, four PS-90A-76 at 16,000 kgf each; those variant-specific values are not transferred to A-50U. A-50U's 90-t reference mass, 40-t initial fuel, 300-m2 wing area, 390-kN military thrust and catalog 800-km/h speed remain estimates pending A-50U-specific evidence." },
            "e2d" => estimate with
            {
                ReferenceMassKg = 18_363,
                FuelMassKg = 5_000,
                WingAreaM2 = 65.0,
                MilitaryThrustNewton = 60_000,
                AfterburnerThrustMultiplier = 1.0,
                PositiveGLimit = 2.5,
                NegativeGLimit = -1.0,
                PropulsionKind = AircraftPropulsionKind.Turboprop,
                MaximumShaftPowerWatts = 2.0 * 5_100.0 * 745.69987158227022,
                PropellerEfficiencyEstimate = 0.8,
                MinimumPowerSpeedMetersPerSecond = 40.0,
                DataStatus = "NAVAIR publishes empty weight, 300+ kt, ceiling and 2x5,100 shp; initial fuel, propeller efficiency, power lapse and aerodynamic coefficients remain estimates; legacy jet-equivalent thrust is not used by the turboprop model",
                ReferenceSourceUrl = "https://www.navair.navy.mil/product/E-2D",
                ReferenceConditions = "NAVAIR E-2D: 40,484-lb empty weight, 300+ kt, 37,000-ft ceiling, two T56-A-427A at 5,100 shp each. 18,363-kg reference mass is the unit-converted empty weight; 5,000-kg initial fuel, 65-m2 wing area and catalog 650-km/h speed are estimates. The source's '80 ft 7 in' is a length despite being labeled Wing Area, so it is not used as an area. The model uses published aggregate shaft power with explicit estimated 0.80 propulsive efficiency, shared estimated density power lapse and 40 m/s low-speed denominator floor; this is not a measured thrust curve or independent envelope validation."
            },
            "e7_wedgetail" => estimate with { ReferenceMassKg = 46_000, FuelMassKg = 22_000, WingAreaM2 = 124.6, MilitaryThrustNewton = 240_000, AfterburnerThrustMultiplier = 1.0, PositiveGLimit = 2.5, NegativeGLimit = -1.0, DataStatus = "Boeing publishes E-7 identity, range and ceiling; reference mass, fuel, wing area, engine thrust and detailed flight envelope are explicit 737-family based estimates, not E-7 disclosed figures", ReferenceSourceUrl = "https://www.boeing.com/defense/patrol-early-warning-and-battle-management/e-7-aewc", ReferenceConditions = "Boeing E-7 published mission/range context only. The 46-t reference mass, 22-t initial fuel, 124.6-m2 wing area, 240-kN military thrust and 900-km/h catalog speed are simulation estimates; no E-7-specific figure is inferred from the page." },
            "kj500" => estimate with { ReferenceMassKg = 40_000, FuelMassKg = 15_000, WingAreaM2 = 130.0, MilitaryThrustNewton = 120_000, AfterburnerThrustMultiplier = 1.0, PositiveGLimit = 2.5, NegativeGLimit = -1.0, DataStatus = "Official public material confirms the KJ-500 type but does not disclose a complete flight-performance table; all AircraftConfig performance values are explicit estimates", ReferenceSourceUrl = "https://eng.mod.gov.cn/xb/News_213114/TopStories/4854435.html", ReferenceConditions = "Official source is used for type identity only. The 40-t reference mass, 15-t initial fuel, 130-m2 wing area, 120-kN military thrust and catalog 660-km/h speed remain simulation estimates pending type-specific data." },
            "h6k" => estimate with { ReferenceMassKg = 50_000, FuelMassKg = 30_000, WingAreaM2 = 165.0, MilitaryThrustNewton = 210_000, AfterburnerThrustMultiplier = 1.0, PositiveGLimit = 2.5, NegativeGLimit = -1.0, StallAngleOfAttackDegrees = 12.0, DataStatus = "Official public material confirms the H-6K type/role but does not disclose a complete flight-performance table; all AircraftConfig performance values are explicit estimates", ReferenceSourceUrl = "https://www.mod.go.jp/en/publ/w_paper/wp2023/DOJ2023_EN_Full.pdf", ReferenceConditions = "Official source is used for type/role context only. The 50-t reference mass, 30-t initial fuel, 165-m2 wing area, 210-kN military thrust and catalog 1,050-km/h speed remain simulation estimates; do not treat them as H-6K test data." },
            "tu95ms" => estimate with { ReferenceMassKg = 90_000, FuelMassKg = 55_000, WingAreaM2 = 310.0, MilitaryThrustNewton = 140_000, AfterburnerThrustMultiplier = 1.0, PositiveGLimit = 2.5, NegativeGLimit = -1.0, DataStatus = "UAC confirms the Tu-95MS type and turboprop configuration but the adopted source does not publish mass, wing area, thrust or a complete flight envelope; these AircraftConfig values are explicit estimates", ReferenceSourceUrl = "https://uacrussia.ru/en/aircraft/lineup/special/tu-95ms/", ReferenceConditions = "UAC Tu-95MS source supports aircraft identity, role and turboprop configuration only. The 90-t reference mass, 55-t initial fuel, 310-m2 wing area, 140-kN equivalent military thrust and catalog 925-km/h speed remain simulation estimates, not published Tu-95MS performance values." },
            _ => estimate with
            {
                DataStatus = "Estimated; no adopted type-specific flight-envelope source",
                ReferenceSourceUrl = string.Empty,
                ReferenceConditions = "Generic symbology-category estimate plus catalog speed seed only; not a measured/public aircraft configuration. See FLIGHT_MODEL_REFERENCES.md for per-model Unknown fields."
            }
        };
    }

    internal static AircraftConfig ApplyMi24pRotorPowerProfile(AircraftConfig estimate)
    {
        const double rotorDiameterFeet = 56.0 + 9.0 / 12.0;
        const double engineShaftHorsepowerEach = 2200.0;
        return estimate with
        {
            RotorDiskAreaM2 = Math.PI * Math.Pow(rotorDiameterFeet * 0.3048 * 0.5, 2.0),
            MaximumRotorShaftPowerWatts = 2.0 * engineShaftHorsepowerEach * 745.69987158227022,
            RotorUsefulPowerFractionEstimate = 0.65,
            DataStatus = "AIR FORCE Magazine March 1990 gives Mi-24P/Hind-F-specific main-rotor diameter 56 ft 9 in and two Isotov TV3-117 turboshafts rated 2,200 shp each. Rotor useful-power fraction, ISA-density power lapse, reference mass and full flight envelope remain estimated or unknown",
            ReferenceSourceUrl = estimate.ReferenceSourceUrl + "; " + Mi24pRotorSource,
            ReferenceConditions = estimate.ReferenceConditions + " AIR FORCE Magazine March 1990, Mi-24P/Hind-F entry: two Isotov TV3-117 turboshafts at 2,200 shp each and main-rotor diameter 56 ft 9 in (17.2974 m by exact unit conversion). The source does not state installed engine suffix, test mass, power setting, altitude-specific power lapse or a matching rotor-performance curve. Existing generic reference mass is unchanged. The shared rotor power limiter uses one main-rotor disk, an estimated 0.65 useful induced-power fraction and the model's estimated linear ISA-density power lapse; these do not constitute full-flight calibration."
        };
    }

    private static LoadoutEntry[] L(params (string Id, int Count)[] entries)
        => entries.Select(entry => new LoadoutEntry(entry.Id, entry.Count)).ToArray();

    private static LoadoutPreset P(string id, string name, string description, params (string Id, int Count)[] entries)
        => new(id, name, description, L(entries));
}
