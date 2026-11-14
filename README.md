# Shadow Dungeon

Aventura corta de mazmorras en 2D, vista desde arriba, hecha en Unity 6 (6000.3.24f1) con C#.

## Nivel 1: Entrada

Abre `Assets/Scenes/Nivel1_Entrada.unity` y presiona Play.

El recorrido tiene cuatro salas:

1. **Inicio**: letrero con los controles.
2. **Combate**: una Sombra lenta que patrulla y persigue al jugador.
3. **Sala de la llave**: dos Sombras que vigilan la llave y la puerta cerrada.
4. **Salida**: la puerta que lleva a la Cripta (Nivel 2).

| Tecla | Acción |
|---|---|
| WASD o flechas | Moverse (cuatro direcciones) |
| Espacio | Atacar con la espada |
| E | Interactuar (abrir puertas) |
| Esc | Pausa |
| R | Reintentar (al perder o en pausa) |
| Enter | Continuar (al terminar el nivel) |

## Regenerar el nivel

El mapa del nivel está escrito como texto en `Assets/Editor/ConstructorNivel1.cs`.
Después de cambiarlo, usa el menú **Shadow Dungeon > Construir Nivel 1**.
Al regenerarlo se reemplazan la escena, los tiles y los prefabs, así que se pierden los cambios hechos a mano en ellos.

## Estructura

- `Assets/Scripts/Jugador`: movimiento, ataque y vida.
- `Assets/Scripts/Enemigos`: la Sombra.
- `Assets/Scripts/Objetos`: llave, puerta bloqueada, letreros y salida.
- `Assets/Scripts/Juego`: pausa, victoria, derrota, mensajes y cámara.
- `Assets/Scripts/Interfaz`: HUD (barra de vida y llaves).

## Créditos

Recursos de [Kenney](https://kenney.nl) con licencia CC0 (dominio público):
Tiny Dungeon, Pixel Platformer (llave, letrero y corazón), RPG Audio, Impact Sounds, Interface Sounds, Music Jingles y Kenney Fonts.
