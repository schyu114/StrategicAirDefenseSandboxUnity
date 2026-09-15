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
            public SaveSlot(string fullPath, string label, DateTime updatedAtLocal, long sizeBytes, bool isQuickSave)
            {
                FullPath = fullPath;
                Label = label;
                UpdatedAtLocal = updatedAtLocal;
                SizeBytes = sizeBytes;
                IsQuickSave = isQuickSave;
            }

            /// <summary>仅供本地存档选择器回传；不会上传或发送到网络。</summary>
            public string FullPath { get; }
            public string Label { get; }
            public DateTime UpdatedAtLocal { get; }
            public long SizeBytes { get; }
            public bool IsQuickSave { get; }
        }

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { WriteIndented = true };

        public static string DefaultPath
        {
            get { return Path.Combine(Application.persistentDataPath, "last-battle.sadsave"); }
        }

        public static string SaveDirectory
        {
            get { return Path.Combine(Application.persistentDataPath, "saves"); }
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

        public static bool Load(Core.SimulationWorld world, out string message)
        {
            return LoadFromPath(world, DefaultPath, out message);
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
        public static bool LoadFromExternalPath(Core.SimulationWorld world, string requestedPath, out string message)
        {
            if (!TryNormalizeExternalPath(requestedPath, out var fullPath, out message))
                return false;
            return LoadFromPath(world, fullPath, out message);
        }

        /// <summary>生成可直接编辑的默认导出位置；实际写入仍必须由用户触发。</summary>
        public static string CreateSuggestedExternalPath()
        {
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrWhiteSpace(documents))
                documents = Application.persistentDataPath;
            return Path.Combine(documents, "战略防空沙盒-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".sadsave");
        }

        /// <summary>列出快速存档与命名存档；目录外的文件不会进入选择器。</summary>
        public static IReadOnlyList<SaveSlot> ListSlots()
        {
            var slots = new List<SaveSlot>();
            AddSlotIfPresent(slots, DefaultPath, "快速存档", true);
            if (Directory.Exists(SaveDirectory))
            {
                foreach (var path in Directory.EnumerateFiles(SaveDirectory, "*.sadsave", SearchOption.TopDirectoryOnly))
                    AddSlotIfPresent(slots, path, Path.GetFileNameWithoutExtension(path), false);
            }
            return slots.OrderByDescending(slot => slot.UpdatedAtLocal).ToArray();
        }

        /// <summary>从选择器列出的某一状态加载。路径被限制在游戏自己的本地存档目录内。</summary>
        public static bool LoadSlot(Core.SimulationWorld world, string fullPath, out string message)
        {
            if (!IsGameSavePath(fullPath))
            {
                message = "加载失败：所选文件不在本地游戏存档目录中。";
                return false;
            }
            return LoadFromPath(world, fullPath, out message);
        }

        private static bool LoadFromPath(Core.SimulationWorld world, string fullPath, out string message)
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
                if (!world.ImportState(state, out var reason))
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

        private static void AddSlotIfPresent(ICollection<SaveSlot> slots, string fullPath, string label, bool isQuickSave)
        {
            if (!File.Exists(fullPath))
                return;
            var info = new FileInfo(fullPath);
            slots.Add(new SaveSlot(info.FullName, label, info.LastWriteTime, info.Length, isQuickSave));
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
        public static bool VerifyRoundTrip(Core.SimulationWorld source, out string message)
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
                var restored = new Core.SimulationWorld(7919);
                if (!restored.ImportState(state, out var reason))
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
                message = "命名存档创建、选择与读取通过。";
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
