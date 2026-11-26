param(
  [string]$ExePath = '',
  [string]$AppSettingsPath = '',
  [string]$ConnectionString = ''
)

# Smoke test de flujo real (UI Automation).
# Requiere una sesión interactiva de Windows y el binario publicado con conexión a SQL.
# Ejecutar: powershell.exe -STA -NoProfile -ExecutionPolicy Bypass -File tools\UI-Flow-Test.ps1

$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Data

Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class W32 {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
}
"@

$repo = Resolve-Path (Join-Path $PSScriptRoot '..')
if (-not $ExePath) { $ExePath = Join-Path $repo 'publish\Cuadre.Wpf.exe' }
if (-not $AppSettingsPath) { $AppSettingsPath = Join-Path $repo 'publish\appsettings.json' }

if (-not (Test-Path $ExePath)) {
  throw "No existe '$ExePath'. Ejecute: dotnet publish src\Cuadre.Wpf\Cuadre.Wpf.csproj -c Release -o publish"
}
$exe = (Resolve-Path $ExePath).Path

if (-not $ConnectionString) { $ConnectionString = $env:CUADRE_EASYPOS_CONN }
if (-not $ConnectionString) { $ConnectionString = $env:CUADRE_CONN }
if (-not $ConnectionString) {
  if (-not (Test-Path $AppSettingsPath)) {
    throw "No hay conexión: pase -ConnectionString, defina CUADRE_EASYPOS_CONN o cree '$AppSettingsPath'."
  }
  $cfg = Get-Content $AppSettingsPath -Raw | ConvertFrom-Json
  $ConnectionString = $cfg.EasyPos.ConnectionString
}

function Fail([string]$msg) { throw "FALLO: $msg" }
function Ok([string]$msg) { Write-Output "OK: $msg" }

function Escape-SendKeys([string]$text) {
  $sb = New-Object System.Text.StringBuilder
  foreach ($ch in $text.ToCharArray()) {
    switch -CaseSensitive ([string]$ch) {
      '+' { [void]$sb.Append('{+}') }
      '^' { [void]$sb.Append('{^}') }
      '%' { [void]$sb.Append('{%}') }
      '~' { [void]$sb.Append('{~}') }
      '(' { [void]$sb.Append('{(}') }
      ')' { [void]$sb.Append('{)}') }
      '{' { [void]$sb.Append('{{}') }
      '}' { [void]$sb.Append('{}}') }
      '[' { [void]$sb.Append('{[}') }
      ']' { [void]$sb.Append('{]}') }
      default { [void]$sb.Append($ch) }
    }
  }
  return $sb.ToString()
}

function Send-Literal([string]$text) {
  [System.Windows.Forms.SendKeys]::SendWait((Escape-SendKeys $text))
}

function Get-ProcessWindows([int]$processId) {
  $cond = New-Object System.Windows.Automation.PropertyCondition(
    [System.Windows.Automation.AutomationElement]::ProcessIdProperty, $processId)
  return [System.Windows.Automation.AutomationElement]::RootElement.FindAll(
    [System.Windows.Automation.TreeScope]::Children, $cond)
}

function Wait-Window([int]$processId, [string]$titlePart, [int]$timeoutSec) {
  $deadline = (Get-Date).AddSeconds($timeoutSec)
  while ((Get-Date) -lt $deadline) {
    foreach ($w in Get-ProcessWindows $processId) {
      if ($w.Current.ControlType -eq [System.Windows.Automation.ControlType]::Window -and
          $w.Current.Name -like "*$titlePart*") {
        return $w
      }
    }
    Start-Sleep -Milliseconds 250
  }
  return $null
}

function Find-ByName($root, [string]$name) {
  $cond = New-Object System.Windows.Automation.PropertyCondition(
    [System.Windows.Automation.AutomationElement]::NameProperty, $name)
  return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
}

function Find-Edit($root, [int]$index) {
  $cond = New-Object System.Windows.Automation.PropertyCondition(
    [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
    [System.Windows.Automation.ControlType]::Edit)
  $items = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $cond)
  if ($items.Count -le $index) { return $null }
  return $items[$index]
}

function Invoke-Button($root, [string]$name) {
  $el = Find-ByName $root $name
  if ($null -eq $el) { Fail "no se encontró el botón '$name'" }
  $pattern = $el.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
  $pattern.Invoke()
}

