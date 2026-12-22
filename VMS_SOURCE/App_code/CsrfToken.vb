' Author       : MUKESH BHAGAT
' Created on   : 22-12-2026
' Purpose      : VAPT point 12 - anti-CSRF token for state-changing requests that are not WebForms postbacks
'                (Sign Out). A random token is kept in the user's Session; the page renders it, the POST sends it
'                back, and the server compares the two in fixed time. SameOrigin() also checks that the POST came
'                from this site (Origin header, or Referer when the browser sends no Origin).
Imports System.Security.Cryptography
Imports System.Web

Public NotInheritable Class CsrfToken
    Public Const FieldName As String = "__VMS_CSRF"
    Private Const SessionKey As String = "VMS_CSRF_TOKEN"

    Private Sub New()
    End Sub

    ''' <summary>The current session's token; created on first use (32 random bytes, URL-safe base64).</summary>
    Public Shared Function GetToken() As String
        Dim ctx As HttpContext = HttpContext.Current
        If ctx Is Nothing OrElse ctx.Session Is Nothing Then Return String.Empty
        Dim token As String = TryCast(ctx.Session(SessionKey), String)
        If String.IsNullOrEmpty(token) Then
            Dim bytes(31) As Byte
            Using rng As New RNGCryptoServiceProvider()
                rng.GetBytes(bytes)
            End Using
            token = Convert.ToBase64String(bytes).TrimEnd("="c).Replace("+"c, "-"c).Replace("/"c, "_"c)
            ctx.Session(SessionKey) = token
        End If
        Return token
    End Function

    ''' <summary>True when the posted form field matches the token kept in this session (fixed-time compare).</summary>
    Public Shared Function IsValidPost(ByVal request As HttpRequest) As Boolean
        Dim ctx As HttpContext = HttpContext.Current
        If request Is Nothing OrElse ctx Is Nothing OrElse ctx.Session Is Nothing Then Return False
        If Not String.Equals(request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase) Then Return False
        Dim expected As String = TryCast(ctx.Session(SessionKey), String)
        Dim posted As String = request.Form(FieldName)
        If String.IsNullOrEmpty(expected) OrElse String.IsNullOrEmpty(posted) Then Return False
        Return FixedTimeEquals(expected, posted)
    End Function

    ''' <summary>True when the Origin header (or the Referer when Origin is absent) has the same host as this request.</summary>
    Public Shared Function SameOrigin(ByVal request As HttpRequest) As Boolean
        If request Is Nothing Then Return False
        Dim source As String = request.Headers("Origin")
        If String.IsNullOrEmpty(source) Then source = request.Headers("Referer")
        If String.IsNullOrEmpty(source) Then Return False
        Dim u As Uri = Nothing
        If Not Uri.TryCreate(source, UriKind.Absolute, u) Then Return False      ' also rejects Origin: null
        Return String.Equals(u.Host, request.Url.Host, StringComparison.OrdinalIgnoreCase)
    End Function

    ''' <summary>Drops the session's token (call when the user signs out).</summary>
    Public Shared Sub Clear()
        Dim ctx As HttpContext = HttpContext.Current
        If ctx IsNot Nothing AndAlso ctx.Session IsNot Nothing Then ctx.Session.Remove(SessionKey)
    End Sub

    Private Shared Function FixedTimeEquals(ByVal a As String, ByVal b As String) As Boolean
        Dim diff As Integer = a.Length Xor b.Length
        Dim n As Integer = Math.Max(a.Length, b.Length)
        For i As Integer = 0 To n - 1
            Dim ca As Integer = If(i < a.Length, AscW(a(i)), 0)
            Dim cb As Integer = If(i < b.Length, AscW(b(i)), 0)
            diff = diff Or (ca Xor cb)
        Next
        Return diff = 0
    End Function
End Class
