using System.Buffers.Binary;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Xml.Linq;

const string usage = """
                     Usage: dotnet run --project Packaging -- [options]

                       --rid <rid>       Runtime identifier to build; repeatable or comma-separated.
                                         Default: win-x64, win-x86, win-arm64, linux-x64, linux-arm64, osx-x64, osx-arm64
                       --output <dir>    Output directory (default: artifacts)
                       --iscc <path>     Inno Setup 7 compiler (default: found in Program Files or on PATH)
                       --no-installer    Don't build the Windows installers
                       --no-store        Don't build the Microsoft Store upload (needs the Windows SDK)
                     """;

const string packagePrefix = "NekosiaApiApp";
const string executableName = "Nekosia API";
const string displayName = "Nekosia API App";

string[] defaultRids = ["win-x64", "win-x86", "win-arm64", "linux-x64", "linux-arm64", "osx-x64", "osx-arm64"];

List<string> rids = [];
string? outputArgument = null;
string? isccArgument = null;
bool installer = true;
bool store = true;

for (int i = 0; i < args.Length; i++)
{
	string Value() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value.");

	switch (args[i])
	{
		case "--rid":
			rids.AddRange(Value().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
			break;
		case "--output":
			outputArgument = Value();
			break;
		case "--iscc":
			isccArgument = Value();
			break;
		case "--no-installer":
			installer = false;
			break;
		case "--no-store":
			store = false;
			break;
		case "-h" or "--help":
			Console.WriteLine(usage);
			return 0;
		default:
			Console.Error.WriteLine($"Unknown option '{args[i]}'.\n\n{usage}");
			return 1;
	}
}

if (rids.Count == 0) rids.AddRange(defaultRids);

string root = FindRepositoryRoot();
string project = Path.Combine(root, "NekosApp", "Anime Images.csproj");
string icon = Path.Combine(root, "NekosApp", "Resources", "Images", "catgirl.ico");
string version = XDocument.Load(Path.Combine(root, "Directory.Build.props")).Descendants("Version").First().Value;
var parsedVersion = Version.Parse(version);
string displayVersion = parsedVersion.Revision == 0 ? parsedVersion.ToString(3) : version;
string outputDirectory = Path.GetFullPath(outputArgument ?? Path.Combine(root, "artifacts"));
string buildDirectory = Path.Combine(root, "artifacts", ".build");
Directory.CreateDirectory(outputDirectory);

bool hasWindows = rids.Any(rid => WindowsArchitecture(rid) != null);
string? iscc = installer && hasWindows ? FindIscc() : null;
if (installer && hasWindows && iscc == null)
	Console.WriteLine("Inno Setup 7 (ISCC.exe) not found - skipping the Windows installers. Pass --iscc <path> or --no-installer.");

// The Store keeps the fourth version number for itself
string? storeVersion = parsedVersion.Revision == 0 ? version : null;
string? sdkTools = null;
if (store && hasWindows)
{
	if (storeVersion == null) Console.WriteLine($"The Microsoft Store takes no version like {version} - skipping its package.");
	else if ((sdkTools = FindSdkTools()) == null) Console.WriteLine("Windows SDK (makeappx.exe) not found - skipping the Microsoft Store package.");
}

List<string> storePackages = [];
var stopwatch = Stopwatch.StartNew();
Console.WriteLine($"{displayName} {displayVersion}: {string.Join(", ", rids)} -> {outputDirectory}");

try
{
	TryDelete(buildDirectory);
	List<string> produced = [];
	foreach (string rid in rids)
		produced.AddRange(Package(rid));

	WriteChecksums(produced);
	// Not listed in the checksums: the Store upload only goes to Partner Center
	if (storePackages.Count > 0) produced.Add(WriteStoreUpload());

	Console.WriteLine($"\nDone in {stopwatch.Elapsed:mm\\:ss}:");
	foreach (string path in produced)
		Console.WriteLine($"  {Path.GetFileName(path)} ({new FileInfo(path).Length / 1024.0 / 1024.0:0.0} MB)");
	return 0;
}
catch (Exception ex) when (ex is BuildFailedException or IOException or UnauthorizedAccessException)
{
	Console.Error.WriteLine($"\nBuild failed: {ex.Message}");
	return 1;
}
finally
{
	TryDelete(buildDirectory);
}

List<string> Package(string rid)
{
	string name = $"{packagePrefix}-{displayVersion}-{rid}";
	string packageDirectory = Path.Combine(outputDirectory, name);
	bool isWindows = rid.StartsWith("win-", StringComparison.Ordinal);
	bool isMac = rid.StartsWith("osx-", StringComparison.Ordinal);
	string bundle = Path.Combine(packageDirectory, $"{displayName}.app", "Contents");
	string publishDirectory = isMac ? Path.Combine(bundle, "MacOS") : packageDirectory;

	Console.WriteLine($"\n=== {name}");
	TryDelete(packageDirectory);
	Run("dotnet", "publish", project, "-c", "Release", "-r", rid, "-o", publishDirectory, "--self-contained", "true",
		"-p:UseArtifactsOutput=true", $"-p:ArtifactsPath={buildDirectory}", "-p:DebugType=none");

	if (isMac) WriteAppBundle(bundle);
	if (rid.StartsWith("linux-", StringComparison.Ordinal)) WriteDesktopEntryInstaller(packageDirectory);
	foreach (string document in new[] { "README.md", "LICENSE", "CHANGELOG.md" })
		File.Copy(Path.Combine(root, document), Path.Combine(packageDirectory, document), true);

	List<string> produced = [];
	if (iscc != null && WindowsArchitecture(rid) is { } installerArchitecture)
	{
		string installerName = name + "-setup";
		Console.WriteLine($"=== {installerName}");
		Run(iscc, "-q", Path.Combine(root, "Packaging", "Installer", "NekosiaApiApp.iss"),
			$"-DAppVersion={displayVersion}",
			$"-DFileVersion={version}",
			$"-DArchitecture={(installerArchitecture == "arm64" ? "arm64" : installerArchitecture + "compatible")}",
			$"-DSetupArch={(installerArchitecture == "x86" ? "x86" : "x64")}",
			$"-DSourceDir={packageDirectory}",
			$"-DRepoRoot={root}",
			$"-DOutputDir={outputDirectory}",
			$"-DOutputName={installerName}");
		produced.Add(Path.Combine(outputDirectory, installerName + ".exe"));
	}

	if (sdkTools != null && WindowsArchitecture(rid) is { } storeArchitecture)
		storePackages.Add(PackStore(storeArchitecture, packageDirectory));

	string archive = Path.Combine(outputDirectory, name + (isWindows ? ".zip" : ".tar.gz"));
	File.Delete(archive);
	if (isWindows) ZipFile.CreateFromDirectory(packageDirectory, archive, CompressionLevel.SmallestSize, false);
	else WriteTarGz(packageDirectory, archive);
	Directory.Delete(packageDirectory, true);
	return [archive, .. produced];
}

static string? WindowsArchitecture(string rid) => rid switch
{
	"win-x64" => "x64",
	"win-x86" => "x86",
	"win-arm64" => "arm64",
	_ => null
};

void WriteAppBundle(string contents)
{
	string resources = Path.Combine(contents, "Resources");
	Directory.CreateDirectory(resources);
	WriteIcns(Path.Combine(resources, "AppIcon.icns"));
	string plist = $"""
	                <?xml version="1.0" encoding="UTF-8"?>
	                <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
	                <plist version="1.0">
	                <dict>
	                  <key>CFBundleName</key><string>{displayName}</string>
	                  <key>CFBundleDisplayName</key><string>{displayName}</string>
	                  <key>CFBundleIdentifier</key><string>cat.nekosia.api-app</string>
	                  <key>CFBundleExecutable</key><string>{executableName}</string>
	                  <key>CFBundleIconFile</key><string>AppIcon.icns</string>
	                  <key>CFBundlePackageType</key><string>APPL</string>
	                  <key>CFBundleShortVersionString</key><string>{displayVersion}</string>
	                  <key>CFBundleVersion</key><string>{version}</string>
	                  <key>NSHighResolutionCapable</key><true/>
	                </dict>
	                </plist>

	                """;
	File.WriteAllText(Path.Combine(contents, "Info.plist"), plist);
}

// The Windows icon stores every size as a PNG, so the largest one is reused for the other systems
byte[] LargestIconImage()
{
	byte[] data = File.ReadAllBytes(icon);
	ushort count = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(4));
	for (int i = 0; i < count; i++)
	{
		Span<byte> entry = data.AsSpan(6 + i * 16, 16);
		if (entry[0] != 0) continue;
		int length = BinaryPrimitives.ReadInt32LittleEndian(entry[8..]);
		int offset = BinaryPrimitives.ReadInt32LittleEndian(entry[12..]);
		return data.AsSpan(offset, length).ToArray();
	}

	throw new BuildFailedException("catgirl.ico has no 256 px image.");
}

