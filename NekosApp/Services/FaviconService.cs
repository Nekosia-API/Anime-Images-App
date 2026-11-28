using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using AnimeImages.Core;
using AnimeImages.Data.Repositories;

namespace AnimeImages.Services;

internal static partial class FaviconService
{
	private const int MaxIconBytes = 1024 * 1024;
	private const int MaxHtmlBytes = 32 * 1024;
	private static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(30);
	private static readonly ConcurrentDictionary<string, Lazy<Task<byte[]?>>> Pending = new(StringComparer.OrdinalIgnoreCase);
	private static readonly ConcurrentDictionary<string, long> Failed = new(StringComparer.OrdinalIgnoreCase);

	internal static Task<byte[]?> GetAsync(string pageUrl, long urlId)
	{
		if (!Uri.TryCreate(pageUrl, UriKind.Absolute, out Uri? uri) || !IsWeb(uri)) return Task.FromResult<byte[]?>(null);
		return Task.Run(() => LoadAsync(uri, urlId));
	}

	internal static void ClearCache()
	{
		BrowserHistoryRepository.ClearFavicons();
		Failed.Clear();
	}

	private static async Task<byte[]?> LoadAsync(Uri page, long urlId)
	{
		string key = $"{page.Scheme}://{page.Authority}/favicon.ico";
		try
		{
			byte[]? cached = BrowserHistoryRepository.LinkCachedFavicon(urlId, key);
			if (cached != null) return cached;
			if (Failed.TryGetValue(key, out long failedAt) && Environment.TickCount64 - failedAt < RetryAfter.TotalMilliseconds)
				return null;

			Lazy<Task<byte[]?>> download = Pending.GetOrAdd(key, _ => new Lazy<Task<byte[]?>>(() => DownloadAsync(page)));
			try
			{
				byte[]? data = await download.Value;
				if (data == null) Failed[key] = Environment.TickCount64;
				else BrowserHistoryRepository.SaveFavicon(urlId, key, data);
				return data;
			}
			finally
			{
				Pending.TryRemove(new KeyValuePair<string, Lazy<Task<byte[]?>>>(key, download));
			}
		}
		catch (Exception ex)
		{
			Program.Logger.Warn(ex, "Failed to get favicon for {Url}", page);
			return null;
		}
	}

	private static async Task<byte[]?> DownloadAsync(Uri page)
	{
		var origin = new Uri($"{page.Scheme}://{page.Authority}/");
		foreach (string path in (string[])["favicon.ico", "favicon.png", "apple-touch-icon.png", "apple-touch-icon-precomposed.png"])
		{
			if (await TryDownloadIconAsync(new Uri(origin, path)) is { } data)
				return data;
		}

		return await DownloadFromHtmlAsync(page);
	}

	private static async Task<byte[]?> TryDownloadIconAsync(Uri uri)
	{
		try
		{
			using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
			using HttpResponseMessage response = await Program.NekoHttpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
			if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxIconBytes) return null;
			byte[] data = await ReadAtMostAsync(response.Content, MaxIconBytes + 1, timeout.Token);
			return data.Length <= MaxIconBytes && IsValidImageData(data) ? data : null;
		}
		catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException)
		{
			Program.Logger.Debug(ex, "Favicon source unavailable: {Url}", uri);
			return null;
		}
	}

	private static async Task<byte[]?> DownloadFromHtmlAsync(Uri page)
	{
		try
		{
			using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
			using HttpResponseMessage response = await Program.NekoHttpClient.GetAsync(page, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
			if (!response.IsSuccessStatusCode) return null;

			string html = Encoding.UTF8.GetString(await ReadAtMostAsync(response.Content, MaxHtmlBytes, timeout.Token));
			Match? link = IconLink().Matches(html).Select(match => IconHref().Match(match.Value)).FirstOrDefault(match => match.Success);
			if (link == null) return null;

			Uri baseUri = response.RequestMessage?.RequestUri ?? page;
			return Uri.TryCreate(baseUri, WebUtility.HtmlDecode(link.Groups[1].Value), out Uri? icon) && IsWeb(icon)
				? await TryDownloadIconAsync(icon)
				: null;
		}
		catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException or RegexMatchTimeoutException)
		{
			Program.Logger.Debug(ex, "Unable to read favicon link from {Url}", page);
			return null;
		}
	}

	private static async Task<byte[]> ReadAtMostAsync(HttpContent content, int limit, CancellationToken cancellationToken)
	{
		await using Stream stream = await content.ReadAsStreamAsync(cancellationToken);
		byte[] buffer = new byte[limit];
		int total = await stream.ReadAtLeastAsync(buffer, limit, false, cancellationToken);
		return buffer[..total];
	}

	private static bool IsWeb(Uri uri)
	{
		return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
	}

	private static bool IsValidImageData(ReadOnlySpan<byte> data)
	{
		return data.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47]) ||
		       data.StartsWith((ReadOnlySpan<byte>)[0x00, 0x00, 0x01, 0x00]) ||
		       data.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]) ||
		       data.StartsWith("GIF"u8) ||
		       data.StartsWith("BM"u8);
	}

	[GeneratedRegex("""<link\b[^>]*\brel\s*=\s*["'](?:shortcut )?icon["'][^>]*>""", RegexOptions.IgnoreCase, 1000)]
	private static partial Regex IconLink();

	[GeneratedRegex("""\bhref\s*=\s*["']([^"']+)["']""", RegexOptions.IgnoreCase, 1000)]
	private static partial Regex IconHref();
}
