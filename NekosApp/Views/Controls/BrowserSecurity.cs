using System.Globalization;
using AnimeImages.Helpers;
using Avalonia.Controls;
using Avalonia.Media;

namespace AnimeImages.Views.Controls;

public partial class FullScreenBrowser
{
	private void UpdateSecurityDisplay(Uri uri)
	{
		bool local = uri.IsFile;
		bool secure = uri.Scheme == "https";
		string title = local ? "Local file" : secure ? "Connection is secure" : "Connection is not secure";
		IBrush brush = ResourceBrush(local ? "LocalFileColor" : secure ? "LinkActive" : "ErrorColor");
		Geometry geometry = ResourceGeometry(local ? "IconFile" : secure ? "IconLock" : "IconLockOpen");
		Security.IsVisible = true;
		securityIconPath.Foreground = brush;
		securityIconPath.Data = geometry;
		securityPopupIcon.Data = geometry;
		securityPopupIcon.Foreground = brush;
		txtSecurityTitle.Text = title;
		txtSecurityNoticeTitle.Text = title;
		txtSecurityUrl.Text = local ? $"Local file - {Path.GetFileName(uri.LocalPath)}" : $"Certificate is {(secure ? "valid" : "not valid")} - {uri.Host}";
		tooltipSecurityTitle.Content = txtSecurityUrl.Text;
		txtProtocol.Text = uri.Scheme.ToUpperInvariant();
		txtHost.Text = local ? "localhost" : uri.Host;
		txtPort.Text = local ? "N/A" : uri.Port.ToString(CultureInfo.InvariantCulture);
		txtFullUrl.Text = local ? uri.LocalPath : uri.AbsoluteUri;
		txtEngine.Text = EnvironmentInfo.BrowserEngine;
		txtBrowserVersion.Text = EnvironmentInfo.BrowserVersion();
		txtUserAgent.Text = Web.UserAgent;
		tabCertificate.Header = local ? "File Info" : "Certificate";
		tabCertificate.IsVisible = local || secure;
		txtSecurityNoticeDescription.Text = local
			? "This is a local file from your computer. The content is loaded directly from your hard drive."
			: secure
				? "Your information (for example, passwords or credit card numbers) is private when it is sent to this site."
				: "Your information is not private when it is sent to this site.";
		linkLearnMore.IsVisible = !local;
		linkLearnMore.Foreground = brush;
		if (!local) return;
		panelCertDetails.ItemsSource = null;
		var file = new FileInfo(uri.LocalPath);
		if (!file.Exists) return;
		panelCertDetails.ItemsSource = new CertificateDetail[]
		{
			new("File Path", file.FullName),
			new("File Name", file.Name),
			new("File Size", FormatFileSize(file.Length)),
			new("File Type", file.Extension.TrimStart('.').ToUpperInvariant()),
			new("Created", file.CreationTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)),
			new("Modified", file.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)),
			new("Read Only", file.IsReadOnly ? "Yes" : "No")
		};
	}

	private IBrush ResourceBrush(string key)
	{
		return (IBrush)(this.FindResource(key) ?? throw new InvalidOperationException($"Missing resource: {key}"));
	}

	private static string FormatFileSize(long bytes)
	{
		string[] units = ["bytes", "KB", "MB", "GB", "TB"];
		double size = bytes;
		int index = 0;
		while (size >= 1024 && index < units.Length - 1)
		{
			size /= 1024;
			index++;
		}

		return $"{size:0.##} {units[index]}";
	}
}
