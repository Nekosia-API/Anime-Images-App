using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using AnimeImages.Views.Controls;

namespace AnimeImages.MigrationChecks;

internal static class CertificateChecks
{
	internal static void Run(Action<bool, string> check)
	{
		using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
		var request = new CertificateRequest("CN=example.com, O=\"Example, Inc.\"", key, HashAlgorithmName.SHA256);
		var names = new SubjectAlternativeNameBuilder();
		names.AddDnsName("example.com");
		names.AddDnsName("www.example.com");
		request.CertificateExtensions.Add(names.Build());
		request.CertificateExtensions.Add(new X509AuthorityInformationAccessExtension(["http://ocsp.example.com"], null));
		using var certificate = request.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddDays(1));
		var details = CertificateInspector.Describe(certificate, "example.com").ToDictionary(d => d.Label, d => d.Value);
		check(details["Organization (O)"] == "Example, Inc.", "Certificate names with commas are parsed");
		check(details["Subject Alt Names"] == "example.com, www.example.com", "Certificate alternative names are listed");
		check(details["OCSP Responder"] == "http://ocsp.example.com/" || details["OCSP Responder"] == "http://ocsp.example.com",
			"Certificate OCSP responder is listed");
		check(details["Certificate Status"] == "Valid", "Certificate validity is reported");
	}
}
