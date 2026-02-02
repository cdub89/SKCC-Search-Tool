using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SKCC_Search_Tool.Models;

namespace SKCC_Search_Tool.Services;

/// <summary>
/// Interface for managing SKCC member data
/// </summary>
public interface IMemberDataService
{
    /// <summary>
    /// Load members from the local data file
    /// </summary>
    Task<List<Member>> LoadMembersAsync();

    /// <summary>
    /// Get the last modified date of the local data file
    /// </summary>
    DateTime? GetDataFileLastModified();

    /// <summary>
    /// Check if the data file is older than the specified number of days
    /// </summary>
    bool IsDataFileOlderThan(int days);

    /// <summary>
    /// Download the latest member data from SKCC servers
    /// </summary>
    Task<bool> UpdateDataFileAsync();

    /// <summary>
    /// Get the path to the local data file
    /// </summary>
    string GetDataFilePath();
}
