using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using DOL.AI.Brain;

namespace DOL.GS
{
    /// <summary>How readily a companion fights. Aggressive is the default (it assists its leader's attacks).</summary>
    public enum CompanionStance
    {
        Aggressive,
        Defensive,
        Passive,
    }

    /// <summary>
    /// Standing orders a player gives each companion by name (/bots stance, /bots assist). Orders are kept per player
    /// character and companion name, not per spawned object, so they survive zoning, dismiss and re-summon, and logging
    /// out, until the server restarts. A companion with no stance of its own takes the player's group-wide /defensive or
    /// /aggressive setting (<see cref="CompanionEngagementMode"/>). Only companions take orders here; autonomous gamebots
    /// in the player's group keep their own judgement.
    /// </summary>
    public static class CompanionOrders
    {
        private sealed class Orders
        {
            public CompanionStance? Stance;
            public string Assist;
        }

        private static readonly ConcurrentDictionary<string, Orders> Store = new(StringComparer.OrdinalIgnoreCase);

        private static string Key(GamePlayer leader, string botName) => $"{leader?.InternalID}|{botName}";

        private static Orders Find(GamePlayer leader, string botName) =>
            leader != null && botName != null && !Store.IsEmpty && Store.TryGetValue(Key(leader, botName), out Orders orders) ? orders : null;

        private static void Update(GamePlayer leader, string botName, Action<Orders> change)
        {
            if (leader == null || string.IsNullOrEmpty(botName))
                return;
            string key = Key(leader, botName);
            Orders orders = Store.GetOrAdd(key, _ => new Orders());
            lock (orders)
            {
                change(orders);
                if (orders.Stance == null && orders.Assist == null)
                    Store.TryRemove(key, out _);
            }
        }

        /// <summary>The bot's own stance order, or null when it follows the group-wide setting.</summary>
        public static CompanionStance? OwnStance(GamePlayer leader, string botName) => Find(leader, botName)?.Stance;

        public static void SetStance(GamePlayer leader, string botName, CompanionStance? stance) =>
            Update(leader, botName, orders => orders.Stance = stance);

        /// <summary>The group member's name this bot takes its target from, or null for its leader.</summary>
        public static string AssistName(GamePlayer leader, string botName) => Find(leader, botName)?.Assist;

        public static void SetAssist(GamePlayer leader, string botName, string memberName) =>
            Update(leader, botName, orders => orders.Assist = string.IsNullOrWhiteSpace(memberName) ? null : memberName.Trim());

        /// <summary>The stance a bot acts on: its own order, else the group-wide one. Pure.</summary>
        public static CompanionStance Effective(CompanionStance? own, bool leaderDefensive) =>
            own ?? (leaderDefensive ? CompanionStance.Defensive : CompanionStance.Aggressive);

        /// <summary>Reads a stance word (full or short). Pure.</summary>
        public static bool TryParseStance(string word, out CompanionStance stance)
        {
            switch (word?.Trim().ToLowerInvariant())
            {
                case "aggressive": case "agg": case "aggro": case "attack":
                    stance = CompanionStance.Aggressive; return true;
                case "defensive": case "def": case "defend": case "guard":
                    stance = CompanionStance.Defensive; return true;
                case "passive": case "pass": case "peace": case "none":
                    stance = CompanionStance.Passive; return true;
                default:
                    stance = CompanionStance.Aggressive; return false;
            }
        }

        public static string Word(CompanionStance stance) => stance.ToString().ToLowerInvariant();

        /// <summary>The bots whose name starts with <paramref name="name"/>, or all of them when no name is given. Pure.</summary>
        public static T[] Pick<T>(IEnumerable<T> bots, Func<T, string> nameOf, string name) =>
            string.IsNullOrWhiteSpace(name)
                ? bots.ToArray()
                : bots.Where(bot => nameOf(bot)?.StartsWith(name.Trim(), StringComparison.OrdinalIgnoreCase) == true).ToArray();

        /// <summary>
        /// The companion bot behind an actor: the bot itself, or the bot that owns this pet (through pets of pets).
        /// Null for players, their pets, autonomous gamebots and anything else.
        /// </summary>
        public static GameBot CompanionOf(GameLiving actor, out GamePlayer leader)
        {
            leader = null;
            for (int depth = 0; depth < 8 && actor != null; depth++)
            {
                if (actor is GameBot bot)
                {
                    GamePlayer owner = bot.PlayerGroupLeader ?? bot.Owner;
                    if (bot.IsTemporaryGroupHelper && !bot.IsAutonomousWorldBot &&
                        owner != null && bot.Group != null && bot.Group == owner.Group)
                    {
                        leader = owner;
                        return bot;
                    }
                    return null;
                }
                actor = (actor as GameNPC)?.Brain is IControlledBrain controlled ? controlled.Owner : null;
            }
            return null;
        }

        /// <summary>
        /// The group member this bot was told to assist, while they are alive and in the same group, or null (the
        /// leader then, as always).
        /// </summary>
        public static GameLiving AssistedMember(GameBot bot, GamePlayer leader)
        {
            string name = AssistName(leader, bot?.Name);
            if (name == null || bot?.Group == null)
                return null;
            return bot.Group.GetMembersInTheGroup().FirstOrDefault(member =>
                member != bot && member != leader && member.IsAlive &&
                member.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>A short summary of one bot's orders for /bots orders. Pure.</summary>
        public static string Summary(string botName, CompanionStance stance, bool ownStance, string assist, bool staying) =>
            $"{botName}: {Word(stance)}{(ownStance ? "" : " (group setting)")}, " +
            $"assists {(assist == null ? "you" : assist)}, {(staying ? "staying put" : "following you")}";
    }
}
