# Shadow Dungeon · Sprint Daniel 1.1

Movimiento en ocho direcciones, espada por pulsación y nueva banda sonora para
la campaña de tres zonas: Entrada, Cripta y Santuario.

- Cada pulsación de Espacio ejecuta otro golpe y reinicia la animación, sin esperar
  a que termine el anterior. Cada golpe puede causar daño y reproduce su sonido.
- WASD y flechas permiten caminar en diagonal sin aumentar la velocidad. El orden
  en que se pulsan las teclas no cambia el resultado.
- Seis temas originales para menú, exploración y las dos fases del Custodio, con
  transiciones suaves entre escenas.
- 34 efectos nuevos para espada, impactos, muertes, curación, cristales, puertas,
  acertijos, cofres y ataques del jefe.
- Controles independientes de música y efectos desde el menú y la pausa.
- Se conserva la campaña completa: tres cristales, dos acertijos, dos tipos de
  enemigos, doce trampas, mapa, esquiva, checkpoint y jefe con dos patrones.

## Ejecutar

Descomprimir el ZIP completo y abrir ShadowDungeon.exe. Conservar las carpetas y
bibliotecas que lo acompañan. Para jugar no se necesita instalar Unity ni Python.

WASD/flechas: moverse. Espacio: atacar en cada pulsación. E: interactuar.
Shift: esquivar. Tab: mapa. Esc: pausa. Sonido: volúmenes y prueba de efecto.

## Código y verificaciones

Rama SPRINT-DANIEL-COMBATE-AUDIO del repositorio original AlanCruz0/Shadow-Dungeon.
La entrega anterior SPRINT-DANIEL está incluida en esta rama.

Unity 6000.3.15f1. El repositorio incluye el informe del recorrido de integración
en Docs/Validation, capturas del ejecutable y el catálogo técnico de audio.
El generador de la música y los efectos está en Tools/generate_campaign_audio.py.
Exportación Windows: 0 errores. Recorrido de integración: 74 comprobaciones
aprobadas y 0 errores.

La duración de 10–15 minutos es un objetivo de balance que requiere medirse con
jugadores nuevos. El ataque libre cambia la dificultad; conviene recoger sus
comentarios antes de ajustar la vida de los enemigos.

Gráficos: Dungeon Tale, de NullTale. Fuente y efectos heredados: Kenney (CC0).
Música y efectos nuevos: composiciones y síntesis originales, sin muestras de
terceros. Créditos completos en el juego y el repositorio.
