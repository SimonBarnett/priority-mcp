#requires -Version 5.1
<#
.SYNOPSIS
  Read the contact email for one Medatech sales order. Read-only.

.DESCRIPTION
  ORDERS stores the contact in NAME and has no EMAIL property.
  The address is on PHONEBOOK for that NAME and the order CUSTNAME.
  If PHONEBOOK has no row, the same name is read from
  CUSTOMERS('<id>')/CUSTPERSONNEL_SUBFORM.

  Password comes from Windows Credential Manager. It is never printed.
  Same CredMan target and OData base as Get-MedatechWork.ps1.

.PARAMETER Id
  Sales order id (SOnnn).
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Id,
    [string]$CredTarget = 'CE/Priority/Medatech',
    [string]$Base = 'https://priority.medatecherp.co.uk/odata/Priority/tabula.ini/live'
)

$ErrorActionPreference = 'Stop'
$Id = $Id.Trim()
if ($Id -notmatch '^SO[0-9]+$') {
    [Console]::Error.WriteLine("Id must be SO followed by digits. Got a different shape.")
    exit 2
}

. (Join-Path $PSScriptRoot '..\v2\lib\Get-WinrunCredential.ps1')
$cred = Get-WinrunCredential -Target $CredTarget
if (-not $cred -or -not $cred.UserName -or -not $cred.Password) {
    [Console]::Error.WriteLine("CredMan target '$CredTarget' has no username and password.")
    exit 2
}

$auth = @{
    Authorization = 'Basic ' + [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes("$($cred.UserName):$($cred.Password)"))
    Accept        = 'application/json'
}
$Base = $Base.TrimEnd('/')

function ConvertTo-ODataString([string]$Value) {
    return "'" + ($Value -replace "'", "''") + "'"
}

function Invoke-MedatechGet([string]$RelativePath) {
    $uri = $Base + '/' + $RelativePath
    try {
        $response = Invoke-WebRequest -Uri $uri -Headers $auth -UseBasicParsing -TimeoutSec 90
        return ($response.Content | ConvertFrom-Json)
    } catch {
        $code = 0
        if ($_.Exception.Response) { $code = [int]$_.Exception.Response.StatusCode }
        [Console]::Error.WriteLine("OData GET failed HTTP $code for $RelativePath")
        exit 3
    }
}

function Get-FirstRow($Payload) {
    if ($null -eq $Payload -or $null -eq $Payload.value) { return $null }
    $rows = @($Payload.value)
    if ($rows.Count -lt 1) { return $null }
    if ($rows.Count -gt 1) { throw "OData returned $($rows.Count) rows; this tool accepts one." }
    return $rows[0]
}

$orderFilter = [uri]::EscapeDataString("ORDNAME eq $(ConvertTo-ODataString $Id)")
$order = Get-FirstRow (Invoke-MedatechGet "ORDERS?`$filter=$orderFilter&`$top=2&`$select=ORDNAME,CUSTNAME,NAME")
if (-not $order) {
    [Console]::Error.WriteLine("Sales order $Id was not found.")
    exit 3
}

$name = [string]$order.NAME
$cust = [string]$order.CUSTNAME
if ($name) { $name = $name.Trim() }
if ($cust) { $cust = $cust.Trim() }
if (-not $name) {
    [Console]::Error.WriteLine("Sales order $Id has no contact name.")
    exit 3
}

$personFilter = [uri]::EscapeDataString("NAME eq $(ConvertTo-ODataString $name) and CUSTNAME eq $(ConvertTo-ODataString $cust)")
$book = Get-FirstRow (Invoke-MedatechGet "PHONEBOOK?`$filter=$personFilter&`$top=2&`$select=NAME,EMAIL,PHONENUM,FIRM,CUSTNAME")
$source = 'PHONEBOOK'
$row = $book
if (-not $row -and $cust) {
    $nameOnly = [uri]::EscapeDataString("NAME eq $(ConvertTo-ODataString $name)")
    $custKey = [uri]::EscapeDataString($cust)
    $row = Get-FirstRow (Invoke-MedatechGet "CUSTOMERS('$custKey')/CUSTPERSONNEL_SUBFORM?`$filter=$nameOnly&`$top=2&`$select=NAME,EMAIL,PHONENUM")
    $source = 'CUSTPERSONNEL_SUBFORM'
}

$email = $null
$phone = $null
if ($row) {
    if ($row.EMAIL) { $email = ([string]$row.EMAIL).Trim() }
    if ($row.PHONENUM) { $phone = ([string]$row.PHONENUM).Trim() }
    if ($email -eq '') { $email = $null }
    if ($phone -eq '') { $phone = $null }
}

[ordered]@{
    ok       = $true
    ordname  = [string]$order.ORDNAME
    custname = $cust
    name     = $name
    email    = $email
    phone    = $phone
    source   = $(if ($row) { $source } else { $null })
} | ConvertTo-Json -Compress
exit 0
