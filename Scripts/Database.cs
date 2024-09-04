using System.Data;
using System.Data.SQLite;

namespace NekoImages.Scripts;

internal static class Database
{
	private static readonly string ConnectionString = $"Data Source={Path.Combine(Program.AppData, "ids.db")};Version=3;";
	private static SQLiteConnection? _database;

	public static void InitializeDatabase()
	{
		if (_database != null) return;

		_database = new SQLiteConnection(ConnectionString);
		_database.Open();

		using SQLiteCommand command = new(@"CREATE TABLE IF NOT EXISTS ImageIds (
                                                Id TEXT PRIMARY KEY, 
                                                ImageUrl TEXT, 
                                                BooruUrl TEXT, 
                                                FetchDate DATETIME DEFAULT CURRENT_TIMESTAMP)",
			_database);
		command.ExecuteNonQuery();
	}

	public static void SaveImageIdToDatabase(string imageId, string imageUrl, string booruUrl)
	{
		if (_database is not { State: ConnectionState.Open }) return;

		using SQLiteCommand command = new("INSERT OR IGNORE INTO ImageIds (Id, ImageUrl, BooruUrl) VALUES (@Id, @ImageUrl, @BooruUrl)", _database);
		command.Parameters.AddWithValue("@Id", imageId);
		command.Parameters.AddWithValue("@ImageUrl", imageUrl);
		command.Parameters.AddWithValue("@BooruUrl", booruUrl);
		command.ExecuteNonQuery();
	}

	public static List<(string Id, string ImageUrl, string BooruUrl, DateTime FetchDate)> GetAllImageIds()
	{
		List<(string Id, string ImageUrl, string BooruUrl, DateTime FetchDate)> result = [];

		if (_database is not { State: ConnectionState.Open }) return result;

		using SQLiteCommand command = new("SELECT Id, ImageUrl, BooruUrl, FetchDate FROM ImageIds", _database);
		using SQLiteDataReader reader = command.ExecuteReader();

		while (reader.Read())
		{
			string id = reader.GetString(0);
			string imageUrl = reader.GetString(1);
			string booruUrl = reader.GetString(2);
			DateTime fetchDate = reader.GetDateTime(3);
			result.Add((id, imageUrl, booruUrl, fetchDate));
		}

		return result;
	}
}
