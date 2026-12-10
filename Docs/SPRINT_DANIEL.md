# Sprint Daniel: el último juramento

Rama actual: SPRINT-DANIEL-COMBATE-AUDIO en AlanCruz0/Shadow-Dungeon.
Incluye la primera entrega SPRINT-DANIEL, publicada en DanSoryu/Shadow-Dungeon.
Base original de la campaña: 77688e2, rama nivel-1-entrada.

La implementación nueva vive en Assets/SprintDaniel, bajo el namespace
ShadowDungeon.SprintDaniel. Las escenas y scripts del juego anterior siguen
disponibles. La campaña tiene su propio menú y su propia clave de checkpoint.

## Objetivos de la presentación

| Objetivo | Implementación |
| --- | --- |
| Aventura 2D para PC con vista superior | Campaña de tres zonas y exportador para Windows |
| Movimiento en ocho direcciones | WASD/flechas, diagonal normalizada, cuerpo físico y colisiones |
| Espada, daño e invulnerabilidad | Área de impacto orientada, golpe por pulsación y un segundo de protección para el jugador |
| Enemigos | Sombra, Acechador, Vigía y Centinela; 41 enemigos en la campaña ampliada |
| Persecución | Búsqueda de caminos BFS sobre el mapa, con puertas y bloques como obstáculos |
| Tres cristales | Dos en Cripta, uno en Santuario; contador común a la campaña |
| Llave y puerta | La llave de Entrada se consume al abrir el paso oriental |
| Trampas | Doce losas de púas con reposo, aviso ámbar y fase de daño |
| Dos acertijos | Dos bloques sobre placas; secuencia de Luna, Sol y Estrella |
| Jefe | Mandoble, ondas, embestida y lluvia astral; tres fases y sellos destructibles |
| Menú, pausa, derrota y victoria | Interfaces independientes y desenlace condicionado a cristales y jefe |
| Extras | Esquiva, mapa descubierto, cofres de historia, partículas y checkpoint de jefe |

La duración de 10–15 minutos es un objetivo de balance, pendiente de medirse con
jugadores que desconocen las soluciones. Las pruebas automatizadas de progresión
no representan la duración de una partida humana.

## Diseño de niveles

La versión 1.2 amplía esta base a 28 salas. La distribución actual y los nuevos
objetivos se describen en [EXPANSION_1_2.md](EXPANSION_1_2.md). Los apartados
siguientes describen las salas centrales de la primera entrega.

### Entrada: el archivo de los guardianes

Cinco salas, 952 casillas transitables y cuatro Sombras. Paleta cálida, raíces,
restos del archivo y una cisterna seca. El umbral permite aprender los controles
sin combatir inmediatamente. La galería enseña la espada. Un ramal hacia el
archivo recompensa explorar con curación, un diario y una ruta alternativa a la
cisterna. Las primeras púas aparecen cerca de una pista que explica su aviso.
La llave del fondo abre la salida oriental.

### Cripta: el peso de los recuerdos

Seis salas y 1.204 casillas transitables. La iluminación azul diferencia este
espacio del anterior. El Acechador se presenta antes de los contrapesos y anuncia
su acometida. La cámara de placas ofrece espacio alrededor de los bloques y una
palanca de reinicio, por lo que un empuje equivocado no invalida la partida.
El primer cristal queda detrás de este acertijo. El segundo permanece velado
hasta derrotar a los guardianes del claustro. Un refugio lateral contiene curación
y una pista sobre los ataques del Custodio. La salida exige ambos cristales.

### Santuario: el juramento del Custodio

Cinco salas y 1.220 casillas transitables. Púrpura, metales y símbolos astrales.
Una inscripción explica la secuencia de los tres pedestales. Un error apaga las
runas y permite volver a intentarlo. La solución abre la cámara del tercer cristal.
El jardín opcional añade contexto sobre el juramento. Antes de la arena hay un
santuario de curación y reintento. La puerta exige los tres cristales y se cierra
cuando comienza el combate.

El Custodio anuncia las áreas de impacto antes de causar daño. Su mandoble fija
una zona que el jugador puede abandonar. Las ondas dejan huecos entre proyectiles.
Entre ataques hay una recuperación que permite responder con la espada.
Al quedar por debajo de la mitad de su vida añade una segunda onda desplazada.

## Arquitectura

