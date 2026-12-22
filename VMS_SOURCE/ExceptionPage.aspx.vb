'****************************************************************************************
'Copyright	    : VMS, MCC, KOLKATA
'Source	        : ExceptionPage.aspx.vb
'Created Date	: 16-August-2007
'Created By	    : Saravanan
'Version	    : R01.01.00
'Description	: Code behind file for Exception Handler
'
' Modified By       Modified On           Version               Reason
' MUKESH BHAGAT     22-12-2026                                  VAPT points 2/6 - never show the error text; it is logged to App_Data\Logs instead
'****************************************************************************************

Imports System.Data
Partial Class ExceptionPage
    Inherits System.Web.UI.Page

    ' Modified-by MUKESH BHAGAT on 22-12-2026 : this page is also the site error page. Never treat a request as a postback here,
    ' so the page does not read the (possibly bad) form / query string or ViewState of the request that failed.
    Protected Overrides Function DeterminePostBackMode() As System.Collections.Specialized.NameValueCollection
        Return Nothing
    End Function

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

        Try
            'When an unhandled exception occur's, it will get the last 
            'server error and display's it to the user
            ' Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT points 2/6 - the error text set by the pages is written to the log
            ' and cleared; the page shows only the fixed generic message (markup), never this text.
            If (Not (Session Is Nothing) AndAlso Not (Session(Constant.SessionKeys.ErrMessage)) Is Nothing) Then
                ' Modified-by MUKESH BHAGAT on 22-12-2026 : not logged again - the page that set it has already logged the real exception
                Session(Constant.SessionKeys.ErrMessage) = Nothing

            End If
        Catch Ex As Exception
            'Suppress any errors in this page to avoid circular reference
        End Try
        SetErrorStatus()
    End Sub

    ' Modified-by MUKESH BHAGAT on 22-12-2026 : when shown in place of a failed request, keep a real error status (404/500)
    ' instead of 200, so a missing page is not reported as found. Opened directly (or after a redirect) it stays 200.
    Private Sub SetErrorStatus()
        Try
            Dim lastErr As Exception = Server.GetLastError()
            If lastErr IsNot Nothing Then
                ' customErrors (ResponseRewrite): the ASP.NET error of this request
                Dim httpEx As HttpException = TryCast(lastErr, HttpException)
                Response.StatusCode = If(httpEx IsNot Nothing AndAlso httpEx.GetHttpCode() >= 400, httpEx.GetHttpCode(), 500)
            Else
                ' IIS httpErrors (ExecuteURL): the original URL is in RawUrl, this page in Path
                Dim origPath As String = Request.RawUrl.Split("?"c)(0)
                If Not origPath.EndsWith("ExceptionPage.aspx", StringComparison.OrdinalIgnoreCase) Then
                    ' an existing ASP.NET page that failed -> 500; anything else (missing / hidden / blocked file) -> 404
                    Dim failedPage As Boolean = False
                    Try
                        Dim ext As String = System.IO.Path.GetExtension(origPath).ToLowerInvariant()
                        failedPage = (ext = ".aspx" OrElse ext = ".ashx" OrElse ext = ".asmx") AndAlso
                                     System.IO.File.Exists(Server.MapPath(HttpUtility.UrlDecode(origPath)))
                    Catch
                    End Try
                    Response.StatusCode = If(failedPage, 500, 404)
                End If
            End If
        Catch
        End Try
    End Sub

    ' Modified-by MUKESH BHAGAT on 22-12-2026 : Back button (btnBack_Click -> Server.Transfer("~/Home.aspx")) replaced by plain
    ' Home / Login links in the markup, because this page no longer posts back.
End Class
