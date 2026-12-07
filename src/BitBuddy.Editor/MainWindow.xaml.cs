using BitBuddy.Editor.Content;
using BitBuddy.Editor.Controls;
using Microsoft.Win32;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace BitBuddy.Editor;

public partial class MainWindow : Window
{
    private static readonly (string Id, string Name)[] Stages =
    [
        ("egg", "Ovo"),
        ("baby", "Bebê"),
        ("child", "Criança"),
        ("adult", "Adulto"),
        ("evolution_1", "Evolução I"),
        ("evolution_2", "Evolução II"),
        ("evolution_3", "Evolução III")
    ];

    private static readonly Color[] InitialPalette =
    [
        Colors.Black,
        Colors.White,
        Color.FromRgb(40, 40, 48),
        Color.FromRgb(120, 120, 130),
        Color.FromRgb(231, 76, 60),
        Color.FromRgb(243, 156, 18),
        Color.FromRgb(241, 196, 15),
        Color.FromRgb(46, 204, 113),
        Color.FromRgb(26, 188, 156),
        Color.FromRgb(52, 152, 219),
        Color.FromRgb(52, 73, 94),
        Color.FromRgb(142, 68, 173),
        Color.FromRgb(233, 30, 99),
        Color.FromRgb(121, 85, 72),
        Color.FromRgb(255, 204, 188),
        Color.FromRgb(175, 221, 229),
        Color.FromRgb(23, 73, 82),
        Color.FromRgb(48, 177, 174),
        Color.FromRgb(244, 235, 213),
        Color.FromRgb(244, 124, 107),
        Color.FromRgb(255, 249, 232)
    ];

    private readonly List<ContentBlock> _blocks = [];
    private readonly List<Button> _paletteButtons = [];
    private readonly DispatcherTimer _animationPreviewTimer = new()
    {
        Interval = TimeSpan.FromMilliseconds(500)
    };
    private Color _selectedColor = Colors.Black;
    private ContentBlock? _activeBlock;
    private int _activeBlockIndex = -1;
    private int _activeStageIndex = -1;
    private int _activeFrameIndex;
    private int _frameBeforePreview;
    private bool _suppressBlockSelection;

    public MainWindow()
    {
        InitializeComponent();

        _animationPreviewTimer.Tick += OnAnimationPreviewTick;
        Closed += (_, _) => _animationPreviewTimer.Stop();
        BuildPalette();
        PixelCanvas.PixelsChanged += OnPixelsChanged;
        SideRibbonsToggle.IsChecked = true;
        AddBlock(ContentBlockTypes.Character, "Novo personagem");
        SelectColor(_selectedColor);
        EditorStatusText.Text = $"Lápis ativo · {_selectedColor}";
        UpdateStageProgress();
    }

    private void BuildPalette()
    {
        foreach (var color in InitialPalette)
        {
            AddPaletteColor(color);
        }
    }

    private void AddPaletteColor(Color color)
    {
        if (_paletteButtons.Any(button => Equals(button.Tag, color)))
        {
            SelectColor(color);
            return;
        }

        var swatch = new Button
        {
            Width = 36,
            Height = 36,
            Padding = new Thickness(0),
            Margin = new Thickness(3),
            Background = new SolidColorBrush(color),
            BorderBrush = new SolidColorBrush(Color.FromRgb(75, 88, 104)),
            BorderThickness = new Thickness(1),
            ToolTip = color.ToString(),
            Tag = color
        };
        swatch.Click += (_, _) => SelectColor(color);
        _paletteButtons.Add(swatch);
        PalettePanel.Children.Add(swatch);
    }

    private void SelectColor(Color color)
    {
        _selectedColor = color;
        PixelCanvas.SetDrawingColor(color);
        SelectedColorPreview.Background = new SolidColorBrush(color);

        foreach (var button in _paletteButtons)
        {
            var isSelected = Equals(button.Tag, color);
            button.BorderBrush = isSelected
                ? Brushes.White
                : new SolidColorBrush(Color.FromRgb(75, 88, 104));
            button.BorderThickness = isSelected ? new Thickness(2) : new Thickness(1);
        }
    }

