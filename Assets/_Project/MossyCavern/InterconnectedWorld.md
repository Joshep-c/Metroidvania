# Mossy Cavern — dos zonas interconectadas

Escena: `Assets/_Project/Scenes/MossyCavernWorld.unity`.
La escena anterior `MossyCavernPlayable.unity` se conserva sin cambios de diseño.

## Estructura

Dentro de `MOSSY_CAVERN`:

- `Level_01_Entrance`: Cueva Entrada, suelo tutorial, dos galerías superiores
  con slimes en rutas A–B horizontales, ascensor vertical y salida elevada.
- `Level_02_DeepCavern`: Profundidades Húmedas, dos refugios y un saliente central,
  lago ácido con pinchos, dos ferris flotantes con circuitos cerrados de cuatro
  puntos (rectangular/L y diagonal), dos patrullas y objetivo final.
- Jugador, cámara, HUD, sesión y `Cavern World Manager` permanecen activos.

Ambas zonas están en **una misma escena**, separadas espacialmente. Los portales
reposicionan al mismo jugador; no hacen cargas de escenas ni necesitan entradas
nuevas en Build Settings. El contenido anterior queda archivado e inactivo en
`_SingleLevel_Preserved` dentro de la escena nueva.

## Recorrido y puzle

1. Aprende movimiento, doble salto, dash y combate en la zona inferior.
2. Sube al ascensor de x=18,7 y alcanza la galería de salida (y=4,2).
3. Sitúate sobre el marcador dorado de disparo (x=21,5).
4. Mantén botón derecho/Q y apunta alto: la trayectoria debe superar la roca
   de cobertura y terminar en la diana dorada elevada.
5. Dispara con botón izquierdo/F. Sólo el impacto de un `CavernProjectile`
   activa la diana y retira el collider y los gráficos de `Mossy_Door`.
6. Cruza el portal azul superior para llegar a Profundidades Húmedas.
7. Usa los ferris y el refugio central para atravesar el ácido hasta el umbral.
   El portal de la izquierda permite regresar a Cueva Entrada.

La diana no tiene `CavernHealth` ni `CavernInteractable`: melee, tocarla o pulsar E
no resuelven el puzle. El portal también comprueba su activación, evitando que
rodear la barrera permita saltarse el requisito. El disparo directo desde el
marcador queda bloqueado por la cobertura; hay que usar un arco alto.

## Transiciones y estado

Prefab: `Assets/_Project/MossyCavern/Prefabs/SceneTransitionTrigger.prefab`.
Usa **BoxCollider2D / Is Trigger**, coherente con Rigidbody2D del jugador.
En cada instancia se asignan gestor, zona de origen/destino, punto de llegada
y, opcionalmente, diana requerida. Los puntos de llegada están fuera del portal
de retorno; el gestor añade un debounce de 0,8 segundos.

Se conserva durante la expedición:

- Misma instancia de jugador y salud actual.
- Cooldowns, orientación e invulnerabilidad; no se llama a Restart al viajar.
- Diana activada, puerta abierta, zona visitada y estado de enemigos.
- Las rutas continúan funcionando, sin recrear ni reiniciar a sus seguidores.

La cámara adopta los límites de cada zona. El HUD cambia nombre, objetivo y
progreso. El checkpoint pasa al refugio de la zona actual: ácido/caídas y muerte
no devuelven al jugador al primer nivel. La muerte restaura salud, no el puzle.

**R / View** inicia una nueva expedición: vuelve a Entrada, restaura salud y
enemigos, reinicia rutas y cooldowns, cierra la puerta y borra el progreso de esa
partida. No es un sistema de guardado persistente en disco.

## Comprobación reproducible por MCP

En Play Mode, con esta escena abierta:

```csharp
return MossyCavern.Editor.CavernWorldSmokeTest.Start();
```

Tras terminar:

```csharp
return MossyCavern.Editor.CavernWorldSmokeTest.Status();
```

Informe: `Captures/MossyCavern/WorldSmokeTest.json`.
La prueba comprueba referencias de Transforms, movimiento real, transporte
vertical, arco con impacto real, bloqueo de progreso y portales físicos en
ambos sentidos, salud/cooldown conservados, checkpoints y reinicio.
Usa entradas exclusivas del Editor y reposicionamientos entre casos; no es una
prueba manual ni un recorrido completo sin teletransportes.

El constructor `CavernWorldBuilder.Build()` genera una escena nueva a partir de
la escena avanzada y se niega a sobrescribir una escena de mundo ya existente.

Para controles de combate y detalles del solver predictivo, consulta
[AdvancedMechanics.md](AdvancedMechanics.md).
