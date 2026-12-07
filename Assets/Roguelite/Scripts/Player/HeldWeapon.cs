using UnityEngine;

namespace Rogue
{
    /// <summary>
    /// Oyuncunun elindeki silah görselini, o an kullanılan silaha göre değiştirir.
    /// Animasyonlar "sword" parçasını hareket ettirdiği için bu parça yuva olarak kalır; görsel onun
    /// altındaki bir çocuğa çizilir. Her silahın el pozu, ait olduğu orijinal karakter prefabından alınmıştır
    /// (ön kola göre konum + açı) ve kılıç yuvasına göre çevrilir.
    /// </summary>
    public class HeldWeapon : MonoBehaviour
    {
        // Knight prefabında kılıcın ön kola göre pozu
        static readonly Vector2 SwordPos = new Vector2(0.03f, -0.669f);
        static readonly Quaternion SwordRot = new Quaternion(0, 0, 0.9021806f, 0.4313586f);

        struct Pose { public string sprite; public Vector2 pos; public Quaternion rot; public float scale; }

        static Pose For(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Daggers:   return new Pose { sprite = "Thief/dagger",  pos = new Vector2(0.002f, -0.676f), rot = new Quaternion(0, 0, 0.86602545f, 0.5f), scale = 1f };
                case WeaponKind.Spear:     return new Pose { sprite = "army/spear", pos = SwordPos, rot = SwordRot, scale = 1f };
                case WeaponKind.Hammer:    return new Pose { sprite = "army/mace",     pos = SwordPos, rot = SwordRot, scale = 1.25f };
                case WeaponKind.Bow:       return new Pose { sprite = "Peasant/bow",   pos = new Vector2(0.03f, -0.64f), rot = new Quaternion(0, 0, 0.5310437f, 0.8473445f), scale = 1f };
                case WeaponKind.FireStaff: return new Pose { sprite = "Priest/weapon", pos = new Vector2(0.028f, -0.673f), rot = new Quaternion(0, 0, 0.9998028f, 0.019859362f), scale = 1f };
                default:                   return new Pose { sprite = "Knight/sword",  pos = SwordPos, rot = SwordRot, scale = 1f };
            }
        }

        CharacterAnim anim;
        SpriteRenderer socket;   // orijinal kılıç (yuva)
        SpriteRenderer visual;   // gösterilen silah
        WeaponDef shown;

        public static HeldWeapon Attach(CharacterAnim anim)
        {
            var t = anim.FindPart("sword");
            if (t == null) return null;
            var hw = anim.gameObject.AddComponent<HeldWeapon>();
            hw.anim = anim;
            hw.socket = t.GetComponent<SpriteRenderer>();
            var go = new GameObject("HeldVisual");
            go.transform.SetParent(t, false);
            hw.visual = go.AddComponent<SpriteRenderer>();
            if (hw.socket != null)
            {
                hw.visual.sortingLayerID = hw.socket.sortingLayerID;
                hw.visual.sortingOrder = hw.socket.sortingOrder;
                hw.visual.sharedMaterial = hw.socket.sharedMaterial;
                hw.socket.enabled = false; // yuva görünmez; görsel çocuğa çizilir
            }
            anim.RefreshRenderers();
            return hw;
        }

        /// <summary>Verilen silahı ele alır. Kalkan/yetenek ise eldeki silah değişmez.</summary>
        public void Show(WeaponDef def)
        {
            if (def != null && (def.isSkill || def.kind == WeaponKind.Shield)) return;
            shown = def;
            if (def == null) { visual.enabled = false; return; }
            var p = For(def.kind);
            var spr = GameAssets.I != null ? GameAssets.I.Sprite(p.sprite) : null;
            if (spr == null && socket != null) spr = socket.sprite;
            visual.sprite = spr;
            visual.enabled = spr != null;
            // Hedef pozu kılıç yuvasının yerel uzayına çevir
            var inv = Quaternion.Inverse(SwordRot);
            visual.transform.localRotation = inv * p.rot;
            visual.transform.localPosition = inv * (Vector3)(p.pos - SwordPos);
            visual.transform.localScale = Vector3.one * p.scale;
        }

        public WeaponDef Shown => shown;

        /// <summary>Ekipman değişince: gösterilen silah artık takılı değilse uygun olanı seç.</summary>
        public void Sync(ItemInstance[] weapons)
        {
            bool stillEquipped = false;
            foreach (var w in weapons) if (w != null && w.def == shown) stillEquipped = true;
            if (stillEquipped && shown != null) return;
            WeaponDef pick = null;
            foreach (var w in weapons)
                if (w != null && w.def.kind != WeaponKind.Shield) { pick = w.def; break; }
            shown = null;
            if (pick == null) { visual.enabled = false; return; }
            Show(pick);
        }
    }
}
