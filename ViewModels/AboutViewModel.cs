using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SKCC_Search_Tool.ViewModels;

/// <summary>
/// ViewModel for About/Privacy dialog
/// </summary>
public partial class AboutViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _version = GetVersionString();

    /// <summary>
    /// Gets the application version from assembly attributes
    /// </summary>
    private static string GetVersionString()
    {
        var version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString()
            ?? "1.0.0";
        
        // Remove git commit hash if present (e.g., "1.1.0+abc123" -> "1.1.0")
        var plusIndex = version.IndexOf('+');
        return plusIndex >= 0 ? version.Substring(0, plusIndex) : version;
    }

    [ObservableProperty]
    private string _copyright = "Copyright © 2026 Chris L. White, WX7V";

    [ObservableProperty]
    private string _license = "MIT License";

    public string DataSource => "SKCC Member Database (https://skccgroup.com)";

        public string ThirdPartyData =>
        "Member data is owned and maintained skccgroup.com. By using this application, " +
        "you acknowledge that the data is provided by SKCC for the amateur radio " +
        "community and should be used in accordance with SKCC's terms of use.";
}
