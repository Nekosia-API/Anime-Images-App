using AnimeImages.Core;
using Microsoft.Win32;

namespace AnimeImages.Helpers;

internal static class SessionHelper
{
	private const string SessionKeyPath = @"HKEY_CURRENT_USER\SOFTWARE\NekosiaAPI";
	private const string SessionIdValueName = "SessionId";
	private static string SessionFile => Path.Combine(Program.AppData, "session-id");

	internal static string? SessionId { get; set; }

	internal static void Initialize()
	{
		SessionId ??= Read() ?? GenerateNewSessionId();
	}

	private static string GenerateNewSessionId()
	{
		SessionId = Guid.NewGuid().ToString();
		if (OperatingSystem.IsWindows()) Registry.SetValue(SessionKeyPath, SessionIdValueName, SessionId);
		else
		{
			Directory.CreateDirectory(Program.AppData);
			File.WriteAllText(SessionFile, SessionId);
		}

		return SessionId;
	}

	private static string? Read()
	{
		if (OperatingSystem.IsWindows()) return Registry.GetValue(SessionKeyPath, SessionIdValueName, null) as string;
		return File.Exists(SessionFile) && File.ReadAllText(SessionFile).Trim() is { Length: > 0 } id ? id : null;
	}
}
