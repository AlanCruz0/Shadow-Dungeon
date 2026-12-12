using System.Collections.Generic;
using UnityEngine;

namespace ShadowDungeon.SprintDaniel
{
    /// <summary>Persistent two-deck score, independent volume controls and polyphonic sound effects.</summary>
    public sealed class CampaignAudio : MonoBehaviour
    {
        public static CampaignAudio Instance { get; private set; }
        const string MusicPreference="SprintDaniel.Audio.Music";
        const string SfxPreference="SprintDaniel.Audio.Sfx";
        const int VoiceCount=16;
        CampaignAssets assets;
        AudioClip battleTheme, finalTheme, furyTheme;
        readonly AudioSource[] decks=new AudioSource[2];
        readonly AudioSource[] voices=new AudioSource[VoiceCount];
        readonly Dictionary<string,int> cueCounts=new Dictionary<string,int>();
        readonly Dictionary<string,int> lastVariants=new Dictionary<string,int>();
        int currentDeck,voice;
        float fade=1,fadeDuration=1,duck=1;
        public string CurrentMusic { get; private set; }
        public float MusicVolume { get; private set; }
        public float SfxVolume { get; private set; }
        public bool MusicPlaying { get { return decks[currentDeck]!=null&&decks[currentDeck].isPlaying; } }
        public int Count(string cue) { int value; return cueCounts.TryGetValue(cue,out value)?value:0; }

        public static CampaignAudio Ensure(CampaignAssets data)
        {
            if(Instance==null)
            {
                var root=new GameObject("Música y efectos",typeof(CampaignAudio));
                Instance=root.GetComponent<CampaignAudio>(); DontDestroyOnLoad(root);
                Instance.Initialize(data);
            }
            else Instance.assets=data;
            return Instance;
        }
        void Initialize(CampaignAssets data)
        {
            assets=data;
            MusicVolume=Mathf.Clamp01(PlayerPrefs.GetFloat(MusicPreference,.38f));
            SfxVolume=Mathf.Clamp01(PlayerPrefs.GetFloat(SfxPreference,.75f));
            for(int i=0;i<decks.Length;i++)
            {
                decks[i]=gameObject.AddComponent<AudioSource>();
                decks[i].playOnAwake=false; decks[i].loop=true; decks[i].volume=0;
                decks[i].priority=32; decks[i].spatialBlend=0;
            }
            for(int i=0;i<voices.Length;i++)
            {
                voices[i]=gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake=false; voices[i].spatialBlend=0; voices[i].priority=80;
            }
        }
        public void SetMusic(string theme,float seconds=1.2f)
        {
            if(theme==CurrentMusic)
            {
                if(!decks[currentDeck].isPlaying) decks[currentDeck].Play();
                return;
            }
            if(theme=="grieg" && battleTheme==null) battleTheme=MountainKing.Render();
            if(theme=="boss" && finalTheme==null) finalTheme=Fifth.Render(false);
            if(theme=="boss_enraged" && furyTheme==null) furyTheme=Fifth.Render(true);
            var clip=theme switch {
                "grieg"=>battleTheme, "boss"=>finalTheme, "boss_enraged"=>furyTheme, _=>assets.Music(theme)
            }; if(clip==null) return;
            bool align=CurrentMusic=="boss"&&theme=="boss_enraged";
            float cursor=align && decks[currentDeck].isPlaying?decks[currentDeck].time:0;
            currentDeck=1-currentDeck;
            decks[currentDeck].Stop(); decks[currentDeck].clip=clip;
            decks[currentDeck].pitch=theme=="grieg"?1.16f:theme=="boss_enraged"?1.19f:1;
            if(align) decks[currentDeck].time=Mathf.Repeat(cursor,clip.length);
            decks[currentDeck].volume=0; decks[currentDeck].Play();
            fade=0; fadeDuration=Mathf.Max(.05f,seconds); CurrentMusic=theme;
        }
        public bool Play(string cue)
        {
            var alternatives=new List<AudioClip>();
            for(int i=1;i<=3;i++)
            {
                var variant=assets.Sound(cue+"_"+i);
                if(variant!=null) alternatives.Add(variant);
            }
            AudioClip clip;
            if(alternatives.Count>0)
            {
                int previous; lastVariants.TryGetValue(cue,out previous);
                int chosen=Random.Range(0,alternatives.Count);
                if(alternatives.Count>1&&chosen==previous) chosen=(chosen+1)%alternatives.Count;
                lastVariants[cue]=chosen; clip=alternatives[chosen];
            }
            else clip=assets.Sound(cue);
            if(clip==null) return false;
            var source=voices[voice++%VoiceCount];
            source.Stop(); source.clip=clip; source.volume=SfxVolume*.8f;
            source.pitch=cue.StartsWith("runa")||cue=="victoria"?1:Random.Range(.97f,1.04f);
            source.Play();
            cueCounts[cue]=Count(cue)+1;
            return true;
        }
        public void SetVolumes(float music,float sfx)
        {
            MusicVolume=Mathf.Clamp01(music); SfxVolume=Mathf.Clamp01(sfx);
            if(!CampaignState.SuppressCheckpointWrites)
            {
                PlayerPrefs.SetFloat(MusicPreference,MusicVolume);
                PlayerPrefs.SetFloat(SfxPreference,SfxVolume); PlayerPrefs.Save();
            }
            foreach(var source in voices) source.volume=SfxVolume*.8f;
        }
        void Update()
        {
            var game=DungeonGame.Current;
            bool quiet=game!=null&&(game.Status==CampaignStatus.Paused||game.Status==CampaignStatus.Defeated);
            duck=Mathf.MoveTowards(duck,quiet?.35f:1,Time.unscaledDeltaTime*2);
            fade=Mathf.Min(1,fade+Time.unscaledDeltaTime/fadeDuration);
            // Equal-power fades keep the score audible while rooms and scenes change.
            decks[currentDeck].volume=MusicVolume*duck*Mathf.Sin(fade*Mathf.PI*.5f);
            decks[1-currentDeck].volume=MusicVolume*duck*Mathf.Cos(fade*Mathf.PI*.5f);
            if(fade>=1&&decks[1-currentDeck].isPlaying) decks[1-currentDeck].Stop();
            if(game!=null&&game.CanPlay&&game.Boss!=null&&game.Boss.Active&&!game.Boss.Dead&&game.Boss.Enraged)
                SetMusic("boss_enraged",.8f);
        }
        void OnDestroy() { if(Instance==this) Instance=null; }
    }
}
