Imports VMS.Web
Imports System.Data
Imports System.Collections.Generic
Imports System.Globalization

' Author: MUKESH BHAGAT  Created: 10-12-2026
' One Pando indent can be linked to several depots. Used by the vendor (UNIT login, own indents only) and by HO
' (HO-MARKETING / SYSADMIN, any vendor). Create Despatch Challan then offers the indent to each linked depot.
' Modified-by MUKESH BHAGAT 16-12-2026: "Times allowed" - how many times the indent can be used for one depot.
' Modified-by MUKESH BHAGAT 17-12-2026: shows indents disabled by the 24-hour scheduler; they can no longer be changed here.
Partial Class IndentDepotLinking
    Inherits System.Web.UI.Page
    Dim userInfo As VMSUserEntity = New VMSUserEntity()

    Private ReadOnly Property IsVendor As Boolean
        Get
            Return Convert.ToString(userInfo.userGroupCodeEntity) = Constant.UserFormAccess.UNIT
        End Get
    End Property

    ''' <summary>The vendor whose indents are on screen. A vendor login can never see another unit.</summary>
    Private ReadOnly Property UnitCode As String
        Get
            If IsVendor Then Return Convert.ToString(userInfo.userBranchEntity)
            Return ddlUnit.SelectedValue
        End Get
    End Property

    Private Property PickedIndent As String
        Get
            Return Convert.ToString(ViewState("indent"))
        End Get
        Set(ByVal value As String)
            ViewState("indent") = value
        End Set
    End Property

    Private Property PickedUnit As String
        Get
            Return Convert.ToString(ViewState("unit"))
        End Get
        Set(ByVal value As String)
            ViewState("unit") = value
        End Set
    End Property

    Private Function CheckLogin() As Boolean
        If Session(Constant.SessionKeys.UserInfo) Is Nothing Then
            Response.Redirect("~/Login.aspx")
            Return False
        End If
        userInfo = CType(Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
        Dim g As String = Convert.ToString(userInfo.userGroupCodeEntity)
        ' Modified-by MUKESH BHAGAT 16-12-2026: demo on UAT only - HO_MAIN may open the page while the site is on VMS_TEST (menu row: U18 script)
        Dim uatDemo As Boolean = String.Equals(Convert.ToString(userInfo.userIDEntity).Trim(), "HO_MAIN", StringComparison.OrdinalIgnoreCase) AndAlso
                                 String.Equals(Convert.ToString(System.Configuration.ConfigurationManager.AppSettings("DBName")).Trim(), "VMS_TEST", StringComparison.OrdinalIgnoreCase)
        If Not (g = Constant.UserFormAccess.UNIT OrElse g = Constant.UserFormAccess.HOMARKETING OrElse g = Constant.UserFormAccess.SYSADMIN OrElse uatDemo) Then
            Response.Redirect("~/Home.aspx")
            Return False
        End If
        Return True
    End Function

    Private Function HasRows(ByVal ds As DataSet) As Boolean
        Return ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0
    End Function

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not CheckLogin() Then Exit Sub
        If Not IsPostBack Then
            Try
                BindUnits()
                BindIndents()
                If IsVendor AndAlso ddlUnit.SelectedValue <> "" Then BindList()
            Catch ex As Exception
                ShowProblem("The page could not be loaded.", ex)
            End Try
        End If
    End Sub

    Private Sub BindUnits()
        Dim ds As DataSet = New IndentDepotLinkClass().GetUnits()
        ddlUnit.Items.Clear()
        If HasRows(ds) Then
            ddlUnit.DataSource = ds.Tables(0)
            ddlUnit.DataTextField = "unit_name"
            ddlUnit.DataValueField = "unit_code"
            ddlUnit.DataBind()
        End If
        If IsVendor Then
            Dim own As ListItem = ddlUnit.Items.FindByValue(Convert.ToString(userInfo.userBranchEntity))
            ddlUnit.Items.Clear()
            If own Is Nothing Then
                ddlUnit.Items.Add(New ListItem(Convert.ToString(userInfo.userBranchEntity), ""))
                lblErrorMessage.Text = "Indent is not switched on for your unit."
                btnSearch.Enabled = False
            Else
                own.Selected = True
                ddlUnit.Items.Add(own)
            End If
            ddlUnit.Enabled = False
        Else
            ddlUnit.Items.Insert(0, New ListItem(Constant.Common.Selec, String.Empty, True))
        End If
    End Sub

    Private Sub BindIndents()
        ddlIndent.Items.Clear()
        If UnitCode <> "" Then
            Dim ds As DataSet = New IndentDepotLinkClass().GetIndents(UnitCode)
            If HasRows(ds) Then
                ddlIndent.DataSource = ds.Tables(0)
                ddlIndent.DataTextField = "indent_text"
                ddlIndent.DataValueField = "indent_id"
                ddlIndent.DataBind()
            End If
        End If
        ddlIndent.Items.Insert(0, New ListItem("All indents", String.Empty))
    End Sub

    Protected Sub ddlUnit_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs)
        Try
            ClosePanel()
            gvIndent.PageIndex = 0
            BindIndents()
            BindList()
        Catch ex As Exception
            ShowProblem("The indents could not be read.", ex)
        End Try
    End Sub

    Private Function ReadDate(ByVal text As String) As Date?
        Dim d As Date
        If Date.TryParseExact(If(text, "").Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, d) Then Return d
        Return Nothing
    End Function

    ''' <summary>Disabled indents of the vendor on screen, by indent id.</summary>
    Private disabledRows As New Dictionary(Of String, DataRow)(StringComparer.OrdinalIgnoreCase)

    Private Sub ReadDisabled(ByVal unit As String)
        disabledRows.Clear()
        Dim ds As DataSet = New IndentDepotLinkClass().GetDisabled(unit)
        If Not HasRows(ds) Then Exit Sub
        For Each dr As DataRow In ds.Tables(0).Rows
            disabledRows(Convert.ToString(dr("indent_id"))) = dr
        Next
    End Sub

    Protected Function IsDisabled(ByVal indentId As Object) As Boolean
        Return disabledRows.ContainsKey(Convert.ToString(indentId))
    End Function

    Private Sub BindList()
        If UnitCode = "" Then
            pnlList.Visible = False
            Exit Sub
        End If
        ' a picked indent is shown whatever its date
        Dim picked As Boolean = ddlIndent.SelectedValue <> ""
        Dim ds As DataSet = New IndentDepotLinkClass().GetList(UnitCode, ddlIndent.SelectedValue,
                                                               If(picked, CType(Nothing, Date?), ReadDate(txtFrom.Text)),
                                                               If(picked, CType(Nothing, Date?), ReadDate(txtTo.Text)))
        ReadDisabled(UnitCode)
        gvIndent.DataSource = ds
        gvIndent.DataBind()
        pnlList.Visible = True
    End Sub

    Protected Sub btnSearch_Click(ByVal sender As Object, ByVal e As EventArgs)
        If UnitCode = "" Then
            RmActionPopup.Show(Me, "Please select Vendor.", False)
            Exit Sub
        End If
        Try
            ClosePanel()
            gvIndent.PageIndex = 0
            BindList()
        Catch ex As Exception
            ShowProblem("The indents could not be read.", ex)
        End Try
    End Sub

    Protected Sub gvIndent_PageIndexChanging(ByVal sender As Object, ByVal e As GridViewPageEventArgs)
        gvIndent.PageIndex = e.NewPageIndex
        BindList()
    End Sub

    Protected Sub gvIndent_RowCommand(ByVal sender As Object, ByVal e As GridViewCommandEventArgs)
        If e.CommandName <> "PickIndent" Then Exit Sub
        Try
            PickedIndent = Convert.ToString(e.CommandArgument)
            PickedUnit = UnitCode
            BindDetail()
        Catch ex As Exception
            ShowProblem("The indent could not be opened.", ex)
        End Try
    End Sub

    Private Sub BindDetail()
        Dim ds As DataSet = New IndentDepotLinkClass().GetDetail(PickedUnit, PickedIndent)
        If Not HasRows(ds) OrElse ds.Tables.Count < 2 Then
            ClosePanel()
            Exit Sub
        End If
        Dim h As DataRow = ds.Tables(0).Rows(0)
        litIndent.Text = Convert.ToString(h("indent_id"))
        litDate.Text = If(IsDBNull(h("created_date")), "", Convert.ToDateTime(h("created_date")).ToString("dd-MMM-yyyy HH:mm", CultureInfo.InvariantCulture))
        litVehicle.Text = Convert.ToString(h("vehicle_number"))
        litTransporter.Text = Convert.ToString(h("transporter_name"))

        ReadDisabled(PickedUnit)
        Dim off As Boolean = IsDisabled(PickedIndent)
        pnlDisabled.Visible = off
        divAdd.Visible = Not off
        btnSave.Visible = Not off
        If off Then
            Dim d As DataRow = disabledRows(PickedIndent)
            litDisabled.Text = "This indent was disabled on " & Convert.ToDateTime(d("disabled_at")).ToString("dd-MMM-yyyy HH:mm", CultureInfo.InvariantCulture) &
                               ": 24 hours have passed since its first challan (" &
                               Convert.ToDateTime(d("first_challan_at")).ToString("dd-MMM-yyyy HH:mm", CultureInfo.InvariantCulture) &
                               "). It is no longer offered on Create Despatch Challan."
        End If

        rptDepots.DataSource = ds.Tables(1)
        rptDepots.DataBind()

        ' depots that can still be added: every depot except the Pando one and the ones already linked
        Dim taken As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each dr As DataRow In ds.Tables(1).Rows
            If Convert.ToString(dr("is_pando")) = "Y" OrElse Convert.ToString(dr("is_linked")) = "Y" Then taken.Add(Convert.ToString(dr("depot_code")).Trim())
        Next
        lstAdd.Items.Clear()
        Dim depots As DataSet = New Common().Getdepotname(String.Empty)
        If HasRows(depots) Then
            For Each dr As DataRow In depots.Tables(0).Rows
                Dim code As String = Convert.ToString(dr("depot_code")).Trim()
                If code <> "" AndAlso Not taken.Contains(code) Then lstAdd.Items.Add(New ListItem(Convert.ToString(dr("Depot_Name")), code))
            Next
        End If
        pnlEdit.Visible = True
    End Sub

    Protected Sub rptDepots_ItemDataBound(ByVal sender As Object, ByVal e As RepeaterItemEventArgs)
        If e.Item.ItemType <> ListItemType.Item AndAlso e.Item.ItemType <> ListItemType.AlternatingItem Then Exit Sub
        Dim r As DataRowView = CType(e.Item.DataItem, DataRowView)
        Dim linked As Boolean = Convert.ToString(r("is_linked")) = "Y"
        Dim usedCount As Integer = Convert.ToInt32(r("used_count"))
        Dim maxUse As Integer = Convert.ToInt32(r("max_use"))
        Dim used As Boolean = usedCount > 0
        Dim side As String = Convert.ToString(r("added_side"))

        Dim by As String = ""
        If Convert.ToString(r("is_pando")) = "Y" Then
            by = "Pando"
        ElseIf linked Then
            by = If(side = "HO", "HO", "Vendor") & " (" & Convert.ToString(r("added_by")) & ")"
        End If
        CType(e.Item.FindControl("litBy"), Literal).Text = by
        If linked AndAlso Not IsDBNull(r("added_on")) Then
            CType(e.Item.FindControl("litOn"), Literal).Text = Convert.ToDateTime(r("added_on")).ToString("dd-MMM-yyyy HH:mm", CultureInfo.InvariantCulture)
        End If

        ' the number belongs to the Pando depot and linked depots; the vendor cannot change one set by HO
        Dim hasLimit As Boolean = linked OrElse Convert.ToString(r("is_pando")) = "Y"
        Dim txt As TextBox = CType(e.Item.FindControl("txtMax"), TextBox)
        txt.Visible = hasLimit
        txt.Text = maxUse.ToString(CultureInfo.InvariantCulture)
        txt.Enabled = Not IsDisabled(PickedIndent) AndAlso (Not IsVendor OrElse Convert.ToString(r("limit_side")) <> "HO")
        CType(e.Item.FindControl("hdnMax"), HiddenField).Value = txt.Text

        Dim st As Label = CType(e.Item.FindControl("lblStatus"), Label)
        Dim full As Boolean = used AndAlso usedCount >= maxUse
        If used Then
            st.Text = If(full, "Used ", "Open - used ") & usedCount.ToString(CultureInfo.InvariantCulture) & " of " &
                      maxUse.ToString(CultureInfo.InvariantCulture) & " - challan " & Convert.ToString(r("challan_nos"))
        Else
            st.Text = "Open"
        End If
        st.CssClass = If(full, "idl-pill is-used", "idl-pill is-open")

        ' the vendor may remove only what the vendor side added; HO may remove any unused link
        CType(e.Item.FindControl("chkRemove"), CheckBox).Visible = linked AndAlso Not used AndAlso Not IsDisabled(PickedIndent) AndAlso (Not IsVendor OrElse side = "VENDOR")
    End Sub

    Protected Sub btnSave_Click(ByVal sender As Object, ByVal e As EventArgs)
        ' the indent and vendor come from view state, and a vendor login is held to its own unit
        If PickedIndent = "" OrElse PickedUnit = "" OrElse (IsVendor AndAlso PickedUnit <> Convert.ToString(userInfo.userBranchEntity)) Then
            ClosePanel()
            Exit Sub
        End If

        ' the scheduler may have disabled the indent after the page was opened
        Try
            ReadDisabled(PickedUnit)
            If IsDisabled(PickedIndent) Then
                BindDetail()
                BindList()
                RmActionPopup.Show(Me, "Nothing was saved: this indent has been disabled.", False)
                Exit Sub
            End If
        Catch ex As Exception
            ShowProblem("The links were NOT saved.", ex)
            Exit Sub
        End Try

        Dim add As New List(Of String)()
        For Each li As ListItem In lstAdd.Items
            If li.Selected Then add.Add(li.Value)
        Next
        Dim remove As New List(Of String)()
        For Each item As RepeaterItem In rptDepots.Items
            Dim chk As CheckBox = CType(item.FindControl("chkRemove"), CheckBox)
            If chk.Visible AndAlso chk.Checked Then remove.Add(CType(item.FindControl("hdnDepot"), HiddenField).Value)
        Next

        ' only the numbers the user changed, so HO and the vendor cannot overwrite each other
        Dim limits As New List(Of String)()
        For Each item As RepeaterItem In rptDepots.Items
            Dim txt As TextBox = CType(item.FindControl("txtMax"), TextBox)
            If Not txt.Visible OrElse Not txt.Enabled Then Continue For
            Dim depot As String = CType(item.FindControl("hdnDepot"), HiddenField).Value
            If remove.Contains(depot) Then Continue For
            Dim times As Integer
            If Not Integer.TryParse(txt.Text.Trim(), times) OrElse times < 1 OrElse times > 99 Then
                RmActionPopup.Show(Me, "Times allowed must be a number from 1 to 99.", False)
                Exit Sub
            End If
            If times.ToString(CultureInfo.InvariantCulture) <> CType(item.FindControl("hdnMax"), HiddenField).Value Then
                limits.Add(depot.Trim() & ":" & times.ToString(CultureInfo.InvariantCulture))
            End If
        Next
        If add.Count = 0 AndAlso remove.Count = 0 AndAlso limits.Count = 0 Then
            RmActionPopup.Show(Me, "Nothing to save. Pick a depot to link, change Times allowed, or tick Remove.", False)
            Exit Sub
        End If

        Try
            Dim ds As DataSet = New IndentDepotLinkClass().Save(PickedUnit, PickedIndent, String.Join(",", add), String.Join(",", remove),
                                                                If(IsVendor, "VENDOR", "HO"), Convert.ToString(userInfo.userIDEntity))
            Dim row As DataRow = ds.Tables(0).Rows(0)
            Dim problem As String = Convert.ToString(row("error_text"))
            If problem <> "" Then
                RmActionPopup.Show(Me, problem, False)
                Exit Sub
            End If

            Dim msg As String = "Saved. Depots linked: " & Convert.ToString(row("added")) & ", removed: " & Convert.ToString(row("removed")) & "."
            If Convert.ToInt32(row("kept_used")) > 0 Then msg &= vbLf & Convert.ToString(row("kept_used")) & " depot(s) not removed: the indent is already used there."
            If Convert.ToInt32(row("kept_other")) > 0 Then msg &= vbLf & Convert.ToString(row("kept_other")) & " depot(s) not removed: they were added by HO."

            ' always called: it also forgets the number of a depot that was just removed
            Dim limitRow As DataRow = New IndentDepotLinkClass().SaveLimits(PickedUnit, PickedIndent, String.Join(",", limits),
                                                                            If(IsVendor, "VENDOR", "HO"), Convert.ToString(userInfo.userIDEntity)).Tables(0).Rows(0)
            If Convert.ToString(limitRow("error_text")) <> "" Then msg &= vbLf & Convert.ToString(limitRow("error_text"))
            If Convert.ToInt32(limitRow("changed")) > 0 Then msg &= vbLf & "Times allowed changed for " & Convert.ToString(limitRow("changed")) & " depot(s)."
            If Convert.ToInt32(limitRow("below_used")) > 0 Then msg &= vbLf & Convert.ToString(limitRow("below_used")) & " number(s) not changed: lower than the times already used."
            If Convert.ToInt32(limitRow("kept_ho")) > 0 Then msg &= vbLf & Convert.ToString(limitRow("kept_ho")) & " number(s) not changed: they were set by HO."
            BindDetail()
            BindList()
            RmActionPopup.Show(Me, msg, True)
        Catch ex As Exception
            ShowProblem("The links were NOT saved.", ex)
        End Try
    End Sub

    Protected Sub btnClose_Click(ByVal sender As Object, ByVal e As EventArgs)
        ClosePanel()
    End Sub

    Private Sub ClosePanel()
        PickedIndent = ""
        PickedUnit = ""
        pnlEdit.Visible = False
    End Sub

    ''' <summary>Generic text for users; the technical detail only when the site runs with compilation debug="true".</summary>
    Private Sub ShowProblem(ByVal text As String, ByVal ex As Exception)
        If HttpContext.Current IsNot Nothing AndAlso HttpContext.Current.IsDebuggingEnabled Then text &= " [" & ex.Message & "]"
        RmActionPopup.Show(Me, text, False)
    End Sub
End Class
