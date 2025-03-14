using System.Data;
using System.Data.SQLite;
using System.Globalization;

namespace AnimeImages.Database;

internal static class HistoryDatabase
{
	internal static readonly string DatabasePath = Path.Combine(Program.AppData, "history.db");
	private static readonly string HistoryConnectionString = $"Data Source={DatabasePath};Version=3;";
	private static SQLiteConnection? _historyDatabase;

	internal static void Initialize()
	{
		if (_historyDatabase != null) return;

		_historyDatabase = new SQLiteConnection(HistoryConnectionString);
		_historyDatabase.Open();

		using SQLiteCommand command = new("""
		                                  CREATE TABLE IF NOT EXISTS History (
		                                  Id INTEGER PRIMARY KEY AUTOINCREMENT, 
		                                  Url TEXT NOT NULL, 
		                                  Title TEXT, 
		                                  VisitDate DATETIME DEFAULT CURRENT_TIMESTAMP,
		                                  FaviconPath TEXT)
		                                  """,
			_historyDatabase);
		command.ExecuteNonQuery();
	}

	internal static void SaveHistory(string url, string title, string faviconPath)
	{
		if (_historyDatabase is not { State: ConnectionState.Open }) return;

		string formattedDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture);

		using SQLiteCommand command = new("INSERT INTO History (Url, Title, VisitDate, FaviconPath) VALUES (@Url, @Title, @VisitDate, @FaviconPath)", _historyDatabase);
		command.Parameters.AddWithValue("@Url", url);
		command.Parameters.AddWithValue("@Title", title);
		command.Parameters.AddWithValue("@VisitDate", formattedDate);
		command.Parameters.AddWithValue("@FaviconPath", faviconPath);
		command.ExecuteNonQuery();
	}

	internal static List<(string Url, string Title, DateTime VisitDate, string FaviconPath)> GetHistory()
	{
		List<(string Url, string Title, DateTime VisitDate, string FaviconPath)> history = [];

		if (_historyDatabase is not { State: ConnectionState.Open }) return history;

		using SQLiteCommand command = new("SELECT Url, Title, VisitDate, FaviconPath FROM History ORDER BY VisitDate DESC", _historyDatabase);
		using SQLiteDataReader reader = command.ExecuteReader();

		while (reader.Read())
		{
			string url = reader.GetString(0);
			string title = reader.GetString(1);
			DateTime visitDate = reader.GetDateTime(2);
			string faviconPath = reader.GetString(3);
			history.Add((url, title, visitDate, faviconPath));
		}

		return history;
	}

	internal static void Disconnect()
	{
		if (_historyDatabase is not { State: ConnectionState.Open }) return;
		_historyDatabase.Close();
		_historyDatabase.Dispose();
		_historyDatabase = null;
	}
}
