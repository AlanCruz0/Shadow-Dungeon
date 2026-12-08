# Shadow Dungeon · El último juramento

Campaña de aventura 2D para Windows, hecha con Unity 6 y C#. Rama **SPRINT-DANIEL-COMBATE-AUDIO** en **AlanCruz0/Shadow-Dungeon**, desarrollada por DanSoryu sobre la campaña del Sprint Daniel.

Meraz, aprendiz de guardián, queda atrapado tras romperse un sello antiguo. Para regresar debe atravesar la Entrada, recuperar dos cristales en la Cripta y encontrar el último en el Santuario, donde lo espera el Custodio.

## Jugar

Abrir **Assets/SprintDaniel/Scenes/SD_Menu.unity** y presionar Play.

Para ejecutar sin Unity, abrir **ShadowDungeon.exe** dentro de la carpeta Windows exportada. Hay que conservar junto al ejecutable las carpetas ShadowDungeon_Data y MonoBleedingEdge y las bibliotecas incluidas en la distribución.

Editor configurado: **Unity 6000.3.15f1**. URP 17.3.0 e Input System 1.20.0.

| Control | Acción |
| --- | --- |
| WASD / flechas | Movimiento en ocho direcciones, con diagonal normalizada |
| Espacio | Un nuevo golpe por cada pulsación, sin enfriamiento |
| E | Leer, abrir, activar y empujar bloques |
| Shift | Esquiva breve con recuperación |
| Tab | Mapa de la zona descubierta |
| Esc | Pausa y cierre de lectura/mapa |
| R | Reintentar tras la derrota o desde pausa |
| M | Volver al menú desde pausa |

Llaves, cristales y frascos de curación se recogen al acercarse. El menú permite iniciar una aventura nueva o continuar desde la última zona visitada. El santuario previo al jefe guarda un punto de reintento durante la partida.

## Combate y audio · versión 1.1

Cada pulsación de Espacio reinicia el golpe y su animación. El personaje puede moverse y atacar en diagonal a velocidad normal. Se conserva la protección del jugador al recibir daño.

Hay seis temas musicales: menú, Entrada, Cripta, Santuario y dos fases del Custodio. Los efectos diferencian impactos, muertes, pociones, cristales, puertas y acertijos. Música y efectos se ajustan por separado desde **Sonido** en el menú o la pausa.

[Detalles del combate y del audio](Docs/COMBATE_AUDIO.md)

## La campaña

- **Entrada · El archivo de los guardianes:** introducción segura, galería de combate, un archivo opcional, la cisterna y una puerta que consume la llave.
- **Cripta · El peso de los recuerdos:** dos bloques sobre placas abren el primer relicario. El segundo cristal permanece protegido por un encuentro de combate. Un refugio permite prepararse antes de las trampas de la salida.
- **Santuario · El juramento del Custodio:** una inscripción revela el orden de Luna, Sol y Estrella. Tras reunir el último cristal se abre la arena del jefe, con curación y checkpoint antes de entrar.

Las Sombras patrullan y persiguen por rutas transitables. Los Acechadores añaden una acometida con aviso. El Custodio combina mandobles anunciados y ondas radiales, con una segunda fase al perder la mitad de su vida. La victoria exige los tres cristales y derrotar al jefe.

Las zonas tienen recorridos definidos, iluminación y paletas diferentes, pistas de historia, ramales opcionales, trampas anunciadas y recuperaciones para evitar bloqueos del progreso. La duración de 10–15 minutos es un objetivo de balance que todavía requiere pruebas con jugadores nuevos.

## Capturas del ejecutable

![La Entrada](Docs/Screenshots/entrada.png)

![La Cripta](Docs/Screenshots/cripta.png)

![El Santuario](Docs/Screenshots/santuario.png)

## Proyecto y construcción

La campaña nueva está en **Assets/SprintDaniel**. Los mapas y encuentros se editan en **Runtime/LevelDesign.cs**. El namespace propio evita colisiones con los scripts anteriores.

En Unity:

1. **Shadow Dungeon > Sprint Daniel > Construir campaña completa** genera los recursos y cuatro escenas.
2. **Shadow Dungeon > Sprint Daniel > Validar diseño y progresión** comprueba conectividad, objetivos y puertas.
3. **Shadow Dungeon > Sprint Daniel > Exportar Windows** crea Builds/Windows/ShadowDungeon.exe.

El generador reemplaza únicamente las escenas generadas de Assets/SprintDaniel/Scenes. Las escenas originales Menu y Nivel1_Entrada siguen disponibles y permanecen incluidas al final de la configuración de compilación.

[Diseño, arquitectura y cobertura de la presentación](Docs/SPRINT_DANIEL.md)

[Documentación de la versión original](Docs/LEGACY_README.md)

## Pruebas

La campaña incorpora comprobaciones de integración que se activan únicamente con argumentos explícitos:

    ShadowDungeon.exe --campaign-self-test --campaign-capture --report-dir "C:/resultados"

Se verifican las diagonales en ambos órdenes de pulsación, el spam de espada, los efectos y cambios de música, la persecución, el alcance de la espada, daño e invulnerabilidad, llave y puerta, transiciones entre zonas, empuje de los bloques y reinicio, cristales protegidos por enemigos, orden de runas, derrota, checkpoint, patrones del jefe y victoria final.

La validación escribe un informe JSON. El argumento de capturas requiere ejecutar con una ventana visible para que Windows dibuje el juego. Las comprobaciones no escriben el checkpoint del usuario. El modo normal de juego no activa estas pruebas.

Versión 1.1 verificada en el ejecutable de Windows: **74 comprobaciones aprobadas,
0 errores**. El informe está en Docs/Validation/CampaignRuntimeChecks.json.

## Créditos

Proyecto original: equipo Shadow Dungeon, con José Ángel Meraz Balderas, Tomas Eduardo Villegas Gomez, Oswaldo Nuñez Marrero, Daniel Eduardo Dominguez Montoya y Alan Cruz Martinez.

- Gráficos: [Dungeon Tale - Fantasy RPG Sprites FX Tileset](https://assetstore.unity.com/packages/2d/environments/dungeon-tale-fantasy-rpg-sprites-fx-tileset-296458), de NullTale. Se conservan los recursos y atribuciones del proyecto original.
- Fuente y sonidos de la versión inicial: [Kenney](https://kenney.nl), CC0.
- Banda sonora y 34 efectos de este sprint: composiciones y síntesis originales. Motor: Unity.
