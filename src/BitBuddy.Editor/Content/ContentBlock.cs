using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Windows.Media;
using BitBuddy.Editor.Controls;

namespace BitBuddy.Editor.Content;

public sealed class ContentBlock
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "other";
    public Dictionary<string, Color?[]> Artwork { get; set; } = [];
    public Dictionary<string, List<Color?[]>> AdditionalFrames { get; set; } = [];
    public FoodProfile? FoodProfile { get; set; }
}

public sealed class FoodProfile
{
    public double SatietyPoints { get; set; }
    public double HappinessPoints { get; set; }
    public double HealthRiskPoints { get; set; }
}

public static class ContentBlockTypes
{
    public const string Character = "character";
    public const string Egg = "egg";
    public const string Food = "food";
    public const string Item = "item";
    public const string Habitat = "habitat";
    public const string Other = "other";

    public static bool IsCharacter(string type) =>
        string.Equals(type, Character, StringComparison.OrdinalIgnoreCase);
}

public static class ContentLibraryPackage
{
    private const string ManifestPath = "library.json";
    private const int SchemaVersion = 3;
    private const int LegacySchemaVersion = 1;
    private const int PreviousSchemaVersion = 2;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public static void Save(string path, IReadOnlyCollection<ContentBlock> blocks)
    {
        ValidateBlocks(blocks);

        using var file = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        using var archive = new ZipArchive(file, ZipArchiveMode.Create);
        var entry = archive.CreateEntry(ManifestPath, CompressionLevel.Optimal);
        using var stream = entry.Open();
        JsonSerializer.Serialize(stream, ToManifest(blocks), JsonOptions);
    }

    public static IReadOnlyList<ContentBlock> Load(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        var entry = archive.GetEntry(ManifestPath)
            ?? throw new InvalidDataException($"O pacote não contém {ManifestPath}.");

        using var stream = entry.Open();
        var manifest = JsonSerializer.Deserialize<LibraryManifest>(stream, JsonOptions)
            ?? throw new InvalidDataException("O manifesto do pacote está vazio ou inválido.");

        if (manifest.SchemaVersion != SchemaVersion &&
            manifest.SchemaVersion != PreviousSchemaVersion &&
            manifest.SchemaVersion != LegacySchemaVersion)
        {
            throw new InvalidDataException(
                $"Versão de pacote não suportada: {manifest.SchemaVersion}. Versões aceitas: {LegacySchemaVersion}, {PreviousSchemaVersion} e {SchemaVersion}.");
        }

        if (manifest.Blocks is null)
        {
            throw new InvalidDataException("O manifesto não contém uma lista de blocos válida.");
        }

        var blocks = manifest.Blocks.Select(block => FromManifest(
            block ?? throw new InvalidDataException("A lista do manifesto contém um bloco nulo."),
            manifest.SchemaVersion)).ToArray();
        ValidateBlocks(blocks);
        return blocks;
    }

    private static LibraryManifest ToManifest(IEnumerable<ContentBlock> blocks) => new()
    {
        SchemaVersion = SchemaVersion,
        Blocks = blocks.Select(block => new BlockManifest
        {
            Id = block.Id,
            Name = block.Name,
            Type = block.Type,
            Artwork = block.Artwork.ToDictionary(
                artwork => artwork.Key,
                artwork => artwork.Value.Select(pixel => pixel?.ToString()).ToArray()),
            AdditionalFrames = block.AdditionalFrames.ToDictionary(
                artwork => artwork.Key,
                artwork => artwork.Value.Select(frame =>
                    frame.Select(pixel => pixel?.ToString()).ToArray()).ToList()),
            FoodProfile = block.FoodProfile is null
                ? null
                : new FoodProfileManifest
                {
                    SatietyPoints = block.FoodProfile.SatietyPoints,
                    HappinessPoints = block.FoodProfile.HappinessPoints,
                    HealthRiskPoints = block.FoodProfile.HealthRiskPoints
                }
        }).ToList()
    };

    private static ContentBlock FromManifest(BlockManifest block, int schemaVersion)
    {
        if (block.Artwork is null)
        {
            throw new InvalidDataException($"O bloco '{block.Id}' não contém dados de arte.");
        }

        var artwork = new Dictionary<string, Color?[]>(StringComparer.Ordinal);
        foreach (var (key, pixels) in block.Artwork)
        {
            if (pixels is null)
            {
                throw new InvalidDataException($"A arte '{key}' do bloco '{block.Id}' é inválida.");
            }

            artwork.Add(key, ParsePixels(pixels, block.Id, key));
        }

        return new ContentBlock
        {
            Id = block.Id,
            Name = block.Name,
            Type = block.Type,
            Artwork = artwork,
            AdditionalFrames = ParseAdditionalFrames(block),
            FoodProfile = block.FoodProfile is null
                ? schemaVersion < SchemaVersion &&
                    string.Equals(block.Type, ContentBlockTypes.Food, StringComparison.OrdinalIgnoreCase)
                    ? new FoodProfile()
                    : null
                : new FoodProfile
                {
                    SatietyPoints = block.FoodProfile.SatietyPoints,
                    HappinessPoints = block.FoodProfile.HappinessPoints,
                    HealthRiskPoints = block.FoodProfile.HealthRiskPoints
                }
        };
    }

