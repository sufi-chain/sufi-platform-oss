using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using SufiChain.SufiPlatform.SufiOSS.Setup;
using SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

namespace SufiChain.SufiPlatform.SufiOSS.Setup.Gui;

public sealed class MainWindow : Window
{
    private readonly SetupEngine _engine = new();
    private readonly ComboBox _language = new();
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBox _displayName = new()
    {
        Text = Environment.GetEnvironmentVariable("SUFIOSS_DISPLAY_NAME")
            ?? Environment.GetEnvironmentVariable("SufiOSS__DisplayName")
            ?? ""
    };
    private readonly TextBox _appUrl = new()
    {
        Text = Environment.GetEnvironmentVariable("SUFIOSS_APP_URL")
            ?? Environment.GetEnvironmentVariable("SufiOSS__AppUrl")
            ?? "http://localhost:8080"
    };
    private readonly ComboBox _database = new();
    private readonly TextBox _connection = new();
    private readonly StackPanel _connectionRow = new() { Spacing = 4 };
    private readonly ComboBox _businessPack = new();
    private readonly TextBox _additionalPacks = new()
    {
        Text = Environment.GetEnvironmentVariable("SUFIOSS_ADDITIONAL_PACKS")
            ?? Environment.GetEnvironmentVariable("SufiIdentity__PersonaSeed__AdditionalPacks")
            ?? ""
    };
    private readonly CheckBox _coreStaffRoles = new()
    {
        IsChecked = ReadCoreStaffRolesDefault()
    };
    private readonly Button _start = new();
    private readonly TextBlock _title = new() { FontSize = 20, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _languageLabel = new();
    private readonly TextBlock _requirementsLabel = new();
    private readonly TextBlock _displayLabel = new();
    private readonly TextBlock _urlLabel = new();
    private readonly TextBlock _databaseLabel = new();
    private readonly TextBlock _connectionLabel = new();
    private readonly TextBlock _businessPackLabel = new();
    private readonly TextBlock _additionalPacksLabel = new();
    private readonly CheckBox _useDocker = new();
    private SetupTexts _texts = SetupTexts.En;

    public MainWindow()
    {
        Width = 460;
        Height = 740;
        MinWidth = 380;
        MinHeight = 640;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        CanResize = false;

        _language.ItemsSource = new[] { "English", "فارسی", "العربية", "Español" };
        _language.SelectedIndex = 0;
        _language.SelectionChanged += (_, _) => ApplyLanguage();

        _database.ItemsSource = SetupDatabases.All;
        _database.SelectedIndex = 0;
        _database.SelectionChanged += (_, _) => ToggleConnection();

        _useDocker.IsCheckedChanged += async (_, _) => await CheckRequirementsAsync();
        _start.Click += async (_, _) => await StartAsync();

        var root = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 8,
            Children =
            {
                _title,
                _languageLabel,
                _language,
                _requirementsLabel,
                _status,
                _displayLabel,
                _displayName,
                _urlLabel,
                _appUrl,
                _databaseLabel,
                _database,
                _connectionRow,
                _businessPackLabel,
                _businessPack,
                _additionalPacksLabel,
                _additionalPacks,
                _coreStaffRoles,
                _useDocker,
                _start
            }
        };
        _connectionRow.Children.Add(_connectionLabel);
        _connectionRow.Children.Add(_connection);
        Content = root;
        ApplyLanguage();
        SelectInitialPackFromEnvironment();
        Opened += async (_, _) => await CheckRequirementsAsync();
    }

    private void ApplyLanguage()
    {
        var code = _language.SelectedIndex switch
        {
            1 => "fa",
            2 => "ar",
            3 => "es",
            _ => "en"
        };
        _texts = SetupTexts.For(code);
        Title = _texts.Title;
        _title.Text = _texts.Title;
        _languageLabel.Text = _texts.ChooseLanguage;
        _requirementsLabel.Text = _texts.Requirements;
        _displayLabel.Text = _texts.DisplayName;
        _urlLabel.Text = _texts.PublicUrl;
        _databaseLabel.Text = _texts.Database;
        _connectionLabel.Text = _texts.Connection;
        _businessPackLabel.Text = _texts.BusinessPack;
        _additionalPacksLabel.Text = _texts.AdditionalPacks;
        _coreStaffRoles.Content = _texts.CoreStaffRoles;
        RefreshPackItems();
        _useDocker.Content = _texts.UseDocker;
        _start.Content = _texts.Start;
        FlowDirection = SetupTexts.IsRightToLeft(code) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        ToggleConnection();
    }

