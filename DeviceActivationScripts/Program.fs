// For more information see https://aka.ms/fsharp-console-apps
open System
open System.IO
open FSharp.Data

[<Literal>]
let DeviceDataSource = __SOURCE_DIRECTORY__ + "/data/devices_gomedia.csv"

let NewLine = "\r\n" // Windows
// let NewLine = "\n"     // Mac
let PathSeparator = "/" // Use forward slash for cross-platform compatibility
let PlayerSubFolder = "doohly-player-desktop/player"

// Download link for Doohly Player - either "https://dooh.ly/windows/download" or direct link to a specific version in S3
let downloadLink: string = "https://doohly-production-static.s3.ap-southeast-2.amazonaws.com/installers/windows/5.9.9/x64/doohly-player-v5.9.9_installer.exe"

[<EntryPoint>]
let main _ =
    printfn "Building device activation scripts..."
    
    let csv = CsvFile.Load(DeviceDataSource, hasHeaders = true).Cache()
    
    let outputDir = Path.Combine(__SOURCE_DIRECTORY__, "scripts")
    if not (Directory.Exists(outputDir)) then
        Directory.CreateDirectory(outputDir) |> ignore

    csv.Rows
    |> Seq.iter (fun row ->
        let deviceId = row.["device_id"]
        let variantId = row.["variant_id"]
        let deviceFilename = row.["device_name"]
        let deviceName = row.["device_name_original"]

        let scriptLines = [
            "# Command Line parameters"
            "param("
            "    [Alias(\"d\")]"
            "    [switch]$download"
            ")"
            $"$playerPath = \"$env:APPDATA/%s{PlayerSubFolder}\""
            "$registrationPath = \"$playerPath/registration\""
            ""
            "# Check the player directory exists, if not create it."
            "if (-not (Test-Path $playerPath)) {"
            "    New-Item -ItemType Directory -Path $playerPath -Force | Out-Null"
            "}"
            ""
            ""
            "# Terminate Doohly Player if running"
            "$processName = \"Doohly Player\""
            "$runningProcesses = Get-Process -Name $processName -ErrorAction SilentlyContinue"
            ""
            "if ($runningProcesses) {"
            "    Write-Output \"Doohly Player is running. Waiting 20 seconds before termination...\""
            "    Start-Sleep -Seconds 20"
            "    Write-Output \"Terminating Doohly Player processes...\""
            "    $runningProcesses | Stop-Process -Force"
            "    Start-Sleep -Seconds 2"
            "    Write-Output \"Doohly Player terminated\""
            "}"
            ""
            "# Proceed with device registration"
            $"$deviceName = \"%s{deviceName}\""
            $"$deviceId = \"%s{deviceId}\""
            $"$variantId = \"%s{variantId}\""
            ""
            "Write-Output \"Registering Device: $deviceName\""
            ""
            "$variantId | Out-File -FilePath \"$playerPath/id.token\" -Encoding utf8"
            ""
            "if (-not (Test-Path $registrationPath)) {"
            "    New-Item -ItemType Directory -Path $registrationPath -Force | Out-Null"
            "}"
            "$registrationJson = @{"
            "    \"verificationCode\" = \"####\""
            "    \"registered\" = $true"
            "    \"preregistered\" = $true"
            "    \"doohlyId\" = \"$deviceId\""
            "    \"name\" = \"$deviceName\""
            "} | ConvertTo-Json -Depth 10 -Compress"
            "$registrationJson | Out-File -FilePath \"$registrationPath/cache.json\" -Encoding utf8"
            ""
            "Write-Output \"Device registration established in: $playerPath\""
            ""
            "# Download Doohly Player if requested"
            "if ($download) {"
            "    Write-Output \"Downloading Doohly Player...\""
            "    $installerPath = \"$env:TEMP\\DoohlyPlayerSetup.exe\""
            $"    $downloadLink = \"%s{downloadLink}\""
            "    # Set a browser-like User-Agent to avoid bot detection"
            "    $headers = @{"
            "        \"User-Agent\" = \"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36\""
            "    }"
            ""
            "    try {"
            "        Invoke-WebRequest -Uri $downloadLink -Headers $headers -Method Get -OutFile $installerPath -UseBasicParsing"
            "        Write-Output \"Download complete: $installerPath\""
            ""
            "        # Step 3: Run the installer and wait for completion"
            "        Write-Output \"Running Doohly Player installer...\""
            "        $process = Start-Process -FilePath $installerPath -ArgumentList \"/S\" -Wait -PassThru"
            ""
            "        if ($process.ExitCode -eq 0) {"
            "            Write-Output \"Installation completed successfully\""
            "        } else {"
            "            Write-Warning \"Installation completed with exit code: $($process.ExitCode)\""
            "        }"
            ""
            "        # Clean up installer"
            "        Remove-Item -Path $installerPath -Force -ErrorAction SilentlyContinue"
            "    }"
            "    catch {"
            "        Write-Error \"Failed to download or install Doohly Player: $_\""
            "        exit 1"
            "    }"
            "}"
            ""
        ]
        let scriptContent = (String.concat NewLine scriptLines) + NewLine + NewLine
        let filePath = Path.Combine(outputDir, $"%s{deviceFilename}.ps1")

        File.WriteAllText(filePath, scriptContent)
        printfn $"Created script for %s{deviceName}"
        )
    
    0