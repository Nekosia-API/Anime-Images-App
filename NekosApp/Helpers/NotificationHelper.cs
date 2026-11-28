using System.Runtime.InteropServices;
using AnimeImages.Core;
using AnimeImages.Models;
using AnimeImages.Services;
using Avalonia.Threading;

namespace AnimeImages.Helpers;

internal static partial class NotificationHelper
{
	private static DispatcherTimer? _timer;
	private static CancellationTokenSource? _schedule;
	private static Action? _onClicked;
	private static bool _subscribed;

	private static readonly (string Title, string Message)[] NotificationMessages =
	[
		("Time for a break!", "Your eyes deserve a moment of rest~ I prepared something cute for you!"),
		("Hey!", "I have something sweet for you! A little gift to brighten your day~"),
		("Hey, senpai!", "How about some tea and a cute picture? Perfect combo for a little break!"),
		("*poke*", "Psst~ I brought you a dose of kawaii! Hope you like it~"),
		("Moe moe kyun~!", "You deserve a moment of relaxation! Treat yourself to something cute~"),
		("Hey hey~!", "Don't forget about yourself! I prepared a little gift just for you~"),
		("Konnichiwa~!", "Your daily dose of sweetness is waiting! Hope I can cheer you up~"),
		("Hello hello~", "Something beautiful is waiting for you! Take a little break and look~"),
		("Sweet alert!", "Time for a moment for yourself~ A cozy picture is waiting to cheer you up!"),
		("Kawaii!", "A cozy picture just for you~ Hope it warms your heart!"),
		("Attention~!", "Time for a little dose of happiness! A cute picture is waiting for you~"),
		("I'm here~!", "I brought you something special~ Hope I can make you smile!"),
		("Hug time~!", "We all need something nice sometimes~ Here's my gift for you!"),
		("Kawaii magic~!", "Casting a good mood spell on you! Look at this cute picture~"),
		("Postcard for you!", "Sending you some warmth and smiles~ Hope you like it!"),
		("Relaxation time~!", "Take a breath and treat yourself to something nice for the eyes~"),
		("Smile!", "I prepared something to warm your heart! Take a look~"),
		("Surprise~!", "I have a surprise for you! A cute picture waiting to be discovered~"),
		("Doki doki~!", "My heart beats with joy that I can show you this! Look~"),
		("Fluffy time~!", "Time for something fluffy and cute! A cozy picture is waiting~"),
		("Anime time~!", "I found a beautiful illustration with a cute girl! Come, let me show you~"),
		("New picture~!", "A cute illustration is waiting! Hope you like it~"),
		("Senpai, look!", "I have something you'll like! A cute picture straight from the anime world~"),
		("Anime break~!", "Time for a moment with beautiful illustrations! I prepared something special~"),
		("Kawaii delivery~!", "Sweetness package has arrived! Inside there's a cute anime girl~"),
		("Otaku moment~!", "Time for a dose of anime aesthetics! Check out this cute picture~"),
		("Sugoi~!", "I found something amazing! This illustration is beautiful~"),
		("Anime love~!", "Sending you some love from the anime world! A sweet girl is waiting~"),
		("Cute overload~!", "Warning, high level of cuteness! This illustration is gorgeous~"),
		("Moe alert~!", "High cuteness levels detected! This girl is wonderful~"),
		("Break time~!", "You deserve a moment of relaxation! Here's a cute picture for you~"),
		("Art time~!", "A beautiful illustration is waiting to be discovered! Take a little break~"),
		("Gift~!", "I have something special for you! A cute picture to lift your mood~"),
		("Aesthetic moment~!", "Time for a moment of beauty! I prepared something special for you~"),
		("Sweet dreams~!", "A sweet illustration is waiting! Hope you like it~"),
		("Sparkle time~!", "A sparkling picture for a wonderful person! That means you~"),
		("Pastel vibes~!", "Something delicate and cute for your relaxation moment~"),
		("Ribbon alert~!", "A cute surprise wrapped with a ribbon! Unwrap it~"),
		("Heart delivery~!", "Delivering some love and a beautiful picture! Accept it~"),
		("So cute!", "This picture is so adorable! Take a look~")
	];

	internal static NekosiaResponse? LastImage { get; private set; }

