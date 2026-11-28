namespace AnimeImages.Models;

public sealed record ImageCategory(string Name, string Tag)
{

	public static IReadOnlyList<ImageCategoryGroup> Groups { get; } =
	[
		new("Animals",
		[
			[new ImageCategory("Catgirl", "catgirl"), new ImageCategory("Foxgirl", "foxgirl"), new ImageCategory("Wolfgirl", "wolfgirl")],
			[new ImageCategory("Animal ears", "animal-ears"), new ImageCategory("Tail", "tail"), new ImageCategory("Tail with ribbon", "tail-with-ribbon")],
			[new ImageCategory("Tail from under skirt", "tail-from-under-skirt"), new ImageCategory("Cuteness is justice", "cuteness-is-justice")]
		]),
		new("Clothing and Appearance",
		[
			[new ImageCategory("Uniform", "uniform"), new ImageCategory("Maid uniform", "maid-uniform"), new ImageCategory("Sailor uniform", "sailor-uniform")],
			[new ImageCategory("Maid", "maid"), new ImageCategory("Hoodie", "hoodie"), new ImageCategory("Headphones", "headphones")],
			[new ImageCategory("Thigh high socks", "thigh-high-socks"), new ImageCategory("Knee high socks", "knee-high-socks")],
			[new ImageCategory("Black tights", "black-tights"), new ImageCategory("White tights", "white-tights")],
			[new ImageCategory("Blonde", "blonde"), new ImageCategory("Blue hair", "blue-hair"), new ImageCategory("White hair", "white-hair")],
			[new ImageCategory("Long hair", "long-hair"), new ImageCategory("Ribbon", "ribbon")],
			[new ImageCategory("Blue eyes", "blue-eyes"), new ImageCategory("Purple eyes", "purple-eyes"), new ImageCategory("Heterochromia", "heterochromia")],
			[new ImageCategory("Young girl", "young-girl")]
		]),
		new("Other Images",
		[
			[new ImageCategory("Cute", "cute"), new ImageCategory("Girl", "girl"), new ImageCategory("Wink", "wink"), new ImageCategory("VTuber", "vtuber")],
			[new ImageCategory("W sitting", "w-sitting"), new ImageCategory("Valentine", "valentine"), new ImageCategory("Lying down", "lying-down")],
			[new ImageCategory("Blue Archive", "blue-archive"), new ImageCategory("Hands forming a heart", "hands-forming-a-heart")]
		])
	];

	public static IReadOnlyList<ImageCategory> All { get; } =
		Groups.SelectMany(group => group.Rows).SelectMany(row => row).ToArray();

	public override string ToString()
	{
		return Name;
	}
}

public sealed record ImageCategoryGroup(string Title, IReadOnlyList<IReadOnlyList<ImageCategory>> Rows);
