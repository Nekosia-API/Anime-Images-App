using AnimeImages.Helpers;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AnimeImages.Views;

public partial class WelcomeWindow : Window
{
	public WelcomeWindow()
	{
		InitializeComponent();
		Closed += (_, _) => ConfigHelper.SetSetting("FirstRunCompleted", "True");
	}

	private void User_Click(object? sender, RoutedEventArgs e)
	{
		SelectRole(false);
	}

	private void Developer_Click(object? sender, RoutedEventArgs e)
	{
		SelectRole(true);
	}

	private void SelectRole(bool developer)
	{
		panelDeveloper.IsVisible = developer;
		panelUser.IsVisible = !developer;
		btnDeveloper.Classes.Set("selectedRole", developer);
		btnUser.Classes.Set("selectedRole", !developer);
	}

	private void Website_Click(object? sender, RoutedEventArgs e)
	{
		App.Main?.NavigateToUrl("https://nekosia.cat");
	}

	private void Booru_Click(object? sender, RoutedEventArgs e)
	{
		App.Main?.NavigateToUrl("https://nekosia.cat/booru");
	}

	private void Start_Click(object? sender, RoutedEventArgs e)
	{
		ConfigHelper.SetSetting("FirstRunCompleted", "True");
		Close();
	}
}
