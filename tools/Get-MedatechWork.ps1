#requires -Version 5.1
<#
.SYNOPSIS
  Read one Medatech Priority customer or work item. Read-only.

.DESCRIPTION
  Deterministic OData read for new customer and work folders.
  Password comes from Windows Credential Manager. It is never printed.

  Id prefix selects the entity. Nothing else is queried for the work row.
    CS  CUSTOMERS   key CUSTNAME
    SC  DOCUMENTS_Q key DOCNO + TYPE Q
    SO  ORDERS      key ORDNAME
    PR  DOCUMENTS_p key DOCNO + TYPE p

  When the work row names a customer or a PR booking project, those two
  reads use the same fixed $select lists. WBS is ZEMG_WBS on ORDERS only.
  Service calls and projects have no WBS column. A missing WBS is null.

.PARAMETER Id
  CUSTNAME (CSnnn), service call (SCnnn), sales order (SOnnn), or booking project (PRnnn).

.PARAMETER IncludeDialogue
  Service calls only. Appends plain text from INTERNALDIALOGTEXT_SUBFORM, capped at 2000 characters.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Id,
    [string]$CredTarget = 'CE/Priority/Medatech',
    [string]$Base = 'https://priority.medatecherp.co.uk/odata/Priority/tabula.ini/live',
    [switch]$IncludeDialogue
)

$ErrorActionPreference = 'Stop'
$Id = $Id.Trim()
if ($Id -notmatch '^(CS|SC|SO|PR)[0-9]+$') {
    [Console]::Error.WriteLine("Id must be CS, SC, SO, or PR followed by digits. Got a different shape.")
    exit 2
}

. (Join-Path $PSScriptRoot '..\v2\lib\Get-WinrunCredential.ps1')
$cred = Get-WinrunCredential -Target $CredTarget
if (-not $cred -or -not $cred.UserName -or -not $cred.Password) {
    [Console]::Error.WriteLine("CredMan target '$CredTarget' has no username and password.")
    exit 2
}

$script:AuthHeader = @{
    Authorization = 'Basic ' + [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes("$($cred.UserName):$($cred.Password)"))
    Accept        = 'application/json'
}
$Base = $Base.TrimEnd('/')

function ConvertTo-ODataString([string]$Value) {
    return "'" + ($Value -replace "'", "''") + "'"
}

function Test-MedatechODataTimeout {
    param($ErrorRecord)
    $ex = $ErrorRecord.Exception
    while ($null -ne $ex) {
        if ($ex -is [System.Net.WebException] -and $ex.Status -eq [System.Net.WebExceptionStatus]::Timeout) {
            return $true
        }
        $ex = $ex.InnerException
    }
    $msg = [string]$ErrorRecord.Exception.Message
    return $msg -match 'timed out|The operation has timed out|operation timed out'
}

function Invoke-MedatechGet([string]$RelativePath) {
    $uri = $Base + '/' + $RelativePath
    $attempts = 3
    for ($try = 1; $try -le $attempts; $try++) {
        try {
            $response = Invoke-WebRequest -Uri $uri -Headers $script:AuthHeader -UseBasicParsing -TimeoutSec 90
            return ($response.Content | ConvertFrom-Json)
        } catch {
            $timedOut = Test-MedatechODataTimeout $_
            if ($timedOut -and $try -lt $attempts) {
                [Console]::Error.WriteLine("OData GET timed out for $RelativePath (attempt $try of $attempts); retrying.")
                Start-Sleep -Seconds (2 * $try)
                continue
            }
            $code = 0
            if ($_.Exception.Response) { $code = [int]$_.Exception.Response.StatusCode }
            if ($timedOut) {
                [Console]::Error.WriteLine("OData GET timed out for $RelativePath after $attempts attempts.")
            } else {
                [Console]::Error.WriteLine("OData GET failed HTTP $code for $RelativePath")
            }
            exit 3
        }
    }
}

function Get-FirstRow($Payload) {
    if ($null -eq $Payload -or $null -eq $Payload.value) { return $null }
    $rows = @($Payload.value)
    if ($rows.Count -lt 1) { return $null }
    if ($rows.Count -gt 1) { throw "OData returned $($rows.Count) rows; this tool accepts one." }
    return $rows[0]
}

function Select-FixedFields($Row, [string[]]$Names) {
    $out = [ordered]@{}
    foreach ($name in $Names) {
        $value = $null
        if ($null -ne $Row -and $Row.PSObject.Properties.Name -contains $name) {
            $value = $Row.$name
        }
        if ($value -is [string]) { $value = $value.Trim() }
        if ($value -eq '') { $value = $null }
        $out[$name] = $value
    }
    return $out
}

