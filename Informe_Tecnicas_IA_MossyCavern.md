# Informe técnico de Mossy Cavern

## Técnicas y algoritmos implementados en los cinco niveles

**Proyecto:** Metroidvania / Mossy Cavern  
**Versión de Unity:** 6000.6.1f1  
**Fecha de revisión:** 2 de diciembre de 2026  
**Alcance:** descripción de los sistemas que el proyecto ejecuta realmente, con parámetros extraídos de las escenas, los prefabs y los scripts de `Assets/_Project/Scripts/MossyCavern/`.

---

## 0. Nota de alcance

Este informe describe la implementación existente. No plantea temas genéricos ni supuestos sobre sistemas que podrían haberse añadido. Cada mecanismo mencionado se corresponde con código, componentes, colliders, valores serializados o datos de escena presentes en el proyecto.

La exposición sigue una lectura de abajo hacia arriba:

1. primero se explica la arquitectura común y el núcleo compartido;
2. después se recorren los cinco niveles, indicando geometría, entidades, parámetros, algoritmos y flujo de juego;
3. finalmente se comparan las zonas y se resume el inventario técnico.

Mossy Cavern no utiliza aprendizaje automático ni planificación global de rutas. La “inteligencia” del enemigo y de los obstáculos reside en reglas deterministas, física 2D, evaluación de rutas por longitud de arco, máquinas de estados implícitas y comprobaciones de requisitos. Es una implementación de juego de plataformas con comportamiento reactivo, no un sistema de decisión basado en modelos entrenados.

---

## 1. Panorama general

Mossy Cavern es un metroidvania 2D de cinco zonas conectadas de forma lineal:

| Nivel | Escena | Nombre mostrado | Habilidad obtenida | Salida principal |
|---|---|---|---|---|
| 01 | `Level_01_Entrance` | Cueva Entrada | Orbe Arcano | Portal a Profundidades Húmedas, condicionado por la diana |
| 02 | `Level_02_DeepCavern` | Profundidades Húmedas | Salto Doble | Portal a Ruinas Cristalizadas, requiere Salto Doble |
| 03 | `Level_03_CrystalRuins` | Ruinas Cristalizadas | Dash Sombrío | Portal a Santuario Umbrío, requiere Dash |
| 04 | `Level_04_UmbralSanctum` | Santuario Umbrío | Garra de Mantis | Portal a Corazón del Vacío, requiere Salto de Pared |
| 05 | `Level_05_VoidHeart` | Corazón del Vacío | — | Meta final en el Umbral del Vacío |

Los cinco niveles comparten:

- un controlador de jugador con aceleración, salto variable, coyote time, jump buffer, doble salto, dash y salto de pared;
- un sistema de combate cuerpo a cuerpo direccional, pogo, retroceso y orbe balístico;
- un predictor de trayectoria que simula el proyectil en una escena de física aislada;
- enemigos cinemáticos que patrullan por waypoints y dañan por contacto;
- plataformas móviles y ferris que transportan al jugador;
- checkpoints, bancos, santuarios, portales y estados persistentes durante la partida;
- un mapa de exploración por rejilla, HUD procedural, cámara con shake, parallax y efectos de impacto.

La progresión no se basa en una lista de misiones compleja. Se apoya en tres capas:

1. **Progresión espacial:** el jugador avanza horizontalmente y asciende por geometría vertical.
2. **Progresión de habilidades:** cada santuario desbloquea una capacidad que abre el portal siguiente o permite atravesar una sección concreta.
3. **Progresión de estado:** interruptores, enemigos derrotados, muros rompibles y santuarios consagrados se conservan mientras dure la partida.

---

## 2. Arquitectura general

### 2.1 Composición de escenas

La escena `MossyCavernCore.unity` actúa como escena persistente. Contiene, entre otros:

- el jugador;
- la cámara principal;
- el `CavernWorldManager`;
- el `CavernGameSession`;
- el HUD;
- el sistema de mapa;
- el `PlayableDirector` de la intro;
- la raíz visual `MOSSY_CAVERN`.

El mundo se carga de forma aditiva. `CavernWorldManager.useAdditiveScenes` está activado y `zoneCatalog` contiene las cinco definiciones de zona. En cada transición se carga una escena de nivel, se localiza su `CavernLevelZone`, se busca el punto de llegada por nombre, se teletransporta al jugador, se configura la cámara y se descarga la escena anterior.

Las escenas de nivel no se reparentan bajo `MOSSY_CAVERN`. Cada una conserva sus raíces de escena. Esta decisión simplifica la carga y descarga, pero tiene una consecuencia técnica que se comenta en la sección de observaciones: el predictor de trayectoria copia colliders desde `worldRoot`, y ese `worldRoot` apunta a la raíz del core, no a la escena aditiva cargada.

El core conserva además una raíz inactiva llamada `_SingleLevel_Preserved`, que contiene una versión monolítica antigua del nivel. No participa en el flujo aditivo actual y no se carga durante la partida.

### 2.2 Orden de ejecución

El proyecto usa el orden de ejecución de Unity para separar responsabilidades:

| Componente | Orden | Responsabilidad |
|---|---:|---|
| `WaypointFollower` | `-200` | Mover plataformas y enemigos antes de la física del jugador |
| `CavernWorldManager` | `-100` | Gestionar el estado global del mundo y las transiciones |
| `CavernPlayerController.Update` | 0 | Leer entrada, actualizar animación y orientación |
| `CavernPlayerController.FixedUpdate` | 0 | Resolver movimiento, salto, dash, pared y gravedad |
| `CavernCombat.FixedUpdate` | 0 | Detectar golpes melee con `OverlapBox` |
| `CavernCombat.LateUpdate` | 0 | Actualizar la predicción del proyectil |
| `CavernCameraFollow.LateUpdate` | 0 | Seguir al jugador después de la física |
| `CavernParallax.LateUpdate` | 0 | Desplazar capas de fondo respecto a la cámara |

El paso físico es de `0.02 s`, con gravedad global `(0, -9.81)`. El predictor y el proyectil usan ese mismo paso fijo para muestrear la trayectoria.

La entrada se organiza por responsabilidades:

- movimiento: `A/D` o flechas, stick izquierdo o D-pad;
- salto: `Espacio`, `W` o flecha arriba; botón sur del mando;
- dash: `Shift` o `K`; botón este;
- melee: `J`; botón oeste;
- apuntar: `Q` o botón derecho del ratón; `LT`;
- lanzar: `F` o botón izquierdo; `RT`;
- interactuar: `E`; botón norte;
- focus: `H`; `LB`;
- mapa: `Tab` o `M`;
- reinicio: `R`; botón `View`;
- ayuda: `F1`.

### 2.3 Estado, respawn y reinicio

`CavernWorldState` mantiene cuatro conjuntos de claves:

- interruptores activados;
- enemigos derrotados;
- objetos rompibles destruidos;
- santuarios consagrados.

La clave se construye con el nombre de la escena y la ruta jerárquica del objeto:

```text
NombreEscena:/Raíz/.../Objeto
```

Eso permite que, al descargar y volver a cargar una zona, los objetos consulten su estado en `Start` y se configuren como ya resueltos. El estado vive en memoria durante la sesión; no se serializa a disco.

`CavernGameSession` centraliza:

- la salud y la muerte;
- el punto de reaparición;
- el bloqueo de controles durante la intro;
- el contador de reapariciones;
- el tiempo de partida;
- el objetivo textual;
- el reinicio completo.

Al morir, el jugador reaparece con la salud restaurada. Al caer a un pozo, recibe un punto de daño y reaparece. Al reiniciar con `R`, se restauran salud y habilidades, se limpian los estados del mundo, se reinicia el mapa, se destruyen los proyectiles activos y se fuerza el final del timeline de introducción.

### 2.4 Parámetros globales

| Parámetro | Valor |
|---|---:|
| Vida máxima del jugador | 5 |
| Invulnerabilidad del jugador tras daño | `0.85 s` |
| Gravedad del jugador | `2.7` escalas |
| Collider del jugador | cápsula `0.68 × 1.42` |
| Masa del jugador | `1` |
| Vida de un slime | 3 |
| Invulnerabilidad de un slime | `0.18 s` |
| Daño por contacto de slime | 1 |
| Daño melee | 1 |
| Daño de orbe | 2 |
| Daño de hazard | 1 |
| Radio del orbe | `0.12` |
| Gravedad del orbe | `1.4` escalas |
| Velocidad inicial del orbe | `10` |
| Vida del orbe | `4 s` |
| Alcance de interacción | `1.8` |
| Radio de revelado del mapa | `3.2` |
| Celda del mapa | `1.6` |
| Paso físico | `0.02 s` |

---

## 3. Núcleo compartido

### 3.1 Rutas por waypoints: `WaypointPath`

`WaypointPath` no interpola simplemente entre puntos consecutivos. Convierte la ruta en una curva parametrizada por longitud de arco:

1. Calcula la longitud de cada segmento con `Vector2.Distance`.
2. Suma todas las longitudes.
3. Convierte el tiempo en distancia: `distancia = tiempo × velocidad`.
4. Aplica `Mathf.PingPong` si la ruta es de ida y vuelta, o `Mathf.Repeat` si es un bucle.
5. Recorre los segmentos hasta encontrar el que contiene esa distancia.
6. Calcula la fracción local `t = distanciaRestante / longitudSegmento`.
7. Aplica `Mathf.SmoothStep(0, 1, t)` si `smoothMovement` está activo.
8. Devuelve `Vector2.Lerp` entre los extremos del segmento.

Consecuencias:

- la velocidad nominal se mantiene como velocidad media de recorrido;
- `SmoothStep` hace que la velocidad instantánea sea cero en cada nodo;
- una ruta `pingPong` usa `N - 1` segmentos;
- una ruta en bucle usa `N` segmentos, incluido el cierre del último punto al primero.

`WaypointFollower` aplica esa evaluación a un `Rigidbody2D` cinemático:

