using System.Globalization;
using AnimeImages.Database;
using AnimeImages.Properties;
using AnimeImages.Scripts;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;

namespace AnimeImages.Forms;

internal partial class MainWindow : Form
{
	private static string? _currentImageUrl;
	private static readonly Dictionary<LinkLabel, LinkLabelLinkClickedEventHandler?> LinkClickedHandlers = [];
	private static readonly string HtmlFilePath = Path.Combine(Application.StartupPath, "assets", "www", "image-list.html");
	private static readonly string TempHtmlFilePath = Path.Combine(Path.GetTempPath(), "nekosia_images-preview.html");

	private readonly List<(string Url, string Title, DateTime Date)> _history = [];
	private Button _closeFullScreenButton = null!;
	private Panel _fullScreenPanel = null!;
	private WebView2 _fullScreenWebView = null!;

	internal MainWindow()
	{
		InitializeComponent();
		InitializeFullScreenWebView();
	}

	private void MainWindow_Load(object? sender, EventArgs e)
	{
		Sessions.Initialize();
		IdsDatabase.Initialize();
		HistoryDatabase.Initialize();
		Settings.SetDefaultSettings();

		_ = InitializeWebView(webView21);
		_ = FetchImage("catgirl", null);

		Text += $" v{Program.AppFileVersion}";
	}

	private static string GenerateUrl(string? type)
	{
		var (sessionType, compressedImages) = Settings.ReadConfigSettings();
		string? query = sessionType switch
		{
			1 => $"session=id&id={Sessions._sessionId}",
			2 => "session=ip",
			_ => null
		};
		string url = $"https://api.nekosia.cat/api/v1/images/{type}";
		if (!string.IsNullOrEmpty(query)) url += $"?{query}";
		if (compressedImages) url += (query is null ? "?" : "&") + "compressed=true";
		return url;
	}

