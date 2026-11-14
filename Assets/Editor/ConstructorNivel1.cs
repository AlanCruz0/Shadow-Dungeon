using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Genera la escena del Nivel 1 a partir del mapa de texto.
// Ojo: volver a construir reemplaza la escena, los tiles y los prefabs.
public static class ConstructorNivel1
{
    const string RutaEscena = "Assets/Scenes/Nivel1_Entrada.unity";

    // #  muro          E  estandarte     W  ventana       .  piso
    // b  barril        l  lápida         J  jugador       L  llave
    // S  sombra que patrulla en horizontal   V  sombra que patrulla en vertical
    // D  puerta con llave   X  salida (ocupa dos casillas)   1-3  letreros
    static readonly string[] mapa =
    {
        "          ################",
        "          ###E###X.###E###",
        "          #b............b#",
        "          #..............#",
        "          #..............#",
        "          #..............#",
        "          #..............#",
        "          #..............#",
        "          #b............b#",
        "       ##########.###########",
        "       ##W##E####D#####E##W##",
        "       #....................#",
        "       #.l.V..............L.#",
        "       #....................#",
        "       #......l.............#",
        "       #..........S.........#",
        "       #....................#",
        "       #....................#",
        "       #..l..............l..#",
        "       #........3...........#",
        "       #b..................b#",
        "       ##########..##########",
        "             ##E#..##W###E###",
        "             #.............b#",
        " ##########  #..............#",
        " ##E####E##  #.....S........#",
        " #b......b#  #..............#",
        " #........####..............#",
        " #........####.2............#",
        " #...1......................#",
        " #...J......................#",
        " #........####............bb#",
        " #b.......#  ################",
        " ##########",
    };

    static readonly string[] textosLetreros =
    {
        "Usa WASD o las flechas para moverte. Esc para pausar.",
        "Presiona ESPACIO para atacar con tu espada.",
        "Busca la llave y presiona E frente a la puerta para abrirla.",
    };

    static Material materialSprites;
    static Font fuente;
    static Tile piso, pisoDetalle, pisoPiedras, pisoSombra;
    static Tile muro, muroTecho, muroVentana, estandarte, barril, lapida;

    [MenuItem("Shadow Dungeon/Construir Nivel 1")]
    public static void Construir()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory("Assets/Tiles");
        Directory.CreateDirectory("Assets/Prefabs");
        AssetDatabase.Refresh();

        materialSprites = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
        fuente = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fuentes/KenneyMiniSquare.ttf");
        CrearTiles();

        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject prefabJugador = CrearPrefabJugador();
        GameObject prefabSombra = CrearPrefabSombra();
        GameObject prefabLlave = CrearPrefabLlave();
        GameObject prefabPuerta = CrearPrefabPuerta();
        GameObject prefabLetrero = CrearPrefabLetrero();
        GameObject prefabSalida = CrearPrefabSalida();

        Grid grid = new GameObject("Grid").AddComponent<Grid>();
        Tilemap tilemapPiso = CrearTilemap(grid, "Piso", 0);
        Tilemap tilemapMuros = CrearTilemap(grid, "Muros", 1);
        tilemapMuros.gameObject.AddComponent<TilemapCollider2D>();

        Transform enemigos = new GameObject("Enemigos").transform;
        Transform objetos = new GameObject("Objetos").transform;
        GameObject jugador = null;
        Random.InitState(7);

