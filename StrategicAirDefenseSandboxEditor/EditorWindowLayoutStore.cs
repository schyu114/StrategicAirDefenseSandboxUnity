using System.Drawing;
using System.Text.Json;

namespace StrategicAirDefenseSandboxEditor;

internal sealed record EditorWindowLayoutState(
	int SchemaVersion,
	int Left,
	int Top,
	int Width,
	int Height,
	bool Maximized,
	int SplitterDistance)
{
	public const int CurrentSchemaVersion = 1;

	public bool HasValidShape => SchemaVersion == CurrentSchemaVersion
		&& Left is >= -100_000 and <= 100_000
		&& Top is >= -100_000 and <= 100_000
		&& Width is >= 320 and <= 10_000
		&& Height is >= 240 and <= 10_000
		&& SplitterDistance is >= 0 and <= 10_000;
}

/// <summary>Stores only UI geometry; simulation, scenario, and package state remain Core-owned.</summary>
internal sealed class EditorWindowLayoutStore
{
	private const int MaximumFileBytes = 4096;
	private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
	private readonly string _path;

	public EditorWindowLayoutStore(string path)
	{
		if (string.IsNullOrWhiteSpace(path))
			throw new ArgumentException("布局文件路径不能为空。", nameof(path));
		_path = Path.GetFullPath(path);
	}

	public static EditorWindowLayoutStore ForCurrentUser(string windowId)
	{
		if (string.IsNullOrWhiteSpace(windowId)
			|| windowId.Length > 48
			|| windowId.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('-' or '_')))
			throw new ArgumentException("窗口布局 ID 只能包含 ASCII 字母、数字、短横线或下划线。", nameof(windowId));

		string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"StrategicAirDefenseSandbox", "EditorLayout");
		return new EditorWindowLayoutStore(Path.Combine(root, windowId + ".json"));
	}

	public bool TryLoad(out EditorWindowLayoutState? state, out string reason)
	{
		state = null;
		reason = string.Empty;
		if (!File.Exists(_path))
			return false;

		try
		{
			var file = new FileInfo(_path);
			if (file.Length is <= 0 or > MaximumFileBytes)
			{
				reason = "布局文件大小无效；保留文件并使用默认布局。";
				return false;
			}

			using FileStream stream = File.OpenRead(_path);
			EditorWindowLayoutState? loaded = JsonSerializer.Deserialize<EditorWindowLayoutState>(stream, JsonOptions);
			if (loaded is null || !loaded.HasValidShape)
			{
				reason = "布局文件版本或尺寸无效；保留文件并使用默认布局。";
				return false;
			}

			state = loaded;
			return true;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
			or JsonException or ArgumentException)
		{
			reason = "布局读取失败；保留文件并使用默认布局：" + exception.Message;
			return false;
		}
	}

	public bool TrySave(EditorWindowLayoutState state, out string reason)
	{
		reason = string.Empty;
		if (state is null || !state.HasValidShape)
		{
			reason = "布局数据无效，未保存。";
			return false;
		}

		string? temporaryPath = null;
		try
		{
			string? directory = Path.GetDirectoryName(_path);
			if (string.IsNullOrEmpty(directory))
				throw new IOException("无法解析布局目录。");
			Directory.CreateDirectory(directory);
			temporaryPath = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
			using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
				4096, FileOptions.WriteThrough))
			{
				JsonSerializer.Serialize(stream, state, JsonOptions);
				stream.Flush(flushToDisk: true);
			}
			File.Move(temporaryPath, _path, overwrite: true);
			temporaryPath = null;
			return true;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
			or JsonException or ArgumentException or NotSupportedException)
		{
			reason = "布局保存失败：" + exception.Message;
			return false;
		}
		finally
		{
			if (temporaryPath is not null && File.Exists(temporaryPath))
			{
				try
				{
					File.Delete(temporaryPath);
				}
				catch (IOException exception)
				{
					System.Diagnostics.Trace.TraceWarning("无法移除临时布局文件 {0}: {1}", temporaryPath, exception.Message);
				}
			}
		}
	}

	internal static Rectangle ClampToWorkingArea(Rectangle savedBounds, Rectangle workingArea, Size minimumSize)
	{
		if (workingArea.Width <= 0 || workingArea.Height <= 0)
			throw new ArgumentOutOfRangeException(nameof(workingArea));

		int width = Math.Max(minimumSize.Width, Math.Min(savedBounds.Width, workingArea.Width));
		int height = Math.Max(minimumSize.Height, Math.Min(savedBounds.Height, workingArea.Height));
		int maximumLeft = Math.Max(workingArea.Left, workingArea.Right - width);
		int maximumTop = Math.Max(workingArea.Top, workingArea.Bottom - height);
		int left = Math.Clamp(savedBounds.Left, workingArea.Left, maximumLeft);
		int top = Math.Clamp(savedBounds.Top, workingArea.Top, maximumTop);
		return new Rectangle(left, top, width, height);
	}
}
