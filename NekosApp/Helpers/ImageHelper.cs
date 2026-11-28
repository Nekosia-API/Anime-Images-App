using AnimeImages.Core;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace AnimeImages.Helpers;

internal static class ImageHelper
{
	public static Bitmap? TryDecode(byte[] data, int width)
	{
		try
		{
			using var stream = new MemoryStream(data);
			return Bitmap.DecodeToWidth(stream, width);
		}
		catch (Exception ex)
		{
			Program.Logger.Debug(ex, "Unable to decode image");
			return null;
		}
	}

	public static Bitmap LoadBitmapImage(Uri uri)
	{
		using Stream stream = uri.Scheme == "avares" ? AssetLoader.Open(uri) : File.OpenRead(uri.LocalPath);
		return new Bitmap(stream);
	}
}
