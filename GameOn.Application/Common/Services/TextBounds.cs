// <copyright file="TextBounds.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Common.Services
{
    using System.Diagnostics.CodeAnalysis;

    /// <summary>
    /// Keeps client strings within their columns: SQL Server refuses a string longer than its column, which answers
    /// 500 (and the desktop app retries it forever). Two rules: what a person typed is refused with the reason
    /// (<see cref="Problem"/>), cutting it would store something they did not write; what a machine sent (token
    /// claims, a League client payload) is cut (<see cref="Clip"/>), nobody could correct it.
    /// </summary>
    public static class TextBounds
    {
        /// <summary>
        /// Cuts a value down to a column's length, never in the middle of a surrogate pair.
        /// </summary>
        /// <param name="value">Value to store.</param>
        /// <param name="maxLength">Length of the column.</param>
        /// <returns>The value, cut if it was longer; null stays null.</returns>
        [return: NotNullIfNotNull(nameof(value))]
        public static string? Clip(string? value, int maxLength)
        {
            if (value is null || value.Length <= maxLength)
            {
                return value;
            }

            var length = maxLength > 0 && char.IsHighSurrogate(value[maxLength - 1]) ? maxLength - 1 : maxLength;
            return value[..Math.Max(0, length)];
        }

        /// <summary>
        /// The first field that cannot be stored as typed, described for the client.
        /// </summary>
        /// <param name="fields">Fields to check, in the order they are reported.</param>
        /// <returns>Why the first refused field is refused, or null when all fit.</returns>
        public static string? Problem(params TextField[] fields)
        {
            foreach (var field in fields)
            {
                if (field.Required && string.IsNullOrWhiteSpace(field.Value))
                {
                    return $"{field.Name} is required.";
                }

                if (field.Value is not null && field.Value.Length > field.MaxLength)
                {
                    return $"{field.Name} is longer than {field.MaxLength} characters.";
                }
            }

            return null;
        }
    }
}
