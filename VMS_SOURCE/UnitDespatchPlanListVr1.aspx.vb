Imports VMS.Web
Imports System.Data
Imports System.Data.SqlTypes
Imports System.IO
Imports VMS.DataAccess
Imports System.Data.SqlClient
Imports System.Security.Permissions
Imports System.Collections.Generic
Imports Microsoft.Win32
Partial Class UnitDespatchPlanListVr1
    Inherits System.Web.UI.Page
    Dim userInfo As VMSUserEntity = New VMSUserEntity()

#Region "Page Load Event"
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Dim sm As ScriptManager = ScriptManager.GetCurrent(Me.Page)
        If sm IsNot Nothing Then sm.RegisterPostBackControl(btnUdpDownload)
        If Not IsPostBack Then
            btnAprove.Enabled = False
            CheckLogin()
            PopulateProcessYears()
            GetScreenDetails()
            PopulateRegion()
            PopulateDepotName()
            PopulateUnit()
            PageSizeDropdown()
            BindGrid()
            txtChallanNo.Attributes.Add("onkeypress", "KeyPressNumeric();")
            ShowChallanSaveResult()
        End If
    End Sub

    'Modified-by MUKESH BHAGAT on 30-12-2026 : shows, once, the result the challan page left after a save or an update.
    Private Sub ShowChallanSaveResult()
        Dim okMessage As String = Convert.ToString(Session("ChallanSaveMessage"))
        Dim warnMessage As String = Convert.ToString(Session("ChallanSaveWarning"))
        Session.Remove("ChallanSaveMessage")
        Session.Remove("ChallanSaveWarning")
        If warnMessage <> String.Empty Then
            RmActionPopup.ShowError(Me.Page, warnMessage)
            'the pop-up titles every non-success message "Validation"; here the challan itself was saved
            ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "challanWarnTitle", "var t=document.getElementById('rmStatusConfirmTitle'); if(t){t.textContent='Please note';}", True)
        ElseIf okMessage <> String.Empty Then
            RmActionPopup.ShowSuccess(Me.Page, okMessage)
        End If
    End Sub
#End Region

