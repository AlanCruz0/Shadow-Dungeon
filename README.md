# Shadow Dungeon

Aventura corta de mazmorras en 2D, vista desde arriba, hecha en Unity 6 (6000.3.24f1) con C#.

## Cómo jugar

Abre `Assets/Scenes/Menu.unity` y presiona Play. El botón **Jugar** lleva al último nivel en el que se quedó el jugador
(se guarda con `PlayerPrefs` al entrar a cada nivel); la primera vez empieza en el Nivel 1.

## Nivel 1: Entrada

El recorrido tiene cuatro salas:

1. **Inicio**: letrero con los controles.
2. **Combate**: una Sombra lenta que patrulla y persigue al jugador.
3. **Sala de la llave**: dos Sombras que vigilan la llave y la puerta cerrada.
4. **Salida**: la escalera que baja a la Cripta (Nivel 2).

| Tecla | Acción |
|---|---|
| WASD o flechas | Moverse (cuatro direcciones) |
| Espacio | Atacar con la espada |
| E | Interactuar (abrir puertas) |
| Esc | Pausa |
| R | Reintentar (al perder o en pausa) |
| M | Volver al menú (en pausa) |
| Enter | Continuar (al terminar el nivel) |

## Regenerar el nivel

El mapa del nivel está escrito como texto en `Assets/Editor/ConstructorNivel1.cs`.
Después de cambiarlo, usa el menú **Shadow Dungeon > Construir Nivel 1**.
Al regenerarlo se reemplazan la escena y los prefabs, así que se pierden los cambios hechos a mano en ellos.

Muros y pisos usan los *Rule Tiles* de Dungeon Tale (cada casilla elige su sprite según sus vecinas).
Las colisiones están en un tilemap invisible aparte (`Colisiones`), con una casilla sólida por muro.

## Estructura

- `Assets/Scripts/Jugador`: movimiento, ataque y vida.
- `Assets/Scripts/Enemigos`: la Sombra.
- `Assets/Scripts/Objetos`: llave, puerta bloqueada, letreros, antorchas y salida.
- `Assets/Scripts/Juego`: pausa, victoria, derrota, mensajes y cámara.
- `Assets/Scripts/Interfaz`: HUD (barra de vida y llaves) y menú principal.
- `Assets/Tileset/Dungeon Tale`: paquete de gráficos (sprites, tiles y animaciones de Aseprite).

## Créditos

- Gráficos: [Dungeon Tale - Fantasy RPG Sprites FX Tileset](https://assetstore.unity.com/packages/2d/environments/dungeon-tale-fantasy-rpg-sprites-fx-tileset-296458), de NullTale (Unity Asset Store, gratuito, EULA estándar de la Asset Store).
  Esa licencia no permite publicar el paquete, así que este repositorio debe mantenerse privado; cada integrante puede agregarlo gratis a su cuenta.
- Sonidos y fuente: [Kenney](https://kenney.nl), licencia CC0 (RPG Audio, Impact Sounds, Interface Sounds, Music Jingles y Kenney Fonts).
