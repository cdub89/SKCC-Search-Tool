using CommunityToolkit.Mvvm.ComponentModel;

namespace SKCC_LookUp_Tool.ViewModels;

/// <summary>
/// ViewModel for About/Privacy dialog
/// </summary>
public partial class AboutViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _version = "1.0.0";

    [ObservableProperty]
    private string _copyright = "Copyright © 2024-2026 Chris L. White, WX7V";

    [ObservableProperty]
    private string _license = "MIT License";

    public string DataSource => "SKCC Member Database (https://skccgroup.com)";

        public string ThirdPartyData =>
        "Member data is owned and maintained skccgroup.com. By using this application, " +
        "you acknowledge that the data is provided by SKCC for the amateur radio " +
        "community and should be used in accordance with SKCC's terms of use.";
}
