Imports VMS.Web
Imports System.Data
Imports System.Data.SqlTypes
Imports System.IO
Imports VMS.DataAccess
Imports System.Data.SqlClient
Imports Microsoft.VisualBasic
Imports System.Security.Permissions
Imports Microsoft.Win32
Imports System.Globalization

Partial Class UnitDespatchPlanAddUpdateVr1
    Inherits System.Web.UI.Page

    'Modified-by MUKESH BHAGAT on 12-10-2026 : OCR flags for the page script come from the Support
    'Overrides table (SupportOverrides.aspx); the second argument is the default when no row exists.
    Protected ReadOnly Property OcrFailOpenJs() As String
        Get
            Return If(SupportOverrideClass.GetBool(SupportOverrideClass.OCR_FAIL_OPEN, True), "true", "false")
        End Get
    End Property

    Protected ReadOnly Property OcrValidationEnabledJs() As String
        Get
            Return If(SupportOverrideClass.GetBool(SupportOverrideClass.OCR_VALIDATION_ENABLED, True), "true", "false")
        End Get
    End Property

    Protected ReadOnly Property OcrApiTimeoutMsJs() As String
        Get
            Return SupportOverrideClass.GetInt(SupportOverrideClass.OCR_API_TIMEOUT_MS, 30000).ToString()
        End Get
    End Property

    'Modified-by MUKESH BHAGAT on 12-11-2026 : a NEW challan must carry the invoice copy. Between 09-Sep and 12-Nov-2026 321
    'challans were saved without one: a rejected bill and a page refresh clear the file box, and Submit used to go through with
    'no file. IsNewChallan is false while an existing challan is being edited (the button then reads "Update").
    Private submitHadInvoice As Boolean = False

    'Modified-by MUKESH BHAGAT on 12-11-2026 : submit error handling.
    'saveOk is True only after the transaction was really committed. Before this the page redirected to the challan
    'list after every submit, even when the insert had been rolled back, so a failed save looked like a successful one.
    Private saveOk As Boolean = False
    'Modified-by MUKESH BHAGAT on 30-12-2026 : for the message the challan list shows after a save (see SetSavedMessage).
    Private savedChallanNo As String = String.Empty
    Private ewayUploadFailed As Boolean = False
    Private saveErrorMsg As String = String.Empty

    'Modified-by MUKESH BHAGAT on 12-11-2026 : the "This Despatch" box is filled by the system (pending load) and a
    'cleared or odd value used to throw an InvalidCastException in InsertDetail. Blank / non-numeric now counts as 0,
    'the same way the browser script treats it. No quantity rule is added here (switched off on request).
    Private Function SafeQty(ByVal s As String) As Integer
        Dim d As Double = 0
        If Double.TryParse(If(s, String.Empty).Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.CurrentCulture, d) Then
            If d > Integer.MaxValue Then Return Integer.MaxValue
            If d < Integer.MinValue Then Return Integer.MinValue
            Return CInt(d)
        End If
        Return 0
    End Function

    'Modified-by MUKESH BHAGAT on 12-11-2026 : server-side required-field checks. The browser script (ValidateSubmit) can be
    'skipped (script off, direct post), and the server only re-checked site / PO / transporter / truck. Live data showed these
    'fields are always filled in normal use, so the checks below reject only entries that bypassed the browser rules.
    'Date text is accepted in exactly the two layouts FormatDate() understands (dd/MM/yyyy and yyyy-MM-dd).
    Private Function ParseUiDate(ByVal s As String, ByRef d As DateTime) As Boolean
        Return DateTime.TryParseExact(If(s, String.Empty).Trim(), New String() {"dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "yyyy-M-d"},
                                      System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, d)
    End Function

    'Returns the first problem found, or an empty string when everything required is present.
    Private Function RequiredFieldsError() As String
        Dim d As DateTime
        If String.IsNullOrWhiteSpace(txtChallanDt.Text) OrElse Not ParseUiDate(txtChallanDt.Text, d) Then
            Return "Please enter a valid Challan Date (dd/mm/yyyy)."
        End If
        If d.Date > DateTime.Today Then Return "Challan Date cannot be greater than today."

        If String.IsNullOrWhiteSpace(txtCenvatNo.Text) Then
            Return "Please enter the Vendor Invoice No."
        End If
        If String.IsNullOrWhiteSpace(txtCenvatDt.Text) OrElse Not ParseUiDate(txtCenvatDt.Text, d) Then
            Return "Please enter a valid Vendor Invoice Date (dd/mm/yyyy)."
        End If
        If d.Date > DateTime.Today Then Return "Vendor Invoice Date cannot be greater than today."

        'a value of 0 used to pass (it skipped the PO-rate check); the invoice value must be a real amount
        Dim inv As Decimal = 0
        If Not Decimal.TryParse(If(txtFinalInvoiceValue.Text, String.Empty).Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.CurrentCulture, inv) OrElse inv <= 0 Then
            Return "Please enter the Final Invoice Value (After Tax). It must be greater than 0."
        End If

        Dim anyDepot As Boolean = False
        For Each lstitm As ListItem In chkbxListLocation.Items
            If lstitm.Selected Then anyDepot = True : Exit For
        Next
        If Not anyDepot Then Return "Please select the depot."
        If String.IsNullOrEmpty(ddlDeliveryDepot.SelectedValue) Then Return "Please select the Invoicing Depot."
        Return String.Empty
    End Function

    'Server copy of the browser limit check (CheckMaxLimit). It mirrors the browser rule exactly so it cannot reject anything the
    'browser accepts: only ticked rows, only when the maximum-limit hidden value is a number, and only when pending load is not 0.
    'Origin: commit 2beef17 (23-07-2026, subhrajitmukherjee) in VMS_SOURCE_UAT, missing from the new source.
    Private Function DespatchLimitError() As String
        'New challans only: in edit mode the pending load already excludes this challan's own quantity, and the browser only
        'runs the check when the box is changed, so applying it on a plain edit could reject an unchanged line.
        If Not IsNewChallan() Then Return String.Empty
        Dim maxLimit As Double
        If Not Double.TryParse(If(hdnMaxDespLimit.Value, String.Empty).Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, maxLimit) Then Return String.Empty
        For i As Integer = 0 To gvSKUDetails.Rows.Count - 1
            Dim chk As CheckBox = TryCast(gvSKUDetails.Rows(i).FindControl("chkSelect"), CheckBox)
            Dim txt As TextBox = TryCast(gvSKUDetails.Rows(i).FindControl("txtThisDesp"), TextBox)
            Dim lbl As Label = TryCast(gvSKUDetails.Rows(i).FindControl("lblPendingLoad"), Label)
            If chk Is Nothing OrElse txt Is Nothing OrElse lbl Is Nothing OrElse Not chk.Checked Then Continue For
            Dim pending As Double, entered As Double
            If Not Double.TryParse(lbl.Text.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, pending) Then Continue For
            If Not Double.TryParse(txt.Text.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, entered) Then Continue For
            If entered < 0 Then Return "Despatch NOP cannot be negative."
            If pending <> 0 AndAlso entered > pending + (pending * maxLimit / 100.0R) Then Return "Despatch NOP Exceeds Maximum Limit"
        Next
        Return String.Empty
    End Function

    'True when this challan already has a stored invoice copy. A lookup problem returns True so that a database hiccup can
    'never block an edit; the rule only blocks when the lookup worked and found nothing.
    Private Function ChallanHasInvoiceDocument() As Boolean
        Try
            Dim n As Long
            If Not Long.TryParse(hdnChallanno.Value.Trim(), n) Then Return True
            Dim DocObj As New UnitDespatchClassVr1
            Dim ds As DataSet = DocObj.GetChallanTypedDocument(n, userInfo.userBranchEntity, "CHALLAN_DOC")
            If ds Is Nothing OrElse ds.Tables.Count = 0 Then Return True
            Return ds.Tables(0).Rows.Count > 0
        Catch
            Return True
        End Try
    End Function

    'Modified-by MUKESH BHAGAT on 30-12-2026 : freight read from the bill by the server - the PDF uploaded now or, while editing
    'without a new file, the copy stored with the challan. The stored file's location comes from the database, not from the
    'page's hidden fields. Nothing = could not be read, 0 = no freight on the bill.
    Private Const ServerFreightReadTimeoutMs As Integer = 100000

    Private Function ReadFreightFromBill() As Decimal?
        Try
            If Not SupportOverrideClass.GetBool(SupportOverrideClass.OCR_VALIDATION_ENABLED, True) Then Return Nothing

            Dim bytes As Byte() = Nothing
            Dim name As String = String.Empty
            If submitHadInvoice Then
                name = Path.GetFileName(sch_fld1.FileName)
                sch_fld1.PostedFile.InputStream.Position = 0
                Using ms As New MemoryStream()
                    sch_fld1.PostedFile.InputStream.CopyTo(ms)
                    bytes = ms.ToArray()
                End Using
                sch_fld1.PostedFile.InputStream.Position = 0          'the same file is saved further down
            Else
                Dim n As Long
                If Not Long.TryParse(hdnChallanno.Value.Trim(), n) Then Return Nothing
                Dim docDS As DataSet = New UnitDespatchClassVr1().GetChallanTypedDocument(n, userInfo.userBranchEntity, "CHALLAN_DOC")
                If docDS Is Nothing OrElse docDS.Tables.Count = 0 OrElse docDS.Tables(0).Rows.Count = 0 Then Return Nothing
                name = Convert.ToString(docDS.Tables(0).Rows(0)("doc_org_filename"))
                Dim fullPath As String = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\Challan_Docs\" &
                                         Convert.ToString(docDS.Tables(0).Rows(0)("doc_doc_path")) & "\" & name
                If Not File.Exists(fullPath) Then Return Nothing
                bytes = File.ReadAllBytes(fullPath)
            End If

            Server.ScriptTimeout = 300            'a scanned bill can take over a minute; the default request limit is 110 seconds
            Return InvoiceOcrExtractHandler.ReadFreight(bytes, name, ServerFreightReadTimeoutMs)
        Catch ex As Exception
            ErrorLog.Write(ex, "UnitDespatchPlanAddUpdateVr1.ReadFreightFromBill")
            Return Nothing
        End Try
    End Function

    'Shared message for an unexpected error while saving. The technical detail is added only when the site runs with
    'compilation debug="true"; production shows the generic text.
    Private Function SaveFailureText(ByVal ex As Exception) As String
        Dim msg As String = "The challan was NOT saved because of an unexpected error. Nothing has been saved - please check the entries and click Submit again. If it keeps happening, contact support."
        'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - the exception type/text is no longer added to the message
        '(not even with debug="true"); it is written to App_Data\Logs instead.
        If ex IsNot Nothing Then ErrorLog.Write(ex, "UnitDespatchPlanAddUpdateVr1.Save")
        Return msg
    End Function

    Private Function IsNewChallan() As Boolean
        Return hdnChallanno.Value.Trim() = String.Empty AndAlso Not String.Equals(btnSubmit.Text, Constant.GeneralMessages.btnUpdate, StringComparison.OrdinalIgnoreCase)
    End Function

    Protected ReadOnly Property IsNewChallanJs() As String
        Get
            Return If(IsNewChallan(), "true", "false")
        End Get
    End Property

    'A Submit that did not redirect failed a validation and the page is drawn again with an EMPTY file box (browsers never
    'refill a file input). Tell the user, so the next Submit is not sent without the invoice.
    Protected Sub Page_PreRender(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.PreRender
        If IsPostBack AndAlso submitHadInvoice Then
            ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "invReselect", "invoiceReselectNotice();", True)
        End If
    End Sub
    Dim Updatemode As Boolean = False
    Dim Aproved_yn As Boolean = False
    Dim userInfo As VMSUserEntity = New VMSUserEntity()

#Region "Page Load Event"
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        If Not IsPostBack Then
            TranspoterClearControl()
            txtTranspoterName.Enabled = False
            btnResetdealerDetails.Enabled = False
            txtTransporter.Enabled = True
            'Modified-by MUKESH BHAGAT on 20-08-2026 : restored Indent feature from old UAT source
            CheckLogin()
            hdnindentyn.Value = False

            lblErrorMessage.Text = String.Empty
            If Not Request.QueryString(Constant.SessionKeys.Challan_No) Is Nothing Then
                PopulateUpdateMode(Request.QueryString(Constant.SessionKeys.Challan_No), Request.QueryString(Constant.SessionKeys.Process_Year), Request.QueryString(Constant.SessionKeys.UnitCode))
                IsIndentAvailableForUnit(Request.QueryString(Constant.SessionKeys.UnitCode))
            Else
                IsIndentAvailableForUnit(userInfo.userBranchEntity)
                btnSubmit.Enabled = False
                btnDelete.Visible = False
                txtChallanDt.Text = DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture())
                txtCenvatDt.Text = DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture())
                'txtEwayBillDate.Text = DateTime.Now.ToString("yyyy-MM-dd")
                'txtValidUpto.Text = DateTime.Now.ToString("yyyy-MM-dd")
                GetScreenDetails()
                PopulateRegion()
                PopulateDepotName()
                PopulateDeliveryDepotName()
                PopulatePONo()
                PopulateSiteDetails()
                'Modified-by MUKESH BHAGAT on 24-08-2026 : reference GSTNs on first load
                PopulateGstnDetails()
                PageSizeDropdown()
            End If
            AddAttributes()
        End If
    End Sub
