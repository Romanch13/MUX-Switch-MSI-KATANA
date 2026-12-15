# Windows PowerShell 5.1 or PowerShell 7. Output only. No MSI methods or firmware calls.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
function Read-KatanaFields([string]$ClassName,[string[]]$Fields) {
    try {
        Get-CimInstance -ClassName $ClassName -Property $Fields -OperationTimeoutSec 10 |
            Select-Object -Property $Fields
    } catch { [pscustomobject]@{Status='unavailable'} }
}
$wmi = [ordered]@{}
foreach ($class in 'MSI_ACPI','Package_32','MSI_Event') {
    try {
        $meta = Get-CimClass -Namespace root/wmi -ClassName $class -OperationTimeoutSec 8
        $wmi[$class] = [ordered]@{Status='present';Methods=@($meta.CimClassMethods | ForEach-Object { $_.Name } | Sort-Object)}
    } catch { $wmi[$class] = [ordered]@{Status='missing-or-inaccessible'} }
}
$hid = @()
try {
    $hid = @(Get-CimInstance Win32_PnPEntity -Filter "PNPClass='HIDClass' OR PNPClass='Keyboard'" -Property DeviceID -OperationTimeoutSec 10 |
        ForEach-Object { if ($_.DeviceID -match 'VID_[0-9A-F]{4}&PID_[0-9A-F]{4}') { $Matches[0].ToUpperInvariant() } } |
        Sort-Object -Unique)
} catch { $hid = @('unavailable') }
[ordered]@{
    Schema = 1
    Laptop = Read-KatanaFields Win32_ComputerSystem @('Manufacturer','Model')
    Board = Read-KatanaFields Win32_BaseBoard @('Manufacturer','Product','Version')
    BIOS = Read-KatanaFields Win32_BIOS @('SMBIOSBIOSVersion','EmbeddedControllerMajorVersion','EmbeddedControllerMinorVersion')
    CPU = @(Read-KatanaFields Win32_Processor @('Name','MaxClockSpeed','NumberOfCores','NumberOfLogicalProcessors'))
    GPU = @(Read-KatanaFields Win32_VideoController @('Name','DriverVersion'))
    Windows = Read-KatanaFields Win32_OperatingSystem @('Caption','BuildNumber','OSArchitecture')
    WmiClasses = $wmi
    HidVidPid = $hid
} | ConvertTo-Json -Depth 7
