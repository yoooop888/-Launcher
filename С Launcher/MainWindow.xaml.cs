using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.Installer.Forge;
using CmlLib.Core.Installer.NeoForge;
using CmlLib.Core.ModLoaders.FabricMC;
using CmlLib.Core.ProcessBuilder;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.IO.Path;



namespace С_Launcher
{
    public class ModItem
    {
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Slug { get; set; } = "";
        public int CurseForgeId { get; set; } = 0;
        public string WebsiteUrl { get; set; } = "";
        public bool IsCurseForge { get; set; } = false;
        public string DisplayText => $"{(IsCurseForge ? "[CurseForge]" : "[Modrinth]")} {Title} — {Description}";
    }

    public class RainDrop
    {
        public Line Shape { get; set; } = null!;
        public double Speed { get; set; }
        public double Length { get; set; }
    }

    public partial class MainWindow : Window
    {
        private readonly string BaseDir = @"C:\MyCustomLauncher";
        private readonly string ProfilesDir = @"C:\MyCustomLauncher\profiles";
        private readonly string CfKeyFile = @"C:\MyCustomLauncher\cf_key.txt";
        private readonly string AccountsFile = @"C:\MyCustomLauncher\accounts.txt";
        private readonly string FriendsFile = @"C:\MyCustomLauncher\friends.txt";
        private readonly HttpClient _http = new HttpClient();

        private readonly List<RainDrop> _rainDrops = new List<RainDrop>();
        private readonly Random _rand = new Random();
        private Canvas _rainCanvas = null!;

        // Вкладки
        private Grid _panelHome = null!;
        private Grid _panelMods = null!;
        private Grid _panelAccounts = null!;
        private Grid _panelFriends = null!;

        // Контролы
        private TextBox _txtProfileName = null!;
        private ComboBox _comboNewVersion = null!;
        private ComboBox _comboLoader = null!;
        private TextBlock _lblStatus = null!;
        private TextBlock _lblProgressTitle = null!;
        private ProgressBar _progressBar = null!;
        private Slider _sliderRam = null!;
        private TextBlock _lblRam = null!;
        private ComboBox _comboAccounts = null!;
        private ComboBox _comboProfiles = null!;
        private Button _btnPlay = null!;

        // Моды, Аккаунты, Друзья
        private RadioButton _rbCurseForge = null!;
        private TextBox _txtCfKey = null!;
        private TextBox _txtModSearch = null!;
        private ListBox _listMods = null!;
        private ComboBox _comboAccType = null!;
        private TextBox _txtNewAcc = null!;
        private ListBox _listAccounts = null!;
        private TextBox _txtFriendNick = null!;
        private ListBox _listFriends = null!;

        private const int RadarPort = 45678;
        private readonly Dictionary<string, (string Build, DateTime LastSeen)> _onlineFriends = new();
        private readonly List<string> _savedFriends = new();

        public MainWindow()
        {


            _http.DefaultRequestHeaders.Add("User-Agent", "CLauncher/4.0");
            Directory.CreateDirectory(BaseDir);
            
           
        Directory.CreateDirectory(ProfilesDir);
            
            

            BuildPurpleUI();
            LoadAccounts();
            LoadFriends();
            RefreshProfilesList();
            string defaultCfKey = "$2a$10$z3YD4BSixrwdvjfRtdKCjOshwcPEakd.BuwEMZynKkgydzux/pWqO";
            if (!File.Exists(CfKeyFile))
            {
                File.WriteAllText(CfKeyFile, defaultCfKey);
            }
            _txtCfKey.Text = File.ReadAllText(CfKeyFile).Trim();

            Loaded += (s, e) =>
            {
                InitPurpleRain();
                StartFriendRadar();
            };
        }

        private Button MakeGlowButton(string text, string bgHex, double height = 35, double fontSize = 13)
        {
            var btn = new Button
            {
                Content = text,
                Height = height,
                FontSize = fontSize,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Background = (SolidColorBrush)new BrushConverter().ConvertFrom(bgHex)!,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                Padding = new Thickness(12, 0, 12, 0)
            };

            btn.MouseEnter += (s, e) =>
            {
                btn.Background = (SolidColorBrush)new BrushConverter().ConvertFrom("#9333EA")!;
                btn.Effect = new DropShadowEffect { Color = Colors.Violet, BlurRadius = 18, ShadowDepth = 0, Opacity = 0.95 };
            };
            btn.MouseLeave += (s, e) =>
            {
                btn.Background = (SolidColorBrush)new BrushConverter().ConvertFrom(bgHex)!;
                btn.Effect = null;
            };
            return btn;
        }