#End Region

#Region "Event Handler"
    'Modified-by MUKESH BHAGAT on 20-08-2026 : restored Indent feature from old UAT source
#Region "Check Indent Availability and Handle"
    Public Function IsIndentAvailableForUnit(ByVal unitCode As String) As Boolean
        Dim indentAvailable As Boolean = False
        Try
            Dim despatchObj As New UnitDespatchClass()

            indentAvailable = despatchObj.CheckIndentAvailable(unitCode)

            If indentAvailable Then
                hdnindentyn.Value = True
                ddlIndent.Enabled = True
                PopulateIndent()
            Else
                hdnindentyn.Value = False
                ddlIndent.Enabled = False
                ddlIndent.ClearSelection()
                'Modified-by MUKESH BHAGAT on 30-12-2026 : new challan only. While editing this runs after the saved challan has
                'been filled in, so it wiped the saved transporter and truck no for every unit that has no indents.
                If IsNewChallan() Then ClearIndentDetails()
            End If

        Catch ex As Exception
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - log the exception, show only a generic message.
            ErrorLog.Write(ex, "UnitDespatchPlanAddUpdateVr1.IsIndentAvailableForUnit")
            lblErrorMessage.Text = "Error while checking indent availability. " & ErrorLog.GenericMessage
            lblErrorMessage.ForeColor = Drawing.Color.Red
        End Try

        Return indentAvailable
    End Function

