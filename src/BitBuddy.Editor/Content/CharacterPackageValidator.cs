using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;

namespace BitBuddy.Editor.Content;

public static class CharacterPackageValidator
{
    private const string ManifestPath = "character.json";
    private const int SupportedSchemaVersion = 1;
    private const int MaximumArtworkBytes = 4 * 1024 * 1024;
    private static readonly Regex IdPattern = new("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant);
    private static readonly Regex AssetPathPattern = new(
        "^assets/[A-Za-z0-9_-]+(?:/[A-Za-z0-9_-]+)*\\.[A-Za-z0-9]+$",
        RegexOptions.CultureInvariant);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static void Validate(string packagePath, IReadOnlySet<string> foodCatalogIds)
    {
        using var archive = ZipFile.OpenRead(packagePath);
        ValidateArchiveEntryNames(archive);

        var manifestEntry = archive.GetEntry(ManifestPath)
            ?? throw new InvalidDataException($"O pacote não contém {ManifestPath}.");

        CharacterManifest manifest;
        try
        {
            using var stream = manifestEntry.Open();
            manifest = JsonSerializer.Deserialize<CharacterManifest>(stream, JsonOptions)
                ?? throw new InvalidDataException($"O manifesto {ManifestPath} está vazio ou inválido.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                $"O manifesto {ManifestPath} contém JSON inválido: {exception.Message}",
                exception);
        }

        ValidateManifest(manifest, archive, foodCatalogIds);
    }

    private static void ValidateArchiveEntryNames(ZipArchive archive)
    {
        var entryNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in archive.Entries)
        {
            var name = entry.FullName;
            if (string.IsNullOrWhiteSpace(name) ||
                name.Contains('\\') ||
                name.Contains('\0') ||
                name.StartsWith('/') ||
                name.Contains(':'))
            {
                throw new InvalidDataException($"O pacote contém um caminho inválido: '{name}'.");
            }

            var segments = name.TrimEnd('/').Split('/');
            if (segments.Any(segment => segment is "" or "." or ".."))
            {
                throw new InvalidDataException($"O pacote contém um caminho inseguro: '{name}'.");
            }

            if (!entryNames.Add(name))
            {
                throw new InvalidDataException($"O pacote contém caminhos duplicados: '{name}'.");
            }
        }
    }

    private static void ValidateManifest(
        CharacterManifest manifest,
        ZipArchive archive,
        IReadOnlySet<string> foodCatalogIds)
    {
        if (manifest.SchemaVersion != SupportedSchemaVersion)
        {
            throw new InvalidDataException(
                $"Versão de character.json não suportada: {manifest.SchemaVersion?.ToString() ?? "(ausente)"}. " +
                $"Esta versão do editor aceita {SupportedSchemaVersion}.");
        }

        RequireId(manifest.Id, "id");
        RequireText(manifest.Name, "name");
        if (manifest.Egg is null)
        {
            throw new InvalidDataException("O manifesto precisa definir 'egg'.");
        }

        ValidateEgg(manifest.Egg);
        var forms = ValidateForms(manifest.Forms, archive);
        ValidateGrowth(manifest.Growth, manifest.Egg, forms);
        ValidateHealth(manifest.Health);
        ValidateHabitat(manifest.Habitat);
        ValidateDiet(manifest.Diet, foodCatalogIds);
    }

    private static void ValidateEgg(EggManifest egg)
    {
        RequireId(egg.CategoryId, "egg.categoryId");
        RequireId(egg.FormId, "egg.formId");
        RequireId(egg.HatchFormId, "egg.hatchFormId");
        if (egg.BaseIncubationHours is not > 0)
        {
            throw new InvalidDataException("'egg.baseIncubationHours' precisa ser maior que zero.");
        }
    }

