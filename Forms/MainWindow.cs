using System.Reflection;
using Microsoft.Web.WebView2.Core;
using Newtonsoft.Json;

namespace NekoImages.Forms;

public partial class MainWindow : Form
{
	private const string CatGirlEndpoint = "https://api.nekosia.cat/api/v1/images/catgirl";

	private static readonly HttpClient HttpClient;
	private static readonly string? AppVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString();

	static MainWindow()
	{
		HttpClient = new HttpClient();
	}

	public MainWindow()
	{
		InitializeComponent();
		InitializeWebView();
	}

	private async void InitializeWebView()
	{
		try
		{
			string userDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NekoImages");
			CoreWebView2Environment? webView2Environment = await CoreWebView2Environment.CreateAsync(null, userDataFolder).ConfigureAwait(true);
			await webView21.EnsureCoreWebView2Async(webView2Environment).ConfigureAwait(true);

			string browserVersion = webView21.CoreWebView2.Environment.BrowserVersionString;
			HttpClient.DefaultRequestHeaders.UserAgent.Clear();
			HttpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
				$"Mozilla/5.0 (compatible; NekoImages/{AppVersion}; +https://nekosia.cat) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{browserVersion} Safari/537.36");

			FetchImage(CatGirlEndpoint);
		}
		catch (Exception ex)
		{
			MessageBox.Show($@"Failed to initialize WebView2: {ex.Message}");
		}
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
