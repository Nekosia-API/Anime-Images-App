using System.Runtime.Versioning;
using System.Security;
using Microsoft.Win32;

namespace AnimeImages.Helpers;

internal static class StartupHelper
{
	private const string AgentLabel = "cat.nekosia.api-app";

	internal static void Set(bool enable)
	{
		string executable = Environment.ProcessPath ?? throw new InvalidOperationException("Executable path is unavailable.");
		if (OperatingSystem.IsWindows())
		{
			SetRegistry(enable, executable);
			return;
		}

		string path = OperatingSystem.IsMacOS()
			? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents", $"{AgentLabel}.plist")
			: Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "autostart", "nekosia-api.desktop");
		if (!enable)
		{
			if (File.Exists(path)) File.Delete(path);
			return;
		}

		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, OperatingSystem.IsMacOS() ? LaunchAgent(executable) : DesktopEntry(executable));
	}

	internal static string LaunchAgent(string executable)
	{
		return $"""
		        <?xml version="1.0" encoding="UTF-8"?>
		        <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
		        <plist version="1.0">
		        <dict>
		        	<key>Label</key>
		        	<string>{AgentLabel}</string>
		        	<key>ProgramArguments</key>
		        	<array>
		        		<string>{SecurityElement.Escape(executable)}</string>
		        	</array>
		        	<key>RunAtLoad</key>
		        	<true/>
		        </dict>
		        </plist>

		        """;
	}

	internal static string DesktopEntry(string executable)
	{
		// Escaping rules of the Exec key from the Desktop Entry Specification
		string quoted = executable.Replace("\\", @"\\\\").Replace("\"", "\\\\\"").Replace("`", "\\\\`").Replace("$", "\\\\$").Replace("%", "%%");
		return $"[Desktop Entry]\nType=Application\nName=Nekosia API\nExec=\"{quoted}\"\nTerminal=false\n";
	}

	[SupportedOSPlatform("windows")]
	private static void SetRegistry(bool enable, string executable)
	{
		using RegistryKey? key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");
		if (key == null) throw new InvalidOperationException("Windows startup settings are unavailable.");
		if (enable) key.SetValue("NekosiaAPI", $"\"{executable}\"");
		else key.DeleteValue("NekosiaAPI", false);
	}
}