void WriteIcns(string path)
{
	byte[] png = LargestIconImage();
	byte[] header = new byte[16];
	"icns"u8.CopyTo(header);
	BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), png.Length + 16);
	"ic08"u8.CopyTo(header.AsSpan(8));
	BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(12), png.Length + 8);
	File.WriteAllBytes(path, [.. header, .. png]);
}

// A .desktop file needs absolute paths, and where the archive gets extracted isn't known
void WriteDesktopEntryInstaller(string packageDirectory)
{
	File.WriteAllBytes(Path.Combine(packageDirectory, "nekosia.png"), LargestIconImage());
	const string script = """
	                      #!/bin/sh
	                      # Adds Nekosia API App to the application menu for this folder; --remove takes it out again.
	                      set -e
	                      entry="${XDG_DATA_HOME:-$HOME/.local/share}/applications/nekosia-api-app.desktop"

	                      if [ "$1" = "--remove" ]; then
	                        rm -f "$entry"
	                        echo "Removed $entry"
	                        exit 0
	                      fi

	                      dir=$(cd "$(dirname "$0")" && pwd)
	                      mkdir -p "$(dirname "$entry")"
	                      cat > "$entry" <<EOF
	                      [Desktop Entry]
	                      Type=Application
	                      Name=Nekosia API App
	                      Comment=Browse anime images from the Nekosia API
	                      Exec="$dir/Nekosia API"
	                      Path=$dir
	                      Icon=$dir/nekosia.png
	                      Terminal=false
	                      Categories=Graphics;
	                      EOF
	                      echo "Added Nekosia API App to the application menu: $entry"

	                      """;
	File.WriteAllText(Path.Combine(packageDirectory, "install-desktop-entry.sh"), script.ReplaceLineEndings("\n"));
}

