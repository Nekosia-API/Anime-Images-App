using System.Reflection;
using AnimeImages.Forms;

namespace AnimeImages;

internal static class Program
{
	public static readonly string? AppVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString();
	public static readonly string AppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NekosiaAPI");
	public static readonly Image? GlobeImage = Image.FromFile(Path.Combine(Application.StartupPath, "assets", "worldwide.png"));

	/// <summary>
	///    The main entry point for the application.
	/// </summary>
	[STAThread]
	private static void Main()
	{
		if (!Directory.Exists(AppData)) Directory.CreateDirectory(AppData);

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
