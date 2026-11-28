using System.Globalization;
using AnimeImages.Core;
using Microsoft.Data.Sqlite;

namespace AnimeImages.Data.Repositories;

internal static class BrowserHistoryRepository
{
	private static readonly Lock Lock = new();
	private static SqliteConnection? _connection;

	internal static void Initialize()
	{
		lock (Lock)
		{
			if (_connection != null) return;

			var connection = new SqliteConnection(new SqliteConnectionStringBuilder
			{
				DataSource = Path.Combine(Program.AppData, "browser_history.db"),
				ForeignKeys = true,
				Pooling = false
			}.ToString());
			connection.Open();
			_connection = connection;

			Execute("PRAGMA journal_mode=WAL");
			Execute("PRAGMA synchronous=NORMAL");
			Execute("PRAGMA mmap_size=268435456");
			Execute("""
			        CREATE TABLE IF NOT EXISTS urls (
			        	id INTEGER PRIMARY KEY AUTOINCREMENT,
			        	url TEXT NOT NULL UNIQUE,
			        	title TEXT,
			        	visit_count INTEGER DEFAULT 1,
			        	typed_count INTEGER DEFAULT 0,
			        	last_visit_time INTEGER NOT NULL,
			        	hidden INTEGER DEFAULT 0
			        );
			        CREATE TABLE IF NOT EXISTS visits (
			        	id INTEGER PRIMARY KEY AUTOINCREMENT,
			        	url_id INTEGER NOT NULL,
			        	visit_time INTEGER NOT NULL,
			        	from_visit INTEGER,
			        	transition INTEGER DEFAULT 0,
			        	FOREIGN KEY (url_id) REFERENCES urls(id) ON DELETE CASCADE
			        );
			        CREATE TABLE IF NOT EXISTS favicons (
			        	id INTEGER PRIMARY KEY AUTOINCREMENT,
			        	url TEXT NOT NULL UNIQUE,
			        	image_data BLOB,
			        	last_updated INTEGER NOT NULL
			        );
			        CREATE TABLE IF NOT EXISTS icon_mapping (
			        	id INTEGER PRIMARY KEY AUTOINCREMENT,
			        	page_url_id INTEGER NOT NULL,
			        	icon_id INTEGER NOT NULL,
			        	FOREIGN KEY (page_url_id) REFERENCES urls(id) ON DELETE CASCADE,
			        	FOREIGN KEY (icon_id) REFERENCES favicons(id) ON DELETE CASCADE,
			        	UNIQUE(page_url_id, icon_id)
			        );
			        DROP INDEX IF EXISTS idx_urls_url;
			        DROP INDEX IF EXISTS idx_favicons_url;
			        DROP INDEX IF EXISTS idx_icon_mapping_page;
			        CREATE INDEX IF NOT EXISTS idx_urls_last_visit ON urls(last_visit_time DESC);
			        CREATE INDEX IF NOT EXISTS idx_visits_url_id ON visits(url_id);
			        CREATE INDEX IF NOT EXISTS idx_visits_time ON visits(visit_time DESC);
			        CREATE INDEX IF NOT EXISTS idx_icon_mapping_icon ON icon_mapping(icon_id);
			        """);
		}
	}

	internal static void Shutdown()
	{
		lock (Lock)
		{
			_connection?.Dispose();
			_connection = null;
		}
	}

	internal static long AddVisit(string url, string title)
	{
		lock (Lock)
		{
			if (_connection == null) return -1;

			using SqliteTransaction transaction = _connection.BeginTransaction();
			long visitTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			long urlId;
			using (SqliteCommand command = Command("""
			                                       INSERT INTO urls (url, title, visit_count, last_visit_time)
			                                       VALUES (@url, @title, 1, @time)
			                                       ON CONFLICT(url) DO UPDATE SET title = excluded.title, visit_count = visit_count + 1, last_visit_time = excluded.last_visit_time
			                                       RETURNING id
			                                       """, ("@url", url), ("@title", title), ("@time", visitTime)))
			{
				urlId = Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
			}

			Execute("INSERT INTO visits (url_id, visit_time) VALUES (@id, @time)", ("@id", urlId), ("@time", visitTime));
			transaction.Commit();
			return urlId;
		}
	}

