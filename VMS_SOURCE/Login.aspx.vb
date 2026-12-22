Imports VMS.Web
Imports System.Data
Imports System.Data.SqlTypes
Partial Class Login
    Inherits System.Web.UI.Page


#Region "AddAttributes"
    Private Sub AddAttributes()
        imgbtnLogin.Attributes.Add("onClick", "return ValidateUserID('txtUserId');")
        'imgbtnLogin.Attributes.Add("onClick", "return ValidatePWD('txtPassword');")
    End Sub
#End Region

#Region "Validate user"
    'Checks for the authentication of the user
    Private Function ValidateUser() As Boolean
        'Session(Constant.SessionKeys.GetServerTime) = DatePart(DateInterval.Hour, Now)
        'GetSrtime = Session(Constant.SessionKeys.GetServerTime)
        'Select Case True
        '    Case GetSrtime < Convert.ToInt32(ConfigurationManager.AppSettings(Constant.ConfigKeys.DBWorkingStartTime))
        '        HttpContext.Current.Session(Constant.SessionKeys.ErrorValue) = TransGuard.SIM.Web.Messages.DBConnectionAfterWorkingTime
        '        HttpContext.Current.Server.Transfer("~/SIMErrorPage.aspx")
        '    Case GetSrtime > Convert.ToInt32(ConfigurationManager.AppSettings(Constant.ConfigKeys.DBWorkingEndTime))
        '        HttpContext.Current.Session(Constant.SessionKeys.ErrorValue) = TransGuard.SIM.Web.Messages.DBConnectionAfterWorkingTime
        '        HttpContext.Current.Server.Transfer("~/SIMErrorPage.aspx")
        'End Select

        'Dim roles As Constant.Roles
        Dim userInfo As VMSUserEntity
        'roles = Constant.Roles.None
        FormsAuthentication.Initialize()

        Dim userDetailsObject As New UserLogin()

        userInfo = userDetailsObject.LoginUserDetails(txtUserId.Text.Trim(), txtPassword.Text.Trim())
        If Not (userInfo Is Nothing) Then
            LoginLockout.Clear(txtUserId.Text, LoginLockout.ClientIp(Request))   ' Modified-by MUKESH BHAGAT on 21-12-2026 : correct password clears the lockout counter
            'roles = userInfo.Role
            If userInfo.userStatusEntity = Constant.Common.InActiveStatus Then
                lblErrorMessage.Text = Constant.ErrorMessages.UserNotActiveMessage
                lblErrorMessage.ForeColor = Drawing.Color.Red
                lblErrorMessage.Visible = True
            Else
                ' Drop the previous user's session, including saved list filters, before storing this login.
                Session.Clear()
                Session(Constant.SessionKeys.UserInfo) = userInfo
                'Create a new ticket used for authentication
                'Dim roleSet As System.Data.DataSet = userDetailsObject.GetRolePrivileges(userInfo.PartyID)
                'If Not (roleSet Is Nothing) Then
                '    Session(Constant.SessionKeys.Roles) = roleSet
                'End If
                Dim ticket As New FormsAuthenticationTicket(1, txtUserId.Text, DateTime.Now, DateTime.Now.AddMinutes(720), False, "Roles", FormsAuthentication.FormsCookiePath)

                'Encrypt the cookie using the machine key for secure transport
                Dim hash As String = FormsAuthentication.Encrypt(ticket)
                Dim cookie As New HttpCookie(FormsAuthentication.FormsCookieName, hash)
                cookie.Path = FormsAuthentication.FormsCookiePath
                cookie.HttpOnly = True

                'Set the cookie's expiration time to the tickets expiration time
                If (ticket.IsPersistent) Then
                    cookie.Expires = ticket.Expiration
                End If

                'Add the cookie to the list for outgoing response
                Response.Cookies.Add(cookie)

                'Redirect to requested URL, or homepage if no previous page requested
                'Changes By Sumeet 26-02-2015 (Start)
                Dim returnUrl As String
                If (userInfo.userPWDEntity = Constant.Common.ChangePwd) Then
                    returnUrl = "~/Change_Password.aspx?Status=FirstTimeEntry"
                ElseIf (userInfo.UserPasswordChangeDifferenceEntity >= Constant.Common.PasswordChangeDateDiff) Then
                    returnUrl = "~/Change_Password.aspx?Status=PasswordExpired"
                Else
                    returnUrl = "~/Home.aspx"
                    'returnUrl = "~/Home.aspx"
                End If

                'If ((Roles = Constant.Roles.Administrator)) Then
                '    returnUrl = "~/UserList.aspx"
                'Else
                '    returnUrl = "~/CertificateList.aspx"
                'End If

                'Don't call FormsAuthentication.RedirectFromLoginPage since it could
                'replace the authentication ticket (cookie) we just added
                Response.Redirect(returnUrl) ' returnUrl
            End If
        Else
            ' Modified-by MUKESH BHAGAT on 21-12-2026 : VAPT point 3 - count the wrong password; the 5th straight one locks this user id on this IP
            Dim lockedUntil As DateTime? = LoginLockout.RegisterFailure(txtUserId.Text, LoginLockout.ClientIp(Request))
            If lockedUntil.HasValue Then
                Dim lockedId As String = txtUserId.Text.Trim()
                txtPassword.Text = String.Empty
                ShowLock(lockedId, LoginLockout.LockMinutes * 60)
                Return False
            End If
            lblErrorMessage.Text = Constant.ErrorMessages.InvalidLoginMessage
            lblErrorMessage.ForeColor = Drawing.Color.Red
            lblErrorMessage.Visible = True

        End If
        txtUserId.Text = String.Empty
        txtPassword.Text = String.Empty
    End Function
