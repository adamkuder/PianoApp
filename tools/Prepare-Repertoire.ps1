# Normalize the public-domain piano scores listed in REPERTOIRE.md for linear practice.
# Input files are the original MuseTrainer MXL downloads, named by the IDs below.
param([Parameter(Mandatory)][string]$InputDirectory)
$ErrorActionPreference = 'Stop'
$output = Join-Path $PSScriptRoot '../src/PianoApp.Core/Scores/Repertoire'
New-Item -ItemType Directory -Force -Path $output | Out-Null
foreach ($id in 'minuet-g','elise-full','prelude-c','prelude-cm','chopin-em','chopin-nocturne','moonlight','gymnopedie') {
    $file = "$id.mxl"
    $path = Join-Path $output $file
    Copy-Item -LiteralPath (Join-Path $InputDirectory $file) -Destination $path
    if ($id -notin 'minuet-g','elise-full','prelude-c','prelude-cm') { continue }
    $zip = [IO.Compression.ZipFile]::Open($path, [IO.Compression.ZipArchiveMode]::Update)
    try {
        $entry = $zip.Entries | Where-Object { $_.FullName -notmatch 'META-INF' -and $_.FullName -match '\.(musicxml|xml)$' } | Select-Object -First 1
        $reader = [IO.StreamReader]::new($entry.Open())
        $score = [xml]::new()
        $score.XmlResolver = $null
        try { $score.LoadXml($reader.ReadToEnd()) } finally { $reader.Dispose() }
        $part = $score.SelectSingleNode('/score-partwise/part')
        $bars = @($part.SelectNodes('measure'))
        switch ($id) {
            'minuet-g' {
                if ($bars.Count -ne 32) { throw $id }
                $order = (1..16) + (1..16) + (17..32) + (17..32)
            }
            'elise-full' {
                if ($bars.Count -ne 106) { throw $id }
                # Bar 9 is a quarter note. The repeated pickup completes the 3/8 bar.
                $bars[8].SetAttribute('implicit', 'yes')
                $order = (1..9) + (1..8) + (10..24) + (11..23) + (25..106)
            }
            'prelude-c' {
                if ($bars.Count -ne 34) { throw $id }
                # BWV 846, Mutopia #5: restore bar 26 from the identical pattern in bar 30.
                $order = (1..25) + 29 + (26..34)
            }
            'prelude-cm' {
                if ($bars.Count -ne 38) { throw $id }
                # Suppress the invisible cue voices that duplicate the played chord in bar 34.
                $cues = $bars[33].SelectNodes('note[voice=3 or voice=4]')
                if ($cues.Count -ne 20) { throw 'Unexpected cue voices' }
                foreach ($cue in $cues) {
                    if ($cue.SelectSingleNode('chord')) {
                        [void]$cue.ParentNode.RemoveChild($cue)
                    } else {
                        $forward = $score.CreateElement('forward')
                        [void]$forward.AppendChild($cue.SelectSingleNode('duration').CloneNode($true))
                        [void]$cue.ParentNode.ReplaceChild($forward, $cue)
                    }
                }
                $order = 1..38
            }
        }
        foreach ($bar in $bars) { [void]$part.RemoveChild($bar) }
        $number = 0
        foreach ($index in $order) {
            $bar = $bars[$index - 1].CloneNode($true)
            $number++
            $bar.SetAttribute('number', $number.ToString())
            foreach ($mark in $bar.SelectNodes('barline[repeat or ending]')) { [void]$bar.RemoveChild($mark) }
            [void]$part.AppendChild($bar)
        }
        $stream = $entry.Open()
        try {
            $stream.SetLength(0)
            $score.Save($stream)
        } finally { $stream.Dispose() }
    } finally { $zip.Dispose() }
}
