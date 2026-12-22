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

#Region "Lockout (VAPT point 3)"
    ' Modified-by MUKESH BHAGAT on 22-12-2026 : same lockout as Login.aspx - 5 straight wrong old passwords lock that user id on
    ' this IP for 5 minutes (shared LoginLockout counter with Login.aspx and ChangePasswordLink_New.aspx). No captcha here:
    ' the page is only reachable after login and the lockout already caps guessing; the form sits in an UpdatePanel, so the
    ' countdown is started with ScriptManager.RegisterStartupScript (works for full and partial postbacks).
    Private Const LockSessionKey As String = "VMS_LOGIN_LOCK_USER"

    Private Sub ShowLock(ByVal userId As String, ByVal seconds As Integer)
        Session(LockSessionKey) = userId
        Dim c As New HttpCookie(LoginLockout.LockCookieName, HttpUtility.UrlEncode(userId))
        c.HttpOnly = True
        c.Secure = Request.IsSecureConnection
        c.Expires = DateTime.Now.AddSeconds(seconds)
        Response.Cookies.Add(c)
        ScriptManager.RegisterStartupScript(Me, Me.GetType(), "vmsLock", "vmsStartLock(" & seconds.ToString() & ");", True)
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

        ' Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 3 - logged-in users only (the master page also checks), and while
        ' this user id is locked on this IP the old password is not checked at all.
        If Session(Constant.SessionKeys.UserInfo) Is Nothing Then
            Response.Redirect("~/Login.aspx")
        End If
        Dim ip As String = LoginLockout.ClientIp(Request)
        Dim left As Integer = LoginLockout.SecondsLeft(Uname, ip)
        If left > 0 Then
            ShowLock(Uname.Trim(), left)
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
            ErrorLog.Write(ex, "ChangePasswordLink.aspx btnSubmit_Click")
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
        ' Modified-by MUKESH BHAGAT on 22-12-2026 : the form is inside an UpdatePanel, where ClientScript alerts never reach the
        ' browser; ScriptManager.RegisterStartupScript works for both full and partial postbacks.
        ScriptManager.RegisterStartupScript(Me, Me.GetType(), alertKey, strScript, False)

    End Sub
#End Region

#Region "btnCancel_Click"
    Protected Sub btnCancel_Click(ByVal sender As Object, ByVal e As System.EventArgs) Handles btnCancel.Click
        Response.Redirect("~/Login.aspx")
    End Sub
#End Region

End Class
