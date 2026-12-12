#nullable enable annotations

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Core = StrategicAirDefenseSandbox;
using UnityEngine;

namespace StrategicAirDefenseSandbox.Unity
{
    /// <summary>Unity 原生版的本地状态保存。存档格式沿用原版 SavedGameState，不上传数据。</summary>
    public static class CoreStatePersistence
    {
        public sealed class SaveSlot
        {
            public SaveSlot(string fullPath, string label, DateTime updatedAtLocal, long sizeBytes, bool isQuickSave,
                int? version, string modeLabel, string compatibility)
            {
                FullPath = fullPath;
                Label = label;
                UpdatedAtLocal = updatedAtLocal;
                SizeBytes = sizeBytes;
                IsQuickSave = isQuickSave;
                Version = version;
                ModeLabel = modeLabel;
                Compatibility = compatibility;
            }

            /// <summary>仅供本地存档选择器回传；不会上传或发送到网络。</summary>
            public string FullPath { get; }
            public string Label { get; }
            public DateTime UpdatedAtLocal { get; }
            public long SizeBytes { get; }
            public bool IsQuickSave { get; }
            public int? Version { get; }
            public string ModeLabel { get; }
            public string Compatibility { get; }
        }

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { WriteIndented = true };

        private static string? _testStorageRootOverride;

        private static string StorageRoot
        {
            get { return string.IsNullOrWhiteSpace(_testStorageRootOverride) ? Application.persistentDataPath : _testStorageRootOverride; }
        }

        internal static void SetStorageRootForCommandLineTests(string? storageRoot)
        {
            _testStorageRootOverride = string.IsNullOrWhiteSpace(storageRoot) ? null : Path.GetFullPath(storageRoot);
        }

        public static string DefaultPath
        {
            get { return Path.Combine(StorageRoot, "last-battle.sadsave"); }
        }

        public static string SaveDirectory
        {
            get { return Path.Combine(StorageRoot, "saves"); }
        }

        public static bool Save(Core.SimulationWorld world, out string message)
        {
            try
            {
                WriteState(world, DefaultPath);
                message = "已保存本地状态：" + Path.GetFileName(DefaultPath);
                return true;
            }
            catch (Exception exception)
            {
                message = "保存失败：" + exception.Message;
                return false;
            }
        }

        public static bool Load(Core.SimulationWorld world, out string message, Core.TerrainMapLibrary? terrainMapLibrary = null)
        {
            return LoadFromPath(world, DefaultPath, out message, terrainMapLibrary);
        }