$customerSelect = 'CUSTNAME,CUSTDES,OWNERLOGIN,STATDES,PHONE,EMAIL,AGENTNAME,CTYPE2NAME'
$callSelect = 'DOCNO,TYPE,CUSTNAME,CDES,CALLSTATUSCODE,ACTIVEFLAG,STARTDATE,STATUSDATE,DETAILS,ZEMG_SVC_DETAILS,SERVTCODE,SERVTDES,CALLTYPECODE,MALFCODE,MALFDES,SUSERLOGIN,NAME,PHONENUM,TECHNICIANLOGIN,PRIORITY,ZEMG_CALLSOURCEDES,ZEMG_SEVDES,PROJDOCNO,PROJDES,CONTNUM,CONTSTATDES,ZGEM_DUEDATE,REFERENCE,BRANCHNAME,UDATE,USERLOGIN'
$orderSelect = 'ORDNAME,DOCNO,CUSTNAME,CDES,ORDSTATUSDES,PROJDES,ZEMG_WBS,CURDATE,AGENTNAME,DETAILS'
$projectSelect = 'DOCNO,TYPE,PROJDES,STATDES,PROJTYPECODE,PROJTYPEDES,CUSTNAME,CUSTDES,DETAILS'

$kind = $Id.Substring(0, 2)
$literal = ConvertTo-ODataString $Id
$work = $null
$customerId = $null
$projectId = $null
$wbs = $null

switch ($kind) {
    'CS' {
        $customerId = $Id
    }
    'SC' {
        $filter = [uri]::EscapeDataString("DOCNO eq $literal and TYPE eq 'Q'")
        $work = Get-FirstRow (Invoke-MedatechGet "DOCUMENTS_Q?`$filter=$filter&`$top=2&`$select=$callSelect")
        if (-not $work) { [Console]::Error.WriteLine("Service call $Id was not found."); exit 3 }
        $customerId = [string]$work.CUSTNAME
        $projectId = [string]$work.PROJDOCNO
    }
    'SO' {
        $filter = [uri]::EscapeDataString("ORDNAME eq $literal")
        $work = Get-FirstRow (Invoke-MedatechGet "ORDERS?`$filter=$filter&`$top=2&`$select=$orderSelect")
        if (-not $work) { [Console]::Error.WriteLine("Sales order $Id was not found."); exit 3 }
        $customerId = [string]$work.CUSTNAME
        $projectId = [string]$work.DOCNO
        $wbs = $work.ZEMG_WBS
    }
    'PR' {
        $projectId = $Id
    }
}

if ($projectId -and $projectId -notmatch '^PR[0-9]+$') { $projectId = $null }
if ($wbs -is [string]) { $wbs = $wbs.Trim() }
if (-not $wbs) { $wbs = $null }

$customer = $null
if ($customerId -match '^CS[0-9]+$') {
    $filter = [uri]::EscapeDataString("CUSTNAME eq $(ConvertTo-ODataString $customerId)")
    $customer = Get-FirstRow (Invoke-MedatechGet "CUSTOMERS?`$filter=$filter&`$top=2&`$select=$customerSelect")
}

$project = $null
if ($projectId) {
    $filter = [uri]::EscapeDataString("DOCNO eq $(ConvertTo-ODataString $projectId) and TYPE eq 'p'")
    $project = Get-FirstRow (Invoke-MedatechGet "DOCUMENTS_p?`$filter=$filter&`$top=2&`$select=$projectSelect")
}

$dialogue = $null
if ($IncludeDialogue -and $kind -eq 'SC') {
    $payload = Invoke-MedatechGet "DOCUMENTS_Q(DOCNO=$literal,TYPE='Q')/INTERNALDIALOGTEXT_SUBFORM"
    $html = [string]$payload.TEXT
    $plain = [regex]::Replace($html, '<[^>]+>', ' ')
    $plain = [System.Net.WebUtility]::HtmlDecode($plain)
    $plain = [regex]::Replace($plain, '\s+', ' ').Trim()
    if ($plain.Length -gt 2000) { $plain = $plain.Substring(0, 2000) }
    if ($plain) { $dialogue = $plain }
}

$result = [ordered]@{
    ok                 = $true
    credTarget         = $CredTarget
    odataUser          = $cred.UserName
    base               = $Base
    id                 = $Id
    kind               = $kind
    priority_project   = $(if ($project) { [string]$project.DOCNO } elseif ($projectId) { $projectId } else { $null })
    wbs                = $wbs
    customer           = $(if ($customer) { Select-FixedFields $customer ($customerSelect -split ',') } elseif ($customerId) { [ordered]@{ CUSTNAME = $customerId } } else { $null })
    work               = $(if ($work) { Select-FixedFields $work ($(if ($kind -eq 'SC') { $callSelect } else { $orderSelect }) -split ',') } else { $null })
    project            = $(if ($project) { Select-FixedFields $project ($projectSelect -split ',') } else { $null })
    dialogue           = $dialogue
}

$result | ConvertTo-Json -Depth 6
exit 0
