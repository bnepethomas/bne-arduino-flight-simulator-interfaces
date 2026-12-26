# Rebuilds the 737 technical document, User Guide or Quick Reference.
#   .\build.ps1              technical document
#   .\build.ps1 user         User Guide
#   .\build.ps1 quickref     Quick Reference
# Steps 1 and 2 only apply to the technical document.
# 1. make_tables.py    writes the appendix tables from the ProSim configuration, wiring chart and splitter source
# 2. make_diagrams.py  writes the SVG diagrams
# 3. build_docs.py     (LibreOffice python) writes out\b737.odt and .pdf
# 4. copies them to "..\737 Technical Document.odt" and .pdf
#
# Needs python on the PATH and LibreOffice. The headless LibreOffice started here uses its own temporary
# profile and only that instance is stopped afterwards, so a LibreOffice that is already open is left alone.
param([ValidateSet('b737','user','quickref')][string]$Doc = 'b737')
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$lo = "C:\Program Files\LibreOffice\program"

if ($Doc -eq 'b737') {
    python "$here\make_tables.py";   if ($LASTEXITCODE) { throw "make_tables.py failed" }
    python "$here\make_diagrams.py"; if ($LASTEXITCODE) { throw "make_diagrams.py failed" }
}

if (netstat -ano | Select-String ":2002 .*LISTENING") { throw "Something is already listening on port 2002" }
$userProfile737 = ([Uri](Join-Path $env:TEMP "lo-737-docbuild")).AbsoluteUri
$soffice = Start-Process "$lo\soffice.exe" -PassThru -WindowStyle Hidden -ArgumentList `
    "-env:UserInstallation=$userProfile737", '--headless', '--invisible', '--norestore', '--accept=socket,host=localhost,port=2002;urp;'
try {
    $ok = $false
    for ($i = 0; $i -lt 90; $i++) { Start-Sleep 1; if (netstat -ano | Select-String ":2002 .*LISTENING") { $ok = $true; break } }
    if (-not $ok) { throw "soffice did not start listening" }
    $ErrorActionPreference = 'Continue'
    & "$lo\python.exe" "$here\build_docs.py" $Doc
} finally {
    # stop only the process tree started above
    $ids = @($soffice.Id)
    for ($i = 0; $i -lt $ids.Count; $i++) {
        $ids += @(Get-CimInstance Win32_Process -Filter "ParentProcessId=$($ids[$i])" | ForEach-Object { $_.ProcessId })
    }
    foreach ($id in $ids) { Stop-Process -Id $id -Force -ErrorAction SilentlyContinue }
}
$ErrorActionPreference = 'Stop'
$title = @{ b737 = '737 Technical Document'; user = '737 User Guide'; quickref = '737 Quick Reference' }[$Doc]
Copy-Item "$here\out\$Doc.odt" "$here\..\$title.odt" -Force
Copy-Item "$here\out\$Doc.pdf" "$here\..\$title.pdf" -Force
"Wrote $title.odt and .pdf"
