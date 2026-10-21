/* Genera el PPTX editable del segundo avance. No modifica la escena de Unity.
 * Dependencias externas: pptxgenjs, sharp. Ver README.md de esta carpeta.
 */
const fs = require('fs');
const path = require('path');
const deps = process.env.MOSSY_SLIDE_DEPS || path.join(process.env.LOCALAPPDATA, 'Temp', 'opencode', 'mossy-avance2-deps', 'node_modules');
const PptxGenJS = require(path.join(deps, 'pptxgenjs'));
const sharp = require(path.join(deps, 'sharp'));
const root = path.resolve(__dirname, '..', '..');
const out = __dirname;
const assets = path.join(out, 'recursos');
const captures = path.join(root, 'Captures', 'MossyCavern');
const report = JSON.parse(fs.readFileSync(path.join(captures, 'WorldSmokeTest.json'), 'utf8'));
if (report.status !== 'passed' || report.checks.some(c => !c.passed)) throw new Error('El informe de mundo no registra una prueba aprobada.');
const W = 13.333333, H = 7.5;
const C = { bg:'07171F', panel:'102A34', panel2:'153640', text:'EDF8F4', muted:'A2BEC1', mint:'65E4BD', gold:'FFCE72', blue:'75CFFF', red:'FF9595', line:'2C4B55' };
const pptx = new PptxGenJS();
pptx.defineLayout({ name:'MOSSY_WIDE', width:W, height:H });
pptx.layout = 'MOSSY_WIDE';
pptx.author = 'Mossy Cavern'; pptx.subject = 'Segundo avance del proyecto: Waypoints y trayectoria predictiva';
pptx.title = 'Mossy Cavern | Segundo avance del proyecto';
pptx.company = 'Proyecto Metroidvania'; pptx.lang = 'es-ES';
pptx.theme = { headFontFace:'Segoe UI', bodyFontFace:'Segoe UI', lang:'es-ES' };
const notes = [];
const manifest = [];

function rect(s,x,y,w,h,fill=C.panel,line=null,r=0) {
  s.addShape(r ? pptx.ShapeType.roundRect : pptx.ShapeType.rect, { x,y,w,h,rectRadius:r,
    radius:r,fill:{color:fill},line:{color:line||fill,width:line?0.8:0},radius:r });
}
function txt(s,text,x,y,w,h,size=18,color=C.text,bold=false,other={}) {
  s.addText(text,{x,y,w,h,fontFace:'Segoe UI',fontSize:size,color,bold,margin:0,
    breakLine:false,vertAnchor:'mid',valign:'mid',paraSpaceAfterPt:0,
    lineSpacingMultiple:1.06,lang:'es-ES',...other});
}
function line(s,x1,y1,x2,y2,color=C.mint,width=1.8,arrow=false,dash=false) {
  s.addShape(pptx.ShapeType.line,{x:Math.min(x1,x2),y:Math.min(y1,y2),w:Math.abs(x2-x1),h:Math.abs(y2-y1),
    flipH:x2<x1,flipV:y2<y1,
    line:{color,width,...(arrow?{endArrowType:'triangle'}:{}),...(dash?{dashType:'dash'}:{})}});
}
function dot(s,x,y,label,color=C.mint,r=.17) {
  s.addShape(pptx.ShapeType.ellipse,{x:x-r,y:y-r,w:r*2,h:r*2,fill:{color:C.bg},line:{color,width:1.8}});
  if(label) txt(s,label,x-r,y-r,r*2,r*2,11,color,true,{align:'center'});
}
function pill(s,text,x,y,w,color=C.mint) {
  rect(s,x,y,w,.34,C.panel2); txt(s,text,x+.11,y+.035,w-.22,.27,10.5,color,true);
}
function image(s,file,x,y,w,h,crop=true) {
  s.addImage({path:file,x,y,w,h,sizing:{type:crop?'cover':'contain',w,h},altText:path.basename(file)});
}
function textBlock(s,kicker,body,x,y,w,color=C.mint) {
  txt(s,kicker,x,y,w,.29,13,color,true);
  txt(s,body,x,y+.40,w,.94,17,C.text,false,{valign:'top',breakLine:false});
}
function num(s,n,x,y,color=C.mint) { dot(s,x,y,String(n),color,.19); }
function addSlide(section,title,subtitle='',source='Proyecto Mossy Cavern · Segundo avance') {
  const s=pptx.addSlide(); s.background={color:C.bg};
  const idx=pptx.slides.length;
  rect(s,.55,.42,.35,.045,C.mint);
  txt(s,section.toUpperCase(),1.02,.28,10,.32,10.5,C.mint,true,{charSpacing:1.6});
  txt(s,title,.58,.83,12.13,.62,29,C.text,true);
  if(subtitle) txt(s,subtitle,.61,1.47,12,.43,15,C.muted);
  line(s,.60,7.04,12.72,7.04,C.line,.6);
  txt(s,source,.61,7.12,10.9,.18,8.5,C.muted);
  txt(s,String(idx).padStart(2,'0')+' / 12',11.9,7.08,.80,.24,10,C.muted,false,{align:'right'});
  manifest.push({number:idx,section,title});
  return s;
}
function speaker(s,title,body) { s.addNotes(body); notes.push({n:notes.length+1,title,body}); }
function label(s,n,text,x,y,w=2.0,color=C.mint) {
  num(s,n,x,y+.16,color); rect(s,x+.23,y-.02,w,.36,C.bg);
  txt(s,text,x+.34,y+.02,w-.15,.26,12,color,true);
}

