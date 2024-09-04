using NekoImages.Forms;

namespace NekoImages;

internal static class Program
{
	/// <summary>
	///    The main entry point for the application.
	/// </summary>
	[STAThread]
	private static void Main()
	{
		ApplicationConfiguration.Initialize();

		try
		{
			Application.Run(new MainWindow());
		}
		catch (Exception ex)
		{
			MessageBox.Show($"Sorry, but something went wrong.\n{ex.Message}", @"Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}
}
