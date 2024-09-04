using Microsoft.Win32;

namespace NekoImages;

internal static class Utils
{
	private const string SessionKeyPath = @"HKEY_CURRENT_USER\SOFTWARE\NekosiaAPI";
	private const string SessionIdValueName = "SessionId";
	public static string? _sessionId;

	public static void InitializeSession()
	{
		if (!string.IsNullOrEmpty(_sessionId)) return;

		string? sessionIdFromRegistry = Registry.GetValue(SessionKeyPath, SessionIdValueName, null) as string;
		_sessionId = sessionIdFromRegistry ?? GenerateNewSessionId();
	}

	private static string GenerateNewSessionId()
	{
		_sessionId = Guid.NewGuid().ToString();
		Registry.SetValue(SessionKeyPath, SessionIdValueName, _sessionId);
		return _sessionId;
	}
}
