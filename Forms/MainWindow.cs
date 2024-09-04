using System.Globalization;
using AnimeImages.Database;
using AnimeImages.Scripts;
using Microsoft.Web.WebView2.Core;
using Newtonsoft.Json;

namespace AnimeImages.Forms;

public partial class MainWindow : Form
{
	private static readonly HttpClient HttpClient = new();
	private static bool _isFullScreenBooru;
	private static Button? _exitFullScreenButton;
	private static Rectangle _previousWebViewBounds;
	private static string? _currentImageUrl;
	private static readonly Dictionary<LinkLabel, LinkLabelLinkClickedEventHandler?> LinkClickedHandlers = [];
	private static readonly string HtmlFilePath = Path.Combine(Application.StartupPath, "assets", "www", "image-list.html");
	private static readonly string TempHtmlFilePath = Path.Combine(Path.GetTempPath(), "nekosiaapi_images-preview.html");

	private readonly List<(string Url, string Title, DateTime Date)> _history = [];

	public MainWindow()
	{
		InitializeComponent();
		WindowState = FormWindowState.Maximized;
	}

	private void MainWindow_Load(object? sender, EventArgs e)
	{
		string iconPath = Path.Combine("assets", "nekosia-icon.ico");
		if (File.Exists(iconPath)) Icon = new Icon(iconPath);

		Sessions.InitializeSession();
		IdsDatabase.Initialize();
		HistoryDatabase.Initialize();
		InitializeWebView();
	}

	private static string GenerateUrl(string type)
	{
		return $"https://api.nekosia.cat/api/v1/images/{type}?session=id&id={Sessions._sessionId}";
	}