- acumula `Elapsed` con el paso fijo;
- calcula la siguiente posición con `path.Evaluate(Elapsed + phaseOffset, speed)`;
- guarda `StepDelta = next - body.position`;
- mueve con `MovePosition`;
- orienta el sprite según el signo de `StepDelta.x`;
- permite un desplazamiento adicional por knockback que decae exponencialmente con `exp(-8t)`;
- expone `PredictPosition(secondsAhead)` para que el predictor anticipe plataformas móviles.

El `StepDelta` no es un detalle cosmético: el controlador del jugador lo usa para que las plataformas con `carryRiders` arrastren al jugador.

#### Rutas presentes

| Ruta | Tipo | Puntos | Longitud | Velocidad | Tiempo nominal |
|---|---|---|---:|---:|---:|
| Elevator path | ping-pong | `(18.7, 0.3) → (18.7, 4.2)` | 3.9 | 1.6 | 2.44 s por tramo |
| Slime patrol | ping-pong | `(5.0, 1.89) → (8.0, 1.89)` | 3.0 | 0.9 | 3.33 s por tramo |
| Ferry A loop | bucle | `(9.2,1.2) → (13.4,1.2) → (13.4,3.2) → (9.2,3.2)` | 12.4 | 1.7 | 7.29 s por vuelta |
| East patrol | ping-pong | `(29.5,1.89) → (32.5,1.89)` | 3.0 | 1.2 | 2.5 s por tramo |
| Ferry B loop | bucle | `(21.2,2.4) → (24.8,4.0) → (25.2,1.9)` | 10.11 | 1.85 | 5.46 s por vuelta |
| Crystal patrol | ping-pong | `(29.2,3.59) → (32.2,3.59)` | 3.0 | 1.4 | 2.14 s por tramo |
| Umbral patrol | ping-pong | `(15.2,1.19) → (18.8,1.19)` | 3.6 | 1.3 | 2.77 s por tramo |
| Guardian patrol | ping-pong | `(20.2,8.59) → (24.8,8.59)` | 4.6 | 1.65 | 2.79 s por tramo |

Los tiempos son nominales: al aplicar `SmoothStep` en cada segmento, la velocidad instantánea baja a cero en los extremos y se acelera en el centro.

### 3.2 Controlador del jugador

El jugador es un `Rigidbody2D` dinámico con interpolación, rotación congelada y detección continua. El controlador combina varias técnicas clásicas de plataformas con una Máquina de estados implícita basada en banderas.

#### 3.2.1 Detección de suelo y pared

Cada `FixedUpdate`:

1. Reinicia `IsGrounded` e `IsWallSliding`.
2. Lanza una cápsula hacia abajo con `CapsuleCast` y distancia `0.09`.
3. Acepta el contacto si la normal vertical es mayor que `0.55` y la velocidad vertical no supera la velocidad de la plataforma.
4. Si el suelo pertenece a un `WaypointFollower` con `carryRiders`, obtiene su velocidad de arrastre como `StepDelta / fixedDeltaTime`.
5. Guarda el tiempo del último suelo para el coyote time.
6. Reinicia el contador de saltos.
7. Dispara `Landed` si acaba de aterrizar y la velocidad vertical es suficientemente baja.

Para paredes:

1. Lanza una cápsula a derecha e izquierda con distancia `0.08`.
2. Acepta la pared si la normal horizontal supera `0.7`.
3. Solo permite deslizamiento si el jugador se mueve hacia la pared, está cayendo y no está en dash.

#### 3.2.2 Movimiento horizontal

El movimiento usa aceleración y desaceleración, no velocidad instantánea:

```text
targetX = inputHorizontal × moveSpeed + velocidadPlataforma
aceleración = suelo ? (hayInput ? 65 : 75) : (hayInput ? 42 : 30)
velocity.x = MoveTowards(velocity.x, targetX, aceleración × dt)
```

Valores:

- `moveSpeed = 5.2`;
- aceleración en suelo `65`;
- desaceleración en suelo `75`;
- aceleración en aire `42`;
- desaceleración en aire `30`.

La velocidad de la plataforma se suma al objetivo horizontal y también se copia en vertical cuando el jugador está apoyado. Esa es la base del transporte en elevadores y ferris.

#### 3.2.3 Salto, coyote time y jump buffer

El salto no se ejecuta en `Update`, sino que se registra y se resuelve en `FixedUpdate`:

- `jumpPressedTime` guarda el instante de pulsación;
- el buffer acepta una pulsación durante `0.12 s`;
- el coyote time acepta salto si el último contacto con suelo fue hace `0.1 s` o menos;
- el salto normal asigna `velocity.y = 10.5`;
- el doble salto solo existe si `CavernAbilitySystem.HasDoubleJump` está activo;
- el contador `jumpsUsed` limita a dos saltos totales: el de suelo y uno aéreo;
- si se suelta el botón durante la subida, la velocidad vertical se multiplica por `0.5` (`variableJumpCut`).

El salto de pared:

- requiere `enableWallJump`, la habilidad `WallJump`, contacto lateral y deslizamiento;
- aplica `(-wallDirection × 8.2, 10.2)`;
- orienta al jugador en sentido contrario;
- bloquea el control horizontal durante `0.12 s`;
- consume un salto aéreo (`jumpsUsed = 1`);
- dispara el evento `WallJumped`.

#### 3.2.4 Gravedad asimétrica y apex hang

La gravedad no es constante:

| Situación | Multiplicador |
|---|---:|
| Deslizamiento en pared | `0.5 × normal` |
| Cerca del apex, `|vy| ≤ 1.4` | `0.72 × normal` |
| Cayendo, `vy < -0.1` | `1.55 × normal` |
| Resto | `1.0 × normal` |

Además, la velocidad de caída se limita a `-18`. El resultado es un salto con subida relativamente controlada, una breve suspensión cerca del punto más alto y una caída más contundente.

#### 3.2.5 Dash

El dash:

- se solicita con `Shift`, `K` o botón este;
- requiere la habilidad `Dash`, no estar en cooldown y poder actuar;
- elige la dirección horizontal de entrada o, si no hay entrada, la orientación actual;
- dura `0.17 s`;
- aplica velocidad horizontal `16`;
- pone `gravityScale = 0`;
- activa la estela;
- concede invulnerabilidad durante `0.17 + dt`;
- entra en cooldown `0.85 s`;
- al terminar, restaura la gravedad y el control normal.

El desplazamiento teórico es `16 × 0.17 = 2.72` unidades por dash.

#### 3.2.6 Knockback, pogo y teletransporte

`ApplyKnockback`:

- cancela el dash;
- restaura la gravedad;
- anula la velocidad actual;
- aplica un impulso `impulse × masa` con `ForceMode2D.Impulse`;
- bloquea el control durante `0.22 s` para que el impulso físico se vea.

`ApplyPogoBounce`:

- cancela el dash;
- restaura la gravedad;
- conserva la velocidad horizontal;
- impone velocidad vertical `10.5`;
- refresca las habilidades aéreas.

`Teleport`:

- mueve el `Rigidbody2D` y el transform;
- anula velocidad;
- resetea habilidades si se solicita;
- sincroniza los transforms de física.

#### 3.2.7 Caída al vacío

Si `body.position.y < -4.5`, el controlador llama a `Session.RecoverFromFall()`. En los niveles también existen volúmenes `CavernZone` de recuperación a `y = -4.2` o `-3.04`. La caída no es muerte instantánea: aplica 1 de daño ignorando invulnerabilidad y luego reaparición.

### 3.3 Combate

#### 3.3.1 Apuntado

`CavernCombat` calcula una dirección de apuntado:

- por defecto, `(facing, 0.5)` normalizado;
- con ratón, desde la posición del jugador hasta el cursor en coordenadas de mundo;
- con stick derecho, usa el vector del stick si supera un umbral;
- con `Q`, botón derecho o `LT`, activa el modo de apuntado;
- mientras apunta, el jugador mira hacia la dirección horizontal del apuntado.

El origen de lanzamiento no es el centro del jugador:

```text
origen = posición + (aimX × 0.58, 0.12 + aimY × 0.18)
```

Eso evita que el proyectil nazca dentro del collider del jugador y da una sensación de lanzamiento desde la mano.

#### 3.3.2 Melee direccional

El ataque melee:

- se activa con `J` o botón oeste;
- tiene cooldown `0.35 s`;
- permanece activo `0.14 s`;
- usa una hitbox `1.25 × 1.4`;
- desplaza la hitbox `0.9` en vertical si se ataca arriba/abajo, o `0.85` en horizontal si se ataca de lado;
- usa `Physics2D.OverlapBox` en `FixedUpdate`;
- mantiene un `HashSet<CavernHealth>` para no golpear dos veces al mismo objetivo en un mismo ataque;
- solo aplica daño si `TryDamage` devuelve `true`, respetando la invulnerabilidad del objetivo.

La dirección se elige así:

- arriba si la entrada vertical es positiva;
- abajo si la entrada vertical es negativa y el jugador no está en suelo;
- lateral según la orientación en el resto de casos.

El visual del slash es un `LineRenderer` de 15 puntos que recorre un arco de `-70°` a `+70°`, con radios `0.9` y `0.75`.

#### 3.3.3 Pogo, retroceso y alma

Si el golpe impacta:

- se suman 11 puntos de alma;
- se activa hitstop de `0.04 s`;
- se añade shake de cámara `0.22`;
- se emite el evento `MeleeHit`;
- si el ataque es hacia abajo y es el primer impacto del swing, el jugador rebota con `10.5`;
- si el ataque es lateral y el objetivo es un `EnemySlime`, el jugador recibe un retroceso horizontal de `-dirección × 3.2`.

El pogo también funciona sobre hazards: si el ataque es hacia abajo y toca un `CavernZone` que no es meta ni recuperación de caída, el jugador rebota y se produce hitstop de `0.03 s`.

El alma tiene:

- máximo `99`;
- ganancia `11` por golpe melee;
- coste de focus `33`;
- focus de `0.85 s`;
- curación de 1 máscara.

El focus solo es válido si:

- se mantiene `H` o `LB`;
- hay al menos 33 de alma;
- el jugador está en suelo;
- no está en dash;
- la salud no está al máximo.