function Set-EditValue($root, [int]$index, [string]$value, [string]$label) {
  $el = Find-Edit $root $index
  if ($null -eq $el) { Fail "no se encontró el campo '$label'" }
  $pattern = $el.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
  $pattern.SetValue($value)
}

function Get-EditText($root, [int]$index) {
  $el = Find-Edit $root $index
  if ($null -eq $el) { return '<sin campo>' }
  $pattern = $el.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
  return $pattern.Current.Value
}

function Get-NextText($root, [string]$label) {
  $el = Find-ByName $root $label
  if ($null -eq $el) { return $null }
  $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
  $node = $walker.GetNextSibling($el)
  if ($null -eq $node) { return $null }
  return $node.Current.Name
}

function Assert-NoErrorDialog([int]$processId, [string]$step) {
  foreach ($w in Get-ProcessWindows $processId) {
    if ($w.Current.ClassName -eq '#32770') {
      $cond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
        [System.Windows.Automation.ControlType]::Text)
      $texts = $w.FindAll([System.Windows.Automation.TreeScope]::Descendants, $cond)
      $partes = @()
      foreach ($t in $texts) { $partes += $t.Current.Name }
      Fail "ventana de error durante '$step': $($partes -join ' | ')"
    }
  }
  Ok "sin diálogos de error en '$step'"
}

function Assert-Alive($proc, [string]$step) {
  if ($proc.HasExited) { Fail "la aplicación se cerró durante '$step' (código $($proc.ExitCode))" }
}

$cn = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
$cn.Open()

$cmd = $cn.CreateCommand()
$cmd.CommandText = @"
SELECT TOP 1 USU_NOMBRE, USU_CLAVE, IDGRUPOUSUARIO
FROM dbo.USUARIOS
WHERE USU_CLAVE IS NOT NULL AND LEN(USU_CLAVE) > 0
ORDER BY CASE WHEN IDGRUPOUSUARIO IN (1,8) THEN 0 ELSE 1 END, IDUSUARIO
"@
$rd = $cmd.ExecuteReader()
if (-not $rd.Read()) { $rd.Close(); $cn.Close(); Fail "no hay usuarios con clave en dbo.USUARIOS" }
$usuario = $rd.GetString(0)
$clave = $rd.GetString(1)
$idGrupo = $rd.GetInt32(2)
$esSupervisor = $idGrupo -in 1, 8
$rd.Close()

$cmd2 = $cn.CreateCommand()
$cmd2.CommandText = "SELECT TOP 1 CAJA, CAST(FECHA AS DATE) FROM dbo.TICKET WHERE CAJA IS NOT NULL ORDER BY FECHA DESC"
$rd2 = $cmd2.ExecuteReader()
if (-not $rd2.Read()) { $rd2.Close(); $cn.Close(); Fail "no hay tickets en dbo.TICKET" }
$cajaPrueba = $rd2.GetValue(0).ToString()
$fechaPrueba = $rd2.GetDateTime(1).ToString('dd/MM/yyyy')
$rd2.Close()
$cn.Close()

Ok "credenciales y datos obtenidos de SQL (usuario supervisor: $esSupervisor; caja: $cajaPrueba; fecha: $fechaPrueba)"

$logPath = Join-Path $env:LOCALAPPDATA 'PuntoAparte\Cuadre\error.log'
$logAntes = if (Test-Path $logPath) { (Get-Item $logPath).Length } else { 0 }

$proc = Start-Process -FilePath $exe -PassThru

