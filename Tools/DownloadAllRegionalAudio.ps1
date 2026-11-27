# Tools/DownloadAllRegionalAudio.ps1
# Synthesizes all missing audio cues for Kannada, Hindi, Tamil, and Telugu using Google TTS

param()

$root = "Assets/Resources/Narration"
$lessonRoot = "Assets/Resources/Lesson"

$langConfigs = @(
    @{ code = "kn_kannada"; tl = "kn"; json = "$lessonRoot/Lesson-kn_kannada.json" },
    @{ code = "hi_hindi";   tl = "hi"; json = "$lessonRoot/Lesson-hi_hindi.json" },
    @{ code = "ta_tamil";   tl = "ta"; json = "$lessonRoot/Lesson-ta_tamil.json" },
    @{ code = "te_telugu";  tl = "te"; json = "$lessonRoot/Lesson-te_telugu.json" }
)

$metaTemplate = @"
fileFormatVersion: 2
guid: {GUID}
AudioImporter:
  externalObjects: {}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 1
    conversionMode: 0
    preloadAudioData: 0
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"@

$totalDownloaded = 0

foreach ($cfg in $langConfigs) {
    $code = $cfg.code
    $tl   = $cfg.tl
    $jsonPath = $cfg.json
    $dir  = "$root/$code"

    if (-not (Test-Path $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }

    $lesson = Get-Content $jsonPath -Raw -Encoding UTF8 | ConvertFrom-Json
    Write-Host "Checking $code ($tl)..." -ForegroundColor Cyan

    $cues = @()
    foreach ($s in $lesson.steps) {
        foreach ($c in $s.cues) {
            $cues += $c
        }
    }

    $downloadedThisLang = 0
    for ($i = 0; $i -lt $cues.Count; $i++) {
        $c = $cues[$i]
        $clipName = [System.IO.Path]::GetFileName($c.clip)
        $mp3Path  = "$dir/$clipName.mp3"
        $metaPath = "$dir/$clipName.mp3.meta"

        if (-not (Test-Path $mp3Path) -or ((Get-Item $mp3Path).Length -eq 0)) {
            $text = $c.text
            if ([string]::IsNullOrWhiteSpace($text)) {
                $text = $c.generic
            }
            if ([string]::IsNullOrWhiteSpace($text)) {
                continue
            }

            # Encode query for TTS
            $encoded = [System.Uri]::EscapeDataString($text)
            $url = "https://translate.google.com/translate_tts?ie=UTF-8&q=$encoded&tl=$tl&client=tw-ob"

            try {
                Invoke-WebRequest -Uri $url -UserAgent "Mozilla/5.0 (Windows NT 10.0; Win64; x64)" -OutFile $mp3Path -TimeoutSec 10
                
                # Write .meta if missing
                if (-not (Test-Path $metaPath)) {
                    $guid = [System.Guid]::NewGuid().ToString("N")
                    $metaContent = $metaTemplate.Replace("{GUID}", $guid)
                    [System.IO.File]::WriteAllText((Resolve-Path $mp3Path).Path + ".meta", $metaContent, [System.Text.Encoding]::UTF8)
                }
                $downloadedThisLang++
                $totalDownloaded++
                Start-Sleep -Milliseconds 60
            } catch {
                Write-Warning "Failed to download $clipName ($($c.id)): $_"
            }
        }
    }
    Write-Host "  $code : Downloaded $downloadedThisLang missing cues." -ForegroundColor Green
}

Write-Host "Done! Total synthesized audio files: $totalDownloaded" -ForegroundColor Yellow
