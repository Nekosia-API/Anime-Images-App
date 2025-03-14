using System.Diagnostics;
using System.Net;
using System.Reflection;
using AnimeImages.Forms;
using AnimeImages.Properties;

namespace AnimeImages;

internal static class Program
{
	internal static readonly string AppFileVersion = FileVersionInfo.GetVersionInfo(Assembly.GetExecutingAssembly().Location).FileVersion!;
	internal static readonly string AppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nekosia API");
	internal static readonly string Config = Path.Combine(AppData, "config.ini");
	internal static readonly string WorldwideIcon = Path.Combine(Application.StartupPath, "assets", "worldwide.png");
	internal static readonly Image WorldwideImage = Image.FromFile(WorldwideIcon);

	// HttpClient
	private static readonly Lazy<HttpClient> WebClient = new(() =>
	{
		ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls13;

		HttpClient client = new();
		client.DefaultRequestHeaders.UserAgent.ParseAdd($"Mozilla/5.0 (compatible; AnimeImages/{AppFileVersion}; +https://nekosia.cat)");
		return client;
	});

	internal static HttpClient NekoHttpClient => WebClient.Value;

	[STAThread]
	private static void Main()
	{
		if (!Directory.Exists(AppData)) Directory.CreateDirectory(AppData);

		ApplicationConfiguration.Initialize();

		try
		{
			string iconPath = Path.Combine(Application.StartupPath, "assets", "nekosia-icon.ico");
			Application.Run(File.Exists(iconPath) ? new MainWindow { Icon = new Icon(iconPath) } : new MainWindow());
		}
		catch (Exception ex)
		{
			MessageBox.Show(string.Format(Resources.Program_Main_Exception, ex), Resources.Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}
}
