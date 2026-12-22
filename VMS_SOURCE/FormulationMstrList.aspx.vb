Imports VMS.Web
Imports System.Data
Imports System.Data.SqlTypes
Imports System.Data.SqlClient
Imports VMS.DataAccess
Imports System.Collections.Generic
Partial Class FormulationMstrList
    Inherits System.Web.UI.Page
    Dim userInfo As VMSUserEntity = New VMSUserEntity()
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        CheckLogin()

        If Not IsPostBack Then
            BindDropdown()
            ddlView.SelectedValue = If(IsUnitUser(), StandardView, "NEGOTIATION")      ' 04-12-2026: vendor opens on the standards to price; HO on what is pending / rejected (needs HO action)
            ' 28-10-2026: the "Material Dept Rate Review" menu opens this list as ?view=MATERIAL = formulations awaiting the comparison
            If String.Equals(Request.QueryString("view"), "MATERIAL", StringComparison.OrdinalIgnoreCase) Then
                If ddlView.Items.FindByValue(MaterialView) Is Nothing Then ddlView.Items.Insert(0, New ListItem("Awaiting Material Dept comparison", MaterialView))
                ddlView.SelectedValue = MaterialView
            End If
            tr1.Visible = False : trStd.Visible = False      ' 08-12-2026 MUKESH BHAGAT: no list until Search is pressed
        End If
    End Sub

    Private Const MaterialView As String = "MATERIAL"

    ''' <summary>List rows for a view mode. MATERIAL is not a mode of the SP: it is the ALL list reduced to status PENDING_MATERIAL.</summary>
    Private Shared Function ListForView(ByVal obj As OPC_VendorClass, ByVal brand As String, ByVal vendor As String, ByVal product As String, ByVal viewMode As String) As DataTable
        Dim material As Boolean = String.Equals(viewMode, MaterialView, StringComparison.OrdinalIgnoreCase)
        ' 08-12-2026 MUKESH BHAGAT: INACTIVE, like MATERIAL, is the full list reduced to one status
        Dim onlyStatus As String = If(material, "PENDING_MATERIAL", If(String.Equals(viewMode, "INACTIVE", StringComparison.OrdinalIgnoreCase), "INACTIVE", ""))
        Dim ds As DataSet = obj.ListSkuFormulation(brand, vendor, product, "N", If(onlyStatus <> "", "ALL", viewMode))
        Dim table As DataTable = RmGridHelper.GetTable(ds)
        If onlyStatus <> "" AndAlso table IsNot Nothing AndAlso table.Columns.Contains("sf_status") Then
            Dim rows() As DataRow = table.Select("sf_status = '" & onlyStatus & "'")
            table = If(rows.Length > 0, rows.CopyToDataTable(), table.Clone())
        End If
        If table IsNot Nothing Then
            ' 08-12-2026 MUKESH BHAGAT: brand without its code; release date = date the release takes effect (none while under negotiation)
            RemoveBrandCode(table, "sf_brand_code")
            table.Columns.Add("release_date", GetType(String))
            For Each r As DataRow In table.Rows
                r("release_date") = If(IsDBNull(r("sf_release_no")) OrElse IsDBNull(r("sf_valid_from")), "-", Convert.ToDateTime(r("sf_valid_from")).ToString("dd/MM/yyyy"))
            Next
        End If
        Return table
    End Function

    Private Shared Sub RemoveBrandCode(ByVal table As DataTable, ByVal codeColumn As String)
        If Not table.Columns.Contains("brand_name") OrElse Not table.Columns.Contains(codeColumn) Then Exit Sub
        table.Columns("brand_name").ReadOnly = False
        For Each r As DataRow In table.Rows
            Dim name As String = Convert.ToString(r("brand_name")).Trim()
            Dim tail As String = "-" & Convert.ToString(r(codeColumn)).Trim()
            If name.EndsWith(tail, StringComparison.OrdinalIgnoreCase) Then r("brand_name") = name.Substring(0, name.Length - tail.Length)
        Next
    End Sub
    Protected Function IsUnitUser() As Boolean
        Return userInfo.userGroupCodeEntity = Constant.UserFormAccess.UNIT
    End Function

    Private Const StandardView As String = "STANDARD"

    ''' <summary>04-12-2026: plain words for the status of the vendor's own formulation of a standard.</summary>
    Protected Function OwnStatusText(ByVal status As Object) As String
        Select Case Convert.ToString(status).Trim().ToUpperInvariant()
            Case "" : Return "Not yet priced"
            Case "PENDING" : Return "Submitted - waiting for HO"
            Case "PENDING_MATERIAL" : Return "With HO (under review)"
            Case "PENDING_HO" : Return "Waiting for HO decision"
            Case "PENDING_VENDOR" : Return "HO revised the rate - your reply needed"
            Case "REJECTED" : Return "Rejected by HO - resubmit"
            Case "APPROVED" : Return "Approved - in force"
            Case "SCHEDULED" : Return "Approved - starts on its effective date"
            Case Else : Return "You have one (" & Convert.ToString(status).Trim() & ")"
        End Select
    End Function

    ''' <summary>The action of a standard row. A vendor who already has a formulation of it opens THAT one (a second one must never be started: it would replace the pending one).</summary>
    Protected Function StdActionCommand(ByVal vendorSfId As Object) As String
        Return If(IsUnitUser() AndAlso ParseId(vendorSfId) > 0, "OpenOwn", "OpenStd")
    End Function

    Protected Function StdActionArg(ByVal ssfId As Object, ByVal vendorSfId As Object) As String
        Return If(IsUnitUser() AndAlso ParseId(vendorSfId) > 0, Convert.ToString(ParseId(vendorSfId)), Convert.ToString(ssfId))
    End Function

    Protected Function StdActionText(ByVal vendorStatus As Object) As String
        If Not IsUnitUser() Then Return "Open"
        Select Case Convert.ToString(vendorStatus).Trim().ToUpperInvariant()
            Case "" : Return "Enter rates"
            Case "PENDING_VENDOR" : Return "Respond"
            Case "REJECTED" : Return "Open / resubmit"
            Case Else : Return "View"
        End Select
    End Function

    Protected Function StdActionIcon(ByVal vendorStatus As Object) As String
        If Not IsUnitUser() Then Return "fa fa-eye"
        Select Case Convert.ToString(vendorStatus).Trim().ToUpperInvariant()
            Case "" : Return "fa fa-pen"
            Case "PENDING_VENDOR", "REJECTED" : Return "fa fa-reply"
            Case Else : Return "fa fa-eye"
        End Select
    End Function

    Private Shared Function ParseId(ByVal o As Object) As Integer
        Dim i As Integer = 0
        If o IsNot Nothing AndAlso Not IsDBNull(o) Then Integer.TryParse(Convert.ToString(o), i)
        Return i
    End Function

    ''' <summary>"Vendors priced" cell of the Standard view: HO sees how many vendors already have a formulation of it; a vendor sees whether it has one.</summary>
    Protected Function StandardUsageText(ByVal vendorsUsed As Object, ByVal vendorStatus As Object) As String
        If IsUnitUser() Then Return OwnStatusText(vendorStatus)
        Return Convert.ToString(vendorsUsed)
    End Function

    ''' <summary>The "Standard formulations (HO)" view: one row per active standard. A vendor sees only the standards inside its Vendor Scope.</summary>
    Private Sub BindStandard()
        tr1.Visible = False : trStd.Visible = True
        Dim vendorCode As String = If(IsUnitUser(), Convert.ToString(userInfo.userBranchEntity).Trim(), "")
        Dim ds As DataSet = New OPC_VendorClass().ListStdFormulations(ddlBrand.SelectedValue, hdnProductCode.Value, vendorCode)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then
            Dim tb As DataTable = ds.Tables(0)
            If Not tb.Columns.Contains("vendor_sf_id") Then tb.Columns.Add("vendor_sf_id", GetType(Integer))
            If Not tb.Columns.Contains("vendor_sf_status") Then tb.Columns.Add("vendor_sf_status", GetType(String))
            If vendorCode <> "" Then
                Dim own As DataTable = New OPC_VendorClass().GetVendorCurrentPerStandard(vendorCode)
                For Each r As DataRow In tb.Rows
                    Dim m() As DataRow = own.Select("brand_code = '" & Convert.ToString(r("ssf_brand_code")).Replace("'", "''") & "' AND product_code = '" & Convert.ToString(r("ssf_product_code")).Replace("'", "''") & "' AND shade_code = '" & Convert.ToString(r("ssf_shade_code")).Replace("'", "''") & "'")
                    If m.Length > 0 Then r("vendor_sf_id") = Convert.ToInt32(m(0)("sf_id")) : r("vendor_sf_status") = Convert.ToString(m(0)("sf_status")).Trim()
                Next
            End If
        End If
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then RemoveBrandCode(ds.Tables(0), "ssf_brand_code")
        RmGridHelper.BindPaged(gvStandardList, ds)
        lblStdSub.Text = If(IsUnitUser(), "Standards inside your Vendor Scope. Click 'Enter rates' to price one: the raw materials and percentages arrive locked, you enter your prices and packaging. A standard you have already priced opens your own formulation instead.",
                                          "The raw materials and percentages HO defined, one row per brand / product / shade. Open one to change it - saving creates a new version.")
    End Sub

    Protected Sub gvStandardList_PageIndexChanging(sender As Object, e As GridViewPageEventArgs) Handles gvStandardList.PageIndexChanging
        gvStandardList.PageIndex = e.NewPageIndex
        BindStandard()
    End Sub

    Protected Sub gvStandardList_RowCommand(sender As Object, e As GridViewCommandEventArgs) Handles gvStandardList.RowCommand
        If e.CommandName = "OpenOwn" Then
            Dim own As Integer = 0
            If Integer.TryParse(Convert.ToString(e.CommandArgument), own) AndAlso own > 0 Then Response.Redirect("Product_Formulation.aspx?id=" & own, False) : Context.ApplicationInstance.CompleteRequest()
            Exit Sub
        End If
        If e.CommandName <> "OpenStd" Then Exit Sub
        Dim id As Integer = 0
        If Not Integer.TryParse(Convert.ToString(e.CommandArgument), id) OrElse id <= 0 Then Exit Sub
        Response.Redirect("Product_Formulation.aspx?std=" & id, False)        ' HO: standard entry mode with this standard loaded; vendor: a new formulation preselected on it
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Private Sub CheckLogin()
        If (Not (Session(Constant.SessionKeys.UserInfo) Is Nothing)) Then
            userInfo = CType(Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
        Else
            Response.Redirect("~/Login.aspx")
        End If
    End Sub

    Private Sub BindDropdown()
        BrandDetailsListLoad()
        VendorDetailsListLoad()
        RawMaterialListLoad()
    End Sub

    Private Sub BrandDetailsListLoad()
        Dim ds As DataSet
        Dim obj As New OPC_VendorClass()
        ds = obj.BindBrandMasterList()

        If (Not (ds Is Nothing) AndAlso ds.Tables.Count > 0) Then
            If (Not (ds.Tables(0) Is Nothing) AndAlso ds.Tables(0).Rows.Count > 0) Then
                ddlBrand.DataSource = ds
                ddlBrand.DataTextField = "brand_name"
                ddlBrand.DataValueField = "brand_id"
                ddlBrand.DataBind()
            Else
                ddlBrand.DataSource = Nothing
                ddlBrand.DataBind()
            End If
            ddlBrand.Items.Insert(0, New ListItem(Constant.Common.Selec, String.Empty, True))
        End If
    End Sub
    <System.Web.Script.Services.ScriptMethod(),
    System.Web.Services.WebMethod()>
    Public Shared Function ProductSearch(ByVal prefixText As String) As String()
        Dim productDetails As List(Of String) = New List(Of String)()

        If String.IsNullOrWhiteSpace(prefixText) OrElse prefixText.Trim().Length < 3 Then
            Return productDetails.ToArray()
        End If

        Try
            Dim obj As New OPC_VendorClass()
            Dim ds As DataSet = obj.GetStdProductSearch(prefixText.Trim(), 0)      ' 08-12-2026 MUKESH BHAGAT: one line per product

            If Not ds Is Nothing AndAlso ds.Tables.Count > 0 AndAlso Not ds.Tables(0) Is Nothing Then
                For Each dr As DataRow In ds.Tables(0).Rows
                    Dim productCode As String = Convert.ToString(dr("product_code")).Trim()
                    Dim productName As String = System.Text.RegularExpressions.Regex.Replace(Convert.ToString(dr("product_name")).Trim(), "\s*\((\s*[\d.]+\s+[A-Za-z]+\s*,?)+\)$", "")

                    If productName <> "" AndAlso productCode <> "" Then
                        productDetails.Add(AjaxControlToolkit.AutoCompleteExtender.CreateAutoCompleteItem(productName, productCode))
                    End If
                Next
            End If
        Catch ex As Exception
            ' Keep autocomplete resilient; return collected items.
        End Try

        Return productDetails.ToArray()
    End Function
    Private Sub RawMaterialListLoad()
        Dim ds As DataSet
        Dim obj As New OPC_VendorClass()
        ds = obj.GetRawMaterial()

        If (Not (ds Is Nothing) AndAlso ds.Tables.Count > 0) Then
            If (Not (ds.Tables(0) Is Nothing) AndAlso ds.Tables(0).Rows.Count > 0) Then
                ddlRawMat.DataSource = ds
                ddlRawMat.DataTextField = "Raw_Mat_Name"
                ddlRawMat.DataValueField = "Raw_Mat_Code"
                ddlRawMat.DataBind()
            Else
                ddlRawMat.DataSource = Nothing
                ddlRawMat.DataBind()
            End If
            ddlRawMat.Items.Insert(0, New ListItem(Constant.Common.Selec, String.Empty, True))
        End If
    End Sub
    Private Sub Binddata()
        If String.Equals(ddlView.SelectedValue, StandardView, StringComparison.OrdinalIgnoreCase) Then BindStandard() : Exit Sub
        tr1.Visible = True : trStd.Visible = False
        Dim ds As DataSet
        Dim obj As New OPC_VendorClass()
        ' V2 (MUKESH BHAGAT 09-Oct-2026): versioned SKU formulation list - current versions only; columns aliased for the existing grid
        Dim vendorFilter As String = If(IsUnitUser(), Convert.ToString(userInfo.userBranchEntity).Trim(), ddlvendor.SelectedValue)   ' a vendor user is always limited to its own unit
        Dim table As DataTable = ListForView(obj, ddlBrand.SelectedValue, vendorFilter, hdnProductCode.Value, ddlView.SelectedValue)
        If table IsNot Nothing Then
            Dim map As New Dictionary(Of String, String) From {{"sf_id", "fh_id"}, {"brand_name", "Brand_Name"}, {"sf_brand_code", "Brand_Code"}, {"sf_vendor_code", "vendor_code"}, {"sf_product_code", "Sku_Code"}, {"product_name", "Sku_Desc"}}
            For Each kv In map
                If table.Columns.Contains(kv.Key) AndAlso Not table.Columns.Contains(kv.Value) Then table.Columns(kv.Key).ColumnName = kv.Value
            Next
        End If
        RmGridHelper.BindPaged(gvFormulationList, table)
        hdnFormulationPage.Value = gvFormulationList.PageIndex.ToString()
        UpdateSummary(table)
    End Sub

    Private Sub UpdateSummary(ByVal sourceTable As DataTable)
        Dim totalCount As Integer = 0
        Dim brandCount As Integer = 0
        Dim skuCount As Integer = 0

        If sourceTable IsNot Nothing Then
            totalCount = sourceTable.Rows.Count
            Dim brands As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim skus As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim brandColumn As String = If(sourceTable.Columns.Contains("Brand_Code"), "Brand_Code", If(sourceTable.Columns.Contains("Brand_Name"), "Brand_Name", String.Empty))
            Dim skuColumn As String = If(sourceTable.Columns.Contains("Sku_Code"), "Sku_Code", If(sourceTable.Columns.Contains("Sku_Desc"), "Sku_Desc", String.Empty))

            For Each row As DataRow In sourceTable.Rows
                If brandColumn <> "" Then
                    Dim brandValue As String = Convert.ToString(row(brandColumn)).Trim()
                    If brandValue <> "" Then
                        brands.Add(brandValue)
                    End If
                End If
                If skuColumn <> "" Then
                    Dim skuValue As String = Convert.ToString(row(skuColumn)).Trim()
                    If skuValue <> "" Then
                        skus.Add(skuValue)
                    End If
                End If
            Next

            brandCount = brands.Count
            skuCount = skus.Count
        End If

        'lblTotalCount.Text = totalCount.ToString()
        'lblBrandCount.Text = brandCount.ToString()
        'lblSkuCount.Text = skuCount.ToString()
    End Sub
    Protected Sub gvFormulationList_RowCommand(sender As Object, e As GridViewCommandEventArgs) Handles gvFormulationList.RowCommand
        Try
            If e.CommandName = "View" Then
                Dim row As GridViewRow = Nothing
                Dim clickedControl As Control = TryCast(e.CommandSource, Control)
                If Not clickedControl Is Nothing Then
                    row = TryCast(clickedControl.NamingContainer, GridViewRow)
                End If

                If row Is Nothing Then
                    Dim rowIndex As Integer = 0
                    If Integer.TryParse(Convert.ToString(e.CommandArgument), rowIndex) AndAlso rowIndex >= 0 AndAlso rowIndex < gvFormulationList.Rows.Count Then
                        row = gvFormulationList.Rows(rowIndex)
                    End If
                End If

                If row Is Nothing Then
                    Throw New Exception("Unable to determine selected row.")
                End If

                Dim hdnBrandCode As HiddenField = CType(row.FindControl("hdnbrandcode"), HiddenField)
                'Dim hdnRawCode As HiddenField = CType(row.FindControl("hdnRawCode"), HiddenField)
                Dim hdnSkuCode As HiddenField = CType(row.FindControl("hdnskucode"), HiddenField)
                Dim hdnid As HiddenField = CType(row.FindControl("hdnid"), HiddenField)

                Dim brandCode As String = If(hdnBrandCode Is Nothing, String.Empty, Convert.ToString(hdnBrandCode.Value))
                ' Dim rawCode As String = If(hdnRawCode Is Nothing, String.Empty, Convert.ToString(hdnRawCode.Value))
                Dim produCode As String = If(hdnSkuCode Is Nothing, String.Empty, Convert.ToString(hdnSkuCode.Value))
                Dim id As String = If(hdnid Is Nothing, String.Empty, Convert.ToString(hdnid.Value))

                'Dim redirectUrl = "FormulationMaster.aspx?brandcode=" & Server.UrlEncode(brandCode) & "&rawcode=" & Server.UrlEncode(rawCode) & "&producode=" & Server.UrlEncode(produCode)
                Dim redirectUrl = "Product_Formulation.aspx?id=" & Server.UrlEncode(id)     ' id = sf_id of the current version
                Response.Redirect(redirectUrl, False)
                Context.ApplicationInstance.CompleteRequest()
                Exit Sub
            End If
        Catch ex As System.Threading.ThreadAbortException
            ' Ignore redirect thread-abort behavior.
        Catch ex As Exception
            Dim returnUrl As String = "~/XP_ExceptionPage.aspx"
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - log the exception, show only a generic message (was ex.Message)
            ErrorLog.Write(ex, "FormulationMstrList.gvFormulationList_RowCommand")
            Session(Constant.SessionKeys.ErrMessage) = ErrorLog.GenericMessage
            Response.Redirect(returnUrl)
        End Try
    End Sub
    Protected Sub ImgbtnAdd_Click(sender As Object, e As EventArgs) Handles ImgbtnAdd.Click
        'Response.Redirect("~/FormulationMaster.aspx")
        Response.Redirect("~/Product_Formulation.aspx")
    End Sub
    Protected Sub imgbtnSearch_Click(sender As Object, e As EventArgs) Handles imgbtnSearch.Click
        gvFormulationList.PageIndex = 0
        gvStandardList.PageIndex = 0
        Binddata()
    End Sub
    Protected Sub gvFormulationList_PageIndexChanging(sender As Object, e As GridViewPageEventArgs) Handles gvFormulationList.PageIndexChanging
        gvFormulationList.PageIndex = e.NewPageIndex
        Binddata()
    End Sub

    <System.Web.Services.WebMethod()>
    Public Shared Function GetMoreFormulations(pageIndex As Integer, brand As String, vendor As String, productCode As String, viewMode As String) As Object
        Dim vendorFilter As String = If(vendor, String.Empty)
        Dim sessionUser = System.Web.HttpContext.Current.Session(Constant.SessionKeys.UserInfo)
        If sessionUser IsNot Nothing Then
            Dim info As VMSUserEntity = CType(sessionUser, VMSUserEntity)
            If info.userGroupCodeEntity = Constant.UserFormAccess.UNIT Then
                vendorFilter = Convert.ToString(info.userBranchEntity).Trim()
            End If
        End If

        Dim obj As New OPC_VendorClass()
        Dim table As DataTable = ListForView(obj, If(brand, String.Empty), vendorFilter, If(productCode, String.Empty), If(String.IsNullOrEmpty(viewMode), "ALL", viewMode))     ' 28-10-2026: default = Everything
        If table IsNot Nothing Then
            Dim map As New Dictionary(Of String, String) From {{"sf_id", "fh_id"}, {"brand_name", "Brand_Name"}, {"sf_brand_code", "Brand_Code"}, {"sf_vendor_code", "vendor_code"}, {"sf_product_code", "Sku_Code"}, {"product_name", "Sku_Desc"}}
            For Each kv In map
                If table.Columns.Contains(kv.Key) AndAlso Not table.Columns.Contains(kv.Value) Then table.Columns(kv.Key).ColumnName = kv.Value
            Next
        End If

        Dim rows As New List(Of Object)
        Dim total As Integer = 0
        Const pageSize As Integer = 10
        If table IsNot Nothing Then
            total = table.Rows.Count
            Dim start As Integer = pageIndex * pageSize
            Dim last As Integer = Math.Min(start + pageSize, total) - 1
            For i As Integer = start To last
                Dim r As DataRow = table.Rows(i)
                rows.Add(New With {
                    .fh_id = Convert.ToString(r("fh_id")),
                    .Brand_Name = Convert.ToString(r("Brand_Name")),
                    .vendor_name = Convert.ToString(r("vendor_name")),
                    .Sku_Desc = Convert.ToString(r("Sku_Desc")),
                    .version_text = Convert.ToString(r("version_text")),
                    .release_date = Convert.ToString(r("release_date")),
                    .sf_sku_price = FormatSkuPrice(r("sf_sku_price")),
                    .sf_status = Convert.ToString(r("sf_status")),
                    .pack_count = Convert.ToString(r("pack_count"))
                })
            Next
        End If

        Return New With {.rows = rows, .total = total}
    End Function

    Private Shared Function FormatSkuPrice(ByVal value As Object) As String
        If value Is Nothing OrElse IsDBNull(value) OrElse Convert.ToString(value).Trim() = "" Then
            Return String.Empty
        End If
        Dim price As Decimal
        If Decimal.TryParse(Convert.ToString(value), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, price) OrElse Decimal.TryParse(Convert.ToString(value), price) Then
            Return price.ToString("0.00")
        End If
        Return Convert.ToString(value)
    End Function

    Private Sub VendorDetailsListLoad()
        Dim ds As DataSet
        Dim obj As New OPC_VendorClass()
        ds = obj.GetUnitName(Constant.Common.ActiveStatus)

        If (Not (ds Is Nothing) AndAlso ds.Tables.Count > 0) Then
            If (Not (ds.Tables(0) Is Nothing) AndAlso ds.Tables(0).Rows.Count > 0) Then
                ddlvendor.DataSource = ds
                ddlvendor.DataTextField = "unit_name"
                ddlvendor.DataValueField = "unit_code"
                ddlvendor.DataBind()
            Else
                ddlvendor.DataSource = Nothing
                ddlvendor.DataBind()
            End If
            ddlvendor.Items.Insert(0, New ListItem(Constant.Common.Selec, String.Empty, True))
        End If
        ' a vendor (UNIT) user sees only its own data: unit preselected and the filter hidden. HO and SYSADMIN choose the vendor.
        If IsUnitUser() Then
            Dim own As String = Convert.ToString(userInfo.userBranchEntity).Trim()
            If ddlvendor.Items.FindByValue(own) IsNot Nothing Then ddlvendor.SelectedValue = own
            ddlvendor.Enabled = False
            colVendorFilter.Visible = False
        End If
    End Sub
End Class
