using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using StrategicAirDefenseSandbox;

namespace StrategicAirDefenseSandboxEditor;

internal static class TerrainDemPreviewRenderer
{
	public const int MaximumPreviewDimension = 1024;
	private static readonly double[] RampStops = [0.0, 0.16, 0.30, 0.48, 0.68, 0.86, 1.0];
	private static readonly Color[] RampColors =
	[
		Color.FromArgb(21, 49, 79),
		Color.FromArgb(64, 112, 151),
		Color.FromArgb(91, 132, 92),
		Color.FromArgb(154, 169, 113),
		Color.FromArgb(183, 151, 103),
		Color.FromArgb(133, 115, 103),
		Color.FromArgb(239, 237, 223)
	];

	public static Bitmap Render(TerrainMapAuthoringSession session, int maximumDimension = MaximumPreviewDimension)
	{
		ArgumentNullException.ThrowIfNull(session);
		if (maximumDimension is < 2 or > 4096)
			throw new ArgumentOutOfRangeException(nameof(maximumDimension));

		double scale = Math.Min(1.0, maximumDimension / (double)Math.Max(session.GridWidth, session.GridHeight));
		int width = Math.Max(2, (int)Math.Round((session.GridWidth - 1) * scale) + 1);
		int height = Math.Max(2, (int)Math.Round((session.GridHeight - 1) * scale) + 1);
		var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
		BitmapData? locked = null;
		bool completed = false;
		try
		{
			locked = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly,
				PixelFormat.Format32bppArgb);
			(short minimum, short maximum) = session.GetElevationRange();
			var row = new int[width];
			for (int previewY = 0; previewY < height; previewY++)
			{
				int gridY = session.GridHeight - 1
					- (int)Math.Round(previewY * (session.GridHeight - 1.0) / (height - 1.0));
				for (int previewX = 0; previewX < width; previewX++)
				{
					int gridX = (int)Math.Round(previewX * (session.GridWidth - 1.0) / (width - 1.0));
					short elevation = session.GetElevationMeters(gridX, gridY);
					row[previewX] = TerrainElevationData.IsNoDataElevation(elevation)
						? Color.FromArgb(255, 56, 60, 64).ToArgb()
						: ColorForElevation(elevation, minimum, maximum).ToArgb();
				}
				Marshal.Copy(row, 0, IntPtr.Add(locked.Scan0, previewY * locked.Stride), width);
			}
			bitmap.UnlockBits(locked);
			locked = null;
			DrawMapFeatures(bitmap, session);
			completed = true;
			return bitmap;
		}
		finally
		{
			if (locked is not null)
				bitmap.UnlockBits(locked);
			if (!completed)
				bitmap.Dispose();
		}
	}

	private static void DrawMapFeatures(Bitmap bitmap, TerrainMapAuthoringSession session)
	{
		if (session.TerrainFeatures.Count == 0 && session.WeatherFeatures.Count == 0)
			return;
		using Graphics graphics = Graphics.FromImage(bitmap);
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
		Font labelFont = SystemFonts.MessageBoxFont ?? SystemFonts.DefaultFont;
		float xScale = (float)(bitmap.Width - 1) / (float)session.MapWidthKm;
		float yScale = (float)(bitmap.Height - 1) / (float)session.MapHeightKm;
		double minimumMapDimensionKm = Math.Min(session.MapWidthKm, session.MapHeightKm);
		foreach (TerrainTemplate feature in session.TerrainFeatures)
		{
			Color color = feature.Surface switch
			{
				TerrainSurface.Forest => Color.FromArgb(242, 28, 133, 75),
				TerrainSurface.Water => Color.FromArgb(242, 26, 130, 196),
				TerrainSurface.Highland => Color.FromArgb(242, 201, 112, 45),
				_ => Color.FromArgb(242, 213, 198, 88)
			};
			double radiusKm = feature.RadiusRatio * minimumMapDimensionKm;
			float radiusX = Math.Max(2.0F, (float)(radiusKm * xScale));
			float radiusY = Math.Max(2.0F, (float)(radiusKm * yScale));
			float centerX = (float)(feature.XRatio * (bitmap.Width - 1));
			float centerY = (float)((1.0 - feature.YRatio) * (bitmap.Height - 1));
			using var pen = new Pen(color, Math.Max(1.0F, bitmap.Width / 640.0F));
			graphics.DrawEllipse(pen, centerX - radiusX, centerY - radiusY, radiusX * 2.0F, radiusY * 2.0F);
			graphics.DrawLine(pen, centerX - 3.0F, centerY, centerX + 3.0F, centerY);
			graphics.DrawLine(pen, centerX, centerY - 3.0F, centerX, centerY + 3.0F);
			if (bitmap.Width >= 128 && bitmap.Height >= 128)
				graphics.DrawString(feature.Label, labelFont, Brushes.White,
					Math.Clamp(centerX + 4.0F, 0.0F, bitmap.Width - 1.0F),
					Math.Clamp(centerY + 4.0F, 0.0F, bitmap.Height - 1.0F));
		}
		foreach (WeatherTemplate feature in session.WeatherFeatures)
		{
			Color color = feature.Type switch
			{
				WeatherType.Fog => Color.FromArgb(220, 220, 230, 235),
				WeatherType.Rain or WeatherType.HeavyRain => Color.FromArgb(230, 58, 126, 220),
				WeatherType.Snow => Color.FromArgb(240, 166, 208, 245),
				WeatherType.Storm => Color.FromArgb(240, 155, 98, 207),
				_ => Color.FromArgb(220, 108, 149, 214)
			};
			double radiusKm = feature.RadiusRatio * minimumMapDimensionKm;
			float radiusX = Math.Max(2.0F, (float)(radiusKm * xScale));
			float radiusY = Math.Max(2.0F, (float)(radiusKm * yScale));
			float centerX = (float)(feature.XRatio * (bitmap.Width - 1));
			float centerY = (float)((1.0 - feature.YRatio) * (bitmap.Height - 1));
			using var pen = new Pen(color, Math.Max(1.0F, bitmap.Width / 640.0F)) { DashStyle = DashStyle.Dash };
			graphics.DrawEllipse(pen, centerX - radiusX, centerY - radiusY, radiusX * 2.0F, radiusY * 2.0F);
			if (bitmap.Width >= 128 && bitmap.Height >= 128)
				graphics.DrawString(feature.Label, labelFont, Brushes.White,
					Math.Clamp(centerX + 4.0F, 0.0F, bitmap.Width - 1.0F),
					Math.Clamp(centerY + 4.0F, 0.0F, bitmap.Height - 1.0F));
		}
	}

	private static Color ColorForElevation(short elevation, short minimum, short maximum)
	{
		double fraction = maximum == minimum ? 0.5
			: Math.Clamp((elevation - (double)minimum) / (maximum - (double)minimum), 0.0, 1.0);
		for (int index = 1; index < RampStops.Length; index++)
		{
			if (fraction > RampStops[index])
				continue;
			double local = (fraction - RampStops[index - 1]) / (RampStops[index] - RampStops[index - 1]);
			Color start = RampColors[index - 1];
			Color end = RampColors[index];
			return Color.FromArgb(
				Interpolate(start.R, end.R, local),
				Interpolate(start.G, end.G, local),
				Interpolate(start.B, end.B, local));
		}
		return RampColors[^1];
	}

	private static int Interpolate(byte start, byte end, double amount) =>
		(int)Math.Round(start + (end - start) * amount, MidpointRounding.AwayFromZero);
}
