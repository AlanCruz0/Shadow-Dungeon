# Apuntado con cursor · Daniel 1.3

WASD y las flechas controlan el movimiento. El cursor controla la dirección a la
que mira el personaje y hacia donde golpea la espada. Se puede caminar a la
izquierda y atacar a la derecha, o apuntar estando completamente quieto.

Clic izquierdo y Espacio ejecutan la misma acción. Cada nueva pulsación reinicia
el golpe, con daño, sonido y animación. Pulsar ambos en el mismo cuadro produce
un único golpe. Mantener pulsado no genera ataques automáticos.

La espada equipada muestra la orientación incluso fuera de un ataque. Cada
golpe toma la dirección del cursor al iniciarse; la siguiente pulsación permite
redirigirlo sin esperar a que termine la animación anterior.

Shift conserva la dirección de WASD/flechas al iniciar la esquiva. Si no se está
caminando, utiliza la última dirección de movimiento. Mover el cursor durante
una esquiva no curva ni cambia su recorrido.

## Implementación

`PlayerActor`, en `Assets/SprintDaniel/Runtime/CampaignActors.cs`, convierte la
posición del mouse en un rayo de la cámara e intersecta el plano del mundo 2D.
La dirección desde el personaje hasta ese punto se normaliza para orientar tanto
el área de daño como el arco y la estela de la espada.

El vector de caminar y la dirección de esquiva son independientes de la mira.
Cuando el cursor coincide con el centro del personaje se mantiene la última
dirección válida, evitando vectores nulos y giros inestables.

Los menús, la pausa y el mapa bloquean el ataque. Después de reanudar hay que
soltar las entradas de ataque pendientes para evitar arrastrar un clic del menú
a la partida. El teclado no es necesario para reconocer el clic del mouse.

La campaña ampliada, los enemigos, el jefe, la música y los efectos de 1.2 se
conservan. La rama de entrega sigue siendo `SPRINT-DANIEL-COMBATE-AUDIO`.

## Verificación

La exportación Windows terminó con cero errores. El recorrido del ejecutable
aprobó 122 comprobaciones, incluidas 19 nuevas de mouse y controles, con cero
errores. Se probaron orientación estando quieto, direcciones verticales y
diagonales, cursor sobre el personaje, ataque mientras se camina al lado
contrario, esquiva independiente, daño con clic, combinaciones rápidas con
Espacio y ausencia de golpes accidentales al usar la pausa y el mapa.

El informe está en `Docs/Validation/CampaignRuntimeChecks.json` y la captura de
la espada dirigida está en `Docs/Screenshots/combate.png`.