#End Region
    'Protected Sub ddlLocation_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles ddlLocation.SelectedIndexChanged
    '    PopulateProduct()
    '    PopulateDeliveryDepotName()
    '    ddlDeliveryDepot.SelectedValue = ddlLocation.SelectedValue
    '    PopulateSiteDetails()
    '    PopulatePONo()
    '    BindGrid()
    'End Sub
    Protected Sub ddlRegion_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles ddlRegion.SelectedIndexChanged
        PopulateDepotName()
        PopulateDeliveryDepotName()
        'ddlDeliveryDepot.SelectedValue = ddlLocation.SelectedValue
        PopulateProduct()
        PopulateSiteDetails()
        PopulatePONo()
    End Sub
    Protected Sub gvSKUDetails_RowCreated(ByVal sender As Object, ByVal e As System.Web.UI.WebControls.GridViewRowEventArgs) Handles gvSKUDetails.RowCreated

    End Sub
    Protected Sub gvStockDetails_RowDataBound(ByVal sender As Object, ByVal e As System.Web.UI.WebControls.GridViewRowEventArgs) Handles gvSKUDetails.RowDataBound
        If (e.Row.RowType = DataControlRowType.DataRow) Then
            Dim pageIdx As Integer = gvSKUDetails.PageIndex * ddlPageSize.SelectedValue
            e.Row.Cells(0).Text = pageIdx + (e.Row.RowIndex + 1)
            Dim chk As CheckBox = e.Row.FindControl("chkSelect")
            Dim txt As TextBox = e.Row.FindControl("txtThisDesp")
            Dim lbl As Label = e.Row.FindControl("lblPendingLoad")
            Dim lblTotalRate As Label = e.Row.FindControl("lblTotalRate")
            Dim txtLotNo As TextBox = e.Row.FindControl("txtLOT")
            Dim hdnSkuRate As HiddenField = e.Row.FindControl("hdnSkuRate")
            Dim hdnSkuGST As HiddenField = e.Row.FindControl("hdnSkuGST")
            Dim btnGo As Button = e.Row.FindControl("btnGo")

            txt.Attributes.Add("onKeyPress", "KeyPressNumeric();")
            txt.Attributes.Add("onblur", "CheckMaxLimit('" + txt.ClientID + "','" + lbl.ClientID + "','" & hdnSkuRate.ClientID & "','" & hdnSkuGST.ClientID & "','" & lblTotalRate.ClientID & "');")
            chk.Attributes.Add("onClick", "RowCheck('" & chk.ClientID & "','" & txt.ClientID & "','" & txtLotNo.ClientID & "','" & hdnSkuRate.ClientID & "','" & hdnSkuGST.ClientID & "','" & lblTotalRate.ClientID & "');")

            Dim rowView As DataRowView = CType(e.Row.DataItem, DataRowView)

            'If rowView("desph_approved_yn").ToString = "Y" Then
            '    btnGo.Enabled = False
            'Else
            '    btnGo.Enabled = True
            'End If


            If Updatemode = True Then
                If rowView("skuExist") = "Y" Then
                    chk.Checked = True
                    txt.Enabled = True
                    txt.Text = rowView("this_Despatch").ToString
                End If
                If CType(rowView("pendingLoad"), Integer) < 0 Then
                    txt.Text = "0"
                    e.Row.Cells(7).Text = "0"
                End If
            Else
                If CType(rowView("pendingLoad"), Integer) < 0 Then
                    txt.Text = "0"
                    e.Row.Cells(7).Text = "0"
                End If
            End If

            If chk.Checked = True Then
                Dim qty As Decimal = Val(txt.Text)
                Dim rate As Decimal = Val(hdnSkuRate.Value)
                Dim gst As Decimal = Val(hdnSkuGST.Value)
                Dim totalAmt As Decimal = qty * rate
                Dim totalAmtWithGST As Decimal = (totalAmt + ((totalAmt * gst) / 100))
                lblTotalRate.Text = totalAmtWithGST.ToString("0.00")
            Else
                lblTotalRate.Text = String.Empty
            End If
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
    End Sub
    Protected Sub ddlPageSize_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles ddlPageSize.SelectedIndexChanged
        gvSKUDetails.PageSize = Convert.ToInt16(ddlPageSize.SelectedValue)
        BindGrid()
    End Sub
    Protected Sub btnSubmit_Click(ByVal sender As Object, ByVal e As System.EventArgs) Handles btnSubmit.Click
        If Not btnSubmit.Enabled = False Then
            Dim chk As CheckBox
            Dim txtThisDesp As TextBox
            Dim hdnSkuRate As HiddenField
            Dim hdnSkuGST As HiddenField
            Dim ChkCount As Integer = 0
            Dim TotalRate As Decimal = 0
            Dim Obj As New UnitDespatchClassVr1
            Dim ds As DataSet = New DataSet()

            CheckLogin()

            'Modified-by MUKESH BHAGAT on 12-11-2026 : a NEW challan cannot be saved without the invoice copy. This is the
            'server-side rule behind the browser check, so it also holds when script is off or the file was lost on the way.
            'hdnInvoiceSelected = "Y" means the user had chosen a file earlier (a rejected bill or a refresh cleared it).
            Dim hasInvoice As Boolean = sch_fld1.HasFile AndAlso sch_fld1.PostedFile IsNot Nothing AndAlso sch_fld1.PostedFile.ContentLength > 0
            submitHadInvoice = hasInvoice
            If Not hasInvoice AndAlso IsNewChallan() Then
                Dim noFileMsg As String = If(String.Equals(hdnInvoiceSelected.Value, "Y", StringComparison.OrdinalIgnoreCase),
                    "The invoice file is no longer attached (a rejected bill or a page refresh clears it). Please select the invoice file again, then Submit.",
                    "Please upload the invoice copy (PDF) before saving the challan.")
                ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert(" & HttpUtility.JavaScriptStringEncode(noFileMsg, True) & ");", True)
                ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
                Exit Sub
            End If

            'Modified-by MUKESH BHAGAT on 12-11-2026 : editing a challan that has NO stored invoice copy needs the file too
            '(the challans saved without a document could otherwise be re-saved without one). A challan that already has its
            'copy can still be edited without a new file. If the lookup fails the edit is allowed.
            If Not hasInvoice AndAlso Not IsNewChallan() AndAlso Not ChallanHasInvoiceDocument() Then
                ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('This challan has no invoice copy on record. Please attach the invoice file (PDF) before saving.');", True)
                ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
                Exit Sub
            End If

            'Modified-by MUKESH BHAGAT on 12-11-2026 : server-side required fields (see RequiredFieldsError)
            Dim requiredErr As String = RequiredFieldsError()
            If Not String.IsNullOrEmpty(requiredErr) Then
                ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert(" & HttpUtility.JavaScriptStringEncode(requiredErr, True) & ");", True)
                ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
                Exit Sub
            End If

            ' Validation for Challan Date and Invoice Date
            'Dim challanDate As DateTime
            'Dim invoiceDate As DateTime
            'Dim currentDate As DateTime = DateTime.Now.Date

            'If Not DateTime.TryParse(txtChallanDt.Text, challanDate) Then
            '    ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('Invalid Challan Date.');", True)
            '    Exit Sub
            'End If

            'If Not DateTime.TryParse(txtCenvatDt.Text, invoiceDate) Then
            '    ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('Invalid Invoice Date.');", True)
            '    Exit Sub
            'End If

            '' Check if Challan Date or Invoice Date is greater than the current date
            'If challanDate > currentDate Then
            '    ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('Challan Date cannot be greater than the current date.');", True)
            '    Exit Sub
            'End If

            'If invoiceDate > currentDate Then
            '    ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('Invoice Date cannot be greater than the current date.');", True)
            '    Exit Sub
            'End If

            'Modified-by MUKESH BHAGAT on 17-09-2026 : highest GST % among the ticked rows - the rate
            'applied to the freight below.
            Dim maxGst As Decimal = 0

            For i As Integer = 0 To gvSKUDetails.Rows.Count - 1
                chk = gvSKUDetails.Rows(i).FindControl("chkSelect")
                txtThisDesp = gvSKUDetails.Rows(i).FindControl("txtThisDesp")
                hdnSkuRate = gvSKUDetails.Rows(i).FindControl("hdnSkuRate")
                hdnSkuGST = gvSKUDetails.Rows(i).FindControl("hdnSkuGST")

                If (chk.Checked = True) Then
                    ChkCount = ChkCount + 1
                    Dim total As Decimal = Val(txtThisDesp.Text) * Val(hdnSkuRate.Value)
                    TotalRate = TotalRate + (total + (total * Val(hdnSkuGST.Value / 100)))
                    If CDec(Val(hdnSkuGST.Value)) > maxGst Then maxGst = CDec(Val(hdnSkuGST.Value))
                End If
            Next

            'Modified-by MUKESH BHAGAT on 02-10-2026 : no SKU ticked used to fall through to the
            'Final Invoice Value check below with a Total Rate of 0.00, so the vendor got "Final
            'Invoice Value ... is higher than the Total Rate of 0.00" instead of being told to pick
            'a SKU (the "select atleast one SKU" message further down was never reached). Same
            'message, same behaviour, just raised before the rate check.
            If ChkCount = 0 Then
                ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('Please select atleast one SKU');", True)
                ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
                Exit Sub
            End If

            'Modified-by MUKESH BHAGAT on 12-11-2026 : server copy of the browser despatch-limit check (see DespatchLimitError)
            Dim limitErr As String = DespatchLimitError()
            If Not String.IsNullOrEmpty(limitErr) Then
                ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert(" & HttpUtility.JavaScriptStringEncode(limitErr, True) & ");", True)
                ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
                Exit Sub
            End If

            'Modified-by MUKESH BHAGAT on 17-09-2026 : freight. The bill total is SKU taxable + freight
            '+ GST (GST is charged on the freight too - verified on Soujanya bill DS2627102720: line items
            '1,033,524 + freight 15,708 = taxable 1,049,232, IGST 18% on that = 188,861.76, total
            '1,238,094). The SKU grid knows nothing about freight, so the OCR-read freight
            '(hdnOcrFreight, from tax.freight_amount) is added here at the highest ticked-row GST rate,
            'otherwise every invoice carrying freight fails the band check by freight + GST-on-freight.
            'Applied only when the bill was actually read (Y) or the user knowingly saved without
            'validation (S); an unverified submit never carries a freight value (the browser clears it).
            Dim ocrFreight As Decimal = 0
            Dim freightIncGst As Decimal = 0
            Dim ocrFlagForFreight As String = Convert.ToString(hdnOcrVerified.Value).Trim().ToUpperInvariant()
            If (ocrFlagForFreight = "Y" OrElse ocrFlagForFreight = "S") AndAlso
               Decimal.TryParse(Convert.ToString(hdnOcrFreight.Value), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, ocrFreight) AndAlso
               ocrFreight > 0 Then
                freightIncGst = ocrFreight + (ocrFreight * maxGst / 100)
                TotalRate = TotalRate + freightIncGst
            Else
                ocrFreight = 0
            End If

            Dim FinalInvoiceValue As Decimal = 0
            If txtFinalInvoiceValue.Text = "" Then
                FinalInvoiceValue = 0
            Else
                'Modified-by MUKESH BHAGAT on 12-11-2026 : was Convert.ToDecimal, which threw (error page) on text that is not a number
                If Not Decimal.TryParse(txtFinalInvoiceValue.Text.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.CurrentCulture, FinalInvoiceValue) Then
                    ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('Final Invoice Value is not a valid number. Please correct it and click Submit again.');", True)
                    txtFinalInvoiceValue.Focus()
                    ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
                    Exit Sub
                End If
            End If

            'Modified-by MUKESH BHAGAT on 14-09-2026 : this whole check used to be three separate
            'commented-out, unfinished attempts (dating back to SANTOSH KR, 08-03-2024, in the old
            'UAT source) - none of them were ever enabled, and the one that came closest (the
            'sign-based band check) had an off-by-boundary bug: it used Result > Value2 / Result <
            'Value1 (strict), so a difference of EXACTLY the configured limit was allowed through
            'instead of blocked. Rewritten as a single check using >= against the same
            '[Get_Final_Invoice_Value] LOV band (Value1/Value2, e.g. -5/5) - a difference that
            'reaches the limit is now blocked, not just one that exceeds it.
            Dim Result As Decimal = TotalRate - FinalInvoiceValue
            Dim Value1 As Decimal = 0
            Dim Value2 As Decimal = 0

            ds = Obj.GetFinalInvoiceValue()

            If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0) IsNot Nothing AndAlso ds.Tables(0).Rows.Count > 0 Then
                Value1 = Convert.ToDecimal(ds.Tables(0).Rows(0)("lov_value"))
                Value2 = Convert.ToDecimal(ds.Tables(0).Rows(1)("lov_value"))
            End If

            Dim lowerBound As Decimal = Math.Min(Value1, Value2)
            Dim upperBound As Decimal = Math.Max(Value1, Value2)

            'Modified-by MUKESH BHAGAT on 24-09-2026 : only the LOWER side of the band blocks now.
            'PO rates (Thinner especially) change often; a vendor who invoiced at the OLD, lower rate
            'keys a Final Invoice Value smaller than the grid total (Result positive, e.g. grid
            '19,46,969.98 vs invoice 19,20,058.99) and could not save, so the depot could not do the
            'GRN. Business asked to let such challans through for now. An invoice HIGHER than the
            'PO-rate total (Result <= lowerBound, vendor billing above PO rate) is still blocked.
            'The upperBound message / GridSummation() re-run below are unchanged for that case.
            '
            'Modified-by MUKESH BHAGAT on 30-09-2026 : the TEMPORARY, one-day exception for unit V02
            '(month-end SKU rate correction) that sat here was removed after 30-09-2026 - deployed to
            'production and used that day only, then reverted.
            '
            'Modified-by MUKESH BHAGAT on 01-10-2026 : re-added. V02 did not get the despatch challan
            'entered on 30-09-2026 (same month-end SKU rate correction, still unresolved), so the
            'challan still cannot save. Business asked for the same exception again, this time through
            '02-10-2026. Scoped to unit V02 and to 01-10-2026 through 02-10-2026 ONLY (date range, not
            'time-of-day) - it goes inert on its own from 03-10-2026 even if this block is not removed;
            'no other unit is exempted, and V02 itself is exempted only in this window, only on this
            'one check.
            'REMOVE this block once no longer needed - do not leave it in past 02-10-2026.
            '
            'Modified-by MUKESH BHAGAT on 12-10-2026 : the hard-coded unit + date window is replaced by
            'the Support Overrides page (SupportOverrides.aspx, table support_override_mstr, key
            'DESPATCH_INVOICE_LIMIT_BYPASS scoped to the unit with a Valid From / To). Support switches
            'it on and off without a deployment; the rule here is unchanged.
            Dim isTemporaryV02Exception As Boolean =
                SupportOverrideClass.IsActive(SupportOverrideClass.DESPATCH_INVOICE_LIMIT_BYPASS, userInfo.userBranchEntity)

            'Modified-by MUKESH BHAGAT on 30-12-2026 : no freight came from the browser (OCR timed out / failed, or an edit without
            'choosing the PDF again) and the invoice looks too high. A missing freight used to count as 0, which blocked correct
            'invoices. The server now reads the bill itself and checks again before rejecting.
            Dim freightUnreadNote As String = String.Empty
            If Result <= lowerBound AndAlso Not isTemporaryV02Exception AndAlso freightIncGst = 0 Then
                Dim billFreight As Decimal? = ReadFreightFromBill()
                If Not billFreight.HasValue Then
                    freightUnreadNote = "The freight could not be read from the invoice, so it is not included in the check below. " &
                        "If the invoice has freight, please choose the invoice PDF again and click " & btnSubmit.Text & " once.\n\n"
                ElseIf billFreight.Value > 0 Then
                    ocrFreight = billFreight.Value
                    freightIncGst = ocrFreight + (ocrFreight * maxGst / 100)
                    TotalRate = TotalRate + freightIncGst
                    Result = TotalRate - FinalInvoiceValue
                Else
                    freightUnreadNote = "No freight was found on the invoice.\n\n"
                End If
            End If

            If Result <= lowerBound AndAlso Not isTemporaryV02Exception Then
                'Modified-by MUKESH BHAGAT on 17-09-2026 : say when freight was included, so the user
                'can see why the grid footer total and this figure differ.
                Dim freightNote As String = If(freightIncGst > 0, " (incl. freight " & ocrFreight.ToString("N2") & " + GST " & maxGst.ToString("N2") & "% = " & freightIncGst.ToString("N2") & ")", "")
                ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('" & freightUnreadNote & "Final Invoice Value of " & FinalInvoiceValue.ToString("N2") & " is higher than the Total Rate (Incl. GST) of " & TotalRate.ToString("N2") & freightNote & " (difference " & Result.ToString("N2") & "). The invoice cannot exceed the PO-rate total by " & Math.Abs(lowerBound).ToString("N2") & " or more.');", True)
                txtFinalInvoiceValue.Focus()
                ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
                Exit Sub
            End If

            Dim invoiceExists As Integer = 0
            'Modified-by MUKESH BHAGAT on 31-08-2026 : in update mode the challan's own invoice
            'number is in the table already, so an unchanged number must not count as a
            'duplicate. A CHANGED number is still checked against every challan (correct -
            'this challan still holds its old number until the update is saved).
            Dim isOwnUnchangedInvoiceNo As Boolean =
                hdnChallanno.Value.Trim() <> String.Empty AndAlso
                String.Equals(txtCenvatNo.Text.Trim(), hdnOriginalInvoiceNo.Value.Trim(), StringComparison.OrdinalIgnoreCase)

            If Not isOwnUnchangedInvoiceNo Then
                Dim dscheck As DataSet = Obj.CheckInvoiceNumberExsists(lblYear.Text, txtCenvatNo.Text, userInfo.userIDEntity)

                If dscheck IsNot Nothing AndAlso dscheck.Tables.Count > 0 AndAlso dscheck.Tables(0).Rows.Count > 0 Then
                    invoiceExists = Convert.ToInt32(dscheck.Tables(0).Rows(0)("InvoiceExists"))
                End If
            End If

            If invoiceExists = 1 Then
                ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('Invoice number already exists. Please use a different number.');", True)
                Exit Sub
            End If

            'Modified-by MUKESH BHAGAT on 20-08-2026 : restored Indent feature from old UAT source
            If hdnindentyn.Value Then
                If String.IsNullOrEmpty(ddlIndent.SelectedValue) Then
                    ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('Please select an Indent since Indent Available is checked.');", True)
                    ddlIndent.Focus()
                    Exit Sub
                End If
            End If

            'Modified-by MUKESH BHAGAT on 10-12-2026 : the indent may have been used for this depot (another tab or user)
            'after the page was opened - check again before a NEW challan is saved.
            If hdnindentyn.Value AndAlso IsNewChallan() AndAlso Not IndentStillAvailable(ddlIndent.SelectedValue) Then
                ddlIndent.ClearSelection()
                PopulateIndent()
                ClearIndentDetails()
                ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('This indent is no longer available for the selected Invoicing Depot. Please select another indent.');", True)
                ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
                Exit Sub
            End If

            'Modified-by MUKESH BHAGAT on 24-08-2026 : invoice OCR gate.
            'A newly uploaded bill must have been read and matched by OCR (gross value +
            'invoice no/date). The browser sets hdnOcrVerified; this server-side check makes
            'sure the validation cannot be skipped by disabling script.
            'Modified-by MUKESH BHAGAT on 09-09-2026 : "S" is also accepted - the browser sets it when the
            'bill could not be validated (OCR service down / unreadable PDF) and the user explicitly
            'chose to save anyway after the warning. Only an unchecked submit ("N") is refused.
            'Modified-by MUKESH BHAGAT on 06-10-2026 : "S" is also set when COLOURANT_INV_AI fails
            'or does not answer within OCR_API_TIMEOUT_MS. Those saves are not blocked.
            If sch_fld1.HasFile Then
                Dim ocrFlag As String = Convert.ToString(hdnOcrVerified.Value).Trim().ToUpperInvariant()
                If ocrFlag <> "Y" AndAlso ocrFlag <> "S" Then
                    ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('The uploaded invoice has not been validated yet. Please click Submit again so it can be checked.');", True)
                    Exit Sub
                End If
            End If


            If Not (ddlSite.SelectedValue = String.Empty Or ddlPONo.SelectedValue = String.Empty Or txtTransporter.Text = String.Empty Or txtTruckNo.Text = String.Empty) Then

                If ChkCount > 0 Then
                    Dim isUpdate As Boolean = (btnSubmit.Text = Constant.GeneralMessages.btnUpdate)
                    If Not isUpdate Then

                        InsertDespatch()
                    Else
                        UpdateDespatch()
                    End If
                    'Modified-by MUKESH BHAGAT on 12-11-2026 : go to the list only when the challan was really saved. A rolled
                    'back or failed save now stays on this page with the reason, instead of redirecting as if it had worked.
                    If saveOk Then
                        SetSavedMessage(isUpdate)
                        Response.Redirect("UnitDespatchPlanListVr1.aspx")
                    Else
                        Dim failMsg As String = If(String.IsNullOrEmpty(saveErrorMsg), "The challan was NOT saved. Please check the entries and click Submit again.", saveErrorMsg)
                        ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert(" & HttpUtility.JavaScriptStringEncode(failMsg, True) & ");", True)
                        ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
                    End If
                Else
                    ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('Please select atleast one SKU');", True)
                    ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
                    'ScriptManager.RegisterStartupScript(Me, Me.GetType(), "ss", "<script>alert('Please select atleast one SKU')</script>", True)
                    'MsgBox("Please select atleast one SKU")
                End If

            Else
                ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "alert", "alert('Please enter all the details');", True)
                ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
                'ScriptManager.RegisterStartupScript(Me, Me.GetType(), "ss", "<script>alert('Please enter all the details')</script>", True)
                'MsgBox("Please enter all the details.")
            End If

        End If

    End Sub
    Protected Sub ddlAllSku_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles ddlAllSku.SelectedIndexChanged
        BindGrid()
    End Sub
    Protected Sub ddlProduct_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles ddlProduct.SelectedIndexChanged
        Dim s As String = ddlProduct.SelectedValue
        BindGrid()
    End Sub
    Protected Sub btnDelete_Click(ByVal sender As Object, ByVal e As System.EventArgs) Handles btnDelete.Click
        DeleteDespatchChallan()
        Response.Redirect("UnitDespatchPlanListVr1.aspx")
    End Sub
    Protected Sub ddlPONo_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles ddlPONo.SelectedIndexChanged
        BindGrid()
    End Sub
    Protected Sub ddlSite_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles ddlSite.SelectedIndexChanged
        PopulatePONo()
        'Modified-by MUKESH BHAGAT on 24-08-2026 : supplier GSTN follows the selected site
        PopulateGstnDetails()
        BindGrid()
    End Sub
    'Protected Sub ddlDeliveryDepot_SelectedIndexChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles ddlDeliveryDepot.SelectedIndexChanged
    '    PopulateSiteDetails()
    '    PopulatePONo()
    '    BindGrid()
    'End Sub
    Protected Sub btnResetdealerDetails_Click(sender As Object, e As EventArgs) Handles btnResetdealerDetails.Click
        TranspoterClearControl()
    End Sub
    Protected Sub chkApprovedTranspoterYN_CheckedChanged(sender As Object, e As EventArgs)
        TranspoterClearControl()
        txtTranspoterName.Enabled = False
        btnResetdealerDetails.Enabled = False
        txtTransporter.Enabled = True
        If chkApprovedTranspoterYN.Checked Then
            txtTranspoterName.Enabled = True
            btnResetdealerDetails.Enabled = True
            '  txtTransporter.Enabled = False
            txtTransporter.Attributes.Add("readonly", "readonly")
        End If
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
    Private Sub GetScreenDetails()
        CheckLogin()
        Dim ScreenDS As DataSet
        Dim StockObj As New UnitDespatchClass
        ScreenDS = StockObj.GetSCreenDetails(userInfo.userBranchEntity)
        If (Not (ScreenDS Is Nothing) AndAlso ScreenDS.Tables.Count > 0 AndAlso Not (ScreenDS.Tables(0) Is Nothing) AndAlso ScreenDS.Tables(0).Rows.Count > 0) Then
            lblYear.Text = ScreenDS.Tables(0).Rows(0)("year").ToString
            lblmonth.Text = ScreenDS.Tables(0).Rows(0)("month").ToString
            lblUnit.Text = ScreenDS.Tables(0).Rows(0)("unit").ToString
            hdnMaxDespLimit.Value = ScreenDS.Tables(0).Rows(0)("maxLimit").ToString
            hdnUnitOracleId.Value = ScreenDS.Tables(0).Rows(0)("unitOracleId").ToString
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
    'Modified-by MUKESH BHAGAT on 20-08-2026 : restored Indent feature from old UAT source
    Public Sub PopulateIndent()
        CheckLogin()
        Dim StockObj As New UnitDespatchClass
        Dim RegionDS As New DataSet
        Dim RegiontypeDS As DataSet = StockObj.GetPandoInvoice(ddlDeliveryDepot.SelectedValue, userInfo.userIDEntity, Val(hdnChallanno.Value), lblYear.Text)
        If Not (RegiontypeDS Is Nothing) Then
            ddlIndent.DataSource = RegiontypeDS
            ddlIndent.DataTextField = "indentIdDisplay"
            ddlIndent.DataValueField = "indentId"
            ddlIndent.DataBind()
            ddlIndent.Items.Insert(0, New ListItem("Select", "", True))
        Else
            ddlIndent.Items.Insert(0, New ListItem("Select", "", True))
        End If
    End Sub
    'Modified-by MUKESH BHAGAT on 10-12-2026 : same list the dropdown is filled from, read again at save time
    Private Function IndentStillAvailable(ByVal indentId As String) As Boolean
        Dim ds As DataSet = New UnitDespatchClass().GetPandoInvoice(ddlDeliveryDepot.SelectedValue, userInfo.userIDEntity, 0, lblYear.Text)
        If ds Is Nothing OrElse ds.Tables.Count = 0 Then Return False
        For Each dr As DataRow In ds.Tables(0).Rows
            If String.Equals(Convert.ToString(dr("indentId")), indentId, StringComparison.OrdinalIgnoreCase) Then Return True
        Next
        Return False
    End Function
    Public Sub PopulateDepotName()
        CheckLogin()
        chkbxListLocation.Items.Clear()
        Dim commonObj As New Common
        Dim DepotDS As New DataSet

        DepotDS = commonObj.Getdepotname(ddlRegion.SelectedValue)
        If (Not (DepotDS Is Nothing) AndAlso DepotDS.Tables.Count > 0 AndAlso Not (DepotDS.Tables(0) Is Nothing) AndAlso DepotDS.Tables(0).Rows.Count > 0) Then
            chkbxListLocation.DataSource = DepotDS.Tables(0)
            chkbxListLocation.DataTextField = "Depot_Name"
            chkbxListLocation.DataValueField = "depot_code"
            chkbxListLocation.DataBind()
            'chkbxListLocation.Items.Insert(0, New ListItem(Constant.Common.Selec, String.Empty, True))
        End If

    End Sub
    Public Sub PopulateDeliveryDepotName()
        CheckLogin()
        ddlDeliveryDepot.Items.Clear()
        Dim commonObj As New Common
        Dim DepotDS As New DataSet

        DepotDS = commonObj.Getdepotname(String.Empty)
        If (Not (DepotDS Is Nothing) AndAlso DepotDS.Tables.Count > 0 AndAlso Not (DepotDS.Tables(0) Is Nothing) AndAlso DepotDS.Tables(0).Rows.Count > 0) Then
            ddlDeliveryDepot.DataSource = DepotDS.Tables(0)
            ddlDeliveryDepot.DataTextField = "Depot_Name"
            ddlDeliveryDepot.DataValueField = "depot_code"
            ddlDeliveryDepot.DataBind()
            ddlDeliveryDepot.Items.Insert(0, New ListItem(Constant.Common.Selec, String.Empty, True))
        End If

    End Sub
    Private Sub PopulateProduct()
        CheckLogin()
        Dim DespatchDS As DataSet
        Dim DespatchObj As New UnitDespatchClass

        Dim strLocationCode As String = String.Empty

        For Each lstitm As ListItem In chkbxListLocation.Items
            If lstitm.Selected Then
                If strLocationCode.Length = 0 Then
                    strLocationCode = lstitm.Value
                Else
                    strLocationCode = lstitm.Value & "," & strLocationCode
                End If
            End If
        Next


        DespatchDS = DespatchObj.GetProductList(userInfo.userBranchEntity, strLocationCode, Constant.Common.ActiveStatus)
        If (Not (DespatchDS Is Nothing) AndAlso DespatchDS.Tables.Count > 0 AndAlso Not (DespatchDS.Tables(0) Is Nothing) AndAlso DespatchDS.Tables(0).Rows.Count > 0) Then
            ddlProduct.DataSource = DespatchDS
            ddlProduct.DataTextField = "descript"
            ddlProduct.DataValueField = "product"
            ddlProduct.DataBind()
            ddlProduct.Items.Insert(0, New ListItem("All", String.Empty, True))
        Else
            ddlProduct.Items.Clear()
            ddlProduct.Items.Insert(0, New ListItem("Select", 0, True))
        End If


    End Sub
    Private Sub BindGrid()
        CheckLogin()
        CheckPendingAproval()
        Dim DespatchDS As DataSet
        Dim DespatchObj As New UnitDespatchClassVr1


        Dim strLocationCode As String = String.Empty

        For Each lstitm As ListItem In chkbxListLocation.Items
            If lstitm.Selected Then
                If strLocationCode.Length = 0 Then
                    strLocationCode = lstitm.Value
                Else
                    strLocationCode = lstitm.Value & "," & strLocationCode
                End If
            End If
        Next


        DespatchDS = DespatchObj.GetSKUDetails(ddlProduct.SelectedValue, ddlAllSku.SelectedValue, Constant.Common.ActiveStatus, userInfo.userBranchEntity, ddlDeliveryDepot.SelectedValue, ddlPONo.SelectedValue, IIf(ddlSite.SelectedValue = String.Empty, 0, ddlSite.SelectedValue), strLocationCode) '' ddlLocation.SelectedValue
        If (Not (DespatchDS Is Nothing) AndAlso DespatchDS.Tables.Count > 0 AndAlso Not (DespatchDS.Tables(0) Is Nothing) AndAlso DespatchDS.Tables(0).Rows.Count > 0) Then
            gvSKUDetails.DataSource = DespatchDS
            gvSKUDetails.DataBind()
            btnSubmit.Enabled = True
            hdnNoMaster.Value = DespatchDS.Tables(0).Rows(0)("nomaster")

        Else
            gvSKUDetails.DataSource = DespatchDS
            gvSKUDetails.DataBind()
            btnSubmit.Enabled = False
        End If
        ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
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
        ddlPageSize.Items.Insert(0, New ListItem("999", 999, True))
        gvSKUDetails.PageSize = ddlPageSize.SelectedValue
    End Sub
    'Modified-by MUKESH BHAGAT on 20-08-2026 : formats a DB datetime value for an HTML5 date input (yyyy-MM-dd);
    'returns empty for NULL / SqlDateTime.MinValue (1753-01-01) so the input shows blank instead of a junk date
    'Modified-by MUKESH BHAGAT on 30-12-2026 : was ToHtml5Date. The procedure returns the date as dd/MM/yyyy text, which IsDate /
    'Convert.ToDateTime read with the server's culture: on a US-English server 22/12/2026 came out blank and 05/12/2026 became
    '12 May, and the next Update saved that. The text is now always read as day/month/year and shown as dd/MM/yyyy.
    Private Function ToUiDate(ByVal value As Object) As String
        If value Is Nothing OrElse IsDBNull(value) Then Return String.Empty
        Dim dt As DateTime
        If TypeOf value Is DateTime Then
            dt = CType(value, DateTime)
        ElseIf Not ParseUiDate(Convert.ToString(value), dt) Then
            Return String.Empty
        End If
        If dt.Year <= 1753 Then Return String.Empty
        Return dt.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture)
    End Function

    Public Function FormatDate(ByVal stringdate As String) As SqlDateTime
        If Not (stringdate = String.Empty) Then
            'Modified-by MUKESH BHAGAT on 20-08-2026 : txtEwayBillDate / txtValidUpto are HTML5 date inputs
            '(TextMode="Date") and post yyyy-MM-dd; the original Split("/") parser crashed on them.
            'Added the yyyy-MM-dd branch using the same pattern as TestCaseResultEntry.FormatDate.
            If stringdate.Contains("-") Then
                Dim ddateIso As String() = stringdate.Split("-")
                Dim yyyyIso As Integer = System.Convert.ToInt32(ddateIso(0))
                Dim mmIso As Integer = System.Convert.ToInt32(ddateIso(1))
                Dim ddIso As Integer = System.Convert.ToInt32(ddateIso(2))
                Dim dtIso As DateTime = New DateTime(yyyyIso, mmIso, ddIso)
                dtIso = FormatDateTime(dtIso, DateFormat.LongDate)
                Return dtIso
            End If

            Dim ddate As String() = stringdate.Split("/")
            Dim arrlist As New ArrayList
            Dim index As Integer = 0

            While index <= ddate.Length - 1
                arrlist.Add(ddate(index))
                System.Math.Min(System.Threading.Interlocked.Increment(index), index - 1)
            End While
            Dim dd As Integer = System.Convert.ToInt32(arrlist.Item(0))
            Dim mm As Integer = System.Convert.ToInt32(arrlist.Item(1))
            Dim yyyy As Integer = System.Convert.ToInt32(arrlist.Item(2))

            Dim dt As DateTime = New DateTime(yyyy, mm, dd)
            dt = FormatDateTime(dt, DateFormat.LongDate)

            Return dt
        End If
    End Function
    Public Sub AddAttributes()
        btnSubmit.Attributes.Add("onClick", "return ValidateSubmit();")
        'txtEwayBillDate.Attributes.Add("readonly", "readonly")
        'txtValidUpto.Attributes.Add("readonly", "readonly")

    End Sub
    Public Sub PopulatePONo()
        CheckLogin()
        ddlPONo.Items.Clear()
        Dim commonObj As New UnitDespatchClassVr1
        Dim DepotDS As New DataSet

        If Not String.IsNullOrEmpty(ddlDeliveryDepot.SelectedValue) And Not String.IsNullOrEmpty(ddlSite.SelectedValue) Then
            DepotDS = commonObj.GetPONo(ddlDeliveryDepot.SelectedValue, userInfo.userBranchEntity, IIf(ddlSite.SelectedValue = String.Empty, 0, ddlSite.SelectedValue))
            If (Not (DepotDS Is Nothing) AndAlso DepotDS.Tables.Count > 0 AndAlso Not (DepotDS.Tables(0) Is Nothing) AndAlso DepotDS.Tables(0).Rows.Count > 0) Then
                ddlPONo.DataSource = DepotDS.Tables(0)
                ddlPONo.DataTextField = "pm_po_no"
                ddlPONo.DataValueField = "pm_po_no"
                ddlPONo.DataBind()

            End If
            ddlPONo.Items.Insert(0, New ListItem(Constant.Common.Selec, String.Empty, True))
        End If
    End Sub
    Public Sub PopulateSiteDetails()
        CheckLogin()
        ddlSite.Items.Clear()
        Dim commonObj As New UnitDespatchClassVr1
        Dim DepotDS As New DataSet

        DepotDS = commonObj.GetSiteNameList(userInfo.userBranchEntity, ddlDeliveryDepot.SelectedValue, userInfo.userIDEntity) ''ddlLocation|PS|23-DEC-2020|AS per Sandeep Sir logic
        If (Not (DepotDS Is Nothing) AndAlso DepotDS.Tables.Count > 0 AndAlso Not (DepotDS.Tables(0) Is Nothing) AndAlso DepotDS.Tables(0).Rows.Count > 0) Then
            ddlSite.DataSource = DepotDS.Tables(0)
            ddlSite.DataTextField = "vendor_site_code"
            ddlSite.DataValueField = "vendor_site_id"
            ddlSite.DataBind()

            If (DepotDS.Tables(0).Rows.Count = 1) Then
                ddlSite.SelectedValue = Convert.ToString(DepotDS.Tables(0).Rows(0)("vendor_site_id"))
                PopulatePONo()
            End If

        End If
        ddlSite.Items.Insert(0, New ListItem(Constant.Common.Selec, String.Empty, True))

    End Sub

    'Modified-by MUKESH BHAGAT on 24-08-2026 : reference GSTNs shown on the despatch screen -
    'invoicing depot GSTN from the depot master, supplier GSTN from the selected site.
    'Written defensively: a missing column or row must never break the despatch entry screen.
    Public Sub PopulateGstnDetails()
        Try
            txtDepotGstn.Text = String.Empty
            txtSupplierGstn.Text = String.Empty

            ' ---- invoicing depot GSTN ----
            ' Modified-by MUKESH BHAGAT on 27-08-2026 : read directly from MSTRDB.dbo.mstr_org
            ' (org_code = depot code, column org_gstn_no) through the dedicated SP
            ' [Get_Depot_Gstn]. The earlier route via [Get_DepotDetails] depended on that SP
            ' returning a GSTN_No column, which not every environment's copy does.
            If Not String.IsNullOrEmpty(ddlDeliveryDepot.SelectedValue) Then
                Dim depotObj As New UnitDespatchClassVr1
                Dim depotDS As DataSet = depotObj.GetDepotGstn(ddlDeliveryDepot.SelectedValue)
                If (Not (depotDS Is Nothing) AndAlso depotDS.Tables.Count > 0 AndAlso Not (depotDS.Tables(0) Is Nothing) AndAlso depotDS.Tables(0).Rows.Count > 0) Then
                    If depotDS.Tables(0).Columns.Contains("org_gstn_no") Then
                        txtDepotGstn.Text = Convert.ToString(depotDS.Tables(0).Rows(0)("org_gstn_no"))
                    End If
                End If
            End If

            ' ---- supplier GSTN : belongs to the SITE, not to the unit ----
            ' Modified-by MUKESH BHAGAT on 26-08-2026 : the GST registration is held against the
            ' vendor site in RFQDB.MSTR.vendor_site_dtls.gst_number. The site is whichever one is
            ' selected in ddlSite (its value is vendor_site_id); when nothing is selected yet the
            ' SP falls back to the site mapped to the logged-in user in
            ' dbo.user_applicable_site_dtls. This replaces the earlier vendor_mstr approach.
            Dim siteId As Integer = 0
            If Not String.IsNullOrEmpty(ddlSite.SelectedValue) Then
                Integer.TryParse(ddlSite.SelectedValue, siteId)
            End If

            Dim gstObj As New UnitDespatchClassVr1
            Dim gstDS As DataSet = gstObj.GetSupplierGstnBySite(siteId, userInfo.userIDEntity)
            If (Not (gstDS Is Nothing) AndAlso gstDS.Tables.Count > 0 AndAlso Not (gstDS.Tables(0) Is Nothing) AndAlso gstDS.Tables(0).Rows.Count > 0) Then
                If gstDS.Tables(0).Columns.Contains("gst_number") Then
                    txtSupplierGstn.Text = Convert.ToString(gstDS.Tables(0).Rows(0)("gst_number"))
                End If
            End If
        Catch ex As Exception
            ' reference information only - never block the despatch screen
            txtDepotGstn.Text = String.Empty
            txtSupplierGstn.Text = String.Empty
        End Try
    End Sub
    Private Function TotalKg() As Integer
        Dim chk As CheckBox
        Dim txt As TextBox
        Dim hdnUom, hdnVol As HiddenField
        Dim total As Decimal = 0
        For i As Integer = 0 To gvSKUDetails.Rows.Count - 1
            chk = gvSKUDetails.Rows(i).FindControl("chkSelect")
            txt = gvSKUDetails.Rows(i).FindControl("txtThisDesp")
            hdnUom = gvSKUDetails.Rows(i).FindControl("hdnUom")
            hdnVol = gvSKUDetails.Rows(i).FindControl("hdnVol")
            If chk.Checked Then
                If hdnUom.Value = "K" Or hdnUom.Value = "G" Then
                    total += CType(txt.Text, Integer) * hdnVol.Value
                End If
            End If
        Next
        Return total
    End Function
    Private Function TotalLtr() As Integer
        Dim chk As CheckBox
        Dim txt As TextBox
        Dim hdnUom, hdnVol As HiddenField
        Dim total As Decimal = 0
        For i As Integer = 0 To gvSKUDetails.Rows.Count - 1
            chk = gvSKUDetails.Rows(i).FindControl("chkSelect")
            txt = gvSKUDetails.Rows(i).FindControl("txtThisDesp")
            hdnUom = gvSKUDetails.Rows(i).FindControl("hdnUom")
            hdnVol = gvSKUDetails.Rows(i).FindControl("hdnVol")
            If chk.Checked Then
                If hdnUom.Value = "ML" Or hdnUom.Value = "L" Then
                    total += CType(txt.Text, Integer) * hdnVol.Value
                End If
            End If
        Next
        Return total

    End Function
    Private Sub InsertDespatch()
        CheckLogin()
        Dim DespatchObj As New UnitDespatchClassVr1
        Dim hdrEntity As New DespatchHeaderEntity
        Dim numRowsAffected, GetChallanId As Integer
        Dim sqlConn As New SqlConnection
        Dim sqlTrans As SqlTransaction
        'Modified-by MUKESH BHAGAT on 12-11-2026 : submit error handling (see saveOk). Any error below rolls the
        'transaction back, closes the connection and keeps the user on the page with a message. Before this an error
        'left the transaction open (locks on despatch_hdr / despatch_dtl) and the page still redirected as if saved.
        Dim committed As Boolean = False
        saveOk = False
        saveErrorMsg = String.Empty

        sqlConn = DBFactory.GetHelper.OpenConnection()
        sqlTrans = sqlConn.BeginTransaction()
        Try

            Dim strLocationCode As String = String.Empty


            For Each lstitm As ListItem In chkbxListLocation.Items
                If lstitm.Selected Then
                    If strLocationCode.Length = 0 Then
                        strLocationCode = lstitm.Value
                    Else
                        strLocationCode = lstitm.Value & "," & strLocationCode
                    End If
                End If
            Next

            'Dim cenvatDtt As DateTime = DateTime.ParseExact(txtCenvatDt.Text, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)

            'Dim cenvatDt As String = cenvatDtt.ToString("dd/MM/yyyy")

            'Dim challanDtt As DateTime = DateTime.ParseExact(txtChallanDt.Text, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)

            'Dim challanDt As String = challanDtt.ToString("dd/MM/yyyy")

            'Dim ewayDtt As DateTime = DateTime.ParseExact(txtEwayBillDate.Text, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)

            'Dim ewayDt As String = ewayDtt.ToString("dd/MM/yyyy")

            'Dim validToDtt As DateTime = DateTime.ParseExact(txtValidUpto.Text, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)

            'Dim validToDt As String = validToDtt.ToString("dd/MM/yyyy")

            hdrEntity.DespUnit = userInfo.userBranchEntity
            'hdrEntity.DespDepot = ddlLocation.SelectedValue
            hdrEntity.DespDepot = strLocationCode
            hdrEntity.ChallanFinYear = Trim(lblYear.Text)
            hdrEntity.ChallanDate = FormatDate(txtChallanDt.Text)
            hdrEntity.TotalLtr = TotalLtr()
            hdrEntity.TotalKg = TotalKg()
            hdrEntity.TransporterName = txtTransporter.Text.Trim
            hdrEntity.TruckNo = txtTruckNo.Text.Trim
            hdrEntity.ExciseGpNo = txtCenvatNo.Text.Trim
            hdrEntity.ExciseGpDt = FormatDate(txtCenvatDt.Text)
            hdrEntity.CreatedUser = userInfo.userIDEntity
            hdrEntity.ActiveStatus = Constant.Common.ActiveStatus
            hdrEntity.ProcessMonth = lblmonth.Text
            hdrEntity.RoadPermitNo = txtRoadPermitNo.Text.Trim
            hdrEntity.po_no = ddlPONo.SelectedValue
            hdrEntity.site_name = Convert.ToString(ddlSite.SelectedItem)
            hdrEntity.delivery_depot = ddlDeliveryDepot.SelectedValue
            hdrEntity.InvoiceValue = Val(txtFinalInvoiceValue.Text)

            hdrEntity.EWayBillNo = txtEwayBillNo.Text.Trim
            hdrEntity.EwayBillDt = IIf(txtEwayBillDate.Text <> String.Empty, FormatDate(txtEwayBillDate.Text), SqlDateTime.MinValue)
            hdrEntity.ValidUptoDt = IIf(txtValidUpto.Text <> String.Empty, FormatDate(txtValidUpto.Text), SqlDateTime.MinValue)

            'Modified-by MUKESH BHAGAT on 20-08-2026 : restored Indent feature from old UAT source
            'hdrEntity.ThirdPartyIndentYn = If(chkIndentAvailable.Checked, "Y", "N")
            hdrEntity.ThirdPartyIndent = ddlIndent.SelectedValue

            If String.IsNullOrEmpty(ddlSite.SelectedValue) Then
                lblErrorMessage.Text = "Please select site name."
                Exit Sub
            End If
            hdrEntity.SiteId = ddlSite.SelectedValue
            If Not String.IsNullOrEmpty(hdnTranspoterId.Value) Then
                hdrEntity.TranspoterId = Convert.ToInt32(hdnTranspoterId.Value)
            End If

            GetChallanId = DespatchObj.InsertDespHeader_Vr1(sqlConn, sqlTrans, hdrEntity)
            'GetChallanId = 45169
            InsertDocument(GetChallanId, userInfo.userIDEntity, userInfo.userBranchEntity, sqlConn, sqlTrans)
            If (GetChallanId > 0) Then
                InsertDetail(GetChallanId, sqlConn, sqlTrans)
                'InsertDetail rolls the transaction back itself on some failures ("Line num should not be blank"); a
                'completed transaction has no Connection, and Commit() on it used to throw.
                If sqlTrans.Connection Is Nothing Then
                    If String.IsNullOrEmpty(saveErrorMsg) Then saveErrorMsg = "The challan lines could not be saved. Nothing has been saved."
                    Exit Sub
                End If
                sqlTrans.Commit()
                committed = True
                saveOk = True
                If sqlConn IsNot Nothing Then
                    sqlConn.Close()
                End If
                'Modified-by MUKESH BHAGAT on 24-08-2026 : optional E-Way bill document
                'Modified-by MUKESH BHAGAT on 26-08-2026 : moved after the commit - the E-Way bill
                'is optional and must never be able to roll back a challan that is already saved.
                Try
                    savedChallanNo = GetChallanId.ToString()
                    SaveEwayBillDocument(GetChallanId)
                Catch exEway As System.Threading.ThreadAbortException
                    Throw
                Catch exEway As Exception
                    'challan is already committed; the optional e-way bill file must not turn this into a failed save
                End Try
            Else
                sqlTrans.Rollback()
                If sqlConn IsNot Nothing Then
                    sqlConn.Close()
                End If
                saveErrorMsg = "The challan could not be saved (no challan number was generated). Nothing has been saved."
            End If
        Catch tae As System.Threading.ThreadAbortException
            Throw
        Catch ex As Exception
            If Not committed Then
                saveOk = False
                saveErrorMsg = SaveFailureText(ex)
            End If
        Finally
            Try
                If sqlTrans IsNot Nothing AndAlso sqlTrans.Connection IsNot Nothing Then sqlTrans.Rollback()
            Catch
            End Try
            Try
                If sqlConn IsNot Nothing AndAlso sqlConn.State <> ConnectionState.Closed Then sqlConn.Close()
            Catch
            End Try
        End Try
    End Sub
    Private Sub InsertDetail(ByVal ChallanId As Integer, ByVal sqlConn As SqlConnection, ByVal sqlTrans As SqlTransaction)
        CheckLogin()
        Dim DespatchObj As New UnitDespatchClassVr1
        Dim dtlEntity As New DespatchDetailEntity
        Dim numRowsAffected As Integer = 0
        Dim chk As CheckBox
        Dim txt As TextBox
        Dim hdnUom, hdnVol, hdnDay, hdnLineNum, hdnDepot, hdnSkuRate, hdnSkuGST As HiddenField
        Dim txtLot As TextBox
        Dim lblTotalRate As Label
        Dim total As Integer = 0

        Try

            For i As Integer = 0 To gvSKUDetails.Rows.Count - 1
                chk = gvSKUDetails.Rows(i).FindControl("chkSelect")

                txt = gvSKUDetails.Rows(i).FindControl("txtThisDesp")
                hdnUom = gvSKUDetails.Rows(i).FindControl("hdnUom")
                hdnVol = gvSKUDetails.Rows(i).FindControl("hdnVol")
                hdnDay = gvSKUDetails.Rows(i).FindControl("hdnTransitDay")
                hdnLineNum = gvSKUDetails.Rows(i).FindControl("hdnLineNum")
                hdnDepot = gvSKUDetails.Rows(i).FindControl("hdnDepotCode")
                hdnSkuRate = gvSKUDetails.Rows(i).FindControl("hdnSkuRate")
                hdnSkuGST = gvSKUDetails.Rows(i).FindControl("hdnSkuGST")
                lblTotalRate = gvSKUDetails.Rows(i).FindControl("lblTotalRate")
                Dim lblPendingLoad As Label = gvSKUDetails.Rows(i).FindControl("lblPendingLoad")

                txtLot = gvSKUDetails.Rows(i).FindControl("txtLOT")

                'Dim strLocationCode As String = String.Empty

                'For Each lstitm As ListItem In chkbxListLocation.Items
                '    If lstitm.Selected Then
                '        If strLocationCode.Length = 0 Then
                '            strLocationCode = lstitm.Value
                '        Else
                '            strLocationCode = lstitm.Value & "," & strLocationCode
                '        End If
                '    End If
                'Next

                If chk.Checked Then
                    dtlEntity.DespUnit = userInfo.userBranchEntity
                    'dtlEntity.DespDepot = ddlLocation.SelectedValue
                    dtlEntity.DespDepot = hdnDepot.Value

                    dtlEntity.ChallanFinYear = lblYear.Text.Trim
                    dtlEntity.ChallanNo = ChallanId
                    dtlEntity.ChallanDate = FormatDate(txtChallanDt.Text.Trim)
                    dtlEntity.Srl = i + 1
                    dtlEntity.SkuCode = gvSKUDetails.Rows(i).Cells(3).Text.Trim
                    dtlEntity.SkuUom = hdnUom.Value
                    'Modified-by MUKESH BHAGAT on 12-11-2026 : was CType(txt.Text.Trim, Integer), which threw on a blank value
                    dtlEntity.DespNop = SafeQty(txt.Text)
                    dtlEntity.SkuVol = hdnVol.Value
                    dtlEntity.AutoIndent = gvSKUDetails.Rows(i).Cells(6).Text.Trim
                    dtlEntity.DepotIndent = gvSKUDetails.Rows(i).Cells(7).Text.Trim
                    dtlEntity.IndentTotal = (dtlEntity.AutoIndent + dtlEntity.DepotIndent)
                    dtlEntity.DespatchToDate = gvSKUDetails.Rows(i).Cells(8).Text.Trim
                    dtlEntity.PendingLoad = lblPendingLoad.Text.Trim
                    dtlEntity.CreatedUser = userInfo.userIDEntity
                    dtlEntity.ActiveStatus = Constant.Common.ActiveStatus
                    dtlEntity.ProcessMonth = lblmonth.Text
                    dtlEntity.TransitTill = DateAdd(DateInterval.Day, CType(hdnDay.Value, Double), dtlEntity.ChallanDate)
                    dtlEntity.lot_no = txtLot.Text.Trim()
                    dtlEntity.Po_Rate = Val(hdnSkuRate.Value)
                    dtlEntity.Sku_Gst = Val(hdnSkuGST.Value)
                    If Not String.IsNullOrEmpty(hdnLineNum.Value.Trim()) Then
                        dtlEntity.LineNum = Convert.ToInt32(hdnLineNum.Value)
                    Else
                        lblErrorMessage.Text = "Line num should not be blank."
                        sqlTrans.Rollback()
                        If sqlConn IsNot Nothing Then
                            sqlConn.Close()
                        End If
                        Exit Sub
                    End If

                    'dtlEntity.TransitTill = Dat
                    numRowsAffected += DespatchObj.InsertDespatchDetail(sqlConn, sqlTrans, dtlEntity)
                    numRowsAffected = 1
                    If Not numRowsAffected > 0 Then
                        sqlTrans.Rollback()
                        If sqlConn IsNot Nothing Then
                            sqlConn.Close()
                        End If
                        Dim returnUrl As String = "~/ExceptionPage.aspx"
                        Session(Constant.SessionKeys.ErrMessage) = Constant.ErrorMessages.FileUploadError
                        Server.Transfer(returnUrl)
                    End If
                End If
            Next
            If numRowsAffected > 0 Then
                'sqlTrans.Commit()
                'If sqlConn IsNot Nothing Then
                '    sqlConn.Close()
                'End If
            End If

        Catch ex As Exception
            sqlTrans.Rollback()
            If sqlConn IsNot Nothing Then
                sqlConn.Close()
            End If
            Dim returnUrl As String = "~/ExceptionPage.aspx"
            Session(Constant.SessionKeys.ErrMessage) = Constant.ErrorMessages.FileUploadError
            Server.Transfer(returnUrl)
        End Try
    End Sub
    Private Sub PopulateUpdateMode(ByVal challanNo As Integer, ByVal year As String, ByVal unit As String)
        CheckLogin()
        PopulateRegion()
        PopulateDepotName()
        PopulateDeliveryDepotName()

        PageSizeDropdown()
        Updatemode = True
        btnSubmit.Text = Constant.GeneralMessages.btnUpdate
        Dim DespatchObj As New UnitDespatchClass
        Dim DespatchDS As DataSet
        DespatchDS = DespatchObj.GetUpdateModeDetail(challanNo, year, unit)
        If (Not (DespatchDS Is Nothing) AndAlso DespatchDS.Tables.Count > 0 AndAlso Not (DespatchDS.Tables(0) Is Nothing) AndAlso DespatchDS.Tables(0).Rows.Count > 0) Then
            ddlRegion.SelectedValue = DespatchDS.Tables(0).Rows(0)("region").ToString
            ''ddlLocation.SelectedValue = DespatchDS.Tables(0).Rows(0)("desph_desp_depot").ToString

            For i = 0 To DespatchDS.Tables(1).Rows.Count - 1
                'CheckBoxListTerritory.SelectedValue = Convert.ToString(ds.Tables(0).Rows(i)("rt_territory_code"))
                For Each lstitm As ListItem In chkbxListLocation.Items

                    If Convert.ToString(DespatchDS.Tables(1).Rows(i)("despd_desp_depot")) = lstitm.Value Then
                        lstitm.Selected = True
                    End If
                Next
            Next


            txtCenvatNo.Text = DespatchDS.Tables(0).Rows(0)("desph_excise_gp_no").ToString
            'Modified-by MUKESH BHAGAT on 31-08-2026 : keep the loaded invoice number so the
            'duplicate check can recognise the challan's own number on update.
            hdnOriginalInvoiceNo.Value = txtCenvatNo.Text.Trim()
            txtCenvatDt.Text = DespatchDS.Tables(0).Rows(0)("desph_excise_gp_dt").ToString
            txtChallanDt.Text = DespatchDS.Tables(0).Rows(0)("desph_challan_date").ToString
            txtTransporter.Text = DespatchDS.Tables(0).Rows(0)("desph_transporter_name").ToString
            txtFinalInvoiceValue.Text = DespatchDS.Tables(0).Rows(0)("desph_invoice_value").ToString
            'Modified-by MUKESH BHAGAT on 30-12-2026 : the procedure returns 0 when no approved transporter was chosen; 0 was
            'taken as an id, so the "Berger Approved Transporter" box was ticked on every edit.
            Dim savedTransporterId As Integer = 0
            Integer.TryParse(Convert.ToString(DespatchDS.Tables(0).Rows(0)("desph_transport_id")), savedTransporterId)
            hdnTranspoterId.Value = If(savedTransporterId > 0, savedTransporterId.ToString(), String.Empty)
            txtTranspoterName.Enabled = False
            btnResetdealerDetails.Enabled = False
            txtTransporter.Enabled = True
            If Not String.IsNullOrEmpty(hdnTranspoterId.Value) Then
                chkApprovedTranspoterYN.Checked = True
                txtTranspoterName.Enabled = True
                btnResetdealerDetails.Enabled = True
                txtTransporter.Enabled = False
            End If
            txtTruckNo.Text = DespatchDS.Tables(0).Rows(0)("desph_truck_no").ToString
            hdnChallanno.Value = CType(DespatchDS.Tables(0).Rows(0)("desph_challan_no").ToString, Integer)
            lblmonth.Text = DespatchDS.Tables(0).Rows(0)("desph_process_month").ToString
            lblUnit.Text = DespatchDS.Tables(0).Rows(0)("desph_desp_unit").ToString
            lblYear.Text = DespatchDS.Tables(0).Rows(0)("desph_challan_fin_year").ToString
            ddlDeliveryDepot.SelectedValue = DespatchDS.Tables(0).Rows(0)("desph_delivery_depot").ToString
            'Modified-by MUKESH BHAGAT on 20-08-2026 : restored Indent feature from old UAT source
            PopulateIndent()
            PopulateSiteDetails()
            ddlSite.SelectedValue = DespatchDS.Tables(0).Rows(0)("desph_site_id").ToString
            'Modified-by MUKESH BHAGAT on 24-08-2026 : reference GSTNs in update mode
            PopulateGstnDetails()
            PopulatePONo()
            ddlPONo.SelectedValue = Convert.ToString(DespatchDS.Tables(0).Rows(0)("desph_po_no"))

            hdnUnitOracleId.Value = Convert.ToString(DespatchDS.Tables(0).Rows(0)("UnitOracleId"))
            txtFinalInvoiceValue.Text = DespatchDS.Tables(0).Rows(0)("desph_invoice_value").ToString

            ddlProduct.Items.Clear()
            ddlProduct.Items.Insert(0, New ListItem("All", String.Empty, True))
            ddlProduct.Enabled = False
            ddlAllSku.SelectedValue = "Y"
            ddlAllSku.Enabled = False
            txtChallanDt.Enabled = False
            ddlPONo.Enabled = False
            ddlSite.Enabled = False
            ddlDeliveryDepot.Enabled = False
            ''ddlLocation.Enabled = False
            chkbxListLocation.Enabled = False

            ddlProduct.Enabled = False
            ddlRegion.Enabled = False
            'ChallanDt.Visible = False
            lblChallanNo.Text = "Challan No. : " & hdnChallanno.Value
            txtRoadPermitNo.Text = DespatchDS.Tables(0).Rows(0)("desph_road_permit_no").ToString
            txtEwayBillNo.Text = DespatchDS.Tables(0).Rows(0)("desph_eway_bill_no").ToString
            'Modified-by MUKESH BHAGAT on 20-08-2026 : these are HTML5 date inputs - they only display a value
            'formatted yyyy-MM-dd. The raw .ToString left them blank in edit mode, so re-saving wiped the dates.
            'Modified-by MUKESH BHAGAT on 30-12-2026 : the boxes are dd/MM/yyyy text boxes now (see ToUiDate)
            txtEwayBillDate.Text = ToUiDate(DespatchDS.Tables(0).Rows(0)("desph_eway_bill_dt"))
            txtValidUpto.Text = ToUiDate(DespatchDS.Tables(0).Rows(0)("desph_valid_upto_dt"))
            'Modified-by MUKESH BHAGAT on 26-08-2026 : show the E-Way bill download link
            'when a document has already been attached to this challan.
            PopulateEwayDocument(challanNo)
            'Modified-by MUKESH BHAGAT on 20-08-2026 : restored Indent feature from old UAT source
            ddlIndent.SelectedValue = DespatchDS.Tables(0).Rows(0)("desph_third_party_indent_no").ToString
            ddlIndent.Enabled = False
            If DespatchDS.Tables(0).Rows(0)("desph_approved_yn").ToString = "Y" Then
                Aproved_yn = True
                btnSubmit.Enabled = False
                btnDelete.Visible = False
                'gvSKUDetails.Columns(9).Visible = False
            End If
        End If
        BindGridForUpdateMode(challanNo, year, ddlPONo.SelectedValue, IIf(ddlSite.SelectedValue <> String.Empty, ddlSite.SelectedValue, 0))
    End Sub
    Private Sub BindGridForUpdateMode(ByVal challanNo As Integer, ByVal year As String, ByVal poNo As String, ByVal vendorSiteId As Long)
        Dim DespatchDS As DataSet
        Dim DespatchObj As New UnitDespatchClassVr1

        Dim strLocationCode As String = String.Empty

        For Each lstitm As ListItem In chkbxListLocation.Items
            If lstitm.Selected Then
                If strLocationCode.Length = 0 Then
                    strLocationCode = lstitm.Value
                Else
                    strLocationCode = lstitm.Value & "," & strLocationCode
                End If
            End If
        Next

        DespatchDS = DespatchObj.GetSKUDetailsForUpdateMode(challanNo, year, Constant.Common.ActiveStatus, userInfo.userBranchEntity, strLocationCode, poNo, vendorSiteId)
        If (Not (DespatchDS Is Nothing) AndAlso DespatchDS.Tables.Count > 0 AndAlso Not (DespatchDS.Tables(0) Is Nothing) AndAlso DespatchDS.Tables(0).Rows.Count > 0) Then
            gvSKUDetails.DataSource = DespatchDS
            gvSKUDetails.DataBind()
            hdnNoMaster.Value = DespatchDS.Tables(0).Rows(0)("nomaster")

        Else
            gvSKUDetails.DataSource = DespatchDS
            gvSKUDetails.DataBind()
        End If
        ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "GridSummation();", True)
    End Sub
    Private Sub UpdateDespatch()
        CheckLogin()

        'Dim chk As CheckBox
        'Dim txt As TextBox
        'Dim hdnCurrSkuStatus As HiddenField

        'For i As Integer = 0 To gvSKUDetails.Rows.Count - 1
        '    chk = gvSKUDetails.Rows(i).FindControl("chkSelect")
        '    hdnCurrSkuStatus = gvSKUDetails.Rows(i).FindControl("hdnCurrSkuStatus")
        '    txt = gvSKUDetails.Rows(i).FindControl("txtThisDesp")
        '    If (chk.Checked And hdnCurrSkuStatus.Value = "N" And CType(txt.Text.Trim, Integer) > 0) Then
        '        lblErrorMessage.Text = "Some skus are not applicable for this despatch.Please reject this despatch and generate new despatch request"
        '        Exit Sub
        '    End If
        'Next


        Dim DespatchObj As New UnitDespatchClassVr1
        Dim hdrEntity As New DespatchHeaderEntity
        Dim numRowsAffected, GetChallanId As Integer
        Dim sqlConn As New SqlConnection
        Dim sqlTrans As SqlTransaction
        'Modified-by MUKESH BHAGAT on 12-11-2026 : same submit error handling as InsertDespatch (rollback + close on any
        'error, and saveOk so the page does not redirect as if the edit had been saved).
        Dim committed As Boolean = False
        saveOk = False
        saveErrorMsg = String.Empty

        sqlConn = DBFactory.GetHelper.OpenConnection()
        sqlTrans = sqlConn.BeginTransaction()
        Try

        Dim strLocationCode As String = String.Empty

        For Each lstitm As ListItem In chkbxListLocation.Items
            If lstitm.Selected Then
                If strLocationCode.Length = 0 Then
                    strLocationCode = lstitm.Value
                Else
                    strLocationCode = lstitm.Value & "," & strLocationCode
                End If
            End If
        Next

        hdrEntity.DespUnit = userInfo.userBranchEntity
        ''hdrEntity.DespDepot = ddlLocation.SelectedValue

        hdrEntity.DespDepot = strLocationCode

        hdrEntity.ChallanFinYear = Trim(lblYear.Text)
        hdrEntity.ChallanDate = FormatDate(txtChallanDt.Text)
        hdrEntity.TotalLtr = TotalLtr()
        hdrEntity.TotalKg = TotalKg()
        hdrEntity.TransporterName = txtTransporter.Text.Trim
        hdrEntity.TruckNo = txtTruckNo.Text.Trim
        hdrEntity.ExciseGpNo = txtCenvatNo.Text.Trim
        hdrEntity.ExciseGpDt = FormatDate(txtCenvatDt.Text)
        hdrEntity.CreatedUser = userInfo.userIDEntity
        hdrEntity.ActiveStatus = Constant.Common.ActiveStatus
        hdrEntity.ProcessMonth = lblmonth.Text
        hdrEntity.ChallanNo = hdnChallanno.Value
        hdrEntity.RoadPermitNo = txtRoadPermitNo.Text.Trim
        hdrEntity.po_no = ddlPONo.SelectedValue
        hdrEntity.site_name = Convert.ToString(ddlSite.SelectedItem)
        hdrEntity.delivery_depot = ddlDeliveryDepot.SelectedValue
        hdrEntity.SiteId = ddlSite.SelectedValue

        hdrEntity.EWayBillNo = txtEwayBillNo.Text.Trim
        hdrEntity.EwayBillDt = IIf(txtEwayBillDate.Text <> String.Empty, FormatDate(txtEwayBillDate.Text), SqlDateTime.MinValue)
        hdrEntity.ValidUptoDt = IIf(txtValidUpto.Text <> String.Empty, FormatDate(txtValidUpto.Text), SqlDateTime.MinValue)

        If Not String.IsNullOrEmpty(hdnTranspoterId.Value) Then
            hdrEntity.TranspoterId = Convert.ToInt32(hdnTranspoterId.Value)
        End If
        hdrEntity.InvoiceValue = Val(txtFinalInvoiceValue.Text)

        GetChallanId = DespatchObj.UpdateDespHeader_Vr1(sqlConn, sqlTrans, hdrEntity)
        If Not (GetChallanId < 0) Then
            DeleteDetail(sqlConn, sqlTrans)
            InsertDetail(hdnChallanno.Value, sqlConn, sqlTrans)
            'Modified-by MUKESH BHAGAT on 09-09-2026 : an invoice PDF attached while EDITING was
            'validated by OCR but never stored (only the insert path called InsertDocument). The
            'copy must always be kept - including when the user saved after the "could not be
            'validated" warning - so support can later show exactly which PDF was submitted.
            '[challan_entry_insert_doc] updates the existing CHALLAN_DOC row when one exists.
            InsertDocument(Convert.ToInt64(hdnChallanno.Value), userInfo.userIDEntity, userInfo.userBranchEntity, sqlConn, sqlTrans)
            'Modified-by MUKESH BHAGAT on 31-08-2026 : the update transaction was NEVER
            'committed (long-standing defect, present in the old source too). The edit was
            'silently lost, and worse: the idle connection kept the open transaction and its
            'locks on despatch_hdr/despatch_dtl, blocking every other query on those tables
            'until the pooled connection was reset - pages appeared to hang forever.
            If sqlTrans.Connection Is Nothing Then
                If String.IsNullOrEmpty(saveErrorMsg) Then saveErrorMsg = "The challan lines could not be saved. Nothing has been changed."
                Exit Sub
            End If
            sqlTrans.Commit()
            committed = True
            saveOk = True
            If sqlConn IsNot Nothing Then
                sqlConn.Close()
            End If
            'Modified-by MUKESH BHAGAT on 26-08-2026 : allow the E-Way bill to be attached
            '(or replaced) while editing an existing challan. Runs on its own connection
            'after the commit, so it cannot affect the challan update either way.
            Try
                savedChallanNo = hdnChallanno.Value
                SaveEwayBillDocument(Convert.ToInt64(hdnChallanno.Value))
            Catch exEway As System.Threading.ThreadAbortException
                Throw
            Catch exEway As Exception
                'challan is already committed; the optional e-way bill file must not turn this into a failed save
            End Try
        Else
            sqlTrans.Rollback()
            If sqlConn IsNot Nothing Then
                sqlConn.Close()
            End If
            saveErrorMsg = "The challan could not be updated. Nothing has been changed."
        End If
        Catch tae As System.Threading.ThreadAbortException
            Throw
        Catch ex As Exception
            If Not committed Then
                saveOk = False
                saveErrorMsg = SaveFailureText(ex)
            End If
        Finally
            Try
                If sqlTrans IsNot Nothing AndAlso sqlTrans.Connection IsNot Nothing Then sqlTrans.Rollback()
            Catch
            End Try
            Try
                If sqlConn IsNot Nothing AndAlso sqlConn.State <> ConnectionState.Closed Then sqlConn.Close()
            Catch
            End Try
        End Try
    End Sub
    Private Sub DeleteDetail(ByVal sqlConn As SqlConnection, ByVal sqlTrans As SqlTransaction)
        CheckLogin()
        Dim DespatchObj As New UnitDespatchClass
        Dim dtlEntity As New DespatchDetailEntity
        Dim numRowsAffected As Integer
        dtlEntity.DespUnit = userInfo.userBranchEntity

        dtlEntity.ChallanFinYear = lblYear.Text.Trim
        dtlEntity.ChallanNo = hdnChallanno.Value

        numRowsAffected = DespatchObj.DeleteDespDtl(sqlConn, sqlTrans, dtlEntity)

    End Sub
    Private Sub DeleteDespatchChallan()
        CheckLogin()
        Dim DespatchObj As New UnitDespatchClass
        Dim hdrEntity As New DespatchHeaderEntity
        Dim numRowsAffected As Integer
        Dim sqlConn As New SqlConnection
        Dim sqlTrans As SqlTransaction

        sqlConn = DBFactory.GetHelper.OpenConnection()
        sqlTrans = sqlConn.BeginTransaction()

        hdrEntity.DespUnit = userInfo.userBranchEntity
        hdrEntity.ChallanFinYear = Trim(lblYear.Text)
        hdrEntity.ChallanNo = hdnChallanno.Value

        numRowsAffected = DespatchObj.DeleteChallan(sqlConn, sqlTrans, hdrEntity)
        If (numRowsAffected > 0) Then
            sqlTrans.Commit()
        Else
            sqlTrans.Rollback()
        End If
        sqlConn.Close()
    End Sub
    Private Sub CheckPendingAproval()
        CheckLogin()
        Dim ApprovalPending As DataSet
        Dim StockObj As New UnitDespatchClass
        Dim strLocationCode As String = String.Empty

        For Each lstitm As ListItem In chkbxListLocation.Items
            If lstitm.Selected Then
                If strLocationCode.Length = 0 Then
                    strLocationCode = lstitm.Value
                Else
                    strLocationCode = lstitm.Value & "," & strLocationCode
                End If
            End If
        Next

        ApprovalPending = StockObj.CheckApprovalPending(strLocationCode, userInfo.userBranchEntity)
        If CType(ApprovalPending.Tables(0).Rows(0)("PendingCount"), Integer) > 0 Then
            btnSubmit.Enabled = False
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "Message", "<script type='text/javascript' language='javascript'>alert('Please Approve The Previous Challan(s)'); document.getElementById('btnSubmit').disabled = true;</script>", False)

        Else
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "Message", "<script type='text/javascript' language='javascript'> document.getElementById('btnSubmit').disabled = false;</script>", False)
        End If
    End Sub
    Private Sub TranspoterClearControl()
        txtTranspoterName.Text = String.Empty
        hdnTranspoterId.Value = String.Empty
        txtTransporter.Text = String.Empty
    End Sub
