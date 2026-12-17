param([string]$Game='C:\Program Files (x86)\Steam\steamapps\common\Kerbal Space Program')
# Run with Windows PowerShell 5.1. No Unity callbacks or live vessels.
$ErrorActionPreference='Stop'
$g="$Game\GameData"
$m="$Game\KSP_x64_Data\Managed"
foreach($file in @("$m\UnityEngine.CoreModule.dll","$m\Assembly-CSharp.dll","$g\Firespitter\Plugins\Firespitter.dll","$g\ExtraplanetaryLaunchpads\Plugins\Launchpad.dll","$PSScriptRoot\..\GameData\AdaptiveKontainers\AdaptiveKontainers.dll")){
 if($file.StartsWith($m)){[void][Reflection.Assembly]::LoadFrom($file)}else{[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes($file))}
}
$flags=[Reflection.BindingFlags]'Instance,Public,NonPublic'
function New-BlankInstance([type]$type){[Runtime.Serialization.FormatterServices]::GetUninitializedObject($type)}
function Set-PrivateValue($obj,$key,$val){$obj.GetType().GetField($key,$flags).SetValue($obj,$val)}
$p=New-BlankInstance ([Part])
$list=[PartResourceList]::new($p)
Set-PrivateValue $p '_resources' $list
$module=New-BlankInstance ([AKSharedHold])
$module.part=$p
$module.adaptive=$true
$module.capacityLitres=2500
Set-PrivateValue $module ready $true
[AKHooks].GetField('OK','NonPublic,Static').SetValue($null,$true)
$hold=[Activator]::CreateInstance([AKSharedHold].Assembly.GetType('Hold'),$true)
Set-PrivateValue $module hold $hold
$slots=$hold.GetType().GetField('Slots',$flags).GetValue($hold)
$cargo=[Collections.Generic.List[PartResource]]::new()
Set-PrivateValue $module cargo $cargo
foreach($name in 'MaterialKits','Ore','SpecializedParts'){
 $d=New-BlankInstance ([PartResourceDefinition])
 $volume=if($name -eq 'Ore'){5}else{1}
 Set-PrivateValue $d _name $name
 Set-PrivateValue $d _id $name.GetHashCode()
 Set-PrivateValue $d _volume ([single]$volume)
 $r=[PartResource]::new($p)
 $r.SetInfo($d)
 [void]$list.dict.Add($name.GetHashCode(),$r)
 $cargo.Add($r)
 $slot=[Activator]::CreateInstance($slots.GetType().GetGenericArguments()[0],$flags,$null,@([double]$volume),$null)
 $slots.Add($slot)
}
$sync=[AKSharedHold].GetMethod('Sync',$flags)
$sync.Invoke($module,$null)
if($cargo[1].maxAmount -ne 500){throw "empty"}
$cargo[0].amount=1500
$cargo[1].amount=200
$sync.Invoke($module,$null)
if($cargo[2].maxAmount -ne 0){throw "full"}
$el=[ExtraplanetaryLaunchpads.PartResourceContainer]::new($cargo[1])
$el.amount=100
$sync.Invoke($module,$null)
if($cargo[2].maxAmount -ne 500){throw "EL"}
$d=New-BlankInstance ([PartResourceDefinition])
Set-PrivateValue $d _name 'ElectricCharge'
Set-PrivateValue $d _id ('ElectricCharge'.GetHashCode())
$ec=[PartResource]::new($p)
$ec.SetInfo($d)
$ec.amount=732
$ec.maxAmount=1000
[void]$list.dict.Add($d.id,$ec)
$sync.Invoke($module,$null)
if($cargo[2].maxAmount -ne 500 -or $ec.amount -ne 732 -or $ec.maxAmount -ne 1000){throw "battery"}
'PASS battery isolation'
'PASS KSP PartResourceList, compiled AKSharedHold.Sync and EL container setter (manual sync)'
$rule=$slots[1]
$configure=$rule.GetType().GetMethod('Configure',$flags)
if(!$configure.Invoke($rule,@($true,$true,50.0,10.0,0.0))){throw 'configure'}
$sync.Invoke($module,$null)
if($cargo[1].amount -ne 100 -or $cargo[1].maxAmount -ne 100){throw 'preserve excess'}
$cargo[1].amount=25
$sync.Invoke($module,$null)
if($cargo[1].maxAmount -ne 50){throw 'cap'}
if($rule.GetType().GetMethod('Clamp',$flags).Invoke($rule,@(-20.0)) -ne -15){throw 'floor'}
if(!$configure.Invoke($rule,@($false,$true,50.0,10.0,0.0))){throw 'deny'}
$sync.Invoke($module,$null)
if($cargo[1].maxAmount -ne 25 -or $cargo[2].maxAmount -ne 875){throw 'selective input'}
'PASS KSP ore cap, floor, inbound block, preserved excess and shared space'
