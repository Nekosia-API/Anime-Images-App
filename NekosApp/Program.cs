using AnimeImages.Forms;
using NLog;
using System.Reflection;

namespace AnimeImages;

internal static class Program
{
	// App
	private static readonly string AppName = Assembly.GetExecutingAssembly().GetName().Name!;
	internal static readonly string AppVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString()!;

	// Files and folders
	private static readonly string AppPath = AppDomain.CurrentDomain.BaseDirectory;
	internal static readonly string AppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nekosia API");
	internal static readonly string Config = Path.Combine(AppData, "config.ini");
	internal static readonly string WorldwideIcon = Path.Combine(Application.StartupPath, "assets", "worldwide.png");
	internal static readonly Image WorldwideImage = Image.FromFile(WorldwideIcon);

	// HttpClient (singleton)
	private static HttpClient CreateHttpClient()
	{
		var client = new HttpClient();
		client.DefaultRequestHeaders.UserAgent.ParseAdd($"Mozilla/5.0 (compatible; NekoHttpClient/{AppVersion}; +https://nekosia.cat)");
		return client;
	}

	public static readonly HttpClient NekoHttpClient = CreateHttpClient();

	// Logger
	internal static Logger Logger = null!;

	[STAThread]
	private static void Main()
	{
		// Prepare NLog
		LogManagerHelper.Initialize(Path.Combine(AppPath, "NLog.config"), AppName, AppVersion);
		Logger = LogManagerHelper.GetLogger();

		Logger.Info($"Application starting - version {AppVersion}");

		ApplicationConfiguration.Initialize();

		new UpdatedWindow().ShowDialog();

		try
		{
			var iconPath = Path.Combine(Application.StartupPath, "assets", "catgirl.ico");
			Application.Run(File.Exists(iconPath) ? new MainWindow { Icon = new Icon(iconPath) } : new MainWindow());
			Logger.Info("Application closed");
		}
		catch (Exception ex)
		{
			Logger.Fatal(ex, "Fatal application error occurred");
			MessageBox.Show($"Sorry, something went wrong. Please take a screenshot and report it to support@nekosia.cat. Thank you!\n\n{ex}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}
}
