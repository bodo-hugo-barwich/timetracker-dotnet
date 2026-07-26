using System;
using System.Collections.Generic;
using System.CommandLine.Parsing;
using System.Linq;

namespace TimeTracker.Commands;

/// <summary>
/// Provides centralized parsing logic for command line options and arguments.
/// </summary>
internal class ArgumentCleaner
{
    /// <summary>
    /// Normalizes and reconstructs arguments from PowerShell splitting.
    /// </summary>
    public static string[] NormalizeArguments(string[] args)
    {
        var argList = new List<string>();
        var idxArg = 0;

        while (idxArg < args.Length)
        {
            // If it's an option flag
            if (args[idxArg].StartsWith("--")
                || (args[idxArg].StartsWith('-') && !char.IsDigit(args[idxArg][1]))
                || args[idxArg].StartsWith('/'))
            {
                argList.Add(args[idxArg]);
            }
            else
            {
                argList.Add(GroupQuotedValue(args, ref idxArg));
            }

            idxArg++;
        }

        return [.. argList];
    }

    /// <summary>
    /// Creates a custom parser for string options that cleans quotes and whitespace.
    /// </summary>
    public static Func<ArgumentResult, string?> CreateStringParser()
    {
        return static result =>
        {
            string? token = result.Tokens.Count > 0 ? result.Tokens[0].Value : null;

            return ValidateStringValue(token);
        };
    }

    /// <summary>
    /// Creates a custom parser for string array options that cleans each element.
    /// </summary>
    public static Func<ArgumentResult, string[]> CreateStringArrayParser()
    {
        return result =>
        {
            var tokens = result.Tokens.Select(t => ValidateStringValue(t.Value)).Where(v => v != null).Cast<string>().ToArray();

            return tokens.Length > 0 ? tokens : [];
        };
    }

    /// <summary>
    /// Creates a custom parser for DateTime options.
    /// </summary>
    public static Func<ArgumentResult, DateTime?> CreateDateTimeParser()
    {
        return result =>
        {
            string? token = result.Tokens.Count > 0 ? result.Tokens[0].Value : null;

            return TryParseDateTime(token);
        };
    }

    /// <summary>
    /// Creates a custom parser for DateTime options with a specific format.
    /// </summary>
    public static Func<ArgumentResult, DateTime?> CreateDateTimeParser(string format)
    {
        return result =>
        {
            string? token = result.Tokens.Count > 0 ? result.Tokens[0].Value : null;

            return TryParseDateTime(token, format);
        };
    }

    // ... (keep your existing helper methods) ...

    /// <summary>
    /// Reconstructs a value that may have been split by PowerShell due to spaces inside single quotes.
    /// Example: 'Not Exists' becomes ['Not, Exists'] -> reconstructs to "Not Exists"
    /// </summary>
    private static string GroupQuotedValue(string[] args, ref int index)
    {
        if (!args[index].StartsWith('\'') && !args[index].EndsWith('\''))
            // No quotes, return as-is
            return args[index];

        // Completely quoted in single argument: 'value'
        if (args[index].StartsWith('\'') && args[index].EndsWith('\''))
            // Single Value in single quotes, remove quotes and return
            return args[index].Trim('\'');

        // Is a single-quoted value (starts with ' but doesn't end with ')
        var currentArg = args[index].TrimStart('\'');

        if (currentArg.Contains(' '))
            currentArg = $"\"{currentArg}\""; // Wrap in double quotes if it contains spaces

        var valueList = new List<string>
        {
            currentArg // Remove leading '
        };

        index++;

        // Collect parts until we find the closing '
        while (index < args.Length)
        {
            if ((args[index].StartsWith('-') && !char.IsDigit(args[index][1])) || args[index].StartsWith('/'))
                // Argument is a new option flag, stop collecting
                break;

            if (args[index].EndsWith('\''))
            {
                currentArg = args[index].TrimEnd('\'');

                if (currentArg.Contains(' '))
                    currentArg = $"\"{currentArg}\""; // Wrap in double quotes if it contains spaces

                valueList.Add(currentArg); // Remove trailing '

                // This is the last part
                break;
            }
            else
            {
                currentArg = args[index];
            }

            if (currentArg.Contains(' '))
                currentArg = $"\"{currentArg}\""; // Wrap in double quotes if it contains spaces

            valueList.Add(currentArg);

            index++;
        }

        // Return as double-quoted string for System.CommandLine
        return string.Join(" ", valueList);
    }

    /// <summary>
    /// Cleans and normalizes string options by trimming whitespace and quotes.
    /// </summary>
    public static string? ValidateStringValue(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return null;

        if ((value.StartsWith('\'') || value.EndsWith('\'')))
        {
            throw new NotSupportedException($"Option Value <{value}>: Value is invalid! Single quotes are not supported. Use double quotes instead.");
        }

        return value;
    }

    /// <summary>
    /// Tries to parse a string as a DateTime.
    /// </summary>
    public static DateTime? TryParseDateTime(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return null;

        return DateTime.TryParse(value, out var dt) ? dt : null;
    }

    /// <summary>
    /// Tries to parse a string as a DateTime with a specific format.
    /// </summary>
    public static DateTime? TryParseDateTime(string? value, string format)
    {
        if (string.IsNullOrEmpty(value))
            return null;

        return DateTime.TryParseExact(value, format, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var dt) ? dt : null;
    }

    /// <summary>
    /// Parses a time period string (day, week, month, or specific date) into date range.
    /// </summary>
    public static (DateTime? fromDate, DateTime? toDate) ParseTimePeriod(string? period)
    {
        if (string.IsNullOrEmpty(period))
            return (null, null);

        var now = DateTime.Now;

        return period.ToLower() switch
        {
            "day" => (now.Date, now.Date.AddDays(1).AddSeconds(-1)),
            "week" => GetWeekRange(now),
            "month" => (new DateTime(now.Year, now.Month, 1),
                       new DateTime(now.Year, now.Month, 1).AddMonths(1).AddSeconds(-1)),
            _ => TryParseSpecificDate(period)
        };
    }

    private static (DateTime? fromDate, DateTime? toDate) GetWeekRange(DateTime now)
    {
        var dayOfWeek = (int)now.DayOfWeek;
        var daysToMonday = dayOfWeek == 0 ? 6 : dayOfWeek - 1;
        var fromDate = now.Date.AddDays(-daysToMonday);
        var toDate = fromDate.AddDays(7).AddSeconds(-1);

        return (fromDate, toDate);
    }

    private static (DateTime? fromDate, DateTime? toDate) TryParseSpecificDate(string? dateStr)
    {
        if (DateTime.TryParse(dateStr, out var specificDate))
        {
            return (specificDate.Date, specificDate.Date.AddDays(1).AddSeconds(-1));
        }

        return (null, null);
    }
}
