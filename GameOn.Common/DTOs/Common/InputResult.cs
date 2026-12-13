// <copyright file="InputResult.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.Common
{
    /// <summary>
    /// Result of a command whose input can be refused (a text too long for its column, a required one left empty):
    /// either the value, or why nothing was saved, which the controller answers with a 400.
    /// </summary>
    /// <typeparam name="T">Type of the value.</typeparam>
    public class InputResult<T>
        where T : class
    {
        /// <summary>
        /// Gets the value, when the input was accepted.
        /// </summary>
        public T? Value { get; init; }

        /// <summary>
        /// Gets why the input was refused, when it was.
        /// </summary>
        public string? Problem { get; init; }

        /// <summary>
        /// An accepted input.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The result.</returns>
        public static InputResult<T> Accepted(T value) => new() { Value = value };

        /// <summary>
        /// A refused input: nothing was saved.
        /// </summary>
        /// <param name="problem">Why.</param>
        /// <returns>The result.</returns>
        public static InputResult<T> Refused(string problem) => new() { Problem = problem };
    }
}
