using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ShadowDungeon.SprintDaniel
{
    [CreateAssetMenu(menuName = "Shadow Dungeon/Recursos de campaña")]
    public sealed class CampaignAssets : ScriptableObject
    {
        [Serializable] public class SpriteEntry { public string name; public Sprite sprite; }
        [Serializable] public class AnimationEntry { public string name; public RuntimeAnimatorController controller; }
        [Serializable] public class SoundEntry { public string name; public AudioClip clip; }
        public SpriteEntry[] sprites;
        public AnimationEntry[] animations;
        public SoundEntry[] sounds;
        public SoundEntry[] music;
        public TileBase floorDirt, floorMetal, floorRed, wall;
        public Material spriteMaterial, particleMaterial;
        public Font font;
        public Sprite[] impactFrames;
        Dictionary<string, Sprite> spriteLookup;

        public Sprite Sprite(string name)
        {
            if (spriteLookup == null)
            {
                spriteLookup = new Dictionary<string, Sprite>();
                foreach (var entry in sprites) if (entry.sprite != null) spriteLookup[entry.name] = entry.sprite;
            }
            Sprite result;
            return spriteLookup.TryGetValue(name, out result) ? result : null;
        }
        public RuntimeAnimatorController Animation(string name)
        {
            foreach (var entry in animations) if (entry.name == name) return entry.controller;
            return null;
        }
        public AudioClip Sound(string name)
        {
            foreach (var entry in sounds) if (entry.name == name) return entry.clip;
            return null;
        }
        public AudioClip Music(string name)
        {
            if(music!=null) foreach(var entry in music) if(entry.name==name) return entry.clip;
            return null;
        }
    }
}
