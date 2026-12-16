using MudBlazor;

namespace ClinicBooking.Web.Components.Layout;

/// <summary>Provides the shared application layout and theme controls.</summary>
public partial class MainLayout
{
    [Microsoft.AspNetCore.Components.Inject]
    public Microsoft.Extensions.Configuration.IConfiguration Configuration { get; set; } = null!;

    private bool _drawerOpen = true;
    private bool _isDarkMode;
    private bool _aiDictationEnabled;

    protected override void OnInitialized()
    {
        _aiDictationEnabled = Configuration.GetValue<bool>("Features:AiDictation");
    }

    private readonly MudBlazor.MudTheme _theme = new()
    {
        PaletteLight = new MudBlazor.PaletteLight
        {
            Primary = "#1976d2",
            AppbarBackground = "#1976d2"
        },
        PaletteDark = new MudBlazor.PaletteDark
        {
            Primary = "#90caf9"
        }
    };

    private void ToggleDrawer()
    {
        _drawerOpen = !_drawerOpen;
    }

    private void ToggleTheme()
    {
        _isDarkMode = !_isDarkMode;
    }
}
