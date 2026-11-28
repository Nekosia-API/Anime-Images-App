using Avalonia.Controls;
using Avalonia.Threading;

namespace AnimeImages.Views;

internal static class Dialogs
{
	public static Task<bool> ConfirmAsync(Window owner, string title, string message)
	{
		Dispatcher.UIThread.VerifyAccess();
		return new MessageDialog(title, message, true).ShowDialog<bool>(owner);
	}

	public static Task MessageAsync(Window owner, string title, string message)
	{
		Dispatcher.UIThread.VerifyAccess();
		return new MessageDialog(title, message, false).ShowDialog<bool>(owner);
	}
}