#End Region

#Region "Populate Transpoter Search"

    <System.Web.Script.Services.ScriptMethod(),
System.Web.Services.WebMethod()>
    Public Shared Function TranspoterSearch(ByVal prefixText As String) As String()

        Dim ms As New UnitDespatchClass

        Dim transpoterdetails As List(Of String) = New List(Of String)

        If prefixText.Length >= 3 Then
            Try

                Dim ds As DataSet = ms.GetTranspoterList(prefixText)

                If (Not (ds Is Nothing) AndAlso ds.Tables.Count > 0) Then
                    If (Not (ds.Tables(0) Is Nothing) AndAlso ds.Tables(0).Rows.Count > 0) Then
                        For Each dr As DataRow In ds.Tables(0).Rows
                            'transpoterdetails.Add(AjaxControlToolkit.AutoCompleteExtender.CreateAutoCompleteItem(dr(1).ToString, dr(0).ToString))
                            transpoterdetails.Add(AjaxControlToolkit.AutoCompleteExtender.CreateAutoCompleteItem(dr(1).ToString, dr(0).ToString))
                        Next
                    End If
                End If

            Catch ex As Exception

            End Try
        End If

        Return transpoterdetails.ToArray()

    End Function

    'Private Sub chkbxListLocation_SelectedIndexChanged(sender As Object, e As EventArgs) Handles chkbxListLocation.SelectedIndexChanged
    '    PopulateProduct()
    '    PopulateDeliveryDepotName()
    '    'ddlDeliveryDepot.SelectedValue = ddlLocation.SelectedValue
    '    PopulateSiteDetails()
    '    PopulatePONo()
    '    BindGrid()
    'End Sub

    Private Sub ddlDeliveryDepot_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ddlDeliveryDepot.SelectedIndexChanged
        PopulateSiteDetails()
        PopulatePONo()
        'Modified-by MUKESH BHAGAT on 20-08-2026 : restored Indent feature from old UAT source
        PopulateIndent()
        'Modified-by MUKESH BHAGAT on 24-08-2026 : refresh the reference GSTNs
        PopulateGstnDetails()
        BindGrid()
    End Sub

