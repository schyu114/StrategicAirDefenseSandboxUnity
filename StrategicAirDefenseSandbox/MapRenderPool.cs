using System.Drawing.Drawing2D;

namespace StrategicAirDefenseSandbox;

public enum BatchDragMode
{
    None,
    LinearArray,
    RectangleGrid
}

/// <summary>
/// 地图画布零 GC 分配静态资源池，集中管理高频渲染画笔、笔刷与字体。
/// </summary>
internal static class MapRenderPool
{
    public static readonly Color DefenderColor = Color.FromArgb(128, 224, 255);
    public static readonly Color AttackerColor = Color.FromArgb(255, 128, 128);

    public static readonly Pen DefenderPen = new(DefenderColor, 1.65f);
    public static readonly Pen AttackerPen = new(AttackerColor, 1.65f);
    public static readonly Pen SelectedWhitePen = new(Color.White, 2.4f);
    public static readonly Pen SelectionDotPen = new(Color.FromArgb(220, Color.White), 1.2f) { DashStyle = DashStyle.Dot };
    public static readonly Pen OutlinePen = new(Color.FromArgb(140, 175, 200, 218), 1);
    public static readonly Pen CenterLinePen = new(Color.FromArgb(80, 190, 200, 210), 1) { DashStyle = DashStyle.Dash };
    public static readonly Pen GridPen = new(Color.FromArgb(34, 178, 200, 220), 1);
    public static readonly Pen BlackPen1_1 = new(Color.Black, 1.1f);
    public static readonly Pen BlackPen1_45 = new(Color.Black, 1.45f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    public static readonly Pen WhitePen2 = new(Color.White, 2.0f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    public static readonly Pen GoldDashPen = new(Color.Gold, 2.2f) { DashStyle = DashStyle.Dash };
    public static readonly Pen DefenderMissilePen = new(Color.FromArgb(165, DefenderColor), 1.5f);
    public static readonly Pen AttackerMissilePen = new(Color.FromArgb(165, AttackerColor), 1.5f);
    public static readonly Pen SensorRingPen = new(Color.FromArgb(112, 102, 225, 186), 1.5f) { DashStyle = DashStyle.Dot };
    public static readonly Pen WeaponRingPen = new(Color.FromArgb(150, 255, 215, 80), 1.8f) { DashStyle = DashStyle.Dash };
    public static readonly Pen EwRingPen = new(Color.FromArgb(155, 204, 117, 255), 1.6f) { DashStyle = DashStyle.DashDot };

    // 批量拖拽与虚影辅助画笔
    public static readonly Pen GhostLinePen = new(Color.FromArgb(180, 100, 220, 255), 1.5f) { DashStyle = DashStyle.Dash };
    public static readonly Pen GhostRectPen = new(Color.FromArgb(180, 100, 255, 180), 1.5f) { DashStyle = DashStyle.Dash };
    public static readonly Pen GhostPowerOkPen = new(Color.FromArgb(190, 40, 220, 240), 1.5f) { DashStyle = DashStyle.Dash };
    public static readonly Pen GhostPowerWarnPen = new(Color.FromArgb(200, 255, 70, 70), 1.5f) { DashStyle = DashStyle.Dot };
    public static readonly Pen GhostForbiddenPen = new(Color.FromArgb(220, 240, 50, 50), 2.0f);

    public static readonly SolidBrush DefenderBrush = new(DefenderColor);
    public static readonly SolidBrush AttackerBrush = new(AttackerColor);
    public static readonly SolidBrush DefenderFillBrush = new(Color.FromArgb(218, DefenderColor));
    public static readonly SolidBrush AttackerFillBrush = new(Color.FromArgb(218, AttackerColor));
    public static readonly SolidBrush MapBackgroundBrush = new(Color.FromArgb(12, 27, 42));
    public static readonly SolidBrush DefenderZoneBrush = new(Color.FromArgb(22, DefenderColor));
    public static readonly SolidBrush AttackerZoneBrush = new(Color.FromArgb(22, AttackerColor));
    public static readonly SolidBrush GridBrush = new(Color.FromArgb(115, 190, 214, 226));
    public static readonly SolidBrush BlackBrush = new(Color.Black);
    public static readonly SolidBrush WhiteBrush = new(Color.White);
    public static readonly SolidBrush GoldBrush = new(Color.Gold);
    public static readonly SolidBrush LegendBrush = new(Color.FromArgb(220, 218, 231, 239));
    public static readonly SolidBrush HealthEmptyBrush = new(Color.FromArgb(120, 0, 0, 0));
    public static readonly SolidBrush HoverBackBrush = new(Color.FromArgb(225, 4, 10, 18));
    public static readonly SolidBrush UnknownFillBrush = new(Color.FromArgb(35, 255, 205, 55));
    public static readonly SolidBrush UnknownDotBrush = new(Color.FromArgb(245, 255, 205, 55));
    public static readonly Pen UnknownPen = new(Color.FromArgb(245, 255, 205, 55), 1.5f);

    // 鼠标框选多选画笔与画刷
    public static readonly Pen SelectionBoxPen = new(Color.FromArgb(220, 80, 220, 255), 1.5f) { DashStyle = DashStyle.Dash };
    public static readonly SolidBrush SelectionBoxBrush = new(Color.FromArgb(40, 80, 220, 255));

    // 战术小地图 (Minimap) 专用画刷与画笔
    public static readonly SolidBrush MinimapBackdropBrush = new(Color.FromArgb(215, 12, 20, 32));
    public static readonly Pen MinimapBorderPen = new(Color.FromArgb(180, 50, 130, 200), 1.5f);
    public static readonly Pen MinimapFrustumPen = new(Color.FromArgb(230, 255, 255, 255), 1.2f) { DashStyle = DashStyle.Dash };
    public static readonly SolidBrush MinimapDefenderBrush = new(Color.FromArgb(220, 100, 210, 255));
    public static readonly SolidBrush MinimapAttackerBrush = new(Color.FromArgb(220, 255, 100, 100));
    public static readonly SolidBrush MinimapSelectedBrush = new(Color.FromArgb(255, 255, 255, 255));
    public static readonly Font MinimapFont = new("Microsoft YaHei UI", 7.5f, FontStyle.Regular);

    // HUD 浮层与半透明预览
    public static readonly SolidBrush HudBackdropBrush = new(Color.FromArgb(200, 15, 22, 32));
    public static readonly SolidBrush GhostFillBrush = new(Color.FromArgb(110, 128, 224, 255));
    public static readonly SolidBrush GhostForbiddenBrush = new(Color.FromArgb(120, 230, 40, 40));
    public static readonly SolidBrush GhostPointBrush = new(Color.FromArgb(200, 255, 230, 80));

    // 战术击杀流与爆点效果专用资源
    public static readonly SolidBrush KillfeedCardBrush = new(Color.FromArgb(215, 14, 22, 34));
    public static readonly Pen KillfeedBorderPen = new(Color.FromArgb(140, 200, 100, 100), 1.0f);
    public static readonly SolidBrush BlastFillBrush = new(Color.FromArgb(90, 255, 120, 40));
    public static readonly Pen BlastOuterPen = new(Color.FromArgb(210, 255, 160, 50), 1.5f);
    public static readonly Font KillfeedFont = new("Microsoft YaHei UI", 8.5f, FontStyle.Regular);
    public static readonly Font BlastFont = new("Microsoft YaHei UI", 8.0f, FontStyle.Bold);

    // 防空交火引导光束与战术悬停标牌 (UX-14 & UX-15)
    public static readonly Pen EngagementBeamPen = new(Color.FromArgb(190, 56, 189, 248), 1.5f) { DashStyle = DashStyle.Dash };
    public static readonly Pen EngagementLeadPen = new(Color.FromArgb(210, 251, 146, 60), 1.4f) { DashStyle = DashStyle.Dot };
    public static readonly Pen TargetReticlePen = new(Color.FromArgb(235, 239, 68, 68), 1.6f);
    public static readonly SolidBrush HoverCardBackdropBrush = new(Color.FromArgb(235, 12, 19, 30));
    public static readonly Pen HoverCardBorderPen = new(Color.FromArgb(170, 56, 189, 248), 1.2f);
    public static readonly Pen HoverCardEnemyBorderPen = new(Color.FromArgb(170, 248, 113, 113), 1.2f);
    public static readonly Font HoverCardTitleFont = new("Microsoft YaHei UI", 8.5f, FontStyle.Bold);
    public static readonly Font HoverCardBodyFont = new("Microsoft YaHei UI", 7.5f, FontStyle.Regular);
    public static readonly SolidBrush ChannelNormalBrush = new(Color.FromArgb(230, 52, 211, 153));
    public static readonly SolidBrush ChannelFullBrush = new(Color.FromArgb(240, 248, 113, 113));

    // 发射架装填倒计时与就绪光环 (UX-16)
    public static readonly Pen ReloadTrackPen = new(Color.FromArgb(140, 20, 28, 40), 2.0f);
    public static readonly Pen ReloadSweepPen = new(Color.FromArgb(230, 250, 204, 21), 2.0f);
    public static readonly Pen LauncherReadyPen = new(Color.FromArgb(180, 74, 222, 128), 1.5f) { DashStyle = DashStyle.Dash };
    public static readonly Font ReloadFont = new("Microsoft YaHei UI", 7.0f, FontStyle.Bold);

    // 最小防空射程盲区与协同互锁走廊 (UX-18 & UX-19)
    public static readonly Pen DeadZonePen = new(Color.FromArgb(195, 239, 68, 68), 1.4f) { DashStyle = DashStyle.Dash };
    public static readonly SolidBrush DeadZoneFillBrush = new(Color.FromArgb(30, 239, 68, 68));
    public static readonly Font DeadZoneFont = new("Microsoft YaHei UI", 6.8f, FontStyle.Bold);
    public static readonly Pen InterlockingPen = new(Color.FromArgb(210, 52, 211, 153), 1.6f) { DashStyle = DashStyle.DashDot };
    public static readonly Pen InterlockingGapPen = new(Color.FromArgb(210, 251, 191, 36), 1.5f) { DashStyle = DashStyle.Dot };
    public static readonly SolidBrush InterlockingBackBrush = new(Color.FromArgb(220, 15, 23, 42));
    public static readonly Font InterlockingFont = new("Microsoft YaHei UI", 7.5f, FontStyle.Bold);

    // 巡逻航路点 ETA 标牌与战役评分看板 (UX-20 & GAME-07)
    public static readonly SolidBrush EtaBackBrush = new(Color.FromArgb(220, 15, 23, 42));
    public static readonly Font EtaFont = new("Microsoft YaHei UI", 7.2f, FontStyle.Bold);
    public static readonly SolidBrush ScorecardBackBrush = new(Color.FromArgb(240, 10, 18, 30));
    public static readonly Pen ScorecardBorderPen = new(Color.FromArgb(200, 56, 189, 248), 1.5f);
    public static readonly Font ScorecardTitleFont = new("Microsoft YaHei UI", 12.0f, FontStyle.Bold);
    public static readonly Font ScorecardBodyFont = new("Microsoft YaHei UI", 8.5f, FontStyle.Regular);

    // 威胁危险度标签与电磁静默 (UX-22 & UX-23)
    public static readonly SolidBrush ThreatCriticalBrush = new(Color.FromArgb(235, 220, 38, 38));
    public static readonly SolidBrush ThreatHighBrush = new(Color.FromArgb(235, 234, 88, 12));
    public static readonly SolidBrush ThreatMediumBrush = new(Color.FromArgb(220, 202, 138, 4));
    public static readonly Font ThreatFont = new("Microsoft YaHei UI", 6.8f, FontStyle.Bold);
    public static readonly Pen EmconPen = new(Color.FromArgb(140, 148, 163, 184), 1.4f) { DashStyle = DashStyle.Dash };

    // 战术集火与拦截交会点预判 (UX-24 & UX-25)
    public static readonly Pen FocusFirePen = new(Color.FromArgb(220, 239, 68, 68), 1.8f) { DashStyle = DashStyle.Dash };
    public static readonly SolidBrush FocusFireBrush = new(Color.FromArgb(240, 239, 68, 68));
    public static readonly Font PipFont = new("Microsoft YaHei UI", 7.0f, FontStyle.Bold);
    public static readonly Pen PipDiamondPen = new(Color.FromArgb(230, 52, 211, 153), 1.6f);
    public static readonly SolidBrush PipBackBrush = new(Color.FromArgb(210, 6, 78, 59));

    // 防空责任扇区光锥 (UX-26)
    public static readonly SolidBrush SectorConeBrush = new(Color.FromArgb(35, 14, 165, 233));
    public static readonly Pen SectorBorderPen = new(Color.FromArgb(180, 56, 189, 248), 1.2f) { DashStyle = DashStyle.Dash };
    public static readonly Font SectorLabelFont = new("Microsoft YaHei UI", 7.0f, FontStyle.Bold);

    // 弹药余量状态槽位矩阵 (UX-28)
    public static readonly SolidBrush AmmoSlotReadyBrush = new(Color.FromArgb(235, 34, 197, 94));
    public static readonly SolidBrush AmmoSlotReloadBrush = new(Color.FromArgb(235, 234, 179, 8));
    public static readonly Pen AmmoSlotEmptyPen = new(Color.FromArgb(190, 239, 68, 68), 1.0f);
    public static readonly SolidBrush AmmoSlotBackBrush = new(Color.FromArgb(220, 15, 23, 42));
    public static readonly Font AmmoSlotFont = new("Microsoft YaHei UI", 6.5f, FontStyle.Bold);

    // 敌方电子战干扰频标与压制走廊 (UX-29)
    public static readonly Pen EwStrobePen = new(Color.FromArgb(215, 217, 70, 239), 1.6f) { DashStyle = DashStyle.Dash };
    public static readonly SolidBrush EwConeBrush = new(Color.FromArgb(26, 192, 38, 211));
    public static readonly SolidBrush EwBadgeBrush = new(Color.FromArgb(220, 88, 28, 135));
    public static readonly Font EwFont = new("Microsoft YaHei UI", 7.0f, FontStyle.Bold);

    // 野战前进补给点 FARP (UX-30)
    public static readonly Pen FarpRingPen = new(Color.FromArgb(200, 34, 197, 94), 1.8f) { DashStyle = DashStyle.Dash };
    public static readonly SolidBrush FarpZoneBrush = new(Color.FromArgb(25, 34, 197, 94));
    public static readonly SolidBrush FarpBadgeBrush = new(Color.FromArgb(220, 20, 83, 45));
    public static readonly Font FarpFont = new("Microsoft YaHei UI", 7.0f, FontStyle.Bold);

    // 无源双站交叉测向定位 (UX-31)
    public static readonly Pen TriangulationDiamondPen = new(Color.FromArgb(240, 250, 204, 21), 2.0f);
    public static readonly SolidBrush TriangulationBadgeBrush = new(Color.FromArgb(230, 113, 63, 18));
    public static readonly Pen TriangulationLinePen = new(Color.FromArgb(170, 250, 204, 21), 1.2f) { DashStyle = DashStyle.Dot };
    public static readonly Font TriangulationFont = new("Microsoft YaHei UI", 7.0f, FontStyle.Bold);

    // 多源防空雷达网航迹融合置信度指示 (UX-32)
    public static readonly Pen TrackConfidenceLowPen = new(Color.FromArgb(190, 234, 179, 8), 1.5f) { DashStyle = DashStyle.Dash };
    public static readonly Pen TrackConfidenceMedPen = new(Color.FromArgb(220, 6, 182, 212), 1.8f);
    public static readonly Pen TrackConfidenceHighPen = new(Color.FromArgb(240, 34, 197, 94), 2.2f);
    public static readonly SolidBrush TrackConfidenceBadgeBrush = new(Color.FromArgb(225, 15, 23, 42));
    public static readonly Font TrackConfidenceFont = new("Microsoft YaHei UI", 7.0f, FontStyle.Bold);

    // 战术防空网自动组网拓扑与连通率 (UX-34)
    public static readonly Pen DataLinkPen = new(Color.FromArgb(180, 56, 189, 248), 1.4f) { DashStyle = DashStyle.DashDot };
    public static readonly Pen DataLinkBreakPen = new(Color.FromArgb(200, 239, 68, 68), 1.6f) { DashStyle = DashStyle.Dot };
    public static readonly Font DataLinkFont = new("Microsoft YaHei UI", 7.5f, FontStyle.Bold);

    // 弹道导弹落点倒计时与杀伤影响区 (UX-35)
    public static readonly Pen ImpactTargetPen = new(Color.FromArgb(240, 239, 68, 68), 2.0f);
    public static readonly SolidBrush ImpactZoneBrush = new(Color.FromArgb(35, 239, 68, 68));
    public static readonly SolidBrush ImpactBadgeBrush = new(Color.FromArgb(230, 127, 29, 29));
    public static readonly Font ImpactFont = new("Microsoft YaHei UI", 7.5f, FontStyle.Bold);

    // 阵地伴随近程防空系统自动守卫光环与末端拦截标牌 (UX-36)
    public static readonly Pen PointDefenseGuardPen = new(Color.FromArgb(200, 45, 212, 191), 1.8f) { DashStyle = DashStyle.Dash };
    public static readonly SolidBrush PointDefensePulseBrush = new(Color.FromArgb(30, 45, 212, 191));
    public static readonly Pen PointDefenseTargetPen = new(Color.FromArgb(235, 244, 63, 94), 1.6f) { DashStyle = DashStyle.Dot };
    public static readonly SolidBrush PointDefenseBadgeBrush = new(Color.FromArgb(220, 15, 118, 110));
    public static readonly Font PointDefenseFont = new("Microsoft YaHei UI", 7.5f, FontStyle.Bold);

    // 全局交战规则 (ROE) 状态标牌 (UX-37)
    public static readonly SolidBrush RoeFreeBrush = new(Color.FromArgb(220, 16, 185, 129));   // 墨绿 (Free)
    public static readonly SolidBrush RoeTightBrush = new(Color.FromArgb(225, 245, 158, 11));  // 琥珀黄 (Tight)
    public static readonly SolidBrush RoeHoldBrush = new(Color.FromArgb(230, 239, 68, 68));    // 绯红 (Hold)
    public static readonly Font RoeFont = new("Microsoft YaHei UI", 8.0f, FontStyle.Bold);

    // 雷达扇面换向指示 (UX-38) 与交战进入角态势标牌 (UX-39)
    public static readonly Pen RadarOrientationPen = new(Color.FromArgb(230, 56, 189, 248), 2.2f) { DashStyle = DashStyle.Dash };
    public static readonly SolidBrush AspectHeadOnBrush = new(Color.FromArgb(225, 16, 185, 129));   // 迎头 (Head-On 翠绿)
    public static readonly SolidBrush AspectBeamBrush = new(Color.FromArgb(230, 245, 158, 11));     // 侧切 (Beam 琥珀黄)
    public static readonly SolidBrush AspectTailBrush = new(Color.FromArgb(235, 239, 68, 68));      // 追击 (Tail 橙红)
    public static readonly Font AspectFont = new("Microsoft YaHei UI", 7.0f, FontStyle.Bold);

    // 发射阵地弹药偏好 (UX-40) 与临界突破警戒环/CPA (UX-41)
    public static readonly Pen CriticalBreachPen = new(Color.FromArgb(240, 239, 68, 68), 2.0f) { DashStyle = DashStyle.DashDot };
    public static readonly SolidBrush AmmoPrefAutoBrush = new(Color.FromArgb(220, 107, 114, 128));       // 灰色 (Auto)
    public static readonly SolidBrush AmmoPrefHypersonicBrush = new(Color.FromArgb(230, 236, 72, 153)); // 桃红 (Hypersonic)
    public static readonly SolidBrush AmmoPrefCruiseBrush = new(Color.FromArgb(225, 14, 165, 233));     // 天蓝 (Cruise)
    public static readonly SolidBrush AmmoPrefBallisticBrush = new(Color.FromArgb(230, 245, 158, 11));  // 琥珀 (Ballistic)
    public static readonly Font AmmoPrefFont = new("Microsoft YaHei UI", 7.5f, FontStyle.Bold);
    public static readonly SolidBrush CpaWarningBrush = new(Color.FromArgb(240, 220, 38, 38));          // CPA 强警示红

    // 杀伤概率 Pk 标牌 (UX-42) 与雷达告警方位玫瑰盘 (UX-43)
    public static readonly SolidBrush PkHighBrush = new(Color.FromArgb(235, 16, 185, 129));   // 杀伤概率 > 80% (翡翠绿)
    public static readonly SolidBrush PkMediumBrush = new(Color.FromArgb(235, 245, 158, 11));  // 杀伤概率 55%~80% (琥珀金)
    public static readonly SolidBrush PkLowBrush = new(Color.FromArgb(235, 239, 68, 68));     // 杀伤概率 < 55% (警示红)
    public static readonly Font PkFont = new("Microsoft YaHei UI", 7.5f, FontStyle.Bold);
    public static readonly Pen RwrRosePen = new(Color.FromArgb(220, 56, 189, 248), 1.6f);
    public static readonly SolidBrush RwrRoseBrush = new(Color.FromArgb(140, 15, 23, 42));
    public static readonly Pen RwrStrobePen = new(Color.FromArgb(245, 244, 63, 94), 2.0f);
    public static readonly Font RwrFont = new("Microsoft YaHei UI", 6.5f, FontStyle.Bold);

    // 超分辨率误差椭圆与地形遮挡盲区 (UX-44, UX-45)
    public static readonly Pen ErrorEllipsePen = new(Color.FromArgb(200, 52, 211, 153), 1.2f) { DashStyle = DashStyle.Dash };
    public static readonly SolidBrush TerrainShadowBrush = new(Color.FromArgb(60, 15, 23, 42));
    public static readonly Pen EmpWarningPen = new(Color.FromArgb(240, 168, 85, 247), 2.2f) { DashStyle = DashStyle.DashDot };
    public static readonly SolidBrush EmpWarningBrush = new(Color.FromArgb(220, 147, 51, 234));

    // 备用火控交接与防空杀伤区热力图 (UX-48, UX-49)
    public static readonly Pen FireControlHandoverPen = new(Color.FromArgb(230, 56, 189, 248), 1.8f) { DashStyle = DashStyle.Dash };
    public static readonly SolidBrush KillZoneSingleBrush = new(Color.FromArgb(35, 234, 179, 8)); // 1重叠覆盖 (淡琥珀金)
    public static readonly SolidBrush KillZoneMultiBrush = new(Color.FromArgb(45, 16, 185, 129)); // 2重叠以上交叉拦截 (翡翠绿)
    public static readonly SolidBrush DecoyBadgeBrush = new(Color.FromArgb(220, 249, 115, 22)); // 假目标/诱饵弹 (亮橙色)
    public static readonly SolidBrush EkranoplanBadgeBrush = new(Color.FromArgb(220, 14, 165, 233)); // 地效贴海突防 (天蓝色)

    // 字体复用
    public static readonly Font GridFont = new("Microsoft YaHei UI", 8);
    public static readonly Font LegendFont = new("Microsoft YaHei UI", 9);
    public static readonly Font HoverFont = new("Microsoft YaHei UI", 9, FontStyle.Bold);
    public static readonly Font HudLargeFont = new("Microsoft YaHei UI", 14, FontStyle.Bold);
    public static readonly Font HudSmallFont = new("Microsoft YaHei UI", 9, FontStyle.Regular);
    public static readonly Font FpsFont = new("Consolas", 9.5f, FontStyle.Bold);
    public static readonly Font CenterText8 = new(FontFamily.GenericSansSerif, 8.4f, FontStyle.Bold, GraphicsUnit.Pixel);
    public static readonly Font CenterText8_2 = new(FontFamily.GenericSansSerif, 8.2f, FontStyle.Regular, GraphicsUnit.Pixel);
    public static readonly Font CenterText11 = new(FontFamily.GenericSansSerif, 11f, FontStyle.Bold, GraphicsUnit.Pixel);
    public static readonly Font CenterText12 = new(FontFamily.GenericSansSerif, 12f, FontStyle.Regular, GraphicsUnit.Pixel);

    public static readonly StringFormat CenterFormat = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
}

/// <summary>
/// 批量部署位置计算辅助类。
/// </summary>
public static class BatchPlacementHelper
{
    /// <summary>
    /// 计算沿线段等距分布的点列表。
    /// </summary>
    public static IReadOnlyList<PointF> CalculateLinearPoints(PointF startKm, PointF endKm, double intervalKm = 20.0)
    {
        double dx = endKm.X - startKm.X;
        double dy = endKm.Y - startKm.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance < 5.0 || intervalKm <= 0.0)
        {
            return new[] { startKm };
        }

        int count = Math.Clamp((int)Math.Round(distance / intervalKm) + 1, 2, 16);
        var points = new List<PointF>(count);
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / (count - 1);
            points.Add(new PointF((float)(startKm.X + t * dx), (float)(startKm.Y + t * dy)));
        }
        return points;
    }

