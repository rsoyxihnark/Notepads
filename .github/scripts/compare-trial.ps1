param([Parameter(Mandatory)][string]$Setup)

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

function Save-Picture([string]$name) {
    $stream = New-Object System.IO.MemoryStream
    (Get-Picture 40 40 700 330).Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $script:pictures[$name] = [Convert]::ToBase64String($stream.ToArray())
}

function Get-Color([int]$x, [int]$y) {
    (Get-Picture $x $y 1 1).GetPixel(0, 0).ToArgb()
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

$alt = 0x12; $control = 0x11
$script:round = 0

function Open-Changes {
    $script:round++
    $file = Join-Path $env:PUBLIC "compare$($script:round).txt"
    Set-Content -Path $file -Value "First line of the text file`nSecond line of the text file`nThird line of the text file`n" -NoNewline
    [Desktop]::OpenFile("$family!App", $file) | Out-Null
    Start-Sleep 3
    [Desktop]::Click(340, 340, 1)
    [Desktop]::Key(0x41, 0, 3)
    [Desktop]::Key(0x44, $alt, 1)
    Start-Sleep 2
}

function Use-Preview([int]$clicks, [bool]$isCopying) {
    [Desktop]::Click(140, 57, 1)
    if ($clicks) { [Desktop]::Click(140, 167, $clicks) }
    if ($isCopying) { Write-Output "  preview copied '$(Copy-Selection)'" }
}

Use-Preview 0 $false; Open-Changes; [Desktop]::Drag(130, 196, 270, 196)
Write-Output "A preview only shown, drag: '$(Copy-Selection)'"

Use-Preview 1 $false; Open-Changes; [Desktop]::Drag(130, 196, 270, 196)
Write-Output "B preview clicked, drag: '$(Copy-Selection)'"

Use-Preview 2 $true; Open-Changes; [Desktop]::Drag(130, 196, 270, 196)
Write-Output "C preview copied, drag: '$(Copy-Selection)'"
Write-Output "C again: '$(Copy-Selection)'"

Use-Preview 2 $true; Open-Changes; [Desktop]::Key(0x41, $control, 1)
Write-Output "D preview copied, Ctrl+A: '$(Copy-Selection)'"

Use-Preview 2 $true; Open-Changes; [Desktop]::Drag(130, 196, 270, 196); Start-Sleep 3
Write-Output "E preview copied, drag, 3 s wait: '$(Copy-Selection)'"

Use-Preview 2 $true; Open-Changes; [Desktop]::Drag(130, 196, 270, 196)
[Desktop]::Key(0x1B, 0, 1); Start-Sleep 1
Save-Picture 'escape'
Write-Output "PICTURE escape $($script:pictures['escape'])"

Start-Sleep 11
Get-ChildItem (Join-Path $env:LOCALAPPDATA "Packages\$family") -Recurse -File -Include *.txt, *.log -ErrorAction SilentlyContinue | ForEach-Object {
    Write-Output "LOG $($_.FullName)"
    Get-Content $_.FullName -Tail 40
}