- LevelDesign: geometría, salas, encuentros, pistas y objetos de cada zona.
- DungeonGame: mundo, navegación, progresión, cámara, iluminación y sonido.
- CampaignActors: base de combate, jugador y proyectiles.
- CampaignEnemies: cuatro roles enemigos, preparación, recuperación y ataques dirigidos.
- CustodianActor: cuatro patrones, tres fases y armadura de sellos destructibles.
- CampaignEffects: estelas, impactos por cuadros, ecos y animación corporal.
- DungeonFeature: puertas, trampas, bloques, placas, runas y coleccionables.
- CampaignUI: menú, HUD, mapa, lectura, pausa y desenlace.
- CampaignAudio: música persistente, fundidos, efectos simultáneos y volúmenes.
- CampaignState: cristales de la partida y checkpoint básico de zona.
- CampaignAssets: referencias serializadas a gráficos, animaciones, tiles y audio.
- CampaignBuilder: importación de recursos, generación de escenas, validación y exportación.
- CampaignRuntimeChecks: recorrido automatizado optativo en el ejecutable.

Se conservan la cámara propia y los textos de uGUI en lugar de incorporar
Cinemachine o TextMeshPro. Los efectos nuevos sí usan Particle System.
La versión 1.1 incorpora seis temas y 34 efectos sintetizados originales. Los efectos de Kenney se conservan como recursos heredados.
Bfxr y Audacity no son dependencias de ejecución.

## Controles

WASD/flechas: mover. Espacio: atacar. E: interactuar o empujar.
Shift: esquivar. Tab: mapa. Esc: pausa/cerrar lectura.
R: reintentar después de caer o desde pausa. M: menú desde pausa.

## Construcción y verificación

Editor de esta rama: Unity 6000.3.15f1, la versión LTS instalada en el equipo.
La dependencia URP se mantiene en 17.3.0. Se corrige la referencia al archivo
HLSL existente en el shader importado de Dungeon Tale.

En Unity:

1. Shadow Dungeon > Sprint Daniel > Construir campaña completa.
2. Abrir Assets/SprintDaniel/Scenes/SD_Menu.unity y presionar Play.
3. Shadow Dungeon > Sprint Daniel > Exportar Windows para generar el ejecutable.

El generador solo reemplaza las cuatro escenas de Assets/SprintDaniel/Scenes.
Los datos de las zonas se editan en LevelDesign.cs.

La validación de diseño comprueba conectividad de cada casilla, ubicación de
objetos y enemigos, puertas que realmente bloquean sus objetivos y el contenido
requerido de la campaña. Su informe se escribe en Logs/CampaignDesignChecks.txt.

El ejecutable puede verificar los sistemas reales con:

    .\Builds\Windows\ShadowDungeon.exe --campaign-self-test --campaign-capture --report-dir "C:\ruta\de\resultados"

Este modo se activa únicamente con el argumento explícito. Comprueba movimiento
enemigo, espada, daño, invulnerabilidad, llave, transiciones, empuje de bloques,
reinicio del acertijo, cristales protegidos por combate, secuencia de runas,
derrota, checkpoint y los dos patrones del Custodio. Conserva un informe JSON y,
con el segundo argumento, capturas de la ejecución.

Los argumentos de prueba no escriben checkpoints de usuario. La partida normal
recuerda la última zona; el checkpoint previo al jefe se conserva durante esa
partida. No implementa un inventario complejo ni un guardado completo del mundo.

## Prueba manual recomendada

- Recorrer los ramales opcionales y leer las pistas antes de resolver los acertijos.
- Empujar un bloque a una esquina y comprobar que la palanca lo recupera.
- Comprobar el aviso de púas y la esquiva de las acometidas.
- Perder antes del jefe y comprobar el reinicio de zona.
- Perder contra el jefe y comprobar el regreso al santuario.
- Completar la aventura, volver al menú y comenzar una partida nueva.
- Medir duración y ajustar dificultad con personas que no conocen el mapa.

## Créditos

Proyecto original del equipo Shadow Dungeon.
Gráficos: Dungeon Tale, de NullTale. Sonidos heredados y fuente: Kenney, CC0.
Música y efectos de la versión 1.1: composiciones y síntesis originales.
Los recursos conservan sus licencias y atribuciones originales.


## Resultado de la versión 1.3

Exportación de Windows: 0 errores. Comprobaciones de integración: 122 aprobadas, 0 errores.
El informe y las capturas de la ejecución se conservan en Docs/Validation y Docs/Screenshots.
La primera entrega (1.0) tenía 50 comprobaciones y la 1.1 tenía 74. La 1.2 amplía
la cobertura a mecanismos nuevos, avisos, cuatro roles enemigos, ataques simultáneos,
vasijas, recompensas, objetivos del HUD y las tres fases del Custodio.
La 1.2 aprobó 103 comprobaciones. La 1.3 añade 19 de apuntado con cursor, clic,
movimiento independiente, esquiva y cierre de menús; ver APUNTADO_CURSOR.md.
