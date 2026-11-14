using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Genera la escena del Nivel 1 a partir del mapa de texto, con los recursos del paquete Dungeon Tale.
// Ojo: volver a construir reemplaza la escena y los prefabs.
public static class ConstructorNivel1
{
    const string RutaEscena = "Assets/Scenes/Nivel1_Entrada.unity";
    const string RutaPaquete = "Assets/Tileset/Dungeon Tale/Assets/";

    // Orden de dibujo: los objetos se ordenan entre sí según su altura (vista 3/4)
    const int OrdenPiso = 0;
    const int OrdenAlfombra = 1;
    const int OrdenDetalles = 2;
    const int OrdenMuros = 3;
    const int OrdenObjetos = 4;
    const int OrdenEfectos = 5;

    // #  muro        E  muro con estandarte   T  muro con antorcha   .  piso
    // b  vasija      l  lápida                h  huesos              A  alfombra (sube desde aquí)
    // J  jugador     L  llave                 D  puerta con llave    X  escalera de salida
    // S  sombra que patrulla en horizontal    V  sombra que patrulla en vertical    1-3  letreros
    static readonly string[] mapa =
    {
        "          ################",
        "          ##T##E###E##T###",
        "          #b............b#",
        "          #......X.......#",
        "          #..............#",
        "          #..............#",
        "          #..............#",
        "          #..............#",
        "          #b.....A......b#",
        "       ##########.###########",
        "       ####E###T#D##T###E####",
        "       #....................#",
        "       #.l.V..............L.#",
        "       #..............h.....#",
        "       #......l.............#",
        "       #..........S.........#",
        "       #.................h..#",
        "       #.....h..............#",
        "       #..l..............l..#",
        "       #........3...........#",
        "       #b..................b#",
        "       ##########..##########",
        "             ##E#..##T###E###",
        "             #.............b#",
        " ##########  #..............#",
        " ##T####T##  #.....S........#",
        " #b......b#  #..............#",
        " #........####..........h...#",
        " #........####.2............#",
        " #...1......................#",
        " #...J...............h......#",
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

    static readonly string[] vasijas = { "Prop_Vase_A", "Prop_Vase_B", "Prop_Vase_C", "Prop_Vase_D", "Prop_Vase_E" };
    static readonly string[] lapidas = { "Env_Grave", "Env_GraveA", "Env_GraveB", "Env_GraveC", "Env_GraveD" };
    static readonly string[] huesos = { "Prop_Skull", "Prop_Bone" };

    static Material materialSprites;
    static Font fuente;

    [MenuItem("Shadow Dungeon/Construir Nivel 1")]
    public static void Construir()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory("Assets/Tiles");
        Directory.CreateDirectory("Assets/Prefabs");
        AssetDatabase.Refresh();

        // Los recursos se cargan después de crear la escena: al crearla, Unity descarga lo que estaba en memoria
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        materialSprites = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
        fuente = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fuentes/KenneyMiniSquare.ttf");
        TileBase piso = AssetDatabase.LoadAssetAtPath<TileBase>(RutaPaquete + "Tiles/Floor Dirt.asset");
        TileBase muro = AssetDatabase.LoadAssetAtPath<TileBase>(RutaPaquete + "Tiles/Wall.asset");
        Tile colision = CrearTileColision();

        GameObject prefabPolvo = CrearPrefabPolvo();
        GameObject prefabJugador = CrearPrefabJugador();
        GameObject prefabSombra = CrearPrefabSombra(prefabPolvo);
        GameObject prefabLlave = CrearPrefabLlave();
        GameObject prefabPuerta = CrearPrefabPuerta();
        GameObject prefabLetrero = CrearPrefabLetrero();
        GameObject prefabSalida = CrearPrefabSalida();
        GameObject prefabAntorcha = CrearPrefabAntorcha();

        Grid grid = new GameObject("Grid").AddComponent<Grid>();
        Tilemap tilemapPiso = CrearTilemap(grid, "Piso", OrdenPiso);
        Tilemap tilemapMuros = CrearTilemap(grid, "Muros", OrdenMuros);

        // Las colisiones van en un tilemap invisible para que cada muro ocupe exactamente una casilla
        GameObject objColisiones = new GameObject("Colisiones");
        objColisiones.transform.SetParent(grid.transform);
        Tilemap tilemapColisiones = objColisiones.AddComponent<Tilemap>();
        objColisiones.AddComponent<TilemapCollider2D>();

        Transform enemigos = new GameObject("Enemigos").transform;
        Transform objetos = new GameObject("Objetos").transform;
        Transform decoracion = new GameObject("Decoracion").transform;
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
                // Los personajes y objetos tienen el pivote en los pies: se apoyan en la parte baja de la casilla
                Vector3 pie = centro + new Vector3(0, -0.45f, 0);

                if (EsMuro(letra))
                {
                    tilemapMuros.SetTile(celda, muro);
                    tilemapColisiones.SetTile(celda, colision);
                    if (letra == 'E') ColocarDecoracion("Estandarte", "Prop_Env_C_D", centro + new Vector3(0, -0.6f, 0), false, decoracion, OrdenObjetos);
                    if (letra == 'T') Colocar(prefabAntorcha, centro + new Vector3(0, -0.5f, 0), decoracion);
                    continue;
                }

                tilemapPiso.SetTile(celda, piso);

                switch (letra)
                {
                    case 'b': ColocarDecoracion("Vasija", Elegir(vasijas), pie, true, decoracion, OrdenObjetos); break;
                    case 'l': ColocarDecoracion("Lapida", Elegir(lapidas), pie, true, decoracion, OrdenObjetos); break;
                    case 'h': ColocarDecoracion("Huesos", Elegir(huesos), centro, false, decoracion, OrdenDetalles); break;
                    case 'A': ColocarAlfombra(centro, decoracion); break;
                    case 'J': jugador = Colocar(prefabJugador, pie, null); break;
                    case 'S': ColocarSombra(prefabSombra, pie, new Vector2(4, 0), enemigos); break;
                    case 'V': ColocarSombra(prefabSombra, pie, new Vector2(0, -4), enemigos); break;
                    case 'L': Colocar(prefabLlave, centro, objetos); break;
                    case 'D': Colocar(prefabPuerta, centro + new Vector3(0, -0.5f, 0), objetos); break;
                    case 'X': Colocar(prefabSalida, centro, objetos); break;
                    case '1':
                    case '2':
                    case '3': ColocarLetrero(prefabLetrero, pie, textosLetreros[letra - '1'], objetos); break;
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
        return letra == '#' || letra == 'E' || letra == 'T';
    }

    static string Elegir(string[] opciones)
    {
        return opciones[Random.Range(0, opciones.Length)];
    }

    static Tile CrearTileColision()
    {
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.colliderType = Tile.ColliderType.Grid;
        AssetDatabase.CreateAsset(tile, "Assets/Tiles/colision.asset");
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

    static void ColocarDecoracion(string nombre, string sprite, Vector3 posicion, bool solido, Transform padre, int orden)
    {
        GameObject obj = CrearSprite(nombre, SpriteDelAtlas(sprite), orden);
        obj.transform.position = posicion;
        obj.transform.SetParent(padre);
        if (!solido) return;

        BoxCollider2D colision = obj.AddComponent<BoxCollider2D>();
        colision.size = new Vector2(0.8f, 0.4f);
        colision.offset = new Vector2(0, 0.2f);
    }

    static void ColocarAlfombra(Vector3 centro, Transform padre)
    {
        Sprite sprite = SpriteDelAtlas("Env_Carpet_Large");
        // La alfombra empieza en el pasillo de abajo y sube hasta el muro del fondo
        Vector3 inicio = centro + new Vector3(0, -1f, 0);
        ColocarDecoracion("Alfombra", sprite.name, inicio + new Vector3(0, sprite.bounds.extents.y, 0), false, padre, OrdenAlfombra);
    }

    // ---------- Prefabs ----------

    static GameObject CrearPrefabJugador()
    {
        GameObject jugador = CrearSprite("Jugador", SpriteDelAtlas("Hero"), OrdenObjetos);
        jugador.tag = "Player";
        jugador.AddComponent<Animator>().runtimeAnimatorController = ControladorDe("Hero");
        AgregarCuerpo(jugador);
        CircleCollider2D colision = jugador.AddComponent<CircleCollider2D>();
        colision.radius = 0.3f;
        colision.offset = new Vector2(0, 0.3f);

        GameObject espada = CrearSprite("Espada", SpriteDelAtlas("Item_Sword"), OrdenEfectos);
        espada.GetComponent<SpriteRenderer>().enabled = false;
        espada.transform.SetParent(jugador.transform);

        Light2D luz = CrearLuz("Luz", 5, 0.75f, new Color(1f, 0.85f, 0.65f));
        luz.transform.SetParent(jugador.transform);
        luz.transform.localPosition = new Vector3(0, 0.5f, 0);

        Jugador scriptJugador = jugador.AddComponent<Jugador>();
        scriptJugador.espada = espada.GetComponent<SpriteRenderer>();
        scriptJugador.sonidoEspada = CargarAudio("espada");

        VidaJugador vida = jugador.AddComponent<VidaJugador>();
        vida.sonidoDano = CargarAudio("dano");

        return GuardarPrefab(jugador);
    }

    static GameObject CrearPrefabSombra(GameObject prefabPolvo)
    {
        GameObject sombra = CrearSprite("Sombra", SpriteDelAtlas("Char_Trader"), OrdenObjetos);
        AgregarCuerpo(sombra);
        CircleCollider2D colision = sombra.AddComponent<CircleCollider2D>();
        colision.radius = 0.35f;
        colision.offset = new Vector2(0, 0.4f);

        Sombra scriptSombra = sombra.AddComponent<Sombra>();
        scriptSombra.sonidoGolpe = CargarAudio("golpe");
        scriptSombra.sonidoDesaparecer = CargarAudio("sombra_desaparece");
        scriptSombra.efectoDesaparecer = prefabPolvo;

        return GuardarPrefab(sombra);
    }

    static GameObject CrearPrefabPolvo()
    {
        GameObject polvo = CrearSprite("EfectoPolvo", PrimerSpriteDe("Fx"), OrdenEfectos);
        polvo.AddComponent<Animator>().runtimeAnimatorController = ControladorDe("Fx");
        return GuardarPrefab(polvo);
    }

    static GameObject CrearPrefabAntorcha()
    {
        GameObject antorcha = CrearSprite("Antorcha", PrimerSpriteDe("Torch"), OrdenObjetos);
        antorcha.AddComponent<Animator>().runtimeAnimatorController = ControladorDe("Torch");
        antorcha.AddComponent<Antorcha>();

        Light2D luz = CrearLuz("Luz", 3.5f, 0.9f, new Color(1f, 0.6f, 0.3f));
        luz.transform.SetParent(antorcha.transform);
        luz.transform.localPosition = new Vector3(0, 0.7f, 0);

        return GuardarPrefab(antorcha);
    }

    static GameObject CrearPrefabLlave()
    {
        GameObject llave = CrearSprite("Llave", SpriteDelAtlas("Env_Key"), OrdenObjetos);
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
        GameObject puerta = CrearSprite("PuertaBloqueada", SpriteDelAtlas("Env_Door_H"), OrdenObjetos);
        BoxCollider2D bloqueo = puerta.AddComponent<BoxCollider2D>();
        bloqueo.size = new Vector2(1, 1);
        bloqueo.offset = new Vector2(0, 0.5f);
        BoxCollider2D zona = puerta.AddComponent<BoxCollider2D>();
        zona.isTrigger = true;
        zona.size = new Vector2(1.4f, 1.6f);
        zona.offset = new Vector2(0, -0.6f);

        // Sin sprite de puerta abierta: al abrirse, la puerta desaparece y queda el paso libre
        PuertaBloqueada scriptPuerta = puerta.AddComponent<PuertaBloqueada>();
        scriptPuerta.bloqueo = bloqueo;
        scriptPuerta.sonidoAbrir = CargarAudio("puerta_abrir");
        scriptPuerta.sonidoCerrada = CargarAudio("puerta_cerrada");

        return GuardarPrefab(puerta);
    }

    static GameObject CrearPrefabLetrero()
    {
        GameObject letrero = CrearSprite("Letrero", SpriteDelAtlas("Env_Sign"), OrdenObjetos);
        BoxCollider2D solido = letrero.AddComponent<BoxCollider2D>();
        solido.size = new Vector2(0.8f, 0.4f);
        solido.offset = new Vector2(0, 0.2f);
        CircleCollider2D zona = letrero.AddComponent<CircleCollider2D>();
        zona.isTrigger = true;
        zona.radius = 1.5f;
        zona.offset = new Vector2(0, 0.4f);
        letrero.AddComponent<Letrero>();

        return GuardarPrefab(letrero);
    }

    static GameObject CrearPrefabSalida()
    {
        GameObject salida = CrearSprite("Salida", SpriteDelAtlas("Env_Ladder_Down"), OrdenDetalles);
        BoxCollider2D zona = salida.AddComponent<BoxCollider2D>();
        zona.isTrigger = true;
        zona.size = new Vector2(0.8f, 0.8f);
        salida.AddComponent<SalidaNivel>();

        return GuardarPrefab(salida);
    }

    static GameObject CrearSprite(string nombre, Sprite sprite, int orden)
    {
        GameObject obj = new GameObject(nombre);
        SpriteRenderer render = obj.AddComponent<SpriteRenderer>();
        render.sprite = sprite;
        render.sortingOrder = orden;
        if (orden == OrdenObjetos) render.spriteSortPoint = SpriteSortPoint.Pivot;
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
        CrearImagen("IconoVida", canvas, arribaIzquierda, new Vector2(10, -10), new Vector2(18, 18), Color.white, SpriteDelAtlas("Item_Heart"));
        Image fondoBarra = CrearImagen("BarraVida", canvas, arribaIzquierda, new Vector2(34, -13), new Vector2(100, 12), new Color(0.1f, 0.08f, 0.12f, 0.9f), null);
        Image relleno = CrearImagen("Relleno", fondoBarra.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.85f, 0.2f, 0.25f), null);
        relleno.rectTransform.pivot = new Vector2(0, 0.5f);
        Estirar(relleno.rectTransform, 2);

        CrearImagen("IconoLlave", canvas, arribaIzquierda, new Vector2(10, -32), new Vector2(18, 18), Color.white, SpriteDelAtlas("Env_Key"));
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

    static Sprite SpriteDelAtlas(string nombre)
    {
        foreach (Object recurso in AssetDatabase.LoadAllAssetsAtPath(RutaPaquete + "Sprites/Atlas.png"))
            if (recurso is Sprite sprite && sprite.name == nombre) return sprite;

        Debug.LogError("No se encontró el sprite " + nombre + " en el atlas de Dungeon Tale");
        return null;
    }

    // Los archivos .ase (Aseprite) traen sus propios sprites y animaciones
    static Sprite PrimerSpriteDe(string archivoAse)
    {
        foreach (Object recurso in AssetDatabase.LoadAllAssetsAtPath(RutaPaquete + "Animations/" + archivoAse + ".ase"))
            if (recurso is Sprite sprite) return sprite;
        return null;
    }

    static RuntimeAnimatorController ControladorDe(string archivoAse)
    {
        foreach (Object recurso in AssetDatabase.LoadAllAssetsAtPath(RutaPaquete + "Animations/" + archivoAse + ".ase"))
            if (recurso is RuntimeAnimatorController controlador) return controlador;
        return null;
    }

    static AudioClip CargarAudio(string nombre)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + nombre + ".ogg");
    }
}
