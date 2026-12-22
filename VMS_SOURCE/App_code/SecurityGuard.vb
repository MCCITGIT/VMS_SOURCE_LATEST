' Author       : MUKESH BHAGAT
' Created on   : 22-12-2026
' Purpose      : VAPT points 2/5/6/7/9/11/13 - request-level security used by Global.asax and by SecurityGuardModule
'                (registered in Web.config system.webServer/modules so it also runs for static files - Global.asax events do not):
'                - anonymous users cannot download files under Documents/, Excel_Reports/, Reports/, Templates/ (point 11)
'                - pages of a logged-in user are never cached, so Back after logout shows nothing (point 9)
'                - every cookie gets Secure when the request came over HTTPS (point 7)
'                - Server header removed, HSTS only on HTTPS (fingerprinting / point 13)
'                - stale-form (ViewState MAC) and request-validation errors end without the ASP.NET yellow page (points 2/6)
Imports System.Web
Imports System.Web.Security
Imports System.Web.UI

Public NotInheritable Class SecurityGuard

    ' folders whose files IIS serves directly; they need a valid login ticket (.ASPXAUTH) from now on
    Private Shared ReadOnly ProtectedFolders As String() = {"~/Documents/", "~/Excel_Reports/", "~/Reports/", "~/Templates/"}

    Private Sub New()
    End Sub

    ''' <summary>BeginRequest: 403 for anonymous requests to the protected folders. Static files do not load
    ''' Session, so the forms ticket cookie set by Login.aspx is checked instead.</summary>
    Public Shared Sub BlockAnonymousFiles(ByVal ctx As HttpContext)
        Try
            Dim path As String = ctx.Request.AppRelativeCurrentExecutionFilePath
            If String.IsNullOrEmpty(path) Then Return
            Dim isProtected As Boolean = False
            For Each folder As String In ProtectedFolders
                If path.StartsWith(folder, StringComparison.OrdinalIgnoreCase) Then isProtected = True
            Next
            If Not isProtected Then Return
            If HasValidLoginTicket(ctx.Request) Then
                ' Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 9 - the browser must not keep its own copy of these files,
                ' otherwise after Sign Out the next person on the same PC could still open them from the browser cache
                ctx.Response.Cache.SetCacheability(HttpCacheability.NoCache)
                ctx.Response.Cache.SetNoStore()
                Return
            End If

            ctx.Response.Clear()
            ctx.Response.StatusCode = 403
            ctx.Response.StatusDescription = "Forbidden"
            ctx.Response.ContentType = "text/plain"
            ctx.Response.Write("Access denied. Please log in.")
            ctx.ApplicationInstance.CompleteRequest()
        Catch
            ' never break the request because of this check
        End Try
    End Sub

    ' Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 11 (QA finding) - page methods (/Page.aspx/Method, [WebMethod] in pages)
    ' do not run Page_Load or the master page login check, so anonymous callers could read data (e.g. Home.aspx/GetMoreDispatch).
    ' Every page that has page methods uses the master page (= logged-in pages only), so a call without a valid login ticket gets 401.
    ' The ticket is checked (not Session) because methods without EnableSession:=True have no Session.
    Public Shared Sub BlockAnonymousPageMethods(ByVal ctx As HttpContext)
        Try
            Dim req As HttpRequest = ctx.Request
            If String.IsNullOrEmpty(req.PathInfo) Then Return
            If Not req.CurrentExecutionFilePath.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase) Then Return
            If HasValidLoginTicket(req) Then Return
            ctx.Response.Clear()
            ctx.Response.StatusCode = 401
            ctx.Response.StatusDescription = "Unauthorized"
            ctx.Response.TrySkipIisCustomErrors = True
            ctx.Response.ContentType = "application/json"
            ctx.Response.Write("{""Message"":""Session expired. Please log in again.""}")
            ctx.ApplicationInstance.CompleteRequest()
        Catch
        End Try
    End Sub

    ''' <summary>True when the request carries a forms ticket that decrypts and has not expired.</summary>
    Public Shared Function HasValidLoginTicket(ByVal request As HttpRequest) As Boolean
        Try
            Dim c As HttpCookie = request.Cookies(FormsAuthentication.FormsCookieName)
            If c Is Nothing OrElse String.IsNullOrEmpty(c.Value) Then Return False
            Dim t As FormsAuthenticationTicket = FormsAuthentication.Decrypt(c.Value)
            Return t IsNot Nothing AndAlso Not t.Expired
        Catch
            Return False   ' tampered / foreign cookie
        End Try
    End Function

    ''' <summary>PreRequestHandlerExecute (Session is loaded): pages shown to a logged-in user get
    ''' Cache-Control: no-cache, no-store / Pragma: no-cache / Expires: -1.</summary>
    Public Shared Sub NoCacheForLoggedInPages(ByVal ctx As HttpContext)
        Try
            If Not (TypeOf ctx.Handler Is Page) Then Return
            If ctx.Session Is Nothing OrElse ctx.Session(Constant.SessionKeys.UserInfo) Is Nothing Then Return
            ctx.Response.Cache.SetCacheability(HttpCacheability.NoCache)
            ctx.Response.Cache.SetNoStore()
        Catch
        End Try
    End Sub

    ''' <summary>EndRequest: on HTTPS mark every outgoing cookie Secure (.ASPXAUTH, ASP.NET_SessionId, VMS_LOGIN_LOCK, ...).
    ''' Not done on plain HTTP (UAT / local) because the browser would then drop the cookies and login would break.</summary>
    Public Shared Sub SecureCookies(ByVal ctx As HttpContext)
        Try
            If Not ctx.Request.IsSecureConnection Then Return
            Dim cookies As HttpCookieCollection = ctx.Response.Cookies
            For i As Integer = 0 To cookies.Count - 1
                cookies(i).Secure = True
            Next
        Catch
        End Try
    End Sub

    ''' <summary>PreSendRequestHeaders: drop the Server header; HSTS only for HTTPS responses.</summary>
    Public Shared Sub FixHeaders(ByVal ctx As HttpContext)
        Try
            ctx.Response.Headers.Remove("Server")
            ctx.Response.Headers.Remove("X-AspNet-Version")
            ctx.Response.Headers.Remove("X-Powered-By")
            If ctx.Request.IsSecureConnection Then
                ctx.Response.Headers.Set("Strict-Transport-Security", "max-age=31536000")
            End If
        Catch
            ' Response.Headers needs the IIS integrated pipeline; ignore elsewhere
        End Try
    End Sub

    ''' <summary>Expired / foreign page form (ViewState MAC failure, e.g. after ViewStateUserKey or a new session).</summary>
    Public Shared Function IsStaleForm(ByVal ex As Exception) As Boolean
        Dim e As Exception = ex
        While e IsNot Nothing
            If TypeOf e Is ViewStateException Then Return True
            If e.Message IsNot Nothing AndAlso e.Message.IndexOf("viewstate MAC", StringComparison.OrdinalIgnoreCase) >= 0 Then Return True
            e = e.InnerException
        End While
        Return False
    End Function

    ''' <summary>"A potentially dangerous Request..." (e.g. &lt;script&gt; in the query string or a text box).</summary>
    Public Shared Function IsBadInput(ByVal ex As Exception) As Boolean
        Dim e As Exception = ex
        While e IsNot Nothing
            If TypeOf e Is HttpRequestValidationException Then Return True
            e = e.InnerException
        End While
        Return False
    End Function

    Public Shared Function IsNotFound(ByVal ex As Exception) As Boolean
        Dim h As HttpException = TryCast(ex, HttpException)
        Return h IsNot Nothing AndAlso h.GetHttpCode() = 404
    End Function
End Class

' Author       : MUKESH BHAGAT
' Created on   : 22-12-2026
' Purpose      : VAPT point 11 + headers - Global.asax events run only for ASP.NET requests (.aspx/.ashx/...), not for
'                static files (.xlsx, .docx, .json, .css ...) served by IIS. This module has no "managedHandler"
'                precondition in Web.config, so it runs for EVERY request: blocks anonymous file downloads and fixes headers.
Public Class SecurityGuardModule
    Implements IHttpModule

    Public Sub Init(ByVal app As HttpApplication) Implements IHttpModule.Init
        AddHandler app.BeginRequest, Sub(sender As Object, e As EventArgs) SecurityGuard.BlockAnonymousFiles(CType(sender, HttpApplication).Context)
        AddHandler app.PreSendRequestHeaders, Sub(sender As Object, e As EventArgs) SecurityGuard.FixHeaders(CType(sender, HttpApplication).Context)
    End Sub

    Public Sub Dispose() Implements IHttpModule.Dispose
    End Sub
End Class