Si el jugador recibe daño, el focus se cancela.

#### 3.3.4 Orbe balístico

El orbe:

- se lanza con `F`, botón izquierdo o `RT`;
- tiene cooldown `0.45 s`;
- se instancia en el origen de lanzamiento;
- recibe un impulso `dirección × 10 × masa`;
- tiene gravedad `1.4`;
- tiene masa `0.25`;
- tiene radio `0.12`;
- se destruye a los `4 s`;
- usa `CircleCast` por paso físico para evitar atravesar colliders a alta velocidad;
- al impactar, aplica daño `2` con knockback `dirección × 5 + (0, 2)`;
- si el collider pertenece a un `CavernProjectileSwitch`, llama a `ReceiveProjectile`;
- se detiene, se desimula y se destruye a los `0.12 s`.

El barrido se hace con la escena física local del proyectil:

```text
delta = posiciónActual - posiciónAnterior
hit = PhysicsScene2D.CircleCast(posiciónAnterior, radio, delta.normalized, delta.magnitude, filtro)
```

Eso cubre el caso de un proyectil rápido que, en un solo paso, podría pasar de un lado al otro de un collider sin que `OnTriggerEnter2D` se dispare.

### 3.4 Predictor de trayectoria

`CavernTrajectoryPredictor` es uno de los sistemas técnicamente más interesantes del proyecto.

#### 3.4.1 Mundo de predicción aislado

En lugar de calcular una parábola analítica, el predictor:

1. Crea una escena local con `LocalPhysicsMode.Physics2D`.
2. Crea un “ghost” con `Rigidbody2D` y `CircleCollider2D`.
3. Lo configura con masa `0.25`, sin damping, rotación congelada y radio `0.12`.
4. Copia los colliders del mundo real a esa escena.
5. Simula el proyectil con el solver real de Physics2D.
6. Dibuja la polilínea y el marcador de impacto.

La copia de colliders admite:

- `BoxCollider2D`;
- `CapsuleCollider2D`;
- `CircleCollider2D`.

Los colliders copiados son triggers para que no transfieran energía ni alteren la simulación. Se sincronizan con la posición y rotación de los originales en cada paso.

#### 3.4.2 Simulación

La simulación:

- fija `gravityScale = 1.4`;
- coloca el ghost en el origen;
- anula velocidad y velocidad angular;
- aplica el impulso de lanzamiento;
- actualiza las plataformas móviles con `follower.PredictPosition(i × dt)`;
- llama a `Physics2D.SyncTransforms()`;
- simula el mundo local con `physicsWorld.Simulate(dt)`;
- hace un `CircleCast` entre la muestra anterior y la nueva;
- si impacta, guarda el centro del impacto y termina;
- si no, guarda la nueva posición.

Con `simulationSteps = 120` y `dt = 0.02`, la predicción cubre `2.4 s` de vuelo. El array de muestras tiene capacidad para 181 puntos.

#### 3.4.3 Dibujo

Si el modo de apuntado está activo:

- el `LineRenderer` se activa;
- se ajusta `positionCount`;
- cada muestra se escribe en `z = -0.1`;
- el marcador de impacto se coloca en la última muestra.

Si no se apunta, se ocultan línea y marcador. El predictor también se oculta al cambiar de zona, al reiniciar y al empezar una transición.

#### 3.4.4 Modo editor

Existe un método `DrawEditorSnapshot` que usa integración semi-implícita:

```text
velocity += gravedad × gravityScale × dt
delta = velocity × dt
hit = CircleCast(origin, radio, delta.normalized, delta.magnitude)
origin = hit ? hit.centroid : origin + delta
```

Es una instantánea de Edit Mode, no la ruta autoritativa de juego. La ruta de juego usa el solver de Physics2D.

### 3.5 Enemigos

Todos los enemigos de los cinco niveles usan el mismo arquetipo: `EnemySlime`.

#### 3.5.1 Comportamiento

El enemigo:

- es un `Rigidbody2D` cinemático;
- sigue una ruta `WaypointPath` con `WaypointFollower`;
- tiene 3 puntos de vida;
- tiene invulnerabilidad de `0.18 s`;
- hace 1 punto de daño por contacto;
- mantiene un cooldown de contacto de `0.8 s` tras un daño aceptado;
- anima sus frames a 18 fps;
- escala su barra de vida horizontalmente según `current / max`;
- al morir, desactiva collider y seguidor, reduce su escala visual durante `0.28 s` y se desactiva;
- registra su muerte en `CavernWorldState`;
- al reaparecer la zona, consulta ese estado y no vuelve a aparecer si ya fue derrotado.

La detección de contacto no depende de la matriz de colisiones del proyecto:

1. Comprueba intersección de `bounds`.
2. Confirma con `Physics2D.Distance(hitbox, playerCollider).isOverlapped`.
3. Calcula la dirección horizontal del jugador respecto al enemigo.
4. Intenta aplicar `contactDamage` con impulso `(dirección × 6, 4)`.
5. Si el daño se acepta, reinicia el cooldown.

Esa doble comprobación hace que el enemigo pueda dañar aunque las capas estén configuradas de forma restrictiva, pero mantiene la validación geométrica.

#### 3.5.2 Estados implícitos

No hay una clase `StateMachine` formal. El estado se deduce de banderas:

- `health.IsDead`;
- `nextContactAt`;
- `follower.enabled`;
- `hitbox.enabled`;
- `gameObject.activeSelf`;
- `CavernWorldState.IsEnemyDefeated`.

El resultado es una máquina de estados mínima: patrulla → contacto → muerte → desactivación / restauración.

### 3.6 Cámara y parallax

#### 3.6.1 Cámara

`CavernCameraFollow`:

- empieza en `introFocus = (24, 3)`;
- durante la intro interpola con `SmoothStep` entre `1.8 s` y `4.2 s`;
- sigue al jugador con `SmoothDamp` y suavizado `0.22`;
- añade un look-ahead de `1.7` en la dirección de mirada;
- interpola el look-ahead con `Lerp(dt × 6)`;
- aplica un offset vertical de `1.8`;
- limita la posición a los rangos de cámara de la zona;
- usa `z = -10`.

El shake:

- acumula trauma con `AddShake`;
- usa `trauma² × 0.35` como amplitud;
- genera desplazamiento con `Mathf.PerlinNoise` y semilla `Time.unscaledTime × 35`;
- decae con `2.4 × unscaledDeltaTime`;
- se usa en impactos melee (`0.22`) y daño (`0.45`).

#### 3.6.2 Parallax

`CavernParallax` calcula:

```text
offsetX = (camera.x - cameraOrigin.x) × (1 - parallaxFactor)
offsetY = (camera.y - cameraOrigin.y) × (1 - yParallaxFactor)
```

Cada capa guarda su posición original y la posición de la cámara al activarse. Al cambiar de zona, `CavernWorldManager` vuelve a capturar el origen de todas las capas.

Las cuatro capas de los cinco niveles usan:

| Capa | Factor X | Factor Y |
|---|---:|---:|
| `Layer_FernsAndSpores` | `0.78` | `0.75` |
| `Layer_Mist` | `0.55` | `0.75` |
| `Layer_Pillars` | `0.35` | `0.75` |
| `Layer_FarBackdrop` | `0.15` | `0.75` |

Un factor cercano a 1 implica que la capa se mueve casi con el mundo; un factor bajo implica que acompaña mucho más a la cámara y produce sensación de profundidad.

### 3.7 Mundo, portales y progresión

#### 3.7.1 Catálogo de zonas

`zoneCatalog` contiene, por zona:

- nombre de escena;
- nombre visible;
- rango de cámara en X;
- rango de cámara en Y;
- rango de progreso en X;
- bounds del mapa;
- color de bioma;
- texto de objetivo.

| Zona | Cámara X | Cámara Y | Progreso X | Bounds del mapa | Color |
|---|---|---|---|---|---|
| Cueva Entrada | `6..25` | `2.8..6.2` | `1..30` | `(-2,-1,35,11)` | `(0.24,0.58,0.44)` |
| Profundidades Húmedas | `7..29` | `2.8..6.2` | `2..33.5` | `(-1,-2,37,11)` | `(0.18,0.52,0.68)` |
| Ruinas Cristalizadas | `7..29` | `2.8..7.5` | `2..33.5` | `(-1,-2,37,12)` | `(0.52,0.42,0.85)` |
| Santuario Umbrío | `7..29` | `2.8..10.2` | `2..33.5` | `(-1,-2,37,15)` | `(0.35,0.34,0.72)` |
| Corazón del Vacío | `7..30` | `2.8..10.5` | `2..34.5` | `(-1,-2,38,15)` | `(0.82,0.65,0.28)` |

El progreso mostrado en HUD es espacial:

```text
progreso = InverseLerp(progressX.x, progressX.y, player.x)
```

No depende de objetos recogidos ni de objetivos completados. El temporizador empieza después de la intro.

#### 3.7.2 Carga aditiva y transición

La secuencia de una transición es:

1. `SceneTransitionTrigger` detecta al jugador con `OnTriggerEnter2D`.
2. Comprueba `sourceZone == CurrentZoneIndex`.
3. Comprueba requisitos: interruptor y/o habilidad.
4. Si está bloqueado, publica un mensaje en `CavernWorldManager.BlockedHint`.
5. Si es válido, inicia la corrutina de transición.
6. El HUD funde a negro en `0.16 s`.
7. Se actualiza el índice de zona.
8. Se carga la escena de destino de forma aditiva.
9. Se busca el `CavernLevelZone` y el `Arrival` por nombre.
10. Se actualiza el checkpoint de la sesión.
11. Se teletransporta al jugador.
12. Se oculta el predictor.
13. Se refrescan interactuables.
14. Se ajusta la cámara.
15. Se descarga la escena anterior.
16. Se recapturan los orígenes de parallax.
17. El HUD funde a negro con alpha 0 en `0.18 s`.

Hay un cooldown de transición de `0.8 s` para evitar dobles entradas.

#### 3.7.3 Requisitos

`SceneTransitionTrigger.IsLockedFor` comprueba:

