import fs from 'node:fs/promises';
import path from 'node:path';
import { pathToFileURL } from 'node:url';
const runtimeModules='C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1205-1369-0_26.1205.1369.0_x64__3k8sg7r9htsxt/dependencies/node/node_modules';
const {Presentation,PresentationFile}=await import(pathToFileURL(path.join(runtimeModules,'@oai/artifact-tool/dist/artifact_tool.mjs')).href);

const workspaceDir = path.resolve('Lab16');
const buildDir = path.join(workspaceDir, '.deck-build');
const outputDir = path.join(workspaceDir, 'output');
const finalPath = path.join(outputDir, 'MontgomeryMichael_Lab16.pptx');
const skillDir = 'C:/Users/USUARIO/.codex/plugins/cache/openai-primary-runtime/presentations/26.1130.10127/skills/presentations';
await fs.mkdir(buildDir,{recursive:true}); await fs.mkdir(outputDir,{recursive:true});
const presentation=Presentation.create({slideSize:{width:1280,height:720}});
const C={navy:'#101C2E',teal:'#40C2C8',white:'#F4F7FA',muted:'#B9C7D6',blue:'#203852'};
function text(slide,name,value,pos,size,color,bold=false){
  const sh=slide.shapes.add({name,geometry:'textbox',position:pos,fill:'none',line:{style:'solid',fill:'none',width:0}});
  sh.text=value; sh.text.style={fontFamily:'Arial',fontSize:size,color,bold}; return sh;
}
function base(title,subtitle){
  const s=presentation.slides.add(); s.background.fill=C.navy;
  text(s,'Title',title,{left:68,top:42,width:1144,height:72},'32pt',C.white,true);
  text(s,'Subtitle',subtitle,{left:72,top:122,width:1120,height:62},'18pt',C.muted);
  return s;
}
// Cover: an editable architecture map specific to the subject.
{
 const s=presentation.slides.add(); s.background.fill=C.navy;
 text(s,'Title','Cloud2026: auditoría técnica',{left:64,top:72,width:810,height:105},'38pt',C.white,true);
 text(s,'Subtitle','Lab 16 · Seguridad, escala y resiliencia',{left:70,top:194,width:790,height:48},'20pt',C.teal);
 text(s,'Byline','Michael Montgomery Rosell · 6 de diciembre de 2026',{left:70,top:254,width:790,height:42},'15pt',C.muted);
 const blocks=[['Unity','Cliente',70],['Cloud Code','Tienda',392],['Cloud Save','Protected',714]];
 for(const [a,b,x] of blocks){
   const r=s.shapes.add({name:`Arquitectura ${a}`,geometry:'roundRect',position:{left:x,top:438,width:250,height:126},fill:C.blue,line:{style:'solid',fill:C.teal,width:2}});
   text(s,`Nombre ${a}`,a,{left:x+18,top:460,width:215,height:34},'19pt',C.teal,true);
   text(s,`Detalle ${a}`,b,{left:x+18,top:501,width:215,height:32},'17pt',C.white);
 }
}
{
 const s=base('1. El problema que resuelve el backend','La lógica sensible permanece bajo autoridad del servidor');
 text(s,'Body','Cloud Code decide precio, saldo y resultado del combate.\n\nCloud Save Protected conserva economía y progresión.\n\nLiveOps ajusta valores mediante Remote Config.',{left:88,top:236,width:1030,height:350},'23pt',C.white);
}
{
 const s=base('2. Arquitectura actual','El cliente solicita acciones. Cloud Code valida y persiste el resultado');
 const left=['CLIENTE UNITY','Cloud Code: Tienda','Cloud Save Protected'];
 left.forEach((v,i)=>{const x=75+i*365; const box=s.shapes.add({name:`Flujo ${i+1}`,geometry:'roundRect',position:{left:x,top:244,width:320,height:118},fill:C.blue,line:{style:'solid',fill:C.teal,width:2}}); text(s,`Flujo texto ${i+1}`,v,{left:x+20,top:278,width:280,height:54},'20pt',C.white,true);});
 text(s,'Services','Remote Config entrega campañas. Leaderboards recibe el puntaje después del guardado protegido. Unity Analytics registra después del consentimiento.',{left:92,top:425,width:1050,height:130},'19pt',C.muted);
}
{
 const s=base('3. Demostración técnica','Guion para ejecutar en development después de habilitar los servicios');
 text(s,'Body','1. Resolver un combate y repetirlo.\n\n2. Enviar precio o daño alterados desde el cliente y comprobar que no controlan el resultado.\n\n3. Intentar escribir directamente en Protected y verificar el rechazo.\n\nEstado de esta sesión: sin ejecución de nube.',{left:88,top:220,width:1070,height:390},'20pt',C.white);
}
{
 const s=base('4. Qué muestran las pruebas','Los conteos del código no sustituyen métricas del entorno');
 text(s,'Formula','Para p combates: CS reads = 4 + 2p\nRC reads = 1 + 2p\nCS writes = p + 1 compra\nCloud Code invocations = 2 + p',{left:90,top:232,width:700,height:255},'21pt',C.white);
 const panel=s.shapes.add({name:'Estado NUnit',geometry:'rect',position:{left:840,top:236,width:340,height:240},fill:C.blue,line:{style:'solid',fill:C.teal,width:1}});
 text(s,'Test caveat','Unity EditMode: 43/43 pasaron. La suite NUnit de Cloud Code sigue pendiente. No hay p95 ni carga cloud medidos.',{left:865,top:270,width:290,height:160},'18pt',C.white);
}
{
 const s=base('5. Acciones para cerrar','Completar mediciones antes de afirmar disponibilidad o escala');
 text(s,'Body','Diagnosticar la suite NUnit independiente y activar el test gate.\n\nAñadir métricas sin PlayerId y definir retención temporal de recibos.\n\nMedir pérdida de red, carga, carrera de compras, rollback y control de acceso en development.',{left:90,top:222,width:1080,height:365},'21pt',C.white);
}
for(let i=0;i<presentation.slides.items.length;i++){
 const png=await presentation.export({slide:presentation.slides.items[i],format:'png',scale:1});
 await fs.writeFile(path.join(buildDir,`slide-${String(i+1).padStart(2,'0')}.png`),new Uint8Array(await png.arrayBuffer()));
}
const candidate=path.join(buildDir,'candidate.pptx');
await (await PresentationFile.exportPptx(presentation)).save(candidate);
const {finalizePresentation}=await import(pathToFileURL(path.join(skillDir,'container_tools/artifact_tool_utils.mjs')).href);
const report=await finalizePresentation({workspaceDir,candidatePath:candidate,finalPath,pythonExecutable:'C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1205-1369-0_26.1205.1369.0_x64__3k8sg7r9htsxt/dependencies/python/python.exe',integrityValidatorPath:path.join(skillDir,'container_tools/inspect_presentation_package_integrity.py'),layoutValidatorPath:path.join(skillDir,'container_tools/inspect_presentation_layout_geometry.py'),layoutArgs:['--expected-slide-size-emu','12192000,6858000'],fontPolicy:{basis:'design',families:['Arial']},requestedContentSlideCount:5,verifyArtifactToolImport:true,receiptPath:path.join(buildDir,'validation.json')});
console.log(JSON.stringify({finalPath,report}));