    /// <summary>
    /// 计算矩形范围内的网格点列表。
    /// </summary>
    public static IReadOnlyList<PointF> CalculateRectanglePoints(PointF startKm, PointF endKm, double spacingKm = 25.0)
    {
        float minX = Math.Min(startKm.X, endKm.X);
        float maxX = Math.Max(startKm.X, endKm.X);
        float minY = Math.Min(startKm.Y, endKm.Y);
        float maxY = Math.Max(startKm.Y, endKm.Y);
        double width = maxX - minX;
        double height = maxY - minY;

        if (width < 6.0 || height < 6.0 || spacingKm <= 0.0)
        {
            return new[] { startKm };
        }

        int cols = Math.Clamp((int)Math.Round(width / spacingKm) + 1, 2, 6);
        int rows = Math.Clamp((int)Math.Round(height / spacingKm) + 1, 2, 6);
        var points = new List<PointF>(cols * rows);

        for (int r = 0; r < rows; r++)
        {
            double ty = (double)r / (rows - 1);
            float y = (float)(minY + ty * height);
            for (int c = 0; c < cols; c++)
            {
                double tx = (double)c / (cols - 1);
                float x = (float)(minX + tx * width);
                points.Add(new PointF(x, y));
            }
        }
        return points;
    }
}
