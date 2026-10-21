# Segundo avance del proyecto — Mossy Cavern

Presentación de 12 diapositivas. Duración orientativa: 8–10 minutos.
Las mismas notas están incluidas como notas del orador en el PPTX.

## 01. Portada

Este segundo avance se centra en dos sistemas que conectan programación y diseño de niveles: las rutas por Waypoints y la trayectoria predictiva de los proyectiles. Las capturas son del prototipo real. El objetivo no es únicamente mover objetos o disparar: buscamos que el jugador lea el escenario, anticipe el movimiento y use la física para avanzar. La presentación muestra lo implementado y las pruebas registradas, sin afirmar que el juego completo esté terminado.

## 02. Alcance del segundo avance

El mundo se organiza en Level_01_Entrance y Level_02_DeepCavern. Ambas son zonas de una misma escena, no cargas de archivos de escena separados. Entrada presenta rutas horizontales y un ascensor; Profundidades combina plataformas de varios puntos con un lago ácido. La puerta entre ambas introduce un requisito de progreso: acertar una diana con un proyectil parabólico. La salud y los estados relevantes permanecen en el mismo jugador al viajar.

## 03. Arquitectura de Waypoints

WaypointPath almacena referencias a Transforms y evalúa los segmentos del camino. WaypointFollower reutiliza esa evaluación para mover slimes y plataformas mediante un Rigidbody2D cinemático. Ping-pong recorre el camino y vuelve; Loop añade el segmento de cierre y repite el circuito. La interpolación SmoothStep suaviza cada segmento, por lo que la velocidad instantánea no es constante. El parámetro speed controla el avance nominal por el recorrido. Los Gizmos facilitan revisar puntos y segmentos en el Editor.

## 04. Patrullas del Nivel 1

Las dos patrullas superiores tienen exactamente dos puntos y se desplazan horizontalmente. Sus límites están dentro de las plataformas para que el movimiento sea legible y no parezca arbitrario. El jugador puede observar el ritmo y decidir cuándo saltar, atacar o esperar. El diagrama es esquemático y está basado en las coordenadas implementadas; no se presenta como una captura del Editor. El recorte de la derecha sí muestra un slime del nivel durante el juego.

## 05. Ascensor vertical

El ascensor utiliza los puntos (18,7; 0,3) y (18,7; 4,2), con un desnivel de 3,9 unidades. Se mueve en Ping-pong y conecta la zona baja con la plataforma de salida. El controlador del jugador incorpora la velocidad del soporte, de modo que la plataforma no se mueve simplemente debajo de él. La prueba registrada comprobó contacto y transporte vertical: jugador en y=4,57 y plataforma en y=3,85, conservando la separación de aproximadamente 0,72 unidades.

## 06. Circuitos del Nivel 2

En Profundidades cada ferri recorre un circuito cerrado de cuatro puntos. El primero combina segmentos horizontales y verticales; el segundo añade diagonales. Los círculos con letras son anotaciones de presentación sobre una captura real. La cámara se alejó temporalmente para mostrar todo el nivel, por eso el jugador aparece más pequeño. Las plataformas cruzan el lago ácido y existe un refugio central. La reutilización de WaypointFollower permite variar el reto cambiando los puntos, la velocidad nominal y el tipo de circuito.

## 07. Visualización de la trayectoria

Mientras el jugador mantiene RMB o Q, se recalcula la previsión con la dirección de apuntado. LineRenderer dibuja las posiciones simuladas y un anillo señala el primer choque. La línea no representa un disparo ya lanzado: es información para elegir el ángulo. En este caso permite ver si se supera la roca y si el orbe puede alcanzar la diana. El jugador dispara con el botón izquierdo o F cuando está conforme con la previsión.

## 08. Cómo se calcula la previsión

La previsión utiliza una escena física 2D aislada. Se reinicia un cuerpo fantasma y se aplica el mismo impulso que al orbe real, con la misma masa, gravedad, radio y Time.fixedDeltaTime. El solver genera las posiciones y CircleCast detecta el primer obstáculo. Además, las copias de slimes y plataformas se sitúan en posiciones futuras evaluadas con WaypointFollower.PredictPosition. Esto conecta ambos sistemas. La precisión depende del estado previsto: daño, knockback o destruir una barrera puede cambiar el futuro y requiere recalcular. El mundo local se limpia al desactivar el predictor.

## 09. El puzle balístico

El jugador se coloca en el marcador dorado y busca una trayectoria que pase por encima de la cobertura. La flecha roja punteada es una anotación esquemática de tiro bloqueado; la parábola amarilla proviene del juego. Sólo un CavernProjectile puede activar la diana, que no tiene salud ni interacción E. Al recibir el impacto se desactiva la barrera orgánica. El portal también verifica el estado del puzle, por lo que rodear físicamente la puerta no permite omitir el requisito. La diana no se puede abrir con melee.

## 10. Pruebas y límites de la evidencia

El informe del mundo registra 30 comprobaciones aprobadas. Incluye referencias de los siete seguidores, movimiento, transporte del ascensor, trayectoria con impacto real, puerta, portales y conservación del estado. En el caso estático del puzle, el impacto previsto y el real coincidieron al redondear a seis decimales. Esto no implica una garantía de error cero para todas las situaciones dinámicas. La automatización utiliza entradas del Editor y reposicionamientos para preparar los casos; no acredita un recorrido manual completo sin teletransportes.

## 11. Demostración e integración

Para presentar el avance conviene seguir cuatro momentos: observar una patrulla y el ascensor, mostrar cómo cambia la línea al apuntar, disparar para abrir la puerta y cruzar al segundo nivel para ver sus circuitos. También se puede volver por el portal de retorno y mostrar que la puerta permanece abierta y la salud no se reinicia. Los checkpoints siguen la zona actual. R es un reinicio explícito de toda la expedición. Se conserva estado dentro de la partida, pero todavía no existe un guardado persistente en disco.

## 12. Conclusión y próximos pasos

El segundo avance deja una base funcional y reutilizable: un sistema de rutas para varios tipos de objetos y una previsión física que participa directamente en un puzle de progreso. Las pruebas registradas respaldan su integración en dos zonas. Los próximos pasos son propuestas, no funciones ya terminadas: completar una prueba manual de todo el recorrido, ajustar la dificultad y medir el coste del predictor para optimizarlo. Se incluyen el informe JSON, la documentación del mundo y las capturas como evidencias del trabajo.
