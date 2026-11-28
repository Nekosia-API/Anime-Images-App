using System.Diagnostics;
using AnimeImages.Core;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;

namespace AnimeImages.Views;

public partial class NotificationWindow : Window
{
	public enum NotificationType
	{
		Info,
		Success,
		Warning,
		Error
	}

	private const double FallbackWidth = 376;
	private const double FallbackHeight = 83;
	private const double Spacing = 4;
	private static readonly List<NotificationWindow> Instances = [];
	private static readonly TimeSpan FadeIn = TimeSpan.FromMilliseconds(150);
	private static readonly TimeSpan FadeOut = TimeSpan.FromMilliseconds(100);
	private static MainWindow? _followWindow;
	private readonly DoubleTransition _fade = new() { Property = OpacityProperty, Duration = FadeIn, Easing = new CubicEaseOut() };
	private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
	private bool _closing, _paused, _positioned;
	private int _duration;
	private long _lastTick, _moveStarted;
	private PixelPoint _moveFrom, _moveTo;
	private double _remaining;

	public NotificationWindow()
	{
		InitializeComponent();
		Transitions = new Transitions { _fade };
		_timer.Tick += (_, _) => Tick();
		Closed += (_, _) =>
		{
			_timer.Stop();
			Instances.Remove(this);
			RepositionAll();
		};
		SizeChanged += (_, _) => RepositionAll(false);
	}

	private bool IsCountingDown => !_closing && !_paused && _duration > 0;

	public static void Show(string title, string? message = null, NotificationType type = NotificationType.Info, int durationMs = 4000)
	{
		Dispatcher.UIThread.Post(() =>
		{
			while (Instances.Count >= 5) Instances[0].Close();
			EnsureFollow();
			var window = new NotificationWindow();
			window.Heading.Text = title;
			window.Message.Text = message;
			window.Message.IsVisible = !string.IsNullOrEmpty(message);
			(string color, string symbol) = type switch
			{
				NotificationType.Success => ("NotificationSuccess", "IconCheck"), NotificationType.Warning => ("NotificationWarning", "IconExclamation"),
				NotificationType.Error => ("NotificationError", "IconClose"), _ => ("NotificationInfo", "IconInfo")
			};
			window.IconBorder.Background = (IBrush)window.FindResource(color)!;
			window.ProgressBar.Background = window.IconBorder.Background;
			window.Glyph.Data = (Geometry)window.FindResource(symbol)!;
			window._duration = durationMs;
			window._remaining = durationMs;
			window.ProgressBar.IsVisible = durationMs > 0;
			Instances.Add(window);
			if (App.Main is { } main) window.Show(main);
			else window.Show();
			RepositionAll();
			window.Opacity = 1;
			window.Wake();
			Program.Logger.Info("Notification {Type}: {Title}", type, title);
		});
	}

	private static void EnsureFollow()
	{
		if (App.Main is not { } main || ReferenceEquals(_followWindow, main)) return;
		_followWindow = main;
		main.PositionChanged += (_, _) => RepositionAll(false);
		main.SizeChanged += (_, _) => RepositionAll(false);
		main.PropertyChanged += (_, e) =>
		{
			if (e.Property == WindowStateProperty) RepositionAll(false);
		};
	}

	private static void RepositionAll(bool animate = true)
	{
		if (App.Main is not { WindowState: not WindowState.Minimized, Content: Visual root } main || root.Bounds.Width <= 0 || root.Bounds.Height <= 0) return;
		PixelPoint corner = root.PointToScreen(new Point(root.Bounds.Width, root.Bounds.Height));
		double[] tops = StackOffsets(Instances.Select(window => window.Bounds.Height > 0 ? window.Bounds.Height : FallbackHeight).ToArray());
		for (int index = 0; index < Instances.Count; index++)
		{
			NotificationWindow window = Instances[index];
			double width = window.Bounds.Width > 0 ? window.Bounds.Width : FallbackWidth;
			var target = new PixelPoint(corner.X - (int)((width + Spacing) * main.RenderScaling), corner.Y - (int)(tops[index] * main.RenderScaling));
			if (animate && window._positioned)
			{
				window._moveFrom = window.Position;
				window._moveTo = target;
				window._moveStarted = Stopwatch.GetTimestamp();
				window.Wake();
			}
			else
			{
				window.Position = target;
				window._moveStarted = 0;
			}

			window._positioned = true;
		}
	}

	internal static double[] StackOffsets(IReadOnlyList<double> heights)
	{
		double[] offsets = new double[heights.Count];
		double total = 0.0;
		for (int index = heights.Count - 1; index >= 0; index--)
		{
			total += heights[index] + Spacing;
			offsets[index] = total;
		}

		return offsets;
	}

	private void Wake()
	{
		if (_timer.IsEnabled || (!IsCountingDown && _moveStarted == 0)) return;
		_lastTick = Stopwatch.GetTimestamp();
		_timer.Start();
	}

	private void Tick()
	{
		long now = Stopwatch.GetTimestamp();
		double elapsed = Stopwatch.GetElapsedTime(_lastTick, now).TotalMilliseconds;
		_lastTick = now;
		if (_moveStarted != 0)
		{
			double progress = Math.Clamp(Stopwatch.GetElapsedTime(_moveStarted, now).TotalMilliseconds / 150, 0, 1);
			double eased = 1 - Math.Pow(1 - progress, 3);
			Position = new PixelPoint(_moveTo.X, (int)Math.Round(_moveFrom.Y + (_moveTo.Y - _moveFrom.Y) * eased));
			if (progress >= 1) _moveStarted = 0;
		}

		if (IsCountingDown)
		{
			_remaining -= elapsed;
			if (ProgressBar.RenderTransform is ScaleTransform scale) scale.ScaleX = Math.Max(0, _remaining / _duration);
			if (_remaining <= 0) Dismiss();
		}

		if (!IsCountingDown && _moveStarted == 0) _timer.Stop();
	}

	private void Dismiss()
	{
		if (_closing) return;
		_closing = true;
		_fade.Duration = FadeOut;
		_fade.Easing = new CubicEaseIn();
		Opacity = 0;
		DispatcherTimer.RunOnce(Close, FadeOut);
	}

	private void Pause_PointerEntered(object? sender, PointerEventArgs e)
	{
		_paused = true;
	}

	private void Resume_PointerExited(object? sender, PointerEventArgs e)
	{
		_paused = false;
		Wake();
	}

	private void Close_Click(object? sender, RoutedEventArgs e)
	{
		Dismiss();
	}
}