- `requiredSwitch != null && !requiredSwitch.Activated`;
- `requiredAbility != None` y que `CavernAbilitySystem.Has(requiredAbility)` sea verdadero.

Los mensajes por defecto son:

- `PUERTA SELLADA — ACTIVA LA DIANA CON ORBE ARCANO`;
- `NO PUEDES PASAR — NECESITAS: <habilidad>`.

El mensaje se muestra en un banner del HUD mientras el jugador permanezca en el trigger.

#### 3.7.4 Muerte, caída y checkpoints

`CavernZone` distingue tres tipos:

- `isGoal`: llama a `ReachGoal()`;
- `isFallRecovery`: llama a `RecoverFromFall()`;
- hazard normal: intenta 1 de daño con impulso `(-facing × 3, 4)` y, si el daño se acepta, llama a `Respawn()`.

`RecoverFromFall` aplica 1 de daño ignorando invulnerabilidad y luego respawnea si el jugador sigue vivo. Si el daño lo mata, `CavernHealth.Died` dispara la reaparición con salud completa.

Los checkpoints se actualizan:

- al cargar una zona, al `checkpoint` de su `CavernLevelZone`;
- al descansar en un banco, al transform del banco.

### 3.8 Mapa de exploración

`CavernMapSystem` construye una rejilla por zona:

```text
cols = max(4, ceil(bounds.width / 1.6))
rows = max(3, ceil(bounds.height / 1.6))
```

| Zona | Celdas |
|---|---:|
| Cueva Entrada | 22 × 7 = 154 |
| Profundidades Húmedas | 24 × 7 = 168 |
| Ruinas Cristalizadas | 24 × 8 = 192 |
| Santuario Umbrío | 24 × 10 = 240 |
| Corazón del Vacío | 24 × 10 = 240 |

Cada celda tiene dos estados:

- `discovered`: ya visible;
- `pending`: revelada pero pendiente de confirmar.

Cada frame, si el jugador no está en transición:

1. Toma la zona actual.
2. Recorre las celdas no descubiertas.
3. Calcula el centro de cada celda.
4. Compara la distancia al jugador con `revealRadius = 3.2`.
5. Si está dentro, marca `discovered` o `pending`.

Con `requireBenchToCommit = false`, el mapa se revela de inmediato. Los bancos llaman a `CommitPendingAndSave`, que confirma pendientes y escribe un JSON en:

```text
Application.persistentDataPath/mossy_cavern_map.json
```

El JSON contiene:

- `lastZoneIndex`;
- por zona, el nombre y los índices descubiertos.

El código revisado escribe el archivo, pero no lo lee al iniciar. La persistencia efectiva durante la partida es la del estado en memoria; el archivo queda como salida de guardado.

La interfaz del mapa se construye en runtime:

- canvas `ScreenSpaceOverlay` con orden 50;
- minimapa de `200 × 100` en la esquina superior derecha;
- mapa completo de `1100 × 620`;
- una textura por zona con `FilterMode.Point`;
- imagen de jugador como punto amarillo que pulsa con `sin(unscaledTime × 6)`;
- alternancia con `Tab` o `M`.

### 3.9 HUD, feedback y presentación procedural

#### 3.9.1 HUD

`CavernHUDController` reemplaza el HUD heredado en runtime. Usa un canvas propio con orden 42 y referencia `1600 × 900`.

Elementos:

- vasija de alma de `74 × 74`;
- relleno vertical del alma;
- anillo radial de progreso de focus;
- fila de máscaras de vida, separadas 38 px;
- píldora de dash con barra horizontal de recarga;
- luz de salto aéreo;
- prompt contextual de interacción;
- panel de controles con `F1`;
- banner de bloqueo;
- toast de habilidad durante `4.2 s`;
- overlay de fundido.

Las máscaras, el círculo y el anillo se generan píxel a píxel:

- máscara `36 × 44`, con elipse principal, dos “cuernos” y dos ojos oscuros;
- círculo `64 × 64`, con alpha suavizado por distancia;
- anillo `64 × 64`, con radio interior `0.72`.

La máscara llena usa marfil; la vacía, gris oscuro. Con una sola máscara, el HUD pulsa entre blanco y rojo. Al dañar o curar, la máscara afectada rebota con escala `0.72` o `1.25` y vuelve a `1` con `Lerp(dt × 12)`.

#### 3.9.2 VFX

`CavernVFX` crea un único `ParticleSystem` en espacio de mundo:

- lifetime `0.22..0.42`;
- velocidad `1.5..4.5`;
- tamaño `0.08..0.16`;
- gravedad `0.6`;
- emisión desactivada;
- material URP Particles/Unlit con fallback a `Sprites/Default`;
- orden de renderizado 20.

Los eventos emiten bursts:

- aterrizaje: 8 partículas claras;
- doble salto: 10 partículas cian;
- salto de pared: 9 partículas;
- dash: 12 partículas;
- impacto melee: 14 partículas;
- focus curado: 18 partículas;
- daño: 16 partículas rojas.

#### 3.9.3 Audio

`CavernAudioFeedback` se añade en runtime si no existe. Usa un `AudioSource` no espacial y reproduce clips con pitch aleatorio:

- salto: `0.96..1.04`;
- doble salto: `1.12..1.2`;
- salto de pared: `1.05..1.15`;
- aterrizaje: `0.92..1.05`;
- dash: `0.95..1.05`;
- melee: `0.94..1.06`;
- impacto: `0.95..1.1`;
- proyectil: `1.15..1.25`;
- focus: `1.35..1.45`;
- daño: `0.75..0.85`.

Los pasos se reproducen cada `0.28 s` si el jugador está en suelo, se mueve a más de `1.2` y puede actuar. El volumen maestro es `0.75`.

Los clips están expuestos en el componente, pero no están serializados en el prefab revisado; la infraestructura de audio existe y queda muda hasta asignar clips.

#### 3.9.4 Hitstop

`CavernHitstop` es un singleton persistente (`DontDestroyOnLoad`) que:

- guarda el `Time.timeScale` previo;
- lo reduce a `0.05` por defecto;
- espera con `WaitForSecondsRealtime`;
- restaura la escala si sigue por debajo de `0.2`.

Se usa con:

- `0.04 s` en impacto melee;
- `0.03 s` en pogo sobre hazard;
- `0.055 s` al recibir daño.

---

## 4. Nivel 01 — Cueva Entrada

### 4.1 Ficha de zona

| Campo | Valor |
|---|---|
| Escena | `Level_01_Entrance` |
| Nombre | Cueva Entrada |
| Cámara X | `6..25` |
| Cámara Y | `2.8..6.2` |
| Progreso X | `1..30` |
| Checkpoint | `(1.5, 0.82)` |
| Fondo de mapa | `(-2, -1, 35, 11)` |
| Color de bioma | `(0.24, 0.58, 0.44, 0.92)` |
| Objetivo | `DESPIERTA EL ORBE ARCANO Y ACTIVA LA DIANA  >` |

### 4.2 Geometría

La zona es un corredor horizontal con un banco de musgo, un escalón, un ascensor y una galería superior.

| Elemento | Posición | Collider |
|---|---|---|
| Terreno de musgo de entrada | `(15, 0)` | caja `35 × 3.5`, offset `-1.75`; superficie en `y = 0` |
| Muro oeste | `(-2.2, 6)` | caja `1.3 × 16` |
| Muro este | `(31.8, 6)` | caja `1.3 × 16` |
| Escalón A | `(6.5, 1.5)` | caja `4.2 × 0.45`; superficie en `y = 1.5` |
| Ascensor | `(18.7, 0.3)` | caja `2.6 × 0.45`; superficie en `y = 0.3` |
| Galería superior | `(25.5, 4.2)` | caja `10.6 × 0.45`; superficie en `y = 4.2` |
| Techo de galería | `(25, 9.8)` | caja `12 × 0.6` |
| Recuperación de caída | `(15, -4.2)` | trigger `40 × 1` |
| Diana | `(25.8, 7.0)` | círculo trigger de radio `0.42` |
| Cobertura balística | `(23.6, 5.45)` | caja `0.7 × 1.804` |
| Sello / puerta | `(27.5, 6.9)` | barrera orgánica |
| Portal a L2 | `(29.8, 5.35)` | trigger `1.8 × 2.5` |

El ascensor recorre la vertical entre `y = 0.3` y `y = 4.2`. La galería comienza en `x = 20.2` y termina en `x = 30.8`, por lo que el ascensor queda alineado con su borde oeste. El techo de la galería cierra el espacio superior.

### 4.3 Entidades y objetos funcionales

- **Santuario del Orbe Arcano:** `(13, 3.15)`, trigger `1.9 × 1.8`, radio de interacción `1.8`. Desbloquea `CavernAbility.Projectile`. Su título es `Altar del Orbe Arcano`.
- **Slime de entrada:** posición inicial `(5, 1.89)`, ruta `Slime patrol`, velocidad `0.9`, vida 3. Se mueve sobre el escalón A.
- **Diana de proyectil:** `CavernProjectileSwitch` con `CircleCollider2D` trigger de radio `0.42`. Solo acepta un `CavernProjectile`; el melee, el contacto y `E` no la activan.
- **Puerta de musgo:** `MossyDoor` con `organicBarrier`; al activar la diana, la barrera se desactiva.
- **Portal a L2:** `sourceZone = 0`, `destinationZone = 1`, `destinationSceneName = Level_02_DeepCavern`, `arrivalPointName = Arrival_West`. Requiere `requiredSwitch = Projectile Target`.
- **Punto de llegada desde L2:** `Arrival_East` en `(28, 4.92)`.

La diana está por encima de la galería, a `y = 7`, y la cobertura de `0.7 × 1.804` se interpone en la línea directa desde la zona baja. Por eso el jugador debe usar el arco balístico del orbe, no un disparo recto.

### 4.4 Algoritmos y mecánicas del nivel

La secuencia técnica del nivel es:

1. **Activación del santuario.** `CavernAbilityShrine.Interact` comprueba distancia (`≤ 1.8`), marca el santuario como consagrado en `CavernWorldState` y llama a `CavernAbilitySystem.Unlock(Projectile)`. El HUD muestra el toast de habilidad.
2. **Desplazamiento vertical.** El ascensor es un `WaypointFollower` cinemático con `carryRiders = 1`. El jugador detecta la plataforma en su `CapsuleCast`, obtiene `StepDelta / dt` y suma esa velocidad a su movimiento. El ascensor aplica `SmoothStep` en cada extremo, así que frena antes de invertir.
3. **Apuntado y predicción.** Con `Q` o botón derecho, el jugador apunta. `CavernCombat` calcula la dirección y `CavernTrajectoryPredictor` simula el orbe en su escena física aislada. La línea muestra el arco y el marcador el punto de impacto.
4. **Lanzamiento.** El orbe sale con velocidad `10`, gravedad `1.4` y radio `0.12`. Su `CircleCast` por paso evita atravesar la cobertura o la diana.
5. **Impacto en la diana.** `CavernProjectile.Impact` busca `CavernProjectileSwitch` en el collider y llama a `ReceiveProjectile`. La diana incrementa `ProjectileHits`, se marca activada y abre la puerta.
6. **Transición.** El portal comprueba `requiredSwitch.Activated`. Si es falso, muestra `PUERTA SELLADA — ACTIVA LA DIANA CON ORBE ARCANO`. Si es verdadero, funde, carga L2 y teletransporta a `Arrival_West`.

El slime no es un obstáculo obligatorio, pero introduce el patrón de enemigo: patrulla, daña por contacto y puede eliminarse con melee u orbe. Su muerte queda registrada y no reaparece si el jugador vuelve a la zona durante la misma partida.

### 4.5 Flujo de juego

1. El jugador aparece en el checkpoint `(1.5, 0.82)`.
2. Avanza por el terreno de musgo y enfrenta o esquiva al slime del escalón.
3. Se aproxima al santuario y pulsa `E`/`Y` para despertar el Orbe Arcano.
4. Usa el ascensor para subir a la galería.
5. Apunta por encima de la cobertura y dispara a la diana.
6. La puerta orgánica se abre.
7. Cruza el portal superior hacia Profundidades Húmedas.

### 4.6 Cronología y observaciones

- La intro dura `3.6 s` en el timeline, pero el bloqueo de controles y la transición de cámara usan `4.2 s`.
- El ascensor tarda `2.44 s` por tramo nominal.
- El slime tarda `3.33 s` por tramo nominal.
- El nivel no tiene banco. El checkpoint inicial es el único punto de reaparición.
- El estado del santuario, la diana y el slime se conserva en `CavernWorldState` mientras no se reinicie la partida.
- El objetivo del HUD cambia dinámicamente a `SELLO ABIERTO / CRUZA EL PORTAL SUPERIOR >` cuando la diana está activa.
- La diana no tiene `CavernHealth`: no se puede destruir, solo activar con proyectil.

---

## 5. Nivel 02 — Profundidades Húmedas

### 5.1 Ficha de zona

| Campo | Valor |
|---|---|
| Escena | `Level_02_DeepCavern` |
| Nombre | Profundidades Húmedas |
| Cámara X | `7..29` |
| Cámara Y | `2.8..6.2` |
| Progreso X | `2..33.5` |
| Checkpoint | `(2.8, 0.82)` |
| Fondo de mapa | `(-1, -2, 37, 11)` |
| Color de bioma | `(0.18, 0.52, 0.68, 0.92)` |
| Objetivo | `OBTEN EL SALTO DOBLE SOBRE EL LAGO ACIDO  >` |

### 5.2 Geometría

El nivel introduce un lago ácido y dos ferris móviles.

| Elemento | Posición | Collider |
|---|---|---|
| Refugio oeste | `(4, 0)` | caja `9 × 3.5`; superficie en `y = 0` |
| Orilla este | `(30.5, 1.5)` | caja `9.5 × 3.5`; superficie en `y = 1.5` |
| Refugio central | `(17.5, 2.8)` | caja `4.8 × 0.45`; superficie en `y = 2.8` |
| Lago ácido | `(17.5, -0.8)` | trigger `18 × 1.6`; zona `x = 8.5..26.5`, `y = -1.6..0` |
| Ferry A | `(9.2, 1.2)` | caja `3 × 0.45`; superficie en `y = 1.2` |
| Ferry B | `(21.2, 2.4)` | caja `3 × 0.45`; superficie en `y = 2.4` |
| Recuperación de caída | `(18, -4.2)` | trigger `42 × 1` |
| Muro oeste | `(-1, 6)` | caja `1.3 × 16` |
| Muro este | `(35.8, 6)` | caja `1.3 × 16` |

El lago no es un simple decorado: es un `CavernZone` con `isGoal = 0` e `isFallRecovery = 0`. Al entrar, intenta aplicar 1 de daño con impulso `(-facing × 3, 4)` y, si el daño se acepta, provoca reaparición.

### 5.3 Entidades y objetos funcionales

- **Santuario del Salto Doble:** `(17.5, 3.25)`, trigger `1.9 × 1.8`, radio `1.8`. Desbloquea `DoubleJump`. Título: `Altar de Alas de Polilla`.
- **Slime profundo:** `(29.5, 1.89)`, ruta `East patrol`, velocidad `1.2`, vida 3. Patrulla el banco este.
- **Banco profundo:** `(28.5, 1.95)`, trigger `1.8 × 1.5`, radio `1.8`, cooldown `0.5`. Restaura salud, refresca habilidades aéreas, actualiza el spawn y guarda el mapa.
- **Portal a L3:** `(33.6, 2.6)`, trigger `1.8 × 2.5`, `sourceZone = 1`, `destinationZone = 2`, `requiredAbility = DoubleJump`, llegada `Arrival_West`.
- **Portal de regreso a L1:** `(0.8, 1.2)`, `sourceZone = 1`, `destinationZone = 0`, llegada `Arrival_East`.
- **Punto de llegada desde L1:** `Arrival_West` en `(2.8, 0.82)`.
- **Punto de llegada desde L3:** `Arrival_East` en `(31.2, 2.32)`.

### 5.4 Algoritmos y mecánicas del nivel

#### 5.4.1 Ferris por waypoints

**Ferry A** recorre un rectángulo:

```text
(9.2, 1.2) → (13.4, 1.2) → (13.4, 3.2) → (9.2, 3.2) → cierre
```

Es un bucle de 12.4 unidades. A velocidad `1.7`, completa una vuelta en `7.29 s`. El `SmoothStep` hace que frene en cada esquina.

**Ferry B** recorre un triángulo:

```text
(21.2, 2.4) → (24.8, 4.0) → (25.2, 1.9) → cierre
```

Su longitud es `10.11` y su vuelta dura `5.46 s` a `1.85`.

Ambos tienen `carryRiders = 1`. El jugador se apoya en ellos, el `CapsuleCast` detecta el `WaypointFollower` y suma `StepDelta / dt` a su velocidad. El transporte no es un parentesco de transform: es una transferencia explícita de velocidad.

#### 5.4.2 Salto doble

El santuario desbloquea `DoubleJump`. A partir de ahí:

- `AirJumpsRemaining` devuelve 1 si la habilidad está activa y `jumpsUsed < 2`;
- el primer salto en suelo pone `jumpsUsed = 1`;
- el segundo salto aéreo pone `jumpsUsed = 2`;
- un tercer salto se rechaza;
- el evento `DoubleJumped` alimenta VFX y audio;
- al tocar suelo, `jumpsUsed` vuelve a 0.

El HUD muestra la luz de salto aéreo encendida o apagada según `AirJumpsRemaining`.

#### 5.4.3 Peligro ácido

El lago combina dos capas de castigo:

1. **Hazard directo:** el trigger del lago intenta 1 de daño y reaparición.
2. **Recuperación inferior:** si el jugador cae por debajo de la zona, el trigger de `y = -4.2` o la comprobación `y < -4.5` del controlador llaman a `RecoverFromFall`.

La lógica exacta del hazard es importante: solo respawnea si `TryDamage` devuelve `true`. Si el jugador está en invulnerabilidad, el trigger puede no aplicar el castigo en ese contacto.

#### 5.4.4 Secuencia de plataformas

La ruta técnica es:

1. Desde el refugio oeste, subir a Ferry A.
2. Usar el ferry para aproximarse al refugio central.
3. Saltar al refugio central y activar el santuario.
4. Continuar con Ferry B hacia la orilla este.
5. Descansar en el banco si se desea.
6. Cruzar el portal, que exige `DoubleJump`.

El requisito del portal no comprueba que el jugador haya usado el doble salto físicamente; comprueba que la habilidad esté desbloqueada.

### 5.5 Flujo de juego

1. Llegada desde L1 a `(2.8, 0.82)`.
2. Avance por el refugio oeste.
3. Espera y sube a Ferry A.
4. Salto al refugio central.
5. Interacción con el santuario: se obtiene Salto Doble.
6. Uso de Ferry B para alcanzar el banco este.
7. Activación del portal a Ruinas Cristalizadas.
8. Si el portal se toca sin la habilidad, aparece el banner de bloqueo.

### 5.6 Cronología y observaciones

- Ferry A: `7.29 s` por vuelta.
- Ferry B: `5.46 s` por vuelta.
- Slime: `2.5 s` por tramo.
- El banco de descanso está en la orilla este, no en el refugio central.
- El portal de regreso permite volver a L1 sin requisitos.
- El lago ácido ocupa `18` unidades de ancho y deja dos masas de terreno a los lados.
- La cámara mantiene el mismo rango vertical que L1 (`2.8..6.2`), aunque la geometría ya introduce plataformas a `y = 3.2` y `y = 4.0`.

---

## 6. Nivel 03 — Ruinas Cristalizadas

### 6.1 Ficha de zona

| Campo | Valor |
|---|---|
| Escena | `Level_03_CrystalRuins` |
| Nombre | Ruinas Cristalizadas |
| Cámara X | `7..29` |
| Cámara Y | `2.8..7.5` |
| Progreso X | `2..33.5` |
| Checkpoint | `(2.8, 0.82)` |
| Fondo de mapa | `(-1, -2, 37, 12)` |
| Color de bioma | `(0.52, 0.42, 0.85, 0.92)` |
| Objetivo | `DESPIERTA EL DASH SOMBRIO Y CRUZA EL ABISMO  >` |

