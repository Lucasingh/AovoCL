# 把本仓库的网站文件同步到官网仓库 Lucasingh/Lucasingh.github.io
# 用法：powershell -ExecutionPolicy Bypass -File scripts\publish-site.ps1 -Message "docs: 更新下载页"
param([string]$Message = "docs: 同步官网")

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$tmp = Join-Path $env:TEMP "aovo-site-publish"

if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
git clone --depth 1 https://github.com/Lucasingh/Lucasingh.github.io.git $tmp
if ($LASTEXITCODE -ne 0) { throw "克隆官网仓库失败" }

robocopy "$root\web" "$tmp\web" /MIR /XD dist cache .temp node_modules /NFL /NDL /NJH /NJS /NP | Out-Null
robocopy "$root\.github" "$tmp\.github" /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
Copy-Item "$root\index.md" "$tmp\index.md" -Force
Copy-Item "$root\.gitignore" "$tmp\.gitignore" -Force

Push-Location $tmp
try {
    git add -A
    $changes = git status --porcelain
    if (-not $changes) {
        Write-Host "官网无变更，跳过提交。"
        return
    }
    git commit -q -m $Message
    git push origin main
    Write-Host "官网已推送：$Message"
}
finally {
    Pop-Location
}
