using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace StrategicAirDefenseSandbox;

/// <summary>User-owned recipes. They do not modify catalog definitions, battle state or purchase authority.</summary>
public sealed class AircraftLoadoutPresetLibrary
{
    private const int MaximumPresets = 512;
    private const int MaximumFileBytes = 2 * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true, MaxDepth = 12
    };
    private readonly string _path;
    private readonly string _writeMutexName;
    private List<PresetDocument> _presets = new();
    private readonly Dictionary<string, IReadOnlyList<LoadoutPreset>> _cache = new(StringComparer.OrdinalIgnoreCase);
    private SimulationContentCatalog? _cachedCatalog;
    private bool _cachedExperimental;
    private string? _fileFingerprint;
    private bool _writable;

    public static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "StrategicAirDefenseSandbox", "aircraft-loadouts.json");
    public string LastError { get; private set; } = string.Empty;

    public AircraftLoadoutPresetLibrary(string path)
    {
        _path = Path.GetFullPath(path);
        _writeMutexName = "Local\\SAS-AircraftLoadouts-" + Fingerprint(Encoding.UTF8.GetBytes(_path.ToUpperInvariant()))!.Replace("-", string.Empty);
        TryReload(out _);
    }

    public bool TryReload(out string reason)
    {
        try
        {
            byte[]? bytes = ReadFile();
            LibraryDocument document = bytes is null ? new LibraryDocument()
                : JsonSerializer.Deserialize<LibraryDocument>(Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'), JsonOptions)
                    ?? throw new JsonException("方案库为空。");
            if (document.Version != 1 || document.Presets is null || document.Presets.Count > MaximumPresets)
                throw new JsonException("方案库版本或数量无效。");
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (PresetDocument preset in document.Presets)
            {
                if (preset is null || string.IsNullOrWhiteSpace(preset.Id) || !preset.Id.StartsWith("user-", StringComparison.Ordinal)
                    || preset.Id.Length > 48 || !ids.Add(preset.Id) || string.IsNullOrWhiteSpace(preset.UnitDefinitionId)
                    || !ValidName(preset.Name) || preset.Entries is null || preset.Entries.Count > 128
                    || preset.Entries.Any(entry => entry is null || string.IsNullOrWhiteSpace(entry.WeaponId)
                        || entry.Count < 1 || entry.Count > 10000))
                    throw new JsonException("方案库包含无效记录。");
            }
            _presets = document.Presets;
            _fileFingerprint = Fingerprint(bytes);
            _cache.Clear();
            _writable = true;
            LastError = reason = string.Empty;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            _writable = false;
            LastError = reason = "无法读取挂载方案：" + exception.Message;
            return false;
        }
    }

    public IReadOnlyList<LoadoutPreset> GetPresets(SimulationWorld world, UnitDefinition definition)
    {
        bool allowExperimental = world.Mode == GameMode.Sandbox && !world.HasBudgetMatch;
        if (!ReferenceEquals(_cachedCatalog, world.Catalog) || _cachedExperimental != allowExperimental)
        {
            _cachedCatalog = world.Catalog;
            _cachedExperimental = allowExperimental;
            _cache.Clear();
        }
        if (_cache.TryGetValue(definition.Id, out IReadOnlyList<LoadoutPreset>? cached))
            return cached;
        var result = world.Catalog.GetLoadoutPresets(definition).ToList();
        foreach (PresetDocument saved in _presets)
        {
            if (!string.Equals(saved.UnitDefinitionId, definition.Id, StringComparison.OrdinalIgnoreCase)
                || (saved.Experimental && !allowExperimental))
                continue;
            if (world.TryValidateAircraftLoadout(definition.Id, saved.Entries, saved.Experimental,
                out IReadOnlyList<LoadoutEntry> normalized, out _))
                result.Add(new LoadoutPreset(saved.Id, saved.Name + (saved.Experimental ? " [实验]" : string.Empty),
                    saved.Experimental ? "沙盒实验方案" : "自定义方案", normalized));
        }
        return _cache[definition.Id] = result.AsReadOnly();
    }

    public bool IsExperimental(string presetId) => _presets.Any(preset => preset.Experimental
        && string.Equals(preset.Id, presetId, StringComparison.OrdinalIgnoreCase));

    public bool IsUserPreset(string presetId) => _presets.Any(preset =>
        string.Equals(preset.Id, presetId, StringComparison.OrdinalIgnoreCase));

    public string GetUserPresetName(string presetId) => _presets.FirstOrDefault(preset =>
        string.Equals(preset.Id, presetId, StringComparison.OrdinalIgnoreCase))?.Name ?? string.Empty;

    public bool TrySave(SimulationWorld world, string definitionId, string name,
        IEnumerable<LoadoutEntry> entries, bool experimental, out string presetId, out string reason)
    {
        presetId = string.Empty;
        name = name?.Trim() ?? string.Empty;
        if (!ValidName(name))
        {
            reason = "方案名称须为1–32字。";
            return false;
        }
        if (!world.TryValidateAircraftLoadout(definitionId, entries, experimental,
            out IReadOnlyList<LoadoutEntry> normalized, out reason))
            return false;
        if (world.Catalog.GetLoadoutPresets(world.Catalog.GetUnit(definitionId))
            .Any(preset => string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            reason = "名称与默认方案重复。";
            return false;
        }
        PresetDocument? existing = _presets.FirstOrDefault(preset =>
            string.Equals(preset.UnitDefinitionId, definitionId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing is null && _presets.Count >= MaximumPresets)
        {
            reason = "挂载方案已满。";
            return false;
        }
        string id = existing?.Id ?? "user-" + Guid.NewGuid().ToString("N");
        var candidate = new PresetDocument
        {
            Id = id, UnitDefinitionId = world.Catalog.GetUnit(definitionId).Id, Name = name,
            Experimental = experimental, Entries = normalized.Select(entry => new LoadoutEntry(entry.WeaponId, entry.Count)).ToList()
        };
        var next = _presets.Where(preset => !string.Equals(preset.Id, id, StringComparison.OrdinalIgnoreCase)).ToList();
        next.Add(candidate);
        if (!TryCommit(next, out reason)) return false;
        presetId = id;
        return true;
    }

    public bool TryDelete(string definitionId, string presetId, out string reason)
    {
        var next = _presets.Where(preset => !(string.Equals(preset.UnitDefinitionId, definitionId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(preset.Id, presetId, StringComparison.OrdinalIgnoreCase))).ToList();
        if (next.Count == _presets.Count)
        {
            reason = "只能删除自定义方案。";
            return false;
        }
        return TryCommit(next, out reason);
    }

    private bool TryCommit(List<PresetDocument> next, out string reason)
    {
        if (!_writable)
        {
            reason = LastError;
            return false;
        }
        string temporaryPath = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using var writeMutex = new Mutex(false, _writeMutexName);
        bool ownsMutex = false;
        try
        {
            try { ownsMutex = writeMutex.WaitOne(0); }
            catch (AbandonedMutexException) { ownsMutex = true; }
            if (!ownsMutex)
            {
                reason = "方案库正在更新，请重试。";
                return false;
            }
            if (Fingerprint(ReadFile()) != _fileFingerprint)
            {
                reason = "方案库已变化，请重新载入。";
                return false;
            }
            byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new LibraryDocument { Presets = next }, JsonOptions));
            if (bytes.Length > MaximumFileBytes)
            {
                reason = "挂载方案文件过大。";
                return false;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            using (var file = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes, 0, bytes.Length);
                file.Flush();
            }
            if (File.Exists(_path)) File.Replace(temporaryPath, _path, null);
            else File.Move(temporaryPath, _path);
            _presets = next;
            _fileFingerprint = Fingerprint(bytes);
            _cache.Clear();
            LastError = reason = string.Empty;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            LastError = reason = "保存挂载方案失败：" + exception.Message;
            try { if (File.Exists(temporaryPath)) File.Delete(temporaryPath); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            { reason += "；临时文件清理失败：" + cleanup.Message; }
            return false;
        }
        finally
        {
            if (ownsMutex) writeMutex.ReleaseMutex();
        }
    }

    private byte[]? ReadFile()
    {
        if (!File.Exists(_path)) return null;
        using var file = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length > MaximumFileBytes) throw new IOException("方案库超过大小上限。");
        using var buffer = new MemoryStream();
        file.CopyTo(buffer);
        if (buffer.Length > MaximumFileBytes) throw new IOException("方案库超过大小上限。");
        return buffer.ToArray();
    }

    private static bool ValidName(string name) => !string.IsNullOrWhiteSpace(name) && name.Length <= 32 && !name.Any(char.IsControl);
    private static string? Fingerprint(byte[]? bytes)
    {
        if (bytes is null) return null;
        using var sha = SHA256.Create();
        return BitConverter.ToString(sha.ComputeHash(bytes));
    }
    public sealed class LibraryDocument
    {
        public int Version { get; set; } = 1;
        public List<PresetDocument> Presets { get; set; } = new();
    }
    public sealed class PresetDocument
    {
        public string Id { get; set; } = string.Empty;
        public string UnitDefinitionId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool Experimental { get; set; }
        public List<LoadoutEntry> Entries { get; set; } = new();
    }
}
