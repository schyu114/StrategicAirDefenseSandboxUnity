using System.Text.Json;

namespace StrategicAirDefenseSandbox;

public static class AircraftLoadoutPresetSelfTest
{
    public static int Run()
    {
        string directory = Path.Combine(Path.GetTempPath(), "sas-aircraft-loadouts-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (int count in new[] { 100, 150 })
            {
                SimulationWorld world = EngineSelfTest.CreateMultiAssociationTestEnvironment(count, dense: true);
                UnitDefinition aircraft = world.Catalog.GetUnit("f15ex");
                string path = Path.Combine(directory, "recipes-" + count + ".json");
                var library = new AircraftLoadoutPresetLibrary(path);
                int unitsBefore = world.Units.Count;
                string associationsBefore = string.Join(";", world.Units.Select(unit => $"{unit.Id}:{unit.CommandRootUnitId}"));
                var entries = new[] { new LoadoutEntry("aim120d", 4), new LoadoutEntry("aim9x", 2), new LoadoutEntry("m61a1", 200) };
                Require(library.TrySave(world, aircraft.Id, "护航", entries, false, out string id, out string reason), reason);
                Require(world.Units.Count == unitsBefore && string.Join(";", world.Units.Select(unit => $"{unit.Id}:{unit.CommandRootUnitId}")) == associationsBefore,
                    "保存方案不得改变生产单位或多根关联。");
                var restored = new AircraftLoadoutPresetLibrary(path);
                LoadoutPreset saved = restored.GetPresets(world, aircraft).Single(preset => preset.Id == id);
                Require(saved.Name == "护航" && saved.Entries.Single(entry => entry.WeaponId == "aim120d").Count == 4,
                    "重载方案的型号、名称或挂载不一致。");
                Require(!restored.GetPresets(world, world.Catalog.GetUnit("f16c")).Any(preset => preset.Id == id),
                    "方案不得泄漏到其他机型。");
                Require(world.Catalog.UnitCosts.TryBuildUnitLines(aircraft, saved.Entries, out _, out long savedPrice, out reason)
                    && world.Catalog.UnitCosts.TryBuildUnitLines(aircraft, entries, out _, out long directPrice, out reason)
                    && directPrice == savedPrice, "方案与直接挂载的生产报价必须一致：" + reason);
                Require(restored.TrySave(world, aircraft.Id, "护航", new[] { new LoadoutEntry("aim120d", 2) }, false,
                    out string updatedId, out reason) && updatedId == id
                    && restored.GetPresets(world, aircraft).Count(preset => preset.Id == id) == 1,
                    "同机型同名方案须原位更新且保持身份：" + reason);
                byte[] beforeInvalidSave = File.ReadAllBytes(path);
                Require(!restored.TrySave(world, aircraft.Id, "无效", new[] { new LoadoutEntry("missing-weapon", 1) }, false, out _, out _)
                    && beforeInvalidSave.SequenceEqual(File.ReadAllBytes(path)), "无效挂载不得写入方案库。");
                Require(!world.TryValidateAircraftLoadout(aircraft.Id, new[] { new LoadoutEntry("aim120d", 13) }, false, out _, out _)
                    && !world.TryValidateAircraftLoadout(aircraft.Id, new[] { new LoadoutEntry("aim120d", int.MaxValue) }, true, out _, out _),
                    "真实挂点及数量边界必须由Core拒绝。");

                var pod = new[] { new LoadoutEntry("alq131v", 1), new LoadoutEntry("aim120d", 2) };
                Require(aircraft.HasEcm && !aircraft.CompatibleWeaponIds.Contains("alq131v")
                    && world.Catalog.GetLoadoutPresets(aircraft).Any(preset => preset.Id == "electronic_warfare"),
                    "F-15EX内置电子自卫不能冒充外置吊舱兼容。");
                Require(!world.TryValidateAircraftLoadout(aircraft.Id, pod, false, out _, out _), "正常模式不得虚构吊舱兼容。");
                Require(restored.TrySave(world, aircraft.Id, "吊舱实验", pod, true, out string experimentalId, out reason), reason);
                Require(restored.GetPresets(world, aircraft).Any(preset => preset.Id == experimentalId)
                    && restored.IsExperimental(experimentalId), "沙盒应列出已保存实验方案。");
                Unit? deployed = world.Deploy(aircraft, Faction.Defender, world.MapWidthKm * .5, world.MapHeightKm * .5,
                    pod, out reason, allowSandboxExperimentalLoadout: true);
                Require(deployed != null && deployed.Loadout.Any(mounted => mounted.Definition.Id == "alq131v" && mounted.InitialCount == 1),
                    "实验方案须通过生产部署路径带入真实吊舱：" + reason);
                world.Mode = GameMode.FreeBattle;
                Require(!restored.GetPresets(world, aircraft).Any(preset => preset.Id == experimentalId)
                    && !world.TryValidateAircraftLoadout(aircraft.Id, pod, true, out _, out _), "自由对抗必须隔离实验方案。");
                int beforeRejected = world.Units.Count;
                Require(world.Deploy(aircraft, Faction.Defender, 200, 200, pod, out _, allowSandboxExperimentalLoadout: true) == null
                    && world.Units.Count == beforeRejected, "实验部署不能绕过模式权限。");
                world.Mode = GameMode.Sandbox;
                Require(restored.GetPresets(world, aircraft).Any(preset => preset.Id == experimentalId), "模式切回沙盒后方案应恢复。");
                Require(restored.TryDelete(aircraft.Id, id, out reason)
                    && !new AircraftLoadoutPresetLibrary(path).GetPresets(world, aircraft).Any(preset => preset.Id == id),
                    "删除方案须持久化：" + reason);
                Console.WriteLine($"CUSTOM-AIRCRAFT-LOADOUT large multi-association {count}: save/reload/update/type-isolation/production-quote/sandbox-pod/mode-gate/delete=PASS");
            }

            var smallWorld = new SimulationWorld();
            string conflicts = Path.Combine(directory, "conflicts.json");
            var first = new AircraftLoadoutPresetLibrary(conflicts);
            var second = new AircraftLoadoutPresetLibrary(conflicts);
            var oneMissile = new[] { new LoadoutEntry("aim120d", 1) };
            Require(first.TrySave(smallWorld, "f15ex", "一", oneMissile, false, out _, out string why), why);
            byte[] prior = File.ReadAllBytes(conflicts);
            Require(!second.TrySave(smallWorld, "f15ex", "二", oneMissile, false, out _, out _)
                && prior.SequenceEqual(File.ReadAllBytes(conflicts)), "过期库不能覆盖另一实例已保存的方案。");
            Require(second.TryReload(out why) && second.TrySave(smallWorld, "f15ex", "二", oneMissile, false, out _, out why), why);
            string corrupt = Path.Combine(directory, "corrupt.json");
            File.WriteAllText(corrupt, "{");
            var broken = new AircraftLoadoutPresetLibrary(corrupt);
            Require(!broken.TrySave(smallWorld, "f15ex", "覆盖", oneMissile, false, out _, out _)
                && File.ReadAllText(corrupt) == "{", "损坏库不得被空库静默覆盖。");
            File.WriteAllText(corrupt, "{\"version\":2,\"presets\":[]}");
            Require(!broken.TryReload(out _)
                && !broken.TrySave(smallWorld, "f15ex", "覆盖", oneMissile, false, out _, out _), "未来版本必须保留且拒绝覆盖。");
            var detached = new AircraftLoadoutPresetLibrary.LibraryDocument();
            detached.Presets.Add(new AircraftLoadoutPresetLibrary.PresetDocument
            {
                Id = "user-disabled-package", UnitDefinitionId = "disabled-package:aircraft", Name = "保留方案",
                Entries = new List<LoadoutEntry> { new("disabled-package:weapon", 1) }
            });
            string disabled = Path.Combine(directory, "disabled.json");
            File.WriteAllText(disabled, JsonSerializer.Serialize(detached, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            var disabledLibrary = new AircraftLoadoutPresetLibrary(disabled);
            Require(disabledLibrary.TrySave(smallWorld, "f15ex", "新增", oneMissile, false, out _, out why)
                && File.ReadAllText(disabled).Contains("disabled-package:weapon"), "禁用内容包的方案必须保留：" + why);
            Console.WriteLine("CUSTOM-AIRCRAFT-LOADOUT SELF-TEST PASSED");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("CUSTOM-AIRCRAFT-LOADOUT SELF-TEST FAILED: " + exception);
            return 1;
        }
        finally
        {
            string full = Path.GetFullPath(directory);
            string temporaryRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (full.StartsWith(temporaryRoot, StringComparison.OrdinalIgnoreCase) && Directory.Exists(full))
                Directory.Delete(full, recursive: true);
        }
    }

    private static void Require(bool value, string reason)
    {
        if (!value) throw new InvalidOperationException(reason);
    }
}
