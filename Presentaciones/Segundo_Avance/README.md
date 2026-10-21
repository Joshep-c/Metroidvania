# Segundo avance del proyecto — Mossy Cavern

- **Mossy_Cavern_Segundo_Avance.pptx**: presentación editable, formato 16:9.
- **Mossy_Cavern_Segundo_Avance.pdf**: las mismas diapositivas exportadas desde PowerPoint.
- **Guion_Exposicion.md**: notas para una exposición de aproximadamente 8–10 minutos.
- **Vista_Previa.jpg**: miniaturas del conjunto.

Enfoque: Waypoints A–B, ascensor vertical, circuitos de plataformas, simulación
predictiva, LineRenderer y puzle de disparo. Las imágenes proceden de capturas
reales del prototipo. Los esquemas y las anotaciones se identifican como tales.
No se inventan autores, asignatura ni institución.

Las 30 comprobaciones citadas corresponden al informe existente
`Captures/MossyCavern/WorldSmokeTest.json`; no son nuevas pruebas ejecutadas para
crear las diapositivas. La precisión mostrada pertenece al caso registrado,
no a todas las posibles colisiones. El estado se conserva entre zonas de una
misma escena durante la partida; no se presenta como guardado en disco.

## Regeneración opcional

Requiere Node.js y PowerPoint de escritorio para la exportación nativa a PDF.
No instala paquetes en el proyecto Unity ni cambia sus escenas.

```powershell
npm.cmd install --prefix "$env:LOCALAPPDATA\Temp\opencode\mossy-avance2-deps" pptxgenjs sharp pdf-lib --no-fund --no-audit
node Presentaciones/Segundo_Avance/generar_presentacion.cjs
powershell -NoProfile -ExecutionPolicy Bypass -File Presentaciones/Segundo_Avance/exportar_pdf.ps1
node Presentaciones/Segundo_Avance/verificar_presentacion.cjs
```

Para otra ubicación de dependencias, define `MOSSY_SLIDE_DEPS` con la ruta a su
carpeta `node_modules`. Los recursos recortados están en `recursos/` y las
diapositivas rasterizadas en `previsualizaciones/`.
