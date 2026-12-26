param(
    [ValidateSet('Installieren','Entfernen')][string]$Aktion = 'Installieren',
    [string]$Spielordner = '',
    [string]$Paket = ''
)
$ErrorActionPreference = 'Stop'
$AppId = '5458210'
$Url = 'https://download.packages.unity.com/com.unity.xr.openxr/-/com.unity.xr.openxr-1.16.1.tgz'
$Sha = '7758187377590612370d0bc7917801552a6271d2db77a2b3e439266590f06da5'
$Quelle = Join-Path $PSScriptRoot 'Dateien'
$de = (Get-Culture).TwoLetterISOLanguageName -eq 'de'
function T($d, $e) { if ($de) { $d } else { $e } }
function Ende($text) { Write-Host ''; Write-Host $text -ForegroundColor Red; exit 1 }

function Suche-Spiel {
    $steam = @()
    foreach ($k in 'HKCU:\Software\Valve\Steam','HKLM:\SOFTWARE\WOW6432Node\Valve\Steam') {
        try { $p = Get-ItemProperty $k -ErrorAction Stop; $steam += @($p.SteamPath, $p.InstallPath) } catch { }
    }
    $bib = @()
    foreach ($s in ($steam | Where-Object { $_ } | Select-Object -Unique)) {
        $bib += $s
        $vdf = Join-Path $s 'steamapps/libraryfolders.vdf'
        if (Test-Path -LiteralPath $vdf) {
            foreach ($m in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"')) { $bib += $m.Groups[1].Value.Replace('\\','\') }
        }
    }
    foreach ($b in ($bib | Select-Object -Unique)) {
        $acf = Join-Path $b "steamapps/appmanifest_$AppId.acf"
        if (Test-Path -LiteralPath $acf) {
            $m = [regex]::Match((Get-Content -LiteralPath $acf -Raw), '"installdir"\s+"([^"]+)"')
            if ($m.Success) {
                $o = Join-Path $b ('steamapps/common/' + $m.Groups[1].Value)
                if (Test-Path -LiteralPath (Join-Path $o 'Pyramid.exe')) { return $o }
            }
        }
    }
    return ''
}

# T3nT4ra, das Maskottchen von VRgamingworld, als Pixelbild in Konsolenfarben
function Zeige-T3nT4ra {
    $farbe = @{ '0' = 'Black'; '3' = 'DarkCyan'; 'b' = 'Cyan'; 'f' = 'White'; 'c' = 'Red' }
    $bild = @(
        '......0.....................00....',
        '.....0300.................0030....',
        '.....03030...............03330....',
        '.....0330300....0000....033033....',
        '.....03303300000bbbb00003303330...',
        '.....03300330000000000003300330...',
        '.....03330333033333333333003330...',
        '.....03300033333333333333000330...',
        '....0033003330000000000003303300..',
        '...00b030000033333333333300000bb0.',
        '..00bb0303300000000000000003300bb0',
        '..0bbb0033033fff33333333fff3030bbb',
        '.0bbb0003033fffff333333fffff3030bb',
        '0bbbb0303033ff00f333333f00ff3330bb',
        '0bbbb0303033ff00f333333f00ff3330bb',
        'bbbbb0003033ff00f330000f00ff3030bb',
        'bbbb003303033fff33030000fff33000b3',
        '0bbbbb0303300333003303030000030bbb',
        '300bbb0330000003333330333030000bbb',
        '003330003333333003333033333330003b',
        'bb30bbb03333333300000000333330bbbb',
        'b00bbbb00333333300cc0f03333300bbbb',
        'bbbbbb0bb003333330ccc00333300b0bbb',
        'bbbbbbbbbb00033333300033300bbbbbbb'
    )
    foreach ($z in $bild) {
        foreach ($m in [regex]::Matches($z, '(.)\1*')) {
            $l = '  ' * $m.Length
            $f = $farbe[$m.Value.Substring(0, 1)]
            if ($f) { Write-Host $l -NoNewline -BackgroundColor $f } else { Write-Host $l -NoNewline }
        }
        Write-Host ''
    }
    Write-Host ''
}

try {
    Zeige-T3nT4ra
    Write-Host '=== VRgamingworld ===' -ForegroundColor Yellow
    Write-Host 'How They Built the Pyramids VR Mod' -ForegroundColor Yellow
    Write-Host (T 'von Marcus Jegszent, https://vrgamingworld.de' 'by Marcus Jegszent, https://vrgamingworld.de')
    Write-Host ''
    if (-not $Spielordner) { $Spielordner = Suche-Spiel }
    if (-not $Spielordner) {
        Write-Host (T 'Das Spiel wurde nicht automatisch gefunden.' 'The game was not found automatically.')
        $Spielordner = (Read-Host (T 'Spielordner hier einfügen (Steam: Rechtsklick > Verwalten > Lokale Dateien durchsuchen)' 'Paste the game folder (Steam: right-click > Manage > Browse local files)')).Trim().Trim('"')
    }
    if (-not $Spielordner -or -not (Test-Path -LiteralPath (Join-Path $Spielordner 'Pyramid.exe'))) { Ende (T 'In diesem Ordner liegt keine Pyramid.exe.' 'There is no Pyramid.exe in this folder.') }
    if (Get-Process -Name 'Pyramid' -ErrorAction SilentlyContinue) { Ende (T 'Bitte zuerst das Spiel beenden.' 'Please close the game first.') }
    Write-Host ((T 'Spielordner: ' 'Game folder: ') + $Spielordner)

    $mod = Join-Path $Spielordner 'BepInEx/plugins/PyramidVR'
    $merker = Join-Path $mod 'bepinex-von-uns.txt'
    $native = Join-Path $Spielordner 'Pyramid_Data/Plugins/x86_64'
    $subs = Join-Path $Spielordner 'Pyramid_Data/UnitySubsystems/UnityOpenXR'

    if ($Aktion -eq 'Entfernen') {
        $unser = Test-Path -LiteralPath $merker
        foreach ($p in $mod, $subs, (Join-Path $native 'UnityOpenXR.dll'), (Join-Path $native 'openxr_loader.dll'), (Join-Path $Spielordner 'BepInEx/config/de.vrgamingworld.pyramidvr.cfg')) {
            if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Recurse -Force }
        }
        $eltern = Split-Path $subs
        if ((Test-Path -LiteralPath $eltern) -and -not (Get-ChildItem -LiteralPath $eltern -Force)) { Remove-Item -LiteralPath $eltern -Force }
        $plug = Join-Path $Spielordner 'BepInEx/plugins'
        $andere = (Test-Path -LiteralPath $plug) -and (Get-ChildItem -LiteralPath $plug -Force)
        if ($unser -and -not $andere) {
            foreach ($n in 'BepInEx','winhttp.dll','doorstop_config.ini','.doorstop_version') {
                $p = Join-Path $Spielordner $n
                if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Recurse -Force }
            }
        } else { Write-Host (T 'BepInEx bleibt, weil es schon da war oder andere Mods es brauchen.' 'BepInEx stays: it was there before or other mods use it.') }
        Write-Host (T 'Die VR-Mod ist entfernt. Spielstände wurden nicht angefasst.' 'The VR mod is removed. Your saves were not touched.') -ForegroundColor Green
        exit 0
    }

    # 1. Unitys OpenXR-Dateien direkt bei Unity holen und pruefen, bevor irgendetwas im Spielordner landet
    $tmp = Join-Path ([IO.Path]::GetTempPath()) ('pyramidvr-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tmp | Out-Null
    try {
        $tgz = Join-Path $tmp 'openxr.tgz'
        if ($Paket) { Copy-Item -LiteralPath $Paket -Destination $tgz }
        else {
            Write-Host (T 'Lade OpenXR von Unity (rund 40 MB) ...' 'Downloading OpenXR from Unity (about 40 MB) ...')
            [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
            $ProgressPreference = 'SilentlyContinue'
            Invoke-WebRequest -Uri $Url -OutFile $tgz -UseBasicParsing
        }
        if ((Get-FileHash -LiteralPath $tgz -Algorithm SHA256).Hash -ne $Sha) { throw (T 'Der Download ist beschädigt oder verändert. Es wurde nichts installiert.' 'The download is damaged or was changed. Nothing was installed.') }
        $a = 'package/Runtime/windows/x64/UnityOpenXR.dll'
        $b = 'package/RuntimeLoaders/windows/x64/openxr_loader.dll'
        $c = 'package/Runtime/UnitySubsystemsManifest.json'
        Push-Location -LiteralPath $tmp
        try { & tar -xzf 'openxr.tgz' $a $b $c } finally { Pop-Location }
        foreach ($f in $a, $b, $c) { if (-not (Test-Path -LiteralPath (Join-Path $tmp $f))) { throw (T 'Entpacken ist fehlgeschlagen. Es wurde nichts installiert.' 'Unpacking failed. Nothing was installed.') } }

        # 2. BepInEx nur, wenn noch keins da ist
        $neu = -not (Test-Path -LiteralPath (Join-Path $Spielordner 'BepInEx/core/BepInEx.dll'))
        $war = Test-Path -LiteralPath $merker
        if ($neu) {
            [IO.Directory]::CreateDirectory((Join-Path $Spielordner 'BepInEx/core')) | Out-Null
            Get-ChildItem -LiteralPath (Join-Path $Quelle 'BepInEx/core') -File | ForEach-Object { [IO.File]::Copy($_.FullName, (Join-Path $Spielordner ('BepInEx/core/' + $_.Name)), $true) }
            foreach ($n in 'winhttp.dll','doorstop_config.ini','.doorstop_version') { [IO.File]::Copy((Join-Path $Quelle $n), (Join-Path $Spielordner $n), $true) }
        } else { Write-Host (T 'BepInEx ist schon da und bleibt unverändert.' 'BepInEx is already there and stays unchanged.') }

        # 3. Mod und OpenXR
        foreach ($d in $mod, (Join-Path $mod 'licenses'), $native, $subs) { [IO.Directory]::CreateDirectory($d) | Out-Null }
        Get-ChildItem -LiteralPath (Join-Path $Quelle 'PyramidVR') -File | ForEach-Object { [IO.File]::Copy($_.FullName, (Join-Path $mod $_.Name), $true) }
        Get-ChildItem -LiteralPath (Join-Path $Quelle 'PyramidVR/licenses') -File | ForEach-Object { [IO.File]::Copy($_.FullName, (Join-Path $mod ('licenses/' + $_.Name)), $true) }
        if ($neu -or $war) { [IO.File]::WriteAllText($merker, 'BepInEx wurde mit dieser Mod installiert.') }
        [IO.File]::Copy((Join-Path $tmp $a), (Join-Path $native 'UnityOpenXR.dll'), $true)
        [IO.File]::Copy((Join-Path $tmp $b), (Join-Path $native 'openxr_loader.dll'), $true)
        [IO.File]::Copy((Join-Path $tmp $c), (Join-Path $subs 'UnitySubsystemsManifest.json'), $true)
    } finally { Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue }

    Write-Host ''
    Write-Host (T 'Fertig! Erst die Brille mit dem PC verbinden, dann das Spiel über Steam starten.' 'Done! Connect your headset to the PC first, then start the game from Steam.') -ForegroundColor Green
    Write-Host (T 'Mehr VR-Mods und Anleitungen: https://vrgamingworld.de' 'More VR mods and guides: https://vrgamingworld.de')
} catch {
    Ende ((T 'Fehler: ' 'Error: ') + $_.Exception.Message)
}
