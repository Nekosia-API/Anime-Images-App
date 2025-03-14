using Microsoft.Win32;

namespace AnimeImages.Scripts;

internal static class Sessions
{
	private const string SessionKeyPath = @"HKEY_CURRENT_USER\SOFTWARE\NekosiaAPI";
	private const string SessionIdValueName = "SessionId";
	internal static string? _sessionId;

	internal static void Initialize()
	{
		_sessionId ??= Registry.GetValue(SessionKeyPath, SessionIdValueName, null) as string ?? GenerateNewSessionId();
	}

	private static string GenerateNewSessionId()
	{
		_sessionId = Guid.NewGuid().ToString();
		Registry.SetValue(SessionKeyPath, SessionIdValueName, _sessionId);
		return _sessionId;
	}
}
