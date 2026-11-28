#if WINDOWS
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;
using AnimeImages.Core;
using Microsoft.Win32;

#else
using System.Diagnostics;
using AnimeImages.Core;
#endif

namespace AnimeImages.Services;

#if WINDOWS
/// <summary>
///     Fluent builder for Windows toast notifications.
/// </summary>
internal sealed class ToastBuilder
{
	private readonly StringBuilder _xml = new(256);
	private bool _hasImage;

	public ToastBuilder()
	{
		_xml.Append("<toast><visual><binding template=\"ToastGeneric\">");
	}

	public ToastBuilder AddText(string text)
	{
		_xml.Append("<text>").Append(SecurityElement.Escape(text)).Append("</text>");
		return this;
	}

	public ToastBuilder AddInlineImage(Uri imageUri)
	{
		if (_hasImage) return this;

		string path = imageUri.IsFile ? imageUri.LocalPath : imageUri.AbsoluteUri;
		_xml.Append("<image placement=\"inline\" src=\"").Append(SecurityElement.Escape(path)).Append("\"/>");
		_hasImage = true;
		return this;
	}

	public void Show()
	{
		ToastNotificationService.EnsureRegistered();

		_xml.Append("</binding></visual></toast>");

		var doc = new XmlDocument();
		doc.LoadXml(_xml.ToString());

		var notification = new ToastNotification(doc);
		notification.Activated += static (_, _) => ToastNotificationService.RaiseActivated();

		ToastNotificationManager.CreateToastNotifier(ToastNotificationService.Aumid).Show(notification);
	}
}

/// <summary>
///     Handles toast notification registration for Win32 desktop applications.
/// </summary>
internal static partial class ToastNotificationService
{
	private const int MaxAumidLength = 129;
	private const string RegistryPath = @"Software\Classes\AppUserModelId\";

	private static readonly Lock SyncLock = new();
	private static volatile bool _isRegistered;
	private static string? _aumid;
	private static string? _displayName;
	private static string? _iconPath;

	public static string Aumid => _aumid ?? InitializeAumid();

	public static event Action? OnActivated;

	[LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
	private static partial void SetCurrentProcessExplicitAppUserModelID(string appId);

	public static void EnsureRegistered()
	{
		if (_isRegistered) return;

		lock (SyncLock)
		{
			if (_isRegistered) return;

			try
			{
				SetCurrentProcessExplicitAppUserModelID(Aumid);
				RegisterApplication();
				_isRegistered = true;
			}
			catch (Exception ex)
			{
				Program.Logger.Warn(ex, "Toast registration failed");
			}
		}
	}

	public static void ClearHistory()
	{
		try
		{
			ToastNotificationManager.History.Clear(Aumid);
		}
		catch (Exception ex)
		{
			Program.Logger.Debug(ex, "Unable to clear toast history");
		}
	}

	internal static void RaiseActivated()
	{
		OnActivated?.Invoke();
	}

	private static string InitializeAumid()
	{
		lock (SyncLock)
		{
			if (_aumid is not null) return _aumid;

			string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "NekosiaAPI";

			_aumid = exePath.Length > MaxAumidLength - 10
				? "Nekosia." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(exePath)).AsSpan(0, 16))
				: exePath.Replace('\\', '.').Replace(' ', '_').Replace(':', '_');

			return _aumid;
		}
	}

	private static void RegisterApplication()
	{
		using RegistryKey? key = Registry.CurrentUser.CreateSubKey(RegistryPath + Aumid);
		if (key is null) return;

		key.SetValue("DisplayName", GetDisplayName());
		key.SetValue("ShowInSettings", 1, RegistryValueKind.DWord);

		string? icon = GetIconPath();
		if (icon is not null)
			key.SetValue("IconUri", icon);
	}

	private static string GetDisplayName()
	{
		return _displayName ??= Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyTitleAttribute>()?.Title
		                        ?? Process.GetCurrentProcess().ProcessName;
	}

	private static string? GetIconPath()
	{
		if (_iconPath is not null) return _iconPath;

		string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Images", "catgirl.ico");
		_iconPath = File.Exists(path) ? path : Process.GetCurrentProcess().MainModule?.FileName;
		return _iconPath;
	}
}
#else
// notify-send and osascript cannot report clicks back to the app
internal sealed class ToastBuilder
{
	private readonly List<string> _texts = [];
	private string? _imagePath;

	public ToastBuilder AddText(string text)
	{
		_texts.Add(text);
		return this;
	}

	public ToastBuilder AddInlineImage(Uri imageUri)
	{
		if (imageUri.IsFile) _imagePath ??= imageUri.LocalPath;
		return this;
	}

	public void Show()
	{
		var title = _texts.ElementAtOrDefault(0) ?? "Nekosia API";
		var message = string.Join(' ', _texts.Skip(1));
		var start = new ProcessStartInfo(OperatingSystem.IsMacOS() ? "osascript" : "notify-send");
		string[] arguments = OperatingSystem.IsMacOS()
			? ["-e", "on run argv", "-e", "display notification (item 2 of argv) with title (item 1 of argv)", "-e", "end run", title, message]
			: ["--app-name=Nekosia API", .. _imagePath == null ? Array.Empty<string>() : [$"--icon={_imagePath}"], "--", title, message];
		foreach (var argument in arguments) start.ArgumentList.Add(argument);
		try
		{
			using var process = Process.Start(start);
		}
		catch (Exception ex)
		{
			Program.Logger.Warn(ex, "Unable to show a system notification");
		}
	}
}

internal static class ToastNotificationService
{
#pragma warning disable CS0067
	public static event Action? OnActivated;
#pragma warning restore CS0067

	public static void ClearHistory()
	{
	}
}
#endif
