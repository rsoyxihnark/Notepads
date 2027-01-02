param([Parameter(Mandatory)][string]$Setup)

$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

public static class Desktop
{
    public delegate bool WindowCallback(IntPtr window, IntPtr parameter);

    [StructLayout(LayoutKind.Sequential)]
    public struct Bounds { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] static extern bool EnumWindows(WindowCallback callback, IntPtr parameter);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr window, StringBuilder text, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder text, int length);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr window, int x, int y, int width, int height, bool repaint);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr window, out Bounds bounds);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, int x, int y, uint data, UIntPtr extra);
    [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint type);

    public static List<string> List()
    {
        var windows = new List<string>();
        EnumWindows((window, parameter) =>
        {
            if (IsWindowVisible(window))
            {
                var title = new StringBuilder(256);
                var name = new StringBuilder(256);
                GetWindowText(window, title, 256);
                GetClassName(window, name, 256);
                windows.Add(window + "|" + name + "|" + title);
            }
            return true;
        }, IntPtr.Zero);
        return windows;
    }

    public static void Drag(int fromX, int fromY, int toX, int toY)
    {
        Hold(fromX, fromY, toX, toY);
        Release();
    }

    public static void Release()
    {
        mouse_event(4, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(400);
    }

    public static void Hold(int fromX, int fromY, int toX, int toY)
    {
        SetCursorPos(fromX, fromY);
        Thread.Sleep(100);
        mouse_event(2, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(80);
        for (var i = 1; i <= 12; i++)
        {
            mouse_event(0x8001, (fromX + (toX - fromX) * i / 12) * 65536 / Width + 1, (fromY + (toY - fromY) * i / 12) * 65536 / Height + 1, 0, UIntPtr.Zero);
            Thread.Sleep(25);
        }
        Thread.Sleep(200);
    }

    public static void Move(int x, int y)
    {
        SetCursorPos(x - 3, y);
        for (var i = 0; i < 3; i++)
        {
            Thread.Sleep(50);
            mouse_event(1, 1, 0, 0, UIntPtr.Zero);
        }
        Thread.Sleep(1000);
    }

    public static void Click(int x, int y, int count)
    {
        SetCursorPos(x, y);
        Thread.Sleep(700);
        for (var i = 0; i < count; i++)
        {
            mouse_event(2, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(30);
            mouse_event(4, 0, 0, 0, UIntPtr.Zero);
            Thread.Sleep(60);
        }
        Thread.Sleep(300);
    }

    public static void RightClick(int x, int y)
    {
        SetCursorPos(x, y);
        Thread.Sleep(700);
        mouse_event(8, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(30);
        mouse_event(16, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(1000);
    }

    public static void Key(byte key, byte modifier, int count)
    {
        if (modifier != 0) keybd_event(modifier, (byte)MapVirtualKey(modifier, 0), 0, UIntPtr.Zero);
        for (var i = 0; i < count; i++)
        {
            var extended = key >= 0x21 && key <= 0x28 ? 1u : 0u;
            keybd_event(key, (byte)MapVirtualKey(key, 0), extended, UIntPtr.Zero);
            Thread.Sleep(40);
            keybd_event(key, (byte)MapVirtualKey(key, 0), extended | 2, UIntPtr.Zero);
            Thread.Sleep(60);
        }
        if (modifier != 0) keybd_event(modifier, (byte)MapVirtualKey(modifier, 0), 2, UIntPtr.Zero);
        Thread.Sleep(200);
    }

    [ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]
    class ActivationManager { }

    [ComImport, Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IActivationManager
    {
        void ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string app, [MarshalAs(UnmanagedType.LPWStr)] string arguments, int options, out uint process);
        void ActivateForFile([MarshalAs(UnmanagedType.LPWStr)] string app, IntPtr items, [MarshalAs(UnmanagedType.LPWStr)] string verb, out uint process);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string path, IntPtr context, ref Guid id, out IntPtr item);

    [DllImport("shell32.dll", PreserveSig = false)]
    static extern void SHCreateShellItemArrayFromShellItem(IntPtr item, ref Guid id, out IntPtr items);

    public static uint OpenFile(string app, string path)
    {
        var itemId = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
        var itemsId = new Guid("B63EA76D-1F85-456F-A19C-48159EFA858B");
        IntPtr item, items;
        uint process;
        SHCreateItemFromParsingName(path, IntPtr.Zero, ref itemId, out item);
        SHCreateShellItemArrayFromShellItem(item, ref itemsId, out items);
        ((IActivationManager)new ActivationManager()).ActivateForFile(app, items, "open", out process);
        return process;
    }

    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    static int Width { get { return GetSystemMetrics(0); } }
    static int Height { get { return GetSystemMetrics(1); } }
}
'@

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

public static class AssocCheck
{
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
    static extern int AssocQueryString(int flags, int str, string assoc, string extra, System.Text.StringBuilder outBuf, ref uint outLen);

    public static string Query(int str, string assoc)
    {
        uint length = 1024;
        var buffer = new System.Text.StringBuilder(1024);
        return AssocQueryString(0, str, assoc, null, buffer, ref length) == 0 ? buffer.ToString() : string.Empty;
    }
}
'@

$script:pictures = [ordered]@{}
$script:failures = @()

function Get-Picture([int]$left, [int]$top, [int]$width, [int]$height) {
    $picture = New-Object System.Drawing.Bitmap $width, $height
    $graphics = [System.Drawing.Graphics]::FromImage($picture)
    $graphics.CopyFromScreen($left, $top, 0, 0, $picture.Size)
    $graphics.Dispose()
    $picture
}

function Save-Picture([string]$name, [int]$height = 330) {
    $stream = New-Object System.IO.MemoryStream
    (Get-Picture 40 40 700 $height).Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $script:pictures[$name] = [Convert]::ToBase64String($stream.ToArray())
}

function Get-Color([int]$x, [int]$y) {
    (Get-Picture $x $y 1 1).GetPixel(0, 0).ToArgb()
}

function Test-IsAccent([System.Drawing.Color]$color) {
    $color.R -gt 170 -and $color.G -lt 60 -and $color.B -gt 150
}

function Get-SelectedTab {
    $row = Get-Picture 40 41 700 1
    $accent = @(0..699 | Where-Object { Test-IsAccent $row.GetPixel($_, 0) })
    if ($accent.Count -eq 0) { throw 'No selected tab was found.' }
    [pscustomobject]@{ Left = 40 + $accent[0]; Right = 41 + $accent[-1] }
}

function Find-Named([string]$name) {
    $root = [System.Windows.Automation.AutomationElement]::FromHandle($script:window)
    $condition = New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::NameProperty), $name
    $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition) | Where-Object { -not $_.Current.IsOffscreen }
}

function Test-IsShown([string]$name) {
    @(Find-Named $name).Count -gt 0
}

function Push-Named([string]$name) {
    $found = @(Find-Named $name)
    if ($found.Count -eq 0) { throw "'$name' was not found." }
    $box = $found[0].Current.BoundingRectangle
    [Desktop]::Click([int]($box.X + $box.Width / 2), [int]($box.Y + $box.Height / 2), 1)
    Start-Sleep 1
}

function Copy-Selection {
    Set-Clipboard 'nothing'
    [Desktop]::Key(0x43, 0x11, 1)
    $text = Get-Clipboard -Raw
    if ($text) { $text } else { '' }
}

function Confirm-That([string]$what, [bool]$isTrue, [string]$details) {
    Write-Output "$(if ($isTrue) { 'PASS' } else { 'FAIL' }) $what ($details)"
    if (-not $isTrue) { $script:failures += $what }
}

Set-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize' AppsUseLightTheme 0 -Type DWord
Write-Output "Session $((Get-Process -Id $PID).SessionId), Windows $([Environment]::OSVersion.Version)"
$process = Start-Process $Setup -PassThru
if (-not $process.WaitForExit(300000)) { [Desktop]::List(); throw 'Notepads Setup did not finish.' }
Write-Output "Setup exit code $($process.ExitCode)"

$mdAppName = [AssocCheck]::Query(4, '.md')
$mdIcon = [AssocCheck]::Query(15, '.md')
Confirm-That '.md files show Notepads in Open with' ($mdAppName -eq 'Notepads') "app '$mdAppName'"
Confirm-That '.md files show the Notepads Markdown icon' ($mdIcon -like '*/FileIcons/md.png*') "icon '$mdIcon'"

$text = "# Arrow keys`n`nThe first paragraph has enough words in it to drag across.`n`nThe second paragraph also has enough words in it.`n`n- One item in a list`n- Another item in a list`n`nThe last paragraph ends the file here.`n"
$file = Join-Path $env:PUBLIC 'arrows.md'
Set-Content -Path $file -Value $text -NoNewline
(New-Object -ComObject Shell.Application).MinimizeAll()
Start-Sleep 2
$family = (Get-ChildItem (Join-Path $env:LOCALAPPDATA 'Packages') -Directory -Filter 'rsoyxihnark.Notepads_*').Name
Write-Output "Opened $family in process $([Desktop]::OpenFile("$family!App", $file))"

$script:window = [IntPtr]::Zero
foreach ($attempt in 1..60) {
    $found = [Desktop]::List() | Where-Object { $_ -match 'ApplicationFrameWindow' -and $_ -match 'Notepads|arrows' } | Select-Object -First 1
    if ($found) { $script:window = [IntPtr][long]($found -split '\|')[0]; break }
    Start-Sleep 1
}
[Desktop]::List()
if ($script:window -eq [IntPtr]::Zero) { throw 'Notepads did not open a window.' }

Start-Sleep 6
[Desktop]::MoveWindow($script:window, 40, 40, 860, 620, $true) | Out-Null
[Desktop]::SetForegroundWindow($script:window) | Out-Null
Start-Sleep 2

$right = 0x27; $shift = 0x10; $alt = 0x12
$line = 'The first paragraph has enough words in it to drag across.'

[Desktop]::Click(140, 280, 1)
$plain = Get-Color 200 158
[Desktop]::Drag(100, 167, 300, 167); Save-Picture 'preview-dragged'
$selected = Get-Color 200 158
$copied = Copy-Selection
Confirm-That 'Dragging selects text in the Markdown preview' ($selected -ne $plain) "colors $plain and $selected"
Confirm-That 'Ctrl+C copies it' ($copied.Length -gt 5 -and $line.Contains($copied)) "copied '$copied'"

[Desktop]::Key($right, 0, 1); Save-Picture 'preview-right'
$cleared = Get-Color 200 158
Confirm-That 'An arrow key clears it' ($cleared -eq $plain) "colors $plain and $cleared"

[Desktop]::Key($right, $shift, 3); Save-Picture 'preview-shift-right'
$next = Copy-Selection
Confirm-That 'The text cursor goes on from its end' ($line.Contains($copied + $next) -and $next.Length -eq 3) "copied '$next'"

$file = Join-Path $env:PUBLIC 'find.md'
Set-Content -Path $file -Value "# Find test`n`nFirst line with needle here.`n`nSecond line without it.`n`nThird line with needle again.`n" -NoNewline
Write-Output "Opened find.md in process $([Desktop]::OpenFile("$family!App", $file))"
Start-Sleep 4
[Desktop]::Click(140, 280, 1)
Set-Clipboard 'without'
[Desktop]::Key(0x46, 0x11, 1)
Start-Sleep 1
[Desktop]::Key(0x56, 0x11, 1)
Start-Sleep 1
[Desktop]::Key(0x0D, 0, 1)
Start-Sleep 1
[Desktop]::Key(0x1B, 0, 1)
Start-Sleep 1
$found = Copy-Selection
Confirm-That 'Ctrl+F finds and selects text in the Markdown preview' ($found -eq 'without') "copied '$found'"

$file = Join-Path $env:PUBLIC 'compare.txt'
Set-Content -Path $file -Value "First line of the text file`nSecond line of the text file`nThird line of the text file`n" -NoNewline
Write-Output "Opened compare.txt in process $([Desktop]::OpenFile("$family!App", $file))"
Start-Sleep 4
[Desktop]::Click(340, 340, 1)
[Desktop]::Key(0x41, 0, 3)
[Desktop]::Key(0x44, $alt, 1)
Start-Sleep 2
[Desktop]::Drag(130, 196, 270, 196); Save-Picture 'compare-dragged'
$copied = Copy-Selection
Confirm-That 'Ctrl+C copies text dragged over in Preview text changes' ($copied.Length -gt 5 -and 'First line of the text file'.Contains($copied)) "copied '$copied'"

$file = Join-Path $env:PUBLIC 'close.txt'
Set-Content -Path $file -Value 'This tab gets closed.' -NoNewline
Write-Output "Opened close.txt in process $([Desktop]::OpenFile("$family!App", $file))"
Start-Sleep 4
$tab = Get-SelectedTab
[Desktop]::Move(500, 500)
Save-Picture 'tab' 34
[Desktop]::Move($tab.Right - 18, 57)
Save-Picture 'tab-hover' 34
$button = Get-Picture ($tab.Right - 36) 44 36 28
$pixels = foreach ($x in 0..35) { foreach ($y in 0..27) { $button.GetPixel($x, $y) } }
$plate = @($pixels | Where-Object { Test-IsAccent $_ }).Count
$cross = @($pixels | Where-Object { $_.R -gt 225 -and $_.G -gt 170 -and $_.B -gt 220 }).Count
Confirm-That 'The X of a tab stands out under the mouse' ($plate -gt 350 -and $cross -gt 12) "$plate accent and $cross white pixels"

[Desktop]::Click($tab.Right - 4, 68, 1)
Start-Sleep 1
$next = Get-SelectedTab
Confirm-That 'Clicking the corner next to the X closes the tab' ($next.Left -ne $tab.Left) "selected tab at $($tab.Left), then at $($next.Left)"

foreach ($side in 'left', 'right') {
    $file = Join-Path $env:PUBLIC "$side.txt"
    Set-Content -Path $file -Value "First line`nA $side line`nLast line`n" -NoNewline
    Write-Output "Opened $side.txt in process $([Desktop]::OpenFile("$family!App", $file))"
    Start-Sleep 3
}
Push-Named 'Compare Files'
Push-Named 'Compare'
Start-Sleep 1

[Desktop]::RightClick(200, 196); Save-Picture 'compare-menu' 620
Confirm-That 'Right-click in Compare Files opens its menu' (Test-IsShown 'Select All') 'looked for Select All'
[Desktop]::Click(400, 500, 1)

Push-Named 'Unix (LF)'; Save-Picture 'status-bar-menu' 620
Confirm-That 'Clicking the line ending in the status bar opens its menu' (Test-IsShown 'Macintosh (CR)') 'looked for Macintosh (CR)'
[Desktop]::Click(400, 500, 1)

$words = @(Find-Named 'Words: 7')[0].Current.BoundingRectangle
$places = [ordered]@{
    'next to a file name' = { [Desktop]::Click(220, 125, 1) }
    'next to Next change' = { [Desktop]::Click(600, 165, 1) }
    'below the text' = { [Desktop]::Click(400, 500, 1) }
    'next to Merge change' = { [Desktop]::Click(120, 610, 1) }
    'in the toolbar' = { [Desktop]::Click(700, 89, 1) }
    'in the status bar' = { [Desktop]::Click($words.X + 10, $words.Y + $words.Height / 2, 1) }
    'with the right button' = { [Desktop]::RightClick(600, 165) }
}
foreach ($place in $places.Keys) {
    [Desktop]::Drag(130, 196, 220, 196)
    & $places[$place]
    $copied = Copy-Selection
    Confirm-That "Ctrl+C works in Compare Files after clicking $place" ($copied.Length -gt 3 -and 'First line'.Contains($copied)) "copied '$copied'"
}

[Desktop]::Click(600, 165, 1)
[Desktop]::Key(0x57, 0x11, 1)
Start-Sleep 1; Save-Picture 'compare-closed' 620
Confirm-That 'Ctrl+W closes the tab in Compare Files after clicking an empty spot' (-not (Test-IsShown 'right.txt')) 'looked for right.txt'
if (Test-IsShown 'Next change') { [Desktop]::Key(0x1B, 0, 1); Start-Sleep 1 }

foreach ($place in 'in the toolbar', 'in the status bar') {
    [Desktop]::Click(400, 400, 1)
    [Desktop]::Key(0x41, 0x11, 1)
    & $places[$place]
    $copied = Copy-Selection
    Confirm-That "Ctrl+C works in the editor after clicking $place" ($copied.StartsWith('First line')) "copied $($copied.Length) characters"
}

if ($script:failures.Count -gt 0) {
    foreach ($name in $script:pictures.Keys) { Write-Output "PICTURE $name $($script:pictures[$name])" }
    throw "Failed: $($script:failures -join ', ')"
}

foreach ($name in 'tab', 'tab-hover') { Write-Output "PICTURE $name $($script:pictures[$name])" }
