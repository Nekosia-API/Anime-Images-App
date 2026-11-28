using System.Diagnostics;
using System.Globalization;
using AnimeImages.Core;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AnimeImages.Views;

public partial class UpdatedWindow : Window
{
	public UpdatedWindow() : this(null)
	{
	}

	public UpdatedWindow(string? oldVersion)
	{
		InitializeComponent();
		if (!Program.IsStorePackage)
		{
			ReleaseNotes.Text = "The application has been successfully updated to the latest version! To learn about the new features, improvements, or fixes included in this release, please visit the releases page on GitHub.";
			StoreButton.Content = "View releases";
		}

		Header.Text = string.Format(CultureInfo.CurrentCulture, Header.Text!, $"v{oldVersion ?? "Unknown"} → v{Program.AppVersion}");
	}

	private void Continue_Click(object? sender, RoutedEventArgs e)
	{
		Close();
	}

	private void Booru_Click(object? sender, RoutedEventArgs e)
	{
		Close();
		App.Main?.NavigateToUrl("https://nekosia.cat/booru");
	}

	private async void Store_Click(object? sender, RoutedEventArgs e)
	{
		try
		{
			string url = Program.IsStorePackage ? "ms-windows-store://pdp/?ProductId=9NZ8KH3V9VGB" : "https://github.com/Nekosia-API/Anime-Images-App/releases";
			Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
		}
		catch (Exception ex)
		{
			await Dialogs.MessageAsync(this, "Unable to open the release page", ex.Message);
		}
	}
}