	internal static void StartNotificationTimer(Action onNotificationClicked)
	{
		CancelSchedule();
		_onClicked = onNotificationClicked;
		if (!_subscribed)
		{
			ToastNotificationService.OnActivated += () => Dispatcher.UIThread.Post(() =>
			{
				if (App.Main == null) return;
				App.ActivateWindow();
				_onClicked?.Invoke();
			});
			_subscribed = true;
		}

		if (ConfigHelper.GetSetting("RelaxNotifications", "False") != "True") return;
		_schedule = new CancellationTokenSource();
		ScheduleNext(_schedule.Token);
	}

	private static void ScheduleNext(CancellationToken cancellationToken, bool idleRetry = false)
	{
		if (cancellationToken.IsCancellationRequested) return;
		int minimum = int.TryParse(ConfigHelper.GetSetting("NotificationMinMinutes", "25"), out int min) ? Math.Clamp(min, 5, 360) : 25;
		int maximum = int.TryParse(ConfigHelper.GetSetting("NotificationMaxMinutes", "60"), out int max) ? Math.Clamp(max, minimum, 360) : Math.Max(minimum, 60);
		var timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(idleRetry ? 5 : Random.Shared.Next(minimum, maximum + 1)) };
		_timer = timer;
		timer.Tick += async (_, _) =>
		{
			timer.Stop();
			if (cancellationToken.IsCancellationRequested) return;
			if (GetIdleTime().TotalMinutes >= 5)
			{
				ScheduleNext(cancellationToken, true);
				return;
			}

			await ShowNotification(cancellationToken);
			ScheduleNext(cancellationToken);
		};
		timer.Start();
	}

	internal static async Task ShowNotification(CancellationToken cancellationToken = default)
	{
		try
		{
			(string title, string message) = NotificationMessages[Random.Shared.Next(NotificationMessages.Length)];
			ToastBuilder toast = new ToastBuilder().AddText(title).AddText(message);
			try
			{
				string category = ConfigHelper.GetSetting("NotificationCategory", "_startup");
				if (category == "_startup") category = ConfigHelper.GetSetting("DefaultCategory", "catgirl");
				if (string.IsNullOrEmpty(category)) category = "catgirl";
				NekosiaResponse response = await NekosiaService.FetchAsync(category, cancellationToken, true);
				LastImage = response;
				string? imageUrl = response.Image!.Compressed?.Url ?? response.Image.Original!.Url;
				if (Uri.TryCreate(imageUrl, UriKind.Absolute, out Uri? uri) && uri.Scheme == "https")
				{
					byte[] data = await Program.NekoHttpClient.GetByteArrayAsync(uri, cancellationToken);
					// /tmp is shared between users; Windows toasts can't read the redirected AppData of a Store package
					string directory = OperatingSystem.IsWindows() ? Path.GetTempPath() : Program.AppData;
					string path = Path.Combine(directory, "nekosia_notification_preview.jpg");
					await File.WriteAllBytesAsync(path, data, cancellationToken);
					toast.AddInlineImage(new Uri(path));
				}
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				return;
			}
			catch (Exception ex)
			{
				Program.Logger.Warn(ex, "Notification preview could not be loaded");
			}

			cancellationToken.ThrowIfCancellationRequested();
			toast.Show();
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
		catch (Exception ex)
		{
			Program.Logger.Error(ex, "Relaxation notification failed");
		}
	}

	private static void CancelSchedule()
	{
		_timer?.Stop();
		_timer = null;
		_schedule?.Cancel();
		_schedule?.Dispose();
		_schedule = null;
	}

	internal static void StopNotificationTimer()
	{
		CancelSchedule();
		_onClicked = null;
		ToastNotificationService.ClearHistory();
	}

	private static TimeSpan GetIdleTime()
	{
		if (OperatingSystem.IsMacOS()) return TimeSpan.FromSeconds(SecondsSinceLastEvent(0, uint.MaxValue));
		// Linux has no portable idle time API
		if (!OperatingSystem.IsWindows()) return TimeSpan.Zero;
		var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
		return GetLastInputInfo(ref info) ? TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - info.Time)) : TimeSpan.Zero;
	}

	[LibraryImport("/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices", EntryPoint = "CGEventSourceSecondsSinceLastEventType")]
	private static partial double SecondsSinceLastEvent(int state, uint eventType);

	[LibraryImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool GetLastInputInfo(ref LastInputInfo info);

	[StructLayout(LayoutKind.Sequential)]
	private struct LastInputInfo
	{
		public uint Size, Time;
	}
}