	private async void InitializeWebView()
	{
		try
		{
			CoreWebView2Environment? webView2Environment = await CoreWebView2Environment.CreateAsync(null, Program.AppData);
			await webView21.EnsureCoreWebView2Async(webView2Environment);

			webView21.CoreWebView2.NavigationCompleted += WebView_NavigationCompleted;

			HttpClient.DefaultRequestHeaders.UserAgent.ParseAdd($"Mozilla/5.0 (compatible; NekoImages/{Program.AppVersion}; +https://nekosia.cat)");

			await FetchImage("catgirl", null);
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

	private async Task FetchImage(string type, object? sender)
	{
		Button? button = sender as Button;
		if (sender != null && button != null)
		{
			button.Enabled = false;
			Cursor = Cursors.AppStarting;
		}

		try
		{
			HttpResponseMessage response = await HttpClient.GetAsync(GenerateUrl(type));
			response.EnsureSuccessStatusCode();

			string responseBody = await response.Content.ReadAsStringAsync();
			NekosiaResponse? res = JsonConvert.DeserializeObject<NekosiaResponse>(responseBody);

			if (res?.Image?.Original?.Url != null && res is { Id: not null, Colors.Palette: not null })
			{
				_currentImageUrl = res.Image.Original.Url;
				webView21.Source = new Uri(_currentImageUrl);

				ToolTip toolTip = new();

				// Colors
				Color color = ColorTranslator.FromHtml(res.Colors?.Main!);
				double luminance = 0.299 * color.R + 0.587 * color.G + 0.114 * color.B;
				Color textColor = luminance > 128 ? Color.Black : Color.White;

				for (int i = 1; i <= 39; i++)
				{
					RjButton btns = (RjButton)Controls.Find("rjButton" + i, true).FirstOrDefault()!;
					btns.BackgroundColor = color;
					btns.ForeColor = textColor;
				}

				Color labelColor = LightenColor(color, 0.85);
				label1.ForeColor = labelColor;
				label2.ForeColor = labelColor;
				label4.ForeColor = labelColor;

				// Details
				animeTitleLabel.Text = res.Anime?.Title ?? "Unknown";
				characterNameLabel.Text = res.Anime?.Character ?? "Unknown";
				categoryLabel.Text = res.Category?.ToUpper() ?? "Unknown";
				string tagsStr = res.Tags != null ? string.Join(", ", res.Tags) : "No tags";
				tagsLabel.Text = tagsStr;
				toolTip.SetToolTip(tagsLabel, tagsStr);

				// Source
				copyrightLabel.Text = res.Attribution?.Copyright ?? "Missing data";
				toolTip1.SetToolTip(copyrightLabel, res.Id);
				RemoveLinkClickedEventHandler(booruLinkLabel);

				void Handler0(object? _, EventArgs e)
				{
					Clipboard.SetText(res.Id);
				}

				copyrightLabel.DoubleClick += Handler0;
				string? sourceUrlStr = res.Source?.Url?.Replace("http://", "").Replace("https://", "");
				sourceLinkLabel.Text = sourceUrlStr;
				toolTip.SetToolTip(sourceLinkLabel, sourceUrlStr);

				RemoveLinkClickedEventHandler(booruLinkLabel);

				void Handler1(object? _, LinkLabelLinkClickedEventArgs e)
				{
					webView21.Source = new Uri(res.Source?.Url!);
				}

				sourceLinkLabel.LinkClicked += Handler1;
				LinkClickedHandlers[sourceLinkLabel] = Handler1;

				// Booru
				string booruUrl = $"https://nekosia.cat/booru/tags/{res.Category}/{res.Id}";
				booruLinkLabel.Text = $@"View on Nekosia Booru [{res.Id}]";
				toolTip.SetToolTip(booruLinkLabel, booruUrl);

				RemoveLinkClickedEventHandler(booruLinkLabel);

				void Handler2(object? _, LinkLabelLinkClickedEventArgs e)
				{
					EnterFullScreenMode(new Uri(booruUrl));
				}

				booruLinkLabel.LinkClicked += Handler2;
				LinkClickedHandlers[booruLinkLabel] = Handler2;

				// Save to the database
				IdsDatabase.SaveImageIdToDatabase(res.Id, res.Image.Original.Url, booruUrl, res.Colors!.Main!, res.Colors!.Palette);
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

		if (sender != null && button != null)
		{
			Cursor = Cursors.Default;
			button.Enabled = true;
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

	private async void FetchNeko_Click(object? sender, EventArgs e)
	{
		await FetchImage("catgirl", sender);
	}


	private async void FetchFoxGirl_Click(object sender, EventArgs e)
	{
		await FetchImage("foxgirl", sender);
	}

	private async void FetchWolfGirl_Click(object sender, EventArgs e)
	{
		await FetchImage("wolf-girl", sender);
	}

	private async void AnimalEars_Click(object sender, EventArgs e)
	{
		await FetchImage("wolf-girl", sender);
	}

	private async void Tail_Click(object sender, EventArgs e)
	{
		await FetchImage("tail", sender);
	}

	private async void TailFromUnderSkirt_Click(object sender, EventArgs e)
	{
		await FetchImage("tail-from-under-skirt", sender);
	}

	private async void TailWithRibbon_Click(object sender, EventArgs e)
	{
		await FetchImage("tail-with-ribbon", sender);
	}

	private async void CutenessIsJustice_Click(object sender, EventArgs e)
	{
		await FetchImage("cuteness-is-justice", sender);
	}

	private async void Uniform_Click(object sender, EventArgs e)
	{
		await FetchImage("uniform", sender);
	}

	private async void Maid_Click(object sender, EventArgs e)
	{
		await FetchImage("maid", sender);
	}

	private async void MaidUniform_Click(object sender, EventArgs e)
	{
		await FetchImage("maid-uniform", sender);
	}

	private async void SailorUniform_Click(object sender, EventArgs e)
	{
		await FetchImage("sailor-uniform", sender);
	}

	private async void Hoodie_Click(object sender, EventArgs e)
	{
		await FetchImage("hoodie", sender);
	}

	private async void Ribbon_Click(object sender, EventArgs e)
	{
		await FetchImage("ribbon", sender);
	}

	private async void YoungGirl_Click(object sender, EventArgs e)
	{
		await FetchImage("young-girl", sender);
	}

	private async void Headphones_Click(object sender, EventArgs e)
	{
		await FetchImage("headphones", sender);
	}

	private async void ThighHighSocks_Click(object sender, EventArgs e)
	{
		await FetchImage("thigh-high-socks", sender);
	}

	private async void KneeHighSocks_Click(object sender, EventArgs e)
	{
		await FetchImage("knee-high-socks", sender);
	}

	private async void Blonde_Click(object sender, EventArgs e)
	{
		await FetchImage("blonde", sender);
	}

	private async void BlackTights_Click(object sender, EventArgs e)
	{
		await FetchImage("black-tights", sender);
	}

	private async void WhiteTights_Click(object sender, EventArgs e)
	{
		await FetchImage("white-tights", sender);
	}

	private async void WhiteHair_Click(object sender, EventArgs e)
	{
		await FetchImage("white-hair", sender);
	}

	private async void LongHair_Click(object sender, EventArgs e)
	{
		await FetchImage("long-hair", sender);
	}

	private async void BlueHair_Click(object sender, EventArgs e)
	{
		await FetchImage("blue-hair", sender);
	}

	private async void BlueEyes_Click(object sender, EventArgs e)
	{
		await FetchImage("blue-eyes", sender);
	}

	private async void PurpleEyes_Click(object sender, EventArgs e)
	{
		await FetchImage("purple-eyes", sender);
	}

	private async void Heterochromia_Click(object sender, EventArgs e)
	{
		await FetchImage("heterochromia", sender);
	}

	private async void Cute_Click(object sender, EventArgs e)
	{
		await FetchImage("cute", sender);
	}

	private async void Girl_Click(object sender, EventArgs e)
	{
		await FetchImage("girl", sender);
	}

	private async void WSitting_Click(object sender, EventArgs e)
	{
		await FetchImage("w-sitting", sender);
	}

	private async void Valentine_Click(object sender, EventArgs e)
	{
		await FetchImage("valentine", sender);
	}

	private async void BlueArchive_Click(object sender, EventArgs e)
	{
		await FetchImage("blue-archive", sender);
	}

	private async void HandsFormingAHeart_Click(object sender, EventArgs e)
	{
		await FetchImage("hands-forming-a-heart", sender);
	}

	private async void VTuber_Click(object sender, EventArgs e)
	{
		await FetchImage("vtuber", sender);
	}

	private async void Wink_Click(object sender, EventArgs e)
	{
		await FetchImage("wink", sender);
	}

	private async void LyingDown_Click(object sender, EventArgs e)
	{
		await FetchImage("lying-down", sender);
	}

	private void AllCatchedImages_Click(object sender, EventArgs e)
	{
		List<(string Id, string ImageUrl, string BooruUrl, string? MainColor, string[]? ColorPalette, DateTime FetchDate)> imageIds = IdsDatabase.GetAllImageIds();

		if (imageIds.Count == 0)
		{
			MessageBox.Show(@"No images found in the database.", @"Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
			return;
		}

		if (!File.Exists(HtmlFilePath))
		{
			MessageBox.Show(@"The file image-list.html was not found.", @"Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
			return;
		}

		string htmlContent = File.ReadAllText(HtmlFilePath);

		List<(string Id, string ImageUrl, string BooruUrl, string MainColor, string[] ColorPalette, DateTime FetchDate)> sortedImages = [];
		sortedImages.AddRange(imageIds.OrderByDescending(image => image.FetchDate)!);

		string imageHtml = sortedImages.Aggregate("", (current, image) =>
		{
			string backgroundGradient = $"linear-gradient(to right bottom, {Utils.HexToRgba(image.ColorPalette[0], 0.92)}, {Utils.HexToRgba(image.ColorPalette[1], 0.92)})";
			string formattedDate = image.FetchDate.ToString(CultureInfo.CurrentCulture);
			return current +
			       $"<div class='image-card' style='border: 1px solid {Utils.HexToRgba(image.MainColor, 0.81)}; background: {backgroundGradient};'>" +
			       $"<img data-src='{image.ImageUrl}' alt='Image {image.Id}' class='lazy-load' title='Catched at {formattedDate}'>" +
			       "<div class='image-footer'>" +
			       $"<a href='{image.ImageUrl}'>View on fullscreen</a> | <a href='{image.BooruUrl}' target='_blank'>View on Booru</a></div>" +
			       "</div>";
		});

		htmlContent = htmlContent.Replace("<!--IMAGES-->", imageHtml);

		File.WriteAllText(TempHtmlFilePath, htmlContent);
		webView21.Source = new Uri(TempHtmlFilePath);
	}

	private async void WebView_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
	{
		rjButton40.Enabled = webView21.CoreWebView2.CanGoBack;
		rjButton41.Enabled = webView21.CoreWebView2.CanGoForward;

		string currentUrl = webView21.Source.ToString();
		string faviconPath = await History.GetFaviconPathAsync(currentUrl);
		if (_history.Any(h => h.Url == currentUrl)) return;

		string title = webView21.CoreWebView2.DocumentTitle;
		_history.Add((currentUrl, title, DateTime.Now));
		HistoryDatabase.SaveHistory(currentUrl, title, faviconPath);
	}

	private void WebViewBack_Click(object sender, EventArgs e)
	{
		if (webView21.CoreWebView2.CanGoBack) webView21.CoreWebView2.GoBack();
	}

	private void WebViewForward_Click(object sender, EventArgs e)
	{
		if (webView21.CoreWebView2.CanGoForward) webView21.CoreWebView2.GoForward();
	}

	private void WebViewReloadPage_Click(object sender, EventArgs e)
	{
		webView21.CoreWebView2.Reload();
	}

	private void History_Click(object sender, EventArgs e)
	{
		History historyForm = Application.OpenForms.OfType<History>().FirstOrDefault() ?? new History { Owner = this };
		if (historyForm.WindowState == FormWindowState.Minimized) historyForm.WindowState = FormWindowState.Normal;
		historyForm.BringToFront();
		historyForm.Show();
	}

	public void NavigateToUrl(string url)
	{
		webView21.Source = new Uri(url);
	}
}
