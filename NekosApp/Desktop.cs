using AnimeImages.Helpers;
using Avalonia;

namespace AnimeImages;

internal static class Desktop
{
	internal static SingleInstance? Instance { get; private set; }

	// CI starts every package with this switch to check that the app and its browser work
	internal static bool IsSmokeTest { get; private set; }

	[STAThread]
	public static int Main(string[] args)
	{
		IsSmokeTest = args.Contains("--smoke-test");
		// Lets the installer detect a running app
		using Mutex? installerMutex = OperatingSystem.IsWindows() ? new Mutex(false, "NekosiaApiApp.Installer") : null;
		using var instance = SingleInstance.TryAcquire(@"Local\NekosiaApiApp.Activate");
		if (instance == null) return IsSmokeTest ? 1 : 0;
		Instance = instance;
		return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
	}

	public static AppBuilder BuildAvaloniaApp()
	{
		return AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
	}
}
