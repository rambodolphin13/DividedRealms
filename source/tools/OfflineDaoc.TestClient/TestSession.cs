using System.Numerics;
using Godot.Collections;
using MMOEngine;

namespace OfflineDaoc.TestClient
{
    public sealed record ClassRow(string name, int class_id, int realm, int race, int model, int gender, int[] stats);

    public sealed class Entity
    {
        public int Oid;
        public string Kind;                 // npc, player, object
        public string Name;
        public string Guild;
        public int Level;
        public int Realm;
        public int Model;
        public double X, Y, Z;
        public int Health = 100;
        public int Heading;                 // 0-4095, GameObject.Heading: where it faces (the fight tool's side option)
        public long SeenAt;

        public Vector3 Position => new((float)X, (float)Y, (float)Z);
    }

    public sealed record GameEvent(long Seq, long AtMs, string Kind, object Data);

    public sealed record CharacterChoice(int Realm, int Slot, string Name, int Level, string ClassName);

    // ArmorType and WeaponType are eObjectType; Specs are trained in that order, as far as the points go.
    public sealed record ClassPreset(int ClassId, int Realm, int Race, int Model, int[] Stats, int ArmorType, int WeaponType, params string[] Specs)
    {
        public int Gender { get; init; }
    }

    // One logged-in character: the packets coming in kept as state and events, and what a real client keeps sending.
    public sealed class TestSession : IDisposable
    {
        const int RunSpeed = 191;           // the speed of 100%
        const float MeleeReach = 120f;
        const int TickMs = 50;
        public const string Retry = "reconnecting";
        const int StateSwimming = 0x04;     // PlayerPositionUpdateHandler.StateFlags

        // Kept as state only: at this volume they would drown what a test wants to read.
        static readonly HashSet<string> QuietKinds = new()
        {
            "move", "time", "equipment", "npc", "player", "object", "remove", "map_marker", "map_marker_remove",
            "visual_effect", "warmap_keeps", "warmap_fights", "sound_effect", "status", "you", "inventory", "skills",
            "spell_line", "stats", "resists", "weapon_armor", "craft_skills", "encumbrance", "los", "group_update",
        };

        // eCharacterClass and the races' GlobalConstants.STARTING_STATS_DICT, packet order STR DEX CON QUI INT PIE EMP CHA,
        // with the 30 creation points spent 10 / 10 / 10 as the new client does.
        public static readonly System.Collections.Generic.Dictionary<string, ClassPreset> Presets = new(StringComparer.OrdinalIgnoreCase)
        {
            ["armsman"] = new(2, 1, 1, 32, new[] { 70, 70, 70, 60, 60, 60, 60, 60 }, 36, 3, "Slash", "Shields", "Parry"),
            ["cleric"] = new(6, 1, 1, 32, new[] { 60, 60, 70, 70, 60, 70, 60, 60 }, 35, 2, "Rejuvenation", "Enhancement", "Smite"),
            ["wizard"] = new(7, 1, 1, 32, new[] { 60, 70, 70, 60, 70, 60, 60, 60 }, 32, 8, "Fire Magic", "Earth Magic", "Cold Magic"),
            ["warrior"] = new(22, 2, 5, 503, new[] { 80, 60, 80, 50, 60, 60, 60, 60 }, 35, 11, "Sword", "Shields", "Parry"),
            ["healer"] = new(26, 2, 5, 503, new[] { 70, 60, 80, 50, 60, 70, 60, 60 }, 35, 12, "Mending", "Augmentation", "Pacification"),
            ["runemaster"] = new(29, 2, 5, 503, new[] { 70, 60, 80, 50, 60, 70, 60, 60 }, 32, 8, "Darkness", "Suppression", "Runecarving"),
            ["hero"] = new(44, 3, 9, 302, new[] { 70, 70, 70, 60, 60, 60, 60, 60 }, 38, 19, "Blades", "Shields", "Parry"),
            ["druid"] = new(47, 3, 9, 302, new[] { 60, 60, 70, 70, 60, 60, 70, 60 }, 38, 20, "Nurture", "Nature", "Regrowth"),
            ["eldritch"] = new(40, 3, 11, 334, new[] { 40, 85, 50, 75, 80, 60, 60, 60 }, 32, 8, "Void", "Light", "Mana"),
        };

        // Every other class comes from classes.json (gen_classes.py): armor, weapon and specs are worked out by prepare.
        static TestSession()
        {
            string file = Path.Combine(AppContext.BaseDirectory, "classes.json");
            if (!File.Exists(file))
                return;
            foreach (var (key, row) in System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string, ClassRow>>(File.ReadAllText(file)))
            {
                if (!Presets.ContainsKey(key))
                    Presets[key] = new ClassPreset(row.class_id, row.realm, row.race, row.model, row.stats, 0, 0) { Gender = row.gender };
            }
        }

