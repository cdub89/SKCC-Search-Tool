using System;
using System.Collections.Generic;
using System.Linq;
using SKCC_LookUp_Tool.Models;

namespace SKCC_LookUp_Tool.Services;

/// <summary>
/// Service for searching SKCC members with progressive filtering.
/// Progressive filtering: each space-separated word narrows down results.
/// Example: "FG NH" finds members with BOTH "FG" AND "NH" anywhere in their data.
/// </summary>
public class SearchService : ISearchService
{
    /// <summary>
    /// Main search method with progressive filtering.
    /// Each word must match at least one field for the member to be included.
    /// </summary>
    /// <param name="members">List of all members to search</param>
    /// <param name="searchTerm">Search text (space-separated words)</param>
    /// <param name="maxResults">Maximum number of results to return (default: 1000)</param>
    /// <returns>Filtered list of members matching all search words</returns>
    public List<Member> SearchMembers(List<Member> members, string searchTerm, int maxResults = 1000)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return members.Take(maxResults).ToList();

        // Split search term by spaces into individual words
        var searchWords = searchTerm.Trim()
            .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        
        // Return members where ALL words match (progressive AND filtering)
        // Limit results to prevent memory exhaustion
        return members
            .Where(m => MemberMatchesAllWords(m, searchWords))
            .Take(maxResults)
            .ToList();
    }

    /// <summary>
    /// Check if a member matches ALL search words.
    /// Each word must match at least one field (call, name, city, state, etc.)
    /// </summary>
    private bool MemberMatchesAllWords(Member member, string[] searchWords)
    {
        foreach (var word in searchWords)
        {
            // Check if this word matches any field
            bool wordMatchesAnyField = 
                ContainsIgnoreCase(member.CallSign, word) ||
                ContainsIgnoreCase(member.Name, word) ||
                ContainsIgnoreCase(member.SkccNumber, word) ||
                ContainsIgnoreCase(member.City, word) ||
                ContainsIgnoreCase(member.State, word) ||
                ContainsIgnoreCase(member.PreviousCallSigns, word);
            
            // If any word doesn't match, this member is not a match
            if (!wordMatchesAnyField)
                return false;
        }
        
        // All words matched - this member is a match
        return true;
    }

    /// <summary>
    /// Search members by call sign (searches both current and previous call signs)
    /// </summary>
    public List<Member> SearchByCallSign(List<Member> members, string callSign, int maxResults = 1000)
    {
        if (string.IsNullOrWhiteSpace(callSign))
            return members.Take(maxResults).ToList();

        var term = callSign.Trim();
        
        return members
            .Where(m =>
                ContainsIgnoreCase(m.CallSign, term) ||
                ContainsIgnoreCase(m.PreviousCallSigns, term)
            )
            .Take(maxResults)
            .ToList();
    }

    /// <summary>
    /// Search members by SKCC number
    /// </summary>
    public List<Member> SearchBySkccNumber(List<Member> members, string skccNumber, int maxResults = 1000)
    {
        if (string.IsNullOrWhiteSpace(skccNumber))
            return members.Take(maxResults).ToList();

        var term = skccNumber.Trim();
        
        return members
            .Where(m => ContainsIgnoreCase(m.SkccNumber, term))
            .Take(maxResults)
            .ToList();
    }

    /// <summary>
    /// Search members by name
    /// </summary>
    public List<Member> SearchByName(List<Member> members, string name, int maxResults = 1000)
    {
        if (string.IsNullOrWhiteSpace(name))
            return members.Take(maxResults).ToList();

        var term = name.Trim();
        
        return members
            .Where(m => ContainsIgnoreCase(m.Name, term))
            .Take(maxResults)
            .ToList();
    }

    /// <summary>
    /// Search members by location (city or state)
    /// </summary>
    public List<Member> SearchByLocation(List<Member> members, string location, int maxResults = 1000)
    {
        if (string.IsNullOrWhiteSpace(location))
            return members.Take(maxResults).ToList();

        var term = location.Trim();
        
        return members
            .Where(m =>
                ContainsIgnoreCase(m.City, term) ||
                ContainsIgnoreCase(m.State, term)
            )
            .Take(maxResults)
            .ToList();
    }

    /// <summary>
    /// Helper method: Case-insensitive string contains check.
    /// Returns false if source is null or empty.
    /// </summary>
    private static bool ContainsIgnoreCase(string source, string value)
    {
        if (string.IsNullOrEmpty(source))
            return false;

        return source.Contains(value, StringComparison.OrdinalIgnoreCase);
    }
}
