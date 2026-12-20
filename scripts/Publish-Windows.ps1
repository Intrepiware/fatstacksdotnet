#requires -Version 7.0
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    $output = Join-Path $PWD "artifacts/win-x64-$(Get-Date -Format yyyyMMdd-HHmmssfff)"
    dotnet publish src/FatStacks.Desktop/FatStacks.Desktop.csproj -c Release -r win-x64 --self-contained false -o $output
    if ($LASTEXITCODE) { throw 'Windows publish failed.' }

    # The test login script is for disposable development instances only.
    Remove-Item "$output/database/CreateTestMaintenanceLogin.sql"
    foreach ($path in 'FatStacks.Desktop.exe','Assets/Fluent/LICENSE','grate.sqlserver.dll','grate.core.dll',
                      'database/up','database/types','database/sprocs','database/permissions','database/afterMigration') {
        if (!(Test-Path "$output/$path")) { throw "Missing published file or directory $path" }
    }

    foreach ($script in Get-ChildItem database -Recurse -Filter '*.sql' -File) {
        if ($script.Name -eq 'CreateTestMaintenanceLogin.sql') { continue }
        $relative = [IO.Path]::GetRelativePath($PWD.Path, $script.FullName)
        if ((Get-FileHash $script.FullName).Hash -ne (Get-FileHash "$output/$relative").Hash) {
            throw "Published SQL differs from $relative"
        }
    }

    $licenses = New-Item -ItemType Directory "$output/licenses"
    Copy-Item docs/releases/Apache-2.0.txt $licenses
    Get-Content "$output/Assets/Fluent/LICENSE" | Select-Object -Skip 4 | Set-Content "$licenses/MIT.txt"
    $assets = Get-Content src/FatStacks.Desktop/obj/project.assets.json -Raw | ConvertFrom-Json -AsHashtable
    $deps = Get-Content "$output/FatStacks.Desktop.deps.json" -Raw | ConvertFrom-Json -AsHashtable
    foreach ($item in $deps.libraries.GetEnumerator()) {
        if ($item.Value.type -ne 'package') { continue }
        $dir = $assets.packageFolders.Keys | ForEach-Object { Join-Path $_ $item.Value.path } |
            Where-Object { Test-Path $_ } | Select-Object -First 1
        $metadata = ([xml](Get-Content "$dir/*.nuspec" -Raw)).package.metadata
        $name = $item.Key.Replace('/','-')
        $license = $metadata.license.InnerText
        if ($metadata.license.type -eq 'file') {
            Copy-Item "$dir/$license" "$licenses/$name.txt"
            $license = "$name.txt"
        } elseif ($license -notin 'MIT','Apache-2.0') {
            throw "Review license for $name"
        }
        Get-ChildItem $dir -File -Filter '*NOTICE*' | ForEach-Object {
            Copy-Item $_.FullName "$licenses/$name-$($_.Name)"
        }
        "$name | $license | $($metadata.authors) | $($metadata.copyright)" |
            Add-Content "$licenses/packages.txt"
    }
    Copy-Item docs/releases/phase-1.md $output
    Write-Output "Windows candidate at $output"
} finally {
    Pop-Location
}