        /// <summary>创建一个不可覆盖的本地命名存档，供战局间选择加载。</summary>
        public static bool SaveNamed(Core.SimulationWorld world, string requestedName, out string fullPath, out string message)
        {
            fullPath = string.Empty;
            try
            {
                Directory.CreateDirectory(SaveDirectory);
                var stem = SanitizeSlotName(requestedName);
                if (string.IsNullOrWhiteSpace(stem))
                    stem = "战况-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");

                var candidate = Path.Combine(SaveDirectory, stem + ".sadsave");
                for (var ordinal = 2; File.Exists(candidate); ordinal++)
                    candidate = Path.Combine(SaveDirectory, stem + "-" + ordinal + ".sadsave");

                WriteState(world, candidate);
                fullPath = candidate;
                message = "已创建本地存档：" + Path.GetFileName(candidate);
                return true;
            }
            catch (Exception exception)
            {
                message = "保存失败：" + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// 导出到用户明确指定的 .sadsave 或 JSON 路径，格式与原 WinForms 版一致。
        /// 调用方只应在用户按下导出按钮后调用；若文件已存在会按该明确操作覆盖。
        /// </summary>
        public static bool SaveToExternalPath(Core.SimulationWorld world, string requestedPath, out string message)
        {
            if (!TryNormalizeExternalPath(requestedPath, out var fullPath, out message))
                return false;
            try
            {
                WriteState(world, fullPath);
                message = "已导出状态：" + Path.GetFileName(fullPath);
                return true;
            }
            catch (Exception exception)
            {
                message = "导出失败：" + exception.Message;
                return false;
            }
        }

        /// <summary>从用户明确指定的 .sadsave 或 JSON 路径读取，不限制为游戏自己的存档目录。</summary>
        public static bool LoadFromExternalPath(Core.SimulationWorld world, string requestedPath, out string message,
            Core.TerrainMapLibrary? terrainMapLibrary = null)
        {
            if (!TryNormalizeExternalPath(requestedPath, out var fullPath, out message))
                return false;
            return LoadFromPath(world, fullPath, out message, terrainMapLibrary);
        }

        /// <summary>生成可直接编辑的默认导出位置；实际写入仍必须由用户触发。</summary>
        public static string CreateSuggestedExternalPath()
        {
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrWhiteSpace(documents))
                documents = StorageRoot;
            return Path.Combine(documents, "战略防空沙盒-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".sadsave");
        }

        /// <summary>列出快速存档与命名存档；目录外的文件不会进入选择器。</summary>
        public static IReadOnlyList<SaveSlot> ListSlots(Core.SimulationContentCatalog? catalog = null)
        {
            catalog ??= Core.SimulationContentCatalog.BuiltIn;
            var slots = new List<SaveSlot>();
            AddSlotIfPresent(slots, DefaultPath, "快速存档", true, catalog);
            if (Directory.Exists(SaveDirectory))
            {
                foreach (var path in Directory.EnumerateFiles(SaveDirectory, "*.sadsave", SearchOption.TopDirectoryOnly))
                    AddSlotIfPresent(slots, path, Path.GetFileNameWithoutExtension(path), false, catalog);
            }
            return slots.OrderByDescending(slot => slot.UpdatedAtLocal).ToArray();
        }

        /// <summary>从选择器列出的某一状态加载。路径被限制在游戏自己的本地存档目录内。</summary>
        public static bool LoadSlot(Core.SimulationWorld world, string fullPath, out string message,
            Core.TerrainMapLibrary? terrainMapLibrary = null)
        {
            if (!IsGameSavePath(fullPath))
            {
                message = "加载失败：所选文件不在本地游戏存档目录中。";
                return false;
            }
            return LoadFromPath(world, fullPath, out message, terrainMapLibrary);
        }

        private static bool LoadFromPath(Core.SimulationWorld world, string fullPath, out string message,
            Core.TerrainMapLibrary? terrainMapLibrary)
        {
            try
            {
                if (!File.Exists(fullPath))
                {
                    message = "尚未找到本地存档。";
                    return false;
                }
                var state = JsonSerializer.Deserialize<Core.SavedGameState>(File.ReadAllText(fullPath), Options);
                if (state == null)
                {
                    message = "加载失败：存档为空。";
                    return false;
                }
                if (!world.ImportState(state, out var reason, terrainMapLibrary))
                {
                    message = "加载失败：" + reason;
                    return false;
                }
                message = "已加载本地状态：" + Path.GetFileName(fullPath);
                return true;
            }
            catch (Exception exception)
            {
                message = "加载失败：" + exception.Message;
                return false;
            }
        }

        private static void WriteState(Core.SimulationWorld world, string fullPath)
        {
            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            // 先在同一目录完整写出临时 JSON，再以文件系统替换提交；这样游戏/系统在
            // 保存中断时，已存在的存档仍保持完整，而不是留下半份 JSON。
            var temporaryPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporaryPath, JsonSerializer.Serialize(world.ExportState(), Options));
                if (File.Exists(fullPath))
                    File.Replace(temporaryPath, fullPath, null);
                else
                    File.Move(temporaryPath, fullPath);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }

        private static void AddSlotIfPresent(ICollection<SaveSlot> slots, string fullPath, string label, bool isQuickSave,
            Core.SimulationContentCatalog catalog)
        {
            if (!File.Exists(fullPath))
                return;
            var info = new FileInfo(fullPath);
            int? version = null;
            var modeLabel = "模式不可读";
            var compatibility = "存档内容尚未读取";
            try
            {
                var state = JsonSerializer.Deserialize<Core.SavedGameState>(File.ReadAllText(info.FullName), Options);
                if (state == null)
                {
                    compatibility = "损坏：内容为空";
                }
                else
                {
                    version = state.Version;
                    if (Enum.IsDefined(typeof(Core.GameMode), state.Mode))
                        modeLabel = state.Mode == Core.GameMode.Sandbox ? "沙盒" : "自由对抗";

                    var currentVersion = Core.SavedGameState.CurrentVersion;
                    if (state.Version < 1 || state.Version > currentVersion)
                        compatibility = $"不兼容：不支持版本 v{state.Version}（当前 v{currentVersion}）";
                    else if (state.Version >= 24 && !catalog.MatchesSavedContent(state.CatalogContentFingerprint, state.EnabledContentMods))
                        compatibility = "不兼容：资料目录或启用模组版本指纹不匹配";
                    else if (state.Version < 24 && catalog.EnabledMods.Count > 0)
                        compatibility = "不兼容：旧存档没有模组内容指纹";
                    else
                        compatibility = $"版本 v{state.Version} 可读；加载时校验实体、目录与引用";
                }
            }
            catch (Exception exception)
            {
                compatibility = "损坏或无法读取：" + exception.Message;
            }
            slots.Add(new SaveSlot(info.FullName, label, info.LastWriteTime, info.Length, isQuickSave,
                version, modeLabel, compatibility));
        }

        private static string SanitizeSlotName(string requestedName)
        {
            if (string.IsNullOrWhiteSpace(requestedName))
                return string.Empty;
            var invalid = Path.GetInvalidFileNameChars();
            var cleaned = new string(requestedName.Trim().Select(character => invalid.Contains(character) ? '_' : character).ToArray());
            cleaned = cleaned.Trim(' ', '.');
            return cleaned.Length <= 48 ? cleaned : cleaned.Substring(0, 48);
        }

