using System.Data;
using System.Data.SQLite;

namespace AnimeImages.Database;

internal static class IdsDatabase
{
	private static readonly string ConnectionString = $"Data Source={Path.Combine(Program.AppData, "ids.db")};Version=3;";
	private static SQLiteConnection? _database;
	private static readonly object _lock = new();

	internal static void Initialize()
	{
		lock (_lock)
		{
			if (_database != null) return;

			_database = new SQLiteConnection(ConnectionString);
			_database.Open();

			using SQLiteCommand command = new(@"CREATE TABLE IF NOT EXISTS ImageIds (
	                                                Id TEXT PRIMARY KEY, 
	                                                ImageUrl TEXT, 
	                                                BooruUrl TEXT, 
	                                                MainColor TEXT,
	                                                ColorPalette TEXT,
	                                                FetchDate DATETIME DEFAULT CURRENT_TIMESTAMP)",
				_database);
			command.ExecuteNonQuery();
		}
	}

	internal static void SaveImageIdToDatabase(string imageId, string imageUrl, string booruUrl, string mainColor, string[] colorPalette)
	{
		lock (_lock)
		{
			if (_database is not { State: ConnectionState.Open }) return;

			var paletteString = string.Join(",", colorPalette);

			using SQLiteCommand command = new("INSERT OR IGNORE INTO ImageIds (Id, ImageUrl, BooruUrl, MainColor, ColorPalette) VALUES (@Id, @ImageUrl, @BooruUrl, @MainColor, @ColorPalette)", _database);
			command.Parameters.AddWithValue("@Id", imageId);
			command.Parameters.AddWithValue("@ImageUrl", imageUrl);
			command.Parameters.AddWithValue("@BooruUrl", booruUrl);
			command.Parameters.AddWithValue("@MainColor", mainColor);
			command.Parameters.AddWithValue("@ColorPalette", paletteString);
			command.ExecuteNonQuery();
		}
	}

	internal static List<(string Id, string ImageUrl, string BooruUrl, string MainColor, string[] ColorPalette, DateTime FetchDate)> GetAllImageIds()
	{
		lock (_lock)
		{
			List<(string Id, string ImageUrl, string BooruUrl, string MainColor, string[] ColorPalette, DateTime FetchDate)> result = [];

			if (_database is not { State: ConnectionState.Open }) return result;

			using SQLiteCommand command = new("SELECT Id, ImageUrl, BooruUrl, MainColor, ColorPalette, FetchDate FROM ImageIds", _database);
			using SQLiteDataReader? reader = command.ExecuteReader();

			while (reader.Read())
			{
				var id = reader.GetString(0);
				var imageUrl = reader.GetString(1);
				var booruUrl = reader.GetString(2);
				var mainColor = reader.IsDBNull(3) ? null : reader.GetString(3);
				var paletteString = reader.IsDBNull(4) ? null : reader.GetString(4);
				var colorPalette = paletteString?.Split(',');
				DateTime fetchDate = reader.GetDateTime(5);

				result.Add((id, imageUrl, booruUrl, mainColor, colorPalette, fetchDate)!);
			}

			return result;
		}
	}
}
