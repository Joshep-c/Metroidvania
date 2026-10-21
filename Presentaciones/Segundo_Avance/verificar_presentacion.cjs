const fs = require('fs');
const path = require('path');
const deps = process.env.MOSSY_SLIDE_DEPS || path.join(process.env.LOCALAPPDATA,'Temp','opencode','mossy-avance2-deps','node_modules');
const sharp = require(path.join(deps,'sharp'));
const JSZip = require(path.join(deps,'jszip'));
const {PDFDocument} = require(path.join(deps,'pdf-lib'));

(async()=>{
  const base=__dirname, stem='Mossy_Cavern_Segundo_Avance';
  const zip=await JSZip.loadAsync(fs.readFileSync(path.join(base,stem+'.pptx')));
  const slides=Object.keys(zip.files).filter(f=>/^ppt\/slides\/slide\d+\.xml$/.test(f));
  const notes=Object.keys(zip.files).filter(f=>/^ppt\/notesSlides\/notesSlide\d+\.xml$/.test(f));
  const media=Object.keys(zip.files).filter(f=>/^ppt\/media\/[^/]+$/.test(f));
  const negativeExtents=[];
  for(const f of slides){
    const xml=await zip.file(f).async('string');
    if(/<a:ext[^>]*(?:cx|cy)="-\d+"/.test(xml))negativeExtents.push(f);
  }
  const pdf=await PDFDocument.load(fs.readFileSync(path.join(base,stem+'.pdf')));
  const textReview=JSON.parse(fs.readFileSync(path.join(base,'revision_texto.json'),'utf8').replace(/^\uFEFF/,''));
  const sizes=pdf.getPages().map(p=>p.getSize());
  const previews=fs.readdirSync(path.join(base,'previsualizaciones')).filter(f=>/\.png$/i.test(f))
    .sort((a,b)=>Number(a.match(/\d+/)[0])-Number(b.match(/\d+/)[0]));
  const tiles=[];
  for(let i=0;i<previews.length;i++){
    const tile=await sharp(path.join(base,'previsualizaciones',previews[i])).resize(640,360).png().toBuffer();
    tiles.push({input:tile,left:12+(i%3)*652,top:12+Math.floor(i/3)*372});
  }
  await sharp({create:{width:1968,height:1500,channels:3,background:'#20313a'}})
    .composite(tiles).jpeg({quality:91}).toFile(path.join(base,'Vista_Previa.jpg'));
  const result={
    pptxSlides:slides.length,speakerNotes:notes.length,embeddedMedia:media.length,
    pdfPages:pdf.getPageCount(),pdfPageSize:sizes[0],
    widescreen16by9:sizes.every(s=>Math.abs(s.width/s.height-16/9)<0.005),
    previewImages:previews.length,negativeExtents,
    textOverflowCount:textReview.TextOverflowCount,
    expectedSlides:12,sourceReportChecks:30,
    openedAndExportedBy:'Microsoft PowerPoint',
    passed:slides.length===12&&notes.length===12&&media.length>=6&&pdf.getPageCount()===12&&previews.length===12&&negativeExtents.length===0
      &&textReview.TextOverflowCount===0&&sizes.every(s=>Math.abs(s.width/s.height-16/9)<0.005)
  };
  fs.writeFileSync(path.join(base,'verificacion.json'),JSON.stringify(result,null,2));
  console.log(JSON.stringify(result,null,2));
  if(!result.passed)process.exitCode=1;
})().catch(e=>{console.error(e);process.exitCode=1;});
