# Verificación — 21 de octubre de 2026

Unity 6000.6.1f1. Escena: `MossyCavernPlayable.unity`.

## Recursos

54 texturas verificadas en el Editor: 512 PPU, Bilinear y Uncompressed.
Los fotogramas del jugador mantienen 512×512 píxeles; los seis atlas conservan
sus resoluciones de origen (hasta 4096×4096). Los assets originales no se tocaron.

## Timeline evaluada mediante MCP

`PlayableDirector.time` + `Evaluate()`, con binding de AnimationTrack válido:

| Tiempo | Posición local de Exit Gate Motion |
| --- | --- |
| 0 s | (0, 0, 0) |
| 3,6 s | (0, 4,4, 0) |

Desplazamiento vertical comprobado: **4,4 unidades**.
También se verificó la reproducción real en Play Mode y la permanencia abierta.

## Prueba de juego base (anterior a las habilidades avanzadas)

**20 comprobaciones aprobadas** usando frames reales y Physics2D:

- Timeline durante la reproducción.
- Suelo e Idle; movimiento derecho y Run; salto y Jump; aterrizaje.
- Movimiento izquierdo y orientación del sprite.
- Reaparición por espinas y por caída.
- Objetivo, interfaz de victoria y reinicio.
- Nueve pasos intermedios del recorrido y llegada final al objetivo.

El recorrido final fue desde Spawn Point, por las cuatro plataformas y los dos
obstáculos, hasta Goal Zone, **sin teletransportes ni reapariciones**.
La prueba se inició desde MCP con `CavernSmokeTest.Start()`.

Durante la prueba en Play Mode: **0 errores y 0 advertencias**.
La validación final de escena encontró **0 incidencias**, sin scripts ausentes
ni prefabs rotos. Tras salir de Play Mode apareció un aviso de reconexión del
WebSocket de MCP, ajeno a los scripts del juego; no aparecieron errores.

Evidencias en la raíz del proyecto:

- `Captures/MossyCavern/SmokeTest.json`: resultados detallados.
- `Captures/MossyCavern/MossyCavern_Start.png`: inicio e instrucciones.
- `Captures/MossyCavern/MossyCavern_Completed.png`: salida y panel de victoria.

## Mecánicas avanzadas — comprobadas mediante MCP

**29 comprobaciones aprobadas** con `CavernAdvancedSmokeTest.Start()` en Play Mode:

- Doble salto y rechazo del tercer salto.
- Dash horizontal, cooldown, invulnerabilidad y restauración de gravedad.
- Salud, invulnerabilidad tras impacto y conservación del retroceso.
- Movimiento de los cinco WaypointFollower y orientación de los slimes.
- Transporte del jugador sobre una plataforma móvil.
- Hitbox melee temporal: un impacto por objetivo y ataque.
- Daño por proyectil y desaparición del enemigo al morir.
- Predicción física aislada: no adelanta el mundo jugable.
- Doce muestras del proyectil real coinciden con la previsión, con error máximo
  medido de **0,000000 m**. El punto de impacto contra un enemigo detenido tiene
  un error medido de **0,000000 m** en la ejecución final. Estas medidas no garantizan precisión idéntica
  ante cambios posteriores del mundo o todas las colisiones móviles.
- LineRenderer y marcador de impacto activos durante el apuntado.
- Rocas rompibles, rango de interacción y apertura de la barrera rúnica.
- Daño de contacto de slime y reinicio de salud, enemigos, rocas y sello.
- Reaparición con salud completa tras daño letal.
- Descarga del mundo predictivo sin escenas residuales y recreación posterior.

Además, una evaluación MCP independiente confirmó que el daño letal provoca
una reaparición con los cinco puntos de salud restaurados.
Se evaluaron las cinco rutas también en modo Editor: todas cambiaban de posición.
La línea de trayectoria se comprobó visualmente en la cámara del juego.
La lista de controles se imprimió y se leyó en consola.

Durante la prueba avanzada final y al salir de Play Mode: **0 errores y 0 advertencias**.
Se corrigió la limpieza de los cuerpos ocultos del predictor antes de descargar
su mundo físico. La validación de escena encontró cero incidencias.
La automatización invoca las habilidades y usa entradas de prueba exclusivas
del Editor; no sustituye una prueba manual de todos los botones de teclado/mando.
La prueba de recorrido completo anterior corresponde a la versión base,
no a una nueva partida completa con todos los obstáculos avanzados.

Evidencias adicionales:

- `Captures/MossyCavern/AdvancedSmokeTest.json`: 29 comprobaciones detalladas.
- `Captures/MossyCavern/MossyCavern_AdvancedTrajectory.png`: parábola y slimes.
- `Captures/MossyCavern/MossyCavern_AdvancedInteractions.png`: sello y barrera.
- [AdvancedMechanics.md](AdvancedMechanics.md): controles y componentes.