        private static bool IsGameSavePath(string requestedPath)
        {
            if (string.IsNullOrWhiteSpace(requestedPath))
                return false;
            var fullPath = Path.GetFullPath(requestedPath);
            if (string.Equals(fullPath, Path.GetFullPath(DefaultPath), StringComparison.OrdinalIgnoreCase))
                return true;
            var root = Path.GetFullPath(SaveDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                       + Path.DirectorySeparatorChar;
            return fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase)
                   && string.Equals(Path.GetExtension(fullPath), ".sadsave", StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryNormalizeExternalPath(string requestedPath, out string fullPath, out string reason)
        {
            fullPath = string.Empty;
            if (string.IsNullOrWhiteSpace(requestedPath))
            {
                reason = "请先输入 .sadsave 或 .json 文件路径。";
                return false;
            }
            try
            {
                fullPath = Path.GetFullPath(requestedPath.Trim());
                var extension = Path.GetExtension(fullPath);
                if (!string.Equals(extension, ".sadsave", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(extension, ".json", StringComparison.OrdinalIgnoreCase))
                {
                    reason = "文件扩展名必须是 .sadsave 或 .json。";
                    return false;
                }
                if (Directory.Exists(fullPath))
                {
                    reason = "请输入文件路径，而不是文件夹。";
                    return false;
                }
                reason = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                reason = "路径无效：" + exception.Message;
                return false;
            }
        }

        /// <summary>用于自动回归：在内存中完成一次 JSON 存档往返，不触碰用户的正式存档。</summary>
        public static bool VerifyRoundTrip(Core.SimulationWorld source, out string message,
            Core.TerrainMapLibrary? terrainMapLibrary = null)
        {
            try
            {
                var json = JsonSerializer.Serialize(source.ExportState(), Options);
                var state = JsonSerializer.Deserialize<Core.SavedGameState>(json, Options);
                if (state == null)
                {
                    message = "往返测试得到空状态。";
                    return false;
                }
                var restored = new Core.SimulationWorld(7919, source.Catalog);
                if (!restored.ImportState(state, out var reason, terrainMapLibrary))
                {
                    message = "往返测试导入失败：" + reason;
                    return false;
                }
                if (restored.Units.Count != source.Units.Count || restored.Projectiles.Count != source.Projectiles.Count)
                {
                    message = "往返测试单位或导弹数量不一致。";
                    return false;
                }
                message = "核心存档往返通过。";
                return true;
            }
            catch (Exception exception)
            {
                message = "往返测试异常：" + exception.Message;
                return false;
            }
        }

        /// <summary>验证命名槽位的写入、枚举、读取与清理；仅供命令行回归测试使用。</summary>
        public static bool VerifyNamedSlotRoundTrip(Core.SimulationWorld source, out string message)
        {
            var testPath = string.Empty;
            var incompatiblePath = string.Empty;
            var corruptedPath = string.Empty;
            try
            {
                if (!SaveNamed(source, "__selftest-" + Guid.NewGuid().ToString("N"), out testPath, out var saveMessage))
                {
                    message = saveMessage;
                    return false;
                }
                SaveSlot selectedSlot = null;
                var expectedFileName = Path.GetFileName(testPath);
                foreach (var slot in ListSlots())
                {
                    if (!slot.IsQuickSave && string.Equals(Path.GetFileName(slot.FullPath), expectedFileName, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedSlot = slot;
                        break;
                    }
                }
                if (selectedSlot == null)
                {
                    message = "命名存档没有出现在可选列表中。";
                    return false;
                }
                var expectedState = source.ExportState();
                var expectedMode = expectedState.Mode == Core.GameMode.Sandbox ? "沙盒" : "自由对抗";
                if (selectedSlot.Version != expectedState.Version || selectedSlot.ModeLabel != expectedMode
                    || !selectedSlot.Compatibility.Contains("加载时校验实体、目录与引用", StringComparison.Ordinal))
                {
                    message = $"命名存档元数据不符：期望版本 v{expectedState.Version}、模式 {expectedMode}、兼容性摘要包含“加载时校验实体、目录与引用”；实际版本 v{selectedSlot.Version?.ToString() ?? "?"}、模式 {selectedSlot.ModeLabel}、兼容性摘要“{selectedSlot.Compatibility}”。";
                    return false;
                }

                Directory.CreateDirectory(SaveDirectory);
                var testStem = "__selftest-metadata-" + Guid.NewGuid().ToString("N");
                incompatiblePath = Path.Combine(SaveDirectory, testStem + "-future.sadsave");
                corruptedPath = Path.Combine(SaveDirectory, testStem + "-corrupt.sadsave");
                var futureState = new Core.SavedGameState { Version = expectedState.Version + 1 };
                File.WriteAllText(incompatiblePath, JsonSerializer.Serialize(futureState, Options));
                File.WriteAllText(corruptedPath, "{");
                var incompatibleFileName = Path.GetFileName(incompatiblePath);
                var corruptedFileName = Path.GetFileName(corruptedPath);
                var futureSlot = ListSlots().FirstOrDefault(slot => string.Equals(Path.GetFileName(slot.FullPath), incompatibleFileName, StringComparison.OrdinalIgnoreCase));
                var corruptedSlot = ListSlots().FirstOrDefault(slot => string.Equals(Path.GetFileName(slot.FullPath), corruptedFileName, StringComparison.OrdinalIgnoreCase));
                if (futureSlot == null || futureSlot.Version != futureState.Version || !futureSlot.Compatibility.StartsWith("不兼容：", StringComparison.Ordinal)
                    || corruptedSlot == null || !corruptedSlot.Compatibility.StartsWith("损坏或无法读取：", StringComparison.Ordinal))
                {
                    var enumeratedTestFiles = Directory.Exists(SaveDirectory)
                        ? string.Join(",", Directory.EnumerateFiles(SaveDirectory, "*selftest-metadata*", SearchOption.TopDirectoryOnly).Select(Path.GetFileName))
                        : "save-directory-missing";
                    message = $"存档选择器元数据不符：目录文件={enumeratedTestFiles}；未来文件存在={File.Exists(incompatiblePath)} v{futureState.Version} 实际={futureSlot?.Version?.ToString() ?? "missing"}/{futureSlot?.Compatibility ?? "missing"}；损坏文件存在={File.Exists(corruptedPath)} 实际={corruptedSlot?.Compatibility ?? "missing"}。";
                    return false;
                }

                var restored = new Core.SimulationWorld(7919);
                if (!LoadSlot(restored, selectedSlot.FullPath, out var loadMessage))
                {
                    message = loadMessage;
                    return false;
                }
                if (restored.Units.Count != source.Units.Count || restored.QueuedBallisticLaunches.Count != source.QueuedBallisticLaunches.Count)
                {
                    message = "命名存档读取后的单位或预置弹道导弹数量不一致。";
                    return false;
                }
                message = "命名存档创建、选择与读取通过；列表显示模式、版本兼容性，并区分未来版本与损坏 JSON。";
                return true;
            }
            catch (Exception exception)
            {
                message = "命名存档往返异常：" + exception.Message;
                return false;
            }
            finally
            {
                if (!string.IsNullOrEmpty(testPath) && IsGameSavePath(testPath) && File.Exists(testPath))
                    File.Delete(testPath);
                if (!string.IsNullOrEmpty(incompatiblePath) && IsGameSavePath(incompatiblePath) && File.Exists(incompatiblePath))
                    File.Delete(incompatiblePath);
                if (!string.IsNullOrEmpty(corruptedPath) && IsGameSavePath(corruptedPath) && File.Exists(corruptedPath))
                    File.Delete(corruptedPath);
            }
        }

        /// <summary>验证原版兼容的外部 .sadsave/JSON 导出与导入；只使用系统临时目录。</summary>
        public static bool VerifyExternalPathRoundTrip(Core.SimulationWorld source, out string message)
        {
            var stem = Path.Combine(Path.GetTempPath(), "strategic-air-defense-" + Guid.NewGuid().ToString("N"));
            var testPaths = new[] { stem + ".sadsave", stem + ".json" };
            try
            {
                foreach (var testPath in testPaths)
                {
                    if (!SaveToExternalPath(source, testPath, out var saveMessage))
                    {
                        message = saveMessage;
                        return false;
                    }
                    if (!SaveToExternalPath(source, testPath, out var overwriteMessage))
                    {
                        message = "覆盖已有外部存档失败：" + overwriteMessage;
                        return false;
                    }
                    var restored = new Core.SimulationWorld(7919);
                    if (!LoadFromExternalPath(restored, testPath, out var loadMessage))
                    {
                        message = loadMessage;
                        return false;
                    }
                    if (restored.Units.Count != source.Units.Count || restored.Projectiles.Count != source.Projectiles.Count
                        || restored.QueuedBallisticLaunches.Count != source.QueuedBallisticLaunches.Count)
                    {
                        message = "外部存档读取后的战场状态不一致。";
                        return false;
                    }
                }
                if (SaveToExternalPath(source, stem + ".txt", out _))
                {
                    message = "外部存档错误接受了不支持的扩展名。";
                    return false;
                }
                message = "外部 .sadsave 导出与导入通过。";
                return true;
            }
            catch (Exception exception)
            {
                message = "外部存档往返异常：" + exception.Message;
                return false;
            }
            finally
            {
                foreach (var testPath in testPaths)
                {
                    if (File.Exists(testPath))
                        File.Delete(testPath);
                }
            }
        }
    }
}
