param(
    [string]$AndroidSdk = 'C:\Program Files (x86)\Android\android-sdk',
    [string]$JavaSdk = 'C:\Program Files\Android\openjdk\jdk-21.0.8'
)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    dotnet run --project tests/PianoApp.Tests
    if ($LASTEXITCODE -ne 0) { throw 'Testy nie przeszły.' }

    dotnet build src/PianoApp.Android/PianoApp.Android.csproj -c Debug "-p:AndroidSdkDirectory=$AndroidSdk" "-p:JavaSdkDirectory=$JavaSdk"
    if ($LASTEXITCODE -ne 0) { throw 'Kompilacja nie powiodła się.' }

    New-Item -ItemType Directory -Path artifacts -Force | Out-Null
    Copy-Item -LiteralPath src/PianoApp.Android/bin/Debug/net10.0-android/pl.pianoapp.learn-Signed.apk -Destination artifacts/PianoApp.apk
    Write-Host "APK: $(Join-Path $PSScriptRoot 'artifacts/PianoApp.apk')"
}
finally {
    Pop-Location
}
