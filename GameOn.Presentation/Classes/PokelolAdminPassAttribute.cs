// <copyright file="PokelolAdminPassAttribute.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Classes
{
    /// <summary>
    /// Marks a PokeLoL route the admin space needs: an admin reads it without having been given access to play
    /// (<see cref="Domain.Player.PokelolAccess"/>). Everywhere else an admin is a player like the others.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class PokelolAdminPassAttribute : Attribute
    {
    }
}