        readonly TestConfig _config;
        readonly NavMesh _nav;
        readonly DaocClient _client = new();
        readonly object _lock = new();
        readonly Thread _pump;
        readonly System.Collections.Generic.Dictionary<int, Entity> _entities = new();
        readonly HashSet<int> _askedFor = new();
        public EventJournal Journal { get; } = new();
        readonly List<CharacterChoice> _characters = new();
        readonly System.Collections.Generic.Dictionary<int, Dictionary> _inventory = new();
        readonly List<Dictionary> _skills = new();
        readonly SortedDictionary<int, Dictionary> _spellLines = new();
        readonly long _started = Environment.TickCount64;

        volatile bool _running = true;
        bool _loggedIn, _realmKnown, _inWorld;
        int _charactersSeen;
        string _failure;
        Queue<Vector3> _path;
        float _speedNow;
        long _nextPing, _nextPosition;

        public System.Collections.Generic.Dictionary<int, int> UnknownPackets { get; } = new();
        public string SessionName { get; }
        public string Account { get; }
        public int Oid { get; private set; }
        public int MyRealm { get; private set; }
        public string MyName { get; private set; }

        // Every character this test client process has in the world, by object id. An enemy player shows only by race name
        // ("Briton") and a rank title, so the tools find an enemy test character by its real name through this list.
        static readonly System.Collections.Concurrent.ConcurrentDictionary<int, string> s_ownCharacters = new();

        public static string OwnCharacterName(int oid) => s_ownCharacters.TryGetValue(oid, out string n) ? n : null;
        public int Region { get; private set; }
        public double X { get; private set; }
        public double Y { get; private set; }
        public double Z { get; private set; }
        public int Heading { get; private set; }
        public int TargetOid { get; private set; }
        public bool Dead { get; private set; }
        public int MaxSpeedPercent { get; private set; } = 100;
        public Dictionary Status { get; private set; } = new();
        public Dictionary Resists { get; private set; } = new();
        public Dictionary Character { get; private set; } = new();
        public Dictionary Points { get; private set; } = new();
        public Dictionary Money { get; private set; } = new();
        public Dictionary LastDialog { get; private set; }
        public bool IsConnected => _client.IsOpen;
        public bool InWorld => _inWorld;
        public long LastSeq => Journal.LastSeq;
        public bool Walking
        {
            get
            {
                lock (_lock)
                    return _path != null;
            }
        }
        public Vector3 Position => new((float)X, (float)Y, (float)Z);
        int HealthPercent => Status.TryGetValue("health_pct", out object v) ? (int)v : 100;

        public TestSession(TestConfig config, NavMesh nav, string sessionName)
        {
            _config = config;
            _nav = nav;
            SessionName = sessionName;
            Account = config.AccountPrefix + sessionName;
            _client.ServerPort = config.Port;
            _client.Signalled += OnSignal;
            _pump = new Thread(Pump) { IsBackground = true, Name = "client " + sessionName };
            _pump.Start();
        }

        public void Dispose()
        {
            _running = false;
            _client.Close();
        }

        // ---------------------------------------------------------------- logging in

        public void LogIn(string name, string className)
        {
            _config.EnsureAccount(Account);
            _config.GrantCommands(Account);
            if (!_client.Open(_config.Host))
                throw new InvalidOperationException(_failure ?? "could not connect");
            _client.Login(Account, _config.PasswordFor(Account));
            Require(() => _loggedIn, 15000, "the server did not grant the login");

            _client.RequestCharacters(0);
            Require(() => _realmKnown, 10000, "the server did not answer with the account's realm");
            for (int realm = 1; realm <= 3; realm++)
                AskCharacters(realm);

            CharacterChoice choice = Choose(name);
            if (choice == null)
            {
                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(className))
                    throw new InvalidOperationException("The account has no such character: give a name and a class to create it. Classes: "
                        + string.Join(", ", Presets.Keys));
                Create(name, className);
                choice = Choose(name) ?? throw new InvalidOperationException(
                    $"The server refused the character {name} (names are letters only and must be unused)");
            }

            if (_config.PlaceIfNowhere(choice.Name))    // (the server holds the row it loaded: reconnect to read the new one)
            {
                _client.Close();
                throw new InvalidOperationException(Retry);
            }

            AskCharacters(choice.Realm);                // (the server enters from the realm last asked)
            MyRealm = choice.Realm;
            MyName = choice.Name;
            _client.EnterWorld(choice.Realm, choice.Slot, choice.Name);
            Require(() => _inWorld, 60000, "the character never reached the world");
        }

        void AskCharacters(int realm)
        {
            int seen = Volatile.Read(ref _charactersSeen);
            _client.RequestCharacters(realm);
            Require(() => Volatile.Read(ref _charactersSeen) > seen, 10000, "no character list for realm " + realm);
        }

