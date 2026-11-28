using System.Globalization;
using AnimeImages.Core;
using AnimeImages.Data.Repositories;
using AnimeImages.Services;
using AnimeImages.ViewModels;
using AnimeImages.Views.Controls;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace AnimeImages.Views;

public partial class SettingsWindow : Window
{
	private readonly BrowserHost[] _browsers;
	private readonly SettingsViewModel _model;

	public SettingsWindow() : this([])
	{
	}

	public SettingsWindow(params BrowserHost[] browsers)
	{
		InitializeComponent();
		_browsers = browsers;
		_model = new SettingsViewModel();
		_model.SaveFailed += ex => NotificationWindow.Show("Setting not saved", ex.Message, NotificationWindow.NotificationType.Error);
		DataContext = _model;
		txtNotificationMin.Text = _model.MinimumMinutes.ToString("0", CultureInfo.InvariantCulture);
		txtNotificationMax.Text = _model.MaximumMinutes.ToString("0", CultureInfo.InvariantCulture);
		foreach (TextBox input in new[] { txtNotificationMin, txtNotificationMax })
		{
			input.AddHandler(TextInputEvent, NumericOnly_TextInput, RoutingStrategies.Tunnel);
			input.PastingFromClipboard += NumericOnly_Pasting;
			input.KeyDown += Interval_KeyDown;
			input.LostFocus += Interval_LostFocus;
		}
	}

	private async Task ClearAsync(BrowserData data, Action after, string title)
	{
		try
		{
			bool complete = true;
			foreach (BrowserHost browser in _browsers)
				complete &= await browser.ClearDataAsync(data);
			await Task.Run(after);
			if (complete) NotificationWindow.Show(title, "The selected local data has been removed.", NotificationWindow.NotificationType.Success);
			else NotificationWindow.Show("Partially cleared", "App data was removed. The browser engine cache can only be cleared on Windows.", NotificationWindow.NotificationType.Warning);
		}
		catch (Exception ex)
		{
			await Dialogs.MessageAsync(this, "Unable to clear data", ex.Message);
		}
	}

	private async void ClearCache_Click(object? sender, RoutedEventArgs e)
	{
		if (!await Dialogs.ConfirmAsync(this, "Clear browser cache?", "Cached web content and generated image previews will be removed.")) return;
		await ClearAsync(BrowserData.Cache, () => NekosiaService.ClearGradientCache(), "Cache cleared");
	}

	private async void ClearFavicons_Click(object? sender, RoutedEventArgs e)
	{
		if (!await Dialogs.ConfirmAsync(this, "Clear favicons and cookies?", "You may be signed out of websites opened inside Nekosia.")) return;
		await ClearAsync(BrowserData.Cookies, FaviconService.ClearCache, "Favicons and cookies cleared");
	}

	private async void ClearHistory_Click(object? sender, RoutedEventArgs e)
	{
		if (!await Dialogs.ConfirmAsync(this, "Clear browsing history?", "This removes your browsing history. Your illustration collection is preserved.")) return;
		await ClearAsync(BrowserData.History, BrowserHistoryRepository.ClearHistory, "History cleared");
	}

	private async void CopyDetails_Click(object? sender, RoutedEventArgs e)
	{
		try
		{
			if (Clipboard is not { } clipboard) return;
			await clipboard.SetTextAsync(string.Join(Environment.NewLine, _model.SystemDetails.Select(d => $"{d.Label}: {d.Value}")));
			NotificationWindow.Show("Copied", "Environment details copied to the clipboard.", NotificationWindow.NotificationType.Success);
		}
		catch (Exception ex)
		{
			Program.Logger.Warn(ex, "Unable to copy environment details");
		}
	}

	private void Done_Click(object? sender, RoutedEventArgs e)
	{
		Close();
	}

	private void NumericOnly_TextInput(object? sender, TextInputEventArgs e)
	{
		e.Handled = e.Text?.Any(c => !char.IsDigit(c)) == true;
	}

	private async void NumericOnly_Pasting(object? sender, RoutedEventArgs e)
	{
		e.Handled = true;
		try
		{
			string? text = Clipboard == null ? null : await Clipboard.TryGetTextAsync();
			if (sender is TextBox input && text != null && text.All(char.IsDigit)) input.SelectedText = text;
		}
		catch (Exception ex)
		{
			Program.Logger.Warn(ex, "Unable to paste notification interval");
		}
	}

	private void Interval_KeyDown(object? sender, KeyEventArgs e)
	{
		if (e.Key != Key.Enter || sender is not TextBox input) return;
		SaveInterval(input);
		e.Handled = true;
	}

	private void Interval_LostFocus(object? sender, RoutedEventArgs e)
	{
		if (sender is TextBox input) SaveInterval(input);
	}

	private void SaveInterval(TextBox input)
	{
		bool isMinimum = ReferenceEquals(input, txtNotificationMin);
		bool parsed = int.TryParse(input.Text, out int number);
		if (parsed && number == (isMinimum ? _model.MinimumMinutes : _model.MaximumMinutes)) return;
		int value = parsed ? Math.Clamp(number, 5, 360) : 5;
		if (isMinimum) _model.MinimumMinutes = value;
		else _model.MaximumMinutes = value;
		txtNotificationMin.Text = _model.MinimumMinutes.ToString("0", CultureInfo.InvariantCulture);
		txtNotificationMax.Text = _model.MaximumMinutes.ToString("0", CultureInfo.InvariantCulture);
		decimal actual = isMinimum ? _model.MinimumMinutes : _model.MaximumMinutes;
		bool corrected = !parsed || actual != number;
		NotificationWindow.Show(corrected ? "Corrected" : "Saved", corrected
				? $"Value adjusted to valid range: {_model.MinimumMinutes:0}-{_model.MaximumMinutes:0} min"
				: $"Notification interval: {_model.MinimumMinutes:0}-{_model.MaximumMinutes:0} min",
			corrected ? NotificationWindow.NotificationType.Warning : NotificationWindow.NotificationType.Success);
	}
}
