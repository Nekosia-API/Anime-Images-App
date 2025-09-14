using NLog;
using NLog.Config;
using NLog.Targets;

namespace AnimeImages.Scripts;

public static class LogManagerHelper
{
	private static Logger? _logger;

	public static void Initialize(string cfgPath, string appName, string? appVersion, bool debugMode = false)
	{
		_logger = LogManager.GetCurrentClassLogger()
			.WithProperty("AppName", appName)
			.WithProperty("AppVersion", appVersion);

		var config = new XmlLoggingConfiguration(cfgPath);

		if (debugMode)
			foreach (LoggingRule rule in config.LoggingRules)
			{
				Target? consoleTarget = config.FindTargetByName("console");
				if (consoleTarget != null && !rule.Targets.Contains(consoleTarget)) rule.Targets.Add(consoleTarget);
			}
		else
			foreach (LoggingRule rule in config.LoggingRules)
			{
				Target? consoleTarget = config.FindTargetByName("console");
				if (consoleTarget != null) rule.Targets.Remove(consoleTarget);
			}

		LogManager.Configuration = config;
	}

	public static Logger GetLogger()
	{
		return _logger ?? throw new InvalidOperationException("Logger has not been initialized. Call LogManagerHelper.Initialize(appName, appVersion) first.");
	}
}
