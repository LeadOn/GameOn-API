// <copyright file="PictureFiles.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Common.Services
{
    /// <summary>
    /// Names an uploaded picture from its checked content type, not from the file name the client sent: that name
    /// is free text (any length, any extension) and ended up in the storage key and a bounded column.
    /// </summary>
    public static class PictureFiles
    {
        /// <summary>
        /// The extension a picture of this content type is stored under.
        /// </summary>
        /// <param name="contentType">Content type of the upload.</param>
        /// <returns>The extension, dot included, or null for a type that is not an accepted picture.</returns>
        public static string? Extension(string? contentType) => contentType?.ToLowerInvariant() switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            _ => null,
        };
    }
}