	internal static List<HistoryEntry> GetHistory(int limit = 1000)
	{
		lock (Lock)
		{
			var history = new List<HistoryEntry>();
			if (_connection == null) return history;

			using (SqliteCommand command = Command("""
			                                       SELECT u.id, u.url, u.title, u.visit_count, u.last_visit_time,
			                                       	(SELECT im.icon_id FROM icon_mapping im WHERE im.page_url_id = u.id ORDER BY im.id DESC LIMIT 1)
			                                       FROM urls u
			                                       WHERE u.hidden = 0
			                                       ORDER BY u.last_visit_time DESC
			                                       LIMIT @limit
			                                       """, ("@limit", limit)))
			using (SqliteDataReader reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					history.Add(new HistoryEntry
					{
						Id = reader.GetInt64(0),
						Url = reader.GetString(1),
						Title = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
						VisitCount = reader.GetInt32(3),
						LastVisitTime = DateTimeOffset.FromUnixTimeSeconds(reader.GetInt64(4)).LocalDateTime,
						FaviconId = reader.IsDBNull(5) ? null : reader.GetInt64(5)
					});
				}
			}

			var icons = new Dictionary<long, byte[]?>();
			using SqliteCommand iconCommand = Command("SELECT image_data FROM favicons WHERE id = @id", ("@id", 0L));
			foreach (HistoryEntry entry in history)
			{
				if (entry.FaviconId is not { } id) continue;
				if (!icons.TryGetValue(id, out byte[]? data))
				{
					iconCommand.Parameters["@id"].Value = id;
					icons[id] = data = iconCommand.ExecuteScalar() as byte[];
				}

				entry.FaviconData = data;
			}

			return history;
		}
	}

	internal static (int UrlCount, int TotalVisits, int FaviconCount) GetHistoryStats()
	{
		lock (Lock)
		{
			if (_connection == null) return (0, 0, 0);

			using SqliteCommand command = Command("""
			                                      SELECT COUNT(*), COALESCE(SUM(visit_count), 0),
			                                      	(SELECT COUNT(DISTINCT im.page_url_id) FROM icon_mapping im JOIN urls p ON im.page_url_id = p.id WHERE p.hidden = 0)
			                                      FROM urls
			                                      WHERE hidden = 0
			                                      """);
			using SqliteDataReader reader = command.ExecuteReader();
			return reader.Read() ? (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2)) : (0, 0, 0);
		}
	}

	internal static void ClearHistory()
	{
		lock (Lock)
		{
			if (_connection == null) return;

			using SqliteTransaction transaction = _connection.BeginTransaction();
			Execute("DELETE FROM icon_mapping; DELETE FROM visits; DELETE FROM urls;");
			transaction.Commit();
		}
	}

	internal static byte[]? LinkCachedFavicon(long urlId, string faviconUrl)
	{
		lock (Lock)
		{
			if (_connection == null) return null;

			long iconId;
			byte[] data;
			using (SqliteCommand command = Command("SELECT id, image_data FROM favicons WHERE url = @url", ("@url", faviconUrl)))
			using (SqliteDataReader reader = command.ExecuteReader())
			{
				if (!reader.Read() || reader.IsDBNull(1)) return null;
				iconId = reader.GetInt64(0);
				data = reader.GetFieldValue<byte[]>(1);
			}

			MapIcon(urlId, iconId);
			return data;
		}
	}

	internal static void SaveFavicon(long urlId, string faviconUrl, byte[] imageData)
	{
		lock (Lock)
		{
			if (_connection == null) return;

			using SqliteTransaction transaction = _connection.BeginTransaction();
			long iconId;
			using (SqliteCommand command = Command("""
			                                       INSERT INTO favicons (url, image_data, last_updated)
			                                       VALUES (@url, @data, @time)
			                                       ON CONFLICT(url) DO UPDATE SET image_data = excluded.image_data, last_updated = excluded.last_updated
			                                       RETURNING id
			                                       """, ("@url", faviconUrl), ("@data", imageData), ("@time", DateTimeOffset.UtcNow.ToUnixTimeSeconds())))
			{
				iconId = Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
			}

			MapIcon(urlId, iconId);
			transaction.Commit();
		}
	}

	internal static void ClearFavicons()
	{
		lock (Lock)
		{
			if (_connection == null) return;

			using SqliteTransaction transaction = _connection.BeginTransaction();
			Execute("DELETE FROM icon_mapping; DELETE FROM favicons;");
			transaction.Commit();
		}
	}

	private static void MapIcon(long urlId, long iconId)
	{
		Execute("""
		        INSERT OR IGNORE INTO icon_mapping (page_url_id, icon_id)
		        SELECT @page, @icon WHERE EXISTS (SELECT 1 FROM urls WHERE id = @page)
		        """, ("@page", urlId), ("@icon", iconId));
	}

	private static SqliteCommand Command(string sql, params ReadOnlySpan<(string Name, object Value)> parameters)
	{
		SqliteCommand command = _connection!.CreateCommand();
		command.CommandText = sql;
		foreach ((string name, object value) in parameters) command.Parameters.AddWithValue(name, value);
		return command;
	}

	private static void Execute(string sql, params ReadOnlySpan<(string Name, object Value)> parameters)
	{
		using SqliteCommand command = Command(sql, parameters);
		command.ExecuteNonQuery();
	}
}

internal sealed class HistoryEntry
{
	public long Id { get; set; }
	public string Url { get; set; } = string.Empty;
	public string Title { get; set; } = string.Empty;
	public int VisitCount { get; set; }
	public DateTime LastVisitTime { get; set; }
	public long? FaviconId { get; set; }
	public byte[]? FaviconData { get; set; }
}
