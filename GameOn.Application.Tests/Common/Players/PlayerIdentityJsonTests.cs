// <copyright file="PlayerIdentityJsonTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.Common.Players
{
    using System.Security.Claims;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.Json.Serialization.Metadata;
    using GameOn.Application.Common.Players.Services;
    using GameOn.Common.DTOs;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// Who reads a player's Keycloak ID and real name in a response.
    /// </summary>
    public class PlayerIdentityJsonTests
    {
        /// <summary>
        /// Callers the rule tells apart.
        /// </summary>
        public enum Caller
        {
            /// <summary>No token.</summary>
            Visitor,

            /// <summary>A signed-in player.</summary>
            Member,

            /// <summary>A signed-in admin.</summary>
            Admin,
        }

        /// <summary>
        /// The Keycloak ID only goes to admins, the real name to every signed-in user, the rest to everyone.
        /// </summary>
        /// <param name="caller">Who asks.</param>
        /// <param name="seesKeycloakId">Whether the Keycloak ID is written.</param>
        /// <param name="seesFullName">Whether the real name is written.</param>
        [Theory]
        [InlineData(Caller.Visitor, false, false)]
        [InlineData(Caller.Member, false, true)]
        [InlineData(Caller.Admin, true, true)]
        public void PlayerIdentityDependsOnTheCaller(Caller caller, bool seesKeycloakId, bool seesFullName)
        {
            var json = Write(NewPlayer(), caller);

            Assert.Equal(seesKeycloakId, json.ContainsKey("keycloakId"));
            Assert.Equal(seesFullName, json.ContainsKey("fullName"));
            Assert.Equal("Val", json["nickname"]?.GetValue<string>());
        }

        /// <summary>
        /// The player DTO follows the same rule as the entity.
        /// </summary>
        /// <param name="caller">Who asks.</param>
        /// <param name="seesKeycloakId">Whether the Keycloak ID is written.</param>
        /// <param name="seesFullName">Whether the real name is written.</param>
        [Theory]
        [InlineData(Caller.Visitor, false, false)]
        [InlineData(Caller.Member, false, true)]
        [InlineData(Caller.Admin, true, true)]
        public void PlayerDtoIdentityDependsOnTheCaller(Caller caller, bool seesKeycloakId, bool seesFullName)
        {
            var json = Write(new PlayerDto(NewPlayer()), caller);

            Assert.Equal(seesKeycloakId, json.ContainsKey("keycloakId"));
            Assert.Equal(seesFullName, json.ContainsKey("fullName"));
        }

        /// <summary>
        /// The PokeLoL access goes to signed-in users (each front reads its own player's), the day it was given to admins.
        /// </summary>
        /// <param name="caller">Who asks.</param>
        /// <param name="seesAccess">Whether the access is written.</param>
        /// <param name="seesDate">Whether its date is written.</param>
        [Theory]
        [InlineData(Caller.Visitor, false, false)]
        [InlineData(Caller.Member, true, false)]
        [InlineData(Caller.Admin, true, true)]
        public void PokelolAccessIsNotPublic(Caller caller, bool seesAccess, bool seesDate)
        {
            var player = NewPlayer();
            player.PokelolAccess = true;
            player.PokelolAccessSince = DateTime.UtcNow;
            var json = Write(player, caller);

            Assert.Equal(seesAccess, json.ContainsKey("pokelolAccess"));
            Assert.Equal(seesDate, json.ContainsKey("pokelolAccessSince"));
            Assert.Equal(seesAccess, Write(new PlayerDto(player), caller)["pokelolAccess"]?.GetValue<bool>() == true);
        }

        /// <summary>
        /// A player embedded in another response (a list, a stat) is hidden just the same.
        /// </summary>
        [Fact]
        public void EmbeddedPlayerIsHiddenToo()
        {
            var json = Write(new { Best = NewPlayer(), Players = new List<PlayerDto> { new PlayerDto(NewPlayer()) } }, Caller.Visitor);

            Assert.False(json["best"]!.AsObject().ContainsKey("keycloakId"));
            Assert.False(json["players"]![0]!.AsObject().ContainsKey("fullName"));
        }

        /// <summary>
        /// Outside a request (no caller at all), nothing private is written.
        /// </summary>
        [Fact]
        public void NoCallerSeesNothingPrivate()
        {
            var options = Options(() => null);
            var json = JsonNode.Parse(JsonSerializer.Serialize(NewPlayer(), options))!.AsObject();

            Assert.False(json.ContainsKey("keycloakId"));
            Assert.False(json.ContainsKey("fullName"));
        }

        private static Player NewPlayer() => new Player { Id = 1, KeycloakId = "kc-123", FullName = "Jean Dupont", Nickname = "Val" };

        private static JsonObject Write(object value, Caller caller)
        {
            var user = caller switch
            {
                Caller.Visitor => new ClaimsPrincipal(new ClaimsIdentity()),
                Caller.Member => new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", "kc-1") }, "Bearer")),
                _ => new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", "kc-1"), new Claim(ClaimTypes.Role, PlayerIdentityJson.AdminRole) }, "Bearer")),
            };

            return JsonNode.Parse(JsonSerializer.Serialize(value, value.GetType(), Options(() => user)))!.AsObject();
        }

        private static JsonSerializerOptions Options(Func<ClaimsPrincipal?> user) => new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver().WithAddedModifier(PlayerIdentityJson.HideIdentity(user)),
        };
    }
}