string PackStore(string architecture, string packageDirectory)
{
	Console.WriteLine($"=== Microsoft Store package ({architecture})");
	string source = Path.Combine(root, "Packaging", "Store");
	string work = Path.Combine(buildDirectory, "store", architecture);
	string layout = Path.Combine(work, "layout");
	string resources = Path.Combine(work, "resources");
	CopyDirectory(packageDirectory, layout);
	CopyDirectory(Path.Combine(source, "Assets"), Path.Combine(layout, "Assets"));
	CopyDirectory(Path.Combine(source, "Assets"), Path.Combine(resources, "Assets"));

	string manifest = Path.Combine(layout, "AppxManifest.xml");
	File.WriteAllText(manifest, File.ReadAllText(Path.Combine(source, "AppxManifest.xml"))
		.Replace("__VERSION__", storeVersion)
		.Replace("__ARCHITECTURE__", architecture));

	// Only the logos are indexed: makepri would read other published folders as resource qualifiers
	string priConfig = Path.Combine(work, "priconfig.xml");
	string makepri = Path.Combine(sdkTools!, "makepri.exe");
	Run(makepri, "createconfig", "/cf", priConfig, "/dq", "en-US", "/o");
	var config = XDocument.Load(priConfig);
	config.Descendants("packaging").Remove();
	config.Save(priConfig);
	Run(makepri, "new", "/pr", resources, "/cf", priConfig, "/mn", manifest, "/of", Path.Combine(layout, "resources.pri"), "/o");

	string package = Path.Combine(buildDirectory, "store", "packages", $"{packagePrefix}-{displayVersion}-{architecture}.msix");
	Directory.CreateDirectory(Path.GetDirectoryName(package)!);
	Run(Path.Combine(sdkTools!, "makeappx.exe"), "pack", "/d", layout, "/p", package, "/o");
	return package;
}

// Partner Center takes one .msixupload: a zip with the bundle of every architecture's package. The Store signs it.
string WriteStoreUpload()
{
	string bundle = Path.Combine(buildDirectory, "store", $"{packagePrefix}-{displayVersion}.msixbundle");
	Run(Path.Combine(sdkTools!, "makeappx.exe"), "bundle", "/d", Path.GetDirectoryName(storePackages[0])!, "/p", bundle, "/bv", storeVersion!, "/o");

	string upload = Path.Combine(outputDirectory, $"{packagePrefix}-{displayVersion}-store.msixupload");
	File.Delete(upload);
	using ZipArchive zip = ZipFile.Open(upload, ZipArchiveMode.Create);
	zip.CreateEntryFromFile(bundle, Path.GetFileName(bundle), CompressionLevel.NoCompression);
	return upload;
}

