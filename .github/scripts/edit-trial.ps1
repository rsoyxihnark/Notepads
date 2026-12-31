param([Parameter(Mandatory)][string]$Case)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes

$folder = Join-Path $env:PUBLIC '+Tweak Store'
New-Item -ItemType Directory -Force $folder | Out-Null

function Install-Notepads([string]$version) {
    $process = Start-Process "setup\Notepads-Setup-$version.exe" -PassThru
    if (-not $process.WaitForExit(120000)) { throw 'Notepads Setup did not finish.' }
    Write-Output "Installed $version, exit code $($process.ExitCode)"
}

function Show-EditKeys {
    foreach ($key in 'HKCU:\Software\Classes\batfile\shell\edit', 'HKCU:\Software\Classes\batfile\shell\edit\command') {
        if (-not (Test-Path $key)) { Write-Output "  KEY $key is missing"; continue }
        $item = Get-Item $key
        foreach ($name in $item.GetValueNames()) { Write-Output "  KEY $(Split-Path $key -Leaf) '$name' = $($item.GetValue($name))" }
    }
    Write-Output "  PACKAGE $(powershell -NoProfile -Command '(Get-AppxPackage rsoyxihnark.Notepads).PackageFullName')"
}

function Show-Windows([string]$what) {
    $root = [System.Windows.Automation.AutomationElement]::RootElement
    $all = [System.Windows.Automation.Condition]::TrueCondition
    foreach ($window in $root.FindAll([System.Windows.Automation.TreeScope]::Children, $all)) {
        $class = $window.Current.ClassName
        if ($class -eq '#32770') {
            $texts = @($window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $all) | ForEach-Object { $_.Current.Name })
            Write-Output "RESULT $what`: DIALOG '$($window.Current.Name)' $($texts -join ' | ')"
        }
        elseif ($class -eq 'ApplicationFrameWindow') { Write-Output "RESULT $what`: WINDOW '$($window.Current.Name)'" }
    }
}

function Test-Edit([string]$what, [string]$name = 'Absolutism Script - Copy.bat', [string]$in = $folder, [switch]$Missing, [string]$verb = 'edit') {
    $path = Join-Path $in $name
    Set-Content -Path $path -Value '@echo off' -Force
    $remove = if ($Missing) { "Remove-Item -LiteralPath '$path' -Force;" } else { '' }
    $code = "`$item = (New-Object -ComObject Shell.Application).NameSpace('$in').ParseName('$name'); $remove `$item.InvokeVerb('$verb'); Start-Sleep 8"
    $child = Start-Process powershell -ArgumentList '-NoProfile', '-EncodedCommand', ([Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($code))) -WindowStyle Hidden -PassThru
    Start-Sleep 7
    Show-Windows $what
    if (-not $child.HasExited) { $child.Kill() }
    try { Start-Process -FilePath $path -Verb $verb; Write-Output "RESULT $what`: ShellExecute worked" }
    catch { Write-Output "RESULT $what`: ShellExecute said $($_.Exception.Message)" }
    Start-Sleep 1
}

switch ($Case) {
    'fresh' {
        Install-Notepads '2.6.13'; Show-EditKeys
        Test-Edit 'fresh, Notepads closed'
        Test-Edit 'fresh, Notepads open' 'Second Script - Copy.bat'
    }
    'missing' {
        Install-Notepads '2.6.13'
        Test-Edit 'file removed before Edit' -Missing
        Test-Edit 'file removed before double-click' -Missing -verb open
        $hidden = Join-Path $folder 'Hidden'
        New-Item -ItemType Directory -Force $hidden | Out-Null
        (Get-Item $hidden).Attributes = 'Hidden, Directory'
        Test-Edit 'file in a hidden folder' -in $hidden
    }
    'update' {
        Install-Notepads '2.6.12'; Show-EditKeys
        Test-Edit '2.6.12' 'First Script - Copy.bat'
        Install-Notepads '2.6.13'; Show-EditKeys
        Test-Edit 'updated from 2.6.12 to 2.6.13'
    }
    'removed' {
        Install-Notepads '2.6.13'
        powershell -NoProfile -Command 'Get-AppxPackage rsoyxihnark.Notepads | Remove-AppxPackage'; Show-EditKeys
        Test-Edit 'Notepads removed in Windows Settings'
        Install-Notepads '2.6.13'; Show-EditKeys
        Test-Edit 'installed again after that' 'Third Script - Copy.bat'
    }
}
