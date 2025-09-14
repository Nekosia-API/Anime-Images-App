using System.Reflection;
using AnimeImages.Forms;

namespace AnimeImages;

internal static class Program
{
	internal static readonly string AppVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString()!;
	internal static readonly string AppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nekosia API");
	internal static readonly string Config = Path.Combine(AppData, "config.ini");
	internal static readonly string WorldwideIcon = Path.Combine(Application.StartupPath, "assets", "worldwide.png");
	internal static readonly Image WorldwideImage = Image.FromFile(WorldwideIcon);

	// HttpClient
	private static readonly Lazy<HttpClient> HClient = new(() =>
	{
		HttpClient client = new();
		client.DefaultRequestHeaders.UserAgent.ParseAdd($"Mozilla/5.0 (compatible; AnimeImages/{AppVersion}; +https://nekosia.cat)");
		return client;
	});

	internal static HttpClient NekoHttpClient => HClient.Value;

	[STAThread]
	private static void Main()
	{
		if (!Directory.Exists(AppData)) Directory.CreateDirectory(AppData);

		ApplicationConfiguration.Initialize();

		new UpdatedWindow().ShowDialog();

		try
		{
			var iconPath = Path.Combine(Application.StartupPath, "assets", "catgirl.ico");
			Application.Run(File.Exists(iconPath) ? new MainWindow { Icon = new Icon(iconPath) } : new MainWindow());
		}
		catch (Exception ex)
		{
			MessageBox.Show($"Sorry, something went wrong. Please take a screenshot and report it to support@nekosia.cat. Thank you!\n\n{ex}", Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}
}
