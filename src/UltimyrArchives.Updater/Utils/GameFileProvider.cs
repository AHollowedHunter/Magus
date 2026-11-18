using ValvePak;
using ValveResourceFormat;
using ValveResourceFormat.IO;

namespace UltimyrArchives.Updater.Utils;

internal sealed class GameFileProvider : IDisposable
{
    private readonly KVSerializer _kvTextSerializer = KVSerializer.Create(KVSerializationFormat.KeyValues1Text);
    private readonly Package _package;

    private readonly string _rootGamePath;

    public GameFileProvider(string rootGamePath, string packagePath)
    {
        _rootGamePath = rootGamePath;

        _package = ReadPackage(packagePath);
    }

    // Usually only configuring HasEscapeSequences.
    // TODO Confirm: May not need to be 'true' outside of localisations
    public Task<KVDocument> GetKVDocumentAsync(string filePath, bool hasEscapeSequences = false)
        => Task.Run(() => GetKVDocument(filePath, hasEscapeSequences));

    public Task<KVDocument> GetKVDocumentAsync(string filePath, KVSerializerOptions options)
        => Task.Run(() => GetKVDocument(filePath, options));

    public KVDocument GetKVDocument(string filePath, bool hasEscapeSequences = false)
        => GetKVDocument(filePath, new KVSerializerOptions { HasEscapeSequences = hasEscapeSequences });

    public KVDocument GetKVDocument(string filePath, KVSerializerOptions options)
    {
        using var dataStream = GetKVDocumentStream(filePath);

        options = UpdateOptions(filePath, options);
        return _kvTextSerializer.Deserialize(dataStream, options);
    }

    public Task<TModel> GetTypedDocumentAsync<TModel>(string filePath, KVSerializerOptions? options = null)
        => Task.Run(() => GetTypedDocument<TModel>(filePath, options));

    public TModel GetTypedDocument<TModel>(string filePath, KVSerializerOptions? options = null)
    {
        using var dataStream = GetKVDocumentStream(filePath);

        options = UpdateOptions(filePath, options);
        return _kvTextSerializer.Deserialize<TModel>(dataStream, options);
    }

    private KVSerializerOptions UpdateOptions(string filePath, KVSerializerOptions? options)
    {
        options ??= KVSerializerOptions.DefaultOptions;
        if (options.FileLoader is null && Path.GetDirectoryName(filePath) is { } directoryName)
            options.FileLoader = new PackageFileLoader(_package, directoryName);
        return options;
    }

    private MemoryStream GetKVDocumentStream(string filePath)
    {
        // .txt files don't need any special manipulation, just load the bytes.
        if (Path.GetExtension(filePath) is ".txt")
            return new MemoryStream(GetEntryBytes(filePath));

        using var entryResource = new Resource();
        using (var entryStream = new MemoryStream(GetEntryBytes(filePath)))
            entryResource.Read(entryStream);

        using var gameFileLoader = new GameFileLoader(_package, filePath);
        using var contentFile    = FileExtract.Extract(entryResource, gameFileLoader);

        return contentFile.Data is { Length: > 0 }
            ? new MemoryStream(contentFile.Data)
            : throw new InvalidOperationException($"Data is null or empty for content file '{filePath}' in package {_package.FileName}.");
    }

    private PackageEntry GetEntry(string filePath)
        => _package.FindEntry(filePath) ?? throw new FileNotFoundException($"Entry path '{filePath}' not found in package '{_package.FileName}'.");

    private byte[] GetEntryBytes(string filePath)
    {
        var entry = GetEntry(filePath);
        _package.ReadEntry(entry, out byte[] entryData);
        return entryData;
    }

    private MemoryStream GetEntryStream(string filePath)
    {
        var entry = GetEntry(filePath);
        _package.ReadEntry(entry, out byte[] entryData);
        return new MemoryStream(entryData);
    }

    public string GetFileChecksum(string filePath)
        => GetEntry(filePath).CRC32.ToString("X");

    private Package ReadPackage(string path)
    {
        var package = new Package();
        package.Read(Path.Combine(_rootGamePath, path));
        package.VerifyHashes();
        return package;
    }

    void IDisposable.Dispose()
    {
        _package.Dispose();
    }

    // TODO better
    private class PackageFileLoader(Package package, string directory) : IIncludedFileLoader
    {
        public Stream OpenFile(string filePath)
         => GetEntryStream(Path.Combine(directory, filePath));
        
        private PackageEntry GetEntry(string filePath)
            => package.FindEntry(filePath) ?? throw new FileNotFoundException($"Entry path '{filePath}' not found in package '{package.FileName}'.");
        
        
        private MemoryStream GetEntryStream(string filePath)
        {
            var entry = GetEntry(filePath);
            package.ReadEntry(entry, out byte[] entryData);
            return new MemoryStream(entryData);
        }
    }
}
