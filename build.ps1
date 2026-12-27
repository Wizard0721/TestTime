$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

dotnet build ExamCountdown/ExamCountdown.csproj -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw '编译失败。' }

dotnet ExamCountdown/bin/Release/net8.0-windows/ExamCountdown.dll --verify (Join-Path $PSScriptRoot 'artifacts/verification.json')
if ($LASTEXITCODE -ne 0) { throw '自动验证失败，请查看 artifacts/verification.json。' }

dotnet publish ExamCountdown/ExamCountdown.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist --nologo
if ($LASTEXITCODE -ne 0) { throw '发布失败。' }

$publishSource = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'dist/ExamCountdown.exe'))
$publishTarget = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'dist/考试倒计时.exe'))
$publishDirectory = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'dist')) + [System.IO.Path]::DirectorySeparatorChar
if (-not $publishSource.StartsWith($publishDirectory, [System.StringComparison]::OrdinalIgnoreCase) -or
    -not $publishTarget.StartsWith($publishDirectory, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw '发布路径超出 dist 目录。'
}
Move-Item -LiteralPath $publishSource -Destination $publishTarget -Force

$reportFile = Join-Path $PSScriptRoot 'artifacts/smoke-published.json'
$verificationProcess = Start-Process -FilePath $publishTarget -ArgumentList @('--smoke', ('"' + $reportFile + '"')) -WindowStyle Hidden -PassThru
if (-not $verificationProcess.WaitForExit(30000)) { throw '发布版启动检查超时。' }
if ($verificationProcess.ExitCode -ne 0) { throw '发布版启动检查失败。' }
Write-Output "已生成：$publishTarget"
