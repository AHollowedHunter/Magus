using Microsoft.Extensions.Options;
using UltimyrArchives.Updater.DotaFilePaths;

namespace UltimyrArchives.Updater.Utils;

internal sealed class GameFileProviderFactory(IOptions<UpdaterConfig> config)
{
    private readonly string _rootGamePath = config.Value.GameFileLocation;

    public GameFileProvider CreatePak01Provider() => new(_rootGamePath, Pak01.FilePath);
}
