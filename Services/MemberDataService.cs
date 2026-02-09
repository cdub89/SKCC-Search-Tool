using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using SKCC_Search_Tool.Models;

namespace SKCC_Search_Tool.Services;

/// <summary>
/// Service for loading and updating SKCC member data
/// </summary>
public class MemberDataService : IMemberDataService
{
    private const string DataFileName = "skcclist.txt";
    private const string DataUrl = "https://skccgroup.com/search/skcclist.txt";
    private readonly string _dataDirectory;
    private readonly string _dataFilePath;
    
    // Static HttpClient to avoid socket exhaustion (recommended practice)
    private static readonly HttpClient _httpClient = new HttpClient
    {
        Timeout = TimeSpan.FromMinutes(2)
    };

    public MemberDataService()
    {
        // Determine data directory path based on OS
        string appDataPath;
        
        if (OperatingSystem.IsWindows())
        {
            // Windows: %AppData%\SKCC-Search-Tool\Data\
            appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        }
        else
        {
            // Linux/macOS: ~/.config/SKCC-Search-Tool/Data/
            var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            appDataPath = Path.Combine(homeDir, ".config");
        }
        
        _dataDirectory = Path.Combine(appDataPath, "SKCC-Search-Tool", "Data");
        _dataFilePath = Path.Combine(_dataDirectory, DataFileName);

        // Ensure directory exists
        Directory.CreateDirectory(_dataDirectory);
    }

    /// <summary>
    /// Load members from the local data file
    /// </summary>
    public async Task<List<Member>> LoadMembersAsync()
    {
        var members = new List<Member>();

        // Check if file exists, if not try to download it
        if (!File.Exists(_dataFilePath))
        {
            // Try to download the file
            var downloaded = await UpdateDataFileAsync();
            if (!downloaded)
            {
                // If download fails, check for file in application directory
                var appDirFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", DataFileName);
                if (File.Exists(appDirFile))
                {
                    // Copy from application directory to user data directory
                    File.Copy(appDirFile, _dataFilePath, true);
                }
                else
                {
                    throw new FileNotFoundException($"Member data file not found: {_dataFilePath}");
                }
            }
        }

        try
        {
            var lines = await File.ReadAllLinesAsync(_dataFilePath);
            
            // Skip header line
            foreach (var line in lines.Skip(1))
            {
                var member = Member.ParseFromLine(line);
                if (member != null)
                {
                    members.Add(member);
                }
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error loading member data: {ex.Message}", ex);
        }

        return members;
    }

    /// <summary>
    /// Get the last modified date of the local data file
    /// </summary>
    public DateTime? GetDataFileLastModified()
    {
        if (!File.Exists(_dataFilePath))
            return null;

        return File.GetLastWriteTime(_dataFilePath);
    }

    /// <summary>
    /// Check if the data file is older than the specified number of days
    /// </summary>
    public bool IsDataFileOlderThan(int days)
    {
        var lastModified = GetDataFileLastModified();
        if (!lastModified.HasValue)
            return true;

        return (DateTime.Now - lastModified.Value).TotalDays > days;
    }

    /// <summary>
    /// Download the latest member data from SKCC servers with validation
    /// </summary>
    public async Task<bool> UpdateDataFileAsync()
    {
        try
        {
            // Add request headers for security and identification
            var request = new HttpRequestMessage(HttpMethod.Get, DataUrl);
            request.Headers.Add("User-Agent", "SKCC-Search-Tool/1.0");
            
            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            
            // Validate content before saving
            if (string.IsNullOrWhiteSpace(content))
            {
                throw new InvalidOperationException("Downloaded file is empty");
            }
            
            // Basic validation: check for expected format (pipe-delimited with header)
            var lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 2)
            {
                throw new InvalidOperationException("Downloaded file has insufficient data");
            }
            
            // Verify header contains pipe delimiter (basic format check)
            if (!lines[0].Contains('|'))
            {
                throw new InvalidOperationException("Downloaded file has invalid format - missing pipe delimiter");
            }
            
            // Ensure directory exists
            Directory.CreateDirectory(_dataDirectory);
            
            // Write to temp file first for atomic operation
            var tempFile = _dataFilePath + ".tmp";
            await File.WriteAllTextAsync(tempFile, content);
            
            // Verify temp file was written successfully
            if (!File.Exists(tempFile))
            {
                throw new InvalidOperationException("Failed to write temporary file");
            }
            
            var fileInfo = new FileInfo(tempFile);
            if (fileInfo.Length == 0)
            {
                File.Delete(tempFile);
                throw new InvalidOperationException("Temporary file is empty");
            }
            
            // Atomic move - replace old file with new one
            File.Move(tempFile, _dataFilePath, overwrite: true);
            return true;
        }
        catch (HttpRequestException ex)
        {
            // Network-specific error
            Console.WriteLine($"Network error updating member data: {ex.Message}");
            return false;
        }
        catch (TaskCanceledException ex)
        {
            // Timeout error
            Console.WriteLine($"Timeout updating member data: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            // Log error (in a real app, use proper logging)
            Console.WriteLine($"Error updating member data: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Get the path to the local data file
    /// </summary>
    public string GetDataFilePath()
    {
        return _dataFilePath;
    }
}
