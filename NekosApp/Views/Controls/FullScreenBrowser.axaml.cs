using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using AnimeImages.Core;
using AnimeImages.Data.Repositories;
using AnimeImages.Helpers;
using AnimeImages.Services;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Microsoft.Web.WebView2.Core;

namespace AnimeImages.Views.Controls;

public partial class FullScreenBrowser : UserControl
{
	private readonly List<(CoreWebView2DevToolsProtocolEventReceiver Receiver, EventHandler<CoreWebView2DevToolsProtocolEventReceivedEventArgs> Handler)> _receivers = [];
	private readonly HashSet<string> _requests = [];
	private bool _loading;
	private string? _pending;
	private int _total;

	public FullScreenBrowser()
	{
		InitializeComponent();
		Web.BrowserReady += OnBrowserReady;
		Web.NavigationStarting += OnNavigationStarting;
		Web.NavigationCompleted += OnNavigationCompleted;
		Web.NewWindowRequested += (_, uri) => Navigate(uri.AbsoluteUri);
		Address.GotFocus += (_, _) => addressBarBorder.Classes.Set("focused", true);
		Address.LostFocus += (_, _) => addressBarBorder.Classes.Set("focused", false);
		Web.BrowserKeyDown += (_, e) => HandleKey(e);
		KeyDown += (_, e) => HandleKey(e);
		DetachedFromVisualTree += (_, _) => DetachReceivers();
	}

	public BrowserHost Host => Web;
	public event EventHandler? CloseRequested;

	public async void Navigate(string url)
	{
		_pending = url;
		try
		{
			await Web.Ready.WaitAsync(TimeSpan.FromSeconds(30));
			if (_pending == url) Web.Navigate(url);
		}
		catch (Exception ex)
		{
			Program.Logger.Error(ex, "Browser navigation failed");
			NotificationWindow.Show("Browser Error", ex.Message, NotificationWindow.NotificationType.Error);
		}
	}

	private void OnNavigationStarting(object? sender, WebViewNavigationStartingEventArgs e)
	{
		if (e.Request is not { } uri) return;
		if (uri.Scheme is not ("https" or "http" or "file" or "about"))
		{
			e.Cancel = true;
			return;
		}

		_loading = true;
		_requests.Clear();
		_total = 0;
		Progress.IsVisible = true;
		Progress.Width = addressBarBorder.Bounds.Width * 0.1;
		Address.Text = uri.AbsoluteUri;
		ReloadIcon.Data = ResourceGeometry("IconStop");
		ReloadIcon.Classes.Set("filled", true);
		AutomationProperties.SetName(Reload, "Stop");
		securityPopup.IsOpen = false;
	}

	private async void OnBrowserReady(object? sender, EventArgs e)
	{
		try
		{
			_receivers.Clear();
			_requests.Clear();
			if (!Web.HasWebView2) return;
			CoreWebView2 core = Web.WebView2!;
			core.HistoryChanged += (_, _) => UpdateNavigation();
			Subscribe(core, "Network.requestWillBeSent", (_, args) =>
			{
				if (!_loading) return;
				using var json = JsonDocument.Parse(args.ParameterObjectAsJson);
				if (json.RootElement.TryGetProperty("requestId", out JsonElement id) && _requests.Add(id.GetString()!)) _total++;
				UpdateProgress();
			});
			foreach (string name in new[] { "Network.loadingFinished", "Network.loadingFailed" })
			{
				Subscribe(core, name, (_, args) =>
				{
					if (!_loading) return;
					using var json = JsonDocument.Parse(args.ParameterObjectAsJson);
					if (json.RootElement.TryGetProperty("requestId", out JsonElement id)) _requests.Remove(id.GetString()!);
					UpdateProgress();
				});
			}

			await core.CallDevToolsProtocolMethodAsync("Network.enable", "{}");
		}
		catch (Exception ex)
		{
			Program.Logger.Warn(ex, "Browser monitoring initialization failed");
		}
	}

