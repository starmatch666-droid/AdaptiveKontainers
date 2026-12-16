param([string]$Game='C:\Program Files (x86)\Steam\steamapps\common\Kerbal Space Program')
$ErrorActionPreference='Stop'
$managed=Join-Path $Game 'KSP_x64_Data\Managed'
$refs=@('Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.IMGUIModule','UnityEngine.InputLegacyModule','UnityEngine.TextRenderingModule','UnityEngine.UI') | ForEach-Object {"/reference:$managed\$_.dll"}
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
Push-Location $PSScriptRoot
try {
 & $compiler /nologo /optimize+ /codepage:65001 /target:library /out:..\GameData\AdaptiveKontainers\AdaptiveKontainers.dll "/reference:$Game\GameData\000_Harmony\0Harmony.dll" "/reference:$Game\GameData\Firespitter\Plugins\Firespitter.dll" $refs Hold.cs Module.cs Hooks.cs Window.cs
 if ($LASTEXITCODE) {throw 'Compilation failed'}
} finally {Pop-Location}

