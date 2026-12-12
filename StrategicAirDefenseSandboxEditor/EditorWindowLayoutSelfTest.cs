using System.Text;

namespace StrategicAirDefenseSandboxEditor;

internal static class EditorWindowLayoutSelfTest
{
	public static int Run()
	{
		string root = Path.Combine(Path.GetTempPath(), "SADWindowLayoutTest_" + Guid.NewGuid().ToString("N"));
		string path = Path.Combine(root, "main.json");
		try
		{
			var store = new EditorWindowLayoutStore(path);
			var expected = new EditorWindowLayoutState(EditorWindowLayoutState.CurrentSchemaVersion,
				-1200, 80, 1420, 940, true, 550);
			Assert(store.TrySave(expected, out string reason), "布局文件保存失败：" + reason);
			Assert(store.TryLoad(out EditorWindowLayoutState? restored, out reason)
				&& restored == expected, "布局文件往返必须保留窗口和分栏状态：" + reason);

			Rectangle workArea = new(-1920, 0, 1920, 1080);
			Rectangle clamped = EditorWindowLayoutStore.ClampToWorkingArea(
				new Rectangle(6000, -900, 4000, 3000), workArea, new Size(1120, 760));
			Assert(clamped.Width == 1920 && clamped.Height == 1080
				&& clamped.Right <= workArea.Right && clamped.Bottom <= workArea.Bottom
				&& clamped.Left >= workArea.Left,
				"离屏或过大的保存布局必须收敛到可用工作区。");

			byte[] invalidDocument = Encoding.UTF8.GetBytes("{\"SchemaVersion\":99}");
			File.WriteAllBytes(path, invalidDocument);
			Assert(!store.TryLoad(out _, out reason) && !string.IsNullOrWhiteSpace(reason),
				"未知布局版本必须退回默认布局并给出诊断。");
			Assert(!store.TrySave(expected with { Width = 50_000 }, out reason)
				&& File.ReadAllBytes(path).SequenceEqual(invalidDocument),
				"无效布局不能覆盖原有文件。");

			Console.WriteLine("EDITOR-WINDOW-LAYOUT-SELF-TEST: roundtrip=true; offscreenBoundsClamped=true; invalidDataPreserved=true; PASS");
			return 0;
		}
		catch (Exception exception)
		{
			Console.Error.WriteLine("EDITOR-WINDOW-LAYOUT-SELF-TEST FAILED: " + exception);
			return 1;
		}
		finally
		{
			if (Directory.Exists(root))
				Directory.Delete(root, recursive: true);
		}
	}

	private static void Assert(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
