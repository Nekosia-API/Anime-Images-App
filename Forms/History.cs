using System.Globalization;
using AnimeImages.Database;

namespace AnimeImages.Forms;

public partial class History : Form
{
	private static readonly string FaviconPath = Path.Combine(Program.AppData, "favicons");

	public History()
	{
		InitializeComponent();
		LoadHistory();
	}

	private void LoadHistory()
	{
		List<(string Url, string Title, DateTime VisitDate, string FaviconPath)> historyItems = HistoryDatabase.GetHistory();
		Dictionary<string, int> loadedFavicons = []; // Cache already loaded favicons

		foreach ((string url, string pageTitle, DateTime visitDate, string faviconPath) in historyItems)
		{
			ListViewItem listItem = new();
			listItem.SubItems.Add(visitDate.ToString("G", CultureInfo.CurrentCulture));
			listItem.SubItems.Add(pageTitle);

			if (File.Exists(faviconPath))
			{
				if (!loadedFavicons.TryGetValue(faviconPath, out int imageIndex))
				{
					Image icon = Image.FromFile(faviconPath);
					imageList1.Images.Add(icon);
					imageIndex = imageList1.Images.Count - 1;
					loadedFavicons[faviconPath] = imageIndex;
				}

				listItem.ImageIndex = imageIndex;
			}
			else
			{
				listItem.ImageIndex = loadedFavicons.TryGetValue("default", out int defaultIndex)
					? defaultIndex
					: AddDefaultIcon();
			}

			listItem.Tag = url;
			listView1.Items.Add(listItem);
		}
	}

	private int AddDefaultIcon()
	{
		if (Program.GlobeImage != null) imageList1.Images.Add(Program.GlobeImage);
		int defaultIndex = imageList1.Images.Count - 1;
		return defaultIndex;
	}

	public static async Task<string> GetFaviconPathAsync(string url)
	{
		try
		{
			Uri uri = new(url);

			using HttpClient client = new();
			HttpResponseMessage response = await client.GetAsync($"{uri.Scheme}://{uri.Host}/favicon.ico");

			if (response.IsSuccessStatusCode)
			{
				string faviconPath = Path.Combine(FaviconPath, $"{uri.Host}.ico");
				Directory.CreateDirectory(FaviconPath);
				using FileStream fs = new(faviconPath, FileMode.Create, FileAccess.Write);
				await response.Content.CopyToAsync(fs);
				return faviconPath;
			}
		}
		catch
		{
			// Ignored, return default path
		}

		return Path.Combine(Application.StartupPath, "assets", "worldwide.png");
	}

	private void History_DoubleClick(object sender, EventArgs e)
	{
		if (listView1.SelectedItems.Count <= 0) return;

		ListViewItem selectedItem = listView1.SelectedItems[0];
		if (selectedItem.Tag != null)
		{
			string selectedUrl = selectedItem.Tag.ToString()!;
			if (Owner is MainWindow mainWindow)
				mainWindow.NavigateToUrl(selectedUrl);
			else
				MessageBox.Show(@"Main window reference is missing.", @"Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
		else
		{
			MessageBox.Show(@"No URL found for the selected item.", @"Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}
}
