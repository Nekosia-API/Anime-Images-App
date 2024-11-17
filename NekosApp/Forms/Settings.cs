using AnimeImages.Database;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace AnimeImages.Forms;

public partial class Settings : Form
{
	private readonly WebView2 _webView;

	public Settings(WebView2 webView)
	{
		_webView = webView;
		InitializeComponent();
		comboBox1.SelectedIndex = 0;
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
		if (File.Exists(path))
		{
			File.Delete(path);
			return true;
		}

		if (!Directory.Exists(path)) return false;
		Directory.Delete(path, true);
		return true;
	}

	private void SessionType_SelectedIndexChanged(object sender, EventArgs e)
	{
	}

	private void CompressedImages_CheckedChanged(object sender, EventArgs e)
	{
	}
}