    private static ContentBlock CreateBlock(string type, string name)
    {
        var artwork = ContentBlockTypes.IsCharacter(type)
            ? Stages.ToDictionary(stage => stage.Id, _ => new Color?[PixelCanvasControl.PixelCount])
            : new Dictionary<string, Color?[]>(StringComparer.Ordinal)
            {
                ["main"] = new Color?[PixelCanvasControl.PixelCount]
            };

        return new ContentBlock
        {
            Name = name,
            Type = type,
            Artwork = artwork
        };
    }

    private void AddBlock(string type, string name)
    {
        SaveActiveArtwork();
        _blocks.Add(CreateBlock(type, name));
        RefreshBlocksList(_blocks[^1].Id);
    }

    private void RefreshBlocksList(string selectedBlockId)
    {
        _suppressBlockSelection = true;
        BlocksList.Items.Clear();
        for (var index = 0; index < _blocks.Count; index++)
        {
            var block = _blocks[index];
            BlocksList.Items.Add(new ListBoxItem
            {
                Content = GetBlockLabel(block),
                Tag = block.Id
            });

            if (string.Equals(block.Id, selectedBlockId, StringComparison.Ordinal))
            {
                BlocksList.SelectedIndex = index;
            }
        }

        _suppressBlockSelection = false;
        if (BlocksList.SelectedIndex >= 0)
        {
            ActivateBlock(BlocksList.SelectedIndex);
        }
    }

    private static string GetBlockLabel(ContentBlock block) =>
        $"{GetBlockTypeName(block.Type)} · {block.Name}";

    private static string GetBlockTypeName(string type) => type.ToLowerInvariant() switch
    {
        ContentBlockTypes.Character => "Personagem",
        ContentBlockTypes.Egg => "Ovo",
        ContentBlockTypes.Food => "Comida",
        ContentBlockTypes.Item => "Item",
        ContentBlockTypes.Habitat => "Habitat",
        _ => "Outro"
    };

    private void ActivateBlock(int index)
    {
        StopAnimationPreview();
        SaveActiveArtwork();
        _activeBlockIndex = index;
        _activeBlock = _blocks[index];
        _activeStageIndex = -1;
        _activeFrameIndex = 0;
        ContentNameBox.Text = _activeBlock.Name;
        BuildArtworkList();
        UpdateFrameControls();

        if (StagesList.Items.Count > 0)
        {
            StagesList.SelectedIndex = 0;
        }
    }

    private void BuildArtworkList()
    {
        StagesList.Items.Clear();
        if (_activeBlock is null)
        {
            return;
        }

        var isCharacter = ContentBlockTypes.IsCharacter(_activeBlock.Type);
        ArtworkSectionTitle.Text = isCharacter ? "ESTÁGIOS DO PERSONAGEM" : "ARTE DO BLOCO";
        if (isCharacter)
        {
            for (var index = 0; index < Stages.Length; index++)
            {
                StagesList.Items.Add(new ListBoxItem
                {
                    Content = GetStageLabel(index),
                    Tag = index
                });
            }
        }
        else
        {
            StagesList.Items.Add(new ListBoxItem
            {
                Content = GetMainArtworkLabel(),
                Tag = 0
            });
        }
    }

