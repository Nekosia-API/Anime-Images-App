namespace AnimeImages.Scripts;

internal static class ConfigHelper
{
	private static readonly object ConfigLock = new();

	internal static Dictionary<string, string> LoadConfig()
	{
		lock (ConfigLock)
		{
			if (!File.Exists(Program.Config))
				return CreateDefaultConfig();

			return File.ReadAllLines(Program.Config)
				.Select(line => line.Split('=', 2))
				.Where(parts => parts.Length == 2)
				.ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim());
		}
	}

	internal static void SaveConfig(Dictionary<string, string> settings)
	{
		lock (ConfigLock)
		{
			Directory.CreateDirectory(Program.AppData);
			File.WriteAllLines(Program.Config, settings.Select(kvp => $"{kvp.Key}={kvp.Value}"));
		}
	}

	internal static string GetSetting(string key, string defaultValue = "")
	{
		Dictionary<string, string> settings = LoadConfig();
		return settings.TryGetValue(key, out var value) ? value : defaultValue;
	}

	internal static void SetSetting(string key, string value)
	{
		Dictionary<string, string> settings = LoadConfig();
		settings[key] = value;
		SaveConfig(settings);
	}

	private static Dictionary<string, string> CreateDefaultConfig()
	{
		var defaultSettings = new Dictionary<string, string>
		{
			{ "SessionType", "1" },
			{ "CompressedImages", "False" }
		};

		SaveConfig(defaultSettings);
		return defaultSettings;
	}
}