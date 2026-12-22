'****************************************************************************************
'Copyright	    : TransGuard, MCC, KOLKATA
'Source	        : Logout_New.aspx.vb
'Created Date	: 28-February-2007
'Created By	    : Vivek Subbiah
'Version	        : R01.01.00
'Description	    :Code behind file for user logout
'
'Modified By       Modified On       Version         Reason
' Mukesh Bhagat     05-October-2026   R01.02.00       Clear session and auth cookie so the
'                                                     next login is not filtered by the previous user.
' Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 12 - GET no longer signs out; sign-out only on a POST
'                 with the session's anti-CSRF token and a same-host Origin/Referer.
'****************************************************************************************
Imports VMS.Web
Partial Class Logout_New
    Inherits System.Web.UI.Page


#Region "Page load Event Handler"
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        'SignOut()
        ' Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 12 (no state change via GET / CSRF). A link, image or
        ' another site can no longer sign the user out: only the Sign Out menu's POST (token + same-host Origin) does.
        ' Anything else just goes back to Home (still logged in) or to Login (no session user).
        If CsrfToken.SameOrigin(Request) AndAlso CsrfToken.IsValidPost(Request) Then
            SignOut()
            Exit Sub
        End If

        Response.Cache.SetCacheability(HttpCacheability.NoCache)
        If Session(Constant.SessionKeys.UserInfo) IsNot Nothing Then
            Response.Redirect("~/Home.aspx", False)
        Else
            Response.Redirect("~/Login.aspx", False)
        End If
        Context.ApplicationInstance.CompleteRequest()
    End Sub

#End Region
#Region "SignOut Activities"

    ' Drop the current user's session and auth cookie, then send the browser to login.
    Private Sub SignOut()
        Try
            CsrfToken.Clear()      ' Modified-by MUKESH BHAGAT on 22-12-2026 : token dies with the session
            Session.Clear()
            Session.Abandon()
        Catch ex As Exception
        End Try

        ExpireCookie("ASP.NET_SessionId")
        FormsAuthentication.SignOut()
        ExpireCookie(FormsAuthentication.FormsCookieName)

        Response.Redirect("~/Login.aspx", True)
    End Sub

    Private Sub ExpireCookie(ByVal cookieName As String)
        Dim expired As New HttpCookie(cookieName, String.Empty)
        expired.Expires = DateTime.Now.AddDays(-1)
        expired.HttpOnly = True
        expired.Path = "/"
        Response.Cookies.Add(expired)

        Dim appPath As String = Request.ApplicationPath
        If Not String.IsNullOrEmpty(appPath) AndAlso Not appPath.Equals("/", StringComparison.OrdinalIgnoreCase) Then
            Dim expiredForApp As New HttpCookie(cookieName, String.Empty)
            expiredForApp.Expires = DateTime.Now.AddDays(-1)
            expiredForApp.HttpOnly = True
            expiredForApp.Path = appPath
            Response.Cookies.Add(expiredForApp)
        End If
    End Sub
#End Region

End Class
