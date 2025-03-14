using AnimeImages.Database;
using AnimeImages.Properties;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace AnimeImages.Forms;

internal partial class Settings : Form
{
	private static readonly string[] Sizes = ["bytes", "KB", "MB", "GB", "TB"];
	private readonly string _ebWebViewPath = Path.Combine(Program.AppData, "EBWebView");
	private readonly WebView2 _webView;
	private Dictionary<string, string> _configSettings = null!;

	internal Settings(WebView2 webView)
	{
		_webView = webView;
		if (_webView.CoreWebView2 == null) MessageBox.Show(Resources.Settings_Settings_The_WebView2_service_has_not_been_initialized_, @"WebView2", MessageBoxButtons.OK, MessageBoxIcon.Warning);

		InitializeComponent();
		LoadAndApplyConfigSettings();
	}

	private async void ClearBrowserCache_Click(object sender, EventArgs e)
	{
		long initialSize = GetDirectoryOrFileSize(_ebWebViewPath);
		await ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.AllProfile);
		long finalSize = GetDirectoryOrFileSize(_ebWebViewPath);
		long freedSpace = initialSize - finalSize;

		UpdateLabel(freedSpace > 0
			? string.Format(Resources.Settings_ClearBrowserCache_Click_Browser_cache_cleared_successfully__Freed_space___0__, FormatSize(freedSpace))
			: Resources.Settings_ClearBrowserCache_Click_Browser_cache_cleared_successfully__No_space_freed_);
	}

	private async void DeleteFavicons_Click(object sender, EventArgs e)
	{
		long initialSize = GetTotalSize(History.FaviconPath, _ebWebViewPath);
		await ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.Cookies);

		await DeleteIfExistsAsync(History.FaviconPath);
		long finalSize = GetTotalSize(History.FaviconPath, _ebWebViewPath);
		long freedSpace = initialSize - finalSize;

		UpdateLabel(freedSpace > 0
			? string.Format(Resources.Settings_DeleteFavicons_Click_Favicon_data_cleared_successfully__Freed_space___0__, FormatSize(freedSpace))
			: Resources.Settings_DeleteFavicons_Click_Favicon_data_cleared_successfully__No_space_freed_);
	}

	private async void Clear_History(object sender, EventArgs e)
	{
		HistoryDatabase.Disconnect();

		long initialSize = GetTotalSize(HistoryDatabase.DatabasePath, _ebWebViewPath);
		await ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.BrowsingHistory);

		await DeleteIfExistsAsync(HistoryDatabase.DatabasePath);
		long finalSize = GetTotalSize(HistoryDatabase.DatabasePath, _ebWebViewPath);
		long freedSpace = initialSize - finalSize;

		HistoryDatabase.Initialize();

		UpdateLabel(freedSpace > 0
			? string.Format(Resources.Settings_Clear_History_Browser_history_cleared_successfully__Freed_space___0__, FormatSize(freedSpace))
			: Resources.Settings_Clear_History_Browser_history_cleared_successfully__No_space_freed_);
	}

	private async Task ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds type)
	{
		try
		{
			await _webView.CoreWebView2.Profile.ClearBrowsingDataAsync(type);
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
		catch
		{
			// . . .
		}

		return 0;
	}

	private static string FormatSize(long bytes)
	{
		if (bytes < 8)
			return $"{bytes * 8} bits";

		double len = bytes;
		int order = 0;
		while (len >= 1024 && order < Sizes.Length - 1)
		{
			order++;
			len /= 1024;
		}

		return $"{len:0.##} {Sizes[order]}";
	}

	private void LoadAndApplyConfigSettings()
	{
		_configSettings = LoadConfigSettings();
		ApplyConfigSettings();
	}

	private static Dictionary<string, string> LoadConfigSettings()
	{
		if (File.Exists(Program.Config))
			return File.ReadAllLines(Program.Config)
				.Select(line => line.Split('=', 2))
				.Where(parts => parts.Length == 2)
				.ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim());

		return SetDefaultSettings();
	}

	internal static Dictionary<string, string> SetDefaultSettings()
	{
		Dictionary<string, string> defaultSettings = new()
		{
			{ "SessionType", "1" },
			{ "CompressedImages", "False" }
		};

		File.WriteAllLines(Program.Config, defaultSettings.Select(kvp => $"{kvp.Key}={kvp.Value}"));
		return defaultSettings;
	}

	private void ApplyConfigSettings()
	{
		comboBox1.SelectedIndex = _configSettings.TryGetValue("SessionType", out string? sessionValue) && int.TryParse(sessionValue, out int sessionIndex) ? sessionIndex : 1;
		checkBox1.Checked = _configSettings.TryGetValue("CompressedImages", out string? compressedValue) && bool.TryParse(compressedValue, out bool isCompressed) && isCompressed;
	}

	private void SaveConfigSetting(string key, string value)
	{
		_configSettings[key] = value;
		File.WriteAllLines(Program.Config, _configSettings.Select(kvp => $"{kvp.Key}={kvp.Value}"));
	}

	internal static (int SessionType, bool CompressedImages) ReadConfigSettings()
	{
		Dictionary<string, string> settings = LoadConfigSettings();

		int sessionType = settings.TryGetValue("SessionType", out string? sessionValue) && int.TryParse(sessionValue, out int sessionIndex) ? sessionIndex : 0;
		bool compressedImages = settings.TryGetValue("CompressedImages", out string? compressedValue) && bool.TryParse(compressedValue, out bool isCompressed) && isCompressed;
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

	private static async Task DeleteIfExistsAsync(string path)
	{
		if (Directory.Exists(path))
			try
			{
				await Task.Run(() => Directory.Delete(path, true));
			}
			catch
			{
				// . . .
			}
		else if (File.Exists(path))
			try
			{
				await Task.Run(() => File.Delete(path));
			}
			catch
			{
				// . . .
			}
	}
}
