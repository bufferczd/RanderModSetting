using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Sandbox;

public sealed class BgsSavedPresetRecord
{
	public string Id { get; set; }
	public string Name { get; set; }
	public string Description { get; set; }
	public BgsGraphicsProfile Profile { get; set; }
}

public sealed class BgsUserPresetsFile
{
	public int Version { get; set; } = 1;
	public List<BgsSavedPresetRecord> Presets { get; set; } = new();
}

public sealed class BgsStudioConfigFile
{
	public int Version { get; set; } = 1;
	public string LastPresetId { get; set; } = "map_default";
	public bool AutoApplyOnLoad { get; set; } = false;
	public bool LockMapLighting { get; set; } = false;
	public float TransitionDuration { get; set; } = 0.45f;
	public bool ShowPerformanceHud { get; set; } = false;
	public string UiLanguageOverride { get; set; } = "auto"; // "auto", "ar", "en"
	public List<string> FavoritePresetIds { get; set; } = new()
	{
		"map_default",
		"borealis_ultra",
		"competitive_fps",
		"hollywood_cinema",
		"golden_hour",
		"cyberpunk_neon",
		"retro_crt"
	};
}

/// <summary>
/// Persists user presets & mod preferences inside FileSystem.Data (local per-user JSON),
/// using ScriptFrameworkApi-whitelisted JsonSerializer<T> overloads,
/// and encodes/decodes compact Base64+GZip shareable preset codes ("BGS1:...").
/// </summary>
public static class BgsPresetStorage
{
	private const string DirPath = "graphics-studio";
	private const string PresetsPath = "graphics-studio/presets.json";
	private const string ConfigPath = "graphics-studio/config.json";
	private const string SharePrefix = "BGS1:";

	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		WriteIndented = false,
		PropertyNameCaseInsensitive = true
	};

	private static readonly JsonSerializerOptions PrettyJsonOpts = new JsonSerializerOptions
	{
		WriteIndented = true,
		PropertyNameCaseInsensitive = true
	};

	private static void EnsureDir()
	{
		if ( !FileSystem.Data.DirectoryExists( DirPath ) )
			FileSystem.Data.CreateDirectory( DirPath );
	}

	public static BgsStudioConfigFile LoadConfig()
	{
		try
		{
			if ( !FileSystem.Data.FileExists( ConfigPath ) )
				return new BgsStudioConfigFile();

			var text = FileSystem.Data.ReadAllText( ConfigPath );
			if ( string.IsNullOrWhiteSpace( text ) )
				return new BgsStudioConfigFile();

			var cfg = JsonSerializer.Deserialize<BgsStudioConfigFile>( text, PrettyJsonOpts );
			if ( cfg == null || cfg.Version != 1 )
				return new BgsStudioConfigFile();

			if ( cfg.FavoritePresetIds == null ) cfg.FavoritePresetIds = new List<string>();
			return cfg;
		}
		catch ( Exception ex )
		{
			Log.Warning( $"[BGS] Failed to read config.json: {ex.Message}" );
			return new BgsStudioConfigFile();
		}
	}

	public static void SaveConfig( BgsStudioConfigFile cfg )
	{
		try
		{
			EnsureDir();
			var json = JsonSerializer.Serialize<BgsStudioConfigFile>( cfg, PrettyJsonOpts );
			FileSystem.Data.WriteAllText( ConfigPath, json );
		}
		catch ( Exception ex )
		{
			Log.Warning( $"[BGS] Failed to write config.json: {ex.Message}" );
		}
	}

	public static List<BgsSavedPresetRecord> LoadUserPresets()
	{
		try
		{
			if ( !FileSystem.Data.FileExists( PresetsPath ) )
				return new List<BgsSavedPresetRecord>();

			var text = FileSystem.Data.ReadAllText( PresetsPath );
			if ( string.IsNullOrWhiteSpace( text ) )
				return new List<BgsSavedPresetRecord>();

			var file = JsonSerializer.Deserialize<BgsUserPresetsFile>( text, PrettyJsonOpts );
			if ( file == null || file.Version != 1 || file.Presets == null )
				return new List<BgsSavedPresetRecord>();

			var clean = new List<BgsSavedPresetRecord>();
			foreach ( var rec in file.Presets )
			{
				if ( rec == null || string.IsNullOrWhiteSpace( rec.Name ) || rec.Profile == null )
					continue;
				if ( string.IsNullOrWhiteSpace( rec.Id ) )
					rec.Id = "user_" + Guid.NewGuid().ToString( "N" );
				rec.Profile = rec.Profile.Clone();
				clean.Add( rec );
			}
			return clean;
		}
		catch ( Exception ex )
		{
			Log.Warning( $"[BGS] Failed to read presets.json: {ex.Message}" );
			return new List<BgsSavedPresetRecord>();
		}
	}

	public static void SaveUserPresets( List<BgsSavedPresetRecord> records )
	{
		try
		{
			EnsureDir();
			var file = new BgsUserPresetsFile { Version = 1, Presets = records ?? new List<BgsSavedPresetRecord>() };
			var json = JsonSerializer.Serialize<BgsUserPresetsFile>( file, PrettyJsonOpts );
			FileSystem.Data.WriteAllText( PresetsPath, json );
		}
		catch ( Exception ex )
		{
			Log.Warning( $"[BGS] Failed to write presets.json: {ex.Message}" );
		}
	}

	/// <summary>
	/// Encodes a graphics profile into a compact GZip + Base64 shareable string ("BGS1:...").
	/// </summary>
	public static string ExportShareCode( BgsGraphicsProfile profile )
	{
		var json = JsonSerializer.Serialize<BgsGraphicsProfile>( profile, JsonOpts );
		var rawBytes = Encoding.UTF8.GetBytes( json );

		using ( var ms = new MemoryStream() )
		{
		using ( var gz = new GZipStream( ms, CompressionLevel.Optimal, true ) )
		{
			gz.Write( rawBytes, 0, rawBytes.Length );
		}
		return SharePrefix + Convert.ToBase64String( ms.ToArray() );
		}
	}

	/// <summary>
	/// Decodes either a "BGS1:..." compressed share code or raw JSON back into a profile.
	/// </summary>
	public static bool TryImportShareCode( string code, out BgsGraphicsProfile profile, out string error )
	{
		profile = null;
		error = null;

		if ( string.IsNullOrWhiteSpace( code ) )
		{
			error = "Empty preset code.";
			return false;
		}

		try
		{
			string trimmed = code.Trim();
			string json;

			if ( trimmed.StartsWith( SharePrefix, StringComparison.OrdinalIgnoreCase ) )
			{
				var b64 = trimmed.Substring( SharePrefix.Length ).Trim();
				var compressed = Convert.FromBase64String( b64 );
				using ( var input = new MemoryStream( compressed ) )
				{
				using ( var gz = new GZipStream( input, CompressionMode.Decompress ) )
				{
				using ( var reader = new StreamReader( gz, Encoding.UTF8 ) )
				{
				json = reader.ReadToEnd();
				}
				}
				}
			}
			else
			{
				json = trimmed;
			}

			var parsed = JsonSerializer.Deserialize<BgsGraphicsProfile>( json, JsonOpts );
			if ( parsed == null )
			{
				error = "Invalid profile JSON.";
				return false;
			}

			profile = parsed.Clone();
			return true;
		}
		catch ( Exception ex )
		{
			error = ex.Message;
			return false;
		}
	}
}