#End Region

#Region "Insert Document"
    Private Function InsertDocument(ByVal ChallanNo As Int64, ByVal UserID As String, ByVal UnitCode As String, ByVal sqlConn As SqlConnection, ByVal sqlTrans As SqlTransaction) As Integer
        'Dim sqlConn As SqlConnection = Nothing
        'Dim sqlTrans As SqlTransaction = Nothing

        Dim Extension As String = String.Empty
        ' Set the Response Content Type based on the file extension
        Extension = GetFileExtension(sch_fld1.FileName)

        Dim numRowsAffected As Integer = 0
        Dim DocUpld As New UnitDespatchClassVr1

        'Dim DocsFileName As String = GetFileNameWithoutExtension(sch_fld.FileName) + "." + Extension
        'Dim DocsOrgFileName As String = GetFileNameWithoutExtension(sch_fld.FileName) + "." + Extension
        'Modified-by MUKESH BHAGAT on 09-09-2026 : the file was stored under the user's original
        'name in a per-DAY folder shared by every vendor, so two uploads called e.g. "invoice.pdf"
        'on the same day silently overwrote each other and one challan's download served the
        'other vendor's bill. The stored name is now a GUID plus the original extension
        '(same scheme as VMS_CORE) so every stored copy is unique. doc_org_filename carries the
        'stored name because the download paths (list page, edit page, invoice_document_push)
        'build the file name from it.
        Dim originalName As String = System.IO.Path.GetFileName(sch_fld1.FileName)
        'Modified-by MUKESH BHAGAT on 16-10-2026 : stored name = cleaned original name + unique suffix (UploadFileName.SafeFileName),
        'e.g. "1050, SURAT.pdf" -> "1050_SURAT_3f9a1c7e.pdf". Commas, spaces, quotes etc. broke the download header.
        Dim uniqueName As String = UploadFileName.SafeFileName(originalName, True)
        Dim DocsFileName As String = uniqueName
        Dim DocsOrgFileName As String = uniqueName
        Dim DocPath As String = Format(Date.Now, "dd_MM_yyyy")

        If Not sch_fld1.PostedFile Is Nothing And sch_fld1.PostedFile.ContentLength > 0 Then
            Try


                'sqlConn = DBFactory.GetHelper.OpenConnection()
                'sqlTrans = sqlConn.BeginTransaction()


                numRowsAffected = DocUpld.InsertChallanDocument(ChallanNo, DocsFileName, DocsOrgFileName, DocPath, UserID, UnitCode, sqlConn, sqlTrans)
                If numRowsAffected > 0 Then
                    If Not sch_fld1.PostedFile Is Nothing And sch_fld1.PostedFile.ContentLength > 0 Then
                        'Dim projectPath As String = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\" & "Vms Docs" & "\" & "Document_Repository"
                        Dim projectPath As String = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\" & "Challan_Docs" & "\" & DocPath


                        'Modified-by MUKESH BHAGAT on 09-09-2026 : save under the unique name
                        'registered above, not the browser-supplied one
                        Dim fn As String = uniqueName
                        Dim saveLocation As String = projectPath & "\" & fn


                        Dim file As System.IO.FileInfo = New System.IO.FileInfo(saveLocation)


                        If Not (Directory.Exists(projectPath)) Then
                            Directory.CreateDirectory(projectPath)
                        End If
                        sch_fld1.PostedFile.SaveAs(saveLocation)
                        'Else
                        '    lblErrorMessage.Text = "Select a document."
                        '    lblErrorMessage.ForeColor = Drawing.Color.Red
                    End If

                    'sqlTrans.Commit()
                Else
                    sqlTrans.Rollback()
                    Dim returnUrl As String = "~/ExceptionPage.aspx"
                    Session(Constant.SessionKeys.ErrMessage) = Constant.ErrorMessages.FileUploadError
                    Server.Transfer(returnUrl)
                End If
            Catch ex As Exception
                sqlTrans.Rollback()
                Dim returnUrl As String = "~/ExceptionPage.aspx"
                Session(Constant.SessionKeys.ErrMessage) = Constant.ErrorMessages.FileUploadError
                Server.Transfer(returnUrl)
                'Finally
                '    If Not (sqlConn Is Nothing) Then
                '        'sqlConn is set to close state after completing the transaction
                '        'sqlConn.Close()
                '    End If
            End Try
        End If

        Return numRowsAffected
    End Function
