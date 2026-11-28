using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AnimeImages.Views;

public partial class MessageDialog : Window
{
	public MessageDialog() : this("Information", "", false)
	{
	}

	internal MessageDialog(string title, string message, bool confirmation)
	{
		InitializeComponent();
		Title = title;
		Message.Text = message;
		Affirmative.Content = confirmation ? "Yes" : "OK";
		Affirmative.IsDefault = !confirmation;
		Affirmative.IsCancel = !confirmation;
		Negative.IsVisible = confirmation;
		Negative.IsDefault = confirmation;
		Negative.IsCancel = confirmation;
		(confirmation ? Negative : Affirmative).Classes.Add("accent");
	}

	private void Affirmative_Click(object? sender, RoutedEventArgs e)
	{
		Close(true);
	}

	private void Negative_Click(object? sender, RoutedEventArgs e)
	{
		Close(false);
	}
}
