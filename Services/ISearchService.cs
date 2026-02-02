using System.Collections.Generic;
using SKCC_Search_Tool.Models;

namespace SKCC_Search_Tool.Services;

/// <summary>
/// Interface for searching SKCC members
/// </summary>
public interface ISearchService
{
    /// <summary>
    /// Search members by partial match on any field
    /// </summary>
    /// <param name="members">List of all members to search</param>
    /// <param name="searchTerm">Search text (space-separated words)</param>
    /// <param name="maxResults">Maximum number of results to return (default: 1000)</param>
    /// <returns>Filtered list of members matching all search words</returns>
    List<Member> SearchMembers(List<Member> members, string searchTerm, int maxResults = 1000);

    /// <summary>
    /// Search members by call sign (current or previous)
    /// </summary>
    List<Member> SearchByCallSign(List<Member> members, string callSign, int maxResults = 1000);

    /// <summary>
    /// Search members by SKCC number
    /// </summary>
    List<Member> SearchBySkccNumber(List<Member> members, string skccNumber, int maxResults = 1000);

    /// <summary>
    /// Search members by name
    /// </summary>
    List<Member> SearchByName(List<Member> members, string name, int maxResults = 1000);

    /// <summary>
    /// Search members by location (city or state)
    /// </summary>
    List<Member> SearchByLocation(List<Member> members, string location, int maxResults = 1000);
}