try {
  $login = Wait-Window $proc.Id 'Inicio de sesión' 40
  if ($null -eq $login) { Fail "no apareció la ventana de inicio de sesión" }
  Ok "ventana de login abierta"

  [void][W32]::SetForegroundWindow([IntPtr]$login.Current.NativeWindowHandle)
  Start-Sleep -Milliseconds 400
  $login.SetFocus()
  Start-Sleep -Milliseconds 200

  $loginEdits = @(Find-Edit $login 0)
  if ($null -eq $loginEdits[0]) { Fail "no se encontró el campo Usuario" }
  $loginEdits[0].SetFocus()
  Start-Sleep -Milliseconds 150
  Send-Literal $usuario
  [System.Windows.Forms.SendKeys]::SendWait('{TAB}')
  Start-Sleep -Milliseconds 150
  Send-Literal $clave
  [System.Windows.Forms.SendKeys]::SendWait('{ENTER}')

  $main = Wait-Window $proc.Id 'Cuadre de Caja' 25
  if ($null -eq $main) {
    Assert-NoErrorDialog $proc.Id 'login'
    Fail "el login no abrió la ventana principal"
  }
  Assert-Alive $proc 'login'
  Ok "login correcto y ventana principal abierta"

  if ($null -eq (Find-ByName $main 'Abrir sesión')) { Fail "no se abrió la vista 'Apertura y movimientos'" }
  Ok "vista 1 (Apertura y movimientos) abierta"

  Invoke-Button $main '2. Cuadre individual'
  Start-Sleep -Milliseconds 800
  Assert-NoErrorDialog $proc.Id 'vista Cuadre individual'
  if ($null -eq (Find-ByName $main 'Cargar ventas')) { Fail "no se abrió la vista 'Cuadre individual'" }
  Ok "vista 2 (Cuadre individual) abierta"

  Set-EditValue $main 0 $cajaPrueba 'Caja'
  Set-EditValue $main 1 'M' 'Turno'
  Set-EditValue $main 2 $fechaPrueba 'Fecha'
  Start-Sleep -Milliseconds 300
  Write-Output "Campos tras escribir: caja='$(Get-EditText $main 0)' turno='$(Get-EditText $main 1)' fecha='$(Get-EditText $main 2)'"

  Invoke-Button $main 'Cargar ventas'
  Start-Sleep -Seconds 2
  Assert-Alive $proc 'carga de ventas'
  Assert-NoErrorDialog $proc.Id 'carga de ventas'

  $ventaBruta = Get-NextText $main 'Venta bruta (líneas):'
  if ($null -ne $ventaBruta) { Write-Output "Venta bruta mostrada: $ventaBruta" }

  $tickets = Get-NextText $main 'Tickets:'
  if ($null -ne $tickets) {
    $n = 0
    if ([int]::TryParse($tickets, [ref]$n) -and $n -gt 0) {
      Ok "conciliación cargada desde SQL: $n tickets para caja $cajaPrueba el $fechaPrueba"
    } else {
      Fail "la conciliación no devolvió tickets (mostró '$tickets'); revise la fecha/caja o la conexión"
    }
  }

  if ($esSupervisor) {
    Invoke-Button $main '3. Supervisión'
    Start-Sleep -Milliseconds 800
    Assert-NoErrorDialog $proc.Id 'vista Supervisión'
    if ($null -eq (Find-ByName $main 'Cargar pendientes')) { Fail "no se abrió la vista 'Supervisión'" }
    Ok "vista 3 (Supervisión) abierta"

    Invoke-Button $main 'Cargar pendientes'
    Start-Sleep -Seconds 1
    Assert-Alive $proc 'cargar pendientes'
    Assert-NoErrorDialog $proc.Id 'cargar pendientes'

    Invoke-Button $main 'Cargar aprobados'
    Start-Sleep -Seconds 1
    Assert-Alive $proc 'cargar aprobados'
    Assert-NoErrorDialog $proc.Id 'cargar aprobados'
    Ok "supervisión consultó pendientes y aprobados en SQL"
  } else {
    Write-Output "AVISO: el usuario de prueba no es supervisor; se omite la vista 3"
  }

  Invoke-Button $main 'Cerrar sesión'
  $login2 = Wait-Window $proc.Id 'Inicio de sesión' 15
  if ($null -eq $login2) { Fail "'Cerrar sesión' no regresó a la ventana de login" }
  Ok "'Cerrar sesión' regresó al login correctamente"

  if ((Test-Path $logPath) -and (Get-Item $logPath).Length -gt $logAntes) {
    $nuevo = Get-Content $logPath -Raw
    $delta = $nuevo.Substring([Math]::Min($logAntes, $nuevo.Length))
    Fail "se registraron errores en error.log: $($delta.Substring(0, [Math]::Min(1500, $delta.Length)))"
  }
  Ok "sin errores registrados en error.log"

  Write-Output "RESULTADO: FLUJO COMPLETO OK"
}
finally {
  if (-not $proc.HasExited) { $proc.Kill(); $proc.WaitForExit(3000) | Out-Null }
}