    private static Dictionary<string, List<Color?[]>> ParseAdditionalFrames(BlockManifest block)
    {
        if (block.AdditionalFrames is null)
        {
            throw new InvalidDataException($"O bloco '{block.Id}' contém quadros de animação inválidos.");
        }

        var framesByArtwork = new Dictionary<string, List<Color?[]>>(StringComparer.Ordinal);
        foreach (var (key, frames) in block.AdditionalFrames)
        {
            if (frames is null)
            {
                throw new InvalidDataException(
                    $"A lista de quadros adicionais da arte '{key}' no bloco '{block.Id}' é inválida.");
            }

            var parsedFrames = new List<Color?[]>(frames.Count);
            for (var index = 0; index < frames.Count; index++)
            {
                var pixels = frames[index];
                if (pixels is null)
                {
                    throw new InvalidDataException(
                        $"O quadro {index + 2} da arte '{key}' no bloco '{block.Id}' é inválido.");
                }

                parsedFrames.Add(ParsePixels(pixels, block.Id, key, index + 2));
            }

            framesByArtwork.Add(key, parsedFrames);
        }

        return framesByArtwork;
    }

    private static Color?[] ParsePixels(string?[] pixels, string blockId, string artworkKey, int? frameNumber = null)
    {
        var colors = new Color?[pixels.Length];
        for (var index = 0; index < pixels.Length; index++)
        {
            if (pixels[index] is not { } value)
            {
                continue;
            }

            Color color;
            try
            {
                if (ColorConverter.ConvertFromString(value) is not Color parsedColor)
                {
                    throw new FormatException("O valor não representa uma cor.");
                }

                color = parsedColor;
            }
            catch (FormatException exception)
            {
                var frameDescription = frameNumber is null ? string.Empty : $" no quadro {frameNumber}";
                throw new InvalidDataException(
                    $"A cor do pixel {index}{frameDescription} da arte '{artworkKey}' no bloco '{blockId}' é inválida: '{value}'.",
                    exception);
            }

            colors[index] = color;
        }

        return colors;
    }

    private static void ValidateBlocks(IReadOnlyCollection<ContentBlock> blocks)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var block in blocks)
        {
            if (string.IsNullOrWhiteSpace(block.Id) || !ids.Add(block.Id))
            {
                throw new InvalidDataException($"ID de bloco vazio ou duplicado: '{block.Id}'.");
            }

            if (string.IsNullOrWhiteSpace(block.Name) || string.IsNullOrWhiteSpace(block.Type))
            {
                throw new InvalidDataException($"O bloco '{block.Id}' precisa de nome e tipo.");
            }

            if (block.Artwork is null)
            {
                throw new InvalidDataException($"O bloco '{block.Id}' não contém dados de arte.");
            }

            if (block.AdditionalFrames is null)
            {
                throw new InvalidDataException($"O bloco '{block.Id}' contém quadros de animação inválidos.");
            }

            if (string.Equals(block.Type, ContentBlockTypes.Food, StringComparison.OrdinalIgnoreCase))
            {
                if (block.FoodProfile is null ||
                    block.FoodProfile.SatietyPoints is < 0 or > 100 ||
                    block.FoodProfile.HappinessPoints is < -100 or > 100 ||
                    block.FoodProfile.HealthRiskPoints is < 0 or > 100)
                {
                    throw new InvalidDataException(
                        $"O alimento '{block.Id}' precisa definir saciedade e risco de saúde entre 0 e 100 e felicidade entre -100 e 100.");
                }
            }
            else if (block.FoodProfile is not null)
            {
                throw new InvalidDataException(
                    $"O bloco '{block.Id}' não pode conter dados nutricionais porque seu tipo não é 'food'.");
            }

            var expectedArtworkKeys = ContentBlockTypes.IsCharacter(block.Type)
                ? new[] { "egg", "baby", "child", "adult", "evolution_1", "evolution_2", "evolution_3" }
                : new[] { "main" };

            foreach (var key in expectedArtworkKeys)
            {
                if (!block.Artwork.TryGetValue(key, out var pixels) ||
                    pixels.Length != PixelCanvasControl.PixelCount)
                {
                    throw new InvalidDataException(
                        $"O bloco '{block.Id}' precisa de uma arte '{key}' com {PixelCanvasControl.PixelCount} pixels.");
                }
            }

            foreach (var key in block.Artwork.Keys)
            {
                if (!expectedArtworkKeys.Contains(key, StringComparer.Ordinal))
                {
                    throw new InvalidDataException($"Arte '{key}' não é válida para o bloco '{block.Id}'.");
                }
            }

            foreach (var (key, frames) in block.AdditionalFrames)
            {
                if (!expectedArtworkKeys.Contains(key, StringComparer.Ordinal))
                {
                    throw new InvalidDataException($"Quadros de animação '{key}' não são válidos para o bloco '{block.Id}'.");
                }

                if (frames is null || frames.Count == 0)
                {
                    throw new InvalidDataException(
                        $"A lista de quadros adicionais da arte '{key}' no bloco '{block.Id}' não pode estar vazia.");
                }

                if (frames.Any(frame => frame is null || frame.Length != PixelCanvasControl.PixelCount))
                {
                    throw new InvalidDataException(
                        $"Todos os quadros adicionais da arte '{key}' no bloco '{block.Id}' precisam de {PixelCanvasControl.PixelCount} pixels.");
                }
            }
        }
    }

    private sealed class LibraryManifest
    {
        public LibraryManifest()
        {
        }

        public int SchemaVersion { get; set; }
        public List<BlockManifest> Blocks { get; set; } = [];
    }

    private sealed class BlockManifest
    {
        public BlockManifest()
        {
        }

        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public Dictionary<string, string?[]> Artwork { get; set; } = [];
        public Dictionary<string, List<string?[]>>? AdditionalFrames { get; set; } = [];
        public FoodProfileManifest? FoodProfile { get; set; }
    }

    private sealed class FoodProfileManifest
    {
        public double SatietyPoints { get; set; }
        public double HappinessPoints { get; set; }
        public double HealthRiskPoints { get; set; }
    }
}
