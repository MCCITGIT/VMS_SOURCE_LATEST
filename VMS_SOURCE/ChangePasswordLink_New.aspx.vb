'**************************************************
'Copyright	    : VMS, MCC, KOLKATA
'Source	        : Change_Password.aspx.vb
'Created Date	: 16-January-2007
'Created By	    : Arun 
'Version	    : R02.00.00
'Description	: Code behind for Change Password Page

'Modified By       Modified On       Version         Reason

'****************************************************************

Imports VMS.Web
Imports System.Data
Imports System.Data.SqlTypes
Partial Class ChangePasswordLink
    Inherits System.Web.UI.Page


#Region "Page Load Event Handler"
    'Page load event handler occurs at the time of page and page post back
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

        'If the page post occurs the page the condition does not validate for true
        If (Not IsPostBack) Then

            'Dim userInfo As VMSUserEntity = New VMSUserEntity()
            'If (Not (Session(Constant.SessionKeys.UserInfo) Is Nothing)) Then
            '    userInfo = CType(Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
            'End If

            'hdnOldPwd.Value = userInfo.userPWDEntity.ToString
            'hdnOldPwd.Value = Session("PWD")
            AddAttributes()
            RestoreLock()                              ' Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 3 - show a running lock after a refresh
        End If

    End Sub

#End Region

#Region "Lockout and captcha (VAPT point 3)"
    ' Modified-by MUKESH BHAGAT on 22-12-2026 : same rules as Login.aspx - 5 straight wrong passwords lock that user id on this IP
    ' for 5 minutes (shared LoginLockout counter, so wrong passwords here and on the login page add up). Session key and
    ' cookie are the same ones Login.aspx uses, so a lock started on either page shows its countdown on both.
    Private Const LockSessionKey As String = "VMS_LOGIN_LOCK_USER"

    Private Sub ShowLock(ByVal userId As String, ByVal seconds As Integer)
        hdnLockSeconds.Value = seconds.ToString()
        Session(LockSessionKey) = userId
        Dim c As New HttpCookie(LoginLockout.LockCookieName, HttpUtility.UrlEncode(userId))
        c.HttpOnly = True
        c.Secure = Request.IsSecureConnection
        c.Expires = DateTime.Now.AddSeconds(seconds)
        Response.Cookies.Add(c)
    End Sub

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

#Region "AddAttributes"
    Private Sub AddAttributes()

        btnSubmit.Attributes.Add("OnClick", "return ValidateChangePwdLink()")
        'txtConPwd.Attributes.Add("Onblur", "return fnPwdLinkDetails(this.value,'txtUserName')")

    End Sub
#End Region

#Region "btnSubmit_Click"
    Protected Sub btnSubmit_Click(ByVal sender As Object, ByVal e As System.EventArgs) Handles btnSubmit.Click
        Dim ChngPwd As New ChangePassword()
        Dim Rowsaffected As Integer
        Dim Uname As String = ""
        Uname = txtUserName.Text
        Dim Pwd As String = ""
        Pwd = txtOldPwd.Text
        Dim CPwd As String = ""
        CPwd = txtConPwd.Text

        ' Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 3 - while this user id is locked on this IP the old password is
        ' not checked at all; then the captcha must match (a wrong captcha does not count as a wrong password).
        Dim ip As String = LoginLockout.ClientIp(Request)
        Dim left As Integer = LoginLockout.SecondsLeft(Uname, ip)
        If left > 0 Then
            Session.Remove("LOGIN_CAPTCHA")
            txtCaptcha.Text = String.Empty
            ShowLock(Uname.Trim(), left)
            Exit Sub
        End If
        Dim captchaGood As Boolean = CaptchaOk()
        txtCaptcha.Text = String.Empty
        If Not captchaGood Then
            Me.CreateMessageAlert(Me, "Please enter the code shown in the image correctly.", "alertKey")
            Exit Sub
        End If

        ' Modified-by MUKESH BHAGAT on 22-12-2026 : server-side check - the page relied only on JavaScript, so a blank or
        ' mismatched password could still be saved by a hand-made request. The saved value is Confirm Password (CPwd).
        Dim pwdError As String = PasswordRules.Validate(Pwd, txtNewPwd.Text, CPwd)
        If pwdError <> String.Empty Then
            Me.CreateMessageAlert(Me, pwdError, "alertKey")
            Exit Sub
        End If

        'Dim userInfo As VMSUserEntity = New VMSUserEntity()
        'If (Not (Session(Constant.SessionKeys.UserInfo) Is Nothing)) Then
        '    userInfo = CType(Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
        'End If

        'Rowsaffected = ChngPwd.UpdatePassword(Session("COMPANY"), Session("UID"), Pwd)
        ' Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT - a database error is logged, the user sees only the generic message
        Try
            Rowsaffected = ChngPwd.ChangePassword(Uname, Pwd, CPwd)
        Catch ex As Exception
            ErrorLog.Write(ex, "ChangePasswordLink_New.aspx btnSubmit_Click")
            Me.CreateMessageAlert(Me, ErrorLog.GenericMessage, "alertKey")
            Exit Sub
        End Try
        If (Rowsaffected > 0) Then
            LoginLockout.Clear(Uname, ip)            ' Modified-by MUKESH BHAGAT on 22-12-2026 : correct old password clears the counter
            'lblConfirmMsg.Visible = True
            Dim alertmessage As String
            alertmessage = "Password Changed Successfully"
            Me.CreateMessageAlert(Me, alertmessage, "alertKey")
            Response.Redirect("~/Login.aspx")
        Else
            ' Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 3 - count the wrong old password; the 5th straight one locks
            Dim lockedUntil As DateTime? = LoginLockout.RegisterFailure(Uname, ip)
            If lockedUntil.HasValue Then
                ShowLock(Uname.Trim(), LoginLockout.LockMinutes * 60)
                Exit Sub
            End If
            Dim alertmessage As String
            alertmessage = "Invalid Username/Password"
            Me.CreateMessageAlert(Me, alertmessage, "alertKey")
        End If
    End Sub
#End Region

#Region "CreateMessageAlert"
    Public Sub CreateMessageAlert(ByVal senderpage As System.Web.UI.Page, ByVal alertMsg As String, ByVal alertKey As String)

        Dim strScript As String
        strScript = "<script language=JavaScript>alert('" + alertMsg + "')</script>"
        If Not (ClientScript.IsStartupScriptRegistered(alertKey)) Then
            ClientScript.RegisterStartupScript(Me.GetType(), alertKey, strScript)
        End If

    End Sub
#End Region

#Region "btnCancel_Click"
    Protected Sub btnCancel_Click(ByVal sender As Object, ByVal e As System.EventArgs) Handles btnCancel.Click
        Response.Redirect("~/Login.aspx")
    End Sub
#End Region

End Class
