using System;
using System.Linq;

namespace SKCC_Search_Tool.Models;

/// <summary>
/// Represents a member of the Straight Key Century Club (SKCC)
/// </summary>
public class Member
{
    /// <summary>
    /// SKCC member number (may include C/T/S suffix for Centurion/Tribune/Senator awards)
    /// Examples: "12345", "12345C", "12345T", "12345S"
    /// </summary>
    public string SkccNumber { get; set; } = string.Empty;

    /// <summary>
    /// Numeric portion of SKCC number (for proper numeric sorting in DataGrid)
    /// Extracts digits from SkccNumber: "30759C" -> 30759
    /// </summary>
    public int SkccNumberNumeric
    {
        get
        {
            if (string.IsNullOrEmpty(SkccNumber))
                return 0;

            // Extract numeric portion (remove C/T/S suffix)
            var numericPart = new string(SkccNumber.Where(char.IsDigit).ToArray());
            return int.TryParse(numericPart, out int result) ? result : 0;
        }
    }

    /// <summary>
    /// Current call sign (may include /SK for Silent Key, /EX for expired)
    /// </summary>
    public string CallSign { get; set; } = string.Empty;

    /// <summary>
    /// Member's first name
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// City (QTH - Ham Radio term for location)
    /// </summary>
    public string City { get; set; } = string.Empty;

    /// <summary>
    /// State, province, or country abbreviation
    /// </summary>
    public string State { get; set; } = string.Empty;

    /// <summary>
    /// Previous call signs (comma-separated, may be empty)
    /// </summary>
    public string PreviousCallSigns { get; set; } = string.Empty;

    /// <summary>
    /// Membership date (format: "DD MMM YYYY")
    /// </summary>
    public string MembershipDate { get; set; } = string.Empty;

    /// <summary>
    /// Parsed membership date
    /// </summary>
    public DateTime? MembershipDateParsed { get; set; }

    /// <summary>
    /// Indicates if this is a Silent Key (deceased operator)
    /// </summary>
    public bool IsSilentKey => CallSign.Contains("/SK", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Indicates if this is an expired call sign
    /// </summary>
    public bool IsExpired => CallSign.Contains("/EX", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the award level suffix (C, T, or S) if present
    /// </summary>
    public string AwardLevel
    {
        get
        {
            if (SkccNumber.EndsWith("C")) return "Centurion";
            if (SkccNumber.EndsWith("T")) return "Tribune";
            if (SkccNumber.EndsWith("S")) return "Senator";
            return string.Empty;
        }
    }

    /// <summary>
    /// Full location string (City, State)
    /// </summary>
    public string FullLocation => string.IsNullOrEmpty(State) 
        ? City 
        : $"{City}, {State}";

    /// <summary>
    /// Display string for all call signs (current and previous)
    /// </summary>
    public string AllCallSigns
    {
        get
        {
            if (string.IsNullOrEmpty(PreviousCallSigns))
                return CallSign;
            return $"{CallSign} (was: {PreviousCallSigns})";
        }
    }

    /// <summary>
    /// QRZ.com URL for this member's call sign
    /// Format: https://www.qrz.com/db/CALLSIGN
    /// </summary>
    public string QrzUrl
    {
        get
        {
            // Extract base call sign without /SK or /EX suffixes
            var baseCallSign = CallSign
                .Replace("/SK", "", StringComparison.OrdinalIgnoreCase)
                .Replace("/EX", "", StringComparison.OrdinalIgnoreCase)
                .Trim();
            
            return $"https://www.qrz.com/db/{baseCallSign}";
        }
    }

    /// <summary>
    /// Parse a member record from a pipe-delimited string
    /// Format: skccnr|call|name|city|state|ccnr|mbrdate
    /// </summary>
    public static Member? ParseFromLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return null;

        var parts = line.Split('|');
        if (parts.Length < 7)
            return null;

        var member = new Member
        {
            SkccNumber = SanitizeField(parts[0], 20),
            CallSign = SanitizeField(parts[1], 50),
            Name = SanitizeField(parts[2], 100),
            City = SanitizeField(parts[3], 100),
            State = SanitizeField(parts[4], 50),
            PreviousCallSigns = SanitizeField(parts[5], 500),
            MembershipDate = SanitizeField(parts[6], 20)
        };

        // Try to parse the membership date
        if (DateTime.TryParseExact(member.MembershipDate, 
            "dd MMM yyyy", 
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out DateTime parsedDate))
        {
            member.MembershipDateParsed = parsedDate;
        }

        return member;
    }

    /// <summary>
    /// Sanitize and validate a field from parsed data
    /// </summary>
    /// <param name="input">Raw input string</param>
    /// <param name="maxLength">Maximum allowed length</param>
    /// <returns>Sanitized string</returns>
    private static string SanitizeField(string input, int maxLength)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;
        
        var trimmed = input.Trim();
        
        // Truncate to max length to prevent DoS via memory exhaustion
        if (trimmed.Length > maxLength)
            trimmed = trimmed.Substring(0, maxLength);
        
        // Remove control characters except newlines (shouldn't be in data, but be safe)
        // This prevents potential issues with terminal control sequences or hidden characters
        trimmed = new string(trimmed.Where(c => !char.IsControl(c) || c == '\r' || c == '\n').ToArray());
        
        return trimmed;
    }

    public override string ToString()
    {
        return $"{SkccNumber} - {CallSign} - {Name} - {FullLocation}";
    }
}