### 6.2 Geometría

| Elemento | Posición | Collider |
|---|---|---|
| Orilla oeste | `(4.5, 0)` | caja `9.5 × 3.5`; superficie en `y = 0` |
| Escalón de cristal A | `(11, 2.2)` | caja `3.6 × 0.45`; superficie en `y = 2.2` |
| Repisa del santuario | `(16.8, 4.2)` | caja `4.8 × 0.45`; superficie en `y = 4.2` |
| Orilla este | `(30.5, 3.2)` | caja `9.5 × 3.5`; superficie en `y = 3.2` |
| Espinas de cristal | `(17.5, -0.8)` | trigger `17 × 1.6`; zona `x = 9..26`, `y = -1.6..0` |
| Muro de cristal | `(28.2, 4.0)` | caja `0.9 × 1.5`, `CavernHealth` 2, `CavernBreakable` |
| Recuperación de caída | `(18, -4.2)` | trigger `42 × 1` |
| Muro oeste | `(-1, 6)` | caja `1.3 × 16` |
| Muro este | `(35.8, 6)` | caja `1.3 × 16` |

El muro rompible se apoya en la orilla este: su base está en `y = 3.25` y su altura es `1.5`. Bloquea el paso hacia la zona del portal hasta que se destruye.

### 6.3 Entidades y objetos funcionales

- **Santuario del Dash:** `(17.2, 4.65)`, trigger `1.9 × 1.8`, radio `1.8`. Desbloquea `Dash`. Título: `Altar de Capa Sombria`.
- **Slime de cristal:** `(29.2, 3.59)`, ruta `Crystal patrol`, velocidad `1.4`, vida 3. Patrulla el banco este.
- **Muro de cristal:** 2 puntos de vida, invulnerabilidad `0.12`. Es destruible por melee o proyectil. Un orbe de daño 2 lo rompe de un golpe; el melee de daño 1 necesita dos.
- **Banco de cristal:** `(5.2, 0.45)`, trigger `1.8 × 1.5`, radio `1.8`, cooldown `0.5`.
- **Portal a L4:** `(33.6, 4.3)`, trigger `1.8 × 2.5`, `sourceZone = 2`, `destinationZone = 3`, `requiredAbility = Dash`, llegada `Arrival_West`.
- **Portal de regreso a L2:** `(0.8, 1.2)`, `sourceZone = 2`, `destinationZone = 1`, llegada `Arrival_East`.
- **Llegada desde L2:** `Arrival_West` en `(2.8, 0.82)`.
- **Llegada desde L4:** `Arrival_East` en `(31.2, 4.0)`.

### 6.4 Algoritmos y mecánicas del nivel

#### 6.4.1 Salto y ascenso hasta el santuario

La ruta vertical usa:

- orilla oeste a `y = 0`;
- escalón A a `y = 2.2`;
- repisa del santuario a `y = 4.2`.

El santuario está a `y = 4.65`, dentro del volumen trigger. La interacción se valida por distancia, no por estar exactamente sobre la repisa. El jugador puede activarlo desde el borde si entra en el radio de `1.8`.

#### 6.4.2 Dash

El dash se desbloquea aquí. Su algoritmo ya está descrito en el núcleo:

- `0.17 s` de duración;
- velocidad `16`;
- gravedad cero durante el impulso;
- invulnerabilidad durante el impulso;
- cooldown `0.85 s`;
- desplazamiento teórico `2.72`.

En este nivel el dash cumple dos funciones:

1. **Movilidad:** cruzar la zona de espinas y alcanzar la orilla este.
2. **Invulnerabilidad:** atravesar el tramo de daño sin recibir un golpe si el tiempo coincide.

El dash no es un simple “impulso” visual: mientras está activo, el controlador retorna antes de aplicar gravedad y control horizontal, por lo que la trayectoria es estrictamente horizontal.

#### 6.4.3 Espinas y suelo peligroso

Las espinas forman una franja continua de `17` unidades entre `x = 9` y `x = 26`, con techo en `y = 0`. No son un pozo: son un suelo de hazard. El jugador puede saltar desde el escalón o la repisa, pero el dash permite atravesar el tramo con más margen.

El contacto con las espinas usa la lógica de `CavernZone`: 1 de daño y reaparición si el daño se acepta. La zona de recuperación inferior cubre una caída más profunda.

#### 6.4.4 Muro rompible

`CavernBreakable` se suscribe a `CavernHealth.Died`. Cuando la salud llega a 0:

1. marca el objeto como roto en `CavernWorldState`;
2. desactiva el `GameObject`;
3. deja de bloquear el paso.

Al recargar la zona, `Start` consulta `IsObjectBroken` y mantiene el muro desactivado. El muro no tiene animación de destrucción; su “feedback” es la desactivación inmediata y el hitstop/partículas del golpe.

#### 6.4.5 Portal con requisito de dash

El portal a L4 comprueba `requiredAbility = Dash`. Si el jugador llega sin la habilidad, el trigger no inicia la transición y publica el mensaje de bloqueo. La comprobación se hace tanto en `OnTriggerEnter2D` como en `CavernWorldManager.TryTransition`.

### 6.5 Flujo de juego

1. Llegada desde L2 a `(2.8, 0.82)`.
2. Ascenso por el escalón de cristal.
3. Salto a la repisa del santuario.
4. Activación del Dash Sombrío.
5. Cruce de las espinas con dash y salto.
6. Llegada a la orilla este.
7. Destrucción del muro de cristal.
8. Entrada al portal a Santuario Umbrío.

### 6.6 Cronología y observaciones

- Slime: `2.14 s` por tramo.
- Dash: `0.17 s` de impulso y `0.85 s` de recarga.
- Muro: 2 golpes melee o 1 orbe.
- La cámara amplía su rango vertical hasta `7.5`, acompañando la subida al santuario.
- El mapa de la zona tiene `24 × 8 = 192` celdas.
- El portal de regreso a L2 no exige habilidad.
- El muro rompible está en el camino al portal, no en una rama opcional.

---

## 7. Nivel 04 — Santuario Umbrío

### 7.1 Ficha de zona

| Campo | Valor |
|---|---|
| Escena | `Level_04_UmbralSanctum` |
| Nombre | Santuario Umbrío |
| Cámara X | `7..29` |
| Cámara Y | `2.8..10.2` |
| Progreso X | `2..33.5` |
| Checkpoint | `(2.8, 0.82)` |
| Fondo de mapa | `(-1, -2, 37, 15)` |
| Color de bioma | `(0.35, 0.34, 0.72, 0.92)` |
| Objetivo | `OBTEN LA GARRA DE MANTIS Y ESCALA EL POZO  >` |

### 7.2 Geometría

El nivel es una cámara vertical con dos chimeneas y una meseta superior.

| Elemento | Posición | Collider |
|---|---|---|
| Recinto oeste | `(4.2, 0)` | caja `8.5 × 3.5`; superficie en `y = 0` |
| Isla del altar central | `(17, 0.8)` | caja `5.6 × 0.45`; superficie en `y = 0.8` |
| Foso umbrío | `(14, -1)` | trigger `24 × 1.6`; zona `x = 2..26`, `y = -1.8..-0.2` |
| Chimenea oeste | `(19.71, 7.01)` | caja `0.95 × 7.2`; `x = 19.235..20.185`, `y = 3.41..10.61` |
| Chimenea este | `(24.77, 5.2)` | caja `0.95 × 10.31`; `x = 24.295..25.245`, `y ≈ -0.31..10.0` |
| Meseta superior | `(30.5, 9.2)` | caja `9 × 3.5`; superficie en `y = 9.2` |
| Techo del santuario | `(18, 13.8)` | caja `38 × 0.6` |
| Recuperación de caída | `(18, -4.2)` | trigger `42 × 1` |
| Muro oeste | `(-1, 6)` | caja `1.3 × 16` |
| Muro este | `(35.8, 6)` | caja `1.3 × 16` |

La separación libre entre las caras interiores de las chimeneas es de aproximadamente `4.11` unidades: suficiente para alternar saltos de pared, pero no para subir con un solo salto.

### 7.3 Entidades y objetos funcionales

- **Santuario de la Garra de Mantis:** `(17, 1.25)`, trigger `1.9 × 1.8`, radio `1.8`. Desbloquea `WallJump`. Título: `Altar de Garra de Mantis`.
- **Slime umbrío:** `(15.2, 1.19)`, ruta `Umbral patrol`, velocidad `1.3`, vida 3. Patrulla la isla del altar.
- **Banco umbrío:** `(29, 9.65)`, trigger `1.8 × 1.5`, radio `1.8`, cooldown `0.5`.
- **Portal a L5:** `(33.6, 10.3)`, trigger `1.8 × 2.5`, `sourceZone = 3`, `destinationZone = 4`, `requiredAbility = WallJump`, llegada `Arrival_West`.
- **Portal de regreso a L3:** `(0.8, 1.2)`, `sourceZone = 3`, `destinationZone = 2`, llegada `Arrival_East`.
- **Llegada desde L3:** `Arrival_West` en `(2.8, 0.82)`.
- **Llegada desde L5:** `Arrival_East` en `(31.2, 10.0)`.
- **Rótulo `WJ tutorial`:** muestra `SALTO DE PARED`.

### 7.4 Algoritmos y mecánicas del nivel

#### 7.4.1 Salto de pared

El salto de pared se desbloquea en este nivel, pero el controlador ya contiene su lógica:

1. Si no está en suelo, no está en dash y tiene la habilidad, lanza cápsulas laterales.
2. Detecta una pared si la normal horizontal supera `0.7`.
3. Solo entra en `IsWallSliding` si el jugador está cayendo y empuja hacia la pared.
4. Durante el deslizamiento, la gravedad se reduce a `0.5 × normal` y la caída se limita a `2.6`.
5. Si hay salto bufferizado y deslizamiento, aplica `(-wallDirection × 8.2, 10.2)`.
6. Bloquea el control horizontal durante `0.12 s`.
7. Marca `jumpsUsed = 1`, por lo que aún queda un salto aéreo si el doble salto está desbloqueado.

