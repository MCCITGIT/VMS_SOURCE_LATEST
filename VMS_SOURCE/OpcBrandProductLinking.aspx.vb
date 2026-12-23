Imports System.Collections.Generic
Imports System.Data
Imports VMS.Web

Partial Class OpcBrandProductLinking
    Inherits System.Web.UI.Page

    Dim userInfo As VMSUserEntity = New VMSUserEntity()
    Private Const ProductVertical As String = "RETAIL"
    Private Const BrandIdKey As String = "BrandId"

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        CheckLogin()
        Page.MaintainScrollPositionOnPostBack = True

        If Not IsPostBack Then
            PopulateBrand()
            PopulateProduct()

            Dim brandId As Integer
            If Integer.TryParse(Convert.ToString(Request.QueryString(BrandIdKey)), brandId) AndAlso brandId > 0 Then
                ViewState("EditBrandId") = brandId
                btnSubmit.Text = Constant.GeneralMessages.btnUpdate
                LoadSavedLinks(brandId)
            Else
                btnSubmit.Text = Constant.GeneralMessages.btnSubmit
            End If

            BindLinks()
        End If
    End Sub

    Private ReadOnly Property IsEditMode As Boolean
        Get
            Return ViewState("EditBrandId") IsNot Nothing
        End Get
    End Property

    Private ReadOnly Property EditBrandId As Integer
        Get
            Return Convert.ToInt32(ViewState("EditBrandId"))
        End Get
    End Property

    Private Sub LoadSavedLinks(ByVal brandId As Integer)
        Dim obj As New POLinkingRequestClass()
        Dim ds As DataSet = obj.GetBrandProductLinksByBrand(brandId)

        ViewState.Remove("BrandProductLinks")
        Dim dt As DataTable = GetLinks()
        Dim brandName As String = String.Empty

        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0) IsNot Nothing Then
            For Each saved As DataRow In ds.Tables(0).Rows
                brandName = Convert.ToString(saved("brand_name"))
                Dim row As DataRow = dt.NewRow()
                row("BrandId") = brandId.ToString()
                row("BrandName") = brandName
                row("ProductName") = Convert.ToString(saved("prd_name"))
                row("PrdCode") = Convert.ToString(saved("prd_code"))
                row("PrdSbl") = Convert.ToString(saved("prd_sbl"))
                dt.Rows.Add(row)
            Next
        End If
        ViewState("BrandProductLinks") = dt

        Dim brandItem As ListItem = ddlBrand.Items.FindByValue(brandId.ToString())
        If brandItem Is Nothing Then
            brandItem = New ListItem(If(String.IsNullOrWhiteSpace(brandName), brandId.ToString(), brandName), brandId.ToString())
            ddlBrand.Items.Add(brandItem)
        End If
        ddlBrand.ClearSelection()
        brandItem.Selected = True
        ddlBrand.Enabled = False
        ddlProduct.ClearSelection()
    End Sub

    Private Sub CheckLogin()
        If (Not (Session(Constant.SessionKeys.UserInfo) Is Nothing)) Then
            userInfo = CType(Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
        Else
            Response.Redirect("~/Login.aspx")
        End If
    End Sub

    Private Sub PopulateBrand()
        Dim obj As New POLinkingRequestClass()
        Dim ds As DataSet = obj.GetBrandProductLinkBrands()

        ddlBrand.Items.Clear()
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0) IsNot Nothing AndAlso ds.Tables(0).Rows.Count > 0 Then
            ddlBrand.DataSource = ds.Tables(0)
            ddlBrand.DataTextField = "brand_name"
            ddlBrand.DataValueField = "brand_id"
            ddlBrand.DataBind()
        End If
        ddlBrand.Items.Insert(0, New ListItem(Constant.Common.Selec, String.Empty, True))
    End Sub

    Private Sub PopulateProduct()
        Dim obj As New POLinkingRequestClass()
        Dim ds As DataSet = obj.GetBrandProductLinkProducts()

        ddlProduct.Items.Clear()
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0) IsNot Nothing AndAlso ds.Tables(0).Rows.Count > 0 Then
            Dim prdTbl As DataTable = ds.Tables(0).Copy()
            prdTbl.Columns.Add("prd_label", GetType(String))      ' 04-12-2026: show the 6 character code with the name
            For Each pr As DataRow In prdTbl.Rows
                pr("prd_label") = Convert.ToString(pr("prd_code")).Trim() & " - " & Convert.ToString(pr("prd_name")).Trim()
            Next
            ddlProduct.DataSource = prdTbl
            ddlProduct.DataTextField = "prd_label"
            ddlProduct.DataValueField = "prd_code"
            ddlProduct.DataBind()
        End If
    End Sub

    Private Function GetLinks() As DataTable
        Dim dt As DataTable = TryCast(ViewState("BrandProductLinks"), DataTable)

        If dt Is Nothing Then
            dt = New DataTable()
            dt.Columns.Add("BrandId", GetType(String))
            dt.Columns.Add("BrandName", GetType(String))
            dt.Columns.Add("ProductName", GetType(String))
            dt.Columns.Add("PrdCode", GetType(String))
            dt.Columns.Add("PrdSbl", GetType(String))
            ViewState("BrandProductLinks") = dt
        End If

        Return dt
    End Function

    Private Sub BindLinks()
        gvLinks.DataSource = GetLinks()
        gvLinks.DataBind()
    End Sub

    Private Sub ClearFieldErrors()
        ddlBrand.CssClass = "form-control select2"
        ddlProduct.CssClass = "form-control select2"
        valBrand.Text = String.Empty
        valProduct.Text = String.Empty
        valGrid.Text = String.Empty
    End Sub

    Private Sub SetFieldError(ByVal control As WebControl, ByVal messageLabel As Label, ByVal message As String)
        If control.CssClass.IndexOf("field-invalid", StringComparison.OrdinalIgnoreCase) < 0 Then
            control.CssClass = (control.CssClass & " field-invalid").Trim()
        End If
        messageLabel.Text = message
    End Sub

    Private Sub ShowMessage(ByVal message As String, ByVal isSuccess As Boolean)
        lblMessage.Text = String.Empty
        RmActionPopup.Show(Me, message, isSuccess)
    End Sub

    Protected Sub btnAdd_Click(ByVal sender As Object, ByVal e As EventArgs)
        ClearFieldErrors()
        lblMessage.Text = String.Empty

        Dim brandId As String = If(IsEditMode, EditBrandId.ToString(), ddlBrand.SelectedValue.Trim())

        If String.IsNullOrWhiteSpace(brandId) Then
            SetFieldError(ddlBrand, valBrand, "Please select a brand.")
            Return
        End If

        Dim selectedProducts As New List(Of ListItem)()
        For Each item As ListItem In ddlProduct.Items
            If item.Selected AndAlso Not String.IsNullOrWhiteSpace(item.Value) Then
                selectedProducts.Add(item)
            End If
        Next

        If selectedProducts.Count = 0 Then
            SetFieldError(ddlProduct, valProduct, "Please select at least one product.")
            Return
        End If

        Dim dt As DataTable = GetLinks()
        Dim addedCount As Integer = 0
        Dim skippedCount As Integer = 0

        For Each item As ListItem In selectedProducts
            Dim prdCode As String = item.Value.Trim()
            Dim alreadyAdded As Boolean = False

            For Each existing As DataRow In dt.Rows
                If String.Equals(Convert.ToString(existing("BrandId")), brandId, StringComparison.OrdinalIgnoreCase) AndAlso
                   String.Equals(Convert.ToString(existing("PrdSbl")), ProductVertical, StringComparison.OrdinalIgnoreCase) AndAlso
                   String.Equals(Convert.ToString(existing("PrdCode")), prdCode, StringComparison.OrdinalIgnoreCase) Then
                    alreadyAdded = True
                    Exit For
                End If
            Next

            If alreadyAdded Then
                skippedCount += 1
                Continue For
            End If

            Dim row As DataRow = dt.NewRow()
            row("BrandId") = brandId
            row("BrandName") = ddlBrand.SelectedItem.Text
            row("ProductName") = If(item.Text.StartsWith(item.Value.Trim() & " - "), item.Text.Substring(item.Value.Trim().Length + 3), item.Text)      ' grid keeps the plain name (the code has its own column)
            row("PrdCode") = prdCode
            row("PrdSbl") = ProductVertical
            dt.Rows.Add(row)
            addedCount += 1
        Next

        If addedCount = 0 Then
            SetFieldError(ddlProduct, valProduct, "Selected product(s) are already in the list.")
            Return
        End If

        ViewState("BrandProductLinks") = dt
        ddlProduct.ClearSelection()
        BindLinks()

        If skippedCount > 0 Then
            valProduct.Text = skippedCount.ToString() & " product(s) were already in the list and were not added again."
        End If
    End Sub

    Protected Sub gvLinks_RowCommand(ByVal sender As Object, ByVal e As GridViewCommandEventArgs)
        If e.CommandName <> "RemoveLink" Then
            Return
        End If

        Dim index As Integer
        If Not Integer.TryParse(Convert.ToString(e.CommandArgument), index) Then
            Return
        End If

        Dim dt As DataTable = GetLinks()
        If index >= 0 AndAlso index < dt.Rows.Count Then
            dt.Rows.RemoveAt(index)
            ViewState("BrandProductLinks") = dt
            BindLinks()
        End If
    End Sub

    Protected Sub btnSubmit_Click(ByVal sender As Object, ByVal e As EventArgs)
        CheckLogin()
        ClearFieldErrors()
        lblMessage.Text = String.Empty

        Dim dt As DataTable = GetLinks()
        If dt.Rows.Count = 0 Then
            valGrid.Text = "Add at least one brand and product link."
            Return
        End If

        Dim saveTable As DataTable = New DataTable()
        saveTable.Columns.Add("brand_id", GetType(Integer))
        saveTable.Columns.Add("prd_sbl", GetType(String))
        saveTable.Columns.Add("prd_code", GetType(String))

        For Each link As DataRow In dt.Rows
            Dim saveRow As DataRow = saveTable.NewRow()
            saveRow("brand_id") = Convert.ToInt32(link("BrandId"))
            saveRow("prd_sbl") = Convert.ToString(link("PrdSbl"))
            saveRow("prd_code") = Convert.ToString(link("PrdCode"))
            saveTable.Rows.Add(saveRow)
        Next

        Try
            Dim obj As New POLinkingRequestClass()
            Dim ds As DataSet
            If IsEditMode Then
                ds = obj.UpdateBrandProductLinks(EditBrandId, userInfo.userIDEntity, saveTable)
            Else
                ds = obj.InsertBrandProductLinks(userInfo.userIDEntity, saveTable)
            End If

            If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 Then
                Dim status As Integer = Convert.ToInt32(ds.Tables(0).Rows(0)("status"))
                Dim message As String = Convert.ToString(ds.Tables(0).Rows(0)("message"))

                If status = 1 Then
                    If IsEditMode Then
                        LoadSavedLinks(EditBrandId)
                    Else
                        ViewState.Remove("BrandProductLinks")
                        ddlBrand.SelectedIndex = 0
                        ddlProduct.ClearSelection()
                    End If
                    BindLinks()
                    ShowMessage(message, True)
                Else
                    ShowMessage(message, False)
                End If
            Else
                ShowMessage("Something went wrong. Try again.", False)
            End If
        Catch ex As Exception
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - log the error on the server, show only a generic message (was ex.ToString())
            ErrorLog.Write(ex, "OpcBrandProductLinking.btnSubmit_Click")
            Session(Constant.SessionKeys.ErrMessage) = ErrorLog.GenericMessage
            Response.Redirect("~/ExceptionPage.aspx")
        End Try
    End Sub

    Protected Sub btnReset_Click(ByVal sender As Object, ByVal e As EventArgs)
        ClearFieldErrors()
        lblMessage.Text = String.Empty

        If IsEditMode Then
            LoadSavedLinks(EditBrandId)
        Else
            ViewState.Remove("BrandProductLinks")
            If ddlBrand.Items.Count > 0 Then
                ddlBrand.SelectedIndex = 0
            End If
            ddlProduct.ClearSelection()
        End If
        BindLinks()
    End Sub

    Protected Sub btnBack_Click(ByVal sender As Object, ByVal e As EventArgs)
        Response.Redirect("~/OpcBrandProductLinkingList.aspx")
    End Sub
End Class
