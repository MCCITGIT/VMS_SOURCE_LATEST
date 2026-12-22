' Author       : MUKESH BHAGAT
' Created on   : 22-12-2026
' Purpose      : VAPT points 10/11/12 - WebServiceDespatchSync.asmx had no security: anyone could read every despatch row
'                (GetDespatchDtl) or mark challans as synced (UpdateDespatchSyncYN), and see its test page / WSDL.
'                Every request to it now needs BOTH:
'                  - header  X-VMS-Api-Key = appSettings "DespatchSyncApiKey"
'                  - caller IP listed in appSettings "DespatchSyncAllowedIPs" (comma separated)
'                An empty key or empty IP list blocks everyone (fail closed). Live check 22-12-2026: the service's
'                procedures had not run since 30-11-2026, so nothing is expected to break; give the key to a caller if one appears.
Imports System.Web
Imports System.Configuration

Public NotInheritable Class DespatchSyncGuard
    Public Const HeaderName As String = "X-VMS-Api-Key"

    Private Sub New()
    End Sub

    Public Shared Function IsServiceRequest(ByVal request As HttpRequest) As Boolean
        Return request.Path.IndexOf("WebServiceDespatchSync.asmx", StringComparison.OrdinalIgnoreCase) >= 0
    End Function

    Public Shared Function IsAllowed(ByVal request As HttpRequest) As Boolean
        Dim key As String = If(ConfigurationManager.AppSettings("DespatchSyncApiKey"), "").Trim()
        Dim ips As String = If(ConfigurationManager.AppSettings("DespatchSyncAllowedIPs"), "")
        If key = "" OrElse ips.Trim() = "" Then Return False

        Dim callerIp As String = If(request.UserHostAddress, "")
        Dim ipOk As Boolean = False
        For Each ip As String In ips.Split(","c)
            If ip.Trim() <> "" AndAlso String.Equals(ip.Trim(), callerIp, StringComparison.OrdinalIgnoreCase) Then ipOk = True
        Next
        If Not ipOk Then Return False

        Return SameText(If(request.Headers(HeaderName), ""), key)
    End Function

    ' compares in fixed time so the key cannot be guessed from response timing
    Private Shared Function SameText(ByVal a As String, ByVal b As String) As Boolean
        Dim diff As Integer = a.Length Xor b.Length
        For i As Integer = 0 To Math.Min(a.Length, b.Length) - 1
            diff = diff Or (AscW(a(i)) Xor AscW(b(i)))
        Next
        Return diff = 0
    End Function

    ''' <summary>Ends the request with a plain 403 (no details) when the caller is not allowed.</summary>
    Public Shared Sub Enforce(ByVal context As HttpContext)
        If Not IsServiceRequest(context.Request) OrElse IsAllowed(context.Request) Then Return
        context.Response.Clear()
        context.Response.StatusCode = 403
        context.Response.ContentType = "text/plain"
        context.Response.Write("Forbidden")
        context.ApplicationInstance.CompleteRequest()
    End Sub
End Class