La alternancia entre las dos chimeneas produce una escalada en zigzag. La chimenea oeste nace a `y = 3.41`, así que la parte baja se resuelve desde la isla central; la chimenea este llega casi al suelo.

#### 7.4.2 Foso umbrío

El foso es un hazard de `24 × 1.6` centrado en `(14, -1)`. Cubre `x = 2..26` y queda por debajo de la isla central. Al entrar, aplica 1 de daño y reaparición si el daño se acepta. La recuperación inferior está a `y = -4.2`.

#### 7.4.3 Ascenso y meseta superior

La ruta vertical:

1. Desde la isla central, saltar a la chimenea oeste o este.
2. Alternar saltos de pared hasta superar `y = 9.2`.
3. Saltar a la meseta superior, que comienza en `x = 26`.
4. Descansar en el banco de `(29, 9.65)` si se desea.
5. Entrar al portal de `(33.6, 10.3)`.

El portal está a `y = 10.3`, con base en `9.05`, ligeramente por debajo de la superficie de la meseta (`9.2`). El trigger queda embebido en el suelo, de modo que se activa al caminar por la meseta.

#### 7.4.4 Bloqueo por habilidad

El portal requiere `WallJump`. Sin la habilidad:

- el trigger muestra el mensaje de bloqueo;
- `TryTransition` rechaza la transición;
- el jugador puede seguir explorando, pero no avanzar.

La comprobación no depende de que el jugador haya tocado una pared: depende de `CavernAbilitySystem.Has(WallJump)`.

### 7.5 Flujo de juego

1. Llegada desde L3 a `(2.8, 0.82)`.
2. Cruce del santuario oeste hacia la isla central.
3. Activación del santuario de la Garra de Mantis.
4. Escalada por las chimeneas con salto de pared.
5. Salto a la meseta superior.
6. Banco y portal a Corazón del Vacío.

### 7.6 Cronología y observaciones

- Slime: `2.77 s` por tramo.
- La cámara sube hasta `10.2`, el rango vertical más alto hasta este punto.
- El mapa tiene `24 × 10 = 240` celdas.
- El foso no es un simple vacío: es un hazard con daño y reaparición.
- La meseta superior tiene una superficie de `9 × 3.5` y el portal se apoya en su borde este.
- El nivel usa dos paredes casi verticales como “escalera” de salto de pared.

---

## 8. Nivel 05 — Corazón del Vacío

### 8.1 Ficha de zona

| Campo | Valor |
|---|---|
| Escena | `Level_05_VoidHeart` |
| Nombre | Corazón del Vacío |
| Cámara X | `7..30` |
| Cámara Y | `2.8..10.5` |
| Progreso X | `2..34.5` |
| Checkpoint | `(2.8, 0.82)` |
| Fondo de mapa | `(-1, -2, 38, 15)` |
| Color de bioma | `(0.82, 0.65, 0.28, 0.92)` |
| Objetivo | `DOMINA LAS CUATRO HABILIDADES HASTA EL UMBRAL  >` |

### 8.2 Geometría

| Elemento | Posición | Collider |
|---|---|---|
| Entrada del vacío | `(4, 0)` | caja `8.2 × 3.5`; superficie en `y = 0` |
| Base de la torre | `(13.5, 0.8)` | caja `4 × 0.45`; superficie en `y = 0.8` |
| Torre oeste | `(14, 6.2)` | caja `0.95 × 7`; `x = 13.525..14.475`, `y = 2.7..9.7` |
| Torre este | `(18, 4.8)` | caja `0.95 × 8.8`; `x = 17.525..18.475`, `y = 0.4..9.2` |
| Puente alto | `(22.5, 8.2)` | caja `6.2 × 0.45`; superficie en `y = 8.2` |
| Sello del vacío | `(26.5, 9)` | caja `0.9 × 1.5`, `CavernHealth` 2, `CavernBreakable` |
| Plataforma del santuario final | `(31.8, 6.5)` | caja `8.5 × 3.5`; superficie en `y = 6.5` |
| Banco final | `(29.8, 6.95)` | trigger `1.8 × 1.5` |
| Meta final | `(34.2, 7.6)` | trigger `1.4 × 2.6`, `isGoal = 1` |
| Recuperación de caída | `(18, -3.04)` | trigger `44 × 1` |
| Muro oeste | `(-1, 6)` | caja `1.3 × 16` |
| Muro este | `(36.8, 6)` | caja `1.3 × 16` |

La separación libre entre torres es de `3.05` unidades. El puente alto comienza en `x = 19.4` y termina en `x = 25.6`. El sello ocupa `x = 26.05..26.95`, justo después del puente.

### 8.3 Entidades y objetos funcionales

- **Guardián del Vacío:** `(20.2, 8.59)`, ruta `Guardian patrol`, velocidad `1.65`, vida 3, daño por contacto 1. Usa el mismo `EnemySlime`, pero con nombre, ruta y velocidad propios.
- **Sello del Vacío:** 2 puntos de vida, invulnerabilidad `0.12`, destruible con melee u orbe.
- **Banco final:** `(29.8, 6.95)`, trigger `1.8 × 1.5`, radio `1.8`, cooldown `0.5`. Actualiza el spawn a su posición.
- **Meta final:** `(34.2, 7.6)`, `CavernZone` con `isGoal = 1`. Al entrar, llama a `CavernGameSession.ReachGoal()`.
- **Portal de regreso a L4:** `(0.8, 1.2)`, `sourceZone = 4`, `destinationZone = 3`, llegada `Arrival_East`.
- **Llegada desde L4:** `Arrival_West` en `(2.8, 0.82)`.
- **Rótulo `Goal label`:** muestra `UMBRAL DEL VACIO`.

No hay portal de avance: el nivel termina en la meta.

### 8.4 Algoritmos y mecánicas del nivel

#### 8.4.1 Escalada de la torre

La torre se resuelve con salto de pared entre dos paredes separadas por `3.05` unidades:

- torre oeste: `y = 2.7..9.7`;
- torre este: `y = 0.4..9.2`;
- base de entrada a `y = 0.8`.

El jugador entra desde el oeste, sube a la base y alterna paredes. La pared este es más alta en su base, así que permite iniciar la escalada desde el suelo. Al llegar arriba, salta al puente alto.

#### 8.4.2 Puente y sello

El puente alto tiene `6.2` unidades de longitud y superficie en `y = 8.2`. El guardián patrulla entre `x = 20.2` y `x = 24.8`, sobre el puente.

El sello del vacío bloquea el extremo este del puente. Tiene 2 de vida:

- un orbe de daño 2 lo destruye de inmediato;
- el melee necesita dos golpes;
- su muerte se registra en `CavernWorldState`;
- al recargar la zona, permanece roto.

#### 8.4.3 Guardián

El guardián reutiliza el algoritmo de `EnemySlime`:

- patrulla con `SmoothStep` entre dos puntos;
- daña por contacto con `TryDamage(1, (dirección × 6, 4))`;
- respeta la invulnerabilidad del jugador;
- tiene 3 de vida y `0.18` de invulnerabilidad;
- muere en 3 golpes melee o 2 orbes;
- al morir, se encoge durante `0.28 s` y se desactiva.

No tiene una IA de persecución. Su comportamiento es determinista y depende de la ruta, la orientación y el contacto.

#### 8.4.4 Meta final

`CavernZone` con `isGoal` llama a `ReachGoal`:

1. Si los controles están bloqueados, ignora la entrada.
2. Marca `Completed = true`.
3. Activa el panel de finalización.
4. Cambia el objetivo a `UMBRAL ALCANZADO`.
5. Cambia el progreso a `100% / COMPLETADO`.

A partir de ese momento, `ControlsLocked` devuelve `true` porque `Completed` es verdadero.

### 8.5 Flujo de juego

1. Llegada desde L4 a `(2.8, 0.82)`.
2. Avance hasta la base de la torre.
3. Escalada con salto de pared.
4. Cruce del puente alto.
5. Enfrentamiento o evasión del guardián.
6. Destrucción del sello del vacío.
7. Descenso al santuario final.
8. Descanso opcional en el banco final.
9. Entrada en el Umbral del Vacío y final de la partida.

### 8.6 Cronología y observaciones

- Guardián: `2.79 s` por tramo nominal.
- Sello: 2 golpes melee o 1 orbe.
- La cámara sube hasta `10.5`, el rango más alto del juego.
- El mapa tiene `24 × 10 = 240` celdas.
- El banco final es opcional, pero cambia el punto de reaparición si se usa.
- El nivel no exige una habilidad concreta en un portal; la geometría de la torre presupone el salto de pared y el sello presupone combate.
- El texto del objetivo menciona las cuatro habilidades, pero la meta no ejecuta una comprobación explícita de todas ellas.

---

## 9. Matriz comparativa de los cinco niveles

### 9.1 Progresión y puertas

| Nivel | Habilidad | Puerta / requisito | Comprobación real |
|---|---|---|---|
| 01 | Orbe Arcano | Diana de proyectil | `requiredSwitch.Activated` |
| 02 | Salto Doble | Portal a L3 | `CavernAbility.DoubleJump` |
| 03 | Dash | Portal a L4 | `CavernAbility.Dash` |
| 04 | Garra de Mantis | Portal a L5 | `CavernAbility.WallJump` |
| 05 | — | Sello rompible + meta | `CavernBreakable` y `CavernZone.isGoal` |

### 9.2 Enemigos, bancos y peligros

| Nivel | Enemigo | Ruta | Velocidad | Vida | Banco | Hazard principal |
|---|---|---|---:|---:|---|---|
| 01 | Slime de entrada | `5..8` | 0.9 | 3 | No | Caída |
| 02 | Slime profundo | `29.5..32.5` | 1.2 | 3 | Sí | Lago ácido |
| 03 | Slime de cristal | `29.2..32.2` | 1.4 | 3 | Sí | Espinas |
| 04 | Slime umbrío | `15.2..18.8` | 1.3 | 3 | Sí | Foso umbrío |
| 05 | Guardián del Vacío | `20.2..24.8` | 1.65 | 3 | Sí | Caída / guardián |

