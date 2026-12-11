using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ShadowDungeon.SprintDaniel
{
    public sealed class CampaignUI : MonoBehaviour
    {
        DungeonGame game;
        Transform canvas;
        GameObject modal,fullMap,toastPanel,bossPanel,promptPanel,intentPanel;
        Text prompt,toast,room,objective,counters,dodge,bossIntent,bossName;
        public string ObjectiveText { get { return objective!=null?objective.text:""; } }
        Image[] hearts;
        Image bossFill,fade;
        RawImage smallMap;
        Texture2D mapTexture;
        bool[,] visited;
        float toastUntil,mapAt;
        readonly Color gold=new Color(.94f,.73f,.38f);
        readonly Color ivory=new Color(.94f,.92f,.87f);
        public bool DialogOpen { get { return modal!=null||(fullMap!=null&&fullMap.activeSelf); } }
        public bool MapOpen { get { return fullMap!=null&&fullMap.activeSelf; } }
        public void Initialize(DungeonGame owner)
        {
            game=owner;
            var obj=new GameObject("Interfaz de campaña",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var c=obj.GetComponent<Canvas>(); c.renderMode=RenderMode.ScreenSpaceOverlay; c.sortingOrder=100;
            var scale=obj.GetComponent<CanvasScaler>(); scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(1280,720); scale.matchWidthOrHeight=.5f; canvas=obj.transform;
            var events=new GameObject("Eventos de interfaz",typeof(EventSystem),typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        RectTransform Region(string title,Transform parent,float x,float y,float w,float h)
        {
            var obj=new GameObject(title,typeof(RectTransform)); obj.transform.SetParent(parent,false);
            var r=obj.GetComponent<RectTransform>(); r.anchorMin=new Vector2(x,y); r.anchorMax=new Vector2(x+w,y+h);
            r.offsetMin=Vector2.zero; r.offsetMax=Vector2.zero; return r;
        }
        Image Panel(Transform parent,string title,float x,float y,float w,float h,Color color)
        {
            var r=Region(title,parent,x,y,w,h); var img=r.gameObject.AddComponent<Image>();
            img.color=color; return img;
        }
        Text Label(Transform parent,string content,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var r=Region("Texto",parent,x,y,w,h); var t=r.gameObject.AddComponent<Text>();
            t.font=game.assets.font; t.text=content; t.fontSize=size; t.color=color; t.alignment=align;
            t.raycastTarget=false; t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Truncate;
            t.resizeTextForBestFit=true; t.resizeTextMinSize=Mathf.Min(11,size); t.resizeTextMaxSize=size;
            return t;
        }
        Button ButtonAt(Transform parent,string text,float x,float y,float w,float h,Action action)
        {
            var image=Panel(parent,text,x,y,w,h,new Color(.13f,.12f,.20f,.97f));
            Panel(image.transform,"Borde",0,.96f,1,.04f,gold).raycastTarget=false;
            var button=image.gameObject.AddComponent<Button>();
            button.targetGraphic=image;
            var colors=button.colors; colors.normalColor=Color.white; colors.highlightedColor=new Color(1,.8f,.5f);
            colors.selectedColor=new Color(1,.85f,.6f); colors.pressedColor=new Color(.65f,.55f,.8f); button.colors=colors;
            var navigation=button.navigation; navigation.mode=Navigation.Mode.Automatic; button.navigation=navigation;
            Label(image.transform,text,.04f,.05f,.92f,.9f,21,ivory,TextAnchor.MiddleCenter);
            button.onClick.AddListener(()=>{ game.Sound("ui_confirm"); action(); });
            return button;
        }
        Texture2D cover;
        RectTransform[] jewels;
        RectTransform[] embers;
        Text potion;
        float potionUntil;
        void Wordmark(string word,float y,int size,Color face,Color edge)
        {
            for(int layer=2;layer>=0;layer--)
            {
                var label=Label(canvas,word,.016f,y-layer*.0055f,.453f,.185f,size,
                    layer==0?face:layer==1?edge:new Color(.02f,.02f,.07f),TextAnchor.MiddleCenter);
                label.verticalOverflow=VerticalWrapMode.Overflow;
            }
        }
        Button MenuChoice(string word,float y,string icon,Action action,bool primary=false)
        {
            var button=ButtonAt(canvas,word,.099f,y,.287f,.071f,action);
            var root=button.transform;
            var bg=button.targetGraphic;
            bg.color=Color.white;
            var style=button.colors;
            style.normalColor=primary?new Color(.59f,.19f,.23f):new Color(.15f,.13f,.25f);
            style.highlightedColor=new Color(.62f,.28f,.32f);
            style.selectedColor=new Color(.72f,.25f,.22f);
            style.pressedColor=new Color(.46f,.14f,.2f);
            style.disabledColor=new Color(.08f,.07f,.15f);
            button.colors=style;
            var emblem=Panel(root,"Emblema",.048f,.16f,.09f,.68f,Color.white);
            emblem.sprite=game.assets.Sprite(icon);
            emblem.preserveAspect=true;
            emblem.raycastTarget=false;
            Panel(root,"Base",0,0,1,.03f,new Color(.56f,.35f,.33f));
            var diamond=Panel(root,"Rombo",.929f,.426f,.021f,.15f,gold);
            diamond.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            return button;
        }
        public void BuildMenu()
        {
            cover=TitleScene.Draw();
            var art=Region("Cámara del templo",canvas,0,0,1,1).gameObject.AddComponent<RawImage>();
            art.texture=cover; art.raycastTarget=false;
            var hero=Panel(canvas,"Meraz",.627f,.128f,.216f,.425f,Color.white);
            hero.sprite=MerazArt.Portrait; hero.preserveAspect=true;
            embers=new RectTransform[14];
            for(int i=0;i<embers.Length;i++)
            {
                float x=(i%2==0?.568f:.895f)+.009f*Mathf.Sin(i);
                float size=i%3==0?.003f:.0016f;
                var ember=Panel(canvas,"Brasa",x,0,size,size*1.78f,i%2==0?gold:ivory);
                ember.raycastTarget=false;
                embers[i]=ember.rectTransform;
            }
            jewels=new RectTransform[3];
            for(int i=0;i<3;i++)
            {
                var gem=Panel(canvas,"Cristal",.1875f+.041f*i,i==1?.905f:.895f,.028f,.052f,Color.white);
                gem.sprite=game.assets.Sprite("Item_Dimond"); gem.preserveAspect=true;
                jewels[i]=gem.rectTransform;
            }
            Wordmark("SHADOW",.725f,101,new Color(1,.97f,.85f),new Color(.53f,.31f,.42f));
            Wordmark("DUNGEONS",.603f,94,new Color(1,.73f,.29f),new Color(.67f,.24f,.12f));
            Panel(canvas,"Filete",.065f,.588f,.061f,.003f,gold);
            Panel(canvas,"Filete",.359f,.588f,.061f,.003f,gold);
            Label(canvas,"EL ÚLTIMO JURAMENTO",.127f,.555f,.231f,.07f,22,ivory,TextAnchor.MiddleCenter);
            var first=MenuChoice("NUEVA AVENTURA",.418f,"Item_Sword",game.NewRun,true);
            var resume=MenuChoice("CONTINUAR",.326f,"Item_Map",game.ContinueRun);
            resume.interactable=CampaignState.HasCheckpoint;
            if(!resume.interactable) resume.GetComponentInChildren<Text>().color=Color.gray;
            MenuChoice("TUTORIAL",.234f,"Item_Book_Blue",game.Tutorial);
            Action[] links={ShowAudioSettings,ShowCredits,()=>Application.Quit()};
            string[] labels={"SONIDO","CRÉDITOS","SALIR"};
            for(int i=0;i<3;i++)
            {
                var link=ButtonAt(canvas,labels[i],.066f+.12f*i,.091f,.113f,.061f,links[i]);
                link.transform.GetChild(0).gameObject.SetActive(false);
                link.GetComponentInChildren<Text>().fontSize=17;
            }
            EventSystem.current.SetSelectedGameObject(first.gameObject);
            CreateFade();
        }
        void OnDestroy()
        {
            if(cover!=null) Destroy(cover);
            if(mapTexture!=null) Destroy(mapTexture);
        }
        public void BuildHUD()
        {
            Panel(canvas,"Cabecera",0,.875f,1,.125f,new Color(.025f,.025f,.055f,.94f)).raycastTarget=false;
            Panel(canvas,"Filete",.02f,.878f,.96f,.002f,new Color(gold.r,gold.g,gold.b,.45f)).raycastTarget=false;
            Label(canvas,"MERAZ",.025f,.955f,.18f,.03f,14,gold);
            potion=Label(Frame(canvas,"Poción",.016f,.81f,.36f,.052f).transform,"",.02f,0,.96f,1,15,Color.cyan,TextAnchor.MiddleCenter);
            potion.transform.parent.gameObject.SetActive(false);
            hearts=new Image[6];
            for(int i=0;i<hearts.Length;i++)
            {
                hearts[i]=Panel(canvas,"Vida "+i,.025f+i*.027f,.918f,.023f,.032f,Color.white);
                hearts[i].sprite=game.assets.Sprite("Item_Heart"); hearts[i].preserveAspect=true; hearts[i].raycastTarget=false;
            }
            counters=Label(canvas,"",.025f,.885f,.26f,.028f,15,ivory);
            room=Label(canvas,game.Design.Title,.30f,.935f,.45f,.05f,25,gold,TextAnchor.MiddleCenter);
            objective=Label(canvas,game.Design.Objective,.28f,.89f,.5f,.043f,15,ivory,TextAnchor.MiddleCenter);
            var footer=Frame(canvas,"Controles",.015f,.01f,.97f,.042f);
            dodge=Label(footer.transform,"",.014f,0,.50f,1,13,ivory);
            Label(footer.transform,"ESC · pausa",.80f,0,.185f,1,13,ivory,TextAnchor.MiddleRight);
            promptPanel=Frame(canvas,"Instrucción contextual",.22f,.061f,.56f,.061f).gameObject;
            prompt=Label(promptPanel.transform,"",.025f,.06f,.95f,.88f,20,gold,TextAnchor.MiddleCenter);
            promptPanel.SetActive(false);
            toastPanel=Panel(canvas,"Mensaje",.16f,.13f,.68f,.15f,new Color(.035f,.035f,.065f,.94f)).gameObject;
            toast=Label(toastPanel.transform,"",.04f,.08f,.92f,.84f,20,ivory,TextAnchor.MiddleCenter); toastPanel.SetActive(false);
            bossPanel=Panel(canvas,"El Custodio",.28f,.785f,.44f,.082f,new Color(.045f,.025f,.055f,.92f)).gameObject;
            bossName=Label(bossPanel.transform,"EL CUSTODIO",.03f,.56f,.94f,.38f,17,gold,TextAnchor.MiddleCenter);
            var track=Panel(bossPanel.transform,"Vida del Custodio",.035f,.12f,.93f,.29f,new Color(.15f,.12f,.2f));
            bossFill=Panel(track.transform,"Relleno",0,0,1,1,new Color(.74f,.25f,.42f));
            intentPanel=Frame(canvas,"Aviso de ataque",.20f,.716f,.60f,.057f).gameObject;
            bossIntent=Label(intentPanel.transform,"",.025f,.05f,.95f,.90f,17,new Color(1,.82f,.70f),TextAnchor.MiddleCenter);
            intentPanel.SetActive(false);
            bossPanel.SetActive(false);
            mapTexture=new Texture2D(game.Design.Width,game.Design.Height,TextureFormat.RGBA32,false);
            mapTexture.filterMode=FilterMode.Point; visited=new bool[game.Design.Width,game.Design.Height];
            var mini=Region("Mapa",canvas,.86f,.705f,.12f,.16f); smallMap=mini.gameObject.AddComponent<RawImage>(); smallMap.texture=mapTexture; smallMap.raycastTarget=false;
            var mapCaption=Frame(canvas,"Leyenda del minimapa",.85f,.675f,.14f,.028f);
            Label(mapCaption.transform,"TAB · mapa",0,0,1,1,12,gold,TextAnchor.MiddleCenter);
            fullMap=Panel(canvas,"Mapa de la zona",.18f,.09f,.64f,.77f,new Color(.025f,.025f,.055f,.98f)).gameObject;
            Label(fullMap.transform,game.Design.Title,.08f,.9f,.84f,.07f,27,gold,TextAnchor.MiddleCenter);
            var large=Region("Recorrido descubierto",fullMap.transform,.36f,.12f,.28f,.74f).gameObject.AddComponent<RawImage>(); large.texture=mapTexture;
            Label(fullMap.transform,"Dorado: Meraz   ·   Cian: cristal   ·   Rojo: sello cerrado\nTAB / ESC para volver",.05f,.015f,.9f,.095f,15,ivory,TextAnchor.MiddleCenter);
            fullMap.SetActive(false); CreateFade();
        }
        void Update()
        {
            if(jewels!=null)
            {
                for(int i=0;i<embers.Length;i++)
                {
                    float t=Mathf.Repeat(Time.unscaledTime*(.075f+.013f*(i%5))+i*.237f,1);
                    float x=(i%2==0?.568f:.895f)+.009f*Mathf.Sin(i)+.012f*Mathf.Sin(t*6+i);
                    var p=embers[i];
                    var size=p.anchorMax-p.anchorMin;
                    p.anchorMin=new Vector2(x,.50f+t*.24f);
                    p.anchorMax=p.anchorMin+size;
                    p.GetComponent<Image>().canvasRenderer.SetAlpha(.8f*Mathf.Sin(t*Mathf.PI));
                }
                for(int i=0;i<3;i++) jewels[i].anchoredPosition=Vector2.up*(3*Mathf.Sin(Time.unscaledTime*2+i));
                return;
            }
            if(game==null||game.Player==null||hearts==null) return;
            if(potion!=null && Time.time>potionUntil) potion.transform.parent.gameObject.SetActive(false);
            for(int i=0;i<hearts.Length;i++) hearts[i].color=i<game.Player.Health?Color.white:new Color(.25f,.2f,.3f);
            counters.text="LLAVES "+game.Player.Keys+"     CRISTALES "+CampaignState.CrystalCount+" / 3"+(game.Player.Shielded?"   ESCUDO":"");
            dodge.text=(game.Player.DodgeCooldown>0?"ESQUIVA · recuperando":"SHIFT · esquiva lista") + (game.Player.Bow.Cooldown>0?"    /    ARCO · recargando":"    /    CLIC DERECHO · arco");
            if(game.Boss!=null&&game.Boss.Active)
            {
                bossFill.rectTransform.anchorMax=new Vector2((float)game.Boss.Health/game.Boss.MaxHealth,1);
                bossFill.rectTransform.offsetMax=Vector2.zero;
                bossName.text="EL CUSTODIO · FASE "+game.Boss.Phase+(game.Boss.Guarded?" · ARMADURA":"");
            }
            string current=game.Design.Subtitle;
            var cell=Vector2Int.FloorToInt(game.Player.transform.position);
            foreach(var r in game.Design.Rooms) if(r.Bounds.Contains(cell)) current=r.Name;
            room.text=game.Training?"TUTORIAL   ·   "+current:(game.levelIndex+1)+" / 3   ·   "+current;
            objective.text=Hint(cell);
            if(toastPanel!=null&&toastPanel.activeSelf&&Time.unscaledTime>toastUntil) toastPanel.SetActive(false);
            if(Time.unscaledTime>=mapAt) { mapAt=Time.unscaledTime+.2f; DrawMap(cell); }
        }
        string Hint(Vector2Int cell)
        {
            if(game.Training) return "E · carteles y mecanismos     /     Palanca central · combate     /     Salida al norte";
            if(game.InTrial) return game.TrialHint;
            if(game.Boss!=null && game.Boss.Dead) return "Sube por el centro de la arena y cruza la salida con E.";
            if(game.Boss!=null && game.Boss.Active) return "Esquiva sus marcas. Ataca durante la recuperación.";
            if(CampaignState.CompletedTrials==5) return game.levelIndex==2?"Descansa en el corazón y usa E ante el sello.":"Sube por la escalera del norte con E.";
            if(CampaignState.CompletedTrials>0) return "Sigue al norte. Busca las luces doradas de la siguiente sala.";
            if(game.levelIndex==0)
            {
                if(game.DoorOpen("key")) return "Sube por el paso al norte de la bóveda.";
                if(game.Player.Keys>0) return "Abre con E la puerta al norte de la bóveda.";
                if(game.DoorOpen("lanterns")) return "Cruza la galería hacia el este y toma la llave.";
                return "Sube al depósito y al taller. Enciende ambos faros con E.";
            }
            if(game.levelIndex==1)
            {
                if(!game.WeightSolved) return "Empuja los bloques con E. Lee el letrero junto a la palanca.";
                if(!CampaignState.HasCrystal(0)) return game.Released("relicario")?"Toma el cristal azul del relicario.":"Entra al relicario al este de las placas.";
                if(!CampaignState.HasCrystal(1)) return "Busca el segundo cristal al este, en el claustro.";
                return game.DoorOpen("aqueduct")?"Sube por el acueducto y gira al oeste hacia el campanario.":"Gira las dos válvulas al este del claustro.";
            }
            if(CampaignState.AllCrystals) return cell.x>=60?"Sube al claustro y regresa al oeste por el atajo.":"Sube al norte de la cámara de los astros.";
            if(!game.RuneSolved) return "Al norte, activa los astros. La inscripción guarda el orden.";
            return game.DoorOpen("astral")?"Busca el tercer cristal en el observatorio del este.":"Enciende los sellos del noroeste y sureste de la galería.";
        }
        public void PotionNotice(string message)
        {
            potion.text=message; potionUntil=Time.time+2.8f;
            potion.transform.parent.gameObject.SetActive(true);
        }
        public void HideBoss() { bossPanel.SetActive(false); intentPanel.SetActive(false); }
        void DrawMap(Vector2Int player)
        {
            for(int x=0;x<game.Design.Width;x++) for(int y=0;y<game.Design.Height;y++)
            {
                var c=new Vector2Int(x,y);
                if((c-player).sqrMagnitude<65) visited[x,y]=true;
                Color color=new Color(.04f,.04f,.075f,.9f);
                if(visited[x,y]&&game.Design.IsFloor(c)) color=new Color(.38f,.4f,.5f,.9f);
                mapTexture.SetPixel(x,y,color);
            }
            foreach(var f in game.Features)
            {
                var c=f.Plan.Cell; if(!visited[c.x,c.y]) continue;
                if(f.Plan.Kind==FeatureKind.Door&&!f.Open) mapTexture.SetPixel(c.x,c.y,new Color(1,.3f,.3f));
                if(f.Plan.Kind==FeatureKind.Crystal&&!f.Collected&&f.Visual.enabled) mapTexture.SetPixel(c.x,c.y,Color.cyan);
                if(f.Plan.Kind==FeatureKind.Exit) mapTexture.SetPixel(c.x,c.y,Color.green);
            }
            for(int x=-1;x<=1;x++) for(int y=-1;y<=1;y++)
            {
                int xx=player.x+x,yy=player.y+y;
                if(xx>=0&&yy>=0&&xx<mapTexture.width&&yy<mapTexture.height) mapTexture.SetPixel(xx,yy,gold);
            }
            mapTexture.Apply();
            smallMap.uvRect=new Rect(Mathf.Clamp(player.x-21,0,game.Design.Width-42)/(float)game.Design.Width,Mathf.Clamp(player.y-17,0,game.Design.Height-34)/(float)game.Design.Height,42f/game.Design.Width,34f/game.Design.Height);
        }
        Image Frame(Transform parent,string title,float x,float y,float w,float h)
        {
            var background=Panel(parent,title,x,y,w,h,new Color(.025f,.025f,.05f,.985f));
            background.raycastTarget=false;
            float border=Mathf.Min(.05f,2/(h*720));
            Panel(background.transform,"Borde superior",0,1-border,1,border,new Color(.72f,.54f,.29f)).raycastTarget=false;
            Panel(background.transform,"Borde inferior",0,0,1,border,new Color(.31f,.25f,.22f)).raycastTarget=false;
            return background;
        }
        public bool PromptHasBackdrop { get { return promptPanel!=null&&promptPanel.GetComponent<Image>().color.a>.95f; } }
        public void Prompt(string content) { if(prompt!=null) { prompt.text=content; promptPanel.SetActive(!string.IsNullOrEmpty(content)); } }
        public void Toast(string content,float seconds)
        {
            if(toast==null) return;
            toast.text=content; toastUntil=Time.unscaledTime+seconds; toastPanel.SetActive(true);
        }
        public void ShowBoss() { bossPanel.SetActive(true); }
        public void BossIntent(string content) { if(bossIntent!=null) { bossIntent.text=content; intentPanel.SetActive(!string.IsNullOrEmpty(content)); } }
        void Modal(string title,string body,string[] choices,Action[] actions)
        {
            HideModal();
            modal=Panel(canvas,"Diálogo",0,0,1,1,new Color(.015f,.015f,.035f,.985f)).gameObject;
            Frame(modal.transform,"Recuadro de lectura",.17f,.08f,.66f,.84f);
            Panel(modal.transform,"Filete",.22f,.79f,.56f,.003f,gold).raycastTarget=false;
            Label(modal.transform,title,.19f,.80f,.62f,.09f,36,gold,TextAnchor.MiddleCenter);
            var content=Label(modal.transform,body,.205f,.435f,.59f,.335f,21,ivory,TextAnchor.MiddleCenter);
            content.resizeTextForBestFit=true; content.resizeTextMinSize=14; content.resizeTextMaxSize=21;
            Button first=null;
            for(int i=0;i<choices.Length;i++)
            {
                int index=i;
                var b=ButtonAt(modal.transform,choices[i],.34f,.34f-i*.085f,.32f,.066f,()=>actions[index]());
                if(first==null) first=b;
            }
            if(first!=null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
        public void ShowPause()
        {
            Modal("UN MOMENTO DE SILENCIO","La mazmorra puede esperar.\n\nWASD / flechas · moverte     Mouse · apuntar\nClic izquierdo / Espacio · espada     E · interactuar\nShift · esquiva según tu movimiento     Tab · mapa",
                new[]{"CONTINUAR","SONIDO","REINTENTAR ZONA","VOLVER AL MENÚ"},
                new Action[]{game.Resume,ShowAudioSettings,game.Retry,game.ReturnMenu});
        }
        public void Lore(string text)
        {
            game.PauseForDialog();
            Modal("VOCES DE LA MAZMORRA",text,new[]{"CONTINUAR"},new Action[]{CloseDialog});
        }
        public void ShowDefeat()
        {
            HideGameplayMessages();
            Modal("EL RECUERDO NO SE APAGA",CampaignState.BossCheckpoint?"El santuario conserva tu último recuerdo.\nVolverás cerca de la arena con la vida restaurada.":CampaignState.CompletedTrials>0?"Retomas el camino desde el último tramo superado.":"Meraz cae, pero su viaje continúa.\nVuelve al inicio de esta zona y prueba otro camino.",
                new[]{"VOLVER A INTENTAR","VOLVER AL MENÚ"},new Action[]{game.Retry,game.ReturnMenu});
        }
        public void ShowVictory()
        {
            HideGameplayMessages();
            string time=TimeSpan.FromSeconds(CampaignState.Seconds).ToString(@"mm\:ss");
            Modal("EL JURAMENTO CUMPLIDO","Los tres cristales devuelven la luz al Santuario.\nMeraz cruza el umbral y vuelve a ver el amanecer.\nEl aprendiz regresa como guardián.\n\nTiempo "+time+"    Enemigos vencidos "+CampaignState.DefeatedEnemies+"\nCaídas "+CampaignState.Deaths+"    Cristales 3 / 3\nRecuerdos recuperados "+CampaignState.Relics,
                new[]{"VOLVER AL MENÚ","CRÉDITOS"},new Action[]{game.ReturnMenu,ShowCredits});
        }
        void HideGameplayMessages()
        {
            if(prompt!=null) prompt.text="";
            if(bossIntent!=null) bossIntent.text="";
            if(promptPanel!=null) promptPanel.SetActive(false);
            if(intentPanel!=null) intentPanel.SetActive(false);
            if(bossPanel!=null) bossPanel.SetActive(false);
            if(toastPanel!=null) toastPanel.SetActive(false);
        }
        public void ShowAudioSettings()
        {
            bool inMenu=game.levelIndex<0;
            Modal("MÚSICA Y EFECTOS","",new[]{"VOLVER"},new Action[]{()=>{ if(inMenu) HideModal(); else ShowPause(); }});
            Label(modal.transform,"Ajusta el ambiente y los sonidos de la aventura.",.22f,.65f,.56f,.06f,20,ivory,TextAnchor.MiddleCenter);
            AudioSlider("MÚSICA",.55f,game.Audio.MusicVolume,
                value=>game.Audio.SetVolumes(value,game.Audio.SfxVolume));
            AudioSlider("EFECTOS",.45f,game.Audio.SfxVolume,
                value=>game.Audio.SetVolumes(game.Audio.MusicVolume,value));
            ButtonAt(modal.transform,"PROBAR EFECTO",.34f,.245f,.32f,.066f,()=>game.Sound("desbloqueo"));
        }
        void AudioSlider(string title,float y,float initial,Action<float> changed)
        {
            Label(modal.transform,title,.24f,y-.015f,.16f,.065f,20,gold);
            var percentage=Label(modal.transform,Mathf.RoundToInt(initial*100)+"%",.72f,y-.015f,.08f,.065f,19,ivory);
            var area=Region(title,modal.transform,.40f,y,.29f,.04f);
            Panel(area,"Fondo",0,.35f,1,.3f,new Color(.22f,.22f,.3f));
            var fillArea=Region("Área",area,.015f,.35f,.97f,.3f);
            var fillImage=Panel(fillArea,"Volumen",0,0,1,1,gold);
            var handleArea=Region("Deslizador",area,.015f,0,.97f,1);
            var handle=Panel(handleArea,"Control",0,.5f,0,0,ivory);
            handle.rectTransform.sizeDelta=new Vector2(16,27); handle.rectTransform.pivot=new Vector2(.5f,.5f);
            var slider=area.gameObject.AddComponent<Slider>();
            slider.fillRect=fillImage.rectTransform; slider.handleRect=handle.rectTransform;
            slider.targetGraphic=handle; slider.direction=Slider.Direction.LeftToRight;
            slider.minValue=0; slider.maxValue=1; slider.value=initial;
            slider.onValueChanged.AddListener(value=>{ changed(value); percentage.text=Mathf.RoundToInt(value*100)+"%"; });
        }
        public void ShowCredits()
        {
            Modal("SHADOW DUNGEONS","José Ángel Meraz Balderas · Tomas Eduardo Villegas Gomez\nOswaldo Nuñez Marrero · Daniel Eduardo Dominguez Montoya\nAlan Cruz Martinez\n\nArte: Dungeon Tale, de NullTale.\nFuente y efectos de la versión inicial: Kenney (CC0).\nCustodio · Beethoven, Quinta sinfonía, I (1809).\nCombate · E. Grieg, Peer Gynt I, op. 46, IV. Adaptación de la edición Peters de 1888.\nEquipo Shadow Dungeon.",
                new[]{game.Status==CampaignStatus.Victory?"VOLVER AL MENÚ":"VOLVER"},new Action[]{()=>{ if(game.Status==CampaignStatus.Victory) game.ReturnMenu(); else CloseDialog(); }});
        }
        public void HideModal()
        {
            if(modal!=null) { modal.SetActive(false); Destroy(modal); modal=null; }
        }
        public void CloseDialog()
        {
            HideModal(); if(fullMap!=null) fullMap.SetActive(false);
            if(game.Status==CampaignStatus.Paused) game.Resume();
        }
        public void ToggleMap()
        {
            if(fullMap==null) return;
            if(fullMap.activeSelf) { fullMap.SetActive(false); game.Resume(); }
            else { game.PauseForDialog(); fullMap.SetActive(true); }
        }
        void CreateFade()
        {
            fade=Panel(canvas,"Transición",0,0,1,1,Color.clear); fade.raycastTarget=false;
        }
        public IEnumerator FadeOut(float duration)
        {
            fade.transform.SetAsLastSibling();
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/duration) { fade.color=new Color(.025f,.02f,.05f,t); yield return null; }
            fade.color=new Color(.025f,.02f,.05f,1);
        }
    }
}