    private static Dictionary<string, FormManifest> ValidateForms(
        List<FormManifest?>? forms,
        ZipArchive archive)
    {
        if (forms is null || forms.Count < 7)
        {
            throw new InvalidDataException("'forms' precisa conter pelo menos uma forma para cada estágio.");
        }

        var formById = new Dictionary<string, FormManifest>(StringComparer.Ordinal);
        var formCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var form in forms)
        {
            if (form is null)
            {
                throw new InvalidDataException("'forms' não pode conter formas nulas.");
            }

            RequireId(form.Id, "forms[].id");
            RequireText(form.DisplayName, $"forms['{form.Id}'].displayName");
            if (!IsStage(form.Stage))
            {
                throw new InvalidDataException($"O estágio de '{form.Id}' é inválido: '{form.Stage ?? "(ausente)"}'.");
            }

            if (!formById.TryAdd(form.Id!, form))
            {
                throw new InvalidDataException($"ID de forma duplicado: '{form.Id}'.");
            }

            formCounts[form.Stage!] = formCounts.GetValueOrDefault(form.Stage!) + 1;
            if (form.Stage == "egg")
            {
                if (form.MinimumAgeWeeks is not null)
                {
                    throw new InvalidDataException($"A forma-ovo '{form.Id}' não pode ter idade mínima.");
                }
            }
            else if (form.MinimumAgeWeeks is not >= 0 or > 54)
            {
                throw new InvalidDataException(
                    $"A forma '{form.Id}' precisa de 'minimumAgeWeeks' entre 0 e 54.");
            }
            else if (form.Stage == "baby" && form.MinimumAgeWeeks != 0)
            {
                throw new InvalidDataException(
                    $"A forma Bebê '{form.Id}' precisa começar na eclosão, com idade mínima zero.");
            }

            ValidateArtworkReference(form.Id!, form.Artwork, archive);
        }

        foreach (var stage in new[] { "egg", "baby", "child", "adult" })
        {
            if (formCounts.GetValueOrDefault(stage) != 1)
            {
                throw new InvalidDataException($"'forms' precisa conter exatamente uma forma '{stage}'.");
            }
        }

        foreach (var stage in new[] { "evolution_1", "evolution_2", "evolution_3" })
        {
            if (formCounts.GetValueOrDefault(stage) < 1)
            {
                throw new InvalidDataException($"'forms' precisa conter ao menos uma forma '{stage}'.");
            }
        }