### 9.3 Cámara y mapa

| Nivel | Cámara Y | Celdas de mapa | Salida | Punto de llegada |
|---|---|---|---|---|
| 01 | `2.8..6.2` | 154 | Portal a L2 | `Arrival_East` |
| 02 | `2.8..6.2` | 168 | Portal a L3 | `Arrival_East` |
| 03 | `2.8..7.5` | 192 | Portal a L4 | `Arrival_East` |
| 04 | `2.8..10.2` | 240 | Portal a L5 | `Arrival_East` |
| 05 | `2.8..10.5` | 240 | Meta final | — |

### 9.4 Lectura de conjunto

La dificultad no crece por cantidad de enemigos —hay uno por nivel— sino por:

- la complejidad de la geometría vertical;
- la introducción de plataformas móviles;
- los hazards con reaparición;
- la necesidad de encadenar habilidades;
- la precisión del salto de pared;
- la presencia de un guardián en el tramo final.

El nivel 1 enseña movimiento, combate y balística. El 2 introduce transporte y salto doble. El 3 introduce dash y destrucción de muros. El 4 introduce salto de pared y escalada vertical. El 5 combina todas las habilidades en una torre, un puente, un sello y una meta.

---

## 10. Inventario técnico

| Clase / archivo | Técnica implementada | Parámetros clave |
|---|---|---|
| `WaypointPath.cs` | Parametrización por longitud de arco, `PingPong`/`Repeat`, `SmoothStep` | Segmentos, `speed`, `pingPong` |
| `WaypointFollower.cs` | Movimiento cinemático, predicción, knockback amortiguado | `StepDelta`, `phaseOffset`, `exp(-8t)` |
| `CavernPlayerController.cs` | Movimiento con aceleración, coyote, buffer, salto variable, gravedad asimétrica, dash, pared | `5.2`, `10.5`, `16`, `0.17`, `0.85` |
| `CavernCombat.cs` | Melee direccional, pogo, retroceso, alma, focus, proyectil | `1`, `0.35`, `0.14`, `11`, `33`, `0.85` |
| `CavernProjectile.cs` | Barrido por `CircleCast`, impacto con daño y switch | `2`, `0.12`, `1.4`, `4 s` |
| `CavernTrajectoryPredictor.cs` | Escena física aislada, copia de colliders, simulación y dibujo | `120` pasos, `0.12`, `1.4` |
| `EnemySlime.cs` | Patrulla cinemática, contacto, animación, muerte y estado | `3` HP, `0.18`, `0.8`, `18 fps` |
| `CavernHealth.cs` | Daño, invulnerabilidad, flash, muerte, curación | `5`, `0.85`, `0.12` |
| `CavernProjectileSwitch.cs` | Interruptor exclusivo de proyectil, puerta y estado | `0.42`, `ProjectileHits` |
| `CavernAbilityShrine.cs` | Desbloqueo de habilidad por interacción | `1.8`, `CavernAbility` |
| `CavernBench.cs` | Curación, spawn, commit de mapa | `0.5`, `1.8` |
| `CavernWorldState.cs` | Estado por clave `escena:ruta` | 4 `HashSet` |
| `CavernWorldManager.cs` | Streaming aditivo, catálogo, transiciones, progreso | 5 zonas, `0.8 s` |
| `SceneTransitionTrigger.cs` | Trigger 2D, requisitos, mensajes de bloqueo | `1.8 × 2.5` |
| `CavernGameSession.cs` | Intro, respawn, objetivo, reinicio | `4.2 s`, `0.4 s` |
| `CavernMapSystem.cs` | Rejilla, revelado radial, guardado JSON | `1.6`, `3.2` |
| `CavernMapUI.cs` | Texturas por zona, minimapa, mapa completo | `200 × 100`, `1100 × 620` |
| `CavernHUDController.cs` | UI y sprites procedurales, máscaras, alma, prompts | `36 × 44`, `64 × 64`, `0.72` |
| `CavernCameraFollow.cs` | Intro, `SmoothDamp`, look-ahead, shake Perlin | `0.22`, `1.7`, `0.35` |
| `CavernParallax.cs` | Desplazamiento relativo a cámara | `0.78/0.55/0.35/0.15` |
| `CavernVFX.cs` | Partículas por evento | `8..18` partículas |
| `CavernAudioFeedback.cs` | SFX con pitch aleatorio | `0.75`, `0.28 s` |
| `CavernHitstop.cs` | Congelación temporal | `0.04`, `0.055`, `0.05` |

---

## 11. Evidencia y verificación

### 11.1 Fuentes principales

- `Assets/_Project/Scenes/MossyCavernCore.unity`
- `Assets/_Project/Scenes/Levels/Level_01_Entrance.unity`
- `Assets/_Project/Scenes/Levels/Level_02_DeepCavern.unity`
- `Assets/_Project/Scenes/Levels/Level_03_CrystalRuins.unity`
- `Assets/_Project/Scenes/Levels/Level_04_UmbralSanctum.unity`
- `Assets/_Project/Scenes/Levels/Level_05_VoidHeart.unity`
- `Assets/_Project/Scripts/MossyCavern/`
- `Assets/_Project/MossyCavern/Prefabs/PF_CavernPlayer.prefab`
- `Assets/_Project/MossyCavern/Prefabs/PF_CavernPlayerAdvanced.prefab`
- `Assets/_Project/MossyCavern/Prefabs/PF_EnemySlime.prefab`
- `Assets/_Project/MossyCavern/Prefabs/PF_CavernOrb.prefab`
- `Assets/_Project/MossyCavern/Prefabs/SceneTransitionTrigger.prefab`

Los valores de vida, daño, colliders, waypoints, portales, cámaras y mapas se obtuvieron directamente de los archivos serializados de escena y prefab, no de valores por defecto del código.

### 11.2 Pruebas disponibles

En `Captures/MossyCavern/`:

| Archivo | Checks | Resultado |
|---|---:|---|
| `AdvancedSmokeTest.json` | 29 | `passed` |
| `WorldSmokeTest.json` | 30 | `passed` |
| `SmokeTest.json` | 20 | `passed` |

Las tres capturas registran todos sus checks como aprobados.

### 11.3 Observaciones técnicas

1. **Predictor y escenas aditivas.** En el core, `CavernTrajectoryPredictor.worldRoot` apunta al transform `MOSSY_CAVERN` (fileID `1642516826`). Las escenas de nivel se cargan de forma aditiva y no se reparentan bajo esa raíz. Por tanto, la copia de colliders del predictor toma los objetos del core, pero no la geometría de la escena aditiva cargada. La predicción puede no coincidir con todos los obstáculos reales del nivel. Es una limitación de integración entre dos decisiones correctas por separado: streaming aditivo y predicción por copia de colliders.

2. **Mapa guardado sin lectura.** `CavernMapSystem.SaveProgress` escribe `mossy_cavern_map.json`, pero el código revisado no contiene una lectura de ese archivo al iniciar. La exploración persiste en memoria durante la sesión; el archivo es una salida de guardado, no un sistema de carga completo.

3. **Audio sin clips serializados.** `CavernAudioFeedback` se añade en runtime y tiene toda la lógica de eventos, pitch y volumen, pero los campos de clips no están asignados en el prefab revisado. La técnica está implementada; la reproducción efectiva requiere configurar los clips.

4. **Duración de intro.** El timeline `CavernIntro.playable` dura `3.6 s` a 60 fps. El bloqueo de controles y la cámara usan `4.2 s`. Es una diferencia deliberada de `0.6 s` para que la cámara termine de acomodarse después del timeline.

5. **Raíz inactiva.** `_SingleLevel_Preserved` está desactivada. Contiene una versión monolítica antigua y no forma parte del flujo aditivo actual.

6. **Waypoints con velocidad cero en nodos.** `SmoothStep` se aplica por segmento. Esto produce una desaceleración visible en cada waypoint. En ferris y ascensores es parte del “peso” del movimiento; en enemigos hace que la patrulla tenga pausas naturales en los extremos.

7. **Estado de partida en memoria.** `CavernWorldState` no se serializa. Al cerrar el juego se pierden interruptores, enemigos derrotados, muros rotos y santuarios. El reinicio con `R` limpia explícitamente todos esos conjuntos.

---

## 12. Conclusiones

Mossy Cavern implementa un conjunto coherente de técnicas de plataformas 2D y combate:

- **Movimiento:** aceleración, coyote time, jump buffer, salto variable, gravedad asimétrica, apex hang, dash con invulnerabilidad y salto de pared.
- **Combate:** melee direccional con hitbox temporal, pogo, retroceso, alma, focus y orbe balístico con barrido.
- **Predicción:** simulación real en una escena Physics2D aislada, con copia de colliders y plataformas móviles previstas.
- **Enemigos:** patrulla cinemática por waypoints, daño por contacto, invulnerabilidad, muerte y persistencia.
- **Mundo:** streaming aditivo de cinco zonas, portales con requisitos, checkpoints, bancos y estados persistentes.
- **Navegación:** mapa por rejilla con revelado radial, texturas por zona y minimapa.
- **Presentación:** cámara con intro, look-ahead y shake; parallax de cuatro capas; HUD y sprites procedurales; partículas, audio y hitstop.

La progresión está bien delimitada por habilidades y geometría: el orbe abre la primera puerta, el salto doble introduce el transporte aéreo, el dash resuelve el cruce de espinas, el salto de pared convierte las chimeneas en una escalera y el último nivel combina torre, puente, sello y meta.

El diseño técnico es determinista y legible: cada sistema tiene parámetros explícitos, cada zona tiene una función clara y cada habilidad modifica una capacidad concreta del controlador. Esa claridad es la que permite que el conjunto se comporte como un metroidvania completo sin depender de sistemas opacos o de comportamiento emergente no controlado.
