using System.Globalization;
using AnimeImages.Properties;

namespace AnimeImages.Scripts;

internal static class Utils
{
	internal static string HexToRgba(string hex, double alpha)
	{
		if (hex.StartsWith('#')) hex = hex[1..];
		if (hex.Length != 6) throw new ArgumentException(Resources.Utils_HexToRgba_ArgumentException, nameof(hex));

		ReadOnlySpan<char> hexSpan = hex;
		int r = int.Parse(hexSpan[..2], NumberStyles.HexNumber);
		int g = int.Parse(hexSpan[2..4], NumberStyles.HexNumber);
		int b = int.Parse(hexSpan[4..6], NumberStyles.HexNumber);

		return $"rgba({r}, {g}, {b}, {alpha.ToString(CultureInfo.InvariantCulture)})";
	}
}