        return formById;
    }

    private static void ValidateArtworkReference(string formId, string? artwork, ZipArchive archive)
    {
        if (artwork is null ||
            !AssetPathPattern.IsMatch(artwork) ||
            artwork.Split('/').Any(segment => segment is "." or ".."))
        {
            throw new InvalidDataException($"A referência de arte da forma '{formId}' é inválida.");
        }

        var entry = archive.GetEntry(artwork);
        if (entry is null || entry.Name.Length == 0 || entry.Length == 0)
        {
            throw new InvalidDataException(
                $"A arte da forma '{formId}' aponta para um recurso ausente ou vazio: '{artwork}'.");
        }

        if (entry.Length > MaximumArtworkBytes)
        {
            throw new InvalidDataException(
                $"A arte da forma '{formId}' excede o limite de {MaximumArtworkBytes / 1024 / 1024} MB: '{artwork}'.");
        }

        try
        {
            using var entryStream = entry.Open();
            using var stream = new MemoryStream((int)entry.Length);
            var buffer = new byte[81920];
            var bytesRead = 0;
            while ((bytesRead = entryStream.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (stream.Length + bytesRead > MaximumArtworkBytes)
                {
                    throw new InvalidDataException(
                        $"A arte da forma '{formId}' excede o limite de {MaximumArtworkBytes / 1024 / 1024} MB: '{artwork}'.");
                }

                stream.Write(buffer, 0, bytesRead);
            }

            if (stream.Length != entry.Length)
            {
                throw new InvalidDataException(
                    $"O tamanho descomprimido da arte da forma '{formId}' não corresponde ao manifesto ZIP: '{artwork}'.");
            }

            stream.Position = 0;
            var decoder = BitmapDecoder.Create(
                stream,
                BitmapCreateOptions.DelayCreation,
                BitmapCacheOption.None);
            if (decoder.Frames.Count != 1)
            {
                throw new InvalidDataException(
                    $"A arte da forma '{formId}' precisa ser uma imagem estática com um quadro: '{artwork}'.");
            }

            var frame = decoder.Frames[0];
            if (frame.PixelWidth != Controls.PixelCanvasControl.PixelWidth ||
                frame.PixelHeight != Controls.PixelCanvasControl.PixelHeight)
            {
                throw new InvalidDataException(
                    $"A arte da forma '{formId}' precisa medir " +
                    $"{Controls.PixelCanvasControl.PixelWidth} × {Controls.PixelCanvasControl.PixelHeight} pixels " +
                    $"(encontrado {frame.PixelWidth} × {frame.PixelHeight}): '{artwork}'.");
            }

            var stride = checked((frame.PixelWidth * frame.Format.BitsPerPixel + 7) / 8);
            var pixels = new byte[checked(stride * frame.PixelHeight)];
            frame.CopyPixels(pixels, stride, 0);
        }
        catch (InvalidDataException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is FileFormatException or NotSupportedException or IOException or ArgumentException or OverflowException)
        {
            throw new InvalidDataException(
                $"A arte da forma '{formId}' não é uma imagem válida ou legível: '{artwork}'.",
                exception);
        }
    }

    private static void ValidateGrowth(
        GrowthManifest? growth,
        EggManifest egg,
        IReadOnlyDictionary<string, FormManifest> forms)
    {
        if (growth is null)
        {
            throw new InvalidDataException("O manifesto precisa definir 'growth'.");
        }

        if (growth.BlockWhileSeriousIllness != true || growth.LockPathAfterFirstEvolution != true)
        {
            throw new InvalidDataException(
                "'growth' precisa bloquear evoluções durante doença grave e fixar o caminho após a Evolução I.");
        }

        if (!forms.TryGetValue(egg.FormId!, out var eggForm) || eggForm.Stage != "egg")
        {
            throw new InvalidDataException("'egg.formId' precisa apontar para uma forma do estágio 'egg'.");
        }

        if (!forms.TryGetValue(egg.HatchFormId!, out var hatchForm) || hatchForm.Stage != "baby")
        {
            throw new InvalidDataException("'egg.hatchFormId' precisa apontar para uma forma do estágio 'baby'.");
        }

        var sharedIds = ValidateSharedForms(growth.SharedFormIds, forms, hatchForm.Id!);
        var paths = growth.EvolutionPaths;
        if (paths is null || paths.Count == 0)
        {
            throw new InvalidDataException("'growth.evolutionPaths' precisa conter ao menos um caminho.");
        }

        var adultForm = forms[sharedIds[2]];
        var pathIds = new HashSet<string>(StringComparer.Ordinal);
        var priorities = new HashSet<int>();
        var referencedFormIds = new HashSet<string>(sharedIds, StringComparer.Ordinal)
        {
            egg.FormId!
        };
        var defaultPathCount = 0;
        foreach (var path in paths)
        {
            if (path is null)
            {
                throw new InvalidDataException("'growth.evolutionPaths' não pode conter caminhos nulos.");
            }

            RequireId(path.Id, "growth.evolutionPaths[].id");
            if (!pathIds.Add(path.Id!))
            {
                throw new InvalidDataException($"ID de caminho duplicado: '{path.Id}'.");
            }

            var isDefault = path.IsDefault
                ?? throw new InvalidDataException($"O caminho '{path.Id}' precisa definir 'isDefault'.");
            if (isDefault)
            {
                defaultPathCount++;
                if (path.Priority is not null || path.Selection is not null)
                {
                    throw new InvalidDataException(
                        $"O caminho padrão '{path.Id}' não pode ter prioridade nem condições.");
                }
            }
            else
            {
                if (path.Priority is not > 0 || !priorities.Add(path.Priority.Value))
                {
                    throw new InvalidDataException(
                        $"O caminho condicional '{path.Id}' precisa de prioridade positiva e única.");
                }

                ValidateSelection(path.Id!, path.Selection);
            }

            ValidateEvolutionForms(path, forms, referencedFormIds, adultForm);
        }

        if (defaultPathCount != 1)
        {
            throw new InvalidDataException("'growth.evolutionPaths' precisa ter exatamente um caminho padrão.");
        }

        if (!referencedFormIds.SetEquals(forms.Keys))
        {
            var unusedForms = forms.Keys.Except(referencedFormIds, StringComparer.Ordinal);
            throw new InvalidDataException(
                $"Todas as formas precisam pertencer a um estágio compartilhado ou caminho. Sem referência: {string.Join(", ", unusedForms)}.");
        }
    }

    private static string[] ValidateSharedForms(
        List<string?>? sharedFormIds,
        IReadOnlyDictionary<string, FormManifest> forms,
        string hatchFormId)
    {
        var expectedStages = new[] { "baby", "child", "adult" };
        if (sharedFormIds is null || sharedFormIds.Count != expectedStages.Length)
        {
            throw new InvalidDataException(
                "'growth.sharedFormIds' precisa listar Bebê, Criança e Adulto, nessa ordem.");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < expectedStages.Length; index++)
        {
            var id = sharedFormIds[index];
            RequireId(id, $"growth.sharedFormIds[{index}]");
            if (!ids.Add(id!) ||
                !forms.TryGetValue(id!, out var form) ||
                form.Stage != expectedStages[index])
            {
                throw new InvalidDataException(
                    $"'growth.sharedFormIds[{index}]' precisa referenciar uma forma única do estágio '{expectedStages[index]}'.");
            }
        }

        if (!string.Equals(sharedFormIds[0], hatchFormId, StringComparison.Ordinal))
        {
            throw new InvalidDataException("'egg.hatchFormId' precisa ser a forma Bebê compartilhada.");
        }

        EnsureNonDecreasingAges(sharedFormIds.Select(id => forms[id!]), "crescimento compartilhado");
        return sharedFormIds.Select(id => id!).ToArray();
    }

    private static void ValidateEvolutionForms(
        EvolutionPathManifest path,
        IReadOnlyDictionary<string, FormManifest> forms,
        ISet<string> referencedFormIds,
        FormManifest adultForm)
    {
        var expectedStages = new[] { "evolution_1", "evolution_2", "evolution_3" };
        if (path.FormIds is null || path.FormIds.Count != expectedStages.Length)
        {
            throw new InvalidDataException(
                $"O caminho '{path.Id}' precisa listar uma forma para cada nível evolutivo, em ordem.");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var pathForms = new List<FormManifest>(expectedStages.Length);
        for (var index = 0; index < expectedStages.Length; index++)
        {
            var id = path.FormIds[index];
            RequireId(id, $"growth.evolutionPaths['{path.Id}'].formIds[{index}]");
            if (!ids.Add(id!) ||
                !forms.TryGetValue(id!, out var form) ||
                form.Stage != expectedStages[index])
            {
                throw new InvalidDataException(
                    $"A forma {index + 1} do caminho '{path.Id}' precisa pertencer ao estágio '{expectedStages[index]}'.");
            }

            referencedFormIds.Add(id!);
            pathForms.Add(form);
        }

        EnsureNonDecreasingAges(
            new[] { adultForm }.Concat(pathForms),
            $"caminho '{path.Id}'");
    }

    private static void ValidateSelection(string pathId, SelectionManifest? selection)
    {
        if (selection?.All is null || selection.All.Count == 0)
        {
            throw new InvalidDataException(
                $"O caminho condicional '{pathId}' precisa definir ao menos uma condição em 'selection.all'.");
        }

        foreach (var condition in selection.All)
        {
            if (condition is null)
            {
                throw new InvalidDataException($"O caminho '{pathId}' contém uma condição nula.");
            }

            var maxValue = condition.Metric switch
            {
                "attributes.intelligence" or
                "attributes.agilityCoordination" or
                "attributes.strength" or
                "attributes.bonding" or
                "attributes.constitution" => 100,
                "care.criticalHoursLast7Days" => 168,
                _ => throw new InvalidDataException(
                    $"Métrica de condição não suportada no caminho '{pathId}': '{condition.Metric ?? "(ausente)"}'.")
            };

            if (condition.Op is not ("gte" or "lte") ||
                condition.Value is not { } value ||
                value < 0 ||
                value > maxValue)
            {
                throw new InvalidDataException($"Condição inválida no caminho '{pathId}'.");
            }
        }
    }

    private static void EnsureNonDecreasingAges(IEnumerable<FormManifest> forms, string description)
    {
        int? previousAge = null;
        foreach (var form in forms)
        {
            var age = form.MinimumAgeWeeks
                ?? throw new InvalidDataException($"A forma '{form.Id}' precisa definir idade mínima.");
            if (previousAge is not null && age < previousAge)
            {
                throw new InvalidDataException(
                    $"As idades mínimas precisam ser crescentes ou iguais em {description}.");
            }

            previousAge = age;
        }
    }

    private static void ValidateHabitat(HabitatManifest? habitat)
    {
        if (habitat is null)
        {
            throw new InvalidDataException("O manifesto precisa definir 'habitat'.");
        }

        RequireId(habitat.Id, "habitat.id");
        var temperature = habitat.Temperature
            ?? throw new InvalidDataException("'habitat' precisa definir 'temperature'.");
        if (temperature.CriticalMinC is not { } criticalMin ||
            temperature.ComfortMinC is not { } comfortMin ||
            temperature.ComfortMaxC is not { } comfortMax ||
            temperature.CriticalMaxC is not { } criticalMax ||
            !(criticalMin < comfortMin && comfortMin < comfortMax && comfortMax < criticalMax))
        {
            throw new InvalidDataException(
                "'habitat.temperature' precisa ordenar os limites: crítico mínimo < conforto mínimo < conforto máximo < crítico máximo.");
        }
    }

    private static void ValidateHealth(HealthManifest? health)
    {
        var expectedTriggers = new HashSet<string>(StringComparer.Ordinal)
        {
            "hunger",
            "hydration",
            "sleep",
            "hygiene",
            "temperature:cold",
            "temperature:heat",
            "water_quality",
            "oral_care",
            "happiness",
            "food_risk"
        };
        if (health?.Illnesses is null || health.Illnesses.Count != expectedTriggers.Count)
        {
            throw new InvalidDataException("'health.illnesses' precisa definir uma doença para cada gatilho suportado.");
        }

        if (health.Medicines is null || health.Medicines.Count != expectedTriggers.Count)
        {
            throw new InvalidDataException("'health.medicines' precisa definir um medicamento por doença.");
        }

        if (health.FoodRiskResetOnRecovery != true)
        {
            throw new InvalidDataException("'health.foodRiskResetOnRecovery' precisa ser verdadeiro.");
        }

        var illnessesById = new Dictionary<string, IllnessManifest>(StringComparer.Ordinal);
        var seenTriggers = new HashSet<string>(StringComparer.Ordinal);
        var illnessMedicineIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var illness in health.Illnesses)
        {
            if (illness is null)
            {
                throw new InvalidDataException("'health.illnesses' não pode conter doenças nulas.");
            }

            RequireId(illness.Id, "health.illnesses[].id");
            RequireText(illness.DisplayName, $"health.illnesses['{illness.Id}'].displayName");
            if (!illnessesById.TryAdd(illness.Id!, illness))
            {
                throw new InvalidDataException($"ID de doença duplicado: '{illness.Id}'.");
            }

            var trigger = illness.Trigger
                ?? throw new InvalidDataException($"A doença '{illness.Id}' precisa definir 'trigger'.");
            var triggerKey = trigger.NeedId switch
            {
                "temperature" when trigger.TemperatureDirection is "cold" or "heat" &&
                    trigger.FoodRiskThresholdPoints is null =>
                    $"temperature:{trigger.TemperatureDirection}",
                "temperature" =>
                    throw new InvalidDataException(
                        $"A doença '{illness.Id}' precisa definir temperatura fria ou quente."),
                "food_risk" when trigger.FoodRiskThresholdPoints == 100 &&
                    trigger.TemperatureDirection is null && illness.CriticalToleranceHours == 0 =>
                    "food_risk",
                "hunger" or "hydration" or "sleep" or "hygiene" or
                "water_quality" or "oral_care" or "happiness"
                    when trigger.TemperatureDirection is null &&
                        trigger.FoodRiskThresholdPoints is null &&
                        illness.CriticalToleranceHours is > 0 => trigger.NeedId,
                _ => throw new InvalidDataException($"Gatilho de doença inválido: '{trigger.NeedId ?? "(ausente)"}'.")
            };
            if (!expectedTriggers.Contains(triggerKey) || !seenTriggers.Add(triggerKey))
            {
                throw new InvalidDataException($"Gatilho de doença duplicado ou não suportado: '{triggerKey}'.");
            }

            if (illness.HoursToAdvanced is not > 0 ||
                illness.HoursToCritical is not > 0 ||
                illness.CriticalHoursToDeath is not > 0 ||
                illness.RecoveryHours is not > 0 ||
                illness.RequiredDoseCount is not > 0)
            {
                throw new InvalidDataException(
                    $"A doença '{illness.Id}' precisa definir tempos positivos e pelo menos uma dose.");
            }

            ValidateIllnessStages(illness);
            RequireId(illness.MedicineId, $"health.illnesses['{illness.Id}'].medicineId");
            if (!illnessMedicineIds.Add(illness.MedicineId!))
            {
                throw new InvalidDataException(
                    $"O medicamento '{illness.MedicineId}' não pode tratar mais de uma doença.");
            }
        }

        if (!seenTriggers.SetEquals(expectedTriggers))
        {
            var missingTriggers = expectedTriggers.Except(seenTriggers, StringComparer.Ordinal);
            throw new InvalidDataException(
                $"Faltam doenças para os gatilhos: {string.Join(", ", missingTriggers)}.");
        }

        var medicineIds = new HashSet<string>(StringComparer.Ordinal);
        var treatedIllnessIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var medicine in health.Medicines)
        {
            if (medicine is null)
            {
                throw new InvalidDataException("'health.medicines' não pode conter medicamentos nulos.");
            }

            RequireId(medicine.Id, "health.medicines[].id");
            RequireText(medicine.DisplayName, $"health.medicines['{medicine.Id}'].displayName");
            RequireText(medicine.Description, $"health.medicines['{medicine.Id}'].description");
            RequireId(medicine.TreatsIllnessId, $"health.medicines['{medicine.Id}'].treatsIllnessId");
            if (!medicineIds.Add(medicine.Id!))
            {
                throw new InvalidDataException($"ID de medicamento duplicado: '{medicine.Id}'.");
            }

            if (!illnessesById.TryGetValue(medicine.TreatsIllnessId!, out var treatedIllness) ||
                !string.Equals(treatedIllness.MedicineId, medicine.Id, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    $"O medicamento '{medicine.Id}' não corresponde à doença '{medicine.TreatsIllnessId}'.");
            }

            if (!treatedIllnessIds.Add(medicine.TreatsIllnessId!))
            {
                throw new InvalidDataException(
                    $"Mais de um medicamento foi associado à doença '{medicine.TreatsIllnessId}'.");
            }
        }

        foreach (var illness in illnessesById.Values)
        {
            if (illness.MedicineId is null || !medicineIds.Contains(illness.MedicineId))
            {
                throw new InvalidDataException(
                    $"A doença '{illness.Id}' referencia um medicamento ausente: '{illness.MedicineId ?? "(ausente)"}'.");
            }
        }

        if (!treatedIllnessIds.SetEquals(illnessesById.Keys))
        {
            throw new InvalidDataException("Cada doença precisa de exatamente um medicamento específico.");
        }
    }

    private static void ValidateDiet(DietManifest? diet, IReadOnlySet<string> foodCatalogIds)
    {
        if (diet is null || !IsFoodPreference(diet.DefaultPreference) || diet.FoodPreferences is null)
        {
            throw new InvalidDataException("'diet' precisa definir uma preferência padrão e uma lista de alimentos.");
        }

        var foodIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var preference in diet.FoodPreferences)
        {
            if (preference is null)
            {
                throw new InvalidDataException("'diet.foodPreferences' não pode conter preferências nulas.");
            }

            RequireId(preference.FoodId, "diet.foodPreferences[].foodId");
            if (!foodCatalogIds.Contains(preference.FoodId!))
            {
                throw new InvalidDataException(
                    $"O alimento '{preference.FoodId}' não existe no catálogo global importado.");
            }

            if (!foodIds.Add(preference.FoodId!))
            {
                throw new InvalidDataException($"Preferência duplicada para o alimento '{preference.FoodId}'.");
            }

            if (!IsFoodPreference(preference.Preference) ||
                preference.HealthRiskPointsPerServing is not >= 0 or > 100)
            {
                throw new InvalidDataException(
                    $"A preferência ou o risco por porção de '{preference.FoodId}' é inválido.");
            }
        }
    }

    private static bool IsFoodPreference(string? preference) =>
        preference is "favorite" or "preferred" or "neutral" or "disliked" or "low_acceptance";

    private static void ValidateIllnessStages(IllnessManifest illness)
    {
        var expectedStages = new[] { "initial", "advanced", "critical" };
        if (illness.Stages is null || illness.Stages.Count != expectedStages.Length)
        {
            throw new InvalidDataException(
                $"A doença '{illness.Id}' precisa definir os estágios inicial, avançado e crítico.");
        }

        for (var index = 0; index < expectedStages.Length; index++)
        {
            var stage = illness.Stages[index];
            if (stage is null)
            {
                throw new InvalidDataException($"A doença '{illness.Id}' contém um estágio nulo.");
            }

            if (stage.Id != expectedStages[index])
            {
                throw new InvalidDataException(
                    $"A doença '{illness.Id}' precisa listar os estágios em ordem: inicial, avançado e crítico.");
            }

            RequireText(stage.DisplayName, $"health.illnesses['{illness.Id}'].stages['{stage.Id}'].displayName");
            if (stage.Symptoms?.Any(string.IsNullOrWhiteSpace) == true)
            {
                throw new InvalidDataException(
                    $"Os sintomas da doença '{illness.Id}' não podem conter descrições vazias.");
            }
        }
    }

    private static bool IsStage(string? stage) =>
        stage is "egg" or "baby" or "child" or "adult" or
            "evolution_1" or "evolution_2" or "evolution_3";

    private static void RequireId(string? value, string field)
    {
        if (value is null || !IdPattern.IsMatch(value))
        {
            throw new InvalidDataException($"'{field}' precisa ser um ID estável em slug ASCII.");
        }
    }

    private static void RequireText(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidDataException($"'{field}' não pode ficar vazio.");
        }
    }

    private sealed class CharacterManifest
    {
        public int? SchemaVersion { get; set; }
        public string? Id { get; set; }
        public string? Name { get; set; }
        public EggManifest? Egg { get; set; }
        public List<FormManifest?>? Forms { get; set; }
        public GrowthManifest? Growth { get; set; }
        public HealthManifest? Health { get; set; }
        public HabitatManifest? Habitat { get; set; }
        public DietManifest? Diet { get; set; }
    }

    private sealed class EggManifest
    {
        public string? CategoryId { get; set; }
        public string? FormId { get; set; }
        public string? HatchFormId { get; set; }
        public double? BaseIncubationHours { get; set; }
    }

    private sealed class FormManifest
    {
        public string? Id { get; set; }
        public string? Stage { get; set; }
        public string? DisplayName { get; set; }
        public int? MinimumAgeWeeks { get; set; }
        public string? Artwork { get; set; }
    }

    private sealed class GrowthManifest
    {
        public List<string?>? SharedFormIds { get; set; }
        public List<EvolutionPathManifest?>? EvolutionPaths { get; set; }
        public bool? BlockWhileSeriousIllness { get; set; }
        public bool? LockPathAfterFirstEvolution { get; set; }
    }

    private sealed class EvolutionPathManifest
    {
        public string? Id { get; set; }
        public bool? IsDefault { get; set; }
        public int? Priority { get; set; }
        public List<string?>? FormIds { get; set; }
        public SelectionManifest? Selection { get; set; }
    }

    private sealed class HealthManifest
    {
        public List<IllnessManifest?>? Illnesses { get; set; }
        public List<MedicineManifest?>? Medicines { get; set; }
        public bool? FoodRiskResetOnRecovery { get; set; }
    }

    private sealed class IllnessManifest
    {
        public string? Id { get; set; }
        public string? DisplayName { get; set; }
        public HealthTriggerManifest? Trigger { get; set; }
        public double? CriticalToleranceHours { get; set; }
        public List<IllnessStageManifest?>? Stages { get; set; }
        public double? HoursToAdvanced { get; set; }
        public double? HoursToCritical { get; set; }
        public double? CriticalHoursToDeath { get; set; }
        public double? RecoveryHours { get; set; }
        public string? MedicineId { get; set; }
        public int? RequiredDoseCount { get; set; }
        public double? FoodRiskThresholdPoints { get; set; }
    }

    private sealed class HealthTriggerManifest
    {
        public string? NeedId { get; set; }
        public string? TemperatureDirection { get; set; }
        public double? FoodRiskThresholdPoints { get; set; }
    }

    private sealed class IllnessStageManifest
    {
        public string? Id { get; set; }
        public string? DisplayName { get; set; }
        public List<string>? Symptoms { get; set; }
    }

    private sealed class MedicineManifest
    {
        public string? Id { get; set; }
        public string? DisplayName { get; set; }
        public string? TreatsIllnessId { get; set; }
        public string? Description { get; set; }
    }

    private sealed class HabitatManifest
    {
        public string? Id { get; set; }
        public TemperatureManifest? Temperature { get; set; }
    }

    private sealed class TemperatureManifest
    {
        public double? CriticalMinC { get; set; }
        public double? ComfortMinC { get; set; }
        public double? ComfortMaxC { get; set; }
        public double? CriticalMaxC { get; set; }
    }

    private sealed class DietManifest
    {
        public string? DefaultPreference { get; set; }
        public List<FoodPreferenceManifest?>? FoodPreferences { get; set; }
    }

    private sealed class FoodPreferenceManifest
    {
        public string? FoodId { get; set; }
        public string? Preference { get; set; }
        public double? HealthRiskPointsPerServing { get; set; }
    }

    private sealed class SelectionManifest
    {
        public List<ConditionManifest?>? All { get; set; }
    }

    private sealed class ConditionManifest
    {
        public string? Metric { get; set; }
        public string? Op { get; set; }
        public double? Value { get; set; }
    }
}
