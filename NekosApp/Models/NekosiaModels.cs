using System.Text.Json.Serialization;

namespace AnimeImages.Models;

internal sealed class NekosiaResponse
{
	[JsonPropertyName("id")] public string? Id { get; set; }
	[JsonPropertyName("colors")] public Colors? Colors { get; set; }
	[JsonPropertyName("image")] public ImageUrls? Image { get; set; }
	[JsonPropertyName("category")] public string? Category { get; set; }
	[JsonPropertyName("tags")] public string[]? Tags { get; set; }
	[JsonPropertyName("anime")] public Anime? Anime { get; set; }
	[JsonPropertyName("source")] public Source? Source { get; set; }
	[JsonPropertyName("attribution")] public Attribution? Attribution { get; set; }
}

internal sealed record Colors(
	[property: JsonPropertyName("main")] string? Main,
	[property: JsonPropertyName("palette")]
	string[]? Palette
);

internal sealed record ImageUrls(
	[property: JsonPropertyName("original")]
	ImageDetail? Original,
	[property: JsonPropertyName("compressed")]
	ImageDetail? Compressed
);

internal sealed record ImageDetail(
	[property: JsonPropertyName("url")] string? Url
);

internal sealed record Anime(
	[property: JsonPropertyName("title")] string? Title,
	[property: JsonPropertyName("character")]
	string? Character
);

internal sealed record Source(
	[property: JsonPropertyName("url")] string? Url
);

internal sealed record Attribution(
	[property: JsonPropertyName("copyright")]
	string? Copyright
);