        int alto = mapa.Length;
        for (int fila = 0; fila < alto; fila++)
        {
            for (int col = 0; col < mapa[fila].Length; col++)
            {
                char letra = mapa[fila][col];
                if (letra == ' ') continue;

                Vector3Int celda = new Vector3Int(col, alto - 1 - fila, 0);
                Vector3 centro = celda + new Vector3(0.5f, 0.5f, 0);

                if (EsMuro(letra))
                {
                    tilemapMuros.SetTile(celda, ElegirMuro(letra, fila, col));
                    continue;
                }

                tilemapPiso.SetTile(celda, ElegirPiso(fila, col));

                switch (letra)
                {
                    case 'b': tilemapMuros.SetTile(celda, barril); break;
                    case 'l': tilemapMuros.SetTile(celda, lapida); break;
                    case 'J': jugador = Colocar(prefabJugador, centro, null); break;
                    case 'S': ColocarSombra(prefabSombra, centro, new Vector2(4, 0), enemigos); break;
                    case 'V': ColocarSombra(prefabSombra, centro, new Vector2(0, -4), enemigos); break;
                    case 'L': Colocar(prefabLlave, centro, objetos); break;
                    case 'D': Colocar(prefabPuerta, centro, objetos); break;
                    case 'X': Colocar(prefabSalida, centro + new Vector3(0.5f, 0, 0), objetos); break;
                    case '1':
                    case '2':
                    case '3': ColocarLetrero(prefabLetrero, centro, textosLetreros[letra - '1'], objetos); break;
                }
            }
        }

        CrearCamara(jugador.transform);
        CrearLuzGlobal();
        CrearInterfaz(jugador);

