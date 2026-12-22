// <copyright file="PokelolAlwaysOpenAttribute.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Classes
{
    /// <summary>
    /// Marks a PokeLoL route that answers even while PokeLoL is closed, because something else on the sites reads what it
    /// stores.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class PokelolAlwaysOpenAttribute : Attribute
    {
    }
}
