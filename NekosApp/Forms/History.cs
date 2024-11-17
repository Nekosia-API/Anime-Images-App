using System.Globalization;
using AnimeImages.Database;
using AnimeImages.Properties;

namespace AnimeImages.Forms;

public partial class History : Form
{
	public static readonly string FaviconPath = Path.Combine(Program.AppData, "favicons");

	public History()
	{
		InitializeComponent();
		LoadHistory();
	}

	private void LoadHistory()
	{
		List<(string Url, string Title, DateTime VisitDate, string FaviconPath)> historyItems = HistoryDatabase.GetHistory();
		Dictionary<string, int> loadedFavicons = [];

		foreach (var (url, pageTitle, visitDate, faviconPath) in historyItems)
		{
			ListViewItem listItem = new()
			{
				SubItems = { visitDate.ToString("G", CultureInfo.CurrentCulture), pageTitle },
				Tag = url,
				ImageIndex = GetImageIndex(faviconPath, loadedFavicons)
			};
			listView1.Items.Add(listItem);
		}
	}

	private int GetImageIndex(string faviconPath, Dictionary<string, int> loadedFavicons)
	{
		if (File.Exists(faviconPath))
		{
			if (loadedFavicons.TryGetValue(faviconPath, out int imageIndex)) return imageIndex;
			Image icon = Image.FromFile(faviconPath);
			imageList1.Images.Add(icon);
			imageIndex = imageList1.Images.Count - 1;
			loadedFavicons[faviconPath] = imageIndex;

			return imageIndex;
		}

		if (loadedFavicons.TryGetValue("default", out int defaultIndex)) return defaultIndex;
		defaultIndex = AddDefaultIcon();
		loadedFavicons["default"] = defaultIndex;

		return defaultIndex;
	}

	private int AddDefaultIcon()
	{
		if (Program.WorldwideImage != null) imageList1.Images.Add(Program.WorldwideImage);
		return imageList1.Images.Count - 1;
	}

	public static async Task<string> GetFaviconPathAsync(string url)
	{
		try
		{
			Uri uri = new(url);
			HttpResponseMessage response = await Program.NekoHttpClient.GetAsync($"{uri.Scheme}://{uri.Host}/favicon.ico");

			if (response.IsSuccessStatusCode)
			{
				string faviconPath = Path.Combine(FaviconPath, $"{uri.Host}.ico");
				Directory.CreateDirectory(FaviconPath);
				await using FileStream fs = new(faviconPath, FileMode.Create, FileAccess.Write);
				await response.Content.CopyToAsync(fs);
				return faviconPath;
			}
		}
		catch
		{
			// Ignored, return default path
		}

		return Program.WorldwideIcon;
	}

	private void History_DoubleClick(object sender, EventArgs e)
	{
		if (listView1.SelectedItems.Count <= 0) return;

		ListViewItem selectedItem = listView1.SelectedItems[0];
		if (selectedItem.Tag is string selectedUrl && Owner is MainWindow mainWindow)
			mainWindow.NavigateToUrl(selectedUrl);
		else
			MessageBox.Show(selectedItem.Tag == null ? Resources.History_History_DoubleClick_No_URL_found_for_the_selected_item_ : Resources.History_History_DoubleClick_Main_window_reference_is_missing_, Resources.Error,
				MessageBoxButtons.OK, MessageBoxIcon.Error);
	}
}
