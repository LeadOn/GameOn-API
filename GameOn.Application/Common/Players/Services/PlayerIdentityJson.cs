// <copyright file="PlayerIdentityJson.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Common.Players.Services
{
    using System.Reflection;
    using System.Security.Claims;
    using System.Text.Json.Serialization.Metadata;
    using GameOn.Common.DTOs;
    using GameOn.Domain;

    /// <summary>
    /// Who may read a player's identity in an API response. Most routes are anonymous and many embed a
    /// <see cref="Player"/> or a <see cref="PlayerDto"/>, so the rule is applied once, when the response is
    /// written, rather than route by route: the Keycloak ID only goes to admins (their pages read and send it
    /// back), the real name and the PokeLoL access only
    /// to signed-in users. Writing a response never changes the stored player.
    /// </summary>
    public static class PlayerIdentityJson
    {
        /// <summary>
        /// Role that sees every identity field.
        /// </summary>
        public const string AdminRole = "gameon_admin";

        /// <summary>
        /// Whether a property of a player may be written for a caller.
        /// </summary>
        /// <param name="propertyName">C# name of the property.</param>
        /// <param name="isAuthenticated">The caller sent a valid token.</param>
        /// <param name="isAdmin">The caller has the <see cref="AdminRole"/> role.</param>
        /// <returns>True when the property is written, false when it is left out of the response.</returns>
        public static bool CanSee(string propertyName, bool isAuthenticated, bool isAdmin) => propertyName switch
        {
            nameof(Player.KeycloakId) => isAdmin,
            nameof(Player.FullName) => isAuthenticated || isAdmin,
            nameof(Player.PokelolAccess) => isAuthenticated || isAdmin,
            nameof(Player.PokelolAccessSince) => isAdmin,
            _ => true,
        };

        /// <summary>
        /// System.Text.Json modifier that leaves the identity fields of <see cref="Player"/> and
        /// <see cref="PlayerDto"/> out of a response the caller may not read them in.
        /// </summary>
        /// <param name="currentUser">Caller of the request being answered, null outside a request.</param>
        /// <returns>The modifier, for <see cref="JsonTypeInfoResolver.WithAddedModifier"/>.</returns>
        public static Action<JsonTypeInfo> HideIdentity(Func<ClaimsPrincipal?> currentUser) => typeInfo =>
        {
            if (typeInfo.Kind != JsonTypeInfoKind.Object || (typeInfo.Type != typeof(Player) && typeInfo.Type != typeof(PlayerDto)))
            {
                return;
            }

            foreach (var property in typeInfo.Properties)
            {
                if (property.AttributeProvider is not PropertyInfo member || CanSee(member.Name, true, true) == CanSee(member.Name, false, false))
                {
                    continue;
                }

                var name = member.Name;
                var previous = property.ShouldSerialize;
                property.ShouldSerialize = (owner, value) =>
                {
                    var user = currentUser();
                    var isAuthenticated = user?.Identity?.IsAuthenticated == true;
                    return CanSee(name, isAuthenticated, isAuthenticated && user!.IsInRole(AdminRole))
                        && (previous is null || previous(owner, value));
                };
            }
        };
    }
}
