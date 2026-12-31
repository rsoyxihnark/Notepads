param([Parameter(Mandatory)][string]$Setup, [Parameter(Mandatory)][string]$Cases)

$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing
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

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$alt = 0x12; $control = 0x11; $escape = 0x1B
$root = [System.Windows.Automation.AutomationElement]::FromHandle($script:window)
$script:round = 0

function Find-Named([string]$name) {
    $condition = New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::NameProperty), $name
    @($root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition) | Where-Object { -not $_.Current.IsOffscreen })
}

function Push-Named([string]$name, [int]$index = 0) {
    $found = @(Find-Named $name)
    if ($found.Count -le $index) { Write-Output "  '$name' was not found"; return }
    $box = $found[$index].Current.BoundingRectangle
    [Desktop]::Click([int]($box.X + $box.Width / 2), [int]($box.Y + $box.Height / 2), 1)
    Start-Sleep 1
}

function Show-Focus([string]$when) {
    $path = @()
    try {
        $element = [System.Windows.Automation.AutomationElement]::FocusedElement
        $walker = [System.Windows.Automation.TreeWalker]::RawViewWalker
        while ($element -and $path.Count -lt 8) {
            $path += "$($element.Current.ClassName)[$($element.Current.AutomationId)]'$($element.Current.Name)'"
            $element = $walker.GetParent($element)
        }
    } catch { $path += "failed: $_" }
    Write-Output "  focus $when`: $($path -join ' < ')"
}

function Test-IsComparing { @(Find-Named 'Next change').Count -gt 0 }

function Get-TabName([string]$side) { "$side$($script:round)$($script:kind)" }

function Test-IsTabOpen([string]$side) { @(Find-Named (Get-TabName $side)).Count -gt 0 }

function Push-Tab([string]$side) {
    $box = @(Find-Named (Get-TabName $side)).Current.BoundingRectangle | Sort-Object Y | Select-Object -First 1
    [Desktop]::Click([int]($box.X + $box.Width / 2), [int]($box.Y + $box.Height / 2), 1)
    Start-Sleep 1
}

function Open-Tabs([string]$kind = '.txt') {
    $script:round++
    $script:kind = $kind
    foreach ($side in 'left', 'right') {
        $file = Join-Path $env:PUBLIC (Get-TabName $side)
        Set-Content -Path $file -Value "First line`nA $side line`nThird line`nFourth line`nAnother $side line`nLast line`n" -NoNewline
        [Desktop]::OpenFile("$family!App", $file) | Out-Null
        Start-Sleep 2
    }
}

function Open-Comparison([string]$kind = '.txt') {
    Open-Tabs $kind
    Push-Named 'Compare Files'
    Push-Named 'Compare'
    Start-Sleep 1
}

function Test-Close([string]$what) {
    $wasComparing = Test-IsComparing
    Show-Focus 'before Ctrl+W'
    Save-Picture "$what-before" 580
    [Desktop]::Key(0x57, $control, 1)
    Start-Sleep 2
    $isComparing = Test-IsComparing
    $isOpen = Test-IsTabOpen 'right'
    $isAsking = @(Find-Named "Don't Save").Count -gt 0
    Save-Picture "$what-after" 580
    Write-Output "$(if ($wasComparing -and ($isAsking -or -not $isOpen)) { 'PASS' } else { 'FAIL' }) $what (comparing $wasComparing then $isComparing, tab still open $isOpen, asking to save $isAsking)"
    if ($isAsking) { Push-Named "Don't Save" }
    elseif ($isComparing) { [Desktop]::Key($escape, 0, 1); Start-Sleep 1 }
    foreach ($attempt in 1..3) {
        if (-not (Test-IsTabOpen 'left') -and -not (Test-IsTabOpen 'right')) { break }
        [Desktop]::Click(400, 400, 1)
        [Desktop]::Key(0x57, $control, 1)
        Start-Sleep 1
        if (@(Find-Named "Don't Save").Count -gt 0) { Push-Named "Don't Save" }
    }
}

$steps = @{
    'row-clicked' = { Open-Comparison; [Desktop]::Click(200, 210, 1) }
    'changed-row-clicked' = { Open-Comparison; [Desktop]::Click(120, 178, 1) }
    'row-dragged' = { Open-Comparison; [Desktop]::Drag(130, 196, 270, 196) }
    'next-change' = { Open-Comparison; Push-Named 'Next change' }
    'copy' = { Open-Comparison; Push-Named 'Copy' }
    'bar-clicked' = { Open-Comparison; Push-Named 'Change 1 of 2' }
    'bottom-clicked' = { Open-Comparison; [Desktop]::Click(120, 610, 1) }
    'empty-clicked' = { Open-Comparison; [Desktop]::Click(400, 500, 1) }
    'strip-clicked' = { Open-Comparison; [Desktop]::Click(890, 400, 1) }
    'merge' = { Open-Comparison; Push-Named 'Merge change' }
    'toolbar-clicked' = { Open-Comparison; [Desktop]::Click(700, 89, 1) }
    'keyboard-switched' = { Open-Comparison; [Desktop]::Key(0x09, $control, 1); Start-Sleep 1; Push-Tab 'right' }
    'tab-clicked' = { Open-Comparison; Push-Tab 'left'; Push-Tab 'right' }
    'own-tab-clicked' = { Open-Comparison; Push-Tab 'right' }
    'markdown' = { Open-Comparison '.md' }
    'markdown-clicked' = { Open-Tabs '.md'; [Desktop]::Click(140, 167, 1); Push-Named 'Compare Files'; Push-Named 'Compare'; Start-Sleep 1 }
    'left-window' = { Open-Comparison; (New-Object -ComObject Shell.Application).MinimizeAll(); Start-Sleep 2; (New-Object -ComObject Shell.Application).UndoMinimizeAll(); Start-Sleep 1; [Desktop]::SetForegroundWindow($script:window) | Out-Null; Start-Sleep 1 }
    'text-changes' = { Open-Tabs; [Desktop]::Click(340, 340, 1); [Desktop]::Key(0x41, 0, 3); [Desktop]::Key(0x44, $alt, 1); Start-Sleep 1 }
}

foreach ($case in $Cases -split ' ') { . $steps[$case]; Test-Close $case }

foreach ($name in $script:pictures.Keys) { Write-Output "PICTURE $name $($script:pictures[$name])" }
