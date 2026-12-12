# Expansión de campaña · Sprint Daniel 1.2

La campaña pasa de 16 a 28 salas y de 12 a 41 enemigos colocados a mano.
Los recorridos conservan su identidad y añaden objetivos antes de avanzar.
Las casillas transitables pasan de 3.376 a 6.987, un incremento del 107 %.

## Zonas

| Zona | Salas | Enemigos | Mecánica nueva |
| --- | ---: | ---: | --- |
| Entrada | 9 | 13 | Encender dos faros para alcanzar la bóveda de la llave |
| Cripta | 10 | 16 | Abrir dos válvulas, cruzar las brasas del acueducto y subir al campanario |
| Santuario | 9 | 12 | Encender sellos astrales, liberar el observatorio y abrir el regreso por el claustro |

El depósito y el taller se conectan con el archivo y la cisterna para formar un
circuito de exploración. El osario ofrece un desvío con recompensa; el campanario
se convierte en la salida de la Cripta. El patio de duelistas introduce al
Centinela antes del observatorio.

Se añaden vasijas rompibles con la espada, gotas de curación, recuerdos opcionales,
manantiales de un uso y rejillas de brasas con aviso y pausas seguras. Los
recuerdos conservan su registro al reintentar para evitar contarlos dos veces.
Los nuevos decorados usan más personajes, objetos, plantas, símbolos y animaciones del
tileset Dungeon Tale que ya forma parte del proyecto.

## Combate y dificultad

- Sombra: 8 de vida, ataque cercano con aviso y recuperación.
- Acechador: 6 de vida, acometida dirigida con trayectoria anunciada.
- Vigía: 6 de vida, mantiene distancia y fija su puntería antes de disparar.
- Centinela: 12 de vida, martillo lento con aviso más largo y recuperación.

Los ataques simultáneos se limitan a dos en la Entrada y tres en las otras zonas.
Los golpes interrumpen la preparación de los enemigos. El jugador conserva seis
puntos de vida, un segundo de protección tras recibir daño, esquiva y ataques
por pulsación sin enfriamiento. Las diagonales siguen normalizadas.

El Custodio tiene 72 de vida y cuatro patrones: mandoble, ondas con huecos,
embestida de trayectoria fija y lluvia de tres marcas astrales. En el segundo
tercio de vida aparecen dos sellos: cada uno se rompe con tres golpes y ambos
reducen el daño al jefe hasta destruirlos. El último tercio añade mandobles
encadenados, movimiento más rápido y ondas más veloces. Todos los patrones
conservan aviso y recuperación.

La cantidad de enemigos aumenta junto al tamaño de los recorridos. El límite de
ataques, los avisos, los pilares y la curación distribuida buscan una dificultad
moderada. La duración y el balance con jugadores nuevos todavía deben medirse.

## Legibilidad y animación

Las instrucciones contextuales, los avisos del jefe, los controles y las etiquetas
de mecanismos tienen un fondo oscuro. La lectura se presenta dentro de un marco.
Las estelas diferencian el ataque del jugador y los enemigos; los impactos usan
animación por cuadros. Hay preparación y movimiento del arma, reacción al golpe,
desaparición de enemigos, balanceo al caminar y ecos durante la esquiva y la
embestida. Los enemigos muestran su vida al recibir daño.

## Código

- `LevelDesign.Expansion.cs`: salas, encuentros y objetos añadidos.
- `CampaignEnemies.cs`: cuatro roles, preparación, ataques y recuperación.
- `CustodianActor.cs`: patrones, tres fases y armadura de sellos.
- `CampaignEffects.cs`: estelas, marcas, impactos, ecos y animación corporal.
- `DungeonFeature.cs`: faros, válvulas, brasas, vasijas, recuerdos y manantiales.
- `CampaignUI.cs`: recuadros, lectura y avisos de combate.

La banda sonora y los controles de volumen de la versión 1.1 se conservan.
La rama de entrega es `SPRINT-DANIEL-COMBATE-AUDIO` en el repositorio original.

## Verificación de la entrega

Unity 6000.3.15f1 exportó Windows sin errores. El recorrido del ejecutable aprobó
103 comprobaciones, con cero errores registrados. Incluye una prueba real de
tres Vigías que respeta el máximo de dos ataques simultáneos, rutas físicas al
abrir los mecanismos, los cuatro patrones en las fases del jefe y su armadura.

El informe está en `Docs/Validation/CampaignRuntimeChecks.json`. Las capturas en
`Docs/Screenshots` muestran el ejecutable, los textos dentro de recuadros, la
espada, el acueducto, el observatorio y los sellos del Custodio. La integridad del
ZIP y de todos los archivos de la carpeta jugable en Descargas fue verificada.
