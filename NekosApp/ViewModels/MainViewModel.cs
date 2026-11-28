using System.Windows.Input;
using AnimeImages.Core;
using AnimeImages.Models;
using AnimeImages.Services;
using Avalonia.Media;

namespace AnimeImages.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
	private readonly CancellationTokenSource _lifetime = new();
	private readonly HashSet<Task> _operations = [];
	private IBrush _accent = new SolidColorBrush(Color.Parse("#1D3456"));
	private IBrush _accentForeground = Brushes.White;
	private string _anime = "Waiting...", _character = "Waiting...", _tags = "Waiting...", _copyright = "Waiting...";
	private bool _busy, _hasImage;
	private string _category = "Waiting...";
	private bool _disposed;
	private CancellationTokenSource? _request;
	private string _sourceDisplay = "Waiting...", _booruDisplay = "Waiting...";
	private string _status = "Choose a category to discover your next illustration.";

	public MainViewModel()
	{
		CategoryGroups = ImageCategory.Groups.Select(group => new CategoryGroupViewModel(group.Title,
			group.Rows.Select(row => new CategoryRowViewModel(row.Select(category => new CategoryButtonViewModel(category.Name,
				new AsyncCommand(_ => LoadAsync(category.Tag), ReportError))).ToArray())).ToArray())).ToArray();
	}

	internal NekosiaResponse? CurrentImage { get; private set; }
	public Func<string, CancellationToken, Task>? DisplayPageAsync { get; set; }
	public IReadOnlyList<CategoryGroupViewModel> CategoryGroups { get; }
	public string Status
	{
		get => _status;
		private set => Set(ref _status, value);
	}
	public bool IsBusy
	{
		get => _busy;
		private set => Set(ref _busy, value);
	}
	public bool HasImage
	{
		get => _hasImage;
		private set => Set(ref _hasImage, value);
	}
	public string Category
	{
		get => _category;
		private set => Set(ref _category, value);
	}
	public string Anime
	{
		get => _anime;
		private set => Set(ref _anime, value);
	}
	public string Character
	{
		get => _character;
		private set => Set(ref _character, value);
	}
	public string Tags
	{
		get => _tags;
		private set => Set(ref _tags, value);
	}
	public string Copyright
	{
		get => _copyright;
		private set => Set(ref _copyright, value);
	}
	public IBrush Accent
	{
		get => _accent;
		private set => Set(ref _accent, value);
	}
	public IBrush AccentForeground
	{
		get => _accentForeground;
		private set => Set(ref _accentForeground, value);
	}
	public IBrush HeadingAccent => HasImage ? Accent : Brushes.White;
	public string SourceDisplay
	{
		get => _sourceDisplay;
		private set => Set(ref _sourceDisplay, value);
	}
	public string BooruDisplay
	{
		get => _booruDisplay;
		private set => Set(ref _booruDisplay, value);
	}
	public string? SourceUrl => CurrentImage?.Source?.Url;
	public string? ImageId => CurrentImage?.Id;
	public string? BooruTooltip => CurrentImage == null ? null : $"If you want to add images to folders, comment on them, etc., register with the Nekosia service. Image ID: {CurrentImage.Id}";

	public void Dispose()
	{
		if (_disposed) return;
		_disposed = true;
		_lifetime.Cancel();
		_request?.Cancel();
		_lifetime.Dispose();
	}

	public event Action<Exception>? OperationFailed;

	public Task LoadAsync(string category)
	{
		if (_disposed || _lifetime.IsCancellationRequested) return Task.CompletedTask;
		Task operation = LoadCoreAsync(category);
		_operations.Add(operation);
		_ = RemoveWhenCompleteAsync(operation);
		return operation;
	}

	private async Task RemoveWhenCompleteAsync(Task operation)
	{
		try
		{
			await operation;
		}
		finally
		{
			_operations.Remove(operation);
		}
	}

	private async Task LoadCoreAsync(string category)
	{
		_request?.Cancel();
		using var request = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
		_request = request;
		IsBusy = true;
		Status = "Finding a little inspiration...";
		try
		{
			NekosiaResponse response = await NekosiaService.FetchAsync(string.IsNullOrEmpty(category) ? "catgirl" : category, request.Token);
			await DisplayAsync(response, request.Token);
		}
		catch (OperationCanceledException) when (request.IsCancellationRequested)
		{
		}
		catch (Exception ex)
		{
			ReportError(ex);
		}
		finally
		{
			if (ReferenceEquals(_request, request))
			{
				_request = null;
				IsBusy = false;
			}
		}
	}

	internal async Task DisplayAsync(NekosiaResponse response, CancellationToken cancellationToken = default)
	{
		NekosiaService.Validate(response);
		string url = await NekosiaService.CreateImagePageAsync(response, cancellationToken);
		cancellationToken.ThrowIfCancellationRequested();
		if (DisplayPageAsync != null) await DisplayPageAsync(url, cancellationToken);
		CurrentImage = response;
		Category = response.Category?.ToUpperInvariant() ?? "-";
		Anime = response.Anime?.Title ?? "-";
		Character = response.Anime?.Character ?? "-";
		Tags = response.Tags is { Length: > 0 } ? string.Join(", ", response.Tags) : "-";
		Copyright = response.Attribution?.Copyright ?? "Nekosia API does not claim any copyrights to any illustrations.";
		SourceDisplay = response.Source?.Url is { } source
			? source.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? source[8..]
			: source.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? source[7..] : source
			: "N/A";
		BooruDisplay = "View in Nekosia Booru (recommended)";
		if (Color.TryParse(response.Colors?.Main, out Color color))
		{
			Accent = new SolidColorBrush(color);
			AccentForeground = 0.299 * color.R + 0.587 * color.G + 0.114 * color.B > 128 ? Brushes.Black : Brushes.White;
		}

		HasImage = true;
		Raise(nameof(HeadingAccent));
		Raise(nameof(SourceUrl));
		Raise(nameof(ImageId));
		Raise(nameof(BooruTooltip));
		Status = "Ready for another discovery.";
	}

	public void ReportError(Exception ex)
	{
		Program.Logger.Error(ex, "Image operation failed");
		Status = ex is TaskCanceledException ? "The request timed out. Try again." : $"Unable to load image: {ex.Message}";
		OperationFailed?.Invoke(ex);
	}

	public async Task StopAsync()
	{
		_lifetime.Cancel();
		_request?.Cancel();
		await Task.WhenAll(_operations.ToArray());
	}
}

public sealed record CategoryGroupViewModel(string Title, IReadOnlyList<CategoryRowViewModel> Rows);

public sealed record CategoryRowViewModel(IReadOnlyList<CategoryButtonViewModel> Buttons);

public sealed record CategoryButtonViewModel(string Name, ICommand Command);
