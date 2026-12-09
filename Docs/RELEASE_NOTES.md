# Shadow Dungeon · Expansión Daniel 1.2

Campaña ampliada de tres zonas para Windows: Entrada, Cripta y Santuario.

- 28 salas y 6.987 casillas transitables: más del doble de superficie que la
  primera campaña. Doce salas nuevas con objetivos y rutas de exploración.
- Faros para abrir la bóveda de la llave, válvulas y acueducto con brasas,
  sellos astrales, observatorio custodiado y un atajo de regreso al santuario.
- 41 enemigos de cuatro roles: Sombra, Acechador, Vigía a distancia y Centinela
  con martillo. Límite de ataques simultáneos y recuperación entre ofensivas.
- Custodio con cuatro patrones, tres fases y dos sellos destructibles.
- Vasijas rompibles, curación distribuida, manantiales de un uso y recuerdos.
- Instrucciones y avisos dentro de recuadros oscuros, con etiquetas más grandes.
- Estelas de espada, impactos por cuadros, movimiento de armas, reacción al daño,
  barras de vida, disolución de enemigos y ecos al esquivar.
- Se conservan los golpes por pulsación sin espera, movimiento diagonal,
  seis temas musicales, 34 efectos y volúmenes independientes.

## Ejecutar

Descomprimir el ZIP completo y abrir ShadowDungeon.exe. Conservar las carpetas y
bibliotecas que lo acompañan. Para jugar no se necesita instalar Unity ni Python.

WASD/flechas: moverse. Espacio: atacar en cada pulsación. E: interactuar.
Shift: esquivar. Tab: mapa. Esc: pausa. Sonido: volúmenes y prueba de efecto.

## Código y verificaciones

Rama SPRINT-DANIEL-COMBATE-AUDIO del repositorio original AlanCruz0/Shadow-Dungeon.
Las entregas anteriores están incluidas en esta rama.

Unity 6000.3.15f1. El repositorio incluye el informe del recorrido de integración
en Docs/Validation, capturas del ejecutable y el catálogo técnico de audio.
El generador de la música y los efectos está en Tools/generate_campaign_audio.py.
Exportación Windows: 0 errores. Integración: 103 comprobaciones aprobadas,
0 errores. Se verificaron también la integridad del ZIP y su copia en Descargas.

La duración de los recorridos ampliados y su dificultad todavía deben medirse
con jugadores nuevos. Las comprobaciones de integración verifican sistemas y
progresión; no sustituyen esas pruebas de balance.

Gráficos: Dungeon Tale, de NullTale. Fuente y efectos heredados: Kenney (CC0).
Música y efectos nuevos: composiciones y síntesis originales, sin muestras de
terceros. Créditos completos en el juego y el repositorio.
