using AnimeImages.Properties;

namespace AnimeImages.Forms;

public partial class History : Form
{
	private readonly List<(string Url, string Title, DateTime Date)> _history;

	public History(List<(string Url, string Title, DateTime Date)> history)
	{
		InitializeComponent();
		_history = history;
		LoadHistory();
	}

	private async void LoadHistory()
	{
		foreach ((string? url, string? s, DateTime dateTime) in _history)
		{
			ListViewItem listItem = new();
			listItem.SubItems.Add(dateTime.ToString("g"));
			listItem.SubItems.Add(s);

			listItem.Tag = url;

			Image favicon = await GetFaviconAsync(url);
			imageList1.Images.Add(favicon);
			listItem.ImageIndex = imageList1.Images.Count - 1;

			listView1.Items.Add(listItem);
		}
	}

	private static async Task<Image> GetFaviconAsync(string url)
	{
		try
		{
			Uri uri = new(url);
			if (uri.Host.Contains("pixiv.net")) throw new Exception();

			string faviconUrl = $"{uri.Scheme}://{uri.Host}/favicon.ico";
			using HttpClient client = new();
			HttpResponseMessage response = await client.GetAsync(faviconUrl);
			if (response.IsSuccessStatusCode)
			{
				using Stream stream = await response.Content.ReadAsStreamAsync();
				return Image.FromStream(stream);
			}
		}
		catch
		{
			// ignored
		}

		using MemoryStream ms = new(Resources.worldwide);
		return Image.FromStream(ms);
	}

	private void History_MouseDoubleClick(object sender, MouseEventArgs e)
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