	[SupportedOSPlatform("windows")]
	private void Subscribe(CoreWebView2 core, string name, EventHandler<CoreWebView2DevToolsProtocolEventReceivedEventArgs> handler)
	{
		CoreWebView2DevToolsProtocolEventReceiver receiver = core.GetDevToolsProtocolEventReceiver(name);
		receiver.DevToolsProtocolEventReceived += handler;
		_receivers.Add((receiver, handler));
	}

	private void DetachReceivers()
	{
		if (!OperatingSystem.IsWindows()) return;
		foreach ((CoreWebView2DevToolsProtocolEventReceiver receiver, EventHandler<CoreWebView2DevToolsProtocolEventReceivedEventArgs> handler) in _receivers) receiver.DevToolsProtocolEventReceived -= handler;
		_receivers.Clear();
	}

	private void UpdateProgress()
	{
		Progress.Width = addressBarBorder.Bounds.Width *
		                 (_total == 0 ? 0.1 : Math.Clamp(1.0 * (_total - _requests.Count) / _total, 0.1, 0.95));
	}

	private void UpdateNavigation()
	{
		Back.IsEnabled = Web.CanGoBack;
		Forward.IsEnabled = Web.CanGoForward;
	}

	private async void OnNavigationCompleted(object? sender, BrowserNavigationResult e)
	{
		_loading = false;
		Progress.IsVisible = false;
		ReloadIcon.Data = ResourceGeometry("IconRefresh");
		ReloadIcon.Classes.Set("filled", false);
		AutomationProperties.SetName(Reload, "Reload");
		UpdateNavigation();
		try
		{
			string url = Web.Source;
			Address.Text = url;
			if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)) UpdateSecurityDisplay(uri);
			if (!e.IsSuccess)
			{
				if (!e.IsCanceled) Program.Logger.Warn("Page navigation failed: {Status}", e.Status);
				return;
			}

