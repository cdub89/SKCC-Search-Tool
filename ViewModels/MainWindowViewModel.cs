using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SKCC_Search_Tool.Models;
using SKCC_Search_Tool.Services;

namespace SKCC_Search_Tool.ViewModels;

/// <summary>
/// Main window ViewModel
/// </summary>
public partial class MainWindowViewModel : ViewModelBase
{
    private readonly IMemberDataService _dataService;
    private readonly ISearchService _searchService;
    private List<Member> _allMembers;
    private CancellationTokenSource? _searchCancellation;
    private System.Timers.Timer? _searchDebounceTimer;

    // Constants for result limits
    private const int InitialDisplayLimit = 100;
    private const int SearchResultsLimit = 500;
    private const int SearchDebounceMs = 300; // Wait 300ms after last keystroke

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Member> _filteredMembers = new();

    [ObservableProperty]
    private Member? _selectedMember;

    [ObservableProperty]
    private string _statusMessage = "Loading...";

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private bool _showDataAgeWarning;

    [ObservableProperty]
    private string _dataAgeMessage = string.Empty;

    [ObservableProperty]
    private int _totalMemberCount;

    [ObservableProperty]
    private int _filteredMemberCount;

    [ObservableProperty]
    private DateTime? _lastUpdateDate;

    public MainWindowViewModel() : this(new MemberDataService(), new SearchService())
    {
    }

    public MainWindowViewModel(IMemberDataService dataService, ISearchService searchService)
    {
        _dataService = dataService;
        _searchService = searchService;
        _allMembers = new List<Member>();

        // Initialize - load data
        _ = InitializeAsync();
    }

    /// <summary>
    /// Initialize the ViewModel - load member data
    /// </summary>
    private async Task InitializeAsync()
    {
        try
        {
            IsLoading = true;
            StatusMessage = "Loading member data...";

            // Check data file age
            CheckDataFileAge();

            // Load members
            _allMembers = await _dataService.LoadMembersAsync();
            TotalMemberCount = _allMembers.Count;

            // Display all members initially
            FilteredMembers.Clear();
            foreach (var member in _allMembers.Take(InitialDisplayLimit))
            {
                FilteredMembers.Add(member);
            }
            FilteredMemberCount = FilteredMembers.Count;

            StatusMessage = $"Loaded {TotalMemberCount:N0} members. Type to search.";
            IsLoading = false;
        }
        catch (System.IO.FileNotFoundException)
        {
            StatusMessage = "Member data file not found. Please click 'Refresh Data' to download.";
            IsLoading = false;
            ShowDataAgeWarning = true;
            DataAgeMessage = "Member data file is missing. Please refresh to download.";
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Error loading"))
        {
            StatusMessage = "Unable to load member data. The file may be corrupted. Please refresh.";
            IsLoading = false;
            // Log detailed error for debugging
            Console.WriteLine($"[ERROR] Failed to load members: {ex.Message}");
        }
        catch (UnauthorizedAccessException)
        {
            StatusMessage = "Permission denied accessing member data. Please check file permissions.";
            IsLoading = false;
            Console.WriteLine($"[ERROR] Access denied to data directory");
        }
        catch (Exception ex)
        {
            StatusMessage = "An unexpected error occurred. Please try refreshing the data.";
            IsLoading = false;
            // Log detailed error for debugging/support
            Console.WriteLine($"[ERROR] Unexpected error in InitializeAsync: {ex.GetType().Name} - {ex.Message}");
        }
    }

    /// <summary>
    /// Check if data file is older than 2 days
    /// </summary>
    private void CheckDataFileAge()
    {
        LastUpdateDate = _dataService.GetDataFileLastModified();
        
        if (_dataService.IsDataFileOlderThan(2))
        {
            ShowDataAgeWarning = true;
            var daysSinceUpdate = LastUpdateDate.HasValue 
                ? (int)(DateTime.Now - LastUpdateDate.Value).TotalDays 
                : 0;
            DataAgeMessage = $"Member data is {daysSinceUpdate} days old. Consider updating.";
        }
        else
        {
            ShowDataAgeWarning = false;
            DataAgeMessage = string.Empty;
        }
    }

    /// <summary>
    /// Called when search text changes - implements debouncing
    /// </summary>
    partial void OnSearchTextChanged(string value)
    {
        // Cancel any pending search timer
        _searchDebounceTimer?.Stop();
        _searchDebounceTimer?.Dispose();
        
        // Cancel any running search operation
        _searchCancellation?.Cancel();
        _searchCancellation?.Dispose();
        _searchCancellation = new CancellationTokenSource();
        
        // Create new debounce timer
        _searchDebounceTimer = new System.Timers.Timer(SearchDebounceMs);
        _searchDebounceTimer.AutoReset = false;
        _searchDebounceTimer.Elapsed += (s, e) =>
        {
            _searchDebounceTimer?.Dispose();
            // Run search on UI thread
            Avalonia.Threading.Dispatcher.UIThread.Post(() => PerformSearch());
        };
        _searchDebounceTimer.Start();
    }

    /// <summary>
    /// Perform search on members
    /// </summary>
    private void PerformSearch()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            // Show first set of members when search is empty
            FilteredMembers.Clear();
            foreach (var member in _allMembers.Take(InitialDisplayLimit))
            {
                FilteredMembers.Add(member);
            }
            FilteredMemberCount = FilteredMembers.Count;
            StatusMessage = $"Showing {FilteredMemberCount} of {TotalMemberCount:N0} members. Type to search.";
            return;
        }

        var results = _searchService.SearchMembers(_allMembers, SearchText);
        FilteredMembers.Clear();
        foreach (var member in results.Take(SearchResultsLimit))
        {
            FilteredMembers.Add(member);
        }
        FilteredMemberCount = results.Count;

        StatusMessage = results.Count > 0
            ? $"Found {results.Count:N0} matching members"
            : "No members found matching search criteria";
    }

    /// <summary>
    /// Refresh member data from server
    /// </summary>
    [RelayCommand]
    private async Task RefreshDataAsync()
    {
        try
        {
            IsLoading = true;
            StatusMessage = "Downloading latest member data...";

            var success = await _dataService.UpdateDataFileAsync();

            if (success)
            {
                // Reload data
                await InitializeAsync();
                StatusMessage = "Member data updated successfully";
                ShowDataAgeWarning = false;
            }
            else
            {
                StatusMessage = "Unable to download member data. Check your internet connection.";
                IsLoading = false;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = "Failed to update member data. Please try again later.";
            IsLoading = false;
            // Log detailed error for debugging
            Console.WriteLine($"[ERROR] RefreshDataAsync failed: {ex.GetType().Name} - {ex.Message}");
        }
    }

    /// <summary>
    /// Clear search and show all members
    /// </summary>
    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = string.Empty;
    }

    /// <summary>
    /// Clear selected member (e.g., when ESC is pressed)
    /// </summary>
    [RelayCommand]
    private void ClearSelection()
    {
        SelectedMember = null;
    }

    /// <summary>
    /// Open QRZ.com page for the selected member
    /// </summary>
    [RelayCommand]
    private void OpenQrzPage()
    {
        if (SelectedMember == null)
            return;

        try
        {
            var url = SelectedMember.QrzUrl;
            
            // Use platform-specific command to open URL in default browser
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(psi);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Failed to open QRZ URL: {ex.Message}");
        }
    }

    /// <summary>
    /// Show About/Privacy dialog
    /// </summary>
    [RelayCommand]
    private void ShowAbout()
    {
        // This will be called from the View, which will handle window creation
        // We use a simple event pattern to avoid tight coupling to Avalonia UI in ViewModel
    }
}
