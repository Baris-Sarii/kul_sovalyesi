using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Rogue
{
    [Serializable]
    public class CharacterArt
    {
        public string id;
        public GameObject prefab;
        public RuntimeAnimatorController controller;
    }

    /// <summary>
    /// Oyunun ihtiyaç duyduğu tüm asset referansları. Editor/RogueSetup tarafından otomatik doldurulur
    /// (Roguelite > Kurulumu Çalıştır) ve Resources/RogueAssets.asset olarak kaydedilir.
    /// </summary>
    [CreateAssetMenu(menuName = "Roguelite/Game Assets")]
    public class GameAssets : ScriptableObject
    {
        static GameAssets instance;
        public static GameAssets I
        {
            get
            {
                if (instance == null) instance = Resources.Load<GameAssets>("RogueAssets");
                return instance;
            }
        }

        [Header("Karakterler")]
        public List<CharacterArt> characters = new List<CharacterArt>();

        [Header("Tile'lar (9'lu dilim: TL,T,TR,L,C,R,BL,B,BR)")]
        public TileBase[] groundTiles = new TileBase[9];
        public TileBase[] oneWayTiles = new TileBase[3];

        [Header("Sprite'lar")]
        public List<Sprite> sprites = new List<Sprite>();
        public List<string> extraKeys = new List<string>();
        public List<Sprite> extraSprites = new List<Sprite>();
        public Sprite coinSprite;
        public Sprite heartSprite;

        [Header("Sesler")]
        public List<AudioClip> sounds = new List<AudioClip>();
        public List<AudioClip> music = new List<AudioClip>();

        [Header("Efektler")]
        public GameObject bloodEffect;
        public GameObject enemyBloodEffect;
        public GameObject coinEffect;
        public Material flashMaterial;

        Dictionary<string, Sprite> spriteMap;
        Dictionary<string, AudioClip> soundMap;
        Dictionary<string, CharacterArt> charMap;

        public Sprite Sprite(string key)
        {
            if (spriteMap == null)
            {
                spriteMap = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
                foreach (var s in sprites)
                {
                    if (s == null) continue;
                    string n = s.name.Replace("TX Village Props - ", "").Replace("TX Village Props ", "");
                    spriteMap[n] = s;
                    spriteMap[s.name] = s;
                }
                for (int i = 0; i < extraKeys.Count && i < extraSprites.Count; i++)
                    if (extraSprites[i] != null) spriteMap[extraKeys[i]] = extraSprites[i];
            }
            spriteMap.TryGetValue(key, out var sp);
            return sp;
        }

        public AudioClip Sound(string key)
        {
            if (soundMap == null)
            {
                soundMap = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
                foreach (var c in sounds) if (c != null) soundMap[c.name] = c;
                foreach (var c in music) if (c != null) soundMap[c.name] = c;
            }
            soundMap.TryGetValue(key, out var clip);
            return clip;
        }

        public CharacterArt Character(string id)
        {
            if (charMap == null)
            {
                charMap = new Dictionary<string, CharacterArt>(StringComparer.OrdinalIgnoreCase);
                foreach (var c in characters) if (c != null && c.prefab != null) charMap[c.id] = c;
            }
            charMap.TryGetValue(id, out var art);
            return art;
        }
    }
}
