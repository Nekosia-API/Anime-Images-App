using AnimeImages.Database;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace AnimeImages.Forms;

public partial class Settings : Form
{
	private readonly WebView2 _webView;
	private Dictionary<string, string> _configSettings = null!;

	public Settings(WebView2 webView)
	{
		_webView = webView;
		InitializeComponent();
		LoadAndApplyConfigSettings();
	}

	private async void ClearBrowserCache_Click(object sender, EventArgs e)
	{
		await ClearDataAsync(CoreWebView2BrowsingDataKinds.AllProfile, MainWindow.TempHtmlFilePath,
			"Browser cache and temporary file cleared successfully.",
			"Browser cache cleared successfully. Temporary file not found.");
	}

	private async void DeleteFavicons_Click(object sender, EventArgs e)
	{
		await ClearDataAsync(CoreWebView2BrowsingDataKinds.Cookies, History.FaviconPath,
			"Favicon data has been successfully deleted.",
			"Only cookies have been deleted, the folder with favicons was not found.");
	}

	private async void Clear_History(object sender, EventArgs e)
	{
		await ClearDataAsync(CoreWebView2BrowsingDataKinds.BrowsingHistory, HistoryDatabase.DatabasePath,
			"The browser history has been deleted, along with the database file history.db.",
			"Browser history has been deleted. The database file with the history does not exist.");
	}

	private async Task ClearDataAsync(CoreWebView2BrowsingDataKinds dataKinds, string path, string successMessageWithAction, string successMessageWithoutAction)
	{
		if (_webView.CoreWebView2 == null) return;

		try
		{
			await _webView.CoreWebView2.Profile.ClearBrowsingDataAsync(dataKinds);
			UpdateLabel(DeletePathIfExists(path) ? successMessageWithAction : successMessageWithoutAction);
		}
		catch (Exception ex)
		{
			UpdateLabel($"Error: {ex.Message}");
		}
	}

	private void UpdateLabel(string message)
	{
		label3.Text = message;
		label3.Visible = true;
	}

	private static bool DeletePathIfExists(string path)
	{
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
				return true;
			}

			if (Directory.Exists(path))
			{
				Directory.Delete(path, true);
				return true;
			}
		}
		catch (IOException)
		{
			return false;
		}
		catch (UnauthorizedAccessException)
		{
			return false;
		}

		return false;
	}

	private void SessionType_SelectedIndexChanged(object sender, EventArgs e)
	{
		SaveConfigSetting("SessionType", comboBox1.SelectedIndex.ToString());
	}

	private void CompressedImages_CheckedChanged(object sender, EventArgs e)
	{
		SaveConfigSetting("CompressedImages", checkBox1.Checked.ToString());
	}

	private void LoadAndApplyConfigSettings()
	{
		_configSettings = LoadConfigSettings();
		ApplyConfigSettings();
	}

	private static Dictionary<string, string> LoadConfigSettings()
	{
		return File.Exists(Program.Config)
			? File.ReadAllLines(Program.Config)
				.Select(line => line.Split('=', 2))
				.Where(parts => parts.Length == 2)
				.ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim())
			: new Dictionary<string, string>();
	}

	private void ApplyConfigSettings()
	{
		comboBox1.SelectedIndex = _configSettings.TryGetValue("SessionType", out string? sessionValue) && int.TryParse(sessionValue, out int sessionIndex)
			? sessionIndex
			: 1;
		checkBox1.Checked = _configSettings.TryGetValue("CompressedImages", out string? compressedValue) && bool.TryParse(compressedValue, out bool isCompressed) && isCompressed;
	}

	private void SaveConfigSetting(string key, string value)
	{
		_configSettings[key] = value;
		try
		{
			File.WriteAllLines(Program.Config, _configSettings.Select(kvp => $"{kvp.Key}={kvp.Value}"));
		}
		catch (IOException ex)
		{
			UpdateLabel($"Error saving settings: {ex.Message}");
		}
		catch (UnauthorizedAccessException ex)
		{
			UpdateLabel($"Error saving settings: {ex.Message}");
		}
	}

	public static (int SessionType, bool CompressedImages) ReadConfigSettings()
	{
		Dictionary<string, string> settings = File.Exists(Program.Config)
			? File.ReadAllLines(Program.Config)
				.Select(line => line.Split('=', 2))
				.Where(parts => parts.Length == 2)
				.ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim())
			: new Dictionary<string, string>();

		int sessionType = settings.TryGetValue("SessionType", out string? sessionValue) && int.TryParse(sessionValue, out int sessionIndex)
			? sessionIndex
			: 0;

		bool compressedImages = settings.TryGetValue("CompressedImages", out string? compressedValue) && bool.TryParse(compressedValue, out bool isCompressed) && isCompressed;
		return (sessionType, compressedImages);
	}
}
