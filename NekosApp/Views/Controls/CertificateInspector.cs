using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

namespace AnimeImages.Views.Controls;

internal sealed record CertificateDetail(string Label, string Value);

internal static partial class CertificateInspector
{
	private const string NotPartOfCertificate = "<Not Part Of Certificate>";
	private const string CommonNameOid = "2.5.4.3";
	private const string OrganizationOid = "2.5.4.10";
	private const string OrganizationalUnitOid = "2.5.4.11";
	private const string SubjectAlternativeNameOid = "2.5.29.17";
	private const string CrlDistributionPointsOid = "2.5.29.31";
	private const string AuthorityInformationAccessOid = "1.3.6.1.5.5.7.1.1";

	private static readonly (X509KeyUsageFlags Flag, string Name)[] KeyUsages =
	[
		(X509KeyUsageFlags.DigitalSignature, "Digital Signature"),
		(X509KeyUsageFlags.KeyEncipherment, "Key Encipherment"),
		(X509KeyUsageFlags.DataEncipherment, "Data Encipherment"),
		(X509KeyUsageFlags.KeyAgreement, "Key Agreement"),
		(X509KeyUsageFlags.KeyCertSign, "Certificate Signing"),
		(X509KeyUsageFlags.CrlSign, "CRL Signing")
	];

	internal static IReadOnlyList<CertificateDetail> Describe(X509Certificate2 certificate, string host)
	{
		Dictionary<string, string> subject = ParseName(certificate.SubjectName);
		Dictionary<string, string> issuer = ParseName(certificate.IssuerName);
		bool isValid = certificate.NotAfter > DateTime.Now && certificate.NotBefore <= DateTime.Now;
		List<CertificateDetail> details =
		[
			new("Common Name (CN)", subject.GetValueOrDefault(CommonNameOid, host)),
			new("Organization (O)", subject.GetValueOrDefault(OrganizationOid, NotPartOfCertificate)),
			new("Organizational Unit (OU)", subject.GetValueOrDefault(OrganizationalUnitOid, NotPartOfCertificate)),
			new("Issuer Common Name (CN)", issuer.GetValueOrDefault(CommonNameOid, "Unknown CA")),
			new("Issuer Organization (O)", issuer.GetValueOrDefault(OrganizationOid, NotPartOfCertificate)),
			new("Issuer Organizational Unit (OU)", issuer.GetValueOrDefault(OrganizationalUnitOid, NotPartOfCertificate)),
			new("Issued On", FormatDate(certificate.NotBefore)),
			new("Expires On", FormatDate(certificate.NotAfter)),
			new("Certificate Status", isValid ? "Valid" : "Expired or Not Yet Valid"),
			new("Certificate (SHA-256)", Convert.ToHexStringLower(SHA256.HashData(certificate.RawData))),
			new("Certificate (SHA-1)", certificate.Thumbprint),
			new("Public Key (SHA-256)", Convert.ToHexStringLower(SHA256.HashData(certificate.PublicKey.EncodedKeyValue.RawData))),
			new("Serial Number", certificate.SerialNumber),
			new("Signature Algorithm", certificate.SignatureAlgorithm.FriendlyName ?? "Unknown"),
			new("Public Key Algorithm", $"{certificate.PublicKey.Oid.FriendlyName ?? "Unknown"} ({GetPublicKeySize(certificate)} bits)"),
			new("Version", $"V{certificate.Version}")
		];

		AddIfPresent(details, "Subject Alt Names", string.Join(", ", GetExtensions(certificate, SubjectAlternativeNameOid)
			.SelectMany(extension => new X509SubjectAlternativeNameExtension(extension.RawData, extension.Critical).EnumerateDnsNames())));

		List<string> chain = BuildChain(certificate);
		if (chain.Count > 0)
		{
			details.Add(new CertificateDetail("Chain Length", $"{chain.Count} certificate(s)"));
			details.Add(new CertificateDetail("Root CA", chain[^1]));
			AddIfPresent(details, "Intermediate CA(s)", string.Join(", ", chain.Skip(1).SkipLast(1)));
		}

		if (certificate.Extensions.OfType<X509KeyUsageExtension>().FirstOrDefault() is { } keyUsage)
			AddIfPresent(details, "Key Usage", string.Join(", ", KeyUsages.Where(u => keyUsage.KeyUsages.HasFlag(u.Flag)).Select(u => u.Name)));

		if (certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>().FirstOrDefault() is { } extendedUsage)
		{
			AddIfPresent(details, "Extended Key Usage", string.Join(", ", extendedUsage.EnhancedKeyUsages.Cast<Oid>()
				.Select(oid => oid.FriendlyName ?? oid.Value)));
		}

		if (certificate.Extensions.OfType<X509BasicConstraintsExtension>().FirstOrDefault() is { } constraints)
		{
			details.Add(new CertificateDetail("Basic Constraints", (constraints.CertificateAuthority ? "CA Certificate" : "End Entity Certificate") +
			                                                       (constraints is { CertificateAuthority: true, HasPathLengthConstraint: true } ? $", Path Length: {constraints.PathLengthConstraint}" : "")));
		}

		AddIfPresent(details, "CRL Distribution Points", string.Join(", ", GetExtensions(certificate, CrlDistributionPointsOid)
			.SelectMany(extension => WebAddress().Matches(extension.Format(true)).Select(match => match.Value))));

		AddIfPresent(details, "OCSP Responder", string.Join(", ", GetExtensions(certificate, AuthorityInformationAccessOid)
			.SelectMany(extension => new X509AuthorityInformationAccessExtension(extension.RawData, extension.Critical).EnumerateOcspUris())));

		return details;
	}

	private static IEnumerable<X509Extension> GetExtensions(X509Certificate2 certificate, string oid)
	{
		return certificate.Extensions.Where(extension => extension.Oid?.Value == oid);
	}

	private static Dictionary<string, string> ParseName(X500DistinguishedName name)
	{
		var result = new Dictionary<string, string>();
		foreach (X500RelativeDistinguishedName part in name.EnumerateRelativeDistinguishedNames())
		{
			if (!part.HasMultipleElements && part.GetSingleElementType().Value is { } oid && part.GetSingleElementValue() is { } value)
				result[oid] = value;
		}

		return result;
	}

	private static void AddIfPresent(List<CertificateDetail> details, string label, string value)
	{
		if (value.Length > 0) details.Add(new CertificateDetail(label, value));
	}

	private static string FormatDate(DateTime date)
	{
		return date.ToString("dddd, MMMM d, yyyy 'at' h:mm:ss tt", CultureInfo.InvariantCulture);
	}

	private static int GetPublicKeySize(X509Certificate2 certificate)
	{
		using RSA? rsa = certificate.GetRSAPublicKey();
		if (rsa != null) return rsa.KeySize;
		using ECDsa? ecdsa = certificate.GetECDsaPublicKey();
		if (ecdsa != null) return ecdsa.KeySize;
		using DSA? dsa = certificate.GetDSAPublicKey();
		return dsa?.KeySize ?? 0;
	}

	private static List<string> BuildChain(X509Certificate2 certificate)
	{
		using var chain = new X509Chain();
		chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
		chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
		chain.ChainPolicy.DisableCertificateDownloads = true;
		return chain.Build(certificate)
			? chain.ChainElements.Select(element => element.Certificate.GetNameInfo(X509NameType.SimpleName, false))
				.Where(name => !string.IsNullOrEmpty(name)).ToList()
			: [];
	}

	[GeneratedRegex(@"https?://[^\s,()]+", RegexOptions.IgnoreCase, 1000)]
	private static partial Regex WebAddress();
}
