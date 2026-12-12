namespace StrategicAirDefenseSandboxEditor;

internal sealed class AuthoringSaveProgressDialog : Form
{
	private readonly CancellationTokenSource _cancellation;
	private readonly Label _stage = new() { AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(4) };
	private readonly ProgressBar _progress = new() { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100 };
	private readonly Button _cancel = new() { Text = "取消", AutoSize = true };
	private bool _operationCompleted;

	public AuthoringSaveProgressDialog(CancellationTokenSource cancellation, string title = "保存地图包")
	{
		_cancellation = cancellation ?? throw new ArgumentNullException(nameof(cancellation));
		Text = title;
		StartPosition = FormStartPosition.CenterParent;
		FormBorderStyle = FormBorderStyle.FixedDialog;
		MinimizeBox = false;
		MaximizeBox = false;
		ShowInTaskbar = false;
		ControlBox = true;
		ClientSize = new Size(470, 116);

		var root = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 1,
			RowCount = 3,
			Padding = new Padding(12)
		};
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
		root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		root.Controls.Add(_stage, 0, 0);
		root.Controls.Add(_progress, 0, 1);
		var buttons = new FlowLayoutPanel
		{
			Dock = DockStyle.Fill,
			FlowDirection = FlowDirection.RightToLeft,
			AutoSize = true
		};
		buttons.Controls.Add(_cancel);
		root.Controls.Add(buttons, 0, 2);
		Controls.Add(root);
		AcceptButton = null;
		CancelButton = _cancel;
		_cancel.Click += (_, _) => RequestCancellation();
		FormClosing += HandleClosing;
	}

	internal int ProgressValueForSelfTest => _progress.Value;
	internal string StageTextForSelfTest => _stage.Text;
	internal bool CancellationRequestedForSelfTest => _cancellation.IsCancellationRequested;

	internal void ReportProgress(string stage, long completedBytes, long totalBytes)
	{
		if (_operationCompleted || IsDisposed)
			return;
		_stage.Text = DescribeProgress(stage, completedBytes, totalBytes);
		if (totalBytes > 0)
		{
			_progress.Style = ProgressBarStyle.Continuous;
			long bounded = Math.Clamp(completedBytes, 0, totalBytes);
			_progress.Value = Math.Clamp((int)Math.Floor(bounded * 100.0 / totalBytes), 0, 100);
		}
		else
		{
			_progress.Style = ProgressBarStyle.Marquee;
		}
	}

	internal void CompleteOperation()
	{
		if (_operationCompleted || IsDisposed)
			return;
		_operationCompleted = true;
		_progress.Style = ProgressBarStyle.Continuous;
		_progress.Value = 100;
		Close();
	}

	internal void RequestCancellationForSelfTest() => RequestCancellation();

	private void RequestCancellation()
	{
		if (_operationCompleted || _cancellation.IsCancellationRequested)
			return;
		_cancellation.Cancel();
		_cancel.Enabled = false;
		_stage.Text = "正在安全取消；已发布文件或现有恢复草稿不会被覆盖。";
		_progress.Style = ProgressBarStyle.Marquee;
	}

	private void HandleClosing(object? sender, FormClosingEventArgs eventArgs)
	{
		if (_operationCompleted)
			return;
		RequestCancellation();
		eventArgs.Cancel = true;
	}

	private static string DescribeProgress(string stage, long completedBytes, long totalBytes)
	{
		if (totalBytes <= 0)
			return stage;
		long completed = Math.Clamp(completedBytes, 0, totalBytes);
		int percent = (int)Math.Floor(completed * 100.0 / totalBytes);
		return $"{stage}：{percent}%（{FormatBytes(completed)} / {FormatBytes(totalBytes)}）";
	}

	private static string FormatBytes(long bytes) => bytes >= 1024 * 1024
		? $"{bytes / (1024.0 * 1024.0):0.0} MiB"
		: $"{bytes / 1024.0:0} KiB";
}
