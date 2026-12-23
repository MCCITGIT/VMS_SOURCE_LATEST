Imports VMS.Web
Imports System.Data
Imports System.Data.SqlTypes
Imports System.IO
Imports VMS.DataAccess
Imports System.Data.SqlClient
Imports System.Security.Permissions
Imports System.Collections.Generic
Imports Microsoft.Win32

Partial Class VendorChallanList
    Inherits System.Web.UI.Page
    Dim userInfo As VMSUserEntity = New VMSUserEntity()

#Region "Page Load Event"
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Dim sm As ScriptManager = ScriptManager.GetCurrent(Me.Page)
        If sm IsNot Nothing Then sm.RegisterPostBackControl(btnVclDownload)
        If Not IsPostBack Then
            btnAprove.Enabled = False
            CheckLogin()
            'Modified-by MUKESH BHAGAT on 18-09-2026 : From Date - To Date calendar replaces the
            'Process Year / Process Month dropdowns (was PopulateProcessYears + GetScreenDetails)
            InitSearchDates()
            PopulateRegion()
            PopulateDepotName()
            PopulateUnit()
            PageSizeDropdown()
            BindGrid()
        Else
            'Modified-by MUKESH BHAGAT on 18-09-2026 : re-stamp min / max on every postback so "today"
            'stays correct for a page left open past midnight (the inputs sit inside the UpdatePanel,
            'so the refreshed attributes reach the browser with each partial postback).
            ApplyDateLimits()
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
            Dim gvRow As GridViewRow = CType(CType(e.CommandSource, ImageButton).NamingContainer, GridViewRow)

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
            Dim gvRow As GridViewRow = CType(CType(e.CommandSource, ImageButton).NamingContainer, GridViewRow)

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
            Dim gvRow As GridViewRow = CType(CType(e.CommandSource, ImageButton).NamingContainer, GridViewRow)
            CheckLogin()
            Dim index As Integer = gvRow.RowIndex
            Dim row As GridViewRow = gvChallanDetails.Rows(index)
            Dim hdndocpath As HiddenField = row.FindControl("hdndocpath")
            Dim hdnorgpath As HiddenField = row.FindControl("hdnorgpath")
            Dim DocumentName As String = hdndocpath.Value & "\" & hdnorgpath.Value
            Dim FileName As String = hdnorgpath.Value

            If (hdnorgpath.Value <> "") Then
                Dim genReportPath As String = String.Empty
                If (ddlType.SelectedValue = "Direct") Then
                    genReportPath = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\" & "Direct_Despatch_Docs" & "\"
                Else
                    genReportPath = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\" & "Challan_Docs" & "\"
                End If
                DownloadDocument(genReportPath, DocumentName, FileName)
            End If


        End If

        Try
            If e.CommandName.Equals("ViewDetails") Then

                ' Get the row index from CommandArgument
                Dim index As Integer = Convert.ToInt32(e.CommandArgument)

                ' Get the GridView row
                Dim row As GridViewRow = gvChallanDetails.Rows(index)

                Dim hdnUnit As HiddenField = row.FindControl("hdnUnit")
                Dim hdnyear As HiddenField = row.FindControl("hdnyear")
                Dim hdnMOnth As HiddenField = row.FindControl("hdnMOnth")
                Dim hdnChallanId As HiddenField = row.FindControl("hdnChallanId")
                Dim hdnDepot As HiddenField = row.FindControl("hdnDepot")

                ' Find the label inside the row
                Dim lbl As Label = CType(row.FindControl("lblName"), Label)

                If ddlStatus.SelectedValue = "A" And ddlType.SelectedValue = "Direct" Then
                    ShowDirectDispatchModal(Convert.ToString(hdnChallanId.Value))
                Else

                    'btnViewDetails.Visible = False
                    Response.Redirect("~/VendorChallanDetail.aspx?" & Constant.SessionKeys.Challan_No & "=" & Convert.ToString(hdnChallanId.Value) &
                  "&" & Constant.SessionKeys.Process_Year & "=" & hdnyear.Value &
                  "&" & Constant.SessionKeys.UnitCode & "=" & hdnUnit.Value, False)
                    HttpContext.Current.ApplicationInstance.CompleteRequest()
                    'e.Row.Cells(6).Text = "<a href='UnitDespatchPlanAddUpdateVr1.aspx?" & Constant.SessionKeys.Challan_No & "=" & rowView("desph_challan_no").ToString & "&" & Constant.SessionKeys.Process_Year & "=" & rowView("desph_challan_fin_year") & "&" & Constant.SessionKeys.UnitCode & "=" & rowView("desph_desp_unit") & "'class='hl'>" & rowView("desph_challan_no") & "</a>"
                End If

            End If


        Catch ex As Exception
            Dim returnUrl As String = "~/ExceptionPage.aspx"
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - log the error on the server, show only a generic message (was ex.ToString())
            ErrorLog.Write(ex, "VendorChallanList.gvChallanDetails_RowCommand")
            Session(Constant.SessionKeys.ErrMessage) = ErrorLog.GenericMessage
            Response.Redirect(returnUrl)
        End Try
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
            ErrorLog.Write(ex, "VendorChallanList.DownloadDocument")
            ShowDownloadError("The challan document could not be downloaded. " & ErrorLog.GenericMessage, fullPath)
        End Try
    End Sub

    ''' <summary>Shows why a download failed. SYSADMIN and HO also see the full server path so the file can be located.</summary>
    Private Sub ShowDownloadError(ByVal message As String, ByVal fullPath As String)
        Dim g As String = Convert.ToString(userInfo.userGroupCodeEntity)
        Dim showPath As Boolean = g = Constant.UserFormAccess.SYSADMIN OrElse g = Constant.UserFormAccess.HO OrElse g = Constant.UserFormAccess.HOMARKETING OrElse g = Constant.UserFormAccess.HOACCOUNTS
        lblSearchError.Text = Server.HtmlEncode(message) & If(showPath, "<br /><small>Path: " & Server.HtmlEncode(fullPath) & "</small>", "")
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
    Protected Sub gvChallanDetails_RowDataBound(ByVal sender As Object, ByVal e As System.Web.UI.WebControls.GridViewRowEventArgs) Handles gvChallanDetails.RowDataBound
        If (e.Row.RowType = DataControlRowType.DataRow) Then
            Dim chk As CheckBox = e.Row.FindControl("chkSelect")
            'Dim ImgbtnDeleteChallan As ImageButton = e.Row.FindControl("ImgbtnDeleteChallan")
            Dim btnViewDetails As Button = e.Row.FindControl("btnViewDetails")
            Dim ImgbtnPrint As ImageButton = e.Row.FindControl("ImgbtnPrint")
            Dim pageIdx As Integer = gvChallanDetails.PageIndex * ddlPageSize.SelectedValue
            e.Row.Cells(0).Text = pageIdx + (e.Row.RowIndex + 1)
            Dim rowView As DataRowView = CType(e.Row.DataItem, DataRowView)
            'Modified-by MUKESH BHAGAT on 11-09-2026 : three columns (GRN No, GRN Date, SKU NOP) were
            'inserted before "Aproved/Pending", so its cell index moved 11 -> 14 (Print 12 -> 15).
            'Cells() counts hidden columns too.
            If rowView("desph_approved_yn") = "Y" Then
                e.Row.Cells(14).Text = "Approved"
                chk.Visible = False
                'e.Row.BackColor = Drawing.Color.LawnGreen
                e.Row.BackColor = System.Drawing.ColorTranslator.FromHtml("#a5faaf")
                'ImgbtnDeleteChallan.Visible = False
                ImgbtnPrint.Visible = True
            Else
                e.Row.Cells(14).Text = "Pending"
                'ImgbtnDeleteChallan.Visible = True
                ImgbtnPrint.Visible = False
            End If
            'e.Row.Cells(6).Text = "<a href='UnitDespatchPlanAddUpdateVr1.aspx?" & Constant.SessionKeys.Challan_No & "=" & rowView("desph_challan_no").ToString & "&" & Constant.SessionKeys.Process_Year & "=" & rowView("desph_challan_fin_year") & "&" & Constant.SessionKeys.UnitCode & "=" & rowView("desph_desp_unit") & "'class='hl'>" & rowView("desph_challan_no") & "</a>"
        End If

        If (e.Row.RowType = DataControlRowType.Pager) Then
            Dim row As TableRow = New TableRow
            'row = e.Row.Controls(0).Controls(0).Controls(0)
            For Each cell As TableCell In row.Cells
                Dim lb As Control = cell.Controls(0)


                If (TypeOf (lb) Is Label) Then

                    'CType(lb, Label).ForeColor = System.Drawing.Color.Red
                    CType(lb, Label).CssClass = "lblpager"
                    'CType(lb, Label).Width = 20
                    'CType(lb, Label).Height = 15
                    'set current pager

                ElseIf (TypeOf (lb) Is LinkButton) Then

                    CType(lb, LinkButton).CssClass = "lnkpager"
                    'CType(lb, LinkButton).Width = 20
                    'CType(lb, LinkButton).Height = 15
                    'CType(lb, LinkButton).ForeColor = Drawing.Color.Black
                End If

            Next
        End If

        If e.Row.RowType = DataControlRowType.DataRow OrElse e.Row.RowType = DataControlRowType.Header Then
            'Dim condition As Boolean = True ' Replace with your actual condition

            'Print column: index 12 -> 15 after the three new columns (see comment above)
            If (ddlType.SelectedValue = "Direct") Then
                e.Row.Cells(15).Visible = False
            Else
                e.Row.Cells(15).Visible = True
            End If
        End If
    End Sub

    Protected Sub btnAprove_Click(ByVal sender As Object, ByVal e As System.EventArgs) Handles btnAprove.Click
        ChallanAprove()
        BindGrid()
    End Sub
    'Protected Sub ImgbtnSearch_Click(ByVal sender As Object, ByVal e As System.Web.UI.ImageClickEventArgs) Handles ImgbtnSearch.Click
    '    BindGrid()
    'End Sub

    Protected Sub ImgbtnSearch_Click(sender As Object, e As EventArgs) Handles ImgbtnSearch.Click
        'Modified-by MUKESH BHAGAT on 07-09-2026 : a fresh search always starts at page 1
        gvChallanDetails.PageIndex = 0
        BindGrid()
    End Sub

    'Modified-by MUKESH BHAGAT on 28-09-2026 : Excel download of the current search. Same validation
    'and the same SP call as BindGrid ([Unit_Dspatch_Get_Challan_Detail_vr6]) so the file holds exactly
    'what the grid would show - every row, not only the current page. Built with GridExcelExport
    '(NPOI .xlsx, saved under Excel_Reports\ like the other exports).
    Protected Sub btnExcel_Click(sender As Object, e As EventArgs)
        Dim fromDate As Date
        Dim toDate As Date
        Dim periodError As String = String.Empty
        If Not TryGetSearchDates(fromDate, toDate, periodError) Then
            lblSearchError.Text = periodError
            Return
        End If
        lblSearchError.Text = String.Empty

        Try
            Dim DespatchObj As New UnitDespatchClassVr1
            Dim ds As DataSet = DespatchObj.GetChallanDetails_Vr4(ddlUnit.SelectedValue, ddlLocation.SelectedValue, fromDate, toDate, txtSearchInvoiceNo.Text, "A", userInfo.userIDEntity, ddlType.SelectedValue)
            If ds Is Nothing OrElse ds.Tables.Count = 0 OrElse ds.Tables(0) Is Nothing OrElse ds.Tables(0).Rows.Count = 0 Then
                lblSearchError.Text = "No records found for the selected criteria - nothing to download."
                Return
            End If
            Dim table As DataTable = ds.Tables(0).Copy()
            'the grid shows Approved / Pending, not Y / N
            If table.Columns.Contains("desph_approved_yn") Then
                For Each r As DataRow In table.Rows
                    r("desph_approved_yn") = If(Convert.ToString(r("desph_approved_yn")) = "Y", "Approved", "Pending")
                Next
            End If

            Dim cols As New List(Of GridExcelExport.ExportColumn) From {
                New GridExcelExport.ExportColumn("S.No", Nothing, GridExcelExport.ColumnKind.SerialNo, 7),
                New GridExcelExport.ExportColumn("Despatch Type", "despatch_type", GridExcelExport.ColumnKind.Text, 16),
                New GridExcelExport.ExportColumn("Source", "desph_desp_unit", GridExcelExport.ColumnKind.Text, 10),
                New GridExcelExport.ExportColumn("Region", "region", GridExcelExport.ColumnKind.Text, 9),
                New GridExcelExport.ExportColumn("Depot", "desph_desp_depot", GridExcelExport.ColumnKind.Text, 9),
                New GridExcelExport.ExportColumn("Name", "depotName", GridExcelExport.ColumnKind.Text, 26),
                New GridExcelExport.ExportColumn("Challan No.", "desph_challan_no", GridExcelExport.ColumnKind.Text, 12),
                New GridExcelExport.ExportColumn("Challan Date", "desph_challan_date", GridExcelExport.ColumnKind.Text, 14),
                New GridExcelExport.ExportColumn("SKU List", "skuList", GridExcelExport.ColumnKind.Text, 60),
                New GridExcelExport.ExportColumn("Vendor Invoice No", "vendor_invoice_no", GridExcelExport.ColumnKind.Text, 20),
                New GridExcelExport.ExportColumn("Vendor Invoice Date", "vendor_invoice_dt", GridExcelExport.ColumnKind.Text, 14),
                New GridExcelExport.ExportColumn("GRN No", "GRN_No", GridExcelExport.ColumnKind.Text, 16),
                New GridExcelExport.ExportColumn("GRN Date", "GRN_Date", GridExcelExport.ColumnKind.Text, 14),
                New GridExcelExport.ExportColumn("SKU NOP (Pcs)", "sku_nop", GridExcelExport.ColumnKind.Number, 14),
                New GridExcelExport.ExportColumn("Approved/Pending", "desph_approved_yn", GridExcelExport.ColumnKind.Text, 16)
            }

            Dim filterLine As String = "From : " & fromDate.ToString(DateDisplayFormat) & "   To : " & toDate.ToString(DateDisplayFormat) &
                "   Type : " & If(ddlType.SelectedItem Is Nothing, "", ddlType.SelectedItem.Text) &
                "   Source : " & If(ddlUnit.SelectedValue = "", "All", ddlUnit.SelectedItem.Text) &
                "   Region : " & If(ddlRegion.SelectedValue = "", "All", ddlRegion.SelectedItem.Text) &
                "   Depot : " & If(ddlLocation.SelectedValue = "", "All", ddlLocation.SelectedItem.Text) &
                If(txtSearchInvoiceNo.Text.Trim() <> "", "   Vendor Invoice No : " & txtSearchInvoiceNo.Text.Trim(), "")

            GridExcelExport.Export(table, cols, "Vendor Challan List", filterLine, userInfo.userCompanyEntity,
                                   "Vendor_Challan_List", AppDomain.CurrentDomain.BaseDirectory, Response)
        Catch ex As Threading.ThreadAbortException
            'Response.End() - normal
        Catch ex As Exception
            Session(Constant.SessionKeys.ErrMessage) = Constant.ErrorMessages.ErrorExporttoExcel
            Server.Transfer("~/ExceptionPage.aspx")
        End Try
    End Sub

    'Modified-by MUKESH BHAGAT on 07-09-2026 : Results Per Page / pagination were present in the
    'markup but had no handlers - changing the page size did nothing and clicking a pager link
    'threw "PageIndexChanging which wasn't handled". Wired the same pattern as
    'UsrPrflListNewMod.aspx (ddlPageSize_SelectedIndexChanged + IndexChanging).
    Protected Sub ddlPageSize_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles ddlPageSize.SelectedIndexChanged
        gvChallanDetails.PageSize = Convert.ToInt32(ddlPageSize.SelectedValue)
        gvChallanDetails.PageIndex = 0
        BindGrid()
    End Sub

    'Protected Sub gvChallanDetails_IndexChanging(ByVal sender As Object, ByVal e As GridViewPageEventArgs) Handles gvChallanDetails.PageIndexChanging
    '    gvChallanDetails.PageIndex = e.NewPageIndex
    '    BindGrid()
    'End Sub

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
    '=====================================================================================
    'Modified-by MUKESH BHAGAT on 18-09-2026 : From Date - To Date search.
    'The Process Year / Process Month dropdowns (PopulateProcessYears + GetScreenDetails, which
    'filled them) are replaced by two HTML5 date inputs.
    '  Earliest date : 01-Jan of the oldest year in dbo.fin_year, read through the same
    '                  Common.GetFinYrDetails ([FinYr_Details_Get]) that fed the old dropdown - so
    '                  the calendar goes back exactly as far as the dropdown did (e.g. 2011) and a
    '                  new/removed year is still one master-data change. Process year = calendar
    '                  year of the process month (verified on despatch_hdr, 2012-2026), hence 01-Jan.
    '  Latest date   : today.
    '  Default range : first day of the current process month ([Unit_Dspatch_Get_Screen_Details],
    '                  as the dropdowns defaulted) up to today.
    '  Range cap     : MaxSearchRangeDays. The old screen could only ever load one month; without a
    '                  cap a 2011-to-today search would pull 15 years into the grid's in-memory paging.
    'The browser enforces min/max in its picker, validateChallanSearch() covers typed values, and
    'TryGetSearchDates() below is the authority - nothing reaches the SP unless it passes here.
    '=====================================================================================
    Private Const MaxSearchRangeDays As Integer = 366
    Private Const DateInputFormat As String = "yyyy-MM-dd"      'what <input type="date"> posts
    Private Const DateDisplayFormat As String = "dd/MM/yyyy"
    Private Const MinSearchDateKey As String = "MinSearchDate"

    Private Sub InitSearchDates()
        Dim today As Date = Date.Today
        ViewState(MinSearchDateKey) = GetMinSearchDate()
        Dim minDate As Date = CDate(ViewState(MinSearchDateKey))

        'default From = first day of the current process month
        Dim fromDate As Date = New Date(today.Year, today.Month, 1)
        Dim StockObj As New UnitDespatchClass
        Dim ScreenDS As DataSet = StockObj.GetSCreenDetails(userInfo.userBranchEntity)
        If (Not (ScreenDS Is Nothing) AndAlso ScreenDS.Tables.Count > 0 AndAlso Not (ScreenDS.Tables(0) Is Nothing) AndAlso ScreenDS.Tables(0).Rows.Count > 0) Then
            Dim processYear As Integer
            Dim processMonth As Integer
            If Integer.TryParse(Convert.ToString(ScreenDS.Tables(0).Rows(0)("year")).Trim(), processYear) AndAlso
               Integer.TryParse(Convert.ToString(ScreenDS.Tables(0).Rows(0)("month")).Trim(), processMonth) AndAlso
               processYear >= 1900 AndAlso processYear <= 9999 AndAlso processMonth >= 1 AndAlso processMonth <= 12 Then
                fromDate = New Date(processYear, processMonth, 1)
            End If
        End If
        'a process period that has been opened ahead of the calendar must not produce From > To
        If fromDate > today Then fromDate = New Date(today.Year, today.Month, 1)
        If fromDate < minDate Then fromDate = minDate

        txtFromDate.Text = fromDate.ToString(DateInputFormat, System.Globalization.CultureInfo.InvariantCulture)
        txtToDate.Text = today.ToString(DateInputFormat, System.Globalization.CultureInfo.InvariantCulture)
        ApplyDateLimits()
    End Sub

    'Oldest selectable date = 01-Jan of the smallest fin_year the Process Year dropdown used to list.
    'Falls back to 2010 - the same fallback Common.BindProcessYearDropdown uses - if the master
    'cannot be read, so the screen still opens.
    Private Function GetMinSearchDate() As Date
        Dim minYear As Integer = Integer.MaxValue
        Try
            Dim commonObj As New Common
            Dim ds As DataSet = commonObj.GetFinYrDetails(Constant.Common.Company, Constant.Common.ActiveStatus)
            If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0) IsNot Nothing Then
                For Each yearRow As DataRow In ds.Tables(0).Rows
                    Dim y As Integer
                    If Integer.TryParse(Convert.ToString(yearRow("fin_year")).Trim(), y) AndAlso y >= 1900 AndAlso y <= 9999 AndAlso y < minYear Then
                        minYear = y
                    End If
                Next
            End If
        Catch
            minYear = Integer.MaxValue
        End Try

        If minYear = Integer.MaxValue Then minYear = 2010
        Dim minDate As Date = New Date(minYear, 1, 1)
        'bad master data (a future-only year list) must not leave the calendar with min > max
        If minDate > Date.Today Then minDate = New Date(Date.Today.Year, 1, 1)
        Return minDate
    End Function

    Private Function CurrentMinSearchDate() As Date
        If ViewState(MinSearchDateKey) Is Nothing Then
            ViewState(MinSearchDateKey) = GetMinSearchDate()
        End If
        Return CDate(ViewState(MinSearchDateKey))
    End Function

    Private Sub ApplyDateLimits()
        Dim inv As System.Globalization.CultureInfo = System.Globalization.CultureInfo.InvariantCulture
        Dim minText As String = CurrentMinSearchDate().ToString(DateInputFormat, inv)
        Dim maxText As String = Date.Today.ToString(DateInputFormat, inv)

        txtFromDate.Attributes("min") = minText
        txtFromDate.Attributes("max") = maxText
        txtToDate.Attributes("min") = minText
        txtToDate.Attributes("max") = maxText
        txtToDate.Attributes("data-max-range-days") = MaxSearchRangeDays.ToString(inv)
    End Sub

    'Server-side validation of the search period. Returns False with a user message when the
    'posted values are missing, malformed, out of the allowed window or too wide.
    Private Function TryGetSearchDates(ByRef fromDate As Date, ByRef toDate As Date, ByRef message As String) As Boolean
        Dim inv As System.Globalization.CultureInfo = System.Globalization.CultureInfo.InvariantCulture
        Dim today As Date = Date.Today
        Dim minDate As Date = CurrentMinSearchDate()
        message = String.Empty

        If String.IsNullOrWhiteSpace(txtFromDate.Text) Then
            message = "Please select From Date."
            Return False
        End If
        If String.IsNullOrWhiteSpace(txtToDate.Text) Then
            message = "Please select To Date."
            Return False
        End If
        If Not Date.TryParseExact(txtFromDate.Text.Trim(), DateInputFormat, inv, System.Globalization.DateTimeStyles.None, fromDate) Then
            message = "From Date is not a valid date."
            Return False
        End If
        If Not Date.TryParseExact(txtToDate.Text.Trim(), DateInputFormat, inv, System.Globalization.DateTimeStyles.None, toDate) Then
            message = "To Date is not a valid date."
            Return False
        End If
        If fromDate < minDate Then
            message = "From Date cannot be earlier than " & minDate.ToString(DateDisplayFormat, inv) & "."
            Return False
        End If
        If toDate > today Then
            message = "To Date cannot be later than today (" & today.ToString(DateDisplayFormat, inv) & ")."
            Return False
        End If
        If fromDate > today Then
            message = "From Date cannot be later than today (" & today.ToString(DateDisplayFormat, inv) & ")."
            Return False
        End If
        If fromDate > toDate Then
            message = "From Date cannot be later than To Date."
            Return False
        End If
        Dim days As Integer = CInt((toDate - fromDate).TotalDays) + 1
        If days > MaxSearchRangeDays Then
            message = "Please search a period of at most " & MaxSearchRangeDays.ToString(inv) & " days (selected: " & days.ToString(inv) & ")."
            Return False
        End If
        Return True
    End Function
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

        If (ddlType.SelectedValue = "Depot") Then
            DepotDS = commonObj.Getdepotname(ddlRegion.SelectedValue)
        Else
            DepotDS = commonObj.Getdepotname_Vr1(ddlRegion.SelectedValue)
        End If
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
        'Modified-by MUKESH BHAGAT on 11-09-2026 : this screen needs a 100-rows option. The shared
        '"PageSize" key drives 19 other list pages, so a page-specific key "PageSizeVendorChallan"
        'is used here (falls back to "PageSize" if the new key is missing from Web.config).
        Dim configPagesize As String = ConfigurationManager.AppSettings.Get("PageSizeVendorChallan")
        If String.IsNullOrEmpty(configPagesize) Then
            configPagesize = ConfigurationManager.AppSettings.Get("PageSize")
        End If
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
        'Modified-by MUKESH BHAGAT on 08-09-2026 : the hard-coded 999 "show all" size is gone.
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
        CheckLogin()
        Dim DespatchDS As DataSet
        Dim DespatchObj As New UnitDespatchClassVr1
        'Modified-by MUKESH BHAGAT on 18-09-2026 : the search period comes from the From / To date
        'inputs. An invalid period never reaches the SP - the grid is emptied and the reason shown.
        Dim fromDate As Date
        Dim toDate As Date
        Dim periodError As String = String.Empty
        If Not TryGetSearchDates(fromDate, toDate, periodError) Then
            lblSearchError.Text = periodError
            gvChallanDetails.DataSource = Nothing
            gvChallanDetails.DataBind()
            btnAprove.Enabled = False
            hdnVclHasData.Value = "0"
            Return
        End If
        lblSearchError.Text = String.Empty

        'Modified-by MUKESH BHAGAT on 11-09-2026 : _Vr2 -> SP _vr4, adds GRN No / GRN Date / SKU NOP columns
        'Modified-by MUKESH BHAGAT on 18-09-2026 : _Vr3 -> SP _vr5, same columns, From / To date instead of year / month
        'Modified-by MUKESH BHAGAT on 28-09-2026 : _Vr4 -> SP _vr6, Challan No. search replaced by
        'Vendor Invoice No. (partial match done inside the SP)
        DespatchDS = DespatchObj.GetChallanDetails_Vr4(ddlUnit.SelectedValue, ddlLocation.SelectedValue, fromDate, toDate, txtSearchInvoiceNo.Text, "A", userInfo.userIDEntity, ddlType.SelectedValue)
        If (Not (DespatchDS Is Nothing) AndAlso DespatchDS.Tables.Count > 0 AndAlso Not (DespatchDS.Tables(0) Is Nothing) AndAlso DespatchDS.Tables(0).Rows.Count > 0) Then
            gvChallanDetails.PageIndex = 0
            gvChallanDetails.DataSource = FirstChallanPage(DespatchDS.Tables(0))
            gvChallanDetails.DataBind()
            btnAprove.Enabled = True
            hdnVclHasData.Value = "1"
            hdnVclPageSize.Value = gvChallanDetails.PageSize.ToString()
        Else
            gvChallanDetails.DataSource = Nothing
            gvChallanDetails.DataBind()
            btnAprove.Enabled = False
            hdnVclHasData.Value = "0"
        End If
        hdnVclUnit.Value = ddlUnit.SelectedValue
        hdnVclDepot.Value = ddlLocation.SelectedValue
        hdnVclFrom.Value = fromDate.ToString("yyyy-MM-dd")
        hdnVclTo.Value = toDate.ToString("yyyy-MM-dd")
        hdnVclInvoice.Value = txtSearchInvoiceNo.Text
        hdnVclType.Value = ddlType.SelectedValue
        hdnVclStatus.Value = ddlStatus.SelectedValue
        hdnVclHidePrint.Value = If(ddlType.SelectedValue = "Direct", "1", "0")
    End Sub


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

    Protected Sub gvDispatchAssignDtls_DataBound(ByVal sender As Object, ByVal e As System.Web.UI.WebControls.GridViewRowEventArgs) Handles gvDispatchAssignDtls.RowDataBound
        If (e.Row.RowType = DataControlRowType.DataRow) Then
            Dim lblQty As Label = e.Row.FindControl("lblSumofQty")
            Dim hdnSkuRate As HiddenField = e.Row.FindControl("hdnSkuRate")
            Dim hdnSkuGST As HiddenField = e.Row.FindControl("hdnSkuGST")
            Dim lblTotalRate As Label = e.Row.FindControl("lblTotalRate")

            Dim qty As Decimal = Val(lblQty.Text)
            Dim rate As Decimal = Val(hdnSkuRate.Value)
            Dim gst As Decimal = Val(hdnSkuGST.Value)
            Dim totalAmt As Decimal = qty * rate
            Dim totalAmtWithGST As Decimal = (totalAmt + ((totalAmt * gst) / 100))
            lblTotalRate.Text = totalAmtWithGST.ToString("0.00")
        End If
    End Sub
#End Region


    Protected Sub ddlType_SelectedIndexChanged(sender As Object, e As EventArgs)
        PopulateDepotName()
    End Sub

    Private Sub ShowDirectDispatchModal(ByVal challanId As String)
        txtInvoiceNo.ReadOnly = False
        txtInvoiceDate.Enabled = True
        txtTransporterName.ReadOnly = False
        txtLorryNo.ReadOnly = False
        txtWayBill.ReadOnly = False

        hdn_dispatchAssignHdr.Value = String.Empty
        txtInvoiceNo.Text = String.Empty
        txtInvoiceDate.Text = String.Empty
        txtTransporterName.Text = String.Empty
        txtLorryNo.Text = String.Empty
        txtWayBill.Text = String.Empty

        Dim ds As DataSet = New VendorDispatchClass().GetVendorDispatchAssignDetailsList(challanId)

        If (Not (ds Is Nothing) AndAlso ds.Tables.Count > 0 AndAlso Not (ds.Tables(0) Is Nothing) AndAlso ds.Tables(0).Rows.Count > 0) Then
            hdn_dispatchAssignHdr.Value = challanId
            gvDispatchAssignDtls.DataSource = ds.Tables(0)
            gvDispatchAssignDtls.DataBind()
        End If

        Dim total As Decimal = 0
        For i As Integer = 0 To gvDispatchAssignDtls.Rows.Count - 1
            Dim lblTotalRate As Label = gvDispatchAssignDtls.Rows(i).FindControl("lblTotalRate")
            If (lblTotalRate.Text = "") Then
                total = total + Convert.ToDecimal(0)
            Else
                total = total + Convert.ToDecimal(lblTotalRate.Text)
            End If
        Next
        lbltotalrateincgst.Text = total.ToString()

        If (Not (ds Is Nothing) AndAlso ds.Tables.Count > 0 AndAlso Not (ds.Tables(1) Is Nothing) AndAlso ds.Tables(1).Rows.Count > 0) Then
            txtTransporterName.Text = ds.Tables(1).Rows(0)("tm_transporter_name").ToString()
            txtpono.Text = ds.Tables(1).Rows(0)("ddrh_po_no").ToString()
        End If
        If (Not (ds Is Nothing) AndAlso ds.Tables.Count > 0 AndAlso Not (ds.Tables(2) Is Nothing) AndAlso ds.Tables(2).Rows.Count > 0) Then
            txtInvoiceNo.Text = Convert.ToString(ds.Tables(2).Rows(0)("ddah_vendor_invoice_no"))
            txtInvoiceDate.Text = Convert.ToString(ds.Tables(2).Rows(0)("ddah_vendor_invoice_date"))
            txtTransporterName.Text = Convert.ToString(ds.Tables(2).Rows(0)("ddah_transporter_name"))
            txtLorryNo.Text = Convert.ToString(ds.Tables(2).Rows(0)("ddah_vehicle_no"))
            txtWayBill.Text = Convert.ToString(ds.Tables(2).Rows(0)("ddah_waybill_no"))
            txtInvoiceNo.ReadOnly = True
            txtInvoiceDate.Enabled = False
            txtTransporterName.ReadOnly = True
            txtLorryNo.ReadOnly = True
            txtWayBill.ReadOnly = True
        End If

        ModalPopupExtender2.Show()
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

    Protected Sub btnVclView_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnVclView.Click
        If hdnVclViewId.Value <> "" Then ShowDirectDispatchModal(hdnVclViewId.Value)
    End Sub

    Protected Sub btnVclDownload_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnVclDownload.Click
        CheckLogin()
        If hdnVclDlName.Value = "" Then Exit Sub
        Dim genReportPath As String
        If hdnVclType.Value = "Direct" Then
            genReportPath = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\" & "Direct_Despatch_Docs" & "\"
        Else
            genReportPath = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\" & "Challan_Docs" & "\"
        End If
        DownloadDocument(genReportPath, hdnVclDlPath.Value & "\" & hdnVclDlName.Value, hdnVclDlName.Value)
    End Sub

    <System.Web.Script.Services.ScriptMethod()>
    <System.Web.Services.WebMethod(EnableSession:=True)>
    Public Shared Function GetMoreVendorChallans(ByVal pageIndex As Integer, ByVal pageSize As Integer, ByVal unit As String, ByVal depot As String, ByVal fromDate As String, ByVal toDate As String, ByVal invoiceNo As String, ByVal despatchType As String) As Object
        Dim rows As New List(Of Object)
        If System.Web.HttpContext.Current.Session(Constant.SessionKeys.UserInfo) Is Nothing Then Return New With {.rows = rows, .total = 0}
        Dim userInfo As VMSUserEntity = CType(System.Web.HttpContext.Current.Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
        If pageSize <= 0 Then pageSize = 15
        If pageIndex < 0 Then pageIndex = 0
        If userInfo.userGroupCodeEntity = "UNIT" Then unit = userInfo.userBranchEntity
        Dim fromValue As Date
        Dim toValue As Date
        If Not Date.TryParseExact(If(fromDate, String.Empty), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, fromValue) Then Return New With {.rows = rows, .total = 0}
        If Not Date.TryParseExact(If(toDate, String.Empty), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, toValue) Then Return New With {.rows = rows, .total = 0}
        Dim ds As DataSet = New UnitDespatchClassVr1().GetChallanDetails_Vr4(If(unit, String.Empty), If(depot, String.Empty), fromValue, toValue, If(invoiceNo, String.Empty), "A", userInfo.userIDEntity, If(despatchType, String.Empty))
        Dim total As Integer = 0
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0) IsNot Nothing Then
            total = ds.Tables(0).Rows.Count
            Dim start As Integer = pageIndex * pageSize
            Dim last As Integer = Math.Min(start + pageSize, total) - 1
            Dim i As Integer
            For i = start To last
                Dim dr As DataRow = ds.Tables(0).Rows(i)
                rows.Add(New With {
                    .serial = (i + 1).ToString(),
                    .despatchType = Convert.ToString(dr("despatch_type")),
                    .region = Convert.ToString(dr("region")),
                    .depot = Convert.ToString(dr("desph_desp_depot")),
                    .depotName = Convert.ToString(dr("depotName")),
                    .challanNo = Convert.ToString(dr("desph_challan_no")),
                    .challanDate = Convert.ToString(dr("desph_challan_date")),
                    .sku = Convert.ToString(dr("skuList")),
                    .invoiceNo = Convert.ToString(dr("vendor_invoice_no")),
                    .invoiceDate = Convert.ToString(dr("vendor_invoice_dt")),
                    .grnNo = Convert.ToString(dr("GRN_No")),
                    .grnDate = Convert.ToString(dr("GRN_Date")),
                    .skuNop = Convert.ToString(dr("sku_nop")),
                    .approved = Convert.ToString(dr("desph_approved_yn")),
                    .year = Convert.ToString(dr("desph_challan_fin_year")),
                    .month = Convert.ToString(dr("desph_process_month")),
                    .unit = Convert.ToString(dr("desph_desp_unit")),
                    .docPath = Convert.ToString(dr("doc_path")),
                    .orgName = Convert.ToString(dr("org_filename"))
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
    Public Shared Function PrepareVendorChallanPrint(ByVal unit As String, ByVal depot As String, ByVal year As String, ByVal challanNo As String) As Boolean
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
End Class