    private void OnBlockSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressBlockSelection || BlocksList.SelectedIndex < 0)
        {
            return;
        }

        ActivateBlock(BlocksList.SelectedIndex);
    }

    private void OnStageSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_activeBlock is null || StagesList.SelectedIndex < 0)
        {
            return;
        }

        StopAnimationPreview();
        SaveActiveArtwork();
        _activeStageIndex = StagesList.SelectedIndex;
        _activeFrameIndex = 0;
        LoadActiveFrame();
        EditorStatusText.Text = ContentBlockTypes.IsCharacter(_activeBlock.Type)
            ? $"Desenhando o estágio {Stages[_activeStageIndex].Name}."
            : $"Desenhando o bloco: {_activeBlock.Name}.";
        UpdateStageProgress();
        UpdateFrameControls();
    }

    private void OnPixelsChanged(object? sender, EventArgs e)
    {
        UpdateStageProgress();
    }

    private void SaveActiveArtwork()
    {
        if (_activeBlock is null || _activeStageIndex < 0)
        {
            return;
        }

        var artworkKey = GetArtworkKey(_activeStageIndex);
        if (_activeFrameIndex == 0)
        {
            _activeBlock.Artwork[artworkKey] = PixelCanvas.CopyPixels();
            return;
        }

        var additionalFrames = _activeBlock.AdditionalFrames[artworkKey];
        additionalFrames[_activeFrameIndex - 1] = PixelCanvas.CopyPixels();
    }

    private int GetActiveFrameCount()
    {
        if (_activeBlock is null || _activeStageIndex < 0)
        {
            return 0;
        }

        var artworkKey = GetArtworkKey(_activeStageIndex);
        return 1 + (_activeBlock.AdditionalFrames.TryGetValue(artworkKey, out var frames)
            ? frames.Count
            : 0);
    }

    private Color?[] GetActiveFramePixels()
    {
        if (_activeBlock is null || _activeStageIndex < 0)
        {
            throw new InvalidOperationException("Nenhum estágio está selecionado.");
        }

        var artworkKey = GetArtworkKey(_activeStageIndex);
        if (_activeFrameIndex == 0)
        {
            return _activeBlock.Artwork[artworkKey];
        }

        return _activeBlock.AdditionalFrames[artworkKey][_activeFrameIndex - 1];
    }

    private void LoadActiveFrame()
    {
        if (_activeBlock is null || _activeStageIndex < 0)
        {
            return;
        }

        PixelCanvas.LoadPixels(GetActiveFramePixels());
    }

    private void UpdateFrameControls()
    {
        var frameCount = GetActiveFrameCount();
        var hasArtwork = frameCount > 0;
        var isPreviewing = _animationPreviewTimer.IsEnabled;
        var canEditArtwork = hasArtwork && !isPreviewing;

        FramePositionText.Text = hasArtwork
            ? $"Quadro {_activeFrameIndex + 1} de {frameCount}"
            : "Selecione uma arte";
        PreviousFrameButton.IsEnabled = canEditArtwork && _activeFrameIndex > 0;
        NextFrameButton.IsEnabled = canEditArtwork && _activeFrameIndex < frameCount - 1;
        DuplicateFrameButton.IsEnabled = canEditArtwork;
        RemoveFrameButton.IsEnabled = canEditArtwork && _activeFrameIndex > 0;
        AnimationPreviewToggle.IsEnabled = hasArtwork && (frameCount > 1 || isPreviewing);
        AnimationFrameControls.IsEnabled = hasArtwork;
        DrawToolButton.IsEnabled = canEditArtwork;
        EraserToolButton.IsEnabled = canEditArtwork;
        FillToolButton.IsEnabled = canEditArtwork;
        UndoButton.IsEnabled = canEditArtwork;
        RedoButton.IsEnabled = canEditArtwork;
        ClearArtworkButton.IsEnabled = canEditArtwork;
    }

    private void StopAnimationPreview()
    {
        if (AnimationPreviewToggle.IsChecked == true)
        {
            AnimationPreviewToggle.IsChecked = false;
        }
        else
        {
            _animationPreviewTimer.Stop();
        }
    }

    private void OnPreviousFrameClick(object sender, RoutedEventArgs e)
    {
        if (_activeFrameIndex == 0 || _animationPreviewTimer.IsEnabled)
        {
            return;
        }

        SaveActiveArtwork();
        _activeFrameIndex--;
        LoadActiveFrame();
        UpdateFrameControls();
    }

    private void OnNextFrameClick(object sender, RoutedEventArgs e)
    {
        if (_activeFrameIndex >= GetActiveFrameCount() - 1 || _animationPreviewTimer.IsEnabled)
        {
            return;
        }

        SaveActiveArtwork();
        _activeFrameIndex++;
        LoadActiveFrame();
        UpdateFrameControls();
    }

    private void OnDuplicateFrameClick(object sender, RoutedEventArgs e)
    {
        if (_activeBlock is null || _activeStageIndex < 0 || _animationPreviewTimer.IsEnabled)
        {
            return;
        }

        SaveActiveArtwork();
        var artworkKey = GetArtworkKey(_activeStageIndex);
        if (!_activeBlock.AdditionalFrames.TryGetValue(artworkKey, out var frames))
        {
            frames = [];
            _activeBlock.AdditionalFrames.Add(artworkKey, frames);
        }

        frames.Insert(_activeFrameIndex, PixelCanvas.CopyPixels());
        _activeFrameIndex++;
        LoadActiveFrame();
        UpdateStageProgress();
        UpdateFrameControls();
        EditorStatusText.Text = "Quadro duplicado; edite-o para criar a próxima pose.";
    }

    private void OnRemoveFrameClick(object sender, RoutedEventArgs e)
    {
        if (_activeBlock is null || _activeStageIndex < 0 ||
            _activeFrameIndex == 0 || _animationPreviewTimer.IsEnabled)
        {
            return;
        }

        SaveActiveArtwork();
        var artworkKey = GetArtworkKey(_activeStageIndex);
        var frames = _activeBlock.AdditionalFrames[artworkKey];
        frames.RemoveAt(_activeFrameIndex - 1);
        if (frames.Count == 0)
        {
            _activeBlock.AdditionalFrames.Remove(artworkKey);
        }

        _activeFrameIndex--;
        LoadActiveFrame();
        UpdateStageProgress();
        UpdateFrameControls();
        EditorStatusText.Text = "Quadro removido.";
    }

    private void OnAnimationPreviewChanged(object sender, RoutedEventArgs e)
    {
        if (AnimationPreviewToggle.IsChecked == true)
        {
            if (_activeBlock is null || _activeStageIndex < 0 || GetActiveFrameCount() < 2)
            {
                AnimationPreviewToggle.IsChecked = false;
                EditorStatusText.Text = "Adicione pelo menos dois quadros para pré-visualizar a animação.";
                return;
            }

            SaveActiveArtwork();
            _frameBeforePreview = _activeFrameIndex;
            PixelCanvas.IsEnabled = false;
            _animationPreviewTimer.Start();
            UpdateFrameControls();
            return;
        }

        _animationPreviewTimer.Stop();
        PixelCanvas.IsEnabled = true;
        if (_activeBlock is not null && _activeStageIndex >= 0)
        {
            _activeFrameIndex = Math.Min(_frameBeforePreview, GetActiveFrameCount() - 1);
            LoadActiveFrame();
        }

        UpdateFrameControls();
    }

    private void OnAnimationPreviewTick(object? sender, EventArgs e)
    {
        var frameCount = GetActiveFrameCount();
        if (frameCount < 2)
        {
            StopAnimationPreview();
            return;
        }

        _activeFrameIndex = (_activeFrameIndex + 1) % frameCount;
        LoadActiveFrame();
        UpdateFrameControls();
    }

    private string GetArtworkKey(int stageIndex) =>
        ContentBlockTypes.IsCharacter(_activeBlock!.Type)
            ? Stages[stageIndex].Id
            : "main";

    private bool StageHasArt(int index)
    {
        if (_activeBlock is null)
        {
            return false;
        }

        var key = GetArtworkKey(index);
        if (index == _activeStageIndex && PixelCanvas.ColoredPixelCount > 0)
        {
            return true;
        }

        return _activeBlock.Artwork[key].Any(pixel => pixel.HasValue) ||
            (_activeBlock.AdditionalFrames.TryGetValue(key, out var frames) &&
             frames.Any(frame => frame.Any(pixel => pixel.HasValue)));
    }

    private string GetStageLabel(int index)
    {
        var completed = StageHasArt(index);
        return $"{index + 1}. {Stages[index].Name}  ·  {(completed ? "com arte" : "vazio")}";
    }

    private string GetMainArtworkLabel() =>
        $"Arte principal  ·  {(PixelCanvas.ColoredPixelCount > 0 ? "com arte" : "vazio")}";

    private void UpdateStageProgress()
    {
        if (_activeBlock is null)
        {
            return;
        }

        if (ContentBlockTypes.IsCharacter(_activeBlock.Type))
        {
            var completedStages = Enumerable.Range(0, Stages.Length).Count(StageHasArt);
            StageProgressText.Text = $"Etapas com arte: {completedStages}/7";

            for (var index = 0; index < Stages.Length; index++)
            {
                if (StagesList.Items[index] is ListBoxItem item)
                {
                    item.Content = GetStageLabel(index);
                }
            }
        }
        else
        {
            StageProgressText.Text = $"Pixels desenhados: {PixelCanvas.ColoredPixelCount}";
            if (StagesList.Items.Count > 0 && StagesList.Items[0] is ListBoxItem item)
            {
                item.Content = GetMainArtworkLabel();
            }
        }

        PixelCountText.Text =
            $"{PixelCanvasControl.PixelWidth} × {PixelCanvasControl.PixelHeight} px · {PixelCanvas.ColoredPixelCount} pixels desenhados";
    }

    private void OnNewBlockClick(object sender, RoutedEventArgs e)
    {
        var type = (NewBlockTypeBox.SelectedItem as ComboBoxItem)?.Tag?.ToString()
            ?? ContentBlockTypes.Other;
        var name = type == ContentBlockTypes.Character
            ? "Novo personagem"
            : $"Novo bloco de {GetBlockTypeName(type).ToLowerInvariant()}";
        AddBlock(type, name);
    }

    private void OnContentNameChanged(object sender, TextChangedEventArgs e)
    {
        if (_activeBlock is null || _activeBlockIndex < 0)
        {
            return;
        }

        _activeBlock.Name = ContentNameBox.Text;
        if (BlocksList.Items[_activeBlockIndex] is ListBoxItem item)
        {
            item.Content = GetBlockLabel(_activeBlock);
        }
    }

    private void OnSaveLibraryClick(object sender, RoutedEventArgs e)
    {
        StopAnimationPreview();
        SaveActiveArtwork();
        var dialog = new SaveFileDialog
        {
            Title = "Salvar base de blocos BitBuddy",
            Filter = "Base BitBuddy (*.bbpack)|*.bbpack",
            DefaultExt = ".bbpack",
            AddExtension = true
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            ContentLibraryPackage.Save(dialog.FileName, _blocks);
            EditorStatusText.Text = $"Base salva: {System.IO.Path.GetFileName(dialog.FileName)}.";
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            ShowPackageError("Não foi possível salvar a base.", exception);
        }
    }

    private void OnImportLibraryClick(object sender, RoutedEventArgs e)
    {
        StopAnimationPreview();
        var dialog = new OpenFileDialog
        {
            Title = "Importar base de blocos BitBuddy",
            Filter = "Base BitBuddy (*.bbpack)|*.bbpack",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var importedBlocks = ContentLibraryPackage.Load(dialog.FileName);
            var existingIds = _blocks.Select(block => block.Id).ToHashSet(StringComparer.Ordinal);
            var conflict = importedBlocks.FirstOrDefault(block => existingIds.Contains(block.Id));
            if (conflict is not null)
            {
                throw new InvalidDataException(
                    $"O bloco '{conflict.Name}' já existe nesta base (ID {conflict.Id}). Nenhum bloco foi importado.");
            }

            SaveActiveArtwork();
            var selectedId = _activeBlock?.Id ?? importedBlocks.FirstOrDefault()?.Id;
            _blocks.AddRange(importedBlocks);
            if (selectedId is not null)
            {
                RefreshBlocksList(selectedId);
            }

            EditorStatusText.Text = importedBlocks.Count == 0
                ? "A base importada não contém blocos."
                : $"{importedBlocks.Count} bloco(s) importado(s) para a biblioteca.";
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
        {
            ShowPackageError("Não foi possível importar a base.", exception);
        }
    }

    private void OnValidateCharacterPackageClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Validar pacote de personagem BitBuddy",
            Filter = "Pacote de personagem (*.zip)|*.zip",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            CharacterPackageValidator.Validate(dialog.FileName);
            var message = $"Pacote de personagem válido: {System.IO.Path.GetFileName(dialog.FileName)}.";
            EditorStatusText.Text = message;
            MessageBox.Show(this, message, "BitBuddy", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
        {
            ShowPackageError("Não foi possível validar o pacote de personagem.", exception);
        }
    }

    private void ShowPackageError(string title, Exception exception)
    {
        EditorStatusText.Text = title;
        MessageBox.Show(this, $"{title}\n\n{exception.Message}", "BitBuddy", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private void OnDrawClick(object sender, RoutedEventArgs e)
    {
        PixelCanvas.SetPencilMode();
        EditorStatusText.Text = $"Lápis ativo · {_selectedColor}";
    }

    private void OnEraseClick(object sender, RoutedEventArgs e)
    {
        PixelCanvas.SetEraserMode(true);
        EditorStatusText.Text = "Borracha ativa · clique e arraste para apagar pixels.";
    }

    private void OnFillClick(object sender, RoutedEventArgs e)
    {
        PixelCanvas.SetFillMode();
        EditorStatusText.Text = "Balde ativo · preenche a área conectada com a cor selecionada.";
    }

    private void OnUndoClick(object sender, RoutedEventArgs e)
    {
        PixelCanvas.Undo();
    }

    private void OnRedoClick(object sender, RoutedEventArgs e)
    {
        PixelCanvas.Redo();
    }

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(
            this,
            "Limpar o desenho deste estágio? Os outros estágios e blocos não serão alterados.",
            "Limpar arte",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (answer == MessageBoxResult.Yes)
        {
            PixelCanvas.Clear();
        }
    }

    private void OnAddColorClick(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ColorConverter.ConvertFromString(HexColorBox.Text) is not Color color)
            {
                throw new FormatException("Informe uma cor hexadecimal válida.");
            }

            AddPaletteColor(color);
            EditorStatusText.Text = $"Cor adicionada à paleta: {color}.";
        }
        catch (FormatException)
        {
            EditorStatusText.Text = "Cor inválida. Use um valor como #FF52B788.";
        }
    }

    private void OnSideRibbonsChanged(object sender, RoutedEventArgs e)
    {
        var showSideRibbons = SideRibbonsToggle.IsChecked == true;
        var sideWidth = showSideRibbons ? new GridLength(48) : new GridLength(0);
        LeftRibbonColumn.Width = sideWidth;
        RightRibbonColumn.Width = sideWidth;
        LeftRibbon.Visibility = showSideRibbons ? Visibility.Visible : Visibility.Collapsed;
        RightRibbon.Visibility = showSideRibbons ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_animationPreviewTimer.IsEnabled ||
            Keyboard.Modifiers != ModifierKeys.Control ||
            Keyboard.FocusedElement is TextBoxBase)
        {
            return;
        }

        if (e.Key == Key.Z)
        {
            PixelCanvas.Undo();
            e.Handled = true;
        }
        else if (e.Key == Key.Y)
        {
            PixelCanvas.Redo();
            e.Handled = true;
        }
    }
}