	private async Task InitializeWebView(WebView2 webView)
	{
		try
		{
			await webView.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(null, Program.AppData, new CoreWebView2EnvironmentOptions()));
			CoreWebView2Settings? settings = webView.CoreWebView2.Settings;
			settings.UserAgent += $" AnimeImages/{Program.AppFileVersion}";
			settings.AreDevToolsEnabled = false;
			settings.IsStatusBarEnabled = false;
			settings.AreHostObjectsAllowed = false;
			settings.IsPasswordAutosaveEnabled = false;
			webView21.CoreWebView2.NavigationCompleted += WebView_NavigationCompleted;
		}
		catch (Exception ex)
		{
			MessageBox.Show(string.Format(Resources.MainWindow_InitializeWebView_Failed_to_initialize_WebView2_, ex.Message), Resources.MainWindow_InitializeWebView_Initialization_Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private void InitializeFullScreenWebView()
	{
		_fullScreenPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black, Visible = false };
		_fullScreenWebView = new WebView2 { Dock = DockStyle.Fill };
		_closeFullScreenButton = new Button
		{
			Text = "╳",
			ForeColor = Color.Black,
			BackColor = Color.White,
			FlatStyle = FlatStyle.Flat,
			Size = new Size(32, 32),
			Font = new Font("Segoe UI", 8F),
			TabStop = false,
			Cursor = Cursors.Hand
		};
		_closeFullScreenButton.FlatAppearance.BorderSize = 0;
		_closeFullScreenButton.Click += (_, _) => _fullScreenPanel.Visible = false;
		_fullScreenPanel.Controls.Add(_fullScreenWebView);
		_fullScreenPanel.Controls.Add(_closeFullScreenButton);
		Controls.Add(_fullScreenPanel);
		_fullScreenPanel.Resize += (_, _) => _closeFullScreenButton.Location = new Point(_fullScreenPanel.Width - _closeFullScreenButton.Width - 20, 10);
		_closeFullScreenButton.Location = new Point(_fullScreenPanel.Width - _closeFullScreenButton.Width - 20, 10);
		_closeFullScreenButton.BringToFront();
	}

	private static void RemoveLinkClickedEventHandler(LinkLabel label)
	{
		if (!LinkClickedHandlers.TryGetValue(label, out LinkLabelLinkClickedEventHandler? handler)) return;
		label.LinkClicked -= handler;
		LinkClickedHandlers.Remove(label);
	}

	private static Color LightenColor(Color color, double factor)
	{
		return Color.FromArgb(
			color.A,
			color.R + (int)((255 - color.R) * factor),
			color.G + (int)((255 - color.G) * factor),
			color.B + (int)((255 - color.B) * factor));
	}

	private static void UpdateLinkHandler(LinkLabel label, Action action)
	{
		RemoveLinkClickedEventHandler(label);
		LinkLabelLinkClickedEventHandler handler = (_, _) => action();
		label.LinkClicked += handler;
		LinkClickedHandlers[label] = handler;
	}

	private async Task FetchImage(string? type, object? sender)
	{
		if (sender is Button btn1)
		{
			btn1.Enabled = false;
			Cursor = Cursors.AppStarting;
		}

		try
		{
			HttpResponseMessage response = await Program.NekoHttpClient.GetAsync(GenerateUrl(type));
			response.EnsureSuccessStatusCode();
			string json = await response.Content.ReadAsStringAsync();
			NekosiaResponse? res = JsonConvert.DeserializeObject<NekosiaResponse>(json);

			if (res?.Image?.Original?.Url is null || res.Id is null || res.Colors?.Palette is null)
			{
				MessageBox.Show(Resources.MainWindow_FetchImage_No_image_data_received_from_the_API_, Resources.MainWindow_FetchImage_Image_Fetch_Error, MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}

			_currentImageUrl = res.Image.Original.Url;
			webView21.Source = new Uri(_currentImageUrl);

			ToolTip tooltip = new();
			Color mainColor = ColorTranslator.FromHtml(res.Colors.Main!);
			Color textColor = 0.299 * mainColor.R + 0.587 * mainColor.G + 0.114 * mainColor.B > 128 ? Color.Black : Color.White;

			foreach (RjButton btnRj in Controls.OfType<RjButton>().Where(b => b.Name.StartsWith("rjButton")))
			{
				btnRj.BackgroundColor = mainColor;
				btnRj.ForeColor = textColor;
			}

			Color labelColor = LightenColor(mainColor, 0.85);
			label1.ForeColor = label2.ForeColor = label4.ForeColor = labelColor;

			animeTitleLabel.Text = res.Anime?.Title ?? "Unknown";
			characterNameLabel.Text = res.Anime?.Character ?? "Unknown";
			categoryLabel.Text = res.Category?.ToUpper() ?? "Unknown";

			tagsLabel.Text = res.Tags?.Length > 0 ? string.Join(", ", res.Tags) : "No tags";
			tooltip.SetToolTip(tagsLabel, tagsLabel.Text);

			copyrightLabel.Text = res.Attribution?.Copyright ?? "Missing data";
			toolTip1.SetToolTip(copyrightLabel, res.Id);
			copyrightLabel.DoubleClick += (_, _) => Clipboard.SetText(res.Id);

			SetLinkWithTooltip(sourceLinkLabel, res.Source?.Url, "N/A", tooltip, () => webView21.Source = new Uri(res.Source!.Url!));

			string booruUrl = $"https://nekosia.cat/booru/tags/{res.Category}/{res.Id}";
			booruLinkLabel.Text = string.Format(Resources.MainWindow_FetchImage_View_on_Nekosia_Booru___0__, res.Id);
			tooltip.SetToolTip(booruLinkLabel, booruUrl);

			UpdateLinkHandler(booruLinkLabel, async void () =>
			{
				if (_fullScreenWebView.CoreWebView2 == null)
					await InitializeWebView(_fullScreenWebView);

				_fullScreenWebView.Source = new Uri(booruUrl);
				_fullScreenPanel.BringToFront();
				_fullScreenPanel.Visible = true;
			});

			IdsDatabase.SaveImageIdToDatabase(res.Id, res.Image.Original.Url, booruUrl, res.Colors.Main!, res.Colors.Palette);
		}
		catch (HttpRequestException ex)
		{
			MessageBox.Show(string.Format(Resources.MainWindow_FetchImage_Error_fetching_image_, ex.Message), Resources.MainWindow_FetchImage_Network_Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
		catch (Exception ex)
		{
			MessageBox.Show(string.Format(Resources.MainWindow_FetchImage_Unexpected_error_, ex.Message), Resources.MainWindow_FetchImage_Unexpected_Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
		finally
		{
			if (sender is Button btn2)
			{
				Cursor = Cursors.Default;
				btn2.Enabled = true;
			}
		}
	}

	private static void SetLinkWithTooltip(LinkLabel label, string? url, string fallback, ToolTip tooltip, Action onClick)
	{
		label.Text = string.IsNullOrEmpty(url) ? fallback : url.Replace("http://", "").Replace("https://", "");
		tooltip.SetToolTip(label, url);
		UpdateLinkHandler(label, onClick);
	}

	private async void FetchImageButton_Click(object? sender, EventArgs e)
	{
		string? tag = (sender as Button)?.Tag?.ToString();
		if (string.IsNullOrEmpty(tag))
		{
			MessageBox.Show(Resources.MainWindow_FetchImageButton_Click_Missing_tag__please_report_this_issue_, Resources.Failed, MessageBoxButtons.OK, MessageBoxIcon.Warning);
			return;
		}

		await FetchImage(tag, sender);
	}

	private void AllRetrievedImages_Click(object sender, EventArgs e)
	{
		List<(string Id, string ImageUrl, string BooruUrl, string MainColor, string[] ColorPalette, DateTime FetchDate)> imageIds = IdsDatabase.GetAllImageIds();
		if (imageIds.Count == 0)
		{
			MessageBox.Show(Resources.MainWindow_AllRetrievedImages_Click_No_images_found_in_the_database_, Resources.Information, MessageBoxButtons.OK, MessageBoxIcon.Information);
			return;
		}

		if (!File.Exists(HtmlFilePath))
		{
			MessageBox.Show(Resources.MainWindow_AllRetrievedImages_Click_The_file_image_list_html_was_not_found_, Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
			return;
		}

		string htmlContent = File.ReadAllText(HtmlFilePath);
		IOrderedEnumerable<(string Id, string ImageUrl, string BooruUrl, string MainColor, string[] ColorPalette, DateTime FetchDate)> sortedImages = imageIds.OrderByDescending(image => image.FetchDate);
		string imageHtml = string.Join(string.Empty, sortedImages.Select(image =>
		{
			string gradient = $"linear-gradient(to right bottom, {Utils.HexToRgba(image.ColorPalette[0], 0.92)}, {Utils.HexToRgba(image.ColorPalette[1], 0.92)})";
			string date = image.FetchDate.ToString(CultureInfo.CurrentCulture);
			return $"<div class='image-card' style='border: 1px solid {Utils.HexToRgba(image.MainColor, 0.81)}; background: {gradient};'>" +
			       $"<img data-src='{image.ImageUrl}' alt='Image {image.Id}' class='lazy-load' title='{date}'>" +
			       "<div class='image-footer'>" +
			       $"<a href='{image.ImageUrl}'>View on fullscreen</a> | <a href='{image.BooruUrl}'>View on Booru</a></div></div>";
		}));

		htmlContent = htmlContent.Replace("<!--IMAGES-->", imageHtml);
		File.WriteAllText(TempHtmlFilePath, htmlContent);
		webView21.Source = new Uri(TempHtmlFilePath);
	}

	private async void WebView_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
	{
		rjButton40.Enabled = webView21.CoreWebView2.CanGoBack;
		rjButton41.Enabled = webView21.CoreWebView2.CanGoForward;

		string currentUrl = webView21.Source.ToString();
		if (_history.Any(h => h.Url == currentUrl)) return;
		string? title = webView21.CoreWebView2.DocumentTitle;
		string faviconPath = await History.GetFaviconPathAsync(currentUrl);
		_history.Add((currentUrl, title, DateTime.Now));
		HistoryDatabase.SaveHistory(currentUrl, title, faviconPath);
	}

	private void WebViewBack_Click(object sender, EventArgs e)
	{
		webView21.CoreWebView2.GoBack();
	}

	private void WebViewForward_Click(object sender, EventArgs e)
	{
		webView21.CoreWebView2.GoForward();
	}

	private void WebViewReloadPage_Click(object sender, EventArgs e)
	{
		webView21.CoreWebView2.Reload();
	}

	private void Settings_Click(object sender, EventArgs e)
	{
		new Settings(webView21).ShowDialog();
	}

	private void History_Click(object sender, EventArgs e)
	{
		History historyForm = Application.OpenForms.OfType<History>().FirstOrDefault() ?? new History { Owner = this };
		if (historyForm.WindowState == FormWindowState.Minimized) historyForm.WindowState = FormWindowState.Normal;
		historyForm.BringToFront();
		historyForm.Show();
	}

	internal void NavigateToUrl(string url)
	{
		webView21.Source = new Uri(url);
	}
}
