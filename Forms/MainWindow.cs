using System.Reflection;
using Microsoft.Web.WebView2.Core;
using Newtonsoft.Json;

namespace NekoImages.Forms;

public partial class MainWindow : Form
{
	private static readonly HttpClient HttpClient;
	private static readonly string? AppVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString();

	static MainWindow()
	{
		HttpClient = new HttpClient();
	}

	public MainWindow()
	{
		InitializeComponent();
	}

	private void MainWindow_Load(object sender, EventArgs e)
	{
		string iconPath = Path.Combine("assets", "nekosia-icon.ico");
		if (File.Exists(iconPath)) Icon = new Icon(iconPath);
		InitializeWebView();
	}

	private static string GenerateUrl(string type)
	{
		return $"https://api.nekosia.cat/api/v1/images/{type}?session=ip";
	}

	private async void InitializeWebView()
	{
		try
		{
			string userDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NekoImages");
			CoreWebView2Environment? webView2Environment = await CoreWebView2Environment.CreateAsync(null, userDataFolder).ConfigureAwait(true);
			await webView21.EnsureCoreWebView2Async(webView2Environment).ConfigureAwait(true);

			HttpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
				$"Mozilla/5.0 (compatible; NekoImages/{AppVersion}; +https://nekosia.cat) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{webView21.CoreWebView2.Environment.BrowserVersionString} Safari/537.36");

			await FetchImage("catgirl").ConfigureAwait(true);
		}
		catch (Exception ex)
		{
			MessageBox.Show($@"Failed to initialize WebView2: {ex.Message}", @"Initialization Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private async Task FetchImage(string type)
	{
		string url = GenerateUrl(type);

		try
		{
			HttpResponseMessage response = await HttpClient.GetAsync(url).ConfigureAwait(true);
			response.EnsureSuccessStatusCode();

			string responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(true);
			NekosiaResponse? responseData = JsonConvert.DeserializeObject<NekosiaResponse>(responseBody);

			if (responseData?.Image?.Original?.Url is not null)
				webView21.Source = new Uri(responseData.Image.Original.Url);
			else
				MessageBox.Show(@"No image data received from the API.", @"Image Fetch Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
		catch (HttpRequestException e)
		{
			MessageBox.Show($@"Error fetching image: {e.Message}", @"Network Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
		catch (Exception e)
		{
			MessageBox.Show($@"Unexpected error: {e.Message}", @"Unexpected Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private async void FetchNeko_Click(object sender, EventArgs e)
	{
		await FetchImage("catgirl").ConfigureAwait(true);
	}

	private async void FetchFoxGirl_Click(object sender, EventArgs e)
	{
		await FetchImage("foxgirl").ConfigureAwait(true);
	}

	private async void FetchWolfGirl_Click(object sender, EventArgs e)
	{
		await FetchImage("wolf-girl").ConfigureAwait(true);
	}
}
