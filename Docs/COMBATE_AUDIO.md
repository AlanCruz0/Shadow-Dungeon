# Combate, movimiento y audio · versión 1.1

Rama de entrega en AlanCruz0/Shadow-Dungeon: SPRINT-DANIEL-COMBATE-AUDIO.
Incluye la campaña del Sprint Daniel y sus tres zonas.

## Controles

El jugador se mueve en ocho direcciones. Las combinaciones de teclas se evalúan
en cada cuadro, por lo que W+D y D+W producen la misma diagonal. El vector se
normaliza para conservar la misma velocidad al caminar o esquivar en diagonal.
Las direcciones opuestas se cancelan.

Cada pulsación de Espacio inicia otro golpe inmediatamente, con su propio sonido,
área de impacto y reinicio del arco visual de la espada. Se eliminó el enfriamiento
del ataque y la breve inmunidad de los enemigos que impedía registrar golpes muy
próximos. La protección del jugador después de recibir daño se conserva.
Mantener Espacio pulsado no genera ataques automáticos: se requiere pulsar de nuevo.

## Banda sonora

Seis piezas originales, con melodía, armonía, bajo y percusión según su ambiente:

- Menú: presentación melancólica del juramento.
- Entrada: cuerdas pulsadas y ritmo de exploración.
- Cripta: campanas y ambiente más espaciado.
- Santuario: arpegios y timbres de cristal.
- Custodio: ritmo de combate.
- Custodio en segunda fase: arreglo más intenso del mismo tema.

Las transiciones usan dos pistas con fundido cruzado. La segunda fase mantiene
la posición musical del combate para evitar un salto de ritmo. El director de
audio persiste entre escenas y reduce la música durante la pausa y las lecturas.
La música se importa en streaming con compresión Vorbis.

## Efectos

34 archivos nuevos para espada, impactos, metal, daño, muertes, pociones, llave,
cristales, cofre, piedra, placas, runas, error, acertijo resuelto, portal, esquiva,
avisos de enemigos, ataques del jefe, victoria, derrota, botones y páginas.

La espada y los impactos tienen variantes. Un conjunto de 16 voces permite
superponer los efectos, conservando las colas de los sonidos al atacar deprisa.
Pociones, cristales, puertas, placas y cofres disparan sus efectos correspondientes
en la lógica real del juego.

El menú y la pausa tienen controles independientes para música y efectos.
Los volúmenes se recuerdan entre sesiones y pueden ponerse a cero.

## Autoría y regeneración

La música y los efectos nuevos se generaron mediante síntesis y composiciones
originales. No emplean grabaciones ni composiciones de terceros. Los gráficos y
los sonidos heredados conservan sus créditos originales.

Los másteres WAV están en Assets/SprintDaniel/Audio. El catálogo contiene duración,
pico, nivel RMS, tamaño y número de muestras recortadas de cada archivo.

Para regenerarlos se utiliza Tools/generate_campaign_audio.py, con Python y las
dependencias de Tools/requirements-audio.txt. Python no es necesario para jugar.
El generador crea los WAV antes de ejecutar CampaignBuilder en Unity.

## Verificación

El recorrido de integración incluye ambas órdenes de pulsación para la diagonal,
las flechas, la velocidad normalizada, direcciones opuestas, pulsaciones rápidas
de Espacio, daño repetido, reinicio del arco, sonidos por evento, volúmenes y cambios
de música al viajar o activar el jefe. El informe actualizado está en Docs/Validation.

Resultado de la versión 1.1 en Windows: 74 comprobaciones aprobadas, 0 errores. Se verificaron también
los deslizadores de volumen y se conservó una captura en Docs/Screenshots/sonido.png.
El catálogo de los 40 archivos de audio registra cero muestras recortadas.
La expansión 1.2 amplía el recorrido a 103 comprobaciones; ver EXPANSION_1_2.md.
