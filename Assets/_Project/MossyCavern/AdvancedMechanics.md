# Habilidades, combate y rutas

Escena activa: `Assets/_Project/Scenes/MossyCavernPlayable.unity`.
Copia anterior: `Assets/_Project/Scenes/Backups/MossyCavern_BeforeAbilities.unity`.

## Controles

Haz clic en **Game** después de pulsar Play. La introducción dura 4,2 segundos.

| Acción | Teclado / ratón | Mando |
| --- | --- | --- |
| Mover | A/D, izquierda/derecha | Stick izquierdo / cruceta |
| Salto / doble salto | Espacio, W, arriba | A / Cruz |
| Dash | Shift izquierdo o K | B / Círculo |
| Melee | J | X / Cuadrado |
| Mostrar trayectoria y apuntar | Mantener botón derecho o Q; mover ratón | LT + stick derecho |
| Lanzar proyectil | Botón izquierdo o F | RT |
| Activar interruptor cercano | E | Y / Triángulo |
| Reiniciar jugador y mundo | R | View / Select |

Los controles también se muestran en el HUD y se imprimen en la consola al iniciar.

## Habilidades y salud

- Un salto desde suelo y un segundo salto aéreo; se recargan al aterrizar.
  El tercer salto se rechaza. Se conservan coyote time y buffer de salto.
- Dash horizontal: velocidad 16, duración 0,17 s, cooldown 0,85 s.
  Anula temporalmente la gravedad y concede invulnerabilidad, sin atravesar paredes.
- Melee: hitbox temporal de 0,14 s, cooldown 0,35 s, un punto de daño.
  Cada objetivo recibe como máximo un impacto por ataque, aunque tenga varios colliders.
- Orbe: impulso real sobre un Rigidbody2D de masa 0,25; velocidad inicial 10,
  escala de gravedad 1,4, radio 0,12 y sin amortiguación. Dos puntos de daño.
- Jugador: 5 puntos de salud. Slimes: 3. Rocas: 2.
  Daño de contacto, retroceso, destello e invulnerabilidad tras impacto.
- Los enemigos se encogen y desaparecen al morir. Las rocas pierden su collider
  y su imagen al romperse. R restaura salud, enemigos, rocas, rutas e interruptor.
- Espinas y caídas restan salud y devuelven al inicio; al agotar la salud se
  restaura la vitalidad para poder seguir jugando.

## Trayectoria predictiva

`CavernTrajectoryPredictor` mantiene una **PhysicsScene2D local aislada**.
Replica las formas de colisión del nivel, reinicia un cuerpo fantasma y aplica
el mismo impulso, masa, gravedad y `Time.fixedDeltaTime` del proyectil real.
No adelanta ni modifica la simulación de la escena jugable.
Al desactivar el predictor se destruyen explícitamente sus cuerpos y formas
ocultos antes de descargar el mundo local; al reactivarlo se reconstruye.

El LineRenderer muestra las muestras del solver y termina en el primer impacto,
marcado por un anillo. Las rutas de los WaypointFollower también se evalúan a
tiempos futuros para anticipar plataformas y slimes en movimiento. No se usan
colliders del jugador, hitboxes melee ni otros proyectiles como obstáculos.

La previsión se recalcula mientras se apunta y al disparar. Es una predicción
del estado actual: daño, knockback, destrucción de obstáculos o activar el sello
pueden cambiar el futuro y requieren una nueva evaluación. No se promete una
trayectoria inmutable frente a intervenciones posteriores.

La captura de edición utiliza la misma integración semiimplícita a paso fijo,
con obstáculos en sus posiciones actuales. La vista previa durante el juego
usa el solver físico real y las rutas futuras.

## Waypoints e interacción

- Cinco rutas bajo `Advanced Gameplay/Waypoint Routes`.
- Tres slimes patrullan, animados con los sprites Green/Orange del paquete.
- Dos plataformas existentes se mueven mediante Rigidbody2D cinemáticos.
  El controlador incorpora la velocidad de soporte para transportar al jugador.
- `WaypointPath`: puntos Transform, ping-pong o loop cerrado, interpolación suave.
  Los puntos y segmentos se ven con Gizmos en Scene.
- `WaypointFollower`: la misma evaluación de ruta sirve para enemigos,
  plataformas y simulación predictiva. Sus parámetros están en el Inspector.
- Dos rocas rompibles en el recorrido central y final.
- Un interruptor en el banco de salida abre la barrera rúnica con E al estar cerca.

Los nuevos sprites y prefabs están dentro de `_Project/MossyCavern`;
no se modificaron los originales de `ThirdParty` ni la matriz global de colisiones.

## Prueba mediante MCP

En Play Mode:

```csharp
return MossyCavern.Editor.CavernAdvancedSmokeTest.Start();
```

Consultar el resultado cuando termine:

```csharp
return MossyCavern.Editor.CavernAdvancedSmokeTest.Status();
```

El informe se guarda automáticamente en
`Captures/MossyCavern/AdvancedSmokeTest.json`. Comprueba saltos, dash, cooldown,
invulnerabilidad, daño, retroceso, cinco seguidores de rutas, transporte sobre
plataforma, melee, muerte por proyectil, trayectoria física real frente a la
predicción, LineRenderer, rocas, interruptor y reinicio del mundo.
También comprueba reaparición por daño letal y limpieza/recreación del mundo
físico de predicción.
