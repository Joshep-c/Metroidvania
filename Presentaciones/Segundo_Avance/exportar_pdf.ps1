param([string]$Folder = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$pptx = Join-Path $Folder 'Mossy_Cavern_Segundo_Avance.pptx'
$pdf = Join-Path $Folder 'Mossy_Cavern_Segundo_Avance.pdf'
$preview = Join-Path $Folder 'previsualizaciones'
New-Item -ItemType Directory -Force -Path $preview | Out-Null
$alreadyRunning = @(Get-Process POWERPNT -ErrorAction SilentlyContinue).Count -gt 0
$app = $null
$deck = $null
$oldAlerts = $null
try {
    $app = New-Object -ComObject PowerPoint.Application
    $oldAlerts = $app.DisplayAlerts
    $app.DisplayAlerts = 1
    $deck = $app.Presentations.Open($pptx, -1, 0, 0)
    $count = $deck.Slides.Count
    $overflow = [System.Collections.Generic.List[object]]::new()
    foreach ($slide in $deck.Slides) {
        foreach ($shape in $slide.Shapes) {
            if ($shape.HasTextFrame -eq -1 -and $shape.TextFrame.HasText -eq -1) {
                $range = $shape.TextFrame2.TextRange
                $available = $shape.Height - $shape.TextFrame2.MarginTop - $shape.TextFrame2.MarginBottom
                if ($range.BoundHeight -gt ($available + 2)) {
                    $overflow.Add([pscustomobject]@{
                        Slide=$slide.SlideIndex; Text=$range.Text; BoundHeight=$range.BoundHeight; AvailableHeight=$available
                    })
                }
            }
        }
    }
    [pscustomobject]@{Slides=$count; TextOverflowCount=$overflow.Count; TextOverflow=$overflow.ToArray()} |
        ConvertTo-Json -Depth 5 | Set-Content (Join-Path $Folder 'revision_texto.json') -Encoding UTF8
    $deck.SaveAs($pdf, 32)
    $deck.Export($preview, 'PNG', 1920, 1080)
    [pscustomobject]@{Slides=$count; PDF=$pdf; PDFBytes=(Get-Item $pdf).Length; PreviewFolder=$preview; TextOverflowCount=$overflow.Count} | ConvertTo-Json
}
finally {
    if ($null -ne $deck) { $deck.Close(); [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($deck) }
    if ($null -ne $app) {
        if ($null -ne $oldAlerts) { $app.DisplayAlerts = $oldAlerts }
        if (-not $alreadyRunning) { $app.Quit() }
        [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($app)
    }
    [GC]::Collect()
    [GC]::WaitForPendingFinalizers()
}
