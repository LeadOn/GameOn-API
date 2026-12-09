// <copyright file="PokelolJson.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <summary>
    /// How a run document is stored: the same camelCase JSON the API answers with, so a stored document and a
    /// response read alike.
    /// </summary>
    public static class PokelolJson
    {
        /// <summary>
        /// Serializer options of the run document. Dictionary keys (champion keys, champion UIDs) are kept as they are.
        /// </summary>
        public static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
            PropertyNameCaseInsensitive = true,
        };

        /// <summary>
        /// Serializes a value.
        /// </summary>
        /// <typeparam name="T">Value type.</typeparam>
        /// <param name="value">Value.</param>
        /// <returns>JSON.</returns>
        public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);

        /// <summary>
        /// Reads a run document.
        /// </summary>
        /// <param name="json">JSON.</param>
        /// <returns>The run.</returns>
        public static PokelolRunState ReadRun(string json)
        {
            var run = JsonSerializer.Deserialize<PokelolRunState>(json, Options) ?? new PokelolRunState();
            Engine.PokelolEngine.RepairDeaths(run);
            Engine.PokelolEngine.RepairNicknames(run);
            Engine.PokelolEngine.RepairArchetypes(run);
            Engine.PokelolEngine.UpgradeRun(run);
            return run;
        }

        /// <summary>
        /// Reads a value, or its default when the JSON is empty or unreadable.
        /// </summary>
        /// <typeparam name="T">Value type.</typeparam>
        /// <param name="json">JSON.</param>
        /// <returns>The value, or null.</returns>
        public static T? ReadOrDefault<T>(string? json)
            where T : class
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<T>(json, Options);
            }
            catch (JsonException)
            {
                // A profile column written by an older build must not take the whole page down: it reads as unknown.
                return null;
            }
        }
    }
}
