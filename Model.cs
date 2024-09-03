public class NekosiaResponse
{
	public bool Success { get; set; }
	public int Status { get; set; }
	public string Key { get; set; }
	public int Count { get; set; }
	public string Id { get; set; }
	public Colors Colors { get; set; }
	public ImageUrls Image { get; set; }
	public Metadata Metadata { get; set; }
	public string Category { get; set; }
	public string[] Tags { get; set; }
	public string Rating { get; set; }
	public Anime Anime { get; set; }
	public Source Source { get; set; }
	public Attribution Attribution { get; set; }
}

public class Colors
{
	public string Main { get; set; }
	public string[] Palette { get; set; }
}

public class ImageUrls
{
	public ImageDetail Original { get; set; }
	public ImageDetail Compressed { get; set; }
}

public class ImageDetail
{
	public string Url { get; set; }
	public string Extension { get; set; }
}

public class Metadata
{
	public ImageMetadata Original { get; set; }
	public ImageMetadata Compressed { get; set; }
}

public class ImageMetadata
{
	public int Width { get; set; }
	public int Height { get; set; }
	public int Size { get; set; }
	public string Extension { get; set; }
}

public class Anime
{
	public string Title { get; set; }
	public string Character { get; set; }
}

public class Source
{
	public string Url { get; set; }
	public string Direct { get; set; }
}

public class Attribution
{
	public Artist Artist { get; set; }
	public string Copyright { get; set; }
}

public class Artist
{
	public string Username { get; set; }
	public string Profile { get; set; }
}
