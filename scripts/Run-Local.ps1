[CmdletBinding()]
param(
    [string]$Model = 'qwen2.5-coder:7b',
    [int]$Attempts = 3,
    [int]$Neurons = 1000,
    [string]$Report = 'results/ollama-run.json'
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
# Keep cloud credentials out of the local child process; restore this shell afterwards.
$anamKey = $env:ANAM_LLM_API_KEY
$openAiKey = $env:OPENAI_API_KEY
try {
    $env:ANAM_LLM_API_KEY = $null
    $env:OPENAI_API_KEY = $null
    Invoke-RestMethod 'http://127.0.0.1:11434/api/version' -TimeoutSec 5 | Out-Null
    Push-Location $repo
    try {
        dotnet run --project src/Anam.Cli -- --experiment 2 --provider llm --endpoint http://127.0.0.1:11434/v1/chat/completions --model $Model --attempts $Attempts --neurons $Neurons --report $Report
        $runExitCode = $LASTEXITCODE
    } finally { Pop-Location }
} finally {
    $env:ANAM_LLM_API_KEY = $anamKey
    $env:OPENAI_API_KEY = $openAiKey
}
exit $runExitCode
