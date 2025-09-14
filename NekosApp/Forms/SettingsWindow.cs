namespace AnimeImages.Forms;

internal partial class SettingsWindow : Form
{
	private static readonly string[] Sizes = ["bytes", "KB", "MB", "GB", "TB"];
	private readonly string _ebWebViewPath = Path.Combine(Program.AppData, "EBWebView");

	private readonly WebView2 _webView;
	internal SettingsWindow(WebView2 webView)
	{
		_webView = webView;
		InitializeComponent();
		LoadSettings();
	}

	private void LoadSettings()
	{
		try
		{
			var (sessionType, compressedImages) = ReadConfigSettings();
			comboBox1.SelectedIndex = sessionType;
			checkBox1.Checked = compressedImages;

			Program.Logger.Info("Settings window loaded");
		}
		catch (Exception ex)
		{
			Program.Logger.Error(ex, "Error loading settings");
		}
	}

	private async void ClearBrowserCache_Click(object sender, EventArgs e)
	{
		var initialSize = GetDirectoryOrFileSize(_ebWebViewPath);
		await ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.AllProfile);
		var finalSize = GetDirectoryOrFileSize(_ebWebViewPath);
		var freedSpace = initialSize - finalSize;

		UpdateLabel(freedSpace > 0
			? $"Browser cache cleared successfully. Freed space: {FormatSize(freedSpace)}."
			: "Browser cache cleared successfully. No space freed.");
	}

	private async void DeleteFavicons_Click(object sender, EventArgs e)
	{
		var initialSize = GetTotalSize(HistoryWindow.FaviconPath, _ebWebViewPath);
		await ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.Cookies);

		DeleteIfExists(HistoryWindow.FaviconPath);
		var finalSize = GetTotalSize(HistoryWindow.FaviconPath, _ebWebViewPath);
		var freedSpace = initialSize - finalSize;

		UpdateLabel(freedSpace > 0
			? $"Favicon data cleared successfully. Freed space: {FormatSize(freedSpace)}."
			: "Favicon data cleared successfully. No space freed.");
	}

	private async void Clear_History(object sender, EventArgs e)
	{
		HistoryDatabase.Disconnect();

		var initialSize = GetTotalSize(HistoryDatabase.DatabasePath, _ebWebViewPath);
		await ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.BrowsingHistory);

		DeleteIfExists(HistoryDatabase.DatabasePath);
		var finalSize = GetTotalSize(HistoryDatabase.DatabasePath, _ebWebViewPath);
		var freedSpace = initialSize - finalSize;

		HistoryDatabase.Initialize();

		UpdateLabel(freedSpace > 0
			? $"Browser history cleared successfully. Freed space: {FormatSize(freedSpace)}."
			: "Browser history cleared successfully. No space freed.");
	}

	private async Task ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds type)
	{
		try
		{
			if (_webView.CoreWebView2 != null)
				await _webView.CoreWebView2.Profile.ClearBrowsingDataAsync(type);
			else
				UpdateLabel("WebView2 is not initialized.");
		}
		catch (Exception ex)
		{
			UpdateLabel(ex.Message);
		}
	}

	private void UpdateLabel(string message)
	{
		label3.Text = message;
		label3.Visible = true;
	}

	private static long GetDirectoryOrFileSize(string path)
	{
		try
		{
			if (File.Exists(path)) return new FileInfo(path).Length;
			if (Directory.Exists(path))
				return Directory.GetFiles(path, "*", SearchOption.AllDirectories)
					.Select(file => new FileInfo(file).Length)
					.Sum();
		}
		catch (Exception ex)
		{
			Program.Logger.Warn(ex);
		}

		return 0;
	}

	private static string FormatSize(long bytes)
	{
		switch (bytes)
		{
			case <= 0:
				return "0 bytes";
			case < 1024:
				return $"{bytes} bytes";
		}

		double len = bytes;
		var order = 0;
		while (len >= 1024 && order < Sizes.Length - 1)
		{
			order++;
			len /= 1024;
		}

		return $"{len:0.##} {Sizes[order]}";
	}


	private static void SaveConfigSetting(string key, string value)
	{
		ConfigHelper.SetSetting(key, value);
	}

	internal static (int SessionType, bool CompressedImages) ReadConfigSettings()
	{
		var sessionTypeStr = ConfigHelper.GetSetting("SessionType", "1");
		var compressedImagesStr = ConfigHelper.GetSetting("CompressedImages", "False");

		var sessionType = int.TryParse(sessionTypeStr, out var sessionIndex) ? sessionIndex : 1;
		var compressedImages = bool.TryParse(compressedImagesStr, out var isCompressed) && isCompressed;
		return (sessionType, compressedImages);
	}

	private void SessionType_SelectedIndexChanged(object sender, EventArgs e)
	{
		SaveConfigSetting("SessionType", comboBox1.SelectedIndex.ToString());
	}

	private void CompressedImages_CheckedChanged(object sender, EventArgs e)
	{
		SaveConfigSetting("CompressedImages", checkBox1.Checked.ToString());
	}

	private static long GetTotalSize(params string[] paths)
	{
		return paths.Sum(GetDirectoryOrFileSize);
	}

	private static void DeleteIfExists(string path)
	{
		if (Directory.Exists(path))
			try
			{
				Directory.Delete(path, true);
			}
			catch
			{
				// . . .
			}
		else if (File.Exists(path))
			try
			{
				File.Delete(path);
			}
			catch
			{
				// . . .
			}
	}
}
