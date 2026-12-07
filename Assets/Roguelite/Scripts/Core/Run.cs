using System.Collections.Generic;
using UnityEngine;

namespace Rogue
{
    /// <summary>Kalıcı (koşular arası) ilerleme. PlayerPrefs'te saklanır.</summary>
    public static class Meta
    {
        const string P = "rogue_";

        public class Upgrade
        {
            public string id, name, desc;
            public int[] costs;
            public int Level => PlayerPrefs.GetInt(P + "up_" + id, 0);
            public bool Maxed => Level >= costs.Length;
            public int NextCost => Maxed ? 0 : costs[Level];
        }

        public static readonly List<Upgrade> Upgrades = new List<Upgrade>
        {
            new Upgrade { id = "flask", name = "Derin Matara", desc = "+1 iksir hakkı", costs = new[] { 20, 50 } },
            new Upgrade { id = "vitality", name = "Kadim Yürek", desc = "+15 maksimum can", costs = new[] { 15, 35, 70 } },
            new Upgrade { id = "gold", name = "Hazine Kesesi", desc = "Koşuya +75 altınla başla", costs = new[] { 20, 45 } },
            new Upgrade { id = "rally", name = "Kan Hırsı", desc = "Geri kazanım (rally) oranı +%15", costs = new[] { 25 } },
        };

        public static int Level(string upgradeId)
        {
            var u = Upgrades.Find(x => x.id == upgradeId);
            return u != null ? u.Level : 0;
        }

        public static void BuyUpgrade(Upgrade u)
        {
            PlayerPrefs.SetInt(P + "up_" + u.id, u.Level + 1);
            PlayerPrefs.Save();
        }

        public static bool IsUnlocked(string weaponId) => PlayerPrefs.GetInt(P + "unlock_" + weaponId, 0) == 1;
        public static void Unlock(string weaponId) { PlayerPrefs.SetInt(P + "unlock_" + weaponId, 1); PlayerPrefs.Save(); }

        public static int Runs { get => PlayerPrefs.GetInt(P + "runs", 0); set => PlayerPrefs.SetInt(P + "runs", value); }
        public static int Wins { get => PlayerPrefs.GetInt(P + "wins", 0); set => PlayerPrefs.SetInt(P + "wins", value); }
        public static int MaxDifficulty { get => PlayerPrefs.GetInt(P + "maxdiff", 0); set => PlayerPrefs.SetInt(P + "maxdiff", value); }
        public static int BestBiome { get => PlayerPrefs.GetInt(P + "bestbiome", 0); set => PlayerPrefs.SetInt(P + "bestbiome", value); }

        public static void ResetAll()
        {
            foreach (var u in Upgrades) PlayerPrefs.DeleteKey(P + "up_" + u.id);
            foreach (var w in WeaponLibrary.All) PlayerPrefs.DeleteKey(P + "unlock_" + w.id);
            PlayerPrefs.DeleteKey(P + "runs"); PlayerPrefs.DeleteKey(P + "wins");
            PlayerPrefs.DeleteKey(P + "maxdiff"); PlayerPrefs.DeleteKey(P + "bestbiome");
            PlayerPrefs.Save();
        }
    }

    /// <summary>Tek bir koşunun (run) durumu. Ölünce sıfırlanır.</summary>
    public class RunState
    {
        public int biome;            // 0..n, Geçit'ler arada
        public int difficulty;       // lanet/zorluk seviyesi
        public int gold;
        public int ruh;              // sadece Geçit'te harcanır, ölünce kaybolur
        public int[] stats = new int[3];
        public ItemInstance[] weapons = new ItemInstance[2];
        public ItemInstance[] skills = new ItemInstance[2];
        public int flaskMax = 2;
        public int flask = 2;
        public int kills;
        public int damageTakenThisBiome;
        public float startTime;
        public bool won;
        public int seed;
        public int[] route = { -1, -1, -1 };   // her bölge sırası için seçilen biyom (Geçit kapısında)

        public int StatTotal => stats[0] + stats[1] + stats[2];

        public float MaxHp => 100f + 12f * StatTotal + 15f * stats[(int)StatColor.Dayaniklilik] + 15f * Meta.Level("vitality");

        public float StatMult(StatColor c) => 1f + 0.15f * stats[(int)c];

        public float EnemyHpMult => (1f + 0.55f * biome) * (1f + 0.6f * difficulty);
        public float EnemyDmgMult => (1f + 0.3f * biome) * (1f + 0.45f * difficulty);
        public int LootTier => Mathf.Clamp(biome / 1 + difficulty, 0, 5);

        public static RunState New(int difficulty)
        {
            var r = new RunState
            {
                difficulty = difficulty,
                flaskMax = 2 + Meta.Level("flask"),
                gold = 75 * Meta.Level("gold"),
                startTime = Time.time,
                seed = Random.Range(0, int.MaxValue)
            };
            r.flask = r.flaskMax;
            r.weapons[0] = new ItemInstance(WeaponLibrary.Get("sword"), 0);
            return r;
        }
    }
}
