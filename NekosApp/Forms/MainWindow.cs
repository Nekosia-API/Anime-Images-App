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
	private static readonly Dictionary<Label, EventHandler?> DoubleClickHandlers = [];
	private static readonly string HtmlFilePath = Path.Combine(Application.StartupPath, "assets", "www", "image-list.html");
	private static readonly string TempHtmlFilePath = Path.Combine(Path.GetTempPath(), "nekosia_images-preview.html");
	private static readonly string[] InternalDomains = ["api.nekosia.cat", "127.0.0.1"];

	private readonly List<(string Url, string Title, DateTime Date)> _history = [];
	private Button _backFullScreenButton = null!;
	private Button _closeFullScreenButton = null!;
	private Button _forwardFullScreenButton = null!;
	private Panel _fullScreenPanel = null!;
	private WebView2 _fullScreenWebView = null!;
	private Button _refreshFullScreenButton = null!;
	private List<RjButton>? _rjButtons;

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

		_ = InitializeAsync();

		_rjButtons = Controls.OfType<RjButton>().Where(b => b.Name.StartsWith("rjButton")).ToList();
		Text += $" v{Program.AppVersion}";
	}

	private static string GenerateUrl(string? type)
	{
		var (sessionType, compressedImages) = Settings.ReadConfigSettings();
		string? query = null;

		switch (sessionType)
		{
			case 1:
			{
				Sessions.Initialize();
				if (!string.IsNullOrEmpty(Sessions._sessionId)) query = $"session=id&id={Sessions._sessionId}";
				break;
			}
			case 2:
				query = "session=ip";
				break;
		}

		var url = $"https://api.nekosia.cat/api/v1/images/{type}";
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
			settings.UserAgent += $" AnimeImages/{Program.AppVersion}";
			settings.AreDevToolsEnabled = false;
			settings.IsStatusBarEnabled = false;
			settings.AreHostObjectsAllowed = false;
			settings.IsPasswordAutosaveEnabled = false;
			webView21.CoreWebView2.NavigationCompleted += WebView_NavigationCompleted;
		}
		catch (Exception ex)
		{
			MessageBox.Show($"Failed to initialize WebView2: {ex.Message}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private void InitializeFullScreenWebView()
	{
		_fullScreenPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black, Visible = false };
		_fullScreenWebView = new WebView2 { Dock = DockStyle.Fill };

		var buttonStyle = new { Size = new Size(32, 32), Font = new Font("Segoe UI", 8F), ForeColor = Color.Black, BackColor = Color.White, FlatStyle = FlatStyle.Flat, TabStop = false, Cursor = Cursors.Hand };

		_closeFullScreenButton = new Button { Text = "╳", Size = buttonStyle.Size, Font = buttonStyle.Font, ForeColor = buttonStyle.ForeColor, BackColor = buttonStyle.BackColor, FlatStyle = buttonStyle.FlatStyle, TabStop = buttonStyle.TabStop, Cursor = buttonStyle.Cursor };
		_backFullScreenButton = new Button { Text = "❮", Size = buttonStyle.Size, Font = buttonStyle.Font, ForeColor = buttonStyle.ForeColor, BackColor = buttonStyle.BackColor, FlatStyle = buttonStyle.FlatStyle, TabStop = buttonStyle.TabStop, Cursor = buttonStyle.Cursor };
		_refreshFullScreenButton = new Button { Text = "↺", Size = buttonStyle.Size, Font = buttonStyle.Font, ForeColor = buttonStyle.ForeColor, BackColor = buttonStyle.BackColor, FlatStyle = buttonStyle.FlatStyle, TabStop = buttonStyle.TabStop, Cursor = buttonStyle.Cursor };
		_forwardFullScreenButton = new Button { Text = "❯", Size = buttonStyle.Size, Font = buttonStyle.Font, ForeColor = buttonStyle.ForeColor, BackColor = buttonStyle.BackColor, FlatStyle = buttonStyle.FlatStyle, TabStop = buttonStyle.TabStop, Cursor = buttonStyle.Cursor };

		_closeFullScreenButton.FlatAppearance.BorderSize = 0;
		_backFullScreenButton.FlatAppearance.BorderSize = 0;
		_refreshFullScreenButton.FlatAppearance.BorderSize = 0;
		_forwardFullScreenButton.FlatAppearance.BorderSize = 0;

		_closeFullScreenButton.Click += (_, _) =>
		{
			_fullScreenPanel.Visible = false;
			Text = $"Nekosia API v{Program.AppVersion}";
		};
		_backFullScreenButton.Click += (_, _) => _fullScreenWebView.CoreWebView2?.GoBack();
		_refreshFullScreenButton.Click += (_, _) => _fullScreenWebView.CoreWebView2?.Reload();
		_forwardFullScreenButton.Click += (_, _) => _fullScreenWebView.CoreWebView2?.GoForward();

		_fullScreenPanel.Controls.Add(_fullScreenWebView);
		_fullScreenPanel.Controls.Add(_closeFullScreenButton);
		_fullScreenPanel.Controls.Add(_backFullScreenButton);
		_fullScreenPanel.Controls.Add(_refreshFullScreenButton);
		_fullScreenPanel.Controls.Add(_forwardFullScreenButton);
		Controls.Add(_fullScreenPanel);

		_fullScreenPanel.Resize += PositionFullScreenButtons;
		PositionFullScreenButtons(null, EventArgs.Empty);

		_closeFullScreenButton.BringToFront();
		_backFullScreenButton.BringToFront();
		_refreshFullScreenButton.BringToFront();
		_forwardFullScreenButton.BringToFront();
	}

	private void PositionFullScreenButtons(object? sender, EventArgs e)
	{
		const int margin = 10;
		const int buttonSpacing = 5;
		var panelWidth = _fullScreenPanel.Width;

		_closeFullScreenButton.Location = new Point(panelWidth - _closeFullScreenButton.Width - margin, margin);
		_forwardFullScreenButton.Location = new Point(_closeFullScreenButton.Left - _forwardFullScreenButton.Width - buttonSpacing, margin);
		_refreshFullScreenButton.Location = new Point(_forwardFullScreenButton.Left - _refreshFullScreenButton.Width - buttonSpacing, margin);
		_backFullScreenButton.Location = new Point(_refreshFullScreenButton.Left - _backFullScreenButton.Width - buttonSpacing, margin);
	}

	private static void RemoveLinkClickedEventHandler(LinkLabel label)
	{
		if (!LinkClickedHandlers.TryGetValue(label, out LinkLabelLinkClickedEventHandler? handler)) return;
		label.LinkClicked -= handler;
		LinkClickedHandlers.Remove(label);
	}

	private static void RemoveDoubleClickEventHandler(Label label)
	{
		if (!DoubleClickHandlers.TryGetValue(label, out EventHandler? handler)) return;
		label.DoubleClick -= handler;
		DoubleClickHandlers.Remove(label);
	}

	private static void UpdateDoubleClickHandler(Label label, Action action)
	{
		RemoveDoubleClickEventHandler(label);
		EventHandler handler = (_, _) => action();
		label.DoubleClick += handler;
		DoubleClickHandlers[label] = handler;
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

	private static bool IsImageUrl(string url)
	{
		if (string.IsNullOrEmpty(url)) return false;
		var imageExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp" };
		return imageExtensions.Any(ext => url.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
	}

	private static bool ShouldOpenInFullscreen(string url)
	{
		if (string.IsNullOrEmpty(url)) return false;
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)) return false;

		if (uri.IsFile && url.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
			return true;

		if (IsImageUrl(url)) return false;

		if (InternalDomains.Any(domain => uri.Host.Equals(domain, StringComparison.OrdinalIgnoreCase)))
			return false;

		return true;
	}

	private async Task NavigateToUrlInternal(string url, bool forceFullscreen = false)
	{
		if (ShouldOpenInFullscreen(url) || forceFullscreen)
		{
			if (_fullScreenWebView.CoreWebView2 == null)
			{
				await InitializeWebView(_fullScreenWebView);
				if (_fullScreenWebView.CoreWebView2 != null)
					_fullScreenWebView.CoreWebView2.NavigationCompleted += FullScreenWebView_NavigationCompleted;
			}

			_fullScreenWebView.Source = new Uri(url);
			_fullScreenPanel.BringToFront();
			_fullScreenPanel.Visible = true;
		}
		else
		{
			webView21.Source = new Uri(url);
		}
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
			var json = await response.Content.ReadAsStringAsync();
			var res = JsonConvert.DeserializeObject<NekosiaResponse>(json);

			if (res?.Image?.Original?.Url is null || res.Id is null || res.Colors?.Palette is null || res.Colors.Main is null)
			{
				MessageBox.Show("No image data received from the API.", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}

			_currentImageUrl = res.Image.Original.Url;
			webView21.Source = new Uri(_currentImageUrl);

			Color mainColor = ColorTranslator.FromHtml(res.Colors.Main!);
			Color textColor = 0.299 * mainColor.R + 0.587 * mainColor.G + 0.114 * mainColor.B > 128 ? Color.Black : Color.White;
			if (_rjButtons != null)
				foreach (RjButton btnRj in _rjButtons)
				{
					btnRj.BackgroundColor = mainColor;
					btnRj.ForeColor = textColor;
				}

			Color labelColor = LightenColor(mainColor, 0.85);
			label1.ForeColor = label2.ForeColor = label4.ForeColor = labelColor;

			animeTitleLabel.Text = res.Anime?.Title ?? "—";
			characterNameLabel.Text = res.Anime?.Character ?? "—";
			categoryLabel.Text = res.Category?.ToUpper() ?? "—";

			tagsLabel.Text = res.Tags?.Length > 0 ? string.Join(", ", res.Tags) : "—";
			toolTip1.SetToolTip(tagsLabel, tagsLabel.Text);

			copyrightLabel.Text = res.Attribution?.Copyright ?? "Nekosia API claims no rights.";
			toolTip1.SetToolTip(copyrightLabel, res.Id);
			UpdateDoubleClickHandler(copyrightLabel, () => Clipboard.SetText(res.Id));

			SetLinkWithTooltip(sourceLinkLabel, res.Source?.Url, "N/A", toolTip1, async () => await NavigateToUrlInternal(res.Source!.Url!));

			var booruUrl = $"https://nekosia.cat/booru/tags/{res.Category}/{res.Id}";
			booruLinkLabel.Text = "View in Nekosia Booru (recommended)";
			toolTip1.SetToolTip(booruLinkLabel, $"If you want to add images to folders, comment on them, etc., register with the Nekosia service. Image ID: {res.Id}");

			UpdateLinkHandler(booruLinkLabel, async void () =>
			{
				try
				{
					await NavigateToUrlInternal(booruUrl, true);
				}
				catch (Exception ex)
				{
					MessageBox.Show($"Error navigating to URL: {ex.Message}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
				}
			});

			IdsDatabase.SaveImageIdToDatabase(res.Id, res.Image.Original.Url, booruUrl, res.Colors.Main!, res.Colors.Palette);
		}
		catch (HttpRequestException ex)
		{
			MessageBox.Show($"Error fetching image: {ex.Message}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
		catch (Exception ex)
		{
			MessageBox.Show($"Unexpected error: {ex.Message}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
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

	private static void SetLinkWithTooltip(LinkLabel label, string? url, string fallback, ToolTip tooltip, Func<Task> onClickAsync)
	{
		label.Text = string.IsNullOrEmpty(url) ? fallback : url.StartsWith("https://") ? url[8..] : url.StartsWith("http://") ? url[7..] : url;
		if (!string.IsNullOrEmpty(url)) tooltip.SetToolTip(label, url);

		UpdateLinkHandler(label, async void () =>
		{
			try
			{
				await onClickAsync();
			}
			catch (Exception ex)
			{
				MessageBox.Show($"Error executing action: {ex.Message}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
			}
		});
	}

	private async void FetchImageButton_Click(object? sender, EventArgs e)
	{
		try
		{
			var tag = (sender as Button)?.Tag?.ToString();
			if (string.IsNullOrEmpty(tag))
			{
				MessageBox.Show("Missing tag, please report this issue.", Resources.Failed, MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}

			await FetchImage(tag, sender);
		}
		catch (Exception ex)
		{
			MessageBox.Show($"Error fetching image: {ex.Message}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private async void AllRetrievedImages_Click(object sender, EventArgs e)
	{
		try
		{
			List<(string Id, string ImageUrl, string BooruUrl, string MainColor, string[] ColorPalette, DateTime FetchDate)> imageIds = IdsDatabase.GetAllImageIds();
			if (imageIds.Count == 0)
			{
				MessageBox.Show("No images found in the database.", Resources.Information, MessageBoxButtons.OK, MessageBoxIcon.Information);
				return;
			}

			if (!File.Exists(HtmlFilePath))
			{
				MessageBox.Show("The file image-list.html was not found.", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}

			var htmlContent = await File.ReadAllTextAsync(HtmlFilePath);
			IOrderedEnumerable<(string Id, string ImageUrl, string BooruUrl, string MainColor, string[] ColorPalette, DateTime FetchDate)> sortedImages = imageIds.OrderByDescending(image => image.FetchDate);
			var imageHtml = string.Join(string.Empty, sortedImages.Select(image =>
			{
				var gradient = $"linear-gradient(to right bottom, {Utils.HexToRgba(image.ColorPalette[0], 0.92)}, {Utils.HexToRgba(image.ColorPalette[1], 0.92)})";
				var date = image.FetchDate.ToString(CultureInfo.CurrentCulture);
				return $"<div class='image-card' style='border: 1px solid {Utils.HexToRgba(image.MainColor, 0.81)}; background: {gradient};'>" +
				       $"<img data-src='{image.ImageUrl}' alt='Image {image.Id}' class='lazy-load' title='{date}'>" +
				       "<div class='image-footer'>" +
				       $"<a href='{image.ImageUrl}'>View on fullscreen</a> | <a href='{image.BooruUrl}'>View on Booru</a></div></div>";
			}));

			htmlContent = htmlContent.Replace("<!--IMAGES-->", imageHtml);
			await File.WriteAllTextAsync(TempHtmlFilePath, htmlContent);
			await NavigateToUrlInternal(TempHtmlFilePath);
		}
		catch (Exception ex)
		{
			MessageBox.Show($"Error loading image history: {ex.Message}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private async void WebView_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
	{
		try
		{
			rjButton40.Enabled = webView21.CoreWebView2.CanGoBack;
			rjButton41.Enabled = webView21.CoreWebView2.CanGoForward;

			var currentUrl = webView21.Source.ToString();
			if (_history.Any(h => h.Url == currentUrl)) return;
			var title = webView21.CoreWebView2.DocumentTitle;
			var faviconPath = await History.GetFaviconPathAsync(currentUrl);
			_history.Add((currentUrl, title, DateTime.Now));
			HistoryDatabase.SaveHistory(currentUrl, title, faviconPath);
		}
		catch (Exception ex)
		{
			MessageBox.Show($"Error handling navigation: {ex.Message}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private void FullScreenWebView_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
	{
		_backFullScreenButton.Enabled = _fullScreenWebView.CoreWebView2.CanGoBack;
		_forwardFullScreenButton.Enabled = _fullScreenWebView.CoreWebView2.CanGoForward;

		var title = _fullScreenWebView.CoreWebView2.DocumentTitle;
		if (!string.IsNullOrEmpty(title))
			Text = $"Nekosia API v{Program.AppVersion} - {title}";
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

	internal async void NavigateToUrl(string url)
	{
		try
		{
			await NavigateToUrlInternal(url);
		}
		catch (Exception ex)
		{
			MessageBox.Show($"Error navigating to URL: {ex.Message}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private async Task InitializeAsync()
	{
		try
		{
			await InitializeWebView(webView21);
			await FetchImage("catgirl", null);
		}
		catch (Exception ex)
		{
			MessageBox.Show($"Error during startup: {ex.Message}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}
}
