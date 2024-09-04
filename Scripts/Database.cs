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

		using SQLiteCommand command = new(@"CREATE TABLE IF NOT EXISTS ImageIds (Id TEXT PRIMARY KEY, FetchDate DATETIME DEFAULT CURRENT_TIMESTAMP)", _database);
		command.ExecuteNonQuery();
	}

	public static void SaveImageIdToDatabase(string imageId)
	{
		if (_database is not { State: ConnectionState.Open }) return;

		using SQLiteCommand command = new("INSERT OR IGNORE INTO ImageIds (Id) VALUES (@Id)", _database);
		command.Parameters.AddWithValue("@Id", imageId);
		command.ExecuteNonQuery();
	}
}