        private void BuildPurpleUI()
        {
            var root = new Grid();

            // Слой 0: Фиолетовый дождь
            _rainCanvas = new Canvas { IsHitTestVisible = false };
            _rainCanvas.Background = new LinearGradientBrush(
                (Color)ColorConverter.ConvertFromString("#160F29"),
                (Color)ColorConverter.ConvertFromString("#241445"), 45);
            root.Children.Add(_rainCanvas);

            // Слой 1: Сетка интерфейса
            var mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(78) });

            var topGrid = new Grid();
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(245) });

            var leftContainer = new Grid();

            // === 1. ГЛАВНАЯ ===
            _panelHome = new Grid();
            _panelHome.RowDefinitions.Add(new RowDefinition { Height = new GridLength(215) });
            _panelHome.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var creatorBanner = new Border { Background = (Brush)new BrushConverter().ConvertFrom("#CC3B0764")!, Padding = new Thickness(18) };
            var creatorStack = new StackPanel();
            creatorStack.Children.Add(new TextBlock { Text = "СОЗДАТЬ НОВУЮ СБОРКУ (1.20.1 — 26.4)", Foreground = Brushes.Plum, FontWeight = FontWeights.Bold, FontSize = 15, Margin = new Thickness(0, 0, 0, 10) });

            var inputsRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            _txtProfileName = new TextBox { Text = "PurpleBuild", Width = 230, Height = 32, Background = (Brush)new BrushConverter().ConvertFrom("#2E1065")!, Foreground = Brushes.White, Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 0, 10, 0) };
            _comboNewVersion = new ComboBox { Width = 120, Height = 32, IsEditable = true, Text = "1.20.1", Margin = new Thickness(0, 0, 10, 0) };
            foreach (var v in new[] { "26.4", "26.3", "26.1", "1.21.4", "1.21.1", "1.20.4", "1.20.1" }) _comboNewVersion.Items.Add(v);

            _comboLoader = new ComboBox { Width = 130, Height = 32 };
            foreach (var l in new[] { "Vanilla", "Fabric", "Forge", "NeoForge" }) _comboLoader.Items.Add(l);
            _comboLoader.SelectedIndex = 0;

            var btnCreate = MakeGlowButton("➕ Создать сборку", "#7C3AED", 32);
            btnCreate.Margin = new Thickness(10, 0, 0, 0);
            btnCreate.Click += BtnCreateProfile_Click;

            inputsRow.Children.Add(_txtProfileName);
            inputsRow.Children.Add(_comboNewVersion);
            inputsRow.Children.Add(_comboLoader);
            inputsRow.Children.Add(btnCreate);
            creatorStack.Children.Add(inputsRow);

            _lblStatus = new TextBlock { Text = "Выбери версию, загрузчик и нажми «Создать сборку»", Foreground = Brushes.Lavender, FontSize = 13 };
            creatorStack.Children.Add(_lblStatus);
            creatorBanner.Child = creatorStack;
            Grid.SetRow(creatorBanner, 0);
            _panelHome.Children.Add(creatorBanner);

            var bottomInfo = new StackPanel { Margin = new Thickness(25) };
            bottomInfo.Children.Add(new TextBlock { Text = "Добро пожаловать в С Launcher!", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 10) });
            bottomInfo.Children.Add(new TextBlock { Text = "• Поддержка всех версий с 1.20.1 по 26.4 и загрузчиков Vanilla, Fabric, Forge, NeoForge.", Foreground = Brushes.Thistle, FontSize = 13, Margin = new Thickness(0, 0, 0, 6) });
            bottomInfo.Children.Add(new TextBlock { Text = "• Поиск модов напрямую с Modrinth и CurseForge в 1 клик.", Foreground = Brushes.Thistle, FontSize = 13, Margin = new Thickness(0, 0, 0, 18) });

            _lblProgressTitle = new TextBlock { Text = "Прогресс загрузки:", Foreground = Brushes.White, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 6) };
            _progressBar = new ProgressBar { Height = 14, Background = (Brush)new BrushConverter().ConvertFrom("#1E1B2E")!, Foreground = (Brush)new BrushConverter().ConvertFrom("#A855F7")! };
            bottomInfo.Children.Add(_lblProgressTitle);
            bottomInfo.Children.Add(_progressBar);
            Grid.SetRow(bottomInfo, 1);
            _panelHome.Children.Add(bottomInfo);

            // === 2. МОДЫ ===
            _panelMods = new Grid { Visibility = Visibility.Collapsed, Margin = new Thickness(20) };
            _panelMods.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _panelMods.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _panelMods.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var modTop = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            var btnBack1 = MakeGlowButton("← Назад", "#6D28D9", 30); btnBack1.Click += (s, e) => ShowPanel(_panelHome);
            var rbMr = new RadioButton { Content = "Modrinth", Foreground = Brushes.White, IsChecked = true, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(15, 0, 15, 0) };
            _rbCurseForge = new RadioButton { Content = "CurseForge", Foreground = Brushes.Orange, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 15, 0) };
            _txtCfKey = new TextBox { Width = 200, Height = 26, ToolTip = "API ключ CurseForge", Background = (Brush)new BrushConverter().ConvertFrom("#1E1538")!, Foreground = Brushes.White };
            var btnSaveKey = MakeGlowButton("Сохранить ключ", "#7C3AED", 26, 11);
            btnSaveKey.Margin = new Thickness(6, 0, 0, 0);
            btnSaveKey.Click += (s, e) => { File.WriteAllText(CfKeyFile, _txtCfKey.Text.Trim()); MessageBox.Show("Ключ сохранён!"); };
            modTop.Children.Add(btnBack1); modTop.Children.Add(rbMr); modTop.Children.Add(_rbCurseForge); modTop.Children.Add(_txtCfKey); modTop.Children.Add(btnSaveKey);
            Grid.SetRow(modTop, 0); _panelMods.Children.Add(modTop);
            var searchRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            _txtModSearch = new TextBox { Text = "jei", Width = 540, Height = 34, Background = (Brush)new BrushConverter().ConvertFrom("#2E1065")!, Foreground = Brushes.White, Padding = new Thickness(8, 6, 8, 6), FontSize = 14 };
            var btnSearch = MakeGlowButton("🔍 Найти", "#7C3AED", 34); btnSearch.Margin = new Thickness(10, 0, 0, 0); btnSearch.Click += BtnSearchMods_Click;
            searchRow.Children.Add(_txtModSearch); searchRow.Children.Add(btnSearch);
            Grid.SetRow(searchRow, 1); _panelMods.Children.Add(searchRow);
            var modsBottom = new DockPanel();
            var btnInstallMod = MakeGlowButton("⬇ Скачать выбранный мод в сборку", "#16A34A", 38);
            DockPanel.SetDock(btnInstallMod, Dock.Bottom);
            btnInstallMod.Margin = new Thickness(0, 10, 0, 0);
            btnInstallMod.Click += BtnDownloadSelectedMod_Click;
            _listMods = new ListBox { Background = (Brush)new BrushConverter().ConvertFrom("#CC1E1538")!, Foreground = Brushes.White, DisplayMemberPath = "DisplayText" };
            modsBottom.Children.Add(btnInstallMod); modsBottom.Children.Add(_listMods);
            Grid.SetRow(modsBottom, 2); _panelMods.Children.Add(modsBottom);
            // === 3. АККАУНТЫ ===
            _panelAccounts = new Grid { Visibility = Visibility.Collapsed, Margin = new Thickness(20) };
            var accStack = new StackPanel();
            var btnBack2 = MakeGlowButton("← Назад", "#6D28D9", 30); btnBack2.HorizontalAlignment = HorizontalAlignment.Left; btnBack2.Click += (s, e) => ShowPanel(_panelHome);
            accStack.Children.Add(btnBack2);
            var accRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 15, 0, 15) };
            _comboAccType = new ComboBox { Width = 170, Height = 32 };
            foreach (var t in new[] { "Обычный", "TLauncher", "Microsoft" }) _comboAccType.Items.Add(t);
            _comboAccType.SelectedIndex = 0;
            _txtNewAcc = new TextBox { Text = "Vasya223557", Width = 250, Height = 32, Margin = new Thickness(10, 0, 10, 0), Background = (Brush)new BrushConverter().ConvertFrom("#1E1538")!, Foreground = Brushes.White, Padding = new Thickness(6) };
            var btnAddAcc = MakeGlowButton("+ Добавить аккаунт", "#7C3AED", 32); btnAddAcc.Click += BtnAddAccount_Click;
            accRow.Children.Add(_comboAccType); accRow.Children.Add(_txtNewAcc); accRow.Children.Add(btnAddAcc);
            accStack.Children.Add(accRow);
            _listAccounts = new ListBox { Height = 320, Background = (Brush)new BrushConverter().ConvertFrom("#CC1E1538")!, Foreground = Brushes.White, FontSize = 14 };
            accStack.Children.Add(_listAccounts);
            _panelAccounts.Children.Add(accStack);
            // === 4. ДРУЗЬЯ ===
            _panelFriends = new Grid { Visibility = Visibility.Collapsed, Margin = new Thickness(20) };
            var frStack = new StackPanel();
            var btnBack3 = MakeGlowButton("← Назад", "#6D28D9", 30); btnBack3.HorizontalAlignment = HorizontalAlignment.Left; btnBack3.Click += (s, e) => ShowPanel(_panelHome);
            frStack.Children.Add(btnBack3);
            frStack.Children.Add(new TextBlock { Text = "Включите Radmin VPN с другом — С Launcher сам найдёт его по сети!", Foreground = Brushes.Plum, Margin = new Thickness(0, 10, 0, 10) });
            var frRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            _txtFriendNick = new TextBox { Text = "Ник друга", Width = 280, Height = 32, Background = (Brush)new BrushConverter().ConvertFrom("#1E1538")!, Foreground = Brushes.White, Padding = new Thickness(6) };
            var btnAddFr = MakeGlowButton("+ Добавить друга", "#7C3AED", 32); btnAddFr.Margin = new Thickness(10, 0, 0, 0); btnAddFr.Click += BtnAddFriend_Click;
            frRow.Children.Add(_txtFriendNick); frRow.Children.Add(btnAddFr);
            frStack.Children.Add(frRow);
            _listFriends = new ListBox { Height = 300, Background = (Brush)new BrushConverter().ConvertFrom("#CC1E1538")!, Foreground = Brushes.White, FontSize = 14 };
            frStack.Children.Add(_listFriends);
            _panelFriends.Children.Add(frStack);
            leftContainer.Children.Add(_panelHome);
            leftContainer.Children.Add(_panelMods);
            leftContainer.Children.Add(_panelAccounts);
            leftContainer.Children.Add(_panelFriends);
            Grid.SetColumn(leftContainer, 0);
            topGrid.Children.Add(leftContainer);
            // === ПРАВАЯ ФИОЛЕТОВАЯ ПАНЕЛЬ ===
            var rightBorder = new Border { Background = (Brush)new BrushConverter().ConvertFrom("#DD2E1065")!, Padding = new Thickness(15) };
            var rightStack = new StackPanel();
            rightStack.Children.Add(new TextBlock { Text = "С LAUNCHER", FontSize = 22, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center });
            rightStack.Children.Add(new TextBlock { Text = "ЛАУНЧЕР ДЛЯ MINECRAFT", FontSize = 10, Foreground = Brushes.Plum, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 16) });
            void AddNavBtn(string title, string hex, RoutedEventHandler click)
            {
                var b = MakeGlowButton(title, hex, 35);
                b.Margin = new Thickness(0, 0, 0, 8);
                b.Click += click;
                rightStack.Children.Add(b);
            }
            AddNavBtn("🏠 Главная / Сборки", "#5B21B6", (s, e) => ShowPanel(_panelHome));
            AddNavBtn("🧩 Поиск модов", "#6D28D9", (s, e) => ShowPanel(_panelMods));
            AddNavBtn("👤 Аккаунты", "#6D28D9", (s, e) => ShowPanel(_panelAccounts));
            AddNavBtn("👥 Друзья (Радар)", "#7C3AED", (s, e) => { ShowPanel(_panelFriends); UpdateFriendsUI(); });
            AddNavBtn("📂 Папка сборки", "#5B21B6", BtnOpenFolder_Click);
            AddNavBtn("🗑 Удалить сборку", "#4C1D95", BtnDeleteProfile_Click);
            _lblRam = new TextBlock { Text = "Память ОЗУ: 4096 МБ", Foreground = Brushes.White, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 12, 0, 6) };
            _sliderRam = new Slider { Minimum = 1024, Maximum = 16384, Value = 4096, TickFrequency = 1024, IsSnapToTickEnabled = true };
            _sliderRam.ValueChanged += (s, e) => _lblRam.Text = $"Память ОЗУ: {(int)_sliderRam.Value} МБ";
            rightStack.Children.Add(_lblRam);
            rightStack.Children.Add(_sliderRam);
            rightBorder.Child = rightStack;
            Grid.SetColumn(rightBorder, 1);
            topGrid.Children.Add(rightBorder);
            Grid.SetRow(topGrid, 0);
            mainGrid.Children.Add(topGrid);
            // === НИЖНЯЯ ПАНЕЛЬ ЗАПУСКА ===
            var bottomBorder = new Border { Background = (Brush)new BrushConverter().ConvertFrom("#EE3B0764")!, Padding = new Thickness(15, 10, 15, 10) };
            var bottomRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _comboAccounts = new ComboBox { Width = 210, Height = 36, FontSize = 13, Margin = new Thickness(0, 0, 15, 0) };
            _comboProfiles = new ComboBox { Width = 240, Height = 36, FontSize = 13, Margin = new Thickness(0, 0, 15, 0) };
            _btnPlay = MakeGlowButton("Войти в игру", "#9333EA", 48, 18);
            _btnPlay.Width = 280;
            _btnPlay.Margin = new Thickness(0, 0, 15, 0);
            _btnPlay.Click += BtnPlay_Click;
            var btnModsBottom = MakeGlowButton("MODS", "#7C3AED", 48, 15);
            btnModsBottom.Width = 90;
            btnModsBottom.Margin = new Thickness(0, 0, 10, 0);
            btnModsBottom.Click += (s, e) => ShowPanel(_panelMods);
            var btnFolderBottom = MakeGlowButton("📂", "#5B21B6", 48, 18);
            btnFolderBottom.Width = 50;
            btnFolderBottom.Click += BtnOpenFolder_Click;
            bottomRow.Children.Add(_comboAccounts);
            bottomRow.Children.Add(_comboProfiles);
            bottomRow.Children.Add(_btnPlay);
            bottomRow.Children.Add(btnModsBottom);
            bottomRow.Children.Add(btnFolderBottom);
            bottomBorder.Child = bottomRow;
            Grid.SetRow(bottomBorder, 1);
            mainGrid.Children.Add(bottomBorder);
            root.Children.Add(mainGrid);
            Content = root;
        }
        private void ShowPanel(Grid target)
        {
            _panelHome.Visibility = Visibility.Collapsed;
            _panelMods.Visibility = Visibility.Collapsed;
            _panelAccounts.Visibility = Visibility.Collapsed;
            _panelFriends.Visibility = Visibility.Collapsed;
            target.Visibility = Visibility.Visible;
        }
        // === СОЗДАНИЕ СБОРКИ И ЗАПУСК ИГРЫ ===
        private void BtnCreateProfile_Click(object sender, RoutedEventArgs e)
        {
            string name = _txtProfileName.Text.Trim();
            string ver = _comboNewVersion.Text.Trim();
            string loader = _comboLoader.SelectedItem?.ToString() ?? "Vanilla";
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(ver)) return;
            string path = Path.Combine(ProfilesDir, name);
            if (Directory.Exists(path)) { MessageBox.Show("Сборка уже существует!"); return; }
            Directory.CreateDirectory(path);
            Directory.CreateDirectory(Path.Combine(path, "mods"));
            File.WriteAllLines(Path.Combine(path, "profile_info.txt"), new[] { ver, loader });
            RefreshProfilesList();
            _lblStatus.Text = $"Сборка '{name}' ({ver} {loader}) создана! Жми «Войти в игру».";
        }
        private async void BtnPlay_Click(object sender, RoutedEventArgs e)
        {
            string? profileFolder = GetSelectedProfileFolder();
            if (profileFolder == null) { MessageBox.Show("Создай сборку!"); return; }
            string[] info = File.ReadAllLines(Path.Combine(profileFolder, "profile_info.txt"));
            string mcVersion = info.Length > 0 ? info[0].Trim() : "1.20.1";
            string loader = info.Length > 1 ? info[1].Trim() : "Vanilla";
            _btnPlay.IsEnabled = false;
            try
            {
                var path = new MinecraftPath(profileFolder);
                var launcher = new MinecraftLauncher(path);
                launcher.FileProgressChanged += (s, args) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (args.TotalTasks > 0)
                        {
                            double pct = (double)args.ProgressedTasks / args.TotalTasks * 100;
                            _progressBar.Value = pct;
                            _lblProgressTitle.Text = $"Загрузка ({(int)pct}%): {args.Name}";
                        }
                    });
                };
                string versionToLaunch = mcVersion;
                if (loader == "Fabric")
                {
                    _lblProgressTitle.Text = $"Установка Fabric {mcVersion}...";
                    versionToLaunch = await new FabricInstaller(_http).Install(mcVersion, path);
                }
                else if (loader == "Forge")

                {
                    _lblProgressTitle.Text = $"Установка Forge {mcVersion}...";
                    versionToLaunch = await new ForgeInstaller(launcher).Install(mcVersion);
                }
                else if (loader == "NeoForge")
                {
                    _lblProgressTitle.Text = $"Установка NeoForge {mcVersion}...";
                    versionToLaunch = await new NeoForgeInstaller(launcher).Install(mcVersion);



                }
                _lblProgressTitle.Text = $"Запуск {versionToLaunch}...";
                var launchOption = new MLaunchOption
                {
                    MaximumRamMb = (int)_sliderRam.Value,
                    Session = MSession.CreateOfflineSession(GetCurrentNickname())
                };
                var process = await launcher.InstallAndBuildProcessAsync(versionToLaunch, launchOption);
                _progressBar.Value = 100;
                _lblProgressTitle.Text = $"Игра запущена! ({mcVersion} • {loader})";
                process.Start();
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка запуска:\n{ex.Message}"); }
            finally { _btnPlay.IsEnabled = true; }
        }
        // === ПОИСК И СКАЧИВАНИЕ МОДОВ ===
        private async void BtnSearchMods_Click(object sender, RoutedEventArgs e)
        {
            string query = _txtModSearch.Text.Trim();
            if (string.IsNullOrEmpty(query)) return;
            var results = new List<ModItem>();

            try
            {
                if (_rbCurseForge.IsChecked == true)
                {
                    string key = _txtCfKey.Text.Trim();
                    if (string.IsNullOrEmpty(key)) { MessageBox.Show("Вставь API-ключ CurseForge!"); return; }
                    using var req = new HttpRequestMessage(HttpMethod.Get, $"curseforge.com{Uri.EscapeDataString(query)}&pageSize=15");
                    req.Headers.Add("x-api-key", key);
                    using var resp = await _http.SendAsync(req);
                    using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
                    foreach (var item in doc.RootElement.GetProperty("data").EnumerateArray())
                        results.Add(new ModItem { Title = item.GetProperty("name").GetString() ?? "", Description = item.GetProperty("summary").GetString() ?? "", CurseForgeId = item.GetProperty("id").GetInt32(), IsCurseForge = true });
                }
                else
                {
                    using var doc = JsonDocument.Parse(await _http.GetStringAsync($"modrinth.com{Uri.EscapeDataString(query)}&limit=15"));
                    foreach (var hit in doc.RootElement.GetProperty("hits").EnumerateArray())
                        results.Add(new ModItem { Title = hit.GetProperty("title").GetString() ?? "", Description = hit.GetProperty("description").GetString() ?? "", Slug = hit.GetProperty("slug").GetString() ?? "" });
                }
                _listMods.ItemsSource = results;
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка поиска: {ex.Message}"); }
        }
        private async void BtnDownloadSelectedMod_Click(object sender, RoutedEventArgs e)
        {
            string? folder = GetSelectedProfileFolder();
            if (folder == null || _listMods.SelectedItem is not ModItem mod) { MessageBox.Show("Выбери сборку и мод из списка!"); return; }
            string mcVersion = File.ReadAllLines(Path.Combine(folder, "profile_info.txt"))[0].Trim();
            try
            {
                string? dlUrl = null, fileName = null;
                if (mod.IsCurseForge)
                {
                    using var req = new HttpRequestMessage(HttpMethod.Get, $"curseforge.com{mod.CurseForgeId}/files?gameVersion={mcVersion}");
                    req.Headers.Add("x-api-key", _txtCfKey.Text.Trim());
                    using var resp = await _http.SendAsync(req);
                    using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
                    var arr = doc.RootElement.GetProperty("data");
                    if (arr.GetArrayLength() > 0)
                    {
                        fileName = arr[0].GetProperty("fileName").GetString();
                        if (arr[0].TryGetProperty("downloadUrl", out var u)) dlUrl = u.GetString();
                    }
                }
                else
                {
                    using var doc = JsonDocument.Parse(await _http.GetStringAsync($"modrinth.com{mod.Slug}/version"));
                    foreach (var ver in doc.RootElement.EnumerateArray())
                    {
                        foreach (var gv in ver.GetProperty("game_versions").EnumerateArray())
                        {
                            if (gv.GetString() == mcVersion)
                            {
                                dlUrl = ver.GetProperty("files")[0].GetProperty("url").GetString();
                                fileName = ver.GetProperty("files")[0].GetProperty("filename").GetString();
                                break;
                            }
                        }
                        if (dlUrl != null) break;
                    }
                }
                if (dlUrl == null || fileName == null) { MessageBox.Show($"Не найден файл под {mcVersion}"); return; }
                byte[] bytes = await _http.GetByteArrayAsync(dlUrl);
                await File.WriteAllBytesAsync(Path.Combine(folder, "mods", fileName), bytes);
                MessageBox.Show($"Мод '{fileName}' установлен в сборку!");
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
        }
        // === АККАУНТЫ, ДРУЗЬЯ И ДОЖДЬ ===
        private void LoadAccounts()
        {
            _comboAccounts.Items.Clear(); _listAccounts.Items.Clear();
            if (!File.Exists(AccountsFile)) File.WriteAllLines(AccountsFile, new[] { "Vasya223557 [Обычный]", "Vasya223557 [TLauncher]" });
            foreach (var line in File.ReadAllLines(AccountsFile))
                if (!string.IsNullOrWhiteSpace(line)) { _comboAccounts.Items.Add(line.Trim()); _listAccounts.Items.Add(line.Trim()); }
            if (_comboAccounts.Items.Count > 0) _comboAccounts.SelectedIndex = 0;
        }
        private void BtnAddAccount_Click(object sender, RoutedEventArgs e)
        {
            string nick = _txtNewAcc.Text.Trim();
            if (string.IsNullOrEmpty(nick)) return;
            File.AppendAllLines(AccountsFile, new[] { $"{nick} [{_comboAccType.SelectedItem}]" });
            LoadAccounts();
        }
        private string GetCurrentNickname()
        {
            string t = _comboAccounts.SelectedItem?.ToString() ?? "Vasya223557";
            int idx = t.LastIndexOf(" [");
            return idx > 0 ? t.Substring(0, idx) : t;
        }
        private void LoadFriends()
        {
            _savedFriends.Clear();
            if (File.Exists(FriendsFile))
                foreach (var l in File.ReadAllLines(FriendsFile)) if (!string.IsNullOrWhiteSpace(l)) _savedFriends.Add(l.Trim());
            UpdateFriendsUI();
        }
        private void BtnAddFriend_Click(object sender, RoutedEventArgs e)
        {
            string n = _txtFriendNick.Text.Trim();
            if (!string.IsNullOrEmpty(n) && !_savedFriends.Contains(n)) { _savedFriends.Add(n); File.WriteAllLines(FriendsFile, _savedFriends); UpdateFriendsUI(); }
        }
        private void StartFriendRadar()
        {
            Task.Run(async () =>
            {
                try
                {
                    using var udp = new UdpClient(RadarPort);
                    while (true)
                    {
                        var res = await udp.ReceiveAsync();
                        var parts = Encoding.UTF8.GetString(res.Buffer).Split('|');
                        if (parts.Length == 3 && parts[0] == "CLAUNCHER" && parts[1] != GetCurrentNickname())
                            lock (_onlineFriends) _onlineFriends[parts[1]] = (parts[2], DateTime.Now);
                    }
                }
                catch { }
            });
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            timer.Tick += (s, e) =>
            {
                try
                {
                    using var udp = new UdpClient { EnableBroadcast = true };
                    byte[] data = Encoding.UTF8.GetBytes($"CLAUNCHER|{GetCurrentNickname()}|{_comboProfiles.SelectedItem}");
                    udp.Send(data, data.Length, new IPEndPoint(IPAddress.Broadcast, RadarPort));
                }
                catch { }
                UpdateFriendsUI();
            };
            timer.Start();
        }
        private void UpdateFriendsUI()
        {
            _listFriends.Items.Clear();
            var shown = new HashSet<string>();

            lock (_onlineFriends)
                foreach (var kv in _onlineFriends)
                    if ((DateTime.Now - kv.Value.LastSeen).TotalSeconds < 10) { _listFriends.Items.Add($"🟢 {kv.Key} — В сети ({kv.Value.Build})"); shown.Add(kv.Key); }
            foreach (var f in _savedFriends) if (!shown.Contains(f)) _listFriends.Items.Add($"⚫ {f} — Не в сети");
        }
        private void RefreshProfilesList()
        {
            _comboProfiles.Items.Clear();
            foreach (var dir in Directory.GetDirectories(ProfilesDir))
            {
                string name = Path.GetFileName(dir);
                string info = Path.Combine(dir, "profile_info.txt");
                if (File.Exists(info))
                {
                    var l = File.ReadAllLines(info);
                    _comboProfiles.Items.Add($"{name} [{l[0]} • {(l.Length > 1 ? l[1] : "Vanilla")}]");
                }
            }
            if (_comboProfiles.Items.Count > 0) _comboProfiles.SelectedIndex = 0;
        }
        private string? GetSelectedProfileFolder()
        {
            if (_comboProfiles.SelectedItem == null) return null;
            string t = _comboProfiles.SelectedItem.ToString() ?? "";
            int idx = t.LastIndexOf(" [");
            return Path.Combine(ProfilesDir, idx > 0 ? t.Substring(0, idx) : t);
        }
        private void BtnOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            string? p = GetSelectedProfileFolder();
            if (p != null && Directory.Exists(p)) Process.Start("explorer.exe", p);
        }
        private void BtnDeleteProfile_Click(object sender, RoutedEventArgs e)
        {
            string? p = GetSelectedProfileFolder();
            if (p != null && Directory.Exists(p) && MessageBox.Show("Удалить сборку?", "Удаление", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            { Directory.Delete(p, true); RefreshProfilesList(); }
        }
        private void InitPurpleRain()
        {
            for (int i = 0; i < 90; i++)
            {
                double x = _rand.Next(0, 990), y = _rand.Next(-600, 600), len = _rand.Next(12, 26), spd = _rand.Next(6, 13);
                var line = new Line { X1 = x, Y1 = y, X2 = x - 2, Y2 = y + len, Stroke = new SolidColorBrush(Color.FromArgb(160, 192, 132, 252)), StrokeThickness = 1.5 };
                _rainCanvas.Children.Add(line);
                _rainDrops.Add(new RainDrop { Shape = line, Speed = spd, Length = len });
            }
            CompositionTarget.Rendering += (s, e) =>
            {
                foreach (var d in _rainDrops)
                {
                    d.Shape.Y1 += d.Speed; d.Shape.Y2 += d.Speed;
                    if (d.Shape.Y1 > 610) { d.Shape.Y1 = -d.Length; d.Shape.Y2 = 0; }
                }
            };
        }
    }
}