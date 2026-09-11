using System;
using System.Linq;
namespace Moewenhappen.Core;
public sealed class ReleaseIdentity
{
    public string Version { get; set; } = "0.2.0-alpha";
    public string ProductId { get; set; } = "moewenhappen";
    public string Channel { get; set; } = "alpha";
    public string TagPrefix { get; set; } = "v";
    public string ManifestName { get; set; } = "update.json";
    public string Title { get; set; } = "Möwenhappen";
    public string[] Changes { get; set; } = [];
    public string? VersionFromTag(string tag) => tag.StartsWith(TagPrefix, StringComparison.Ordinal) && System.Version.TryParse(tag[TagPrefix.Length..].Split('-')[0], out _) ? tag[TagPrefix.Length..] : null;
}
