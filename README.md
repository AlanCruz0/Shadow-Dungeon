# Shadow Dungeon · El último juramento

Campaña de aventura 2D para Windows, hecha con Unity 6 y C#. Rama **SPRINT-DANIEL-COMBATE-AUDIO** en **AlanCruz0/Shadow-Dungeon**, desarrollada por DanSoryu sobre la campaña del Sprint Daniel.

Meraz, aprendiz de guardián, queda atrapado tras romperse un sello antiguo. Para regresar debe atravesar la Entrada, recuperar dos cristales en la Cripta y encontrar el último en el Santuario, donde lo espera el Custodio.

## Jugar

**[Descargar el juego para Windows · Daniel 1.3](https://github.com/AlanCruz0/Shadow-Dungeon/releases/download/sprint-daniel-v1.3.0/ShadowDungeon-Daniel-v1.3-Windows.zip)**

Descomprimir todo el ZIP y abrir **ShadowDungeon.exe**. No hace falta instalar
Unity ni descargar el código. Conservar todas las carpetas y bibliotecas junto
al ejecutable. [Notas y archivos de la versión](https://github.com/AlanCruz0/Shadow-Dungeon/releases/tag/sprint-daniel-v1.3.0).

Abrir **Assets/SprintDaniel/Scenes/SD_Menu.unity** y presionar Play.

Para ejecutar sin Unity, abrir **ShadowDungeon.exe** dentro de la carpeta Windows exportada. Hay que conservar junto al ejecutable las carpetas ShadowDungeon_Data y MonoBleedingEdge y las bibliotecas incluidas en la distribución.

Editor configurado: **Unity 6000.3.15f1**. URP 17.3.0 e Input System 1.20.0.

| Control | Acción |
| --- | --- |
| WASD / flechas | Movimiento en ocho direcciones, con diagonal normalizada |
| Mouse | Apuntar independientemente del movimiento |
| Clic izquierdo / Espacio | Un golpe hacia el cursor por cada pulsación, sin enfriamiento |
| E | Leer, abrir, activar y empujar bloques |
| Shift | Esquiva en la dirección del movimiento, con recuperación |
| Tab | Mapa de la zona descubierta |
| Esc | Pausa y cierre de lectura/mapa |
| R | Reintentar tras la derrota o desde pausa |
| M | Volver al menú desde pausa |

Llaves, cristales y frascos de curación se recogen al acercarse. El menú permite iniciar una aventura nueva o continuar desde la última zona visitada. El santuario previo al jefe guarda un punto de reintento durante la partida.

## Apuntado con cursor · versión 1.3

El personaje y la espada apuntan hacia el cursor, incluso estando quieto o
caminando en sentido contrario. Clic izquierdo y Espacio ejecutan el mismo golpe;
cada pulsación reinicia la animación y permite cambiar de objetivo inmediatamente.
La esquiva sigue las teclas de movimiento y conserva su rumbo durante el impulso.
Se conservan las diagonales normalizadas y la protección al recibir daño.

[Controles y funcionamiento del apuntado](Docs/APUNTADO_CURSOR.md)

Hay seis temas musicales: menú, Entrada, Cripta, Santuario y dos fases del Custodio. Los efectos diferencian impactos, muertes, pociones, cristales, puertas y acertijos. Música y efectos se ajustan por separado desde **Sonido** en el menú o la pausa.

[Detalles del combate y del audio](Docs/COMBATE_AUDIO.md)

## La campaña

La versión **1.2** amplía el recorrido a **28 salas y 41 enemigos**. La Entrada
añade dos faros y una bóveda; la Cripta incorpora válvulas y un acueducto con
brasas; el Santuario añade sellos astrales, un observatorio y un atajo de regreso.
Hay vasijas rompibles, recuerdos opcionales y manantiales de curación de un uso.

Sombras, Acechadores, Vigías a distancia y Centinelas con martillo se distribuyen
en encuentros. Atacan como máximo dos enemigos a la vez en la Entrada y tres en
las otras zonas. El Custodio tiene cuatro patrones y tres fases, con dos sellos
destructibles que reducen el daño durante la segunda fase.

Las instrucciones, etiquetas y avisos de ataque tienen recuadros oscuros. El
combate añade estelas, impactos animados, movimiento de armas, reacción al golpe,
ecos de esquiva, barras de vida enemiga y disolución al morir.

[Diseño y dinámicas de la expansión 1.2](Docs/EXPANSION_1_2.md)

- **Entrada · El archivo de los guardianes:** introducción segura, galería, archivo y cisterna conectados con el depósito, taller y bóveda de la llave. Los dos faros abren la galería oriental.
- **Cripta · El peso de los recuerdos:** dos contrapesos abren el primer relicario; un encuentro protege el segundo cristal. Dos válvulas abren el acueducto hasta el campanario. El osario ofrece un desvío opcional.
- **Santuario · El juramento del Custodio:** Luna, Sol y Estrella abren la ruta de los espejos. Los sellos astrales conducen al observatorio del último cristal; liberar sus guardianes abre el regreso al checkpoint del jefe.

Las Sombras patrullan y persiguen por rutas transitables. Los Acechadores añaden una acometida con aviso, los Vigías disparan y los Centinelas usan un martillo. El Custodio combina mandoble, ondas, embestida y lluvia astral. La victoria exige los tres cristales y derrotar al jefe.

Las zonas tienen recorridos definidos, iluminación y paletas diferentes, pistas de historia, ramales opcionales, trampas anunciadas y recuperaciones para evitar bloqueos del progreso. La duración y dificultad de la expansión todavía requieren pruebas con jugadores nuevos.

## Capturas del ejecutable

![La Entrada](Docs/Screenshots/entrada.png)

![La Cripta](Docs/Screenshots/cripta.png)

![El Santuario](Docs/Screenshots/santuario.png)

![El acueducto de la expansión](Docs/Screenshots/acueducto.png)

![Estela de espada e impacto animado](Docs/Screenshots/combate.png)

## Proyecto y construcción

La campaña nueva está en **Assets/SprintDaniel**. Los mapas y encuentros se editan en **Runtime/LevelDesign.cs** y **Runtime/LevelDesign.Expansion.cs**. El namespace propio evita colisiones con los scripts anteriores.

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

Versión 1.3 verificada en el ejecutable de Windows: **122 comprobaciones aprobadas,
0 errores**. El informe está en Docs/Validation/CampaignRuntimeChecks.json.
Incluye faros, válvulas, brasas, observatorio, vasijas, el límite real de ataques
simultáneos, las tres fases del jefe y los cuatro patrones, además de los
sistemas de combate, movimiento y audio de la versión anterior.
La cobertura de 1.3 añade mira en reposo, movimiento opuesto al golpe, clic y
Espacio alternados, daño dirigido, esquiva independiente y clics en la pausa.

## Créditos

Proyecto original: equipo Shadow Dungeon, con José Ángel Meraz Balderas, Tomas Eduardo Villegas Gomez, Oswaldo Nuñez Marrero, Daniel Eduardo Dominguez Montoya y Alan Cruz Martinez.

- Gráficos: [Dungeon Tale - Fantasy RPG Sprites FX Tileset](https://assetstore.unity.com/packages/2d/environments/dungeon-tale-fantasy-rpg-sprites-fx-tileset-296458), de NullTale. Se conservan los recursos y atribuciones del proyecto original.
- Fuente y sonidos de la versión inicial: [Kenney](https://kenney.nl), CC0.
- Banda sonora y 34 efectos de este sprint: composiciones y síntesis originales. Motor: Unity.
