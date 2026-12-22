$ErrorActionPreference = "Stop"
$a = "launcher/ArpgLauncher.App/App.xaml.cs"
(Get-Content $a -Raw).Replace("https://github.com/LuizFelipe99/arpg_project/releases/latest/download/manifest.json", "http://127.0.0.1:8765/manifest.json") | Set-Content $a
$common = @("-c","Release","-r","win-x64","--self-contained","true","-p:PublishSingleFile=true","-p:IncludeNativeLibrariesForSelfExtract=true","-p:EnableCompressionInSingleFile=true","-p:DebugType=none")
dotnet publish launcher/ArpgLauncher.App @common -o l1 | Select-Object -Last 1
dotnet publish launcher/ArpgLauncher.App @common -p:Version=1.0.1 -o l2 | Select-Object -Last 1
"Itens de build e progressão de equipamento`nBarra de vida dos amigos no co-op`nContratos da semana, Marcas do Caçador e a Caçadora" | Set-Content notas.txt -Encoding utf8NoBOM
function Publicar($v, $l, $lv) { python tools/release/create_release.py --game jogo --launcher $l --launcher-version $lv --version $v --notes notas.txt --base-url http://127.0.0.1:8765 --output web; if ($LASTEXITCODE) { throw "py" } }
Publicar "0.1.1" "l1/ArpgLauncher.exe" "1.0.0"
Start-Process python -ArgumentList "-m http.server 8765 --bind 127.0.0.1 -d web" -WindowStyle Hidden
Start-Sleep 2
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, UIAutomationClient, UIAutomationTypes
function Foto($n) {
  $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $i = New-Object System.Drawing.Bitmap $b.Width, $b.Height
  $g = [System.Drawing.Graphics]::FromImage($i); $g.CopyFromScreen(0,0,0,0,$i.Size); $i.Save("$PWD/$n.jpg", [System.Drawing.Imaging.ImageFormat]::Jpeg)
  Write-Host "FOTO-$n"; $t = [Convert]::ToBase64String([IO.File]::ReadAllBytes("$PWD/$n.jpg")); for ($k=0; $k -lt $t.Length; $k+=4000) { Write-Host ("F:$n" + ":" + $t.Substring($k, [Math]::Min(4000, $t.Length-$k))) }
}
function Janela { $r=[System.Windows.Automation.AutomationElement]::RootElement; $r.FindFirst("Children", (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, "ARPG Base"))) }
function Textos { (Janela).FindAll("Descendants", [System.Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name } | Where-Object { $_ } }
New-Item -ItemType Directory pasta | Out-Null; Copy-Item l1/ArpgLauncher.exe pasta/
Start-Process "$PWD/pasta/ArpgLauncher.exe"; Start-Sleep 25
Write-Host "TEXTOS1: $((Textos) -join ' | ')"; Foto "instalado"
Add-Content "jogo/ARPG Base.pck" "x" -NoNewline
Publicar "0.1.2" "l2/ArpgLauncher.exe" "1.0.1"
$botao = (Janela).FindFirst("Descendants", (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)))
$todos = (Janela).FindAll("Descendants", (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, "JOGAR")))
foreach ($e in $todos) { try { $e.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); Write-Host "CLIQUE1" ; break } catch {} }
Start-Sleep 25
Write-Host "LAUNCHERS: $((Get-Process ArpgLauncher -ErrorAction SilentlyContinue | ForEach-Object { $_.MainModule.FileVersionInfo.ProductVersion }) -join ',') ARQUIVOS: $((Get-ChildItem pasta).Name -join ',')"
Write-Host "TEXTOS2: $((Textos) -join ' | ')"
$todos = (Janela).FindAll("Descendants", (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, "JOGAR")))
foreach ($e in $todos) { try { $e.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); Write-Host "CLIQUE2"; break } catch {} }
Start-Sleep 20
Write-Host "PROCESSOS: $((Get-Process | Where-Object { $_.Name -match 'ARPG|Arpg' }).Name -join ',')"
Foto "jogo"
Get-ChildItem "$env:APPDATA/Godot/app_userdata/ARPG Base" -Recurse -Filter *.log | ForEach-Object { Get-Content $_.FullName | Select-Object -First 15 }
