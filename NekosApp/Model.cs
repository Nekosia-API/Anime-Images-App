using Newtonsoft.Json;

namespace AnimeImages;

internal class NekosiaResponse
{
	// [JsonProperty("success")] internal bool Success { get; set; }
	// [JsonProperty("status")] internal int Status { get; set; }
	// [JsonProperty("key")] internal string? Key { get; set; }
	// [JsonProperty("count")] internal int Count { get; set; }
	[JsonProperty("id")] internal string? Id { get; set; }
	[JsonProperty("colors")] internal Colors? Colors { get; set; }
	[JsonProperty("image")] internal ImageUrls? Image { get; set; }
	// [JsonProperty("metadata")] internal Metadata? Metadata { get; set; }
	[JsonProperty("category")] internal string? Category { get; set; }
	[JsonProperty("tags")] internal string[]? Tags { get; set; }
	// [JsonProperty("rating")] internal string? Rating { get; set; }
	[JsonProperty("anime")] internal Anime? Anime { get; set; }
	[JsonProperty("source")] internal Source? Source { get; set; }
	[JsonProperty("attribution")] internal Attribution? Attribution { get; set; }
}

internal class Colors
{
	[JsonProperty("main")] internal string? Main { get; set; }
	[JsonProperty("palette")] internal string[]? Palette { get; set; }
}

internal class ImageUrls
{
	[JsonProperty("original")] internal ImageDetail? Original { get; set; }
	// [JsonProperty("compressed")] internal ImageDetail? Compressed { get; set; }
}

internal class ImageDetail
{
	[JsonProperty("url")] internal string? Url { get; set; }
	// [JsonProperty("extension")] internal string? Extension { get; set; }
}

// internal class Metadata
// {
	// [JsonProperty("original")] internal ImageMetadata? Original { get; set; }
	// [JsonProperty("compressed")] internal ImageMetadata? Compressed { get; set; }
// }

// internal class ImageMetadata
// {
	// [JsonProperty("width")] internal int Width { get; set; }
	// [JsonProperty("height")] internal int Height { get; set; }
	// [JsonProperty("size")] internal int Size { get; set; }
	// [JsonProperty("extension")] internal string? Extension { get; set; }
// }

internal class Anime
{
	[JsonProperty("title")] internal string? Title { get; set; }
	[JsonProperty("character")] internal string? Character { get; set; }
}

internal class Source
{
	[JsonProperty("url")] internal string? Url { get; set; }
	// [JsonProperty("direct")] internal string? Direct { get; set; }
}

internal class Attribution
{
	// [JsonProperty("artist")] internal Artist? Artist { get; set; }
	[JsonProperty("copyright")] internal string? Copyright { get; set; }
}

// internal class Artist
// {
	// [JsonProperty("username")] internal string? Username { get; set; }
	// [JsonProperty("profile")] internal string? Profile { get; set; }
// }