static void CopyDirectory(string source, string destination)
{
	Directory.CreateDirectory(destination);
	foreach (string file in Directory.GetFiles(source))
		File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
	foreach (string directory in Directory.GetDirectories(source))
		CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
}

static string? FindSdkTools()
{
	if (!OperatingSystem.IsWindows()) return null;
	string bin = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Windows Kits", "10", "bin");
	if (!Directory.Exists(bin)) return null;
	return Directory.GetDirectories(bin)
		.OrderByDescending(directory => Version.TryParse(Path.GetFileName(directory), out Version? found) ? found : new Version())
		.Select(directory => Path.Combine(directory, "x64"))
		.FirstOrDefault(directory => File.Exists(Path.Combine(directory, "makeappx.exe")) && File.Exists(Path.Combine(directory, "makepri.exe")));
}

string? FindIscc()
{
	if (isccArgument != null) return File.Exists(isccArgument) ? isccArgument : throw new ArgumentException($"ISCC not found at {isccArgument}.");
	if (!OperatingSystem.IsWindows()) return null;
	IEnumerable<string> candidates =
	[
		Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Inno Setup 7", "ISCC.exe"),
		Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Inno Setup 7", "ISCC.exe"),
		Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Inno Setup 7", "ISCC.exe"),
		.. (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
		.Select(directory => Path.Combine(directory, "ISCC.exe"))
	];
	return candidates.FirstOrDefault(File.Exists);
}

static void WriteTarGz(string source, string archive)
{
	using FileStream file = File.Create(archive);
	using var gzip = new GZipStream(file, CompressionLevel.SmallestSize);
	using var tar = new TarWriter(gzip, TarEntryFormat.Pax);
	AddDirectory(tar, source, Path.GetFileName(source));
}

// Written by hand so that packages built on Windows still carry the executable bits
static void AddDirectory(TarWriter tar, string directory, string entryName)
{
	const UnixFileMode executable = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
	                                UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
	                                UnixFileMode.OtherRead | UnixFileMode.OtherExecute;
	const UnixFileMode regular = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;

	tar.WriteEntry(new PaxTarEntry(TarEntryType.Directory, entryName + "/") { Mode = executable });
	foreach (string subdirectory in Directory.GetDirectories(directory).Order(StringComparer.Ordinal))
		AddDirectory(tar, subdirectory, $"{entryName}/{Path.GetFileName(subdirectory)}");

	foreach (string path in Directory.GetFiles(directory).Order(StringComparer.Ordinal))
	{
		string fileName = Path.GetFileName(path);
		using FileStream data = File.OpenRead(path);
		tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, $"{entryName}/{fileName}")
		{
			Mode = fileName is executableName or "createdump" or "install-desktop-entry.sh" ? executable : regular,
			ModificationTime = File.GetLastWriteTimeUtc(path),
			DataStream = data
		});
	}
}

void WriteChecksums(List<string> files)
{
	string checksums = Path.Combine(outputDirectory, $"{packagePrefix}-{displayVersion}-SHA256SUMS.txt");
	File.WriteAllLines(checksums, files.Select(path =>
	{
		using FileStream stream = File.OpenRead(path);
		return $"{Convert.ToHexStringLower(SHA256.HashData(stream))}  {Path.GetFileName(path)}";
	}).ToArray());
	files.Add(checksums);
}

void Run(string fileName, params string[] arguments)
{
	var start = new ProcessStartInfo(fileName) { WorkingDirectory = root };
	foreach (string argument in arguments) start.ArgumentList.Add(argument);
	using Process process = Process.Start(start) ?? throw new BuildFailedException($"Unable to start {fileName}.");
	process.WaitForExit();
	if (process.ExitCode != 0) throw new BuildFailedException($"{Path.GetFileName(fileName)} exited with code {process.ExitCode}.");
}

static string FindRepositoryRoot()
{
	for (var directory = new DirectoryInfo(Environment.CurrentDirectory); directory != null; directory = directory.Parent)
	{
		if (File.Exists(Path.Combine(directory.FullName, "Directory.Build.props")))
			return directory.FullName;
	}

	throw new InvalidOperationException("Run this from inside the repository.");
}

static void TryDelete(string directory)
{
	try
	{
		if (Directory.Exists(directory)) Directory.Delete(directory, true);
	}
	catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
	{
		Console.WriteLine($"Unable to remove {directory}: {ex.Message}");
	}
}

internal sealed class BuildFailedException(string message) : Exception(message);
