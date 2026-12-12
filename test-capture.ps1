$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot\bin\Release\net48\PlayniteScreenshots.dll").Path)
$capture = $assembly.GetType("PlayniteScreenshots.Capture", $true)
$form = New-Object Windows.Forms.Form
$form.Text = 'Playnite Screenshots - capture test'
$form.StartPosition = 'Manual'
$form.Location = [Drawing.Point]::new(95,85)
$form.AutoScaleMode = 'None'
$form.TopMost = $true
$form.BackColor = [Drawing.Color]::Blue
$form.Add_Paint({
    param($sender,$eventArgs)
    $eventArgs.Graphics.FillRectangle([Drawing.Brushes]::Red,0,0,20,20)
    $eventArgs.Graphics.FillRectangle([Drawing.Brushes]::Lime,($sender.ClientSize.Width-20),($sender.ClientSize.Height-20),20,20)
})
try {
    $form.Show()
    $form.Activate()
    foreach ($size in @(@(640,480),@(397,275))) {
        $form.ClientSize = [Drawing.Size]::new($size[0],$size[1])
        $form.Refresh()
        [Windows.Forms.Application]::DoEvents()
        Start-Sleep -Milliseconds 180
        $frame = $capture.GetMethod('Read').Invoke($null,@($form.Handle))
        if (!$frame) { throw 'Test window not in foreground' }
        try {
            $w = $frame.Width
            $h = $frame.Height
            if ($w -ne $size[0] -or $h -ne $size[1] -or $frame.GetPixel(2,2).R -lt 200 -or
                $frame.GetPixel(($w-3),($h-3)).G -lt 200 -or $frame.GetPixel(100,100).B -lt 200) { throw "Invalid frame $w x $h" }
            $path = $capture.GetMethod('Save').Invoke($null,@($frame,"$PSScriptRoot\obj\Test_Game\$([Guid]::NewGuid()).png"))
            $image = [Drawing.Image]::FromFile($path)
            try {
                if ($image.Size -ne $frame.Size) { throw 'PNG size mismatch' }
                Write-Output "PASS $w x $h"
            } finally { $image.Dispose() }
        } finally { $frame.Dispose() }
    }
} finally { $form.Dispose() }
