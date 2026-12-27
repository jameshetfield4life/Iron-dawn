using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace IronDawn
{
    [Serializable] public class CountrySave
    {
        public string tag; public bool alive; public float pp, stability, warSupport, manpower; public int ideology, capital;
        public string faction, curFocus, leader; public float focusProg;
        public string[] atWar, guarantees, flags, doneFocus, modKeys, cdKeys;
        public float losses; public float[] modVals; public int[] cdVals, pool;
        public int[] lineType, lineFac; public float[] lineProg;
        public int[] buildProv; public bool[] buildMil; public float[] buildProg;
    }
    [Serializable] public class DivSave { public int id, type, prov; public string owner, name; public float strength, org, prog, cooldown; public int[] path; }
    [Serializable] public class ProvSave { public int id, civ, mil; public string owner, controller; }
    [Serializable] public class FactionSave { public string id, name, leader; public string[] members; }
    [Serializable] public class SaveData
    {
        public int version = 3; public bool alternate; public string player; public long dateTicks; public int nextDiv;
        public ArmyGroup[] groups; public CountrySave[] countries; public DivSave[] divs; public ProvSave[] provs; public FactionSave[] factions;
        public string[] fired, scripts, ucKeys; public int[] ucVals;
    }

    public static class SaveSystem
    {
        static string PathFile { get { return Path.Combine(Application.persistentDataPath, "irondawn_save4.json"); } }
        public static bool HasSave() { try { return File.Exists(PathFile); } catch { return false; } }

        public static void Save()
        {
            try
            {
                var s = new SaveData { alternate = !Game.historical, player = Game.playerTag, dateTicks = Game.date.Ticks, nextDiv = Game.nextDivId };
                var cl = new List<CountrySave>();
                foreach (var c in Game.countries)
                {
                    var cs = new CountrySave
                    {
                        tag = c.tag, alive = c.alive, losses = c.losses, pp = c.pp, stability = c.stability, warSupport = c.warSupport, manpower = c.manpower, ideology = (int)c.ideology, capital = c.capital,
                        faction = c.faction, curFocus = c.curFocus, focusProg = c.focusProg,
                        atWar = ToArr(c.atWar), guarantees = ToArr(c.guarantees), flags = ToArr(c.flags), doneFocus = c.doneFocus.ToArray(), pool = c.pool
                    };
                    cs.modKeys = new string[c.mods.Count]; cs.modVals = new float[c.mods.Count]; int i = 0;
                    foreach (var kv in c.mods) { cs.modKeys[i] = kv.Key; cs.modVals[i] = kv.Value; i++; }
                    cs.ideology = (int)c.ideology; cs.leader = c.leader;
                    cs.cdKeys = new string[c.cooldowns.Count]; cs.cdVals = new int[c.cooldowns.Count]; i = 0;
                    foreach (var kv in c.cooldowns) { cs.cdKeys[i] = kv.Key; cs.cdVals[i] = kv.Value; i++; }
                    cs.lineType = new int[c.lines.Count]; cs.lineFac = new int[c.lines.Count]; cs.lineProg = new float[c.lines.Count];
                    for (i = 0; i < c.lines.Count; i++) { cs.lineType[i] = (int)c.lines[i].type; cs.lineFac[i] = c.lines[i].factories; cs.lineProg[i] = c.lines[i].progress; }
                    cs.buildProv = new int[c.build.Count]; cs.buildMil = new bool[c.build.Count]; cs.buildProg = new float[c.build.Count];
                    for (i = 0; i < c.build.Count; i++) { cs.buildProv[i] = c.build[i].prov; cs.buildMil[i] = c.build[i].military; cs.buildProg[i] = c.build[i].progress; }
                    cl.Add(cs);
                }
                s.countries = cl.ToArray();
                s.groups = Game.groups.ToArray();
                var dl = new List<DivSave>();
                foreach (var d in Game.divisions) dl.Add(new DivSave { id = d.id, type = (int)d.type, prov = d.prov, owner = d.owner, name = d.name, strength = d.strength, org = d.org, prog = d.prog, cooldown = d.cooldown, path = d.path.ToArray() });
                s.divs = dl.ToArray();
                var pl = new List<ProvSave>();
                for (int i = 1; i < Game.provs.Length; i++) { var p = Game.provs[i]; pl.Add(new ProvSave { id = p.id, civ = p.civ, mil = p.mil, owner = p.owner, controller = p.controller }); }
                s.provs = pl.ToArray();
                var fl = new List<FactionSave>();
                foreach (var f in Game.factions.Values) fl.Add(new FactionSave { id = f.id, name = f.name, leader = f.leader, members = f.members.ToArray() });
                s.factions = fl.ToArray();
                s.fired = ToArr(Game.firedEvents); s.scripts = ToArr(Game.doneScripts);
                s.ucKeys = new string[Game.unitCounter.Count]; s.ucVals = new int[Game.unitCounter.Count]; int u = 0;
                foreach (var kv in Game.unitCounter) { s.ucKeys[u] = kv.Key; s.ucVals[u] = kv.Value; u++; }
                File.WriteAllText(PathFile, JsonUtility.ToJson(s));
            }
            catch (Exception e) { Debug.LogWarning("Kayit hatasi: " + e.Message); }
        }

        static string[] ToArr(HashSet<string> h) { var a = new string[h.Count]; h.CopyTo(a); return a; }

        public static bool Load()
        {
            try
            {
                if (!File.Exists(PathFile)) return false;
                var s = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFile));
                if (s.version != 3) return false; // eski harita kayitlari uyumsuz
                Game.NewGame(s.player, !s.alternate);
                Game.divisions.Clear();
                Game.date = new DateTime(s.dateTicks); Game.nextDivId = s.nextDiv;
                foreach (var cs in s.countries)
                {
                    var c = Game.C(cs.tag); if (c == null) continue;
                    c.alive = cs.alive; c.losses = cs.losses; c.pp = cs.pp; c.stability = cs.stability; c.warSupport = cs.warSupport; c.manpower = cs.manpower; c.ideology = (Ideology)cs.ideology; c.capital = cs.capital;
                    c.faction = string.IsNullOrEmpty(cs.faction) ? null : cs.faction; c.curFocus = string.IsNullOrEmpty(cs.curFocus) ? null : cs.curFocus; c.focusProg = cs.focusProg;
                    c.atWar = new HashSet<string>(cs.atWar ?? new string[0]); c.guarantees = new HashSet<string>(cs.guarantees ?? new string[0]); c.flags = new HashSet<string>(cs.flags ?? new string[0]);
                    c.doneFocus = new List<string>(cs.doneFocus ?? new string[0]); c.pool = cs.pool != null && cs.pool.Length == 4 ? cs.pool : new int[4];
                    c.mods.Clear(); if (cs.modKeys != null) for (int i = 0; i < cs.modKeys.Length; i++) c.mods[cs.modKeys[i]] = cs.modVals[i];
                    c.cooldowns.Clear(); if (cs.cdKeys != null) for (int i = 0; i < cs.cdKeys.Length; i++) c.cooldowns[cs.cdKeys[i]] = cs.cdVals[i];
                    c.lines.Clear(); if (cs.lineType != null) for (int i = 0; i < cs.lineType.Length; i++) c.lines.Add(new ProductionLine { type = (UnitType)cs.lineType[i], factories = cs.lineFac[i], progress = cs.lineProg[i] });
                    c.build.Clear(); if (cs.buildProv != null) for (int i = 0; i < cs.buildProv.Length; i++) c.build.Add(new Construction { prov = cs.buildProv[i], military = cs.buildMil[i], progress = cs.buildProg[i] });
                    c.ai = c.tag != s.player; if (!string.IsNullOrEmpty(cs.leader)) c.leader = cs.leader;
                    c.flags.Remove("conference");
                }
                foreach (var ps in s.provs) { var p = Game.provs[ps.id]; p.owner = ps.owner; p.controller = ps.controller; p.civ = ps.civ; p.mil = ps.mil; }
                foreach (var ds in s.divs)
                {
                    var d = new Division { id = ds.id, owner = ds.owner, type = (UnitType)ds.type, name = ds.name, strength = ds.strength, org = ds.org, prov = ds.prov, prog = ds.prog, cooldown = ds.cooldown };
                    if (ds.path != null) d.path = new List<int>(ds.path);
                    Game.divisions.Add(d);
                }
                Game.factions.Clear();
                foreach (var fs in s.factions) { var f = new Faction { id = fs.id, name = fs.name, leader = fs.leader }; f.members.AddRange(fs.members); Game.factions[f.id] = f; }
                Game.firedEvents = new HashSet<string>(s.fired ?? new string[0]); Game.doneScripts = new HashSet<string>(s.scripts ?? new string[0]);
                Game.unitCounter.Clear(); if (s.ucKeys != null) for (int i = 0; i < s.ucKeys.Length; i++) Game.unitCounter[s.ucKeys[i]] = s.ucVals[i];
                Game.groups.Clear(); if (s.groups != null) Game.groups.AddRange(s.groups);
                Sim.RecalcFactories();
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Yukleme hatasi: " + e.Message); return false; }
        }
    }
}