        EditorSceneManager.SaveScene(escena, RutaEscena);
        AgregarEscenaAlBuild();
        AssetDatabase.SaveAssets();
        Debug.Log("Nivel 1 construido en " + RutaEscena);
    }

    static void AgregarEscenaAlBuild()
    {
        EditorBuildSettingsScene[] escenas = EditorBuildSettings.scenes;
        foreach (EditorBuildSettingsScene escena in escenas)
            if (escena.path == RutaEscena) return;

        ArrayUtility.Add(ref escenas, new EditorBuildSettingsScene(RutaEscena, true));
        EditorBuildSettings.scenes = escenas;
    }

    // ---------- Mapa ----------

    static bool EsMuro(char letra)
    {
        return letra == '#' || letra == 'E' || letra == 'W';
    }

    static char LetraEn(int fila, int col)
    {
        if (fila < 0 || fila >= mapa.Length || col < 0 || col >= mapa[fila].Length) return ' ';
        return mapa[fila][col];
    }

    static Tile ElegirMuro(char letra, int fila, int col)
    {
        if (letra == 'E') return estandarte;
        if (letra == 'W') return muroVentana;

        // Un muro con piso debajo se ve de frente; si no, se ve desde arriba
        char abajo = LetraEn(fila + 1, col);
        if (abajo == ' ' || EsMuro(abajo)) return muroTecho;
        return muro;
    }

    static Tile ElegirPiso(int fila, int col)
    {
        if (EsMuro(LetraEn(fila - 1, col))) return pisoSombra;

        float azar = Random.value;
        if (azar < 0.06f) return pisoPiedras;
        if (azar < 0.25f) return pisoDetalle;
        return piso;
    }

    static void CrearTiles()
    {
        piso = CrearTile("piso", false);
        pisoDetalle = CrearTile("piso_detalle", false);
        pisoPiedras = CrearTile("piso_piedras", false);
        pisoSombra = CrearTile("piso_sombra", false);
        muro = CrearTile("muro", true);
        muroTecho = CrearTile("muro_techo", true);
        muroVentana = CrearTile("muro_ventana", true);
        estandarte = CrearTile("estandarte", true);
        barril = CrearTile("barril", true);
        lapida = CrearTile("lapida", true);
    }

    static Tile CrearTile(string nombre, bool solido)
    {
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = CargarSprite(nombre);
        tile.colliderType = solido ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        AssetDatabase.CreateAsset(tile, "Assets/Tiles/" + nombre + ".asset");
        return tile;
    }

    static Tilemap CrearTilemap(Grid grid, string nombre, int orden)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(grid.transform);
        Tilemap tilemap = obj.AddComponent<Tilemap>();
        TilemapRenderer render = obj.AddComponent<TilemapRenderer>();
        render.sortingOrder = orden;
        if (materialSprites != null) render.sharedMaterial = materialSprites;
        return tilemap;
    }

    // ---------- Prefabs ----------

    static GameObject CrearPrefabJugador()
    {
        GameObject jugador = CrearSprite("Jugador", "jugador", 5);
        jugador.tag = "Player";
        AgregarCuerpo(jugador);
        CircleCollider2D colision = jugador.AddComponent<CircleCollider2D>();
        colision.radius = 0.3f;
        colision.offset = new Vector2(0, -0.2f);

        GameObject espada = CrearSprite("Espada", "espada", 6);
        espada.GetComponent<SpriteRenderer>().enabled = false;
        espada.transform.SetParent(jugador.transform);

        Light2D luz = CrearLuz("Luz", 6, 0.8f, new Color(1f, 0.85f, 0.65f));
        luz.transform.SetParent(jugador.transform);

        Jugador scriptJugador = jugador.AddComponent<Jugador>();
        scriptJugador.espada = espada.GetComponent<SpriteRenderer>();
        scriptJugador.sonidoEspada = CargarAudio("espada");

        VidaJugador vida = jugador.AddComponent<VidaJugador>();
        vida.sonidoDano = CargarAudio("dano");

        return GuardarPrefab(jugador);
    }

    static GameObject CrearPrefabSombra()
    {
        GameObject sombra = CrearSprite("Sombra", "sombra", 4);
        sombra.GetComponent<SpriteRenderer>().color = new Color(0.6f, 0.45f, 0.85f);
        AgregarCuerpo(sombra);
        sombra.AddComponent<CircleCollider2D>().radius = 0.35f;

        Sombra scriptSombra = sombra.AddComponent<Sombra>();
        scriptSombra.sonidoGolpe = CargarAudio("golpe");
        scriptSombra.sonidoDesaparecer = CargarAudio("sombra_desaparece");

        return GuardarPrefab(sombra);
    }

    static GameObject CrearPrefabLlave()
    {
        GameObject llave = CrearSprite("Llave", "llave", 3);
        CircleCollider2D zona = llave.AddComponent<CircleCollider2D>();
        zona.isTrigger = true;
        zona.radius = 0.4f;
        llave.AddComponent<Llave>().sonido = CargarAudio("llave");

        Light2D brillo = CrearLuz("Brillo", 1.8f, 0.7f, new Color(1f, 0.85f, 0.3f));
        brillo.transform.SetParent(llave.transform);

        return GuardarPrefab(llave);
    }

    static GameObject CrearPrefabPuerta()
    {
        GameObject puerta = CrearSprite("PuertaBloqueada", "puerta_cerrada", 2);
        BoxCollider2D bloqueo = puerta.AddComponent<BoxCollider2D>();
        BoxCollider2D zona = puerta.AddComponent<BoxCollider2D>();
        zona.isTrigger = true;
        zona.size = new Vector2(1.4f, 2.6f);
        zona.offset = new Vector2(0, -0.8f);

        PuertaBloqueada scriptPuerta = puerta.AddComponent<PuertaBloqueada>();
        scriptPuerta.spriteAbierta = CargarSprite("puerta_abierta");
        scriptPuerta.bloqueo = bloqueo;
        scriptPuerta.sonidoAbrir = CargarAudio("puerta_abrir");
        scriptPuerta.sonidoCerrada = CargarAudio("puerta_cerrada");

        return GuardarPrefab(puerta);
    }

    static GameObject CrearPrefabLetrero()
    {
        GameObject letrero = CrearSprite("Letrero", "letrero", 3);
        BoxCollider2D solido = letrero.AddComponent<BoxCollider2D>();
        solido.size = new Vector2(0.8f, 0.5f);
        solido.offset = new Vector2(0, -0.2f);
        CircleCollider2D zona = letrero.AddComponent<CircleCollider2D>();
        zona.isTrigger = true;
        zona.radius = 1.5f;
        letrero.AddComponent<Letrero>();

        return GuardarPrefab(letrero);
    }

    static GameObject CrearPrefabSalida()
    {
        GameObject salida = CrearSprite("Salida", "salida", 2);
        salida.AddComponent<BoxCollider2D>().isTrigger = true;
        salida.AddComponent<SalidaNivel>();

        return GuardarPrefab(salida);
    }

    static GameObject CrearSprite(string nombre, string sprite, int orden)
    {
        GameObject obj = new GameObject(nombre);
        SpriteRenderer render = obj.AddComponent<SpriteRenderer>();
        render.sprite = CargarSprite(sprite);
        render.sortingOrder = orden;
        if (materialSprites != null) render.sharedMaterial = materialSprites;
        return obj;
    }

    static void AgregarCuerpo(GameObject obj)
    {
        Rigidbody2D cuerpo = obj.AddComponent<Rigidbody2D>();
        cuerpo.gravityScale = 0;
        cuerpo.freezeRotation = true;
        cuerpo.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    static Light2D CrearLuz(string nombre, float radio, float intensidad, Color color)
    {
        Light2D luz = new GameObject(nombre).AddComponent<Light2D>();
        luz.lightType = Light2D.LightType.Point;
        luz.pointLightInnerRadius = radio * 0.25f;
        luz.pointLightOuterRadius = radio;
        luz.intensity = intensidad;
        luz.color = color;
        return luz;
    }

    static GameObject GuardarPrefab(GameObject obj)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, "Assets/Prefabs/" + obj.name + ".prefab");
        Object.DestroyImmediate(obj);
        return prefab;
    }

    static GameObject Colocar(GameObject prefab, Vector3 posicion, Transform padre)
    {
        GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        obj.transform.position = posicion;
        obj.transform.SetParent(padre);
        return obj;
    }

    static void ColocarSombra(GameObject prefab, Vector3 posicion, Vector2 recorrido, Transform padre)
    {
        Sombra sombra = Colocar(prefab, posicion, padre).GetComponent<Sombra>();
        sombra.recorrido = recorrido;
        PrefabUtility.RecordPrefabInstancePropertyModifications(sombra);
    }

    static void ColocarLetrero(GameObject prefab, Vector3 posicion, string texto, Transform padre)
    {
        Letrero letrero = Colocar(prefab, posicion, padre).GetComponent<Letrero>();
        letrero.texto = texto;
        PrefabUtility.RecordPrefabInstancePropertyModifications(letrero);
    }

    // ---------- Escena ----------

    static void CrearCamara(Transform jugador)
    {
        GameObject obj = new GameObject("Main Camera");
        obj.tag = "MainCamera";
        obj.transform.position = new Vector3(jugador.position.x, jugador.position.y, -10);

        Camera camara = obj.AddComponent<Camera>();
        camara.orthographic = true;
        camara.orthographicSize = 6.75f;
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = new Color32(24, 20, 37, 255);
        obj.AddComponent<AudioListener>();

        PixelPerfectCamera pixelPerfect = obj.AddComponent<PixelPerfectCamera>();
        pixelPerfect.assetsPPU = 16;
        pixelPerfect.refResolutionX = 384;
        pixelPerfect.refResolutionY = 216;

        obj.AddComponent<CamaraSeguir>().objetivo = jugador;
    }

    static void CrearLuzGlobal()
    {
        Light2D luz = new GameObject("Luz Global").AddComponent<Light2D>();
        luz.lightType = Light2D.LightType.Global;
        luz.intensity = 0.5f;
        luz.color = new Color(0.75f, 0.75f, 1f);
    }

    static void CrearInterfaz(GameObject jugador)
    {
        GameObject canvasObj = new GameObject("Interfaz");
        canvasObj.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler escala = canvasObj.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(640, 360);
        escala.matchWidthOrHeight = 0.5f;
        Transform canvas = canvasObj.transform;

        Vector2 arribaIzquierda = new Vector2(0, 1);
        CrearImagen("IconoVida", canvas, arribaIzquierda, new Vector2(10, -10), new Vector2(18, 18), Color.white, CargarSprite("corazon"));
        Image fondoBarra = CrearImagen("BarraVida", canvas, arribaIzquierda, new Vector2(34, -13), new Vector2(100, 12), new Color(0.1f, 0.08f, 0.12f, 0.9f), null);
        Image relleno = CrearImagen("Relleno", fondoBarra.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.85f, 0.2f, 0.25f), null);
        relleno.rectTransform.pivot = new Vector2(0, 0.5f);
        Estirar(relleno.rectTransform, 2);

        CrearImagen("IconoLlave", canvas, arribaIzquierda, new Vector2(10, -32), new Vector2(18, 18), Color.white, CargarSprite("llave"));
        Text textoLlaves = CrearTexto("TextoLlaves", canvas, "x 0", 16, TextAnchor.MiddleLeft);
        Ubicar(textoLlaves.rectTransform, arribaIzquierda, new Vector2(34, -31), new Vector2(60, 20));

        Image cajaMensaje = CrearImagen("CajaMensaje", canvas, new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(560, 40), new Color(0, 0, 0, 0.75f), null);
        Text textoMensaje = CrearTexto("TextoMensaje", cajaMensaje.transform, "", 16, TextAnchor.MiddleCenter);
        Estirar(textoMensaje.rectTransform, 6);

        GameObject panelPausa = CrearPanel("PanelPausa", canvas, "<size=40><color=#E8B34F>PAUSA</color></size>\n\nEsc para continuar\nR para reiniciar\nM para volver al menú");
        GameObject panelDerrota = CrearPanel("PanelDerrota", canvas, "<size=40><color=#D94A4A>HAS CAÍDO</color></size>\n\nPresiona R para intentarlo de nuevo");
        GameObject panelVictoria = CrearPanel("PanelVictoria", canvas, "<size=40><color=#E8B34F>¡ENTRADA SUPERADA!</color></size>\n\nLa Cripta te espera...\nPresiona Enter para continuar");

        HUD hud = canvasObj.AddComponent<HUD>();
        hud.jugador = jugador.GetComponent<Jugador>();
        hud.vidaJugador = jugador.GetComponent<VidaJugador>();
        hud.barraVida = relleno.rectTransform;
        hud.textoLlaves = textoLlaves;

        GameObject controlObj = new GameObject("ControlJuego");
        controlObj.AddComponent<AudioSource>().playOnAwake = false;
        ControlJuego control = controlObj.AddComponent<ControlJuego>();
        control.panelPausa = panelPausa;
        control.panelDerrota = panelDerrota;
        control.panelVictoria = panelVictoria;
        control.cajaMensaje = cajaMensaje.gameObject;
        control.textoMensaje = textoMensaje;
        control.sonidoVictoria = CargarAudio("victoria");
        control.sonidoDerrota = CargarAudio("derrota");
    }

    static Image CrearImagen(string nombre, Transform padre, Vector2 ancla, Vector2 posicion, Vector2 tamano, Color color, Sprite sprite)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform));
        obj.transform.SetParent(padre, false);
        Image imagen = obj.AddComponent<Image>();
        imagen.color = color;
        imagen.sprite = sprite;
        imagen.preserveAspect = sprite != null;
        Ubicar(imagen.rectTransform, ancla, posicion, tamano);
        return imagen;
    }

    static Text CrearTexto(string nombre, Transform padre, string contenido, int tamano, TextAnchor alineacion)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform));
        obj.transform.SetParent(padre, false);
        Text texto = obj.AddComponent<Text>();
        texto.font = fuente;
        texto.text = contenido;
        texto.fontSize = tamano;
        texto.alignment = alineacion;
        texto.color = new Color(1f, 0.95f, 0.85f);
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        return texto;
    }

    static GameObject CrearPanel(string nombre, Transform padre, string contenido)
    {
        Image fondo = CrearImagen(nombre, padre, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.05f, 0.03f, 0.08f, 0.8f), null);
        Estirar(fondo.rectTransform, 0);
        Text texto = CrearTexto("Texto", fondo.transform, contenido, 20, TextAnchor.MiddleCenter);
        Estirar(texto.rectTransform, 0);
        return fondo.gameObject;
    }

    static void Ubicar(RectTransform rect, Vector2 ancla, Vector2 posicion, Vector2 tamano)
    {
        rect.anchorMin = ancla;
        rect.anchorMax = ancla;
        rect.pivot = ancla;
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamano;
    }

    static void Estirar(RectTransform rect, float margen)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(margen, margen);
        rect.offsetMax = new Vector2(-margen, -margen);
    }

    // ---------- Recursos ----------

    static Sprite CargarSprite(string nombre)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/" + nombre + ".png");
    }

    static AudioClip CargarAudio(string nombre)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + nombre + ".ogg");
    }
}