#End Region

#Region "Save / Download E-Way Bill Document"
    'Modified-by MUKESH BHAGAT on 24-08-2026 : optional E-Way bill document.
    'Modified-by MUKESH BHAGAT on 26-08-2026 : the document is now also recorded in
    'dbo.challan_document_repository as doc_type='EWAY_DOC' (srl no 2) so it can be
    'downloaded again from this screen. The invoice copy stays doc_type='CHALLAN_DOC'
    '(srl no 1); the four procedures that read the table were filtered on
    'doc_type='CHALLAN_DOC' first, so the invoice download path is untouched.
    'Stored beside the invoice copy in Challan_Docs\<dd_MM_yyyy> and named
    'EWAY_<challan no>_<original name>, which also makes the file name unique per challan.
    'Never allowed to break the despatch: this runs after the challan is committed, on its
    'own connection with no transaction, and any failure is reported without losing the challan.
    Private Const EwayDocType As String = "EWAY_DOC"
    Private Const EwayDocSrlNo As Integer = 2

    'Modified-by MUKESH BHAGAT on 30-12-2026 : the page goes to the challan list after a save, so the result is passed in the
    'session and the list shows it once as a pop-up. Before this the user got no message at all.
    Private Sub SetSavedMessage(ByVal isUpdate As Boolean)
        Dim done As String = If(isUpdate, "updated", "saved")
        If ewayUploadFailed Then
            Session("ChallanSaveWarning") = "Challan No. " & savedChallanNo & " " & done & ", but the e-way bill was not uploaded. Please open the challan and upload it again."
        Else
            Session("ChallanSaveMessage") = "Challan No. " & savedChallanNo & " " & done & " successfully."
        End If
    End Sub

    Private Sub SaveEwayBillDocument(ByVal ChallanNo As Int64)
        Try
            If sch_fld_eway.PostedFile Is Nothing OrElse sch_fld_eway.PostedFile.ContentLength <= 0 Then
                Exit Sub
            End If

            If ChallanNo <= 0 Then
                Exit Sub
            End If

            Dim DocPath As String = Format(Date.Now, "dd_MM_yyyy")
            Dim projectPath As String = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\" & "Challan_Docs" & "\" & DocPath

            If Not (Directory.Exists(projectPath)) Then
                Directory.CreateDirectory(projectPath)
            End If

            Dim originalName As String = System.IO.Path.GetFileName(sch_fld_eway.PostedFile.FileName)
            Dim storedName As String = "EWAY_" & ChallanNo.ToString() & "_" & UploadFileName.SafeFileName(originalName)   ' Modified-by MUKESH BHAGAT on 16-10-2026 : cleaned name
            Dim saveLocation As String = projectPath & "\" & storedName

            sch_fld_eway.PostedFile.SaveAs(saveLocation)

            'Record it so the screen can offer it back for download.
            Dim DocUpld As New UnitDespatchClassVr1
            DocUpld.InsertChallanTypedDocument(ChallanNo, storedName, storedName, DocPath,
                                               userInfo.userIDEntity, userInfo.userBranchEntity,
                                               EwayDocType, EwayDocSrlNo)

            hdnEwayDocPath.Value = DocPath
            hdnEwayDocFile.Value = storedName
            lblEwayDocName.Text = "Uploaded: " & storedName
            lblEwayDocName.Visible = True
            lnkDownloadEway.Visible = True
        Catch ex As Exception
            ewayUploadFailed = True
            ErrorLog.Write(ex, "UnitDespatchPlanAddUpdateVr1.SaveEwayBillDocument")
            lblErrorMessage.Text = "Challan saved, but the E-Way bill document could not be stored."
            lblErrorMessage.ForeColor = Drawing.Color.Red
        End Try
    End Sub

    'Modified-by MUKESH BHAGAT on 26-08-2026 : in update mode, show the download link when
    'an E-Way bill has already been attached to this challan.
    'Modified-by MUKESH BHAGAT on 31-08-2026 : also loads the stored invoice copy, and shows
    'each stored file's name above its download button.
    Private Sub PopulateEwayDocument(ByVal ChallanNo As Int64)
        Try
            hdnEwayDocPath.Value = String.Empty
            hdnEwayDocFile.Value = String.Empty
            lnkDownloadEway.Visible = False
            lblEwayDocName.Visible = False
            hdnInvDocPath.Value = String.Empty
            hdnInvDocFile.Value = String.Empty
            lnkDownloadInvoice.Visible = False
            lblInvDocName.Visible = False

            If ChallanNo <= 0 Then
                Exit Sub
            End If

            Dim DocObj As New UnitDespatchClassVr1

            'stored invoice copy (doc_type CHALLAN_DOC)
            Dim InvDS As DataSet = DocObj.GetChallanTypedDocument(ChallanNo, userInfo.userBranchEntity, "CHALLAN_DOC")
            If InvDS IsNot Nothing AndAlso InvDS.Tables.Count > 0 AndAlso InvDS.Tables(0).Rows.Count > 0 Then
                Dim invRow As DataRow = InvDS.Tables(0).Rows(0)
                hdnInvDocPath.Value = Convert.ToString(invRow("doc_doc_path"))
                hdnInvDocFile.Value = Convert.ToString(invRow("doc_org_filename"))
                If Not String.IsNullOrEmpty(hdnInvDocFile.Value) Then
                    lblInvDocName.Text = "Uploaded: " & hdnInvDocFile.Value
                    lblInvDocName.Visible = True
                    lnkDownloadInvoice.Visible = True
                End If
            End If

            'stored E-Way bill (doc_type EWAY_DOC)
            Dim DocDS As DataSet = DocObj.GetChallanTypedDocument(ChallanNo, userInfo.userBranchEntity, EwayDocType)
            If DocDS IsNot Nothing AndAlso DocDS.Tables.Count > 0 AndAlso DocDS.Tables(0).Rows.Count > 0 Then
                Dim docRow As DataRow = DocDS.Tables(0).Rows(0)
                hdnEwayDocPath.Value = Convert.ToString(docRow("doc_doc_path"))
                hdnEwayDocFile.Value = Convert.ToString(docRow("doc_org_filename"))
                If Not String.IsNullOrEmpty(hdnEwayDocFile.Value) Then
                    lblEwayDocName.Text = "Uploaded: " & hdnEwayDocFile.Value
                    lblEwayDocName.Visible = True
                    lnkDownloadEway.Visible = True
                End If
            End If
        Catch ex As Exception
            'A missing document must never stop the challan from opening.
            lnkDownloadEway.Visible = False
            lnkDownloadInvoice.Visible = False
        End Try
    End Sub

    'Modified-by MUKESH BHAGAT on 31-08-2026 : streams the stored invoice copy to the browser.
    Protected Sub lnkDownloadInvoice_Click(ByVal sender As Object, ByVal e As EventArgs)
        CheckLogin()

        If String.IsNullOrEmpty(hdnInvDocFile.Value) Then
            Exit Sub
        End If

        Dim genReportPath As String = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\" & "Challan_Docs" & "\"
        Dim absolutePath As String = genReportPath & hdnInvDocPath.Value & "\" & hdnInvDocFile.Value

        If Not File.Exists(absolutePath) Then
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "invmissing", "alert('Invoice document not found on the server.');", True)
            Exit Sub
        End If

        Response.Clear()
        Response.Charset = ""
        Response.ContentType = "application/octet-stream"
        Response.AppendHeader("content-disposition", "attachment; filename=""" & hdnInvDocFile.Value & """")
        Response.Cache.SetCacheability(HttpCacheability.NoCache)
        Response.TransmitFile(absolutePath)
        Response.Flush()
        Response.SuppressContent = True
        HttpContext.Current.ApplicationInstance.CompleteRequest()
    End Sub

    'Modified-by MUKESH BHAGAT on 26-08-2026 : streams the stored E-Way bill to the browser.
    Protected Sub lnkDownloadEway_Click(ByVal sender As Object, ByVal e As EventArgs)
        CheckLogin()

        If String.IsNullOrEmpty(hdnEwayDocFile.Value) Then
            Exit Sub
        End If

        Dim genReportPath As String = ConfigurationManager.AppSettings.Get("UPLOAD_DOCS_FOLDER_ABS_PATH") & userInfo.userCompanyEntity & "\" & "Challan_Docs" & "\"
        Dim absolutePath As String = genReportPath & hdnEwayDocPath.Value & "\" & hdnEwayDocFile.Value

        If Not File.Exists(absolutePath) Then
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "ewaymissing", "alert('E-Way bill document not found on the server.');", True)
            Exit Sub
        End If

        Response.Clear()
        Response.Charset = ""
        Response.ContentType = "application/octet-stream"
        Response.AppendHeader("content-disposition", "attachment; filename=""" & hdnEwayDocFile.Value & """")
        Response.Cache.SetCacheability(HttpCacheability.NoCache)
        Response.TransmitFile(absolutePath)
        Response.Flush()
        Response.SuppressContent = True
        HttpContext.Current.ApplicationInstance.CompleteRequest()
    End Sub
#End Region

#Region "Get File Extension"

    ' Gets the File extension from the file Name
    Private Function GetFileExtension(ByVal fileName As String) As String
        Dim extension As String = String.Empty
        If (fileName.LastIndexOf(".") >= 0) Then
            extension = fileName.Substring(fileName.LastIndexOf(".") + 1)
        End If

        Return extension
    End Function

#End Region

    'Protected Sub ddlProduct_SelectedIndexChanged(sender As Object, e As EventArgs)
    '    Dim s As String = ddlProduct.SelectedValue
    '    BindGrid()
    'End Sub
    Protected Sub chkbxListLocation_SelectedIndexChanged(sender As Object, e As EventArgs)
        PopulateProduct()
        PopulateDeliveryDepotName()
        'ddlDeliveryDepot.SelectedValue = ddlLocation.SelectedValue
        PopulateSiteDetails()
        PopulatePONo()
        BindGrid()
    End Sub

    'Modified-by MUKESH BHAGAT on 20-08-2026 : restored Indent feature from old UAT source
    Protected Sub ddlIndent_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ddlIndent.SelectedIndexChanged
        If ddlIndent.SelectedValue <> String.Empty Then
            PopulateIndentDetails(ddlIndent.SelectedValue)
        Else
            ClearIndentDetails()
        End If
    End Sub


    Private Sub PopulateIndentDetails(ByVal indentId As String)
        Try
            CheckLogin()
            Dim indentObj As New UnitDespatchClass
            Dim ds As DataSet = indentObj.GetIndentDetailsPando(indentId)

            If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 Then
                Dim dr As DataRow = ds.Tables(0).Rows(0)

                'chkApprovedTranspoterYN.Checked = True
                'chkApprovedTranspoterYN_CheckedChanged(Nothing, Nothing)

                txtTruckNo.Text = dr("vehicle_number").ToString()
                txtTransporter.Text = dr("transporter_name").ToString()
                'hdnTranspoterId.Value = dr("transporter_code").ToString()
                'txtTranspoterName.Text = dr("transporter_name_code").ToString()


            Else
                ClearIndentDetails()

                'chkApprovedTranspoterYN.Checked = False
            End If

        Catch ex As Exception
            lblErrorMessage.Text = "Error while fetching indent details."
            lblErrorMessage.ForeColor = Drawing.Color.Red
        End Try
    End Sub

    Private Sub ClearIndentDetails()
        txtTruckNo.Text = String.Empty
        txtTransporter.Text = String.Empty
        hdnTranspoterId.Value = String.Empty
        txtTranspoterName.Text = String.Empty
    End Sub
End Class
