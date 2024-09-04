using Microsoft.Win32;

namespace AnimeImages.Scripts;

internal static class Sessions
{
	private const string SessionKeyPath = @"HKEY_CURRENT_USER\SOFTWARE\NekosiaAPI";
	private const string SessionIdValueName = "SessionId";
	public static string? _sessionId;

	public static void InitializeSession()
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
