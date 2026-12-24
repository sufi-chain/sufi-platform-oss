namespace SufiChain.SufiPlatform.SufiOSS.Zones;

/// <summary>
/// Resolves the SufiTheme layout for the current OSS URL.
/// </summary>
public interface ISufiOSSZoneLayoutResolver
{
    Type Resolve(string uri);
}
