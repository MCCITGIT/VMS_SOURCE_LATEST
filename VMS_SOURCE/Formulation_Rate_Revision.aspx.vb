
Imports System.Collections.Generic
Imports System.Configuration
Imports System.Data
Imports System.Text
Imports VMS.Web

' 03-12-2026 MUKESH BHAGAT: two sides on one page.
'   HO side (HO groups + SYSADMIN) : ticks formulations, writes a REMARK and gives permission (or declines the vendor's request, remark needed).
'   Vendor (UNIT)                  : ticks its own approved formulations, writes the REASON and sends a REQUEST to HO. Never gives itself permission.
' Every action re-checks the role on the server; the vendor is always its own unit, whatever is posted.
Partial Class Formulation_Rate_Revision
    Inherits System.Web.UI.Page

    Dim userInfo As VMSUserEntity = New VMSUserEntity()

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        CheckLogin()
        ApplyRoleLayout()
        If Not IsPostBack Then
            PopulateVendorList()
            PreselectFromQueryString()
        End If
    End Sub

    Private Sub CheckLogin()
        If (Not (Session(Constant.SessionKeys.UserInfo) Is Nothing)) Then
            userInfo = CType(Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
        Else
            Response.Redirect("~/Login.aspx")
        End If
    End Sub

    Private Function IsUnitUser() As Boolean
        Return userInfo.userGroupCodeEntity = Constant.UserFormAccess.UNIT
    End Function

    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - text that may be shown for an exception: our own rule messages
    '(ApplicationException) and the procedures' own RAISERROR/THROW messages (SQL error number >= 50000) are kept;
    'any other error (system / SQL engine) is logged and the user gets only the generic message.
    Private Function UserErrorText(ByVal ex As Exception, ByVal where As String) As String
        If TypeOf ex Is ApplicationException Then Return ex.Message
        Dim sqlEx As System.Data.SqlClient.SqlException = TryCast(ex, System.Data.SqlClient.SqlException)
        If sqlEx IsNot Nothing AndAlso sqlEx.Number >= 50000 Then Return sqlEx.Message
        ErrorLog.Write(ex, where)
        Return ErrorLog.GenericMessage
    End Function

    ''' <summary>HO side = HO groups and SYSADMIN (same rule as Product_Formulation.aspx).</summary>
    Private Function IsHoSide() As Boolean
        Dim g As String = Convert.ToString(userInfo.userGroupCodeEntity)
        Return g = Constant.UserFormAccess.HO OrElse g = Constant.UserFormAccess.HOMARKETING OrElse g = Constant.UserFormAccess.HOACCOUNTS OrElse g = Constant.UserFormAccess.SYSADMIN
    End Function

    Private Function OwnUnitCode() As String
        Return Convert.ToString(userInfo.userBranchEntity).Trim()
    End Function

    ''' <summary>The vendor whose formulations are worked on: a vendor user's own unit (never the posted dropdown), else HO's pick.</summary>
    Private Function CurrentVendor() As String
        If IsUnitUser() Then Return OwnUnitCode()
        Return Convert.ToString(ddlVendor.SelectedValue).Trim()
    End Function

    Private Sub ApplyRoleLayout()
        Dim unit As Boolean = IsUnitUser()
        Dim ho As Boolean = IsHoSide()
        btnApprove.Visible = ho
        If Not ho Then btnDecline.Visible = False
        btnRequest.Visible = unit
        If unit Then
            lblPageTitle.Text = "Request Rate Change"
            lblPageSub.Text = "Ask HO to open your approved formulation(s) for a rate revision"
            lblRemarkLabel.Text = "Reason for the rate change <span class='mandatory'>*</span> (for this formulation)"
            lblHelp.Text = "Tick the formulation(s) whose rates you want to change and write the reason against each one; the Send request button then becomes active. HO will answer by giving permission (you are mailed) or by declining with a remark."
        ElseIf ho Then
            lblPageTitle.Text = "Formulation Rate Revision"
            lblPageSub.Text = "Manage formulation rates vendor wise"
            lblRemarkLabel.Text = "Remark for the vendor <span class='mandatory'>*</span> (for this formulation)"
            lblHelp.Text = "Tick the formulation(s) and write a remark against each one; Give permission then becomes active. A formulation marked [request pending with HO] was asked for by the vendor - Decline request appears only for such a vendor and works only on those. Formulations already opened are locked."
        Else
            btnApprove.Visible = False : btnDecline.Visible = False : btnRequest.Visible = False
            lblHelp.Text = "You do not have access to this page."
        End If
    End Sub

    Private Sub PopulateVendorList()
        Dim obj As New OPC_VendorClass()
        Dim ds As DataSet = obj.GetUnitName(Constant.Common.ActiveStatus)

        ddlVendor.Items.Clear()
        If (Not (ds Is Nothing) AndAlso ds.Tables.Count > 0 AndAlso Not (ds.Tables(0) Is Nothing) AndAlso ds.Tables(0).Rows.Count > 0) Then
            ddlVendor.DataSource = ds.Tables(0)
            ddlVendor.DataTextField = "unit_name"
            ddlVendor.DataValueField = "unit_code"
            ddlVendor.DataBind()
        End If
        ddlVendor.Items.Insert(0, New ListItem(Constant.Common.Selec, String.Empty, True))

        If IsUnitUser() Then
            Dim own As String = OwnUnitCode()
            If ddlVendor.Items.FindByValue(own) IsNot Nothing Then
                ddlVendor.SelectedValue = own
            End If
            ddlVendor.Enabled = False
            colVendorFilter.Visible = False
        End If
        PopulateFormulation()
    End Sub

    ''' <summary>04-12-2026 MUKESH BHAGAT: a ticked formulation row with its own remark.</summary>
    Private Class FRow
        Public Value As String
        Public Text As String
        Public Remark As String
    End Class

    Private Function NewRowTable() As DataTable
        Dim t As New DataTable()
        t.Columns.Add("sf_id", GetType(String))
        t.Columns.Add("text", GetType(String))
        t.Columns.Add("req", GetType(String))
        t.Columns.Add("enabled", GetType(Boolean))
        t.Columns.Add("selected", GetType(Boolean))
        t.Columns.Add("reason", GetType(String))      ' 07-12-2026 MUKESH BHAGAT: the vendor's reason of a pending request (encoded HTML)
        Return t
    End Function

    ''' <summary>HO opens the page from the request list: ?vendor=U07&amp;sf=123 picks the vendor and ticks the formulation.</summary>
    Private Sub PreselectFromQueryString()
        If Not IsHoSide() Then Return
        Dim v As String = (Request.QueryString("vendor") & "").Trim()
        If v = "" OrElse ddlVendor.Items.FindByValue(v) Is Nothing Then Return
        ddlVendor.SelectedValue = v
        PopulateFormulation()
        Dim sf As String = (Request.QueryString("sf") & "").Trim()
        If sf = "" Then Return
        For Each ri As RepeaterItem In rptFormulation.Items
            If Convert.ToString(CType(ri.FindControl("hdnSfId"), HiddenField).Value).Trim() = sf Then
                Dim cb As CheckBox = CType(ri.FindControl("chkSel"), CheckBox)
                If cb.Enabled Then cb.Checked = True
            End If
        Next
    End Sub

    Private Sub PopulateFormulation()
        Dim rows As DataTable = NewRowTable()
        chkSelectAll.Checked = False
        btnDecline.Visible = False

        Dim vendor As String = CurrentVendor()
        If Not String.IsNullOrWhiteSpace(vendor) Then
            Dim obj As New OPC_VendorClass()
            Dim ds As DataSet = obj.GetFormulationList(vendor)
            If (Not (ds Is Nothing) AndAlso ds.Tables.Count > 0 AndAlso Not (ds.Tables(0) Is Nothing) AndAlso ds.Tables(0).Rows.Count > 0) Then
                For Each r As DataRow In ds.Tables(0).Rows
                    rows.Rows.Add(Convert.ToString(r("sf_id")).Trim(), Convert.ToString(r("sku_description")), "0", True, False)
                Next
                MarkApprovedFormulations(vendor, rows)
            End If
        End If
        rptFormulation.DataSource = rows
        rptFormulation.DataBind()
        Dim has As Boolean = rows.Rows.Count > 0
        chkSelectAll.Visible = has
        frmHead.Visible = has
        lblNoFormulation.Visible = Not has AndAlso Not String.IsNullOrWhiteSpace(vendor)
        lblNoFormulation.Text = If(IsUnitUser(), "You have no approved formulation yet. A rate change can be requested only after HO has approved a formulation of yours (one that is still waiting for HO cannot be revised).",
                                                 "This vendor has no approved formulation in force.")
        If Not has Then
            btnApprove.Style("display") = "none" : btnRequest.Style("display") = "none"
        Else
            btnApprove.Style.Remove("display") : btnRequest.Style.Remove("display")
        End If
    End Sub

    ''' <summary>Formulations HO has already opened are locked (re-saving would overwrite the earlier remark); a vendor's pending request is tagged, and locked for the vendor only - HO can answer it.</summary>
    Private Sub MarkApprovedFormulations(ByVal vendor As String, ByVal rows As DataTable)
        Dim open As New List(Of String)()
        Dim ds As DataSet = New OPC_VendorClass().GetFormulationRateRevisionFlagged(vendor)
        If ds IsNot Nothing Then
            For Each tbl As DataTable In ds.Tables
                If Not tbl.Columns.Contains("sf_id") Then Continue For
                For Each row As DataRow In tbl.Rows
                    Dim sfId As String = Convert.ToString(row("sf_id")).Trim()
                    If sfId <> "" AndAlso Not open.Contains(sfId) Then open.Add(sfId)
                Next
            Next
        End If

        Dim requested As New List(Of String)()
        Dim reasons As New Dictionary(Of String, String)()
        Dim dsReq As DataSet = New OPC_VendorClass().GetRateChangeRequestList(vendor, "REQUESTED")
        If dsReq IsNot Nothing AndAlso dsReq.Tables.Count > 0 Then
            For Each row As DataRow In dsReq.Tables(0).Rows
                requested.Add(Convert.ToString(row("sf_id")).Trim())
                Dim at As String = If(IsDBNull(row("requested_on")), "", Convert.ToDateTime(row("requested_on")).ToString("dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture))
                reasons(Convert.ToString(row("sf_id")).Trim()) = "<b>Vendor's reason:</b> " & Server.HtmlEncode(Convert.ToString(row("vendor_remarks"))) &
                    " <span class='text-muted'>(" & Server.HtmlEncode(Convert.ToString(row("requested_by"))) & ", " & at & ")</span>"
            Next
        End If

        Dim unit As Boolean = IsUnitUser()
        Dim anyRequest As Boolean = False
        For Each r As DataRow In rows.Rows
            Dim key As String = Convert.ToString(r("sf_id")).Trim()
            Dim isOpen As Boolean = open.Contains(key)
            Dim isReq As Boolean = requested.Contains(key)
            If isReq Then r("text") = Convert.ToString(r("text")) & "   [request pending with HO]" : r("req") = "1" : anyRequest = True
            If isReq Then r("reason") = reasons(key)
            If isOpen Then r("text") = Convert.ToString(r("text")) & "   [permission given]"
            If isOpen Then r("enabled") = False
            If unit AndAlso isReq Then r("enabled") = False
        Next
        ' Decline request exists only when this vendor has a pending request to decline
        btnDecline.Visible = IsHoSide() AndAlso anyRequest
    End Sub

    Protected Sub ddlVendor_SelectedIndexChanged(sender As Object, e As EventArgs)
        PopulateFormulation()
    End Sub

    ''' <summary>Ticked rows with their own remarks. Returns Nothing (and shows the popup) when nothing is ticked or a ticked row has no remark.</summary>
    Private Function TickedWithRemarks(ByVal missingText As String) As List(Of FRow)
        Dim selected As New List(Of FRow)()
        Dim blank As New List(Of String)()
        For Each ri As RepeaterItem In rptFormulation.Items
            Dim cb As CheckBox = TryCast(ri.FindControl("chkSel"), CheckBox)
            Dim hv As HiddenField = TryCast(ri.FindControl("hdnSfId"), HiddenField)
            Dim tb As TextBox = TryCast(ri.FindControl("txtRowRemark"), TextBox)
            Dim sfId As Integer
            If cb Is Nothing OrElse hv Is Nothing OrElse tb Is Nothing Then Continue For
            If cb.Checked AndAlso cb.Enabled AndAlso Integer.TryParse(hv.Value, sfId) AndAlso sfId > 0 Then
                Dim fr As New FRow() With {.Value = sfId.ToString(), .Text = cb.Text, .Remark = tb.Text.Trim()}
                If fr.Remark = "" Then blank.Add(cb.Text.Replace("   [request pending with HO]", "").Replace("   [permission given]", "").Trim())
                selected.Add(fr)
            End If
        Next
        If selected.Count = 0 Then RmActionPopup.ShowError(Me, "Please select at least one formulation.") : Return Nothing
        If blank.Count > 0 Then RmActionPopup.ShowError(Me, missingText & vbLf & "- " & String.Join(vbLf & "- ", blank)) : Return Nothing
        Return selected
    End Function

    Private Function IdTable(ByVal fr As FRow) As DataTable
        Dim t As New DataTable()
        t.Columns.Add("sf_id", GetType(Integer))
        t.Rows.Add(Convert.ToInt32(fr.Value))
        Return t
    End Function

    ' ------------------------------------------------------------------ HO: give permission
    Protected Sub btnApprove_Click(sender As Object, e As EventArgs)
        If Not IsHoSide() Then RmActionPopup.ShowError(Me, "Only HO can give permission for a rate revision.") : Return
        lblErrorMessage.Text = String.Empty

        Dim selected As List(Of FRow) = TickedWithRemarks("Please write a remark for the vendor against every ticked formulation:")
        If selected Is Nothing Then Return

        Try
            Dim obj As New OPC_VendorClass()
            For Each fr As FRow In selected
                obj.ApproveFormulationRateRevision(IdTable(fr), userInfo.userIDEntity, fr.Remark)      ' one call per formulation: its own remark
            Next
            Dim note As String = SendRateRevisionMail(selected)
            PopulateFormulation()
            RmActionPopup.ShowSuccess(Me, "Permission given: the vendor can now change the rates of all raw materials and packaging for the selected formulation(s)." & If(note = "", " The vendor has been mailed.", " " & note))
        Catch ex As Exception
            PopulateFormulation()
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - (was ex.Message) rule messages kept, system errors logged + generic
            RmActionPopup.ShowError(Me, UserErrorText(ex, "Formulation_Rate_Revision.btnApprove_Click"))
        End Try
    End Sub

    ' ------------------------------------------------------------------ HO: decline a vendor's request
    Protected Sub btnDecline_Click(sender As Object, e As EventArgs)
        If Not IsHoSide() Then RmActionPopup.ShowError(Me, "Only HO can decline a request.") : Return

        Dim selected As List(Of FRow) = TickedWithRemarks("Please write the reason for declining against every ticked formulation - the vendor will see it:")
        If selected Is Nothing Then Return

        Try
            Dim obj As New OPC_VendorClass()
            For Each fr As FRow In selected
                obj.DeclineRateChangeRequest(IdTable(fr), fr.Remark, userInfo.userIDEntity)
            Next
            Dim note As String = SendDeclineMail(selected)
            PopulateFormulation()
            RmActionPopup.ShowSuccess(Me, "Request declined." & If(note = "", " The vendor has been mailed with your remark.", " " & note))
        Catch ex As Exception
            PopulateFormulation()
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - (was ex.Message) rule messages kept, system errors logged + generic
            RmActionPopup.ShowError(Me, UserErrorText(ex, "Formulation_Rate_Revision.btnDecline_Click"))
        End Try
    End Sub

    ' ------------------------------------------------------------------ vendor: ask HO for a rate change
    Protected Sub btnRequest_Click(sender As Object, e As EventArgs)
        If Not IsUnitUser() Then RmActionPopup.ShowError(Me, "Only a vendor can send a rate change request.") : Return
        Dim vendor As String = OwnUnitCode()
        If vendor = "" Then RmActionPopup.ShowError(Me, "Your unit could not be identified. Please log in again.") : Return

        Dim selected As List(Of FRow) = TickedWithRemarks("Please write the reason for the rate change against every ticked formulation:")
        If selected Is Nothing Then Return

        Try
            Dim obj As New OPC_VendorClass()
            For Each fr As FRow In selected
                obj.SaveRateChangeRequest(IdTable(fr), fr.Remark, userInfo.userIDEntity, vendor)
            Next
            Dim note As String = SendRequestMail(selected, vendor)
            PopulateFormulation()
            RmActionPopup.ShowSuccess(Me, "Your request has been sent to HO. You will be mailed when HO answers; you can follow it in the Formulation Rate Revision list." & If(note = "", " HO has been mailed.", " " & note), "Formulation_Rate_Revision_List.aspx")
        Catch ex As Exception
            PopulateFormulation()
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - (was ex.Message) rule messages kept, system errors logged + generic
            RmActionPopup.ShowError(Me, UserErrorText(ex, "Formulation_Rate_Revision.btnRequest_Click"))
        End Try
    End Sub

    ' ------------------------------------------------------------------ mails (a mail failure never undoes the saved change)
    Private Function Td() As String
        Return "style='border:1px solid #999;padding:4px 8px;'"
    End Function

    Private Function FormulationRows(ByVal selected As List(Of FRow), ByVal link As Boolean, ByVal remarkTitle As String) As String
        Dim sb As New StringBuilder()
        sb.Append("<b>Formulations</b><table style='border-collapse:collapse;font-family:Segoe UI,Arial;font-size:13px;'>")
        sb.Append("<tr style='background:#375973;color:#fff;'><th " & Td() & ">Formulation</th><th " & Td() & ">" & remarkTitle & "</th>" & If(link, "<th " & Td() & ">Link</th>", "") & "</tr>")
        For Each item As FRow In selected
            Dim sfId As Integer
            Integer.TryParse(item.Value, sfId)
            sb.Append("<tr><td " & Td() & ">" & Server.HtmlEncode(item.Text.Replace("   [request pending with HO]", "").Replace("   [permission given]", "")) & "</td><td " & Td() & ">" & Server.HtmlEncode(item.Remark) & "</td>")
            If link Then sb.Append("<td " & Td() & "><a href='" & FormulationLink(sfId) & "'>Open in VMS</a></td>")
            sb.Append("</tr>")
        Next
        sb.Append("</table><br/>")
        Return sb.ToString()
    End Function

    Private Function VendorName(ByVal vendor As String) As String
        If Not IsUnitUser() AndAlso ddlVendor.SelectedItem IsNot Nothing AndAlso ddlVendor.SelectedValue = vendor Then Return ddlVendor.SelectedItem.Text
        Dim it As ListItem = ddlVendor.Items.FindByValue(vendor)
        Return If(it Is Nothing, vendor, it.Text)
    End Function

    Private Function SendMailTo(ByVal dsMail As DataSet, ByVal who As String, ByVal subject As String, ByVal body As String, ByVal task As String) As String
        Dim toAddress As String = "", ccAddress As String = "", bccAddress As String = ""
        If dsMail IsNot Nothing AndAlso dsMail.Tables.Count > 0 AndAlso dsMail.Tables(0).Rows.Count > 0 Then
            toAddress = Convert.ToString(dsMail.Tables(0).Rows(0)("TOAddr")).Trim()
            ccAddress = Convert.ToString(dsMail.Tables(0).Rows(0)("CCAddr")).Trim()
            bccAddress = Convert.ToString(dsMail.Tables(0).Rows(0)("BCCAddr")).Trim()
        End If
        If toAddress = "" Then Return who & " mail NOT sent - no address configured."
        Try
            Dim mailEntity As New MailEntity()
            mailEntity.FromAddress = OPC_VendorClass.MailFromName
            mailEntity.ToAddress = toAddress
            mailEntity.CCAddress = ccAddress
            mailEntity.BCCAddress = bccAddress
            mailEntity.MailSubject = subject
            mailEntity.MailBody = body
            mailEntity.Sender_App = "VMS"
            mailEntity.Sender_Task = task
            Dim rc As Integer = New EmailSMSsender().sendMail(mailEntity)
            If rc = 0 Then Return who & " mail NOT sent - mail service rejected it (to: " & toAddress & ")"
            Return ""
        Catch ex As Exception
            Return who & " mail NOT sent."
        End Try
    End Function

    ''' <summary>Mail to the vendor after HO opened formulations for a rate revision. Recipients: [opc_sku_formulation_vendor_email].</summary>
    Private Function SendRateRevisionMail(ByVal selected As List(Of FRow)) As String
        Dim vendor As String = CurrentVendor()
        Dim dsMail As DataSet = Nothing
        Try
            dsMail = New OPC_VendorClass().GetSkuFormulationVendorEmail(vendor)
        Catch ex As Exception
            Return "Vendor mail NOT sent - recipient lookup failed."
        End Try
        Dim vName As String = VendorName(vendor)
        Dim sb As New StringBuilder()
        sb.Append("<p>Dear Vendor,</p><p>HO has opened your approved SKU formulation(s) for a rate revision. Please open each formulation in VMS, press <b>Propose change</b> and change the rates of <b>all raw materials and packaging</b> as agreed.</p>")
        sb.Append("<table style='border-collapse:collapse;font-family:Segoe UI,Arial;font-size:13px;'>")
        sb.Append("<tr><td " & Td() & "><b>Vendor</b></td><td " & Td() & ">" & Server.HtmlEncode(vName) & "</td></tr>")
        sb.Append("<tr><td " & Td() & "><b>By</b></td><td " & Td() & ">" & Server.HtmlEncode(userInfo.userIDEntity) & " on " & DateTime.Now.ToString("dd/MM/yyyy HH:mm") & "</td></tr>")
        sb.Append("</table><br/>")
        sb.Append(FormulationRows(selected, True, "HO remark"))
        sb.Append("<h4 style='color:darkred;'>**This is an auto-generated mail. Please do not reply to this mail**</h4>")
        Return SendMailTo(dsMail, "Vendor", "SKU formulation - rate revision: " & vName, sb.ToString(), "SkuFormulationRateRevision")
    End Function

    ''' <summary>Mail to HO when a vendor asks for a rate change. Recipients: [opc_sku_formulation_ho_email].</summary>
    Private Function SendRequestMail(ByVal selected As List(Of FRow), ByVal vendor As String) As String
        Dim dsMail As DataSet = Nothing
        Try
            dsMail = New OPC_VendorClass().GetSkuFormulationHoEmail()
        Catch ex As Exception
            Return "HO mail NOT sent - recipient lookup failed."
        End Try
        Dim vName As String = VendorName(vendor)
        Dim sb As New StringBuilder()
        sb.Append("<p>Dear HO team,</p><p>A vendor has asked for a rate change on approved SKU formulation(s). Please open <b>Formulation Rate Revision</b> in VMS to give permission, or to decline with a remark.</p>")
        sb.Append("<table style='border-collapse:collapse;font-family:Segoe UI,Arial;font-size:13px;'>")
        sb.Append("<tr><td " & Td() & "><b>Vendor</b></td><td " & Td() & ">" & Server.HtmlEncode(vName) & "</td></tr>")
        sb.Append("<tr><td " & Td() & "><b>By</b></td><td " & Td() & ">" & Server.HtmlEncode(userInfo.userIDEntity) & " on " & DateTime.Now.ToString("dd/MM/yyyy HH:mm") & "</td></tr>")
        sb.Append("</table><br/>")
        sb.Append(FormulationRows(selected, False, "Vendor's reason"))
        sb.Append("<p><a href='" & RevisionLink(vendor, selected(0).Value) & "'>Open Formulation Rate Revision in VMS</a></p>")
        sb.Append("<h4 style='color:darkred;'>**This is an auto-generated mail. Please do not reply to this mail**</h4>")
        Return SendMailTo(dsMail, "HO", "SKU formulation - rate change requested: " & vName, sb.ToString(), "SkuFormulationRateChangeRequest")
    End Function

    ''' <summary>Mail to the vendor when HO declines its request, with HO's remark.</summary>
    Private Function SendDeclineMail(ByVal selected As List(Of FRow)) As String
        Dim vendor As String = CurrentVendor()
        Dim dsMail As DataSet = Nothing
        Try
            dsMail = New OPC_VendorClass().GetSkuFormulationVendorEmail(vendor)
        Catch ex As Exception
            Return "Vendor mail NOT sent - recipient lookup failed."
        End Try
        Dim vName As String = VendorName(vendor)
        Dim sb As New StringBuilder()
        sb.Append("<p>Dear Vendor,</p><p>HO has <b>declined</b> your request for a rate change on the formulation(s) below.</p>")
        sb.Append("<table style='border-collapse:collapse;font-family:Segoe UI,Arial;font-size:13px;'>")
        sb.Append("<tr><td " & Td() & "><b>Vendor</b></td><td " & Td() & ">" & Server.HtmlEncode(vName) & "</td></tr>")
        sb.Append("<tr><td " & Td() & "><b>By</b></td><td " & Td() & ">" & Server.HtmlEncode(userInfo.userIDEntity) & " on " & DateTime.Now.ToString("dd/MM/yyyy HH:mm") & "</td></tr>")
        sb.Append("</table><br/>")
        sb.Append(FormulationRows(selected, False, "HO remark"))
        sb.Append("<h4 style='color:darkred;'>**This is an auto-generated mail. Please do not reply to this mail**</h4>")
        Return SendMailTo(dsMail, "Vendor", "SKU formulation - rate change request declined: " & vName, sb.ToString(), "SkuFormulationRateChangeDeclined")
    End Function

    Private Function FormulationLink(ByVal sfId As Integer) As String
        Return Request.Url.GetLeftPart(UriPartial.Authority) & ResolveUrl("~/Product_Formulation.aspx?id=" & sfId)
    End Function

    Private Function RevisionLink(ByVal vendor As String, ByVal sfId As String) As String
        Return Request.Url.GetLeftPart(UriPartial.Authority) & ResolveUrl("~/Formulation_Rate_Revision.aspx?vendor=" & Server.UrlEncode(vendor) & "&sf=" & Server.UrlEncode(sfId))
    End Function

    Protected Sub btnBack_Click(sender As Object, e As EventArgs)
        Response.Redirect("~/Formulation_Rate_Revision_List.aspx")
    End Sub
End Class
