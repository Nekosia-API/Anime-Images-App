using Newtonsoft.Json;

namespace AnimeImages;

public class NekosiaResponse
{
	[JsonProperty("success")] public bool Success { get; set; }
	[JsonProperty("status")] public int Status { get; set; }
	[JsonProperty("key")] public string? Key { get; set; }
	[JsonProperty("count")] public int Count { get; set; }
	[JsonProperty("id")] public string? Id { get; set; }
	[JsonProperty("colors")] public Colors? Colors { get; set; }
	[JsonProperty("image")] public ImageUrls? Image { get; set; }
	[JsonProperty("metadata")] public Metadata? Metadata { get; set; }
	[JsonProperty("category")] public string? Category { get; set; }
	[JsonProperty("tags")] public string[]? Tags { get; set; }
	[JsonProperty("rating")] public string? Rating { get; set; }
	[JsonProperty("anime")] public Anime? Anime { get; set; }
	[JsonProperty("source")] public Source? Source { get; set; }
	[JsonProperty("attribution")] public Attribution? Attribution { get; set; }
}

public class Colors
{
	[JsonProperty("main")] public string? Main { get; set; }
	[JsonProperty("palette")] public string[]? Palette { get; set; }
}

public class ImageUrls
{
	[JsonProperty("original")] public ImageDetail? Original { get; set; }
	[JsonProperty("compressed")] public ImageDetail? Compressed { get; set; }
}

public class ImageDetail
{
	[JsonProperty("url")] public string? Url { get; set; }
	[JsonProperty("extension")] public string? Extension { get; set; }
}

public class Metadata
{
	[JsonProperty("original")] public ImageMetadata? Original { get; set; }
	[JsonProperty("compressed")] public ImageMetadata? Compressed { get; set; }
}

public class ImageMetadata
{
	[JsonProperty("width")] public int Width { get; set; }
	[JsonProperty("height")] public int Height { get; set; }
	[JsonProperty("size")] public int Size { get; set; }
	[JsonProperty("extension")] public string? Extension { get; set; }
}

public class Anime
{
	[JsonProperty("title")] public string? Title { get; set; }
	[JsonProperty("character")] public string? Character { get; set; }
}

public class Source
{
	[JsonProperty("url")] public string? Url { get; set; }
	[JsonProperty("direct")] public string? Direct { get; set; }
}

public class Attribution
{
	[JsonProperty("artist")] public Artist? Artist { get; set; }
	[JsonProperty("copyright")] public string? Copyright { get; set; }
}

public class Artist
{
	[JsonProperty("username")] public string? Username { get; set; }
	[JsonProperty("profile")] public string? Profile { get; set; }
}