async function prepareImages() {
  fs.mkdirSync(assets,{recursive:true});
  const puzzle=path.join(captures,'MossyCavern_World_BallisticPuzzle.png');
  const deep=path.join(captures,'MossyCavern_World_DeepCavern.png');
  const crop=async(input,name,left,top,width,height)=>{
    const dest=path.join(assets,name+'.png');
    await sharp(input).extract({left,top,width,height}).png().toFile(dest); return dest;
  };
  return {
    puzzle:await crop(puzzle,'puzle_sin_hud',0,120,1812,590),
    puzzleClose:await crop(puzzle,'trayectoria_detalle',660,170,820,460),
    deep:await crop(deep,'profundidades_sin_hud',0,120,1812,590),
    slime:await crop(puzzle,'evidencia_slime_superior',0,350,400,300),
    platform:await crop(deep,'ferri_y_circuito',395,345,310,235),
    cover:puzzle,
    deepFull:deep,
    slimeSprite:path.join(root,'Assets/_Project/MossyCavern/Art/Slimes/Green/SlimeBasic_00000.png')
  };
}

async function build() {
  const I=await prepareImages();
  // 01 · Portada
  {
    const s=pptx.addSlide(); s.background={color:C.bg};
    image(s,I.puzzleClose,5.35,0,7.98,7.5,true);
    rect(s,0,0,5.48,7.5,C.bg);
    rect(s,.62,.66,.44,.06,C.mint);
    txt(s,'SEGUNDO AVANCE\nDEL PROYECTO',.66,.95,4.4,.80,13,C.mint,true,{charSpacing:2});
    txt(s,'MOSSY\nCAVERN',.60,2.00,4.82,1.85,49,C.text,true,{lineSpacingMultiple:1.0});
    txt(s,'Waypoints y\ntrayectoria predictiva',.66,4.22,4.35,1.08,25,C.gold,true);
    txt(s,'Metroidvania en Unity\nDel movimiento programado\nal puzle físico.',.67,5.69,4.15,1.05,16,C.muted);
    txt(s,'2 ZONAS  /  7 SEGUIDORES  /  1 PUZLE BALÍSTICO',.67,7.00,8.8,.25,10,C.mint,true,{charSpacing:.7});
    manifest.push({number:1,section:'Portada',title:'Mossy Cavern — Segundo avance del proyecto'});
    speaker(s,'Portada','Este segundo avance se centra en dos sistemas que conectan programación y diseño de niveles: las rutas por Waypoints y la trayectoria predictiva de los proyectiles. Las capturas son del prototipo real. El objetivo no es únicamente mover objetos o disparar: buscamos que el jugador lea el escenario, anticipe el movimiento y use la física para avanzar. La presentación muestra lo implementado y las pruebas registradas, sin afirmar que el juego completo esté terminado.');
  }
  // 02 · Alcance
  {
    const s=addSlide('Alcance del avance','Dos zonas, un recorrido conectado','El escenario utiliza las rutas y el disparo como herramientas de exploración.');
    rect(s,.6,2.11,5.72,3.77); rect(s,7.0,2.11,5.72,3.77);
    image(s,I.puzzle,.75,2.27,5.42,1.84); image(s,I.deep,7.15,2.27,5.42,1.84);
    pill(s,'01  /  CUEVA ENTRADA',.83,4.34,3.08);
    txt(s,'Patrullas A–B · Ascensor vertical\nDiana elevada y puerta orgánica',.85,4.93,5.12,.72,18);
    pill(s,'02  /  PROFUNDIDADES HÚMEDAS',7.23,4.34,4.35,C.blue);
    txt(s,'Ferris en circuito · Ácido y pinchos\nRefugios, patrullas y objetivo final',7.25,4.93,5.12,.72,18);
    line(s,6.40,3.74,6.87,3.74,C.mint,2.2,true);
    txt(s,'Portales de ida y vuelta · Misma escena · Mismo jugador',.83,6.30,11.8,.38,19,C.gold,true,{align:'center'});
    speaker(s,'Alcance del segundo avance','El mundo se organiza en Level_01_Entrance y Level_02_DeepCavern. Ambas son zonas de una misma escena, no cargas de archivos de escena separados. Entrada presenta rutas horizontales y un ascensor; Profundidades combina plataformas de varios puntos con un lago ácido. La puerta entre ambas introduce un requisito de progreso: acertar una diana con un proyectil parabólico. La salud y los estados relevantes permanecen en el mismo jugador al viajar.');
  }
  // 03 · Arquitectura Waypoints
  {
    const s=addSlide('01 / Waypoints','Una ruta, varios comportamientos','Separar la definición del recorrido de la lógica que mueve cada objeto.','Fuentes: WaypointPath.cs · WaypointFollower.cs');
    const xs=[.65,4.8,8.95];
    [['01','Transforms','Puntos A, B, C…\nPosiciones en el nivel.'],['02','WaypointPath','Define segmentos,\nPing-pong o Loop.'],['03','WaypointFollower','Evalúa la posición y mueve\nun Rigidbody2D cinemático.']].forEach((a,i)=>{
      rect(s,xs[i],2.19,3.70,1.72); txt(s,a[0],xs[i]+.18,2.36,.55,.30,15,C.mint,true);
      txt(s,a[1],xs[i]+.18,2.81,3.35,.35,i===2?19:21,C.text,true);
      txt(s,a[2],xs[i]+.18,3.24,3.32,.51,15,C.muted);
      if(i<2) line(s,xs[i]+3.79,3.00,xs[i]+4.03,3.00,C.mint,2,true);
    });
    rect(s,.65,4.29,5.92,2.17); rect(s,6.77,4.29,5.92,2.17);
    txt(s,'PING-PONG',.88,4.50,5.2,.34,13,C.mint,true);
    line(s,1.35,5.36,5.70,5.36,C.mint,2.2,true); line(s,5.70,5.65,1.35,5.65,C.mint,1.1,true);
    dot(s,1.32,5.36,'A'); dot(s,5.72,5.36,'B');
    txt(s,'Patrullas y ascensor: ida y vuelta.',.89,6.00,5.3,.28,15,C.muted);
    txt(s,'LOOP CERRADO',7.00,4.50,5.2,.34,13,C.blue,true);
    [[7.52,5.21],[11.93,5.21],[11.93,5.75],[7.52,5.75]].forEach((p,i,a)=>{
      const q=a[(i+1)%a.length]; line(s,p[0],p[1],q[0],q[1],C.blue,1.7,true);
    });
    [[7.52,5.21,'A'],[11.93,5.21,'B'],[11.93,5.75,'C'],[7.52,5.75,'D']].forEach(p=>dot(s,p[0],p[1],p[2],C.blue));
    txt(s,'Ferris: recorrido continuo por varios puntos.',7.01,6.00,5.3,.28,15,C.muted);
    speaker(s,'Arquitectura de Waypoints','WaypointPath almacena referencias a Transforms y evalúa los segmentos del camino. WaypointFollower reutiliza esa evaluación para mover slimes y plataformas mediante un Rigidbody2D cinemático. Ping-pong recorre el camino y vuelve; Loop añade el segmento de cierre y repite el circuito. La interpolación SmoothStep suaviza cada segmento, por lo que la velocidad instantánea no es constante. El parámetro speed controla el avance nominal por el recorrido. Los Gizmos facilitan revisar puntos y segmentos en el Editor.');
  }
  // 04 · Patrullas
  {
    const s=addSlide('01 / Waypoints','Nivel 1: patrullas que el jugador puede leer','Dos rutas de dos puntos sobre las plataformas superiores.','Esquema de diseño basado en CavernWorldBuilder.cs · Recorte de captura real a la derecha');
    rect(s,.65,2.10,8.15,4.50); rect(s,9.02,2.10,3.66,4.50);
    txt(s,'RUTAS A–B / VISTA ESQUEMÁTICA',.90,2.31,7.6,.28,11,C.muted,true,{charSpacing:.7});
    line(s,1.38,4.56,4.54,4.56,C.mint,2.2,true); line(s,4.54,4.79,1.38,4.79,C.mint,1,true);
    dot(s,1.32,4.56,'A'); dot(s,4.62,4.56,'B'); rect(s,1.01,5.09,4.03,.17,'427E67');
    image(s,I.slimeSprite,2.61,4.43,.80,.65,false);
    txt(s,'Patrulla oeste',1.02,5.45,3.9,.34,18,C.text,true);
    txt(s,'x: 4,3 → 7,6  |  y: 2,59',1.02,5.88,3.95,.30,13,C.muted);
    line(s,4.91,3.53,7.90,3.53,C.blue,2.2,true); line(s,7.90,3.76,4.91,3.76,C.blue,1,true);
    dot(s,4.84,3.53,'A',C.blue); dot(s,7.98,3.53,'B',C.blue); rect(s,4.58,4.04,3.72,.17,'427E67');
    image(s,I.slimeSprite,6.14,3.38,.80,.65,false);
    txt(s,'Patrulla este',5.13,4.48,3.0,.34,18,C.text,true);
    txt(s,'x: 11,3 → 14,7\ny: 3,89',5.13,4.92,3.0,.61,13,C.muted);
    image(s,I.slime,9.22,2.35,3.26,2.45,true);
    txt(s,'EVIDENCIA EN JUEGO',9.25,5.02,3.0,.28,10.5,C.mint,true);
    txt(s,'El sprite cambia de\norientación según\nla dirección de avance.',9.25,5.45,3.02,.84,16);
    speaker(s,'Patrullas del Nivel 1','Las dos patrullas superiores tienen exactamente dos puntos y se desplazan horizontalmente. Sus límites están dentro de las plataformas para que el movimiento sea legible y no parezca arbitrario. El jugador puede observar el ritmo y decidir cuándo saltar, atacar o esperar. El diagrama es esquemático y está basado en las coordenadas implementadas; no se presenta como una captura del Editor. El recorte de la derecha sí muestra un slime del nivel durante el juego.');
  }
  // 05 · Ascensor
  {
    const s=addSlide('01 / Waypoints','Ascensor vertical: el recorrido gana altura','El mismo sistema conecta la zona baja con la galería de salida.','Fuentes: CavernWorldBuilder.cs · WorldSmokeTest.json / vertical_elevator_carries_player');
    rect(s,.65,2.10,5.50,4.50); rect(s,6.37,2.10,6.31,4.50);
    line(s,2.02,5.75,2.02,2.93,C.mint,2.1,true); line(s,2.34,2.93,2.34,5.75,C.mint,1,true);
    dot(s,2.02,5.78,'A'); dot(s,2.02,2.90,'B');
    rect(s,1.27,5.43,1.55,.15,'427E67'); rect(s,1.27,3.23,1.55,.15,'427E67');
    line(s,2.95,3.31,5.65,3.31,C.gold,2,true);
    txt(s,'Salida superior',3.11,2.72,2.67,.35,16,C.gold,true);
    txt(s,'B  (18,7; 4,2)',3.03,3.68,2.60,.38,15,C.text,true);
    txt(s,'A  (18,7; 0,3)',3.03,5.24,2.60,.38,15,C.text,true);
    txt(s,'ESQUEMA DE CONEXIÓN VERTICAL',.91,6.10,4.8,.25,10,C.muted,true);
    txt(s,'3,9',6.69,2.50,2.18,.72,44,C.mint,true);
    txt(s,'unidades de desnivel',8.77,2.76,3.3,.34,17,C.muted);
    textBlock(s,'RECORRIDO REUTILIZABLE','Dos Transforms y modo Ping-pong; no se necesita otro sistema de movimiento.',6.70,3.54,5.56);
    textBlock(s,'EL JUGADOR VIAJA CON LA PLATAFORMA','El controlador incorpora la velocidad del soporte para mantener el contacto.',6.70,5.00,5.56,C.blue);
    speaker(s,'Ascensor vertical','El ascensor utiliza los puntos (18,7; 0,3) y (18,7; 4,2), con un desnivel de 3,9 unidades. Se mueve en Ping-pong y conecta la zona baja con la plataforma de salida. El controlador del jugador incorpora la velocidad del soporte, de modo que la plataforma no se mueve simplemente debajo de él. La prueba registrada comprobó contacto y transporte vertical: jugador en y=4,57 y plataforma en y=3,85, conservando la separación de aproximadamente 0,72 unidades.');
  }
  // 06 · Profundidades
  {
    const s=addSlide('01 / Waypoints','Nivel 2: circuitos sobre el ácido','Dos plataformas flotantes, cuatro puntos por ruta y un refugio intermedio.','Captura real: MossyCavern_World_DeepCavern.png · Cámara alejada para mostrar el conjunto');
    const ix=.62,iy=2.03,iw=12.08,ih=3.934;
    image(s,I.deep,ix,iy,iw,ih,false);
    const px=(x)=>ix+x/1812*iw, py=(y)=>iy+(y-120)/590*ih;
    [[449,521,'A'],[658,521,'B'],[658,407,'C'],[449,407,'D']].forEach(p=>dot(s,px(p[0]),py(p[1]),p[2],C.blue,.12));
    [[966,467,'A'],[1130,377,'B'],[1254,481,'C'],[1120,526,'D']].forEach(p=>dot(s,px(p[0]),py(p[1]),p[2],C.gold,.12));
    pill(s,'FERRI A / CIRCUITO RECTANGULAR',1.10,5.87,4.66,C.blue);
    pill(s,'FERRI B / CIRCUITO DIAGONAL',7.12,5.87,4.51,C.gold);
    txt(s,'El peligro obliga a observar el ritmo, esperar y elegir el salto.',.89,6.47,11.6,.30,19,C.text,true,{align:'center'});
    speaker(s,'Circuitos del Nivel 2','En Profundidades cada ferri recorre un circuito cerrado de cuatro puntos. El primero combina segmentos horizontales y verticales; el segundo añade diagonales. Los círculos con letras son anotaciones de presentación sobre una captura real. La cámara se alejó temporalmente para mostrar todo el nivel, por eso el jugador aparece más pequeño. Las plataformas cruzan el lago ácido y existe un refugio central. La reutilización de WaypointFollower permite variar el reto cambiando los puntos, la velocidad nominal y el tipo de circuito.');
  }
  // 07 · Visualización
  {
    const s=addSlide('02 / Trayectoria predictiva','Apuntar antes de lanzar','La línea convierte la física del proyectil en información para el jugador.','Captura real del puzle · CavernCombat.cs · CavernTrajectoryPredictor.cs');
    image(s,I.puzzleClose,.64,2.11,8.05,4.51,false);
    line(s,1.10,5.66,2.01,5.19,C.mint,1.1);
    label(s,1,'Origen del lanzamiento',1.03,5.63,2.95);
    label(s,2,'Arco previsto',3.07,2.90,2.09,C.gold);
    label(s,3,'Primer impacto',5.60,3.59,2.22,C.gold);
    rect(s,8.93,2.11,3.75,4.51);
    textBlock(s,'01  /  DIRECCIÓN','El jugador ajusta el ángulo mientras apunta.',9.17,2.42,3.24);
    textBlock(s,'02  /  PREVISIÓN','LineRenderer muestra las muestras del solver.',9.17,3.77,3.24,C.gold);
    textBlock(s,'03  /  DECISIÓN','El marcador indica dónde se prevé el primer choque.',9.17,5.12,3.24,C.blue);
    speaker(s,'Visualización de la trayectoria','Mientras el jugador mantiene RMB o Q, se recalcula la previsión con la dirección de apuntado. LineRenderer dibuja las posiciones simuladas y un anillo señala el primer choque. La línea no representa un disparo ya lanzado: es información para elegir el ángulo. En este caso permite ver si se supera la roca y si el orbe puede alcanzar la diana. El jugador dispara con el botón izquierdo o F cuando está conforme con la previsión.');
  }
  // 08 · Solver
  {
    const s=addSlide('02 / Trayectoria predictiva','Mismo impulso. Mismo paso físico.','Una PhysicsScene2D local simula el disparo sin adelantar la partida.','Fuente: CavernTrajectoryPredictor.cs / Predict · CavernProjectile.cs / Launch');
    const labels=[['Apuntado','Origen + dirección'],['Cuerpo fantasma','Impulso y gravedad'],['Simulate(dt)','Paso físico real'],['CircleCast','Primer choque'],['LineRenderer','Muestras + anillo']];
    labels.forEach((a,i)=>{ const x=.65+i*2.43; rect(s,x,2.16,2.26,1.30); txt(s,a[0],x+.14,2.39,1.98,.34,16,i===4?C.gold:C.mint,true,{align:'center'}); txt(s,a[1],x+.10,2.96,2.06,.26,11.5,C.muted,false,{align:'center'}); if(i<4)line(s,x+2.28,2.81,x+2.40,2.81,C.mint,1.7,true); });
    rect(s,.65,3.83,5.78,2.75); rect(s,6.65,3.83,6.03,2.75);
    txt(s,'PARÁMETROS COMPARTIDOS',.89,4.08,5.22,.32,13,C.gold,true);
    [['Velocidad inicial','10 u/s'],['Masa / radio','0,25 / 0,12'],['Escala de gravedad','1,4'],['Integración','Time.fixedDeltaTime']].forEach((r,i)=>{
      const y=4.60+i*.43; txt(s,r[0],.91,y,2.58,.28,14,C.muted); txt(s,r[1],3.50,y,2.57,.28,14,C.text,true); if(i<3)line(s,.91,y+.36,6.11,y+.36,C.line,.5);
    });
    txt(s,'LOS WAYPOINTS TAMBIÉN SE PREDICEN',6.92,4.08,5.47,.32,12.5,C.blue,true);
    txt(s,'WaypointFollower.PredictPosition(t)',6.92,4.65,5.47,.33,15,C.text,true,{fontFace:'Consolas'});
    txt(s,'Las copias de plataformas y slimes se colocan en sus posiciones futuras antes de cada paso.',6.92,5.18,5.34,.82,17,C.text);
    txt(s,'Se recalcula si el mundo cambia.',6.92,6.13,5.29,.26,13,C.muted);
    speaker(s,'Cómo se calcula la previsión','La previsión utiliza una escena física 2D aislada. Se reinicia un cuerpo fantasma y se aplica el mismo impulso que al orbe real, con la misma masa, gravedad, radio y Time.fixedDeltaTime. El solver genera las posiciones y CircleCast detecta el primer obstáculo. Además, las copias de slimes y plataformas se sitúan en posiciones futuras evaluadas con WaypointFollower.PredictPosition. Esto conecta ambos sistemas. La precisión depende del estado previsto: daño, knockback o destruir una barrera puede cambiar el futuro y requiere recalcular. El mundo local se limpia al desactivar el predictor.');
  }
  // 09 · Puzle
  {
    const s=addSlide('02 / Trayectoria predictiva','Un disparo que desbloquea el camino','La cobertura impide el tiro directo; la solución es un arco alto.','Captura real · CavernProjectileSwitch.cs · MossyDoor.cs · SceneTransitionTrigger.cs');
    const ix=.65,iy=2.00,iw=12.03,ih=3.917;
    image(s,I.puzzle,ix,iy,iw,ih,false);
    const px=x=>ix+x/1812*iw, py=y=>iy+(y-120)/590*ih;
    line(s,px(805),py(485),px(935),py(445),C.red,2,true,true);
    line(s,px(850),py(624)+.16,px(950),py(520),C.red,1.1);
    line(s,px(1178),py(600)+.16,px(1230),py(430),C.mint,1.1);
    label(s,1,'Cobertura',px(850),py(624),1.54,C.red);
    label(s,2,'Diana',px(1024),py(258),1.09,C.gold);
    label(s,3,'Puerta orgánica',px(1178),py(600),2.22,C.mint);
    label(s,4,'Portal',px(1360),py(364),1.14,C.blue);
    rect(s,.65,6.10,12.03,.58,C.panel);
    txt(s,'APUNTAR  →  LANZAR  →  DIANA  →  PUERTA  →  SIGUIENTE ZONA',.90,6.23,11.53,.28,16,C.gold,true,{align:'center'});
    speaker(s,'El puzle balístico','El jugador se coloca en el marcador dorado y busca una trayectoria que pase por encima de la cobertura. La flecha roja punteada es una anotación esquemática de tiro bloqueado; la parábola amarilla proviene del juego. Sólo un CavernProjectile puede activar la diana, que no tiene salud ni interacción E. Al recibir el impacto se desactiva la barrera orgánica. El portal también verifica el estado del puzle, por lo que rodear físicamente la puerta no permite omitir el requisito. La diana no se puede abrir con melee.');
  }
  // 10 · Verificación
  {
    const s=addSlide('03 / Evidencia','Resultados registrados mediante MCP','Comprobaciones en Play Mode y evaluación de referencias en el Editor.','Fuentes: Captures/MossyCavern/WorldSmokeTest.json · Verification.md');
    rect(s,.65,2.12,3.24,4.47);
    txt(s,String(report.checks.length)+' / '+report.checks.length,.88,2.62,2.79,.98,45,C.mint,true,{align:'center'});
    txt(s,'COMPROBACIONES\nAPROBADAS',.89,3.93,2.77,.80,17,C.text,true,{align:'center'});
    txt(s,'Sin errores ni advertencias\nen la verificación final\nregistrada.',.92,5.28,2.69,.87,14,C.muted,false,{align:'center'});
    const rows=[['Rutas','7 seguidores con Transforms vinculados.'],['Movimiento','Patrullas, circuitos y transporte vertical.'],['Puzle','El orbe real abre la puerta; melee no.'],['Persistencia','3/5 de salud conservados en ida y vuelta.']];
    rows.forEach((r,i)=>{const y=2.20+i*.65; dot(s,4.33,y+.22,'✓',C.mint,.13); txt(s,r[0],4.65,y+.04,1.9,.30,15,C.mint,true); txt(s,r[1],6.35,y+.04,6.00,.32,15,C.text); if(i<3)line(s,4.64,y+.52,12.45,y+.52,C.line,.6);});
    rect(s,4.14,5.08,8.54,1.51,C.panel2);
    txt(s,'IMPACTO PREVISTO VS. REAL',4.38,5.25,7.99,.28,11.5,C.gold,true);
    txt(s,'(26,06; 7,41)  =  (26,06; 7,41)',4.38,5.69,7.99,.37,22,C.text,true);
    txt(s,'Error registrado: 0,000000 m (redondeado a 6 decimales, caso probado).',4.38,6.19,7.99,.25,11.5,C.muted);
    speaker(s,'Pruebas y límites de la evidencia','El informe del mundo registra 30 comprobaciones aprobadas. Incluye referencias de los siete seguidores, movimiento, transporte del ascensor, trayectoria con impacto real, puerta, portales y conservación del estado. En el caso estático del puzle, el impacto previsto y el real coincidieron al redondear a seis decimales. Esto no implica una garantía de error cero para todas las situaciones dinámicas. La automatización utiliza entradas del Editor y reposicionamientos para preparar los casos; no acredita un recorrido manual completo sin teletransportes.');
  }
  // 11 · Integración y demo
  {
    const s=addSlide('03 / Integración','Del movimiento al progreso del jugador','Secuencia sugerida para demostrar el segundo avance.','Fuentes: InterconnectedWorld.md · CavernWorldManager.cs · WorldSmokeTest.json');
    const cards=[
      ['01','OBSERVAR','Patrullas A–B y ascensor.','Waypoints'],
      ['02','ANTICIPAR','Ajustar el arco sobre la roca.','RMB / Q'],
      ['03','DESBLOQUEAR','Golpear la diana y abrir la puerta.','LMB / F'],
      ['04','EXPLORAR','Cruzar los circuitos del Nivel 2.','Siguiente zona']
    ];
    cards.forEach((a,i)=>{const x=.65+i*3.06; rect(s,x,2.21,2.88,2.48); txt(s,a[0],x+.18,2.40,2.50,.53,29,i===1||i===2?C.gold:C.mint,true); txt(s,a[1],x+.18,3.12,2.50,.29,13,C.text,true); txt(s,a[2],x+.18,3.58,2.48,.73,16,C.muted); pill(s,a[3],x+.18,4.21,2.48,i===1||i===2?C.gold:C.blue); });
    rect(s,.65,5.06,12.06,1.52,C.panel2);
    txt(s,'ENTRADA   ⇄   PROFUNDIDADES',.92,5.29,5.5,.38,21,C.mint,true);
    txt(s,'La salud, los cooldowns y la puerta abierta se conservan al viajar.',6.50,5.27,5.88,.70,18);
    txt(s,'R reinicia la expedición completa; no es un guardado persistente en disco.',.93,6.16,11.4,.27,12,C.muted);
    speaker(s,'Demostración e integración','Para presentar el avance conviene seguir cuatro momentos: observar una patrulla y el ascensor, mostrar cómo cambia la línea al apuntar, disparar para abrir la puerta y cruzar al segundo nivel para ver sus circuitos. También se puede volver por el portal de retorno y mostrar que la puerta permanece abierta y la salud no se reinicia. Los checkpoints siguen la zona actual. R es un reinicio explícito de toda la expedición. Se conserva estado dentro de la partida, pero todavía no existe un guardado persistente en disco.');
  }
  // 12 · Cierre
  {
    const s=addSlide('Cierre','Segundo avance: sistemas que ya trabajan juntos','Rutas reutilizables, física visible y progreso conectado.');
    rect(s,.65,2.15,5.64,4.47); image(s,I.deep,6.52,2.15,6.16,2.54,true);
    textBlock(s,'WAYPOINTS','Patrullas, ascensor y ferris comparten una misma base.',.94,2.44,4.99);
    textBlock(s,'TRAYECTORIA PREDICTIVA','El jugador anticipa el disparo para resolver un obstáculo.',.94,3.85,4.99,C.gold);
    textBlock(s,'INTEGRACIÓN','Dos zonas conectadas, con salud y progreso conservados.',.94,5.26,4.99,C.blue);
    txt(s,'PRÓXIMOS PASOS PROPUESTOS',6.78,4.97,5.64,.30,12,C.mint,true);
    txt(s,'Prueba manual de recorrido completo.\nAjustar ritmos, dificultad y legibilidad.\nMedir y optimizar el predictor físico.',6.78,5.50,5.56,.95,17,C.text);
    speaker(s,'Conclusión y próximos pasos','El segundo avance deja una base funcional y reutilizable: un sistema de rutas para varios tipos de objetos y una previsión física que participa directamente en un puzle de progreso. Las pruebas registradas respaldan su integración en dos zonas. Los próximos pasos son propuestas, no funciones ya terminadas: completar una prueba manual de todo el recorrido, ajustar la dificultad y medir el coste del predictor para optimizarlo. Se incluyen el informe JSON, la documentación del mundo y las capturas como evidencias del trabajo.');
  }
  const name='Mossy_Cavern_Segundo_Avance';
  await pptx.writeFile({fileName:path.join(out,name+'.pptx'),compression:true});
  fs.writeFileSync(path.join(out,'Guion_Exposicion.md'), '# Segundo avance del proyecto — Mossy Cavern\n\nPresentación de 12 diapositivas. Duración orientativa: 8–10 minutos.\nLas mismas notas están incluidas como notas del orador en el PPTX.\n\n'+notes.map(n=>'## '+String(n.n).padStart(2,'0')+'. '+n.title+'\n\n'+n.body+'\n').join('\n'),'utf8');
  fs.writeFileSync(path.join(out,'contenido.json'),JSON.stringify({title:pptx.title,slides:manifest,verification:{source:'Captures/MossyCavern/WorldSmokeTest.json',status:report.status,checks:report.checks.length},captures:['MossyCavern_World_BallisticPuzzle.png','MossyCavern_World_DeepCavern.png']},null,2),'utf8');
  console.log(JSON.stringify({presentation:path.join(out,name+'.pptx'),slides:pptx.slides.length,speakerNotes:notes.length,sourceChecks:report.checks.length},null,2));
}
build().catch(err=>{console.error(err);process.exitCode=1;});
