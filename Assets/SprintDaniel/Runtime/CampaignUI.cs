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
            return t;
        }
        Button ButtonAt(Transform parent,string text,float x,float y,float w,float h,Action action)
        {
            var image=Panel(parent,text,x,y,w,h,new Color(.13f,.12f,.20f,.97f));
            Panel(image.transform,"Borde",0,.96f,1,.04f,gold).raycastTarget=false;
            var button=image.gameObject.AddComponent<Button>();
            var colors=button.colors; colors.normalColor=Color.white; colors.highlightedColor=new Color(1,.8f,.5f);
            colors.selectedColor=new Color(1,.85f,.6f); colors.pressedColor=new Color(.65f,.55f,.8f); button.colors=colors;
            var navigation=button.navigation; navigation.mode=Navigation.Mode.Automatic; button.navigation=navigation;
            Label(image.transform,text,.04f,.05f,.92f,.9f,21,ivory,TextAnchor.MiddleCenter);
            button.onClick.AddListener(()=>{ game.Sound("ui_confirm"); action(); });
            return button;
        }
        public void BuildMenu()
        {
            Panel(canvas,"Veladura",0,0,1,1,new Color(.025f,.025f,.06f,.35f)).raycastTarget=false;
            Panel(canvas,"Portada",0,0,.59f,1,new Color(.035f,.035f,.065f,.91f)).raycastTarget=false;
            Label(canvas,"UNA AVENTURA DE LOS GUARDIANES",.075f,.835f,.46f,.045f,16,gold);
            Label(canvas,"SHADOW\nDUNGEON",.07f,.60f,.49f,.23f,66,gold);
            Label(canvas,"EL ÚLTIMO JURAMENTO",.075f,.535f,.45f,.06f,25,ivory);
            Label(canvas,"Tres cristales custodian la salida.\nExplora las ruinas y devuelve la luz al Santuario.",.075f,.425f,.43f,.09f,19,new Color(.75f,.75f,.83f));
            var first=ButtonAt(canvas,"NUEVA AVENTURA",.075f,.337f,.30f,.067f,()=>game.NewRun());
            var continueButton=ButtonAt(canvas,"CONTINUAR",.075f,.257f,.30f,.067f,()=>game.ContinueRun());
            continueButton.interactable=CampaignState.HasCheckpoint;
            ButtonAt(canvas,"CÓMO JUGAR",.075f,.177f,.30f,.067f,ShowControls);
            ButtonAt(canvas,"SONIDO",.395f,.177f,.15f,.067f,ShowAudioSettings);
            ButtonAt(canvas,"SALIR",.075f,.097f,.30f,.067f,()=>Application.Quit());
            Label(canvas,"EXPLORACIÓN · ESPADA · ACERTIJOS",.63f,.24f,.32f,.06f,18,ivory,TextAnchor.MiddleCenter);
            Label(canvas,"LA ENTRADA\nLA CRIPTA\nEL SANTUARIO",.66f,.09f,.26f,.14f,21,gold,TextAnchor.MiddleCenter);
            Label(canvas,"WASD / FLECHAS   ·   MOUSE   ·   CLIC / ESPACIO   ·   E   ·   SHIFT",.075f,.04f,.70f,.025f,13,new Color(.65f,.65f,.74f));
            ButtonAt(canvas,"CRÉDITOS",.82f,.025f,.14f,.05f,ShowCredits);
            EventSystem.current.SetSelectedGameObject(first.gameObject);
            CreateFade();
        }
        public void BuildHUD()
        {
            Panel(canvas,"Cabecera",0,.875f,1,.125f,new Color(.025f,.025f,.055f,.94f)).raycastTarget=false;
            Panel(canvas,"Filete",.02f,.878f,.96f,.002f,new Color(gold.r,gold.g,gold.b,.45f)).raycastTarget=false;
            Label(canvas,"MERAZ",.025f,.955f,.18f,.03f,14,gold);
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
            var large=Region("Recorrido descubierto",fullMap.transform,.08f,.12f,.84f,.74f).gameObject.AddComponent<RawImage>(); large.texture=mapTexture;
            Label(fullMap.transform,"Dorado: Meraz   ·   Cian: cristal   ·   Rojo: sello cerrado\nTAB / ESC para volver",.05f,.015f,.9f,.095f,15,ivory,TextAnchor.MiddleCenter);
            fullMap.SetActive(false); CreateFade();
        }
        void Update()
        {
            if(game==null||game.Player==null||hearts==null) return;
            for(int i=0;i<hearts.Length;i++) hearts[i].color=i<game.Player.Health?Color.white:new Color(.25f,.2f,.3f);
            counters.text="LLAVES "+game.Player.Keys+"     CRISTALES "+CampaignState.CrystalCount+" / 3";
            dodge.text=game.Player.DodgeCooldown>0?"ESQUIVA · recuperando":"SHIFT · esquiva lista";
            if(game.Boss!=null&&game.Boss.Active)
            {
                bossFill.rectTransform.anchorMax=new Vector2((float)game.Boss.Health/game.Boss.MaxHealth,1);
                bossFill.rectTransform.offsetMax=Vector2.zero;
                bossName.text="EL CUSTODIO · FASE "+game.Boss.Phase+(game.Boss.Guarded?" · ARMADURA":"");
            }
            string current=game.Design.Subtitle;
            var cell=Vector2Int.FloorToInt(game.Player.transform.position);
            foreach(var r in game.Design.Rooms) if(r.Bounds.Contains(cell)) current=r.Name;
            room.text=current;
            if(game.levelIndex==0)
                objective.text=game.DoorOpen("key")?"El paso está abierto. Desciende a la Cripta.":game.Player.Keys>0?"Llave obtenida. Regresa a la cisterna y abre el paso oriental.":game.Design.Objective;
            if(game.levelIndex==1)
                objective.text=CampaignState.CrystalCount<2?"CRISTALES DE LA CRIPTA · "+CampaignState.CrystalCount+" / 2":game.DoorOpen("aqueduct")?"CRUZA EL ACUEDUCTO · asciende por el campanario.":"CRISTALES COMPLETOS · abre las dos válvulas al este del claustro.";
            if(game.levelIndex==2)
                objective.text=CampaignState.AllCrystals?(game.Boss!=null&&game.Boss.Active?"Rompe el último juramento.":"Descansa en el santuario y abre el sello."):game.RuneSolved?"Enciende los sellos astrales y libera el observatorio.":game.Design.Objective;
            if(toastPanel!=null&&toastPanel.activeSelf&&Time.unscaledTime>toastUntil) toastPanel.SetActive(false);
            if(Time.unscaledTime>=mapAt) { mapAt=Time.unscaledTime+.2f; DrawMap(cell); }
        }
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
                if(f.Plan.Kind==FeatureKind.Crystal&&!f.Collected) mapTexture.SetPixel(c.x,c.y,Color.cyan);
                if(f.Plan.Kind==FeatureKind.Exit) mapTexture.SetPixel(c.x,c.y,Color.green);
            }
            for(int x=-1;x<=1;x++) for(int y=-1;y<=1;y++)
            {
                int xx=player.x+x,yy=player.y+y;
                if(xx>=0&&yy>=0&&xx<mapTexture.width&&yy<mapTexture.height) mapTexture.SetPixel(xx,yy,gold);
            }
            mapTexture.Apply();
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
            Label(modal.transform,body,.22f,.47f,.56f,.29f,21,ivory,TextAnchor.MiddleCenter);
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
            Modal("EL RECUERDO NO SE APAGA",CampaignState.BossCheckpoint?"El santuario conserva tu último recuerdo.\nVolverás cerca de la arena con la vida restaurada.":"Meraz cae, pero su viaje continúa.\nVuelve al inicio de esta zona y prueba otro camino.",
                new[]{"VOLVER A INTENTAR","VOLVER AL MENÚ"},new Action[]{game.Retry,game.ReturnMenu});
        }
        public void ShowVictory()
        {
            HideGameplayMessages();
            string time=TimeSpan.FromSeconds(CampaignState.Seconds).ToString(@"mm\:ss");
            Modal("EL JURAMENTO CUMPLIDO","Los tres cristales devuelven la luz al Santuario.\nEl Custodio depone su espada. Meraz abre la salida.\nEl aprendiz regresa como guardián.\n\nTiempo "+time+"    Enemigos vencidos "+CampaignState.DefeatedEnemies+"\nCaídas "+CampaignState.Deaths+"    Cristales 3 / 3\nRecuerdos recuperados "+CampaignState.Relics,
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
        public void ShowControls()
        {
            Modal("CÓMO JUGAR","WASD / flechas: moverte, también en diagonal.\nMouse: apuntar sin cambiar tu movimiento.\nClic izquierdo / Espacio: un golpe por pulsación, sin espera.\nE: interactuar. Shift: esquiva según tu movimiento.\nTab: mapa. Esc: pausa. R: reintentar al caer.\n\nBusca pistas en los diarios. Las trampas avisan antes de activarse.",
                new[]{"ENTENDIDO"},new Action[]{CloseDialog});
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
            Modal("SHADOW DUNGEON","José Ángel Meraz Balderas · Tomas Eduardo Villegas Gomez\nOswaldo Nuñez Marrero · Daniel Eduardo Dominguez Montoya\nAlan Cruz Martinez\n\nArte: Dungeon Tale, de NullTale.\nFuente y efectos de la versión inicial: Kenney (CC0).\nEste sprint: música y efectos sintetizados originales.\nEquipo Shadow Dungeon.",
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