#End Region

#Region "Only IE User Get Login"
    Public Sub ChkIEUser(ByVal Browser As String)
        Try
            Dim Index As Integer = InStr(Browser, "MSIE")
            If Index = 0 Then
                tralert.Style(HtmlTextWriterStyle.Display) = "block"
                hdnNavgr.Value = Constant.Common.InvalidBrowser
            Else
                Dim IE As String = Mid(Browser, Index, 8)
                Dim IEVer As String = Mid(IE, 6, 3)
                If CDbl(IEVer) < 6 Then
                    tralert.Style(HtmlTextWriterStyle.Display) = "block"
                    hdnNavgr.Value = Constant.Common.InvalidBrowser
                End If
            End If

        Catch ex As Exception
            tralert.Style(HtmlTextWriterStyle.Display) = "block"
            hdnNavgr.Value = Constant.Common.InvalidBrowser
        End Try


    End Sub
#End Region

#Region "Login lockout and captcha (VAPT point 3)"
    ' Modified-by MUKESH BHAGAT on 21-12-2026 : the lock itself lives in the server cache (LoginLockout), so every browser on this IP
    ' gets it; session + cookie only remember which user id is locked so the countdown shows again after a refresh.
    Private Const LockSessionKey As String = "VMS_LOGIN_LOCK_USER"

    Private Sub ShowLock(ByVal userId As String, ByVal seconds As Integer)
        txtUserId.Text = userId
        hdnLockSeconds.Value = seconds.ToString()
        lblErrorMessage.Visible = False           ' the countdown box (divLockMsg) shows the live "Try again in mm:ss" text
        Session(LockSessionKey) = userId
        Dim c As New HttpCookie(LoginLockout.LockCookieName, HttpUtility.UrlEncode(userId))
        c.HttpOnly = True
        c.Secure = Request.IsSecureConnection
        c.Expires = DateTime.Now.AddSeconds(seconds)
        Response.Cookies.Add(c)
    End Sub

    ''' <summary>On page load: if this browser remembers a locked user id and the server still holds the lock, show the countdown.</summary>
    Private Sub RestoreLock()
        Dim userId As String = TryCast(Session(LockSessionKey), String)
        If String.IsNullOrEmpty(userId) AndAlso Request.Cookies(LoginLockout.LockCookieName) IsNot Nothing Then
            userId = HttpUtility.UrlDecode(Request.Cookies(LoginLockout.LockCookieName).Value)
        End If
        If String.IsNullOrEmpty(userId) Then Return
        Dim left As Integer = LoginLockout.SecondsLeft(userId, LoginLockout.ClientIp(Request))
        If left > 0 Then
            ShowLock(userId, left)
        Else
            Session.Remove(LockSessionKey)
        End If
    End Sub

    Private Function CaptchaOk() As Boolean
        Dim expected As String = TryCast(Session("LOGIN_CAPTCHA"), String)
        Session.Remove("LOGIN_CAPTCHA")           ' one use only
        Return Not String.IsNullOrEmpty(expected) AndAlso String.Equals(expected, txtCaptcha.Text.Trim(), StringComparison.OrdinalIgnoreCase)
    End Function
#End Region

    Protected Sub imgbtnLogin_Click(ByVal sender As Object, ByVal e As System.EventArgs) Handles imgbtnLogin.Click
        ' Modified-by MUKESH BHAGAT on 21-12-2026 : VAPT point 3 - while locked the password is not checked; then the captcha must match
        Dim left As Integer = LoginLockout.SecondsLeft(txtUserId.Text, LoginLockout.ClientIp(Request))
        If left > 0 Then
            Session.Remove("LOGIN_CAPTCHA")
            txtCaptcha.Text = String.Empty
            txtPassword.Text = String.Empty
            ShowLock(txtUserId.Text.Trim(), left)
            Return
        End If
        Dim captchaGood As Boolean = CaptchaOk()
        txtCaptcha.Text = String.Empty
        If Not captchaGood Then                    ' a wrong captcha does not count as a wrong password
            txtPassword.Text = String.Empty
            lblErrorMessage.Text = "Please enter the code shown in the image correctly."
            lblErrorMessage.ForeColor = Drawing.Color.Red
            lblErrorMessage.Visible = True
            Return
        End If
        'Calls validateUser Function
        If Not hdnNavgr.Value = Constant.Common.InvalidBrowser Then
            ValidateUser()
        Else
            lblErrorMessage.Text = Constant.ErrorMessages.ErrorBrwoser
            lblErrorMessage.ForeColor = Drawing.Color.Red
            lblErrorMessage.Visible = True
        End If
    End Sub

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        'Response.Redirect("GoLogin.aspx")


        'Calls validateUser Function
        tralert.Style(HtmlTextWriterStyle.Display) = "none"
        txtUserId.Focus()
        Dim brow As String = Request.ServerVariables("HTTP_USER_AGENT")
        lblErrorMessage.Text = String.Empty
        'ChkIEUser(brow)
        If Not IsPostBack Then
            AddAttributes()
            RestoreLock()                              ' Modified-by MUKESH BHAGAT on 21-12-2026 : VAPT point 3
            ' divLoginImage.InnerHtml = "<marquee id=mar1 style='height:100%;width:100%' SCROLLDELAY=300 direction=up onmouseover='this.stop();' onmouseout='this.start();'>" + "<img src="images/prt-2.jpg"/>"<img src="images/prt-1.gif"/>"</marquee>"

        End If
    End Sub

    ' Modified-by MUKESH BHAGAT on 22-12-2026 : login messages (wrong user id/password, wrong captcha, inactive user, lockout)
    ' are shown as a pop-up instead of the small red label under the Login button.
    Protected Sub Page_PreRender(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.PreRender
        Dim msg As String = String.Empty
        If lblErrorMessage.Visible AndAlso Not String.IsNullOrEmpty(lblErrorMessage.Text.Trim()) Then
            msg = lblErrorMessage.Text.Trim()
            lblErrorMessage.Visible = False
        ElseIf IsPostBack AndAlso Val(hdnLockSeconds.Value) > 0 Then
            msg = "Too many failed attempts. Login for this user is locked. Please try again after the time shown on the page."
        End If
        If msg <> String.Empty Then
            ClientScript.RegisterStartupScript(Me.GetType(), "vmsLoginMsg", "vmsLoginPopup(" & HttpUtility.JavaScriptStringEncode(msg, True) & ");", True)
        End If
    End Sub
End Class
