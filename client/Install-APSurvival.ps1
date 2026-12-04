param([switch]$NoShortcut)
$ErrorActionPreference='Stop'
$principal=New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if(!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){
 $argsLine='-NoProfile -ExecutionPolicy Bypass -NoExit -File "'+$PSCommandPath+'"'
 Start-Process powershell.exe -Verb RunAs -ArgumentList $argsLine -Wait
 exit
}
$root=$PSScriptRoot
function Find-Game {
 $steam=(Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
 if(!$steam){$steam=(Get-ItemProperty 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam' -ErrorAction SilentlyContinue).InstallPath}
 if(!$steam){throw 'Steam introuvable. Installez 7 Days to Die depuis Steam.'}
 $libs=@($steam)
 $vdf=Join-Path $steam 'steamapps\libraryfolders.vdf'
 if(Test-Path $vdf){$libs+=@([regex]::Matches((Get-Content $vdf -Raw),'"path"\s+"([^"]+)"')|ForEach-Object {$_.Groups[1].Value.Replace('\\','\')})}
 foreach($l in ($libs|Select-Object -Unique)){
  $manifest=Join-Path $l 'steamapps\appmanifest_251570.acf'
  if(!(Test-Path $manifest)){continue}
  $name=[regex]::Match((Get-Content $manifest -Raw),'"installdir"\s+"([^"]+)"').Groups[1].Value
  if(!$name){continue}
  $g=Join-Path $l ('steamapps\common\'+$name)
  if((Test-Path "$g\7DaysToDie.exe") -and (Test-Path "$g\7DaysToDie_Data\Managed\Assembly-CSharp.dll")){return $g}
 }
 throw '7 Days to Die introuvable ou installation incomplete.'
}
if(Get-Process 7DaysToDie,7DaysToDie_EAC -ErrorAction SilentlyContinue){throw 'Fermez 7 Days to Die avant installation.'}
$game=Find-Game
$mods=Join-Path $game 'Mods'
if(!(Test-Path "$mods\0_TFP_Harmony\0Harmony.dll")){throw 'Harmony officiel absent : verifiez les fichiers du jeu avec Steam.'}
$source=Join-Path $root 'APSurvival'
foreach($n in @('APSurvival.dll','Archipelago.MultiClient.Net.dll','Newtonsoft.Json.dll','ModInfo.xml')){if(!(Test-Path (Join-Path $source $n))){throw "Pack incomplet : $n"}}
$target=Join-Path $mods 'APSurvival'
$stage=Join-Path $mods ('.APSurvival-stage-'+[guid]::NewGuid().ToString('N'))
$backup=Join-Path $game ('APSurvival-Backups\'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
$moved=@()
try{
 New-Item -ItemType Directory -Force $stage|Out-Null
 Copy-Item "$source\*" $stage -Recurse -Force
 foreach($n in @('APSurvival','ArchipelagoFor7DTD')){
  $old=Join-Path $mods $n
  if(Test-Path $old){New-Item -ItemType Directory -Force $backup|Out-Null;Move-Item $old (Join-Path $backup $n);$moved+= $n}
 }
 Move-Item $stage $target
}catch{
 if(Test-Path $stage){Remove-Item $stage -Recurse -Force}
 foreach($n in $moved){$from=Join-Path $backup $n;$to=Join-Path $mods $n;if((Test-Path $from)-and !(Test-Path $to)){Move-Item $from $to}}
 throw
}
if(!$NoShortcut){
 $desktop=[Environment]::GetFolderPath('Desktop')
 $shell=New-Object -ComObject WScript.Shell
 $link=$shell.CreateShortcut((Join-Path $desktop '7 Days to Die - Archipelago.lnk'))
 $link.TargetPath=Join-Path $game '7DaysToDie.exe'
 $link.WorkingDirectory=$game
 $link.Description='Archipelago Survival - lancement sans EAC'
 $link.Save()
}
Write-Host 'Installation terminee. Utilisez le raccourci Archipelago (sans EAC).'
Write-Host "Mod : $target"
if($moved.Count){Write-Host "Ancienne version sauvegardee : $backup"}
