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
        public int[] buildProv; public bool[] buildMil; public float[] buildProg; public int[] buildKind;
        public Template[] templates; public string[] techs, researching, advisors, pacts, access, opKeys; public float[] researchProg; public int[] opVals;
        public int conscription, economy; public bool import; public string overlord;
    }
    [Serializable] public class DivSave { public int id, type, prov; public string owner, name; public float strength, org, prog, cooldown, xp; public int[] path; public int tmpl = -1, mission, para; }
    [Serializable] public class ProvSave { public int id, civ, mil, fort, infra, airbase, port; public float damage; public string owner, controller; }
    [Serializable] public class FactionSave { public string id, name, leader; public string[] members; }
    [Serializable] public class SaveData
    {
        public int version = 3; public bool alternate; public string player; public long dateTicks; public int nextDiv;
        public ArmyGroup[] groups; public CountrySave[] countries; public DivSave[] divs; public ProvSave[] provs; public FactionSave[] factions;
        public string[] fired, scripts, ucKeys; public int[] ucVals;
        public string[] xpKeys, news; public float[] xpVals; public float tension, enemyLosses; public int won, lost, taken;
    }

    public static class SaveSystem
    {
        public const int Slots = 3;              // 0 = otomatik kayit
        static string PathOf(int slot) { return Path.Combine(Application.persistentDataPath, slot == 0 ? "irondawn_save4.json" : "irondawn_slot" + slot + ".json"); }
        public static bool HasSave(int slot) { try { return File.Exists(PathOf(slot)); } catch { return false; } }
        public static bool HasSave() { for (int i = 0; i <= Slots; i++) if (HasSave(i)) return true; return false; }
        public static int Newest()
        {
            int best = 0; DateTime bt = DateTime.MinValue;
            try { for (int i = 0; i <= Slots; i++) if (File.Exists(PathOf(i)) && File.GetLastWriteTime(PathOf(i)) > bt) { bt = File.GetLastWriteTime(PathOf(i)); best = i; } } catch { }
            return best;
        }
        public static string Describe(int slot)
        {
            try
            {
                if (!File.Exists(PathOf(slot))) return "Boş";
                var s = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOf(slot)));
                var d = CountryDefs.Get(s.player);
                return (d != null ? d.name : s.player) + " — " + U.DateStr(new DateTime(s.dateTicks));
            }
            catch { return "Okunamadı"; }
        }

        public static void Save(int slot = 0)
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
                    cs.buildKind = new int[c.build.Count];
                    for (i = 0; i < c.build.Count; i++) cs.buildKind[i] = c.build[i].kind;
                    cs.templates = c.templates.ToArray(); cs.techs = c.techs.ToArray(); cs.researching = c.researching.ToArray(); cs.researchProg = c.researchProg.ToArray();
                    cs.advisors = c.advisors.ToArray(); cs.pacts = ToArr(c.pacts); cs.access = ToArr(c.access); cs.conscription = c.conscription; cs.economy = c.economy; cs.import = c.import; cs.overlord = c.overlord;
                    cs.opKeys = new string[c.opinion.Count]; cs.opVals = new int[c.opinion.Count]; i = 0;
                    foreach (var kv in c.opinion) { cs.opKeys[i] = kv.Key; cs.opVals[i] = kv.Value; i++; }
                    for (i = 0; i < c.build.Count; i++) { cs.buildProv[i] = c.build[i].prov; cs.buildMil[i] = c.build[i].military; cs.buildProg[i] = c.build[i].progress; }
                    cl.Add(cs);
                }
                s.countries = cl.ToArray();
                s.groups = Game.groups.ToArray();
                var dl = new List<DivSave>();
                foreach (var d in Game.divisions) dl.Add(new DivSave { id = d.id, type = (int)d.type, prov = d.prov, owner = d.owner, name = d.name, strength = d.strength, org = d.org, prog = d.prog, cooldown = d.cooldown, path = d.path.ToArray(), xp = d.xp, mission = d.mission, para = d.paraCooldown, tmpl = d.tmpl == null ? -1 : Game.C(d.owner).templates.IndexOf(d.tmpl) });
                s.divs = dl.ToArray();
                var pl = new List<ProvSave>();
                for (int i = 1; i < Game.provs.Length; i++) { var p = Game.provs[i]; pl.Add(new ProvSave { fort = p.fort, infra = p.infra, airbase = p.airbase, port = p.port, damage = p.damage, id = p.id, civ = p.civ, mil = p.mil, owner = p.owner, controller = p.controller }); }
                s.provs = pl.ToArray();
                var fl = new List<FactionSave>();
                foreach (var f in Game.factions.Values) fl.Add(new FactionSave { id = f.id, name = f.name, leader = f.leader, members = f.members.ToArray() });
                s.factions = fl.ToArray();
                s.fired = ToArr(Game.firedEvents); s.scripts = ToArr(Game.doneScripts);
                s.ucKeys = new string[Game.unitCounter.Count]; s.ucVals = new int[Game.unitCounter.Count]; int u = 0;
                foreach (var kv in Game.unitCounter) { s.ucKeys[u] = kv.Key; s.ucVals[u] = kv.Value; u++; }
                s.xpKeys = new string[Game.generalXp.Count]; s.xpVals = new float[Game.generalXp.Count]; u = 0;
                foreach (var kv in Game.generalXp) { s.xpKeys[u] = kv.Key; s.xpVals[u] = kv.Value; u++; }
                s.news = Game.news.ToArray(); s.tension = Game.tension; s.enemyLosses = Game.statEnemyLosses; s.won = Game.statBattlesWon; s.lost = Game.statBattlesLost; s.taken = Game.statProvTaken;
                File.WriteAllText(PathOf(slot), JsonUtility.ToJson(s));
            }
            catch (Exception e) { Debug.LogWarning("Kayit hatasi: " + e.Message); }
        }

        static string[] ToArr(HashSet<string> h) { var a = new string[h.Count]; h.CopyTo(a); return a; }

        public static bool Load(int slot = 0)
        {
            try
            {
                if (!File.Exists(PathOf(slot))) return false;
                var s = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOf(slot)));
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
                    c.build.Clear(); if (cs.buildProv != null) for (int i = 0; i < cs.buildProv.Length; i++) c.build.Add(new Construction { prov = cs.buildProv[i], military = cs.buildMil[i], progress = cs.buildProg[i], kind = cs.buildKind != null && i < cs.buildKind.Length ? cs.buildKind[i] : 0 });
                    if (cs.templates != null && cs.templates.Length > 0) { c.templates = new List<Template>(cs.templates); c.templates.RemoveAll(t => t.bat == null || t.bat.Length != Battalion.Count); if (c.templates.Count < 2) c.templates = Template.Defaults(); }
                    c.techs = new List<string>(cs.techs ?? new string[0]); c.researching = new List<string>(cs.researching ?? new string[0]); c.researchProg = new List<float>(cs.researchProg ?? new float[0]);
                    c.advisors = new List<string>(cs.advisors ?? new string[0]); c.pacts = new HashSet<string>(cs.pacts ?? new string[0]); c.access = new HashSet<string>(cs.access ?? new string[0]);
                    c.conscription = cs.conscription; c.economy = cs.economy; c.import = cs.import; c.overlord = string.IsNullOrEmpty(cs.overlord) ? null : cs.overlord;
                    c.opinion.Clear(); if (cs.opKeys != null) for (int i = 0; i < cs.opKeys.Length; i++) c.opinion[cs.opKeys[i]] = cs.opVals[i];
                    c.ai = c.tag != s.player; if (!string.IsNullOrEmpty(cs.leader)) c.leader = cs.leader;
                    c.flags.Remove("conference");
                }
                foreach (var ps in s.provs) { var p = Game.provs[ps.id]; p.owner = ps.owner; p.controller = ps.controller; p.civ = ps.civ; p.mil = ps.mil; p.fort = ps.fort; p.infra = ps.infra; p.airbase = ps.airbase; p.port = ps.port; p.damage = ps.damage; }
                foreach (var ds in s.divs)
                {
                    var d = new Division { id = ds.id, owner = ds.owner, type = (UnitType)ds.type, name = ds.name, strength = ds.strength, org = ds.org, prov = ds.prov, prog = ds.prog, cooldown = ds.cooldown };
                    d.xp = ds.xp; d.mission = ds.mission; d.paraCooldown = ds.para;
                    var oc = Game.C(ds.owner); if (oc != null && ds.tmpl >= 0 && ds.tmpl < oc.templates.Count) d.tmpl = oc.templates[ds.tmpl];
                    if (ds.path != null) d.path = new List<int>(ds.path);
                    Game.divisions.Add(d);
                }
                Game.factions.Clear();
                foreach (var fs in s.factions) { var f = new Faction { id = fs.id, name = fs.name, leader = fs.leader }; f.members.AddRange(fs.members); Game.factions[f.id] = f; }
                Game.firedEvents = new HashSet<string>(s.fired ?? new string[0]); Game.doneScripts = new HashSet<string>(s.scripts ?? new string[0]);
                Game.unitCounter.Clear(); if (s.ucKeys != null) for (int i = 0; i < s.ucKeys.Length; i++) Game.unitCounter[s.ucKeys[i]] = s.ucVals[i];
                Game.groups.Clear(); if (s.groups != null) Game.groups.AddRange(s.groups);
                Game.generalXp.Clear(); if (s.xpKeys != null) for (int i = 0; i < s.xpKeys.Length; i++) Game.generalXp[s.xpKeys[i]] = s.xpVals[i];
                Game.news.Clear(); if (s.news != null) Game.news.AddRange(s.news); Game.tension = s.tension; Game.statEnemyLosses = s.enemyLosses; Game.statBattlesWon = s.won; Game.statBattlesLost = s.lost; Game.statProvTaken = s.taken;
                Sim.RecalcFactories();
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Yukleme hatasi: " + e.Message); return false; }
        }
    }
}
