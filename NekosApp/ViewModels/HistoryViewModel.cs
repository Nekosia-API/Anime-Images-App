using System.Globalization;
using AnimeImages.Data.Repositories;
using AnimeImages.Helpers;
using Avalonia.Media.Imaging;

namespace AnimeImages.ViewModels;

public sealed class HistoryItem
{

	internal HistoryItem(HistoryEntry entry, Bitmap? favicon)
	{
		Url = entry.Url;
		Title = string.IsNullOrWhiteSpace(entry.Title) ? entry.Url : entry.Title;
		VisitDate = entry.LastVisitTime.ToString("G", CultureInfo.CurrentCulture);
		Favicon = favicon;
	}

	public string Url { get; }
	public string Title { get; }
	public string VisitDate { get; }
	public Bitmap? Favicon { get; }
}

public sealed class HistoryViewModel : ObservableObject, IDisposable
{
	private const int FaviconWidth = 48;
	private IReadOnlyList<HistoryItem> _all = [];
	private bool _busy;
	private bool _disposed;
	private int _generation;
	private IReadOnlyCollection<Bitmap?> _icons = [];
	private IReadOnlyList<HistoryItem> _items = [];
	private string _search = "";
	public IReadOnlyList<HistoryItem> Items
	{
		get => _items;
		private set
		{
			if (Set(ref _items, value)) Raise(nameof(Count));
		}
	}
	public string Search
	{
		get => _search;
		set
		{
			if (Set(ref _search, value ?? "")) ApplyFilter();
		}
	}
	public string Count => $"{Items.Count:N0} entries";
	public bool IsBusy
	{
		get => _busy;
		private set => Set(ref _busy, value);
	}

	public void Dispose()
	{
		if (_disposed) return;
		_disposed = true;
		_all = [];
		Items = [];
		Release(_icons);
		_icons = [];
	}

	public async Task LoadAsync()
	{
		int generation = ++_generation;
		IsBusy = true;
		try
		{
			(IReadOnlyList<HistoryItem> items, IReadOnlyCollection<Bitmap?> icons) = await Task.Run(Load);
			if (_disposed || generation != _generation)
			{
				Release(icons);
				return;
			}

			IReadOnlyCollection<Bitmap?> previous = _icons;
			_all = items;
			_icons = icons;
			ApplyFilter();
			Release(previous);
		}
		finally
		{
			if (generation == _generation) IsBusy = false;
		}
	}

	private static (IReadOnlyList<HistoryItem>, IReadOnlyCollection<Bitmap?>) Load()
	{
		var icons = new Dictionary<long, Bitmap?>();
		HistoryItem[] items = BrowserHistoryRepository.GetHistory().Select(entry =>
		{
			Bitmap? icon = null;
			if (entry is { FaviconId: { } id, FaviconData: { } data } && !icons.TryGetValue(id, out icon))
				icons[id] = icon = ImageHelper.TryDecode(data, FaviconWidth);
			return new HistoryItem(entry, icon);
		}).ToArray();
		return (items, icons.Values);
	}

	private void ApplyFilter()
	{
		Items = string.IsNullOrWhiteSpace(Search)
			? _all
			: _all.Where(item => item.Url.Contains(Search, StringComparison.OrdinalIgnoreCase) ||
			                     item.Title.Contains(Search, StringComparison.OrdinalIgnoreCase)).ToArray();
	}

	private static void Release(IEnumerable<Bitmap?> icons)
	{
		foreach (Bitmap? icon in icons) icon?.Dispose();
	}
}
