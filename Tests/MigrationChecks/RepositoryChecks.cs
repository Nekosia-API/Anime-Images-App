using AnimeImages.Data.Repositories;

namespace AnimeImages.MigrationChecks;

internal static class RepositoryChecks
{
	internal static void Run(Action<bool, string> check)
	{
		check(ImageIdsRepository.GetImageCount() > 0, "Fetched images are stored");
		var image = ImageIdsRepository.GetAllImageIds()[0];
		check(ImageIdsRepository.GetImageUrlById(image.Id) == image.ImageUrl && image.FetchDate.Kind == DateTimeKind.Utc,
			"Stored images are read back with UTC dates");

		BrowserHistoryRepository.Initialize();
		var first = BrowserHistoryRepository.AddVisit("https://example.com/a", "First");
		var repeated = BrowserHistoryRepository.AddVisit("https://example.com/a", "Updated");
		var second = BrowserHistoryRepository.AddVisit("https://example.com/b", "Second");
		check(first == repeated && first != second, "Repeated visits reuse the address record");
		check(BrowserHistoryRepository.GetHistoryStats() == (2, 3, 0), "Visit statistics");

		const string icon = "https://example.com/favicon.ico";
		check(BrowserHistoryRepository.LinkCachedFavicon(first, icon) == null, "Missing favicon is not linked");
		BrowserHistoryRepository.SaveFavicon(first, icon, [1, 2, 3]);
		BrowserHistoryRepository.SaveFavicon(first, icon, [4, 5, 6]);
		check(BrowserHistoryRepository.LinkCachedFavicon(second, icon) is [4, 5, 6], "Favicon is shared between pages of a host");
		BrowserHistoryRepository.SaveFavicon(long.MaxValue, icon, [4, 5, 6]);
		var history = BrowserHistoryRepository.GetHistory();
		check(history.Count == 2 && history.All(entry => entry.FaviconData is [4, 5, 6]) &&
			ReferenceEquals(history[0].FaviconData, history[1].FaviconData), "History shares favicon data");
		check(history.Single(entry => entry.Id == first).Title == "Updated", "Latest title is kept");

		BrowserHistoryRepository.ClearFavicons();
		check(BrowserHistoryRepository.GetHistory().All(entry => entry.FaviconData == null), "Favicon cache clears");
		BrowserHistoryRepository.ClearHistory();
		check(BrowserHistoryRepository.GetHistory().Count == 0, "History clears");
	}
}
