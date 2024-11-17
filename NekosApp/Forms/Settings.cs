using AnimeImages.Database;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace AnimeImages.Forms;

public partial class Settings : Form
{
	private readonly WebView2 _webView;
	private Dictionary<string, string> _configSettings = new();

	public Settings(WebView2 webView)
	{
		_webView = webView;
		InitializeComponent();
		LoadAndApplyConfigSettings();
	}

	private async void ClearBrowserCache_Click(object sender, EventArgs e)
	{
		if (_webView.CoreWebView2 == null) return;
		string ebWebViewPath = Path.Combine(Program.AppData, "EBWebView");
		long freedSpace = await ClearBrowsingDataAndCalculateFreedSpaceAsync(CoreWebView2BrowsingDataKinds.AllProfile, ebWebViewPath);
		UpdateLabel(freedSpace > 0 ? $"Browser cache cleared successfully. Freed space: {FormatSize(freedSpace)}." : "Browser cache cleared successfully. No space freed.");
	}

	private async void DeleteFavicons_Click(object sender, EventArgs e)
	{
		if (_webView.CoreWebView2 == null) return;
		string ebWebViewPath = Path.Combine(Program.AppData, "EBWebView");
		long initialSize = GetTotalSize(History.FaviconPath, ebWebViewPath);
		await _webView.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.Cookies);
		DeleteIfExists(History.FaviconPath);
		long finalSize = GetTotalSize(History.FaviconPath, ebWebViewPath);
		long freedSpace = initialSize - finalSize;
		UpdateLabel(freedSpace > 0 ? $"Favicon data cleared successfully. Freed space: {FormatSize(freedSpace)}." : "Favicon data cleared successfully. No space freed.");
	}

	private async void Clear_History(object sender, EventArgs e)
	{
		if (_webView.CoreWebView2 == null) return;
		string ebWebViewPath = Path.Combine(Program.AppData, "EBWebView");
		long initialSize = GetTotalSize(HistoryDatabase.DatabasePath, ebWebViewPath);
		await _webView.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.BrowsingHistory);
		long finalSize = GetTotalSize(HistoryDatabase.DatabasePath, ebWebViewPath);
		long freedSpace = initialSize - finalSize;
		UpdateLabel(freedSpace > 0 ? $"Browser history cleared successfully. Freed space: {FormatSize(freedSpace)}." : "Browser history cleared successfully. No space freed.");
	}

	private async Task<long> ClearBrowsingDataAndCalculateFreedSpaceAsync(CoreWebView2BrowsingDataKinds dataKinds, string path)
	{
		long initialSize = GetDirectoryOrFileSize(path);
		await _webView.CoreWebView2.Profile.ClearBrowsingDataAsync(dataKinds);
		long finalSize = GetDirectoryOrFileSize(path);
		return initialSize - finalSize;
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
			if (File.Exists(path))
			{
				return new FileInfo(path).Length;
			}
			else if (Directory.Exists(path))
			{
				return Directory.GetFiles(path, "*", SearchOption.AllDirectories)
					.Select(file => new FileInfo(file).Length)
					.Sum();
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine($"Error calculating size: {ex.Message}");
		}

		return 0;
	}

	private static string FormatSize(long bytes)
	{
		if (bytes < 8)
			return $"{bytes * 8} bits";

		string[] sizes = { "bytes", "KB", "MB", "GB", "TB" };
		double len = bytes;
		int order = 0;
		while (len >= 1024 && order < sizes.Length - 1)
		{
			order++;
			len = len / 1024;
		}

		return $"{len:0.##} {sizes[order]}";
	}

	private void LoadAndApplyConfigSettings()
	{
		_configSettings = LoadConfigSettings();
		ApplyConfigSettings();
	}

	private static Dictionary<string, string> LoadConfigSettings()
	{
		try
		{
			if (File.Exists(Program.Config))
			{
				return File.ReadAllLines(Program.Config)
					.Select(line => line.Split('=', 2))
					.Where(parts => parts.Length == 2)
					.ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim());
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine($"Error loading config settings: {ex.Message}");
		}

		return SetDefaultSettings();
	}

	public static Dictionary<string, string> SetDefaultSettings()
	{
		Dictionary<string, string> defaultSettings = new()
		{
			{ "SessionType", "1" },
			{ "CompressedImages", "False" }
		};

		try
		{
			File.WriteAllLines(Program.Config, defaultSettings.Select(kvp => $"{kvp.Key}={kvp.Value}"));
		}
		catch (Exception ex)
		{
			Console.WriteLine($"Error writing default settings: {ex.Message}");
		}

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
		try
		{
			File.WriteAllLines(Program.Config, _configSettings.Select(kvp => $"{kvp.Key}={kvp.Value}"));
		}
		catch (Exception ex)
		{
			UpdateLabel($"Error saving settings: {ex.Message}");
		}
	}

	public static (int SessionType, bool CompressedImages) ReadConfigSettings()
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

	private static void DeleteIfExists(string path)
	{
		try
		{
			if (Directory.Exists(path))
			{
				Directory.Delete(path, true);
			}
			else if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine($"Error deleting path: {ex.Message}");
		}
	}
}