        CharacterChoice Choose(string name)
        {
            lock (_lock)
                return string.IsNullOrEmpty(name)
                    ? _characters.FirstOrDefault()
                    : _characters.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        void Create(string name, string className)
        {
            if (!Presets.TryGetValue(className, out ClassPreset preset))
                throw new InvalidOperationException($"Unknown class {className}. Classes: " + string.Join(", ", Presets.Keys));
            int slot;
            lock (_lock)
            {
                var used = _characters.Where(c => c.Realm == preset.Realm).Select(c => c.Slot).ToHashSet();
                slot = Enumerable.Range(0, 10).First(i => !used.Contains(i));
            }
            var face = new Godot.Collections.Array();
            for (int i = 0; i < 7; i++)
                face.Add(0);
            var stats = new Godot.Collections.Array();
            foreach (int stat in preset.Stats)
                stats.Add(stat);
            int seen = Volatile.Read(ref _charactersSeen);
            _client.CreateCharacter(new Dictionary
            {
                ["realm"] = preset.Realm, ["slot"] = slot, ["name"] = name, ["face"] = face, ["class_id"] = preset.ClassId,
                ["race"] = preset.Race, ["gender"] = preset.Gender, ["model"] = preset.Model, ["stats"] = stats,
            });
            WaitUntil(() => Volatile.Read(ref _charactersSeen) > seen, 3000);
            AskCharacters(preset.Realm);
        }

        void Require(Func<bool> done, int timeoutMs, string failure)
        {
            if (!WaitUntil(() => done() || _failure != null, timeoutMs) || !done())
                throw new InvalidOperationException(_failure ?? failure);
        }

        public static bool WaitUntil(Func<bool> done, int timeoutMs)
        {
            long end = Environment.TickCount64 + timeoutMs;
            while (!done())
            {
                if (Environment.TickCount64 >= end)
                    return false;
                Thread.Sleep(25);
            }
            return true;
        }

        // ---------------------------------------------------------------- the client's own rhythm

        void Pump()
        {
            long last = Environment.TickCount64;
            while (_running)
            {
                long now = Environment.TickCount64;
                float seconds = (now - last) / 1000f;
                last = now;
                try
                {
                    _client._Process(seconds);
                    if (_loggedIn && now >= _nextPing)
                    {
                        _nextPing = now + 10000;
                        _client.Ping();
                    }
                    if (_inWorld)
                        Tick(now, seconds);
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine($"[{SessionName}] {e}");
                }
                Thread.Sleep(TickMs);
            }
        }

        void Tick(long now, float seconds)
        {
            bool moving;
            lock (_lock)
            {
                moving = _path != null;
                if (moving)
                    Walk(seconds);
            }
            if (now < _nextPosition)
                return;
            _nextPosition = now + (moving ? 100 : 1000);
            SendPosition();
        }

        void Walk(float seconds)
        {
            if (Dead)
            {
                StopWalking();
                return;
            }
            float left = RunSpeed * MaxSpeedPercent / 100f * seconds;
            _speedNow = left <= 0 ? 0 : RunSpeed * MaxSpeedPercent / 100f;
            while (left > 0 && _path.Count > 0)
            {
                Vector3 next = _path.Peek();
                Vector3 me = Position;
                Vector3 way = next - me;
                float flat = new Vector2(way.X, way.Y).Length();
                if (flat > 1f)
                    Heading = HeadingTo(next.X, next.Y);
                if (way.Length() <= left)
                {
                    X = next.X;
                    Y = next.Y;
                    Z = next.Z;
                    left -= way.Length();
                    _path.Dequeue();
                    continue;
                }
                Vector3 step = me + way / way.Length() * left;
                X = step.X;
                Y = step.Y;
                Z = step.Z;
                left = 0;
            }
            if (_path.Count == 0)
                StopWalking();
        }

        void StopWalking()
        {
            _path = null;
            _speedNow = 0;
            _nextPosition = 0;
        }

        void SendPosition()
        {
            float x, y, z, speed;
            int heading, zone;
            bool swimming;
            lock (_lock)
            {
                x = (float)X;
                y = (float)Y;
                z = (float)Z;
                speed = _speedNow;
                heading = Heading;
                zone = CurrentZone?.Id ?? 0;
                swimming = Swimming;
            }
            // TARGET_IN_VIEW 0x30: left out, every update would clear the server's TargetInView (zone_viewer.gd)
            _client.Position(x, y, z, speed, 0, zone, swimming ? StateSwimming : 0, !swimming, heading, ActionFlags, HealthPercent, Oid);
        }

        int HeadingTo(double x, double y)
        {
            return (int)(Math.Atan2(-(x - X), y - Y) * 651.8986469) & 0xFFF;  // GameObject.GetHeading
        }

        // Most Atlantis zones have no WaterLevel in the world, so a test says when it is in the sea (the swim tool).
        public bool InSea { get; set; }
        public bool Swimming => InSea || (CurrentZone is { WaterLevel: > 0 } zone && Z < zone.WaterLevel);
        public ZoneInfo CurrentZone => _config.ZoneAt(Region, X, Y);

        // ---------------------------------------------------------------- what the server sends

        void OnSignal(string signal, object[] args)
        {
            switch (signal)
            {
                case DaocClient.SignalName.LoggedIn:
                    _loggedIn = true;
                    break;
                case DaocClient.SignalName.LoginFailed:
                    _failure = "login refused, eLoginError " + args[0];
                    break;
                case DaocClient.SignalName.Realm:
                    _realmKnown = true;
                    break;
                case DaocClient.SignalName.Disconnected:
                    _failure = (string)args[0];
                    _inWorld = false;
                    Record("disconnected", new { why = args[0] });
                    break;
                case DaocClient.SignalName.Characters:
                    OnCharacters((int)args[0], (Godot.Collections.Array)args[1]);
                    break;
                case DaocClient.SignalName.Packet when (int)args[0] == 0xA9:
                    OnPlayerPosition((byte[])args[1]);
                    break;
                case DaocClient.SignalName.Packet when OnTesterPacket((int)args[0], (byte[])args[1]):
                    break;
                case DaocClient.SignalName.Packet:
                    lock (UnknownPackets)
                        UnknownPackets[(int)args[0]] = UnknownPackets.GetValueOrDefault((int)args[0]) + 1;
                    break;
                case DaocClient.SignalName.World:
                    OnWorld((string)args[0], (Dictionary)args[1]);
                    break;
            }
        }

        /// <summary>Packets only the tester reads: delve info, the keep hookpoint packets and the trade window. The new
        /// client does not decode them, so they are decoded here and recorded as events.</summary>
        bool OnTesterPacket(int code, byte[] data)
        {
            var r = new DaocClient.Reader(data);
            switch (code)
            {
                case 0xD8:                                // DelveInfo (1.110+): one tooltip as a text tree
                    Record("delve", new { text = r.CString() });
                    return true;
                case 0x61:                                // KeepComponentInteractResponse (PacketLib170)
                    Record("keep_info", new
                    {
                        keep = r.Short(), realm = (int)r.Byte(), health_pct = (int)r.Byte(), level = (int)r.Byte(),
                        max_level = (int)r.Byte(), type = (int)r.Byte(), guild = r.CString(),
                    });
                    return true;
                case 0x65:                                // KeepComponentHookpointUpdate: the free hookpoints of a component
                {
                    int keep = r.Short(), component = r.Short(), count = r.Byte(), selected = r.Byte();
                    var ids = new List<int>();
                    for (int i = 0; i < count && r.Left > 0; i++)
                        ids.Add(r.Byte());
                    Record("hookpoints", new { keep, component, selected, hookpoints = ids });
                    return true;
                }
                case 0x63:                                // KeepComponentHookpointStore (PacketLib1127): what a hookpoint sells
                {
                    int count = r.Byte();
                    r.Skip(4);
                    int keep = r.ShortLE(), component = r.ShortLE(), hookpoint = r.ShortLE();
                    var items = new List<object>();
                    for (int i = 0; i < count && r.Left > 0; i++)
                    {
                        int index = r.Byte();
                        r.Skip(6);
                        r.ShortLE();
                        long gold = r.IntLE();
                        int icon = r.ShortLE();
                        items.Add(new { index, name = r.IntPascal().TrimEnd(' '), gold, icon });
                    }
                    Record("hookpoint_store", new { keep, component, hookpoint, count, items, bytes_left = r.Left });
                    return true;
                }
                case 0xEA:                                // TradeWindow (PacketLib1109): both sides of the open trade
                {
                    var slots = new List<int>();
                    for (int i = 0; i < 10; i++)
                    {
                        int slot = r.Byte();
                        if (slot != 0)
                            slots.Add(slot);
                    }
                    r.Short();
                    long mine = TradeMoney(r);
                    r.Short();
                    long theirs = TradeMoney(r);
                    r.Short();
                    int partnerItems = r.Byte();
                    Record("trade", new { my_slots = slots, my_copper = mine, partner_copper = theirs, partner_items = partnerItems });
                    return true;
                }
            }
            return false;
        }

        static long TradeMoney(DaocClient.Reader r)
        {
            long mithril = r.Short(), platinum = r.Short(), gold = r.Short(), silver = r.Short(), copper = r.Short();
            return (((mithril * 1000 + platinum) * 1000 + gold) * 100 + silver) * 100 + copper;
        }

        void OnCharacters(int realm, Godot.Collections.Array list)
        {
            lock (_lock)
            {
                _characters.RemoveAll(c => c.Realm == realm);
                foreach (Dictionary c in list.Cast<Dictionary>())
                    _characters.Add(new CharacterChoice(realm, (int)c["slot"], ((string)c["name"]).TrimEnd(' '), (int)c["level"], ((string)c["class_name"]).TrimEnd(' ')));
            }
            Interlocked.Increment(ref _charactersSeen);
        }

        void OnWorld(string kind, Dictionary d)
        {
            lock (_lock)
                Apply(kind, d);
            if (!QuietKinds.Contains(kind))
                Record(kind, Named(kind, d));
        }

        void Apply(string kind, Dictionary d)
        {
            switch (kind)
            {
                case "you":
                    if (Oid != 0 && s_ownCharacters.TryGetValue(Oid, out string was) && was == MyName)
                        s_ownCharacters.TryRemove(Oid, out _);
                    Oid = (int)d["oid"];
                    if (!string.IsNullOrEmpty(MyName))
                        s_ownCharacters[Oid] = MyName;
                    Region = (int)d["region"];
                    SetPosition((float)d["x"], (float)d["y"], (float)d["z"], (int)d["heading"]);
                    _entities.Clear();
                    _askedFor.Clear();
                    if (!_inWorld)
                    {
                        _client.PlayerInit();
                        _client.GameOpen();
                        _inWorld = true;
                    }
                    break;
                case "region_changed":
                    _inWorld = false;
                    _path = null;
                    _client.WorldInitAgain();
                    break;
                case "jump":
                    if ((long)d["x"] != 0 || (long)d["y"] != 0)
                        SetPosition((long)d["x"], (long)d["y"], (int)d["z"], (int)d["heading"]);
                    break;
                case "npc":
                case "object":
                    Remember(kind, d, (long)d["x"], (long)d["y"], (int)d["z"]);
                    break;
                case "player":
                    Remember(kind, d, (float)d["x"], (float)d["y"], (float)d["z"]);
                    break;
                case "move":
                    OnMove(d);
                    break;
                case "remove":
                    _entities.Remove((int)d["oid"]);
                    _askedFor.Remove((int)d["oid"]);
                    break;
                case "status":
                    Status = d;
                    if ((int)d["health_pct"] == 0)          // (a self kill sends no death packet of your own)
                        Dead = true;
                    else if (d.ContainsKey("health") && (int)d["health"] > 0)
                        Dead = false;
                    break;
                case "character":
                    Character = d;
                    break;
                case "resists":                             // quiet: kept as state for the status tool (DR-573)
                    Resists = d;
                    break;
                case "points":
                    Points = d;
                    break;
                case "money":
                    Money = d;
                    break;
                case "max_speed":
                    MaxSpeedPercent = (int)d["percent"];
                    break;
                case "death":
                    if ((int)d["oid"] == Oid)
                        Dead = true;
                    else if (_entities.TryGetValue((int)d["oid"], out Entity died))
                        died.Health = 0;
                    break;
                case "revive":
                    if ((int)d["oid"] == Oid)
                        Dead = false;
                    break;
                case "combat":
                    if (_entities.TryGetValue((int)d["defender"], out Entity hit))
                        hit.Health = (int)d["health"];
                    break;
                case "model_change":
                    if (_entities.TryGetValue((int)d["oid"], out Entity changed))
                        changed.Model = (int)d["model"];
                    break;
                case "change_target":
                    SetTarget((int)d["oid"]);
                    break;
                case "los":                                 // no walls here: everything answers as seen
                    _client.LosReply((int)d["source"], (int)d["target"], true);
                    break;
                case "dialog":
                    LastDialog = d;
                    break;
                case "inventory":
                    foreach (Dictionary item in ((Godot.Collections.Array)d["items"]).Cast<Dictionary>())
                    {
                        if (item.ContainsKey("name") && !string.IsNullOrEmpty((string)item["name"]))
                            _inventory[(int)item["slot"]] = item;
                        else
                            _inventory.Remove((int)item["slot"]);
                    }
                    break;
                case "spell_line":                          // a list caster's spells: they aren't skill entries
                    if (!(bool)d["done"])
                        _spellLines[(int)d["line"]] = d;
                    break;
                case "skills":
                    if ((int)d["first"] == 0)
                        _skills.Clear();
                    _skills.AddRange(((Godot.Collections.Array)d["list"]).Cast<Dictionary>());
                    break;
            }
        }

        void SetPosition(double x, double y, double z, int heading)
        {
            X = x;
            Y = y;
            Z = z;
            Heading = heading;
            _path = null;
            _speedNow = 0;
            _nextPosition = 0;
        }

        void Remember(string kind, Dictionary d, double x, double y, double z)
        {
            int oid = (int)d["oid"];
            if (!_entities.TryGetValue(oid, out Entity e))
                _entities[oid] = e = new Entity { Oid = oid };
            e.Kind = kind;
            e.Name = d.TryGetValue("name", out object name) ? (string)name : "";
            e.Guild = d.TryGetValue("guild", out object guild) ? (string)guild : "";
            e.Level = d.TryGetValue("level", out object level) ? (int)level : 0;
            e.Realm = kind == "npc" ? ((int)d["flags"] >> 6) & 3 : ((int)d["flags"] >> 2) & 3;   // player: PlayerCreate172 flags bits 2-3
            e.Model = (int)d["model"];
            if (kind == "player")                   // PlayerCreate172 flags bit 0: dead
                e.Health = ((int)d["flags"] & 1) != 0 ? 0 : (e.Health == 0 ? 100 : e.Health);
            if (d.TryGetValue("heading", out object heading))
                e.Heading = (int)heading & 0xFFF;
            e.X = x;
            e.Y = y;
            e.Z = z;
            e.SeenAt = Environment.TickCount64;
            _askedFor.Remove(oid);
        }

        void OnMove(Dictionary d)
        {
            int oid = (int)d["oid"];
            if (oid == Oid)
                return;
            if (!_entities.TryGetValue(oid, out Entity e))
            {
                // A living updated before it was ever created: ask, as the original client did (DaocClient.RequestObject)
                if (_askedFor.Add(oid))
                    _client.RequestObject(oid);
                return;
            }
            ZoneInfo zone = _config.Zones.FirstOrDefault(z => z.Id == (int)d["zone"]);
            if (zone != null)
            {
                e.X = zone.X * 8192 + (int)d["x"];
                e.Y = zone.Y * 8192 + (int)d["y"];
                e.Z = (int)d["z"];
            }
            e.Heading = (int)d["heading"] & 0xFFF;
            e.Health = (int)d["health"];
            e.SeenAt = Environment.TickCount64;
        }

        // PlayerPositionUpdateHandler.CreateOutPak1127: another player. DaocClient doesn't read it, and a player is only
        // created on request (PlayerCreationRequestHandler): the original client asked when a position came from a stranger.
        void OnPlayerPosition(byte[] data)
        {
            var r = new DaocClient.Reader(data);
            float x = r.FloatLE(), y = r.FloatLE(), z = r.FloatLE();
            r.FloatLE();
            r.FloatLE();
            int session = r.Short(), oid = r.Short();
            r.Skip(11);                                 // zone, flags, seat, heading, action, RP flag, a zero
            int health = r.Byte() & 0x7F;               // (0x80: in attack mode)
            lock (_lock)
            {
                if (_entities.TryGetValue(oid, out Entity e))
                {
                    e.X = x;
                    e.Y = y;
                    e.Z = z;
                    e.Health = health;
                    e.SeenAt = Environment.TickCount64;
                }
                else if (_askedFor.Add(oid))
                {
                    var w = new DaocClient.Writer();
                    w.ShortLE((ushort)session);
                    w.Short(0);
                    _client.Send(0xD5, w);
                }
            }
        }

        object Named(string kind, Dictionary d)
        {
            var named = new System.Collections.Generic.Dictionary<string, object>();
            foreach (var (key, value) in d)
            {
                if (key == "kind" || value is byte[])
                    continue;
                named[key] = value;
            }
            lock (_lock)
            {
                foreach (string key in new[] { "attacker", "defender", "caster", "target", "killer", "oid" })
                {
                    if (named.TryGetValue(key, out object v) && v is int oid)
                        named[key + "_name"] = oid == Oid ? "(you)" : _entities.TryGetValue(oid, out Entity e) ? e.Name : null;
                }
            }
            return named;
        }

        void Record(string kind, object data)
        {
            Journal.Record(Environment.TickCount64 - _started, kind, data);
        }

        // ---------------------------------------------------------------- what the tools read

        public List<GameEvent> EventsSince(long seq, ISet<string> kinds = null, int limit = 200)
        {
            return Journal.Read(seq, kinds).Events.TakeLast(limit).ToList();
        }

        public List<Entity> Nearby(string kind, string name, double radius, int limit)
        {
            lock (_lock)
                return _entities.Values
                    .Where(e => (kind == null || e.Kind == kind)
                        && (name == null || e.Name.Contains(name, StringComparison.OrdinalIgnoreCase)
                            || (e.Kind == "player" && OwnCharacterName(e.Oid) is string own && own.Equals(name, StringComparison.OrdinalIgnoreCase)))
                        && Distance(e) <= radius)
                    .OrderBy(Distance).Take(limit).ToList();
        }

        public double Distance(Entity e)
        {
            return Vector3.Distance(Position, e.Position);
        }

        public Entity Find(string who)
        {
            if (who == "@mob")
                return Nearby("npc", null, double.MaxValue, 200).FirstOrDefault(e => e.Health > 0 && e.Realm == 0 && e.Level > 0 && e.Guild.Length == 0 && e.Name.Length > 0);
            if (who == "@enemy")                        // nearest living player or player-like bot of another realm
                return Nearby("player", null, double.MaxValue, 200).FirstOrDefault(e => e.Health > 0 && e.Realm != 0 && e.Realm != MyRealm);
            if (who == "@enemynpc")                     // nearest living realm NPC of another realm (a bot shown as an NPC, a pet, a guard)
                return Nearby("npc", null, double.MaxValue, 200).FirstOrDefault(e => e.Health > 0 && e.Realm != 0 && e.Realm != MyRealm);
            if (int.TryParse(who, out int oid))
            {
                lock (_lock)
                    return _entities.GetValueOrDefault(oid);
            }
            return Nearby(null, who, double.MaxValue, 50).FirstOrDefault(e => e.Health > 0 && e.Kind != "object")
                ?? Nearby(null, who, double.MaxValue, 1).FirstOrDefault();
        }

        public List<Dictionary> Skills()
        {
            lock (_lock)
                return _skills.ToList();
        }

        public List<(int line, Dictionary data)> SpellLines()
        {
            lock (_lock)
                return _spellLines.Select(l => (l.Key, l.Value)).ToList();
        }

        public List<Dictionary> Inventory()
        {
            lock (_lock)
                return _inventory.OrderBy(i => i.Key).Select(i => i.Value).ToList();
        }

        // ---------------------------------------------------------------- what the tools do

        public void Command(string text)
        {
            text = text.Trim();
            _client.Command(text.StartsWith('/') ? "&" + text[1..] : "&say " + text);
        }

        // After the server's quit packet a real client asks for the character list, which moves the server to the
        // character screen; hanging up without it leaves the account "playing" and the server link-kills it (DR-419).
        public void ToCharacterScreen() => _client.RequestCharacters(0);

        public void SetTarget(int oid)
        {
            TargetOid = oid;
            _client.Target(oid, oid == 0 ? 0 : 0x6000);
        }

        // The real client keeps saying whether the ground target is in view in every position update (action flag 0x08,
        // PlayerPositionUpdateHandler.ProcessActionFlags). Without it each update during a cast reset the server's
        // GroundTargetInView, so every turret cast ran its bar and ended "Your ground target is not in view." (DR-603).
        bool _groundTargetSet;
        int ActionFlags => (TargetOid != 0 ? 0x30 : 0) | (_groundTargetSet ? 0x08 : 0);
        public void SetGroundTarget(Entity e)
        {
            _groundTargetSet = true;
            _client.GroundTarget((int)e.X, (int)e.Y, (int)e.Z, 0x100);
        }

        public void Face(Entity e)
        {
            lock (_lock)
                Heading = HeadingTo(e.X, e.Y);
            _client.Heading(Heading, TargetOid, ActionFlags, 0);
            _nextPosition = 0;
        }

        // A path over the zone's navmesh, or a straight line where the zone has none. False: no mesh was used.
        // In the sea (the swim tool) it swims straight: the Atlantis sea is meshed on its surface only, so a mesh path
        // to a place on the sea floor carried the character up to the surface (DR-399).
        public bool Walk(Vector3 to)
        {
            ZoneInfo zone = CurrentZone;
            List<Vector3> path = zone == null || !SwimRules.UsesMesh(InSea) ? null : _nav.FindPath(zone.Id, Position, to);
            lock (_lock)
            {
                _path = new Queue<Vector3>(path ?? new List<Vector3> { to });
                _speedNow = RunSpeed * MaxSpeedPercent / 100f;
            }
            return path != null;
        }

        public void Halt()
        {
            lock (_lock)
                StopWalking();
        }

        public void Attack(bool on)
        {
            _client.Attack(on);
        }

        public void Sit(bool on)
        {
            _client.Sit(on);
        }

        public void Interact(int oid)
        {
            _client.Interact(oid, (int)X, (int)Y);
        }

        public void CastFromLine(int level, int line)
        {
            _client.UseSpell((float)X, (float)Y, (float)Z, _speedNow, Heading, true, level, line);
        }

        public void UseAbility(int index)
        {
            _client.UseSkill((float)X, (float)Y, (float)Z, _speedNow, Heading, true, index, 1);
        }

        public void UseSlot(int slot, int type)
        {
            _client.UseSlot((float)X, (float)Y, (float)Z, _speedNow, Heading, true, slot, type);
        }

        /// <summary>MakeProductHandler (0xED): the recipe id the crafting window sends.</summary>
        public void Craft(int recipe)
        {
            var w = new DaocClient.Writer();
            w.Short((ushort)recipe);
            _client.Send(0xED, w);
        }

        public void MoveItem(int from, int to, int count)
        {
            _client.MoveItem(from, to, count);
        }

        public void PickUp(int oid)
        {
            _client.PickUp((int)X, (int)Y, oid);
        }

        /// <summary>HouseEnterLeaveHandler: session id, house number, 1 enter / 0 leave.</summary>
        public void HouseEnter(int house, bool enter)
        {
            var w = new DaocClient.Writer();
            w.Short((ushort)Oid); w.Short((ushort)house); w.Byte((byte)(enter ? 1 : 0));
            _client.Send(0x0B, w);
        }

        /// <summary>DoorRequestHandler: door id and state (1 open), as the client sends when a door is clicked. Keep doors are
        /// 7 OOO T CC D: type 7, owner keep, tower number, component, door index.</summary>
        public void DoorRequest(int doorId, bool open)
        {
            var w = new DaocClient.Writer();
            w.Int((uint)doorId); w.Byte((byte)(open ? 1 : 0)); w.Byte(0); w.Short(0);
            _client.Send(0x99, w);
        }

        /// <summary>PlayerRegionChangeRequestHandler: the zone point id (zonejump.csv) of an exit circle, low byte first from 1.126.</summary>
        public void UseExit(int zonePoint)
        {
            var w = new DaocClient.Writer();
            w.Byte((byte)(zonePoint & 0xFF)); w.Byte((byte)(zonePoint >> 8));
            _client.Send(0x90, w);
        }

        /// <summary>HousingPlaceItemHandler: item flag, slot, house, unknown, position, method, rotation, indoor x, indoor y.</summary>
        public void HousePlace(int slot, int house, int position, int method, int x, int y)
        {
            var w = new DaocClient.Writer();
            w.Byte(0); w.Byte((byte)slot); w.Short((ushort)house); w.Byte(0); w.Byte((byte)position);
            w.Byte((byte)method); w.Byte(0); w.Short((ushort)(short)x); w.Short((ushort)(short)y);
            _client.Send(0x0C, w);
        }

        public void Buy(int itemSlot, int count, int menu)
        {
            _client.BuyItem((int)X, (int)Y, itemSlot, count, menu);
        }

        /// <summary>DetailDisplayHandler: ask for a delve. Type 24 spell, 25 style, 26 song, 27 realm ability, 28 ability
        /// (id = tooltip id); 1 an inventory slot.</summary>
        public void Delve(int type, int id) => _client.Detail(type, id);

        /// <summary>KeepComponentInteractHandler: keep id, component id, 0 info / 1 hookpoint list / 2 pick a hookpoint,
        /// hookpoint id.</summary>
        public void KeepInteract(int keep, int component, int action, int hookpoint)
        {
            var w = new DaocClient.Writer();
            w.Short((ushort)keep); w.Short((ushort)component); w.Short((ushort)action); w.Short((ushort)hookpoint);
            _client.Send(0x6F, w);
        }

        /// <summary>PlayerModifyTradeHandler: 0 cancel, 1 set my side (backpack slots and money), 2 accept.</summary>
        public void ModifyTrade(int action, IReadOnlyList<int> slots, long copper)
        {
            var w = new DaocClient.Writer();
            w.Byte((byte)action); w.Byte(0); w.Byte(0); w.Byte(0);
            for (int i = 0; i < 10; i++)
                w.Byte((byte)(i < slots.Count ? slots[i] : 0));
            w.Short(0);
            w.Short((ushort)(copper / 10_000_000_000)); w.Short((ushort)(copper / 10_000_000 % 1000));
            w.Short((ushort)(copper / 10_000 % 1000)); w.Short((ushort)(copper / 100 % 100)); w.Short((ushort)(copper % 100));
            _client.Send(0xEB, w);
        }

        public void AnswerDialog(int response, int choice = -1)
        {
            Dictionary d = LastDialog ?? throw new InvalidOperationException("No dialog is open.");
            int code = (int)d["code"];
            if (code == 0x22)
                // A quest offer window: Accept / Decline go back as a QuestSubscribe answer (DialogResponseHandler,
                // data1 = quest id, data2 = the NPC, data3 0 = subscribe), as the retail client sends them.
                _client.DialogResponse((int)d["data1"], (int)d["data2"], 0, 0x64, response);
            else if (code == 0x21)
                // A quest reward window: Finish with the reward picked by its place in the list (QuestRewardChosenHandler).
                _client.QuestRewardChosen((int)d["data1"], (int)d["data2"], response, choice);
            else
                _client.DialogResponse((int)d["data1"], (int)d["data2"], (int)d["data3"], code, response);
            LastDialog = null;
        }

        public static float Reach => MeleeReach;

        /// <summary>A spot near a living, by where it faces: behind, side (its right) or front, for positional styles.
        /// GameObject.GetHeading: a heading h faces (-sin a, cos a), a = h * 2pi / 4096.</summary>
        public static Vector3 SpotBy(Entity e, string side, float distance)
        {
            double a = e.Heading * Math.PI * 2 / 4096;
            double fx = -Math.Sin(a), fy = Math.Cos(a);
            (double dx, double dy) = side switch
            {
                "behind" => (-fx, -fy),
                "front" => (fx, fy),
                "side" => (fy, -fx),
                _ => throw new ArgumentException("side is behind, side or front"),
            };
            return new Vector3((float)(e.X + dx * distance), (float)(e.Y + dy * distance), (float)e.Z);
        }
    }
}
