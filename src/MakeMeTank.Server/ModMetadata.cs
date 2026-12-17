using System.Collections.Generic;
using SPTarkov.Server.Core.Models.Spt.Mod;

namespace MakeMeTank.Server
{
    public record ModMetadata : IModMetadata
    {
        public string ModGuid { get; init; } = "com.murdo.makemetank";
        public string Name { get; init; } = "MakeMeTank";
        public string Author { get; init; } = "Murdo";
        public List<string> Contributors { get; init; }
        public SemanticVersioning.Version Version { get; init; } = new(BuildInfo.Version);
        // Compiled against 4.1.2. Narrow this to what has really been tested before a release.
        public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.2");
        public bool HasPrepatcher { get; init; }
        public List<string> Incompatibilities { get; init; }
        public Dictionary<string, SemanticVersioning.Range> ModDependencies { get; init; }
        public string Url { get; init; } = "https://github.com/Ninja-Development/SPT-Make-me-tank";
        public string License { get; init; } = "MIT";
    }
}
