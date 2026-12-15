param(
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\2022.3.35f1\Editor\Unity.exe',
    [string]$Cache = "$env:USERPROFILE\AppData\LocalLow\Unity\ProjectMoon_LimbusCompany",
    [string]$OutputRoot = "$PSScriptRoot\Preview",
    [string]$FFmpeg = ''
)
$ErrorActionPreference = 'Stop'
$bundles = @(
    'bb7922b2da6f79f99800cab305f9a032\141d918f0a9cafedfff41d5454f4a146\__data',
    '321352d14b4a6d227a54591cb5f9e939\aafdadd2b25fa04644a2138a9ddb8b53\__data',
    '79346699cdee915f865d489bf29e7f46\b0785ac33d0b10d38bb1f68678ec2f10\__data'
)
if (!(Test-Path -LiteralPath $Unity -PathType Leaf)) { throw "Unity not found at $Unity" }
if ($FFmpeg -and !(Test-Path -LiteralPath $FFmpeg -PathType Leaf)) { throw "FFmpeg not found at $FFmpeg" }
$inputs = foreach ($hash in $bundles) {
    $file = Join-Path $Cache $hash
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Check new bundle version for $file" }
    [IO.Path]::GetFullPath($file)
}
$token = [guid]::NewGuid().ToString('N').Substring(0,8)
$project = Join-Path $env:TEMP "LimbusFxReplay_$token"
$output = [IO.Path]::GetFullPath((Join-Path $OutputRoot ("Run_" + (Get-Date -Format 'yyyyMMdd_HHmmss') + "_$token")))
$log = Join-Path $output 'Replay.log'
$utf = [Text.UTF8Encoding]::new($false)
foreach ($dir in @("$project\Assets\Editor", "$project\Packages", "$project\ProjectSettings", $output)) {
    [void][IO.Directory]::CreateDirectory($dir)
}
Copy-Item -LiteralPath "$PSScriptRoot\LimbusFxReplay.cs" -Destination "$project\Assets\Editor\LimbusFxReplay.cs"
[IO.File]::WriteAllLines("$project\replay.txt", [string[]]($inputs + $output), $utf)
[IO.File]::WriteAllText("$project\ProjectSettings\ProjectVersion.txt", 'm_EditorVersion: 2022.3.35f1', $utf)
[IO.File]::WriteAllText("$project\Packages\manifest.json", '{"dependencies":{"com.unity.modules.particlesystem":"1.0.0","com.unity.modules.imageconversion":"1.0.0","com.unity.modules.animation":"1.0.0","com.unity.modules.physics":"1.0.0","com.unity.modules.physics2d":"1.0.0"}}', $utf)
Write-Output "Project $project"
Write-Output "Preview $output"
$arguments = @('-batchmode','-quit','-projectPath',('"' + $project + '"'),'-executeMethod','LimbusFxReplay.Export','-logFile',('"' + $log + '"'))
$proc = Start-Process -FilePath $Unity -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
if ($proc.ExitCode -ne 0 -or !(Select-String -Path $log -Pattern 'REPLAY completed 180 frames' -Quiet)) {
    throw "Replay failed. See $log"
}
if ((Get-ChildItem -LiteralPath "$output\Frames" -File -Filter '*.png').Count -ne 180) { throw 'Incomplete frame sequence' }
if ((Get-ChildItem -LiteralPath $output -File -Filter 'Layers-*.png').Count -ne 180) { throw 'Incomplete layer sheets' }
if ($FFmpeg) {
    & $FFmpeg -nostdin -hide_banner -loglevel error -framerate 30 -i "$output\Frames\%04d.png" -frames:v 180 -an -c:v libx264 -crf 14 -pix_fmt yuv420p -movflags +faststart "$output\Original.mp4"
    if ($LASTEXITCODE -ne 0) { throw "FFmpeg failed. Frames retained in $output" }
    $labels = "drawtext=fontfile='C\:/Windows/Fonts/msyh.ttc':text='01   螺旋风带':fontsize=22:fontcolor=0xECE8DC:x=26:y=24,drawtext=fontfile='C\:/Windows/Fonts/msyh.ttc':text='02   火环边缘':fontsize=22:fontcolor=0xECE8DC:x=538:y=24,drawtext=fontfile='C\:/Windows/Fonts/msyh.ttc':text='03   贴地亮面':fontsize=22:fontcolor=0xECE8DC:x=1050:y=24,drawtext=fontfile='C\:/Windows/Fonts/msyh.ttc':text='04   两股侧烟':fontsize=22:fontcolor=0xECE8DC:x=26:y=336,drawtext=fontfile='C\:/Windows/Fonts/msyh.ttc':text='05   四角星与火星':fontsize=22:fontcolor=0xECE8DC:x=538:y=336,drawtext=fontfile='C\:/Windows/Fonts/msyh.ttc':text='06   处置气场合成':fontsize=22:fontcolor=0xFFB668:x=1050:y=336,drawbox=x=511:y=0:w=1:h=ih:color=0x28262B:t=fill,drawbox=x=1023:y=0:w=1:h=ih:color=0x28262B:t=fill,drawbox=x=0:y=311:w=iw:h=1:color=0x28262B:t=fill"
    & $FFmpeg -nostdin -hide_banner -loglevel error -framerate 30 -i "$output\Layers-%04d.png" -vf $labels -frames:v 180 -an -c:v libx264 -crf 14 -pix_fmt yuv420p -movflags +faststart "$output\ChargeEnd-Layers.mp4"
    if ($LASTEXITCODE -ne 0) { throw "Could not label layers. Check drawtext and Microsoft YaHei. Frames retained in $output" }
    & $FFmpeg -nostdin -hide_banner -loglevel error -framerate 30 -i "$output\Frames\%04d.png" -vf "crop=512:512:512:0" -frames:v 180 -an -c:v libx264 -crf 14 -pix_fmt yuv420p -movflags +faststart "$output\ChargeEnd.mp4"
    if ($LASTEXITCODE -ne 0) { throw "Could not export the red layer. Frames retained in $output" }
}
Write-Output "Replay complete $output"
