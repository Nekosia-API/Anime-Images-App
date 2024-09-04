using System.Reflection;
using Microsoft.Web.WebView2.Core;
using Newtonsoft.Json;

namespace NekoImages.Forms;

public partial class MainWindow : Form
{
	private static readonly HttpClient HttpClient = new();
	private static readonly string? AppVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString();
	private static bool _isFullScreenBooru;
	private static Button? _exitFullScreenButton;
	private static Rectangle _previousWebViewBounds;
	private static string? _currentImageUrl;
	private static readonly Dictionary<LinkLabel, LinkLabelLinkClickedEventHandler?> LinkClickedHandlers = [];

	public MainWindow()
	{
		InitializeComponent();
		WindowState = FormWindowState.Maximized;
	}

	private void MainWindow_Load(object? sender, EventArgs e)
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
			CoreWebView2Environment? webView2Environment = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
			await webView21.EnsureCoreWebView2Async(webView2Environment);

			HttpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
				$"Mozilla/5.0 (compatible; NekoImages/{AppVersion}; +https://nekosia.cat) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{webView21.CoreWebView2.Environment.BrowserVersionString} Safari/537.36");

			await FetchImage("catgirl");
		}
		catch (Exception ex)
		{
			MessageBox.Show($@"Failed to initialize WebView2: {ex.Message}", @"Initialization Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private static void RemoveLinkClickedEventHandler(LinkLabel label)
	{
		if (!LinkClickedHandlers.TryGetValue(label, out LinkLabelLinkClickedEventHandler? existingHandler)) return;
		label.LinkClicked -= existingHandler;
		LinkClickedHandlers.Remove(label);
	}

	private static Color LightenColor(Color col, double factor)
	{
		int r = (int)(col.R + (255 - col.R) * factor);
		int g = (int)(col.G + (255 - col.G) * factor);
		int b = (int)(col.B + (255 - col.B) * factor);
		return Color.FromArgb(r, g, b);
	}

	private async Task FetchImage(string type)
	{
		try
		{
			HttpResponseMessage response = await HttpClient.GetAsync(GenerateUrl(type));
			response.EnsureSuccessStatusCode();

			string responseBody = await response.Content.ReadAsStringAsync();
			NekosiaResponse? res = JsonConvert.DeserializeObject<NekosiaResponse>(responseBody);

			if (res?.Image?.Original?.Url != null)
			{
				_currentImageUrl = res.Image.Original.Url;
				webView21.Source = new Uri(_currentImageUrl);

				ToolTip toolTip = new();

				// Colors
				Color color = ColorTranslator.FromHtml(res?.Colors?.Main!);
				double luminance = 0.299 * color.R + 0.587 * color.G + 0.114 * color.B;
				Color textColor = luminance > 128 ? Color.Black : Color.White;

				for (int i = 1; i <= 36; i++)
				{
					RjButton button = (RjButton)Controls.Find("rjButton" + i, true).FirstOrDefault()!;
					button.BackgroundColor = color;
					button.ForeColor = textColor;
				}

				Color labelColor = LightenColor(color, 0.85);
				label1.ForeColor = labelColor;
				label2.ForeColor = labelColor;
				label4.ForeColor = labelColor;

				// Details
				animeTitleLabel.Text = res?.Anime?.Title ?? "Unknown";
				characterNameLabel.Text = res?.Anime?.Character ?? "Unknown";
				categoryLabel.Text = res?.Category?.ToUpper() ?? "Unknown";
				string tagsStr = res?.Tags != null ? string.Join(", ", res.Tags) : "No tags";
				tagsLabel.Text = tagsStr;
				toolTip.SetToolTip(tagsLabel, tagsStr);

				// Source
				copyrightLabel.Text = res?.Attribution?.Copyright ?? "Missing data";

				string? sourceUrlStr = res?.Source?.Url?.Replace("http://", "").Replace("https://", "");
				sourceLinkLabel.Text = sourceUrlStr;
				toolTip.SetToolTip(sourceLinkLabel, sourceUrlStr);

				RemoveLinkClickedEventHandler(booruLinkLabel);

				void Handler1(object? sender, LinkLabelLinkClickedEventArgs e)
				{
					webView21.Source = new Uri(res?.Source?.Url!);
				}

				sourceLinkLabel.LinkClicked += Handler1;
				LinkClickedHandlers[sourceLinkLabel] = Handler1;

				// Booru
				string booruUrl = $"https://nekosia.cat/booru/tags/{res?.Category}/{res?.Id}";
				booruLinkLabel.Text = $@"View on Nekosia Booru ({res?.Category}/{res?.Id})";
				toolTip.SetToolTip(booruLinkLabel, booruUrl);

				RemoveLinkClickedEventHandler(booruLinkLabel);

				void Handler2(object? sender, LinkLabelLinkClickedEventArgs e)
				{
					EnterFullScreenMode(new Uri(booruUrl));
				}

				booruLinkLabel.LinkClicked += Handler2;
				LinkClickedHandlers[booruLinkLabel] = Handler2;
			}
			else
			{
				MessageBox.Show(@"No image data received from the API.", @"Image Fetch Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			}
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

	private void EnterFullScreenMode(Uri booruUrl)
	{
		if (_isFullScreenBooru) return;

		_previousWebViewBounds = webView21.Bounds;

		webView21.Source = booruUrl;
		webView21.BringToFront();
		webView21.Dock = DockStyle.Fill;

		_exitFullScreenButton = new Button
		{
			Text = @"✖",
			Cursor = Cursors.Hand,
			BackColor = Color.White,
			ForeColor = Color.Black,
			FlatStyle = FlatStyle.Flat,
			Width = 30,
			Height = 30,
			Anchor = AnchorStyles.Top | AnchorStyles.Right,
			Location = new Point(ClientSize.Width - 70, 30)
		};

		_exitFullScreenButton.FlatAppearance.BorderSize = 0;
		_exitFullScreenButton.Click += ExitFullScreenMode;

		Controls.Add(_exitFullScreenButton);
		_exitFullScreenButton.BringToFront();

		_isFullScreenBooru = true;
	}

	private void ExitFullScreenMode(object? sender, EventArgs e)
	{
		if (!_isFullScreenBooru) return;

		webView21.Bounds = _previousWebViewBounds;
		webView21.Dock = DockStyle.Left;
		webView21.Source = new Uri(_currentImageUrl!);
		webView21.SendToBack();

		if (_exitFullScreenButton != null)
		{
			Controls.Remove(_exitFullScreenButton);
			_exitFullScreenButton.Dispose();
			_exitFullScreenButton = null;
		}

		_isFullScreenBooru = false;
	}

	private async void FetchNeko_Click(object sender, EventArgs e)
	{
		await FetchImage("catgirl");
	}

	private async void FetchFoxGirl_Click(object sender, EventArgs e)
	{
		await FetchImage("foxgirl");
	}

	private async void FetchWolfGirl_Click(object sender, EventArgs e)
	{
		await FetchImage("wolf-girl");
	}
}
