using Microsoft.Web.WebView2.Core;
using Newtonsoft.Json;
using System.Reflection;

namespace NekoImages.Forms;

public partial class MainWindow : Form
{
	private static readonly HttpClient HttpClient;
	private static readonly string? AppVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString();

	static MainWindow()
	{
		HttpClient = new HttpClient { DefaultRequestHeaders = { { "User-Agent", $"Mozilla/5.0 (compatible; NekoImages/{AppVersion}; +https://nekosia.cat)" } } };
	}

	public MainWindow()
	{
		InitializeComponent();
		InitializeWebView();
		FetchImage("https://api.nekosia.cat/api/v1/images/catgirl");
	}

	private async void InitializeWebView()
	{
		string userDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NekoImages");

		CoreWebView2Environment? webView2Environment = await CoreWebView2Environment.CreateAsync(null, userDataFolder).ConfigureAwait(false);
		await webView21.EnsureCoreWebView2Async(webView2Environment).ConfigureAwait(false);
	}

	private async void FetchImage(string url)
	{
		try
		{
			HttpResponseMessage response = await HttpClient.GetAsync(url).ConfigureAwait(true);
			response.EnsureSuccessStatusCode();

			string responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(true);
			NekosiaResponse? responseData = JsonConvert.DeserializeObject<NekosiaResponse>(responseBody);

			if (responseData is not null) webView21.Source = new Uri(responseData.Image.Original.Url);
		}
		catch (HttpRequestException e)
		{
			MessageBox.Show($"Error fetching image: {e.Message}");
		}
	}
}
