param(
    [string]$Version = '1.0.0'
)

$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src\HealthClock\HealthClock.csproj'
$dist = Join-Path $root 'dist'
$appDirectory = Join-Path $dist 'app'
$releaseDirectory = Join-Path $dist 'release'
$portableDirectory = Join-Path $dist 'portable'
$certificatePath = Join-Path $root 'certs\HealthClock-CodeSigning.cer'

if (Test-Path $releaseDirectory) {
    Remove-Item $releaseDirectory -Recurse -Force
}
if (Test-Path $portableDirectory) {
    Remove-Item $portableDirectory -Recurse -Force
}
New-Item -ItemType Directory -Path $releaseDirectory -Force | Out-Null

Write-Output '=== 1/6 发布单文件程序 ==='
& dotnet publish $project -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false `
    -p:Version=$Version -o $appDirectory --nologo
if ($LASTEXITCODE -ne 0) {
    throw 'dotnet publish 失败'
}

$mainExecutable = Join-Path $appDirectory 'HealthClock.exe'
if (-not (Test-Path $mainExecutable)) {
    throw "未找到发布产物：$mainExecutable"
}

Write-Output '=== 2/6 签名主程序 ==='
$certificate = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
    Where-Object { $_.Subject -like '*HealthClock*' } |
    Select-Object -First 1
if (-not $certificate) {
    throw '未找到 HealthClock 代码签名证书，请先运行证书生成步骤'
}

$signature = Set-AuthenticodeSignature -FilePath $mainExecutable -Certificate $certificate -HashAlgorithm SHA256
if (-not $signature.SignerCertificate) {
    throw "主程序签名失败：$($signature.StatusMessage)"
}
Write-Output "主程序签名状态：$($signature.Status)"

Write-Output '=== 3/6 编译安装包 ==='
$iscc = Get-ChildItem `
    'C:\Program Files\Inno Setup 7\ISCC.exe', `
    'C:\Program Files (x86)\Inno Setup 7\ISCC.exe', `
    'C:\Program Files\Inno Setup 6\ISCC.exe', `
    'C:\Program Files (x86)\Inno Setup 6\ISCC.exe' `
    -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $iscc) {
    throw '未找到 Inno Setup 的 ISCC.exe'
}

$installerScript = Join-Path $root 'installer\HealthClock.iss'
& $iscc.FullName "/O$releaseDirectory" "/FHealthClock-Setup-$Version" "/DMyAppVersion=$Version" $installerScript
if ($LASTEXITCODE -ne 0) {
    throw '编译安装包失败'
}

$setupExecutable = Join-Path $releaseDirectory "HealthClock-Setup-$Version.exe"
if (-not (Test-Path $setupExecutable)) {
    throw "未找到安装包：$setupExecutable"
}

Write-Output '=== 4/6 签名安装包 ==='
$setupSignature = Set-AuthenticodeSignature -FilePath $setupExecutable -Certificate $certificate -HashAlgorithm SHA256
if (-not $setupSignature.SignerCertificate) {
    throw "安装包签名失败：$($setupSignature.StatusMessage)"
}
Write-Output "安装包签名状态：$($setupSignature.Status)"

Write-Output '=== 5/6 生成便携包 ==='
New-Item -ItemType Directory -Path $portableDirectory -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $portableDirectory 'cert') -Force | Out-Null
Copy-Item $mainExecutable (Join-Path $portableDirectory 'HealthClock.exe')
Copy-Item (Join-Path $root 'README.md') $portableDirectory
Copy-Item (Join-Path $root 'LICENSE') $portableDirectory
if (Test-Path $certificatePath) {
    Copy-Item $certificatePath (Join-Path $portableDirectory 'cert')
}
$portableZip = Join-Path $releaseDirectory "HealthClock-$Version-portable.zip"
Compress-Archive -Path (Join-Path $portableDirectory '*') -DestinationPath $portableZip -CompressionLevel Optimal

Write-Output '=== 6/6 生成校验值 ==='
$hashLines = @()
foreach ($file in @($setupExecutable, $portableZip)) {
    $hash = Get-FileHash -Path $file -Algorithm SHA256
    $hashLines += "$($hash.Hash)  $(Split-Path $file -Leaf)"
}
$hashLines | Set-Content -Path (Join-Path $releaseDirectory 'SHA256SUMS.txt') -Encoding UTF8

Write-Output '发布完成，产物位于：'
Get-ChildItem $releaseDirectory | Select-Object Name, @{Name = '大小MB'; Expression = { [math]::Round($_.Length / 1MB, 1) } } | Format-Table -AutoSize