			if (url == "about:blank") return;
			string title = await Web.GetTitleAsync();
			if (TopLevel.GetTopLevel(this) is Window window) window.Title = $"Nekosia App v{Program.AppVersion} - {title}";
			long id = await Task.Run(() => BrowserHistoryRepository.AddVisit(url, title));
			await LoadFaviconAsync(url, id);
		}
		catch (Exception ex)
		{
			Program.Logger.Error(ex, "Browser history update failed");
		}
	}

	private void HandleKey(KeyEventArgs e)
	{
		switch (e.Key)
		{
			case Key.Escape:
				DismissOrClose();
				e.Handled = true;
				break;
			case Key.F5:
				Web.Reload();
				e.Handled = true;
				break;
			case Key.Left when e.KeyModifiers.HasFlag(KeyModifiers.Alt):
				Back_Click(this, new RoutedEventArgs());
				e.Handled = true;
				break;
			case Key.Right when e.KeyModifiers.HasFlag(KeyModifiers.Alt):
				Forward_Click(this, new RoutedEventArgs());
				e.Handled = true;
				break;
			case Key.F12 when ConfigHelper.GetSetting("EnableDevTools", "False") == "True":
				Web.OpenDevTools();
				e.Handled = true;
				break;
		}
	}

	private async void DismissOrClose()
	{
		try
		{
			if (NekosiaService.IsCollectionPage(Web.Source) &&
			    await Web.ExecuteScriptAsync("String(window.dismissPreview?.() === true)") == "true") return;
		}
		catch (Exception ex)
		{
			Program.Logger.Warn(ex, "Unable to close the collection preview");
		}

		CloseRequested?.Invoke(this, EventArgs.Empty);
	}

	private void Back_Click(object? sender, RoutedEventArgs e)
	{
		Web.GoBack();
	}

	private void Forward_Click(object? sender, RoutedEventArgs e)
	{
		Web.GoForward();
	}

	private void Reload_Click(object? sender, RoutedEventArgs e)
	{
		if (_loading) Web.Stop();
		else Web.Reload();
	}

	private void Home_Click(object? sender, RoutedEventArgs e)
	{
		Navigate(new Uri(Program.WelcomePage).AbsoluteUri);
	}

	private void SiteHome_Click(object? sender, RoutedEventArgs e)
	{
		if (Uri.TryCreate(Web.Source, UriKind.Absolute, out Uri? uri) && uri.Scheme is "https" or "http")
			Navigate(uri.GetLeftPart(UriPartial.Authority));
		else Home_Click(sender, e);
	}

	private void Close_Click(object? sender, RoutedEventArgs e)
	{
		CloseRequested?.Invoke(this, EventArgs.Empty);
	}

	private async void Copy_Click(object? sender, RoutedEventArgs e)
	{
		try
		{
			if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard) await clipboard.SetTextAsync(Web.Source);
		}
		catch (Exception ex)
		{
			Program.Logger.Warn(ex, "Unable to copy browser address");
		}
	}

	private async void Security_Click(object? sender, RoutedEventArgs e)
	{
		if (!Web.IsReady) return;
		securityPopup.IsOpen = !securityPopup.IsOpen;
		if (!securityPopup.IsOpen) return;
		try
		{
			var uri = new Uri(Web.Source);
			UpdateSecurityDisplay(uri);
			if (uri.Scheme != "https") return;
			if (!Web.HasWebView2)
			{
				panelCertDetails.ItemsSource = new[] { new CertificateDetail("Note", "Certificate details are available only on Windows") };
				return;
			}

			CoreWebView2 core = Web.WebView2!;
			panelCertDetails.ItemsSource = null;
			string result = await core.CallDevToolsProtocolMethodAsync("Network.getCertificate", JsonSerializer.Serialize(new { origin = uri.GetLeftPart(UriPartial.Authority) }));
			using var json = JsonDocument.Parse(result);
			JsonElement certificates = json.RootElement.GetProperty("tableNames");
			if (certificates.GetArrayLength() == 0) throw new InvalidOperationException("The browser did not return a certificate.");
			using X509Certificate2 cert = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(certificates[0].GetString()!));
			if (core.Source == uri.AbsoluteUri) panelCertDetails.ItemsSource = CertificateInspector.Describe(cert, uri.Host);
		}
		catch (Exception ex)
		{
			Program.Logger.Warn(ex, "Unable to read browser certificate");
			panelCertDetails.ItemsSource = new[] { new CertificateDetail("Note", "Detailed certificate information unavailable") };
		}
	}

	private Geometry ResourceGeometry(string key)
	{
		return (Geometry)(this.FindResource(key) ?? throw new InvalidOperationException($"Missing resource: {key}"));
	}

	private async Task LoadFaviconAsync(string url, long id)
	{
		if (new Uri(url).IsFile)
		{
			ShowFavicon(null, "IconFile");
			return;
		}

		byte[]? data = id > 0 ? await FaviconService.GetAsync(url, id) : null;
		if (Web.Source != url) return;
		ShowFavicon(data == null ? null : ImageHelper.TryDecode(data, 40), "IconWeb");
	}

	private void ShowFavicon(Bitmap? favicon, string placeholder)
	{
		var previous = imgFavicon.Source as Bitmap;
		imgFavicon.Source = favicon;
		imgFavicon.IsVisible = favicon != null;
		faviconPlaceholder.Data = ResourceGeometry(placeholder);
		faviconPlaceholder.IsVisible = favicon == null;
		previous?.Dispose();
	}

	private void LearnMore_Click(object? sender, RoutedEventArgs e)
	{
		try
		{
			Process.Start(new ProcessStartInfo("https://support.google.com/chrome?p=ui_security_indicator") { UseShellExecute = true });
		}
		catch (Exception ex)
		{
			Program.Logger.Warn(ex, "Unable to open connection security help");
		}
	}
}
