' Author       : MUKESH BHAGAT
' Created on   : 22-12-2026
' Purpose      : VAPT points 2/6 - keep full error details on the server, show users only a generic message.
'                Writes to ~/App_Data/Logs/vms-errors-yyyyMMdd.log (IIS never serves App_Data).
Imports System.Web
Imports System.IO
Imports VMS.Web

Public NotInheritable Class ErrorLog
    Public Const GenericMessage As String = "Something went wrong. Please try again or contact the administrator."

    Private Shared ReadOnly Gate As New Object()

    Private Sub New()
    End Sub

    ''' <summary>Logs the exception with page, user and IP. Never throws.</summary>
    Public Shared Sub Write(ByVal ex As Exception, Optional ByVal where As String = "")
        If TypeOf ex Is System.Threading.ThreadAbortException Then Return   ' normal side effect of Response.Redirect / Response.End, not an error
        Try
            Dim ctx As HttpContext = HttpContext.Current
            Dim page As String = "", user As String = "", ip As String = ""
            If ctx IsNot Nothing Then
                page = ctx.Request.RawUrl
                ip = ctx.Request.UserHostAddress
                If ctx.Session IsNot Nothing AndAlso ctx.Session(Constant.SessionKeys.UserInfo) IsNot Nothing Then
                    user = CType(ctx.Session(Constant.SessionKeys.UserInfo), VMSUserEntity).userIDEntity
                End If
            End If
            Dim dir As String = HttpRuntime.AppDomainAppPath & "App_Data\Logs"
            Dim text As String = String.Format("{0:yyyy-MM-dd HH:mm:ss} | {1} | user={2} | ip={3} | {4}{5}{6}{5}{5}",
                                               DateTime.Now, page, user, ip, where, Environment.NewLine, If(ex Is Nothing, "", ex.ToString()))
            SyncLock Gate
                Directory.CreateDirectory(dir)
                File.AppendAllText(Path.Combine(dir, "vms-errors-" & DateTime.Now.ToString("yyyyMMdd") & ".log"), text)
            End SyncLock
        Catch
            ' logging must never break the page
        End Try
    End Sub
End Class