#Region "Event Handler"
    Protected Sub ddlRegion_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles ddlRegion.SelectedIndexChanged
        PopulateDepotName()
    End Sub

    Protected Sub gvChallanDetails_RowCommand(ByVal sender As Object, ByVal e As System.Web.UI.WebControls.GridViewCommandEventArgs) Handles gvChallanDetails.RowCommand
        If (e.CommandName = "Print") Then
            'Dim index As Integer = Convert.ToInt32(e.r
            '
            Dim gvRow As GridViewRow = CType(CType(e.CommandSource, LinkButton).NamingContainer, GridViewRow)

            Dim index As Integer = gvRow.RowIndex
            Dim row As GridViewRow = gvChallanDetails.Rows(index)
            Dim hdn As HiddenField
            Dim ReportViewer As New ReportViewer_DC

            ReportViewer.ReportFileName = AppDomain.CurrentDomain.BaseDirectory + Constant.ReportView.ReportFileLoc + Constant.ReportView.ReportName.Despatched_Advice_Report
            ReportViewer.ReportCase = Constant.ReportView.ReportCase.DespatchedAdviceRptCase


            hdn = row.FindControl("hdnUnit")
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - a vendor (UNIT) user can print only their own unit's delivery note; SYSADMIN, HO, depot and other users are unchanged
            ReportViewer.DsptchdAdviceUnit = OwnUnitOnly(hdn.Value)
            hdn = row.FindControl("hdnDepot")
            ReportViewer.DsptchdAdviceDepot = hdn.Value
            hdn = row.FindControl("hdnyear")
            ReportViewer.DsptchdAdviceFinYear = hdn.Value
            hdn = row.FindControl("hdnChallanId")
            ReportViewer.DsptchdAdviceChlnNo = hdn.Value

            ReportViewer.Active = Constant.Common.ActiveStatus

            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "Show Report", "<script language='javascript'>fnNewWindow('ReportViewer.aspx','_blank')</script>", False)


        End If
        If (e.CommandName = "DeleteChallan") Then
            'Dim index As Integer = Convert.ToInt32(e.r
            '
            Dim gvRow As GridViewRow = CType(CType(e.CommandSource, LinkButton).NamingContainer, GridViewRow)

            Dim index As Integer = gvRow.RowIndex
            Dim row As GridViewRow = gvChallanDetails.Rows(index)
            Dim hdnyear As HiddenField
            Dim hdnChallanId As HiddenField

            hdnyear = row.FindControl("hdnyear")
            hdnChallanId = row.FindControl("hdnChallanId")

            DeleteDespatchChallan(hdnyear.Value, IIf(hdnChallanId.Value.Trim() <> String.Empty, Convert.ToInt32(hdnChallanId.Value.Trim()), 0))
            BindGrid()
        End If
        If (e.CommandName = "DownloadChallan") Then
            Dim gvRow As GridViewRow = CType(CType(e.CommandSource, LinkButton).NamingContainer, GridViewRow)
            CheckLogin()
            Dim index As Integer = gvRow.RowIndex
            Dim row As GridViewRow = gvChallanDetails.Rows(index)
            Dim hdndocpath As HiddenField = row.FindControl("hdndocpath")
            Dim hdnorgpath As HiddenField = row.FindControl("hdnorgpath")
            Dim DocumentName As String = hdndocpath.Value & "\" & hdnorgpath.Value
            Dim FileName As String = hdnorgpath.Value

            If (hdnorgpath.Value <> "") Then
                Dim genReportPath As String = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\" & "Challan_Docs" & "\"
                DownloadDocument(genReportPath, DocumentName, FileName)
            End If


        End If

        'Modified-by MUKESH BHAGAT on 31-08-2026 : E-Way bill download - same path layout as the
        'invoice copy, values filled in RowDataBound from the eway_* columns of the list SP.
        If (e.CommandName = "DownloadEway") Then
            Dim gvRow As GridViewRow = CType(CType(e.CommandSource, LinkButton).NamingContainer, GridViewRow)
            CheckLogin()
            Dim row As GridViewRow = gvChallanDetails.Rows(gvRow.RowIndex)
            Dim hdnEwayPath As HiddenField = row.FindControl("hdnEwayDocPath")
            Dim hdnEwayName As HiddenField = row.FindControl("hdnEwayOrgName")

            If (hdnEwayName.Value <> "") Then
                Dim genReportPath As String = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\" & "Challan_Docs" & "\"
                DownloadDocument(genReportPath, hdnEwayPath.Value & "\" & hdnEwayName.Value, hdnEwayName.Value)
            End If
        End If

    End Sub
    'Modified-by MUKESH BHAGAT on 16-10-2026 : the download used to WriteFile + TransmitFile the same file (sent twice),
    'never end the response (the page HTML was appended to the file) and read the MIME type from the registry, and any
    'failure (file missing on the server, registry denied) was an unhandled exception that the server turned into a
    'redirect - the user never saw why. Now: one TransmitFile, response completed, and a clear message that names the
    'server path when the file is not there (full path shown to SYSADMIN / HO only).
    Private Sub DownloadDocument(ByVal genReportPath As String, ByVal DocumentName As String, ByVal FileName As String)
        Dim fullPath As String = String.Concat(genReportPath, DocumentName)
        Try
            If genReportPath = String.Empty OrElse DocumentName = String.Empty OrElse Not File.Exists(fullPath) Then
                ShowDownloadError("The challan document is not on the server.", fullPath)
                Exit Sub
            End If
            Response.Clear()
            Response.ClearHeaders()
            Response.Buffer = True
            Response.Charset = ""
            Response.ContentType = MimeMapping.GetMimeMapping(fullPath)
            Response.AppendHeader("Content-Disposition", "attachment; filename=""" & FileName & """")
            Response.AppendHeader("Content-Length", New FileInfo(fullPath).Length.ToString())
            Response.Cache.SetCacheability(HttpCacheability.NoCache)
            Response.TransmitFile(fullPath)
            Response.Flush()
            Response.SuppressContent = True
            HttpContext.Current.ApplicationInstance.CompleteRequest()      ' stop here: no page HTML after the file bytes
        Catch ex As Threading.ThreadAbortException
            Throw
        Catch ex As Exception
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - log the exception, do not show its text.
            ErrorLog.Write(ex, "UnitDespatchPlanListVr1.DownloadDocument")
            ShowDownloadError("The challan document could not be downloaded. " & ErrorLog.GenericMessage, fullPath)
        End Try
    End Sub

    ''' <summary>Shows why a download failed. SYSADMIN and HO also see the full server path so the file can be located.</summary>
    Private Sub ShowDownloadError(ByVal message As String, ByVal fullPath As String)
        Dim g As String = Convert.ToString(userInfo.userGroupCodeEntity)
        Dim showPath As Boolean = g = Constant.UserFormAccess.SYSADMIN OrElse g = Constant.UserFormAccess.HO OrElse g = Constant.UserFormAccess.HOMARKETING OrElse g = Constant.UserFormAccess.HOACCOUNTS
        lblErrorMessage.Text = Server.HtmlEncode(message) & If(showPath, "<br /><small>Path: " & Server.HtmlEncode(fullPath) & "</small>", "")
        ScriptManager.RegisterStartupScript(Me, [GetType](), "dlerr", "alert(" & HttpUtility.JavaScriptStringEncode(message & If(showPath, vbLf & "Path: " & fullPath, ""), True) & ");", True)
    End Sub
    Public Function GetMIMETypeNew(ByVal filepath As String) As String
        Dim regPerm As RegistryPermission = New RegistryPermission(RegistryPermissionAccess.Read, "\\HKEY_CLASSES_ROOT")
        Dim classesRoot As RegistryKey = Registry.ClassesRoot
        Dim fi = New FileInfo(filepath)
        Dim dotExt As String = LCase(fi.Extension)
        Dim typeKey As RegistryKey = classesRoot.OpenSubKey("MIME\Database\Content Type")
        Dim keyname As String = String.Empty
        For Each keyname In typeKey.GetSubKeyNames()
            Dim curKey As RegistryKey = classesRoot.OpenSubKey("MIME\Database\Content Type\" & keyname)
            If LCase(curKey.GetValue("Extension")) = dotExt Then
                Return keyname
            End If
        Next
        Return keyname
    End Function
    'Modified-by MUKESH BHAGAT on 22-09-2026 : the download buttons were registered for a FULL
    'postback only in RowDataBound, which runs only when the grid is (re)bound - Search / paging.
    'Print is an async postback that does not rebind the grid, so on that request the rows are
    'rebuilt from ViewState, RowDataBound never fires, the registration is lost and the next
    'Invoice / E-Way click goes out as an async postback. Streaming a file into a partial-postback
    'response gives "Sys.WebForms.PageRequestManagerParserErrorException: The message received
    'from the server could not be parsed". RowCreated fires for every row on EVERY request
    '(bound or recreated), so registering here keeps the buttons full-postback after Print too.
    Protected Sub gvChallanDetails_RowCreated(ByVal sender As Object, ByVal e As System.Web.UI.WebControls.GridViewRowEventArgs) Handles gvChallanDetails.RowCreated
        If e.Row.RowType <> DataControlRowType.DataRow Then Exit Sub
        Dim sm As ScriptManager = ScriptManager.GetCurrent(Me.Page)
        If sm Is Nothing Then Exit Sub

        Dim btnDownloadChallan As LinkButton = TryCast(e.Row.FindControl("ImgbtndownloadChallan"), LinkButton)
        If btnDownloadChallan IsNot Nothing Then sm.RegisterPostBackControl(btnDownloadChallan)

        Dim btnDownloadEway As LinkButton = TryCast(e.Row.FindControl("ImgbtndownloadEway"), LinkButton)
        If btnDownloadEway IsNot Nothing Then sm.RegisterPostBackControl(btnDownloadEway)
    End Sub

    Protected Sub gvChallanDetails_RowDataBound(ByVal sender As Object, ByVal e As System.Web.UI.WebControls.GridViewRowEventArgs) Handles gvChallanDetails.RowDataBound
        If (e.Row.RowType = DataControlRowType.DataRow) Then
            Dim chk As CheckBox = e.Row.FindControl("chkSelect")
            Dim ImgbtnDeleteChallan As LinkButton = e.Row.FindControl("ImgbtnDeleteChallan")
            Dim ImgbtnPrint As LinkButton = e.Row.FindControl("ImgbtnPrint")

            'Modified-by MUKESH BHAGAT on 31-08-2026 : this grid sits inside an UpdatePanel
            '(the old page had none). A file cannot be streamed through an async partial
            'postback, so the download buttons must be registered for a FULL postback -
            'without this the Download click completes silently and nothing is saved.
            Dim btnDownloadChallan As LinkButton = e.Row.FindControl("ImgbtndownloadChallan")
            If btnDownloadChallan IsNot Nothing AndAlso ScriptManager.GetCurrent(Me.Page) IsNot Nothing Then
                ScriptManager.GetCurrent(Me.Page).RegisterPostBackControl(btnDownloadChallan)
            End If

            'Modified-by MUKESH BHAGAT on 31-08-2026 : E-Way bill download button. Filled from
            'the eway columns when the SP provides them; the button stays hidden otherwise, so
            'the page also works against a database not yet carrying the SP patch.
            Dim rowViewDoc As DataRowView = CType(e.Row.DataItem, DataRowView)
            Dim btnDownloadEway As LinkButton = e.Row.FindControl("ImgbtndownloadEway")
            If btnDownloadEway IsNot Nothing Then
                If rowViewDoc.Row.Table.Columns.Contains("eway_org_filename") AndAlso
                   Not String.IsNullOrEmpty(Convert.ToString(rowViewDoc("eway_org_filename"))) Then
                    Dim hdnEwayPath As HiddenField = e.Row.FindControl("hdnEwayDocPath")
                    Dim hdnEwayName As HiddenField = e.Row.FindControl("hdnEwayOrgName")
                    hdnEwayPath.Value = Convert.ToString(rowViewDoc("eway_doc_path"))
                    hdnEwayName.Value = Convert.ToString(rowViewDoc("eway_org_filename"))
                    btnDownloadEway.Visible = True
                    If ScriptManager.GetCurrent(Me.Page) IsNot Nothing Then
                        ScriptManager.GetCurrent(Me.Page).RegisterPostBackControl(btnDownloadEway)
                    End If
                End If
            End If
            Dim pageIdx As Integer = gvChallanDetails.PageIndex * ddlPageSize.SelectedValue
            e.Row.Cells(0).Text = pageIdx + (e.Row.RowIndex + 1)
            Dim rowView As DataRowView = CType(e.Row.DataItem, DataRowView)
            If rowView("desph_approved_yn") = "Y" Then
                e.Row.Cells(8).Text = "Approved"
                chk.Visible = False
                e.Row.BackColor = Drawing.Color.LawnGreen
                ImgbtnDeleteChallan.Visible = False
                ImgbtnPrint.Visible = True
            Else
                e.Row.Cells(8).Text = "Pending"
                ImgbtnDeleteChallan.Visible = True
                ImgbtnPrint.Visible = False
            End If
            e.Row.Cells(5).Text = "<a href='UnitDespatchPlanAddUpdateVr1.aspx?" & Constant.SessionKeys.Challan_No & "=" & rowView("desph_challan_no").ToString & "&" & Constant.SessionKeys.Process_Year & "=" & rowView("desph_challan_fin_year") & "&" & Constant.SessionKeys.UnitCode & "=" & rowView("desph_desp_unit") & "'class='gridlink'>" & rowView("desph_challan_no") & "</a>"
        End If

        'If (e.Row.RowType = DataControlRowType.Pager) Then
        '    Dim row As TableRow = New TableRow
        '    'row = e.Row.Controls(0).Controls(0).Controls(0)
        '    For Each cell As TableCell In row.Cells
        '        Dim lb As Control = cell.Controls(0)


        '        If (TypeOf (lb) Is Label) Then

        '            'CType(lb, Label).ForeColor = System.Drawing.Color.Red
        '            CType(lb, Label).CssClass = "lblpager"
        '            'CType(lb, Label).Width = 20
        '            'CType(lb, Label).Height = 15
        '            'set current pager

        '        ElseIf (TypeOf (lb) Is LinkButton) Then

        '            CType(lb, LinkButton).CssClass = "lnkpager"
        '            'CType(lb, LinkButton).Width = 20
        '            'CType(lb, LinkButton).Height = 15
        '            'CType(lb, LinkButton).ForeColor = Drawing.Color.Black
        '        End If

        '    Next
        'End If
    End Sub

    Protected Sub btnAprove_Click(ByVal sender As Object, ByVal e As System.EventArgs) Handles btnAprove.Click
        ChallanAprove()
        BindGrid()
    End Sub
    'Protected Sub ImgbtnSearch_Click(ByVal sender As Object, ByVal e As System.Web.UI.ImageClickEventArgs) Handles ImgbtnSearch.Click
    '    BindGrid()
    'End Sub

    Protected Sub ImgbtnSearch_Click(sender As Object, e As EventArgs) Handles ImgbtnSearch.Click
        BindGrid()
    End Sub

    Protected Sub gvChallanDetails_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles gvChallanDetails.SelectedIndexChanged

    End Sub
#End Region

#Region "Custom Method"
    Private Sub CheckLogin()
        If (Not (Session(Constant.SessionKeys.UserInfo) Is Nothing)) Then
            userInfo = CType(Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
        Else
            Response.Redirect("~/Login.aspx")
        End If
    End Sub
    'Modified-by MUKESH BHAGAT on 02-09-2026 : the Process Year list was hardcoded 2010-2025 in
    'the markup; when standard_parameter.process_year rolls past the last item, the
    'SelectedValue assignment in GetScreenDetails throws and the page stops opening.
    'Generated 2010 up to the current year instead (no future years).
    Private Sub PopulateProcessYears()
        'Modified-by MUKESH BHAGAT on 02-09-2026 : now database-driven - years come from
        'dbo.fin_year through the shared Common.BindProcessYearDropdown, so a new process
        'year is one master-data insert for the whole application.
        Dim commonObj As New Common
        commonObj.BindProcessYearDropdown(ddlYear, Constant.Common.Company, Constant.Common.ActiveStatus)
    End Sub

    Private Sub GetScreenDetails()
        Dim ScreenDS As DataSet
        Dim StockObj As New UnitDespatchClass
        ScreenDS = StockObj.GetSCreenDetails(userInfo.userBranchEntity)
        If (Not (ScreenDS Is Nothing) AndAlso ScreenDS.Tables.Count > 0 AndAlso Not (ScreenDS.Tables(0) Is Nothing) AndAlso ScreenDS.Tables(0).Rows.Count > 0) Then
            ddlYear.SelectedValue = ScreenDS.Tables(0).Rows(0)("year").ToString
            ddlMonth.SelectedValue = ScreenDS.Tables(0).Rows(0)("month").ToString
            'lblUnit.Text = ScreenDS.Tables(0).Rows(0)("unit").ToString
        End If
    End Sub
    Public Sub PopulateRegion()
        CheckLogin()
        Dim commonObj As New Common
        Dim RegionDS As New DataSet
        Dim RegiontypeDS As DataSet = commonObj.GetLovDetails(userInfo.userCompanyEntity, Constant.Common.REGION_TYPE, Constant.Common.ActiveStatus)
        If Not (RegiontypeDS Is Nothing) Then
            ddlRegion.DataSource = RegiontypeDS
            ddlRegion.DataTextField = "Lov_Value"
            ddlRegion.DataValueField = "Lov_Code"
            ddlRegion.DataBind()
            ddlRegion.Items.Insert(0, New ListItem("ALL", "", True))
        End If
    End Sub
    Public Sub PopulateDepotName()
        CheckLogin()
        ddlLocation.Items.Clear()
        Dim commonObj As New Common
        Dim DepotDS As New DataSet

        DepotDS = commonObj.Getdepotname(ddlRegion.SelectedValue)
        If (Not (DepotDS Is Nothing) AndAlso DepotDS.Tables.Count > 0 AndAlso Not (DepotDS.Tables(0) Is Nothing) AndAlso DepotDS.Tables(0).Rows.Count > 0) Then
            ddlLocation.DataSource = DepotDS.Tables(0)
            ddlLocation.DataTextField = "Depot_Name"
            ddlLocation.DataValueField = "depot_code"
            ddlLocation.DataBind()
            ddlLocation.Items.Insert(0, New ListItem(Constant.Common.Selec, String.Empty, True))
        End If

    End Sub
    Private Sub PageSizeDropdown()
        ddlPageSize.Items.Clear()
        'Gets the page size from the web.config file
        Dim configPagesize As String = ConfigurationManager.AppSettings.Get("PageSize")
        Dim numbers As String() = configPagesize.Split(",")
        Dim index As Integer = 0

        While index <= numbers.Length - 1
            Try
                Dim size As Integer = Convert.ToInt32(numbers(index))
                'Adds the page size to drop down list
                ddlPageSize.Items.Add(New ListItem(size.ToString, size.ToString))
            Catch exp As Exception
                ddlPageSize.Items.Clear()
                'LoadDefaultPageSize()
            End Try
            System.Math.Min(System.Threading.Interlocked.Increment(index), index - 1)
        End While
        'Modified-by MUKESH BHAGAT on 08-09-2026 : removed the hard-coded 999 "show all" default.
        'The dropdown now holds only the sizes configured in Web.config (PageSize), and the
        'default is the first of those - same as Estimation_Data_Despatched_Status.aspx.
        gvChallanDetails.PageSize = ddlPageSize.SelectedValue
    End Sub
    Private Sub PopulateUnit()
        CheckLogin()


        Dim UnitSet As New DataSet
        Dim StockObj As New UnitDespatchClass
        UnitSet = StockObj.GetUnit(ddlRegion.SelectedValue, Constant.Common.ActiveStatus)
        If (Not (UnitSet Is Nothing) AndAlso UnitSet.Tables.Count > 0 AndAlso Not (UnitSet.Tables(0) Is Nothing) AndAlso UnitSet.Tables(0).Rows.Count > 0) Then
            ddlUnit.DataSource = UnitSet.Tables(0)
            ddlUnit.DataTextField = "unit_name"
            ddlUnit.DataValueField = "unit_code"
            ddlUnit.DataBind()
            ddlUnit.Items.Insert(0, New ListItem(Constant.Common.All, String.Empty, True))
        End If
        If (userInfo.userGroupCodeEntity = "UNIT") Then
            ddlUnit.SelectedValue = userInfo.userBranchEntity
            ddlUnit.Enabled = False
        End If
    End Sub
    Private Sub BindGrid()
        Dim DespatchDS As DataSet
        Dim DespatchObj As New UnitDespatchClassVr1
        Dim chalanNo As Integer
        If txtChallanNo.Text.Trim <> "" Then
            chalanNo = CType(txtChallanNo.Text.Trim, Integer)
        Else
            chalanNo = Integer.MinValue
        End If
        DespatchDS = DespatchObj.GetChallanDetails(ddlUnit.SelectedValue, ddlLocation.SelectedValue, ddlYear.SelectedValue, ddlMonth.SelectedValue, chalanNo, ddlStatus.SelectedValue, userInfo.userIDEntity)
        If (Not (DespatchDS Is Nothing) AndAlso DespatchDS.Tables.Count > 0 AndAlso Not (DespatchDS.Tables(0) Is Nothing) AndAlso DespatchDS.Tables(0).Rows.Count > 0) Then
            gvChallanDetails.PageIndex = 0
            gvChallanDetails.DataSource = FirstChallanPage(DespatchDS.Tables(0))
            gvChallanDetails.DataBind()
            btnAprove.Enabled = True
            hdnUdpHasData.Value = "1"
            hdnUdpPageSize.Value = gvChallanDetails.PageSize.ToString()
        Else
            gvChallanDetails.DataSource = DespatchDS
            gvChallanDetails.DataBind()
            btnAprove.Enabled = False
            hdnUdpHasData.Value = "0"
        End If
        hdnUdpUnit.Value = ddlUnit.SelectedValue
        hdnUdpDepot.Value = ddlLocation.SelectedValue
        hdnUdpYear.Value = ddlYear.SelectedValue
        hdnUdpMonth.Value = ddlMonth.SelectedValue
        hdnUdpChallan.Value = chalanNo.ToString()
        hdnUdpStatus.Value = ddlStatus.SelectedValue
        hdnUdpApprove.Value = ""
    End Sub

    Private Function FirstChallanPage(ByVal table As DataTable) As DataTable
        Dim pageSize As Integer = gvChallanDetails.PageSize
        If pageSize <= 0 Then pageSize = 15
        If table.Rows.Count <= pageSize Then Return table
        Dim page As DataTable = table.Clone()
        Dim i As Integer
        For i = 0 To pageSize - 1
            page.ImportRow(table.Rows(i))
        Next
        Return page
    End Function

    Private Sub ApproveExtraChallans()
        Dim extra As String = hdnUdpApprove.Value
        hdnUdpApprove.Value = ""
        If String.IsNullOrEmpty(extra) Then Exit Sub
        Dim DespatchObj As New UnitDespatchClass
        Dim item As String
        For Each item In extra.Split(";"c)
            Dim parts As String() = item.Split("|"c)
            Dim challanNo As Integer
            If parts.Length < 5 OrElse Not Integer.TryParse(parts(0), challanNo) Then Continue For
            Dim sqlConn As SqlConnection = Nothing
            Dim sqlTrans As SqlTransaction = Nothing
            Try
                sqlConn = DBFactory.GetHelper.OpenConnection()
                sqlTrans = sqlConn.BeginTransaction()
                Dim numRowsAffected As Integer = DespatchObj.AproveChallan(sqlConn, sqlTrans, challanNo, parts(1), parts(2), parts(3), Constant.Common.ActiveStatus, userInfo.userCompanyEntity)
                If numRowsAffected > 0 Then
                    sqlTrans.Commit()
                Else
                    sqlTrans.Rollback()
                End If
            Catch ex As Exception
                If sqlTrans IsNot Nothing Then sqlTrans.Rollback()
            Finally
                If sqlConn IsNot Nothing Then sqlConn.Close()
            End Try
        Next
    End Sub

    Protected Sub btnUdpDownload_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnUdpDownload.Click
        CheckLogin()
        If hdnUdpDlName.Value <> "" Then
            Dim genReportPath As String = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\" & "Challan_Docs" & "\"
            DownloadDocument(genReportPath, hdnUdpDlPath.Value & "\" & hdnUdpDlName.Value, hdnUdpDlName.Value)
        End If
    End Sub

    <System.Web.Script.Services.ScriptMethod()>
    <System.Web.Services.WebMethod(EnableSession:=True)>
    Public Shared Function GetMoreUnitDespatch(ByVal pageIndex As Integer, ByVal pageSize As Integer, ByVal unit As String, ByVal depot As String, ByVal year As String, ByVal month As String, ByVal challanNo As String, ByVal status As String) As Object
        Dim rows As New List(Of Object)
        If System.Web.HttpContext.Current.Session(Constant.SessionKeys.UserInfo) Is Nothing Then Return New With {.rows = rows, .total = 0}
        Dim userInfo As VMSUserEntity = CType(System.Web.HttpContext.Current.Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
        If pageSize <= 0 Then pageSize = 15
        If pageIndex < 0 Then pageIndex = 0
        If userInfo.userGroupCodeEntity = "UNIT" Then unit = userInfo.userBranchEntity
        Dim challan As Integer
        If Not Integer.TryParse(challanNo, challan) Then challan = Integer.MinValue
        Dim ds As DataSet = New UnitDespatchClassVr1().GetChallanDetails(If(unit, String.Empty), If(depot, String.Empty), If(year, String.Empty), If(month, String.Empty), challan, If(status, String.Empty), userInfo.userIDEntity)
        Dim total As Integer = 0
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0) IsNot Nothing Then
            total = ds.Tables(0).Rows.Count
            Dim start As Integer = pageIndex * pageSize
            Dim last As Integer = Math.Min(start + pageSize, total) - 1
            Dim i As Integer
            For i = start To last
                Dim dr As DataRow = ds.Tables(0).Rows(i)
                Dim ewayName As String = ""
                Dim ewayPath As String = ""
                If dr.Table.Columns.Contains("eway_org_filename") Then ewayName = Convert.ToString(dr("eway_org_filename"))
                If dr.Table.Columns.Contains("eway_doc_path") Then ewayPath = Convert.ToString(dr("eway_doc_path"))
                rows.Add(New With {
                    .serial = (i + 1).ToString(),
                    .region = Convert.ToString(dr("region")),
                    .depot = Convert.ToString(dr("desph_desp_depot")),
                    .depotName = Convert.ToString(dr("depotName")),
                    .challanNo = Convert.ToString(dr("desph_challan_no")),
                    .challanDate = Convert.ToString(dr("desph_challan_date")),
                    .sku = Convert.ToString(dr("skuList")),
                    .approved = Convert.ToString(dr("desph_approved_yn")),
                    .year = Convert.ToString(dr("desph_challan_fin_year")),
                    .month = Convert.ToString(dr("desph_process_month")),
                    .unit = Convert.ToString(dr("desph_desp_unit")),
                    .docPath = Convert.ToString(dr("doc_path")),
                    .orgName = Convert.ToString(dr("org_filename")),
                    .ewayPath = ewayPath,
                    .ewayName = ewayName
                })
            Next
        End If
        Return New With {.rows = rows, .total = total}
    End Function

    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - a vendor (UNIT) user can print only their own unit's delivery note; SYSADMIN, HO, depot and other users are unchanged
    Private Shared Function OwnUnitOnly(ByVal requestedUnit As String) As String
        Dim user As VMSUserEntity = TryCast(System.Web.HttpContext.Current.Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
        If user Is Nothing Then Return String.Empty
        If user.userGroupCodeEntity = "UNIT" Then Return user.userBranchEntity
        Return If(requestedUnit, String.Empty)
    End Function

    <System.Web.Script.Services.ScriptMethod()>
    <System.Web.Services.WebMethod(EnableSession:=True)>
    Public Shared Function PrepareDespatchPrint(ByVal unit As String, ByVal depot As String, ByVal year As String, ByVal challanNo As String) As Boolean
        If System.Web.HttpContext.Current.Session(Constant.SessionKeys.UserInfo) Is Nothing Then Return False
        Dim challan As Integer
        If Not Integer.TryParse(challanNo, challan) Then challan = 0
        Dim ReportViewer As New ReportViewer_DC
        ReportViewer.ReportFileName = AppDomain.CurrentDomain.BaseDirectory + Constant.ReportView.ReportFileLoc + Constant.ReportView.ReportName.Despatched_Advice_Report
        ReportViewer.ReportCase = Constant.ReportView.ReportCase.DespatchedAdviceRptCase
        'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - a vendor (UNIT) user can print only their own unit's delivery note; SYSADMIN, HO, depot and other users are unchanged
        ReportViewer.DsptchdAdviceUnit = OwnUnitOnly(unit)
        ReportViewer.DsptchdAdviceDepot = If(depot, String.Empty)
        ReportViewer.DsptchdAdviceFinYear = If(year, String.Empty)
        ReportViewer.DsptchdAdviceChlnNo = challan
        ReportViewer.Active = Constant.Common.ActiveStatus
        Return True
    End Function

    <System.Web.Script.Services.ScriptMethod()>
    <System.Web.Services.WebMethod(EnableSession:=True)>
    Public Shared Function DeleteAppendedChallan(ByVal year As String, ByVal challanNo As Integer) As Boolean
        If System.Web.HttpContext.Current.Session(Constant.SessionKeys.UserInfo) Is Nothing Then Return False
        Dim userInfo As VMSUserEntity = CType(System.Web.HttpContext.Current.Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
        Dim sqlConn As SqlConnection = Nothing
        Dim sqlTrans As SqlTransaction = Nothing
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection()
            sqlTrans = sqlConn.BeginTransaction()
            Dim hdrEntity As New DespatchHeaderEntity
            hdrEntity.DespUnit = userInfo.userBranchEntity
            hdrEntity.ChallanFinYear = If(year, String.Empty)
            hdrEntity.ChallanNo = challanNo
            Dim numRowsAffected As Integer = New UnitDespatchClass().DeleteChallan(sqlConn, sqlTrans, hdrEntity)
            If numRowsAffected > 0 Then
                sqlTrans.Commit()
                Return True
            End If
            sqlTrans.Rollback()
        Catch ex As Exception
            If sqlTrans IsNot Nothing Then sqlTrans.Rollback()
        Finally
            If sqlConn IsNot Nothing Then sqlConn.Close()
        End Try
        Return False
    End Function


    Private Sub ChallanAprove()
        CheckLogin()
        Dim DespatchObj As New UnitDespatchClass
        Dim hdrEntity As New DespatchHeaderEntity
        Dim numRowsAffected As Integer
        Dim sqlConn As New SqlConnection
        Dim sqlTrans As SqlTransaction

        Try
            Dim chk As CheckBox
            Dim hdnUnit, hdnMonth, hdnYr, hdnChallan, hdnDepot As HiddenField
            For i As Integer = 0 To gvChallanDetails.Rows.Count - 1
                sqlConn = DBFactory.GetHelper.OpenConnection()
                sqlTrans = sqlConn.BeginTransaction()
                Try
                    chk = gvChallanDetails.Rows(i).FindControl("chkSelect")
                    hdnChallan = gvChallanDetails.Rows(i).FindControl("hdnChallanId")
                    Dim challanNo As Integer
                    challanNo = hdnChallan.Value
                    hdnUnit = gvChallanDetails.Rows(i).FindControl("hdnUnit")
                    hdnMonth = gvChallanDetails.Rows(i).FindControl("hdnMOnth")
                    hdnYr = gvChallanDetails.Rows(i).FindControl("hdnyear")
                    hdnDepot = gvChallanDetails.Rows(i).FindControl("hdnDepot")
                    If chk.Checked Then
                        numRowsAffected = DespatchObj.AproveChallan(sqlConn, sqlTrans, challanNo, hdnUnit.Value, hdnYr.Value, hdnMonth.Value, Constant.Common.ActiveStatus, userInfo.userCompanyEntity)
                        If Not numRowsAffected > 0 Then
                            sqlTrans.Rollback()
                            GoTo z
                        Else
                            sqlTrans.Commit()

                            'If hdnUnit.Value = "U08" Then
                            '    sendMail(hdnDepot.Value, hdnUnit.Value, hdnYr.Value, challanNo, Constant.Common.ActiveStatus)
                            'End If

                        End If
                    End If
                    '' Need to comment out after oracle push sysnc|Start
                    'If numRowsAffected > 0 Then
                    '    If hdnDepot.Value.Trim().Equals("108") Then
                    '        Dim obj = New EmailSMSsender()
                    '        obj.SendSMS("9830384824,8013628024", "VMS: Depot Calcutta-IV(108) approved despatched challan. Need to run oracle push sync.")
                    '    End If
                    'End If
                    '' Need to comment out after oracle push sysnc|End
                Catch ex As Exception
                    If Not sqlTrans Is Nothing Then
                        sqlTrans.Rollback()
                    End If
                Finally
                    If Not sqlConn Is Nothing Then
                        sqlConn.Close()
                    End If
                End Try
            Next
            ApproveExtraChallans()
            'sqlTrans.Commit()
        Catch ex As Exception
            'If Not sqlTrans Is Nothing Then
            '    sqlTrans.Rollback()
            'End If

        End Try
z:
    End Sub

    Public Sub sendMail(ByVal Depot As String, ByVal Unit As String, ByVal FinYear As String, ByVal ChallanNo As Int32, ByVal Active As String)

        Dim mstr As New UnitDespatchClass
        Dim Despatchds As New DataSet
        Dim filepath As String

        Despatchds = mstr.GetDespatchDetailsForMail(Depot, Unit, FinYear, ChallanNo, Active)

        If (Not (Despatchds Is Nothing) AndAlso Despatchds.Tables.Count > 0 AndAlso Not (Despatchds.Tables(0) Is Nothing) AndAlso Despatchds.Tables(0).Rows.Count > 0) Then
            Dim wrt_len As Integer = 70
            Dim tmp_len As Integer

            Dim SW As StreamWriter
            Dim file_name As String
            Dim RecPath As String = Format(DateTime.Now, "dd_MM_yyyy")

            filepath = ConfigurationManager.AppSettings("UPLOAD_DOCS_FOLDER_ABS_PATH") & "DespatchMail\" & RecPath
            'If Not System.IO.File.Exists(filepath) Then
            '    System.IO.File.Create(filepath)
            'End If
            If Not (Directory.Exists(filepath)) Then
                Directory.CreateDirectory(filepath)
            End If
            file_name = Convert.ToString(Despatchds.Tables(0).Rows(0)("UnitOracleId")) + "_" + Depot.ToString + "_" + DateTime.Now.ToFileTimeUtc.ToString() + ".txt"

            SW = File.CreateText(filepath & "\" & file_name)


            'tmp_len = Val(Despatchds.Tables(0).Select("max(len(sku_desc))"))
            'tmp_len = 60
            'wrt_len = wrt_len + tmp_len


            'For i = 0 To wrt_len
            '    SW.Write("-")
            'Next
            'SW.WriteLine("")
            'SW.WriteLine(Environment.NewLine)
            'SW.WriteLine("Vendor Name - " + )
            'SW.WriteLine("Depot - " + Despatchds.Tables(0).Rows(0)("Depot").ToString())
            'SW.WriteLine("Challan No - " + Despatchds.Tables(0).Rows(0)("Challan_No").ToString())
            'SW.WriteLine("Challan Date - " + Despatchds.Tables(0).Rows(0)("despd_challan_date").ToString())
            'SW.WriteLine("Vendor Challan No - " + Despatchds.Tables(0).Rows(0)("desph_excise_gp_no").ToString())
            'SW.WriteLine("Vendor Challan Date - " + Despatchds.Tables(0).Rows(0)("desph_excise_gp_dt").ToString())
            'SW.WriteLine("Transporter Name - " + Despatchds.Tables(0).Rows(0)("desph_transporter_name").ToString())
            'SW.WriteLine("Loaded in Vehicle No. - " + Despatchds.Tables(0).Rows(0)("desph_truck_no").ToString())
            'SW.WriteLine("Road Permit No. - " + Despatchds.Tables(0).Rows(0)("desph_road_permit_no").ToString())
            'For i = 0 To wrt_len
            '    SW.Write("-")
            'Next
            'SW.WriteLine("")


            SW.WriteLine("Vendor Code|Depot|Challan No|Challan Date|Vendor Challan No|Vendor Challan Date|Transporter Name|Loaded in Vehicle No|Road Permit No|SKU Code|NOP|VOLUME|")

            For i = 0 To Despatchds.Tables(0).Rows.Count - 1

                SW.WriteLine(Despatchds.Tables(0).Rows(i)("UnitOracleId").ToString() & "|" & Despatchds.Tables(0).Rows(i)("despd_desp_depot").ToString() & "|" & Despatchds.Tables(0).Rows(i)("despd_challan_no").ToString() & "|" & Despatchds.Tables(0).Rows(i)("despd_challan_date").ToString() & "|" & Despatchds.Tables(0).Rows(i)("desph_excise_gp_no").ToString() & "|" & Despatchds.Tables(0).Rows(i)("VendorChallanDate").ToString() & "|" & Despatchds.Tables(0).Rows(i)("desph_transporter_name").ToString() & "|" & Despatchds.Tables(0).Rows(i)("desph_truck_no").ToString() & "|" & Despatchds.Tables(0).Rows(i)("desph_road_permit_no").ToString() & "|" & Despatchds.Tables(0).Rows(i)("despd_sku_code").ToString & "|" & Despatchds.Tables(0).Rows(i)("despd_desp_nop").ToString & "|" & Format((Convert.ToDecimal(Despatchds.Tables(0).Rows(i)("despd_desp_nop")) * Convert.ToDecimal(Despatchds.Tables(0).Rows(i)("despd_sku_vol"))), "#0.00") & "|")

            Next
            'SW.WriteLine(Environment.NewLine)

            'For i = 0 To wrt_len
            '    SW.Write("-")
            'Next
            'SW.WriteLine("")
            SW.Close()



            Dim email_mstr As EmailSMSsender = New EmailSMSsender()

            Try
                Dim obj As New UnitDespatchClass
                Dim Ds As DataSet

                Ds = obj.GetMailIds("VendorDespatchMail")
                Dim result As String = String.Empty

                Dim subject As String = "Vendor Despatch ( " + Despatchds.Tables(0).Rows(0)("desph_excise_gp_no").ToString() + " - " + Despatchds.Tables(0).Rows(0)("desph_excise_gp_dt").ToString() + ")"
                Dim body As String = "Vendor Despatch to Depot" + Despatchds.Tables(0).Rows(0)("Depot").ToString() _
                      + Environment.NewLine + Environment.NewLine


                'result = email_mstr.sendEMail(
                'Ds.Tables(0).Rows(0)("MailIds_To").ToString,
                'Ds.Tables(0).Rows(0)("MailIds_CC").ToString,
                '(filepath & "\" & file_name),
                'subject,
                'body)

                Dim entity As New MailEntity
                entity.ToAddress = Ds.Tables(0).Rows(0)("MailIds_To").ToString
                entity.CCAddress = Ds.Tables(0).Rows(0)("MailIds_CC").ToString
                entity.BCCAddress = "automailer@mccit.co.in"
                entity.MailSubject = subject
                entity.MailBody = body
                entity.Attachment_Path = (filepath & "\" & file_name)
                entity.Sender_Task = "sendMail_UnitDespatchPlanListVr1"
                email_mstr.sendMail(entity)



            Catch ex As Exception
                'SW.WriteLine("Exception occurred - " + ex.Message + " - " + DateTime.Now.ToString())
            End Try
        End If

    End Sub
    Private Function LPad(ByVal str As String, ByVal len As Integer) As String
        Return str.PadLeft(len, " ")
    End Function
    Private Function RPad(ByVal str As String, ByVal len As Integer) As String
        Return str.PadRight(len, " ")
    End Function
    Private Sub DeleteDespatchChallan(ByVal challanYear As String, ByVal challanNo As Int32)
        CheckLogin()
        Dim DespatchObj As New UnitDespatchClass
        Dim hdrEntity As New DespatchHeaderEntity
        Dim numRowsAffected As Integer
        Dim sqlConn As New SqlConnection
        Dim sqlTrans As SqlTransaction

        sqlConn = DBFactory.GetHelper.OpenConnection()
        sqlTrans = sqlConn.BeginTransaction()

        hdrEntity.DespUnit = userInfo.userBranchEntity
        hdrEntity.ChallanFinYear = challanYear
        hdrEntity.ChallanNo = challanNo

        numRowsAffected = DespatchObj.DeleteChallan(sqlConn, sqlTrans, hdrEntity)
        If (numRowsAffected > 0) Then
            sqlTrans.Commit()
        Else
            sqlTrans.Rollback()
        End If
        sqlConn.Close()
    End Sub
#End Region

    'Modified-by MUKESH BHAGAT on 07-09-2026 : Results Per Page and the pager were both dead on
    'this page - ddlPageSize posted back with nothing handling it, and the pager links did
    'nothing because PageIndexChanging was never handled. Wired the same way as the working
    'Estimation_Data_Despatched_Status.aspx. PageIndex is reset when the size changes so the
    'grid cannot be left sitting on a page number that no longer exists under the new size.
#Region "Paging"
    'Protected Sub ddlPageSize_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles ddlPageSize.SelectedIndexChanged
    '    gvChallanDetails.PageSize = Convert.ToInt32(ddlPageSize.SelectedValue)
    '    gvChallanDetails.PageIndex = 0
    '    BindGrid()
    'End Sub

    'Protected Sub gvChallanDetails_PageIndexChanging(ByVal sender As Object, ByVal e As System.Web.UI.WebControls.GridViewPageEventArgs) Handles gvChallanDetails.PageIndexChanging
    '    gvChallanDetails.PageIndex = e.NewPageIndex
    '    BindGrid()
    'End Sub
#End Region

End Class
