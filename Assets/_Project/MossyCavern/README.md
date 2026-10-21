# Mossy Cavern — El umbral verde

> **Mundo de dos zonas:** abre `Assets/_Project/Scenes/MossyCavernWorld.unity`.
> [InterconnectedWorld.md](InterconnectedWorld.md) describe los portales,
> el ascensor, los ferris, el puzle balístico y la conservación del estado.

> **Versión ampliada:** consulta [AdvancedMechanics.md](AdvancedMechanics.md)
> para doble salto, dash, melee, proyectiles predictivos, slimes, plataformas
> móviles e interruptor. Los controles siguientes describen el movimiento base.

## Jugar

Abre `Assets/_Project/Scenes/MossyCavernPlayable.unity` y pulsa **Play**.
La introducción abre el sello de piedra durante 3,6 segundos y devuelve la cámara
al jugador; los controles se habilitan a los 4,2 segundos. Haz clic en la vista
**Game** para que Unity reciba el teclado.

| Acción | Teclado | Mando |
| --- | --- | --- |
| Mover | A/D o flechas izquierda/derecha | Stick izquierdo o cruceta |
| Saltar | Espacio, W o flecha arriba | Botón sur (A/Cruz) |
| Reiniciar | R | Select/View |

Avanza hacia la derecha, usa las plataformas para superar las dos zonas de
espinas y entra en el umbral luminoso. Las espinas y las caídas devuelven al
inicio. La salida muestra el panel de victoria; R permite volver a jugar.

## Organización

- `Art/Environment`: seis atlas Mossy copiados desde `ThirdParty`.
- `Art/Player`: 48 fotogramas originales de BlueWizard (Idle, Run y Jump).
- Importación: **512 PPU, Bilinear, sin compresión, sin mipmaps, Clamp**, sin
  reducir la resolución de origen. Se conservaron los cortes existentes.
- `Animations`: tres clips de sprites y un AnimatorController.
- `Prefabs`: jugador, plataforma y zona de espinas reutilizables.
- `Timeline/CavernIntro.playable`: pista Animation ligada a `Exit Gate Motion`.
- `Materials`: material de sprites Built-in y material físico sin fricción.
- Scripts de ejecución: `Assets/_Project/Scripts/MossyCavern/`.
- Construcción y pruebas: `Assets/_Project/Editor/MossyCavern/`.

El nivel usa SpriteRenderers y físicas **2D**: Rigidbody2D, CapsuleCollider2D
del jugador y BoxCollider2D para plataformas, paredes, techo y zonas trigger.
La detección de suelo utiliza un barrido del colisionador, filtrado a la capa
Ground y con comprobación de la normal; incluye tolerancia de salto de 0,1 s
y un buffer de entrada de 0,12 s. La cámara usa seguimiento amortiguado.

`Template1.unity`, los scripts existentes y los archivos de `ThirdParty` no
fueron modificados. Los 14 objetos raíz del escenario original también están
conservados, desactivados, en `_Template1_Original_Preserved` dentro de la copia.

## Verificación reproducible mediante MCP

En Play Mode, ejecutar con `execute_code`:

```csharp
return MossyCavern.Editor.CavernSmokeTest.Start();
```

Consultar el resultado, una vez terminada la prueba:

```csharp
return MossyCavern.Editor.CavernSmokeTest.Status();
```

La prueba usa frames reales de Play Mode y Physics2D. Comprueba apertura de la
puerta, Idle/Run/Jump, suelo, movimiento en ambos sentidos, salto, aterrizaje,
reaparición por espinas y caídas, objetivo, reinicio y un recorrido completo
desde el inicio hasta la salida sin teletransportes en ese recorrido final.
Las entradas automáticas solo existen en el Editor, no en las builds.

La evaluación de Timeline se realiza mediante `PlayableDirector.time` y
`Evaluate()` desde MCP. Se debe obtener Y = 0 en t = 0 y Y = 4,4 en t = 3,6.
Tras evaluar en edición, restablecer t = 0 antes de guardar la escena.
