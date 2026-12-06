[CmdletBinding()]
param(
  [ValidateSet('development','production')][string]$Ambiente='development',
  [switch]$Simular, [switch]$Confirmar, [switch]$VerificarEconomia,
  [string]$Revertir
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$project=$env:UGS_PROJECT_ID
if ([string]::IsNullOrWhiteSpace($project)) { throw 'Define UGS_PROJECT_ID en el entorno. No pongas credenciales en este script.' }
if ($Ambiente -eq 'production' -and -not $Confirmar -and -not $Simular) { throw 'production requiere -Confirmar.' }
if ($VerificarEconomia -and $Ambiente -ne 'development') { throw '-VerificarEconomia solo se permite en development porque crea jugadores de prueba.' }
$solution=Join-Path $root 'Tienda\Tienda.sln'
$test=Join-Path $root 'Tienda\TestProject\TestProject.csproj'
$module=Join-Path $root 'Tienda\Tienda.sln'
$resourceFiles=@('S08-rivales-npc.rc','S10-progresion.rc','S11-temporada.rc','S12-campana-evento.rc','S12-bonus-bienvenida.rc','trofeos_dvsc.lb','S11-politica-ranking.ac') | ForEach-Object { Join-Path $root ('Tienda\'+$_) }
foreach($f in (@($solution,$test,$module)+$resourceFiles)) { if(-not (Test-Path -LiteralPath $f)){ throw "Falta el recurso requerido: $f" } }
function Invoke-Step([string]$Name,[scriptblock]$Action) {
  $sw=[Diagnostics.Stopwatch]::StartNew(); Write-Host "== $Name =="
  & $Action
  if($LASTEXITCODE -ne 0){ throw "$Name falló (código $LASTEXITCODE)." }
  $sw.Stop(); Write-Host ("{0}: {1:n1} s" -f $Name,$sw.Elapsed.TotalSeconds)
}
Invoke-Step 'Pruebas unitarias' { dotnet test $test -c Release -v m }
if($Revertir){
  if($Simular){ Write-Host "SIMULACIÓN: importar respaldo $Revertir"; exit 0 }
  ugs cloud-code modules import $Revertir -e $Ambiente -p $project
  if($LASTEXITCODE -ne 0){ throw 'No se pudo importar el respaldo.' }
  exit 0
}
$stamp=Get-Date -Format 'yyyyMMdd-HHmmss'
$backupDir=Join-Path $root 'Lab14\respaldos'; New-Item -ItemType Directory -Force $backupDir | Out-Null
$backup=Join-Path $backupDir "$Ambiente-$stamp.ccmzip"
if($Simular){
  Write-Host "SIMULACIÓN: proyecto=$project ambiente=$Ambiente"
  Write-Host "Pruebas completadas; se respaldaría Tienda publicado en $backup"
  Write-Host "Se desplegarían estos recursos antes del módulo:"; $resourceFiles | ForEach-Object { Write-Host "  $_" }
  Write-Host "Se compilaría y desplegaría $module. No se escribió ni se creó jugador alguno."
  exit 0
}
Invoke-Step 'Respaldo del módulo publicado' { ugs cloud-code modules export $backup -e $Ambiente -p $project }
Invoke-Step 'Configuraciones y políticas' { ugs deploy @resourceFiles -e $Ambiente -p $project }
Invoke-Step 'Compilación del módulo' { dotnet build $solution -c Release }
Invoke-Step 'Despliegue del módulo' { ugs deploy $module -e $Ambiente -p $project }
Write-Warning 'La verificación de versión/economía requiere un verificador REST configurado y autenticado; consulta Lab14/README.md.'
if($VerificarEconomia){ throw 'Pendiente implementar y configurar el verificador real de development; despliegue completado, verificación económica NO realizada.' }
