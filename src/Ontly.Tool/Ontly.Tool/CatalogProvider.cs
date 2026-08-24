namespace Ontly.Tool;

public sealed class CatalogProvider
{
    private static readonly string[] CatalogNames = ["scalars", "si", "imperial"];
    private readonly string _catalogDirectory;

    public CatalogProvider() : this(AppContext.BaseDirectory) { }

    public CatalogProvider(string applicationDirectory)
    {
        _catalogDirectory = Path.Combine(applicationDirectory, "Catalogs");
    }

    public IReadOnlyCollection<string> Names => CatalogNames;

    public string GetPath(string name)
    {
        if (!CatalogNames.Contains(name, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException($"Unknown catalog '{name}'. Available catalogs: {string.Join(", ", CatalogNames)}.", nameof(name));

        var path = Path.Combine(_catalogDirectory, $"{name.ToLowerInvariant()}.yaml");
        if (!File.Exists(path))
            throw new FileNotFoundException($"Distributed catalog '{name}' was not found in '{_catalogDirectory}'.", path);
        return path;
    }

    public string Read(string name) => File.ReadAllText(GetPath(name));
}
