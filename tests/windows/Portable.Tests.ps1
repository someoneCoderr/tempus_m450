# Windows PowerShell 5.1 oder pwsh, Windows x64, .NET 10 SDK
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$work = Join-Path ([IO.Path]::GetTempPath()) ('Tempus-Windows-' + [guid]::NewGuid().ToString('N'))
$programm = Join-Path $work 'Programm'
$exe = Join-Path $programm 'Tempus.exe'
$daten = Join-Path $work 'Daten'
$demo = Join-Path $work 'Demodaten\tempus.sqlite3'

function Invoke-TempusStart([int]$port, [string]$password, [string]$newPassword) {
    $info = [Diagnostics.ProcessStartInfo]::new($env:ComSpec, "/d /c Start-Tempus.cmd --NoBrowser true --Port $port")
    $info.WorkingDirectory = $work
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardInput = $true
    $info.EnvironmentVariables.Remove('FreigabeUrl')
    $info.EnvironmentVariables.Remove('TEMPUS_PFX_PASSWORT')
    $launcher = [Diagnostics.Process]::Start($info)
    $handler = [Net.Http.HttpClientHandler]::new()
    $handler.UseProxy = $false
    $http = [Net.Http.HttpClient]::new($handler)
    $http.Timeout = [TimeSpan]::FromSeconds(15)
    try {
        $launcher.StandardInput.Close()
        $clock = [Diagnostics.Stopwatch]::StartNew()
        do {
            $read = $launcher.StandardOutput.ReadLineAsync()
            if (-not $read.Wait(30000) -or $null -eq $read.Result -or $clock.Elapsed.TotalSeconds -gt 30) {
                throw 'Keine lokale Adresse vom Starter erhalten.'
            }
            $line = $read.Result
        } until ($line -match '^http://127\.0\.0\.1:\d+/?$')
        $http.BaseAddress = [Uri]$line
        $bound = $http.BaseAddress.Port
        if ($port -ne 0 -and $bound -ne $port) { throw 'Falscher Port.' }
        $endpoints = [Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners()
        $local = @($endpoints | Where-Object { $_.Port -eq $bound })
        if ($local.Count -ne 1 -or $local[0].Address.ToString() -ne '127.0.0.1') { throw 'Bindung nicht exklusiv lokal.' }
        if (-not (Test-Path -LiteralPath (Join-Path $daten 'tempus.sqlite3'))) { throw 'Arbeitskopie fehlt.' }
        if ($http.GetStringAsync('/').GetAwaiter().GetResult() -notmatch 'Tempus') { throw 'Startseite fehlt.' }

        $http.DefaultRequestHeaders.Add('X-Tempus','1')
        $json = @{ login='nora'; password=$password } | ConvertTo-Json
        $body = [Net.Http.StringContent]::new($json, [Text.Encoding]::UTF8, 'application/json')
        $response = $http.PostAsync('/api/login', $body).GetAwaiter().GetResult()
        if ([int]$response.StatusCode -ne 204) { throw 'Anmeldung fehlgeschlagen.' }
        $state = $http.GetStringAsync('/api/state?month=2026-10').GetAwaiter().GetResult() | ConvertFrom-Json
        if ($state.person.login -ne 'nora' -or $state.entries.Count -ne 22) { throw 'Oktober 2026 weicht ab.' }
        if ($newPassword) {
            $json = @{ old=$password; newPassword=$newPassword } | ConvertTo-Json
            $body = [Net.Http.StringContent]::new($json, [Text.Encoding]::UTF8, 'application/json')
            $response = $http.PostAsync('/api/password', $body).GetAwaiter().GetResult()
            if ([int]$response.StatusCode -ne 204) { throw 'Testaenderung fehlgeschlagen.' }
        }
        Write-Output "OK Port $port -> $line, Startseite, Anmeldung, 22 Oktoberbuchungen"
    }
    finally {
        $http.Dispose()
        if (-not $launcher.HasExited) { $launcher.Kill() }
        $launcher.WaitForExit()
        $launcher.Dispose()
        foreach ($app in (Get-Process -Name Tempus -ErrorAction SilentlyContinue)) {
            if ($app.Path -eq $exe) {
                $app.Kill()
                $app.WaitForExit()
                $app.Dispose()
            }
        }
    }
}

New-Item -ItemType Directory -Path $work | Out-Null
try {
    # Eigener Publish-Baum ohne lokale Build-Ausgaben oder Arbeitsdaten.
    foreach ($project in @('Tempus.Web', 'Tempus.Core')) {
        $dest = Join-Path $work $project
        New-Item -ItemType Directory -Path $dest | Out-Null
        Get-ChildItem -LiteralPath (Join-Path $repo $project) -File |
            Where-Object { $_.Extension -in '.cs','.csproj' } | Copy-Item -Destination $dest
    }
    Copy-Item -LiteralPath (Join-Path $repo 'Tempus.Web\wwwroot') -Destination (Join-Path $work 'Tempus.Web') -Recurse
    dotnet publish (Join-Path $work 'Tempus.Web\Tempus.Web.csproj') -c Release -r win-x64 --self-contained true -o $programm
    if ($LASTEXITCODE -ne 0) { throw 'Windows-Publish fehlgeschlagen.' }
    foreach ($name in 'Tempus.exe','coreclr.dll','hostfxr.dll','wwwroot\index.html') {
        if (-not (Test-Path -LiteralPath (Join-Path $programm $name))) { throw "Fehlt im Paket: $name" }
    }
    Copy-Item -LiteralPath (Join-Path $repo 'Verteilung\Start-Tempus.cmd') -Destination $work
    New-Item -ItemType Directory -Path (Split-Path -Parent $demo) | Out-Null
    Copy-Item -LiteralPath (Join-Path $repo 'Demodaten\tempus.sqlite3') -Destination $demo
    $hash = (Get-FileHash -LiteralPath $demo).Hash
    $readme = Get-Content -LiteralPath (Join-Path $repo 'README.md') -Raw -Encoding UTF8
    if ($readme -notmatch 'Demopasswort: \*\*(.+?)\*\*') { throw 'Demoangabe in README.md fehlt.' }
    $start = $Matches[1]
    $changed = [guid]::NewGuid().ToString('N')

    Invoke-TempusStart 0 $start $changed
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    try {
        $listener.Start()
        $fixedPort = $listener.LocalEndpoint.Port
    } finally { $listener.Stop() }
    Invoke-TempusStart $fixedPort $changed
    Rename-Item -LiteralPath $daten -NewName 'Daten-vor-Reset'
    Invoke-TempusStart 0 $start
    if ((Get-FileHash -LiteralPath $demo).Hash -ne $hash) { throw 'Demodatei wurde veraendert.' }
    Write-Output 'OK Erststart, Neustart mit geaendertem Zugang, Reset und unveraenderte Demo.'
}
finally {
    if ((Resolve-Path -LiteralPath $work).Path -ne [IO.Path]::GetFullPath($work)) { throw 'Unerwarteter Testpfad.' }
    Remove-Item -LiteralPath $work -Force -Recurse
}