    private void RefreshPackItems()
    {
        var selectedIndex = _businessPack.SelectedIndex;
        var items = new List<string> { _texts.CoreOnly };
        items.AddRange(SetupDefaults.BusinessPacks);
        _businessPack.ItemsSource = items;
        _businessPack.SelectedIndex = selectedIndex >= 0 && selectedIndex < items.Count ? selectedIndex : 0;
    }

    private void SelectInitialPackFromEnvironment()
    {
        var pack = SufiOSSPersonaSeedSettings.NormalizePackKey(
            Environment.GetEnvironmentVariable("SufiIdentity__PersonaSeed__BusinessPack")
            ?? Environment.GetEnvironmentVariable("SUFIOSS_BUSINESS_PACK"));
        var index = Array.IndexOf(SetupDefaults.BusinessPacks, pack);
        if (index >= 0)
        {
            _businessPack.SelectedIndex = index + 1;
        }
    }

    private static bool ReadCoreStaffRolesDefault()
    {
        var raw = Environment.GetEnvironmentVariable("SufiIdentity__PersonaSeed__SeedCoreStaffRoles")
            ?? Environment.GetEnvironmentVariable("SUFIOSS_CORE_STAFF_ROLES");
        return string.IsNullOrWhiteSpace(raw) || !bool.TryParse(raw.Trim(), out var enabled) || enabled;
    }

    private void ToggleConnection()
    {
        var database = SetupDefaults.NormalizeDatabase(_database.SelectedItem as string);
        var needsConnection = database != SetupDatabases.Sqlite;
        _connectionRow.IsVisible = needsConnection;
        if (needsConnection && string.IsNullOrWhiteSpace(_connection.Text))
        {
            _connection.Text = SetupDefaults.SuggestedConnection(database);
        }
    }

    private async Task CheckRequirementsAsync()
    {
        _status.Text = _texts.Checking;
        _start.IsEnabled = false;
        var useDocker = _useDocker.IsChecked == true;
        var status = await _engine.CheckRequirementsAsync(useDocker);
        if (useDocker && !status.Ready)
        {
            _status.Text = _texts.Installing;
            var ensured = await new RequirementService().EnsureAsync(false, null);
            status = ensured;
        }

        _status.Text = status.Ready
            ? _texts.Ready
            : string.IsNullOrWhiteSpace(status.Detail) || status.Detail == "docker"
                ? _texts.DockerMissing
                : $"{_texts.DockerMissing} {status.Detail}";
        _start.IsEnabled = status.Ready;
    }

    private async Task StartAsync()
    {
        _start.IsEnabled = false;
        var request = SetupArguments.Parse([]);
        request.Language = _texts.Language;
        request.DisplayName = _displayName.Text ?? "";
        request.AppUrl = string.IsNullOrWhiteSpace(_appUrl.Text) ? "http://localhost:8080" : _appUrl.Text.Trim();
        request.Database = SetupDefaults.NormalizeDatabase(_database.SelectedItem as string);
        request.BusinessPack = _businessPack.SelectedIndex > 0
            ? SetupDefaults.BusinessPacks[_businessPack.SelectedIndex - 1]
            : "";
        request.AdditionalPacks = SufiOSSPersonaSeedSettings.ParsePackList(_additionalPacks.Text);
        request.SeedCoreStaffRoles = _coreStaffRoles.IsChecked != false;
        request.UseDocker = _useDocker.IsChecked == true;
        request.ConnectionString = request.Database == SetupDatabases.Sqlite
            ? (request.UseDocker ? SetupDefaults.SqliteContainer : null)
            : _connection.Text;
        request.Headless = false;
        request.OpenBrowser = true;
        if (Uri.TryCreate(request.AppUrl, UriKind.Absolute, out var uri) && !uri.IsDefaultPort)
        {
            request.HostPort = uri.Port;
        }

        var result = await _engine.RunAsync(request, message => Dispatcher.UIThread.Post(() => _status.Text = message));
        _status.Text = result.Succeeded ? $"{_texts.Done} {result.HostUrl}" : result.Message;
        _start.IsEnabled = !result.Succeeded;
    }
}
