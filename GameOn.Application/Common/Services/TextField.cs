// <copyright file="TextField.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Common.Services
{
    /// <summary>
    /// A text typed by someone, checked against the column it is stored in (see <see cref="TextBounds.Problem"/>).
    /// </summary>
    /// <param name="Name">Field name, as the client sends it.</param>
    /// <param name="Value">Value sent.</param>
    /// <param name="MaxLength">Length of the column.</param>
    /// <param name="Required">Whether an empty value is refused too (a NOT NULL column).</param>
    public readonly record struct TextField(string Name, string? Value, int MaxLength, bool Required = false);
}
