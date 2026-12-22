Imports System.Collections.Generic
Imports System.Data
Imports System.Globalization
Imports System.Linq
Imports System.Text
Imports System.Configuration
Imports VMS.Web
Imports System.Data.SqlClient

''' <summary>
''' Product Formulation Master (V2, 09-Oct-2026 - MUKESH BHAGAT).
''' Section 1 - one line per raw material of the SKU: consumption ratio (total 100 %) + price.
''' Section 2 - packaging cost per pack size: material lines + processing fee + labour charge + margin %
'''             (margin on SKU price + material + processing + labour). At least one pack is mandatory.
''' One Submit saves everything through [opc_sku_formulation_save], which always creates a NEW VERSION of
''' brand + vendor + SKU (old versions are kept). The SP returns Status 2 when nothing changed; the page also
''' blocks the submit on the client when the data equals the loaded snapshot.
''' ?id= = sf_id of the version to open (list always passes the current one).
''' </summary>
Partial Class Product_Formulation
    Inherits System.Web.UI.Page
    Dim userInfo As VMSUserEntity = New VMSUserEntity()
    Private Const GridTableKey As String = "VendorRawMatGridTable"
    Private Const PackHdrKey As String = "PackagingHdrTable"
    Private Const PackDtlKey As String = "PackagingDtlTable"
    Private Const SnapshotKey As String = "LoadedSnapshot"
    Private gridRatioTotal As Decimal = 0D
    Private gridSkuPrice As Decimal = 0D

    ' Modified by MUKESH BHAGAT 17-12-2026 - formulation A1-A6: vendor-specific standard, location freight, renegotiation, Material Dept
    ' review by selected raw materials, per-pack Discount / Freight Cost instead of Margin. Everything new is behind Vr2() = the Support
    ' Override FORMULATION_VR2 (default Y); N = the old procedures and the old screen (margin, common freight, no renegotiation).
    ' Modified by MUKESH BHAGAT 17-Dec-2026 (fix3) - depot freight is read only in a rate revision (also the Discount box); ValidateDepotFreight names saved-but-inactive depots and echoes no posted code;
    ' legacy pack freight note; mail delivered price uses the 2dp pack total like the page script; SP messages are HtmlEncoded before the popup.
    ' Modified by MUKESH BHAGAT 17-12-2026 - depot freight: Depots multi-select after Shade + "Location-wise freight" input grid (depot x pack size, Rs per kg, delivered price);
    ' per-pack Freight Cost removed (freight_amt always 0); saved through opc_sku_formulation_save_vr3 (@depot_freight); mails carry the depot x pack table.
    ' Modified by MUKESH BHAGAT 18-Dec-2026 - pack sizes open by default for a new entry; a ticked pack with no entry (no material amount, processing fee, labour, discount or depot freight above 0) is silently
    ' skipped on Submit (PackRows / PackEntered / DropEmptyPacks); at least one pack must be entered. Page script: PF_SKIP, pfPackEntered.
    Private _vr2 As Nullable(Of Boolean)
    Protected Function Vr2() As Boolean
        If Not _vr2.HasValue Then
            Try
                _vr2 = SupportOverrideClass.FormulationVr2()
            Catch
                _vr2 = True
            End Try
        End If
        Return _vr2.Value
    End Function

    ''' <summary>The formulation read through the _vr2 procedure (discount / freight per pack, renegotiation columns) or the old one.</summary>
    Private Function GetFormulationDs(ByVal sfId As Integer) As DataSet
        If Vr2() Then Return New OPC_VendorClass().GetSkuFormulationVr2(sfId)
        Return New OPC_VendorClass().GetSkuFormulation(sfId)
    End Function

    ''' <summary>True while the loaded row belongs to a price renegotiation by HO MAIN (the approved release it was opened on, or its revision).</summary>
    Private Function RenegoMode() As Boolean
        Return Vr2() AndAlso Convert.ToString(ViewState("RenegoMode")) = "Y"
    End Function

    ''' <summary>The Material Dept sees raw material prices only: no packaging section for a Material Dept login (HO keeps everything).</summary>
    Protected Function HidePackaging() As Boolean
        Return Vr2() AndAlso (MaterialMode() OrElse (IsMaterialUser() AndAlso Not IsHoUser()))
    End Function

    ''' <summary>Note beside a pack that was saved with the old margin: the margin is no longer applied to a new price.</summary>
    Protected Function LegacyMarginNote(ByVal margin As Object) As String
        If Not Vr2() Then Return ""
        Dim m As Decimal = ParseDecimal(Convert.ToString(margin))
        If m <= 0D Then Return ""
        Return "<span class='pf-muted' style='margin-left:8px;font-size:11px;'>saved with the old margin " & m.ToString("0.##", CultureInfo.InvariantCulture) & " % (no longer used - a new save has none)</span>"
    End Function

    ''' <summary>Modified by MUKESH BHAGAT 17-Dec-2026: note on a pack loaded with an old pack freight (pch_freight_amt &gt; 0): that freight was part of the stored price and is not carried on.</summary>
    Protected Function LegacyFreightNote(ByVal packSize As Object) As String
        If Not Vr2() Then Return ""
        Dim h As Hashtable = TryCast(ViewState("LegacyFrt"), Hashtable)
        If h Is Nothing Then Return ""
        Dim k As String = Convert.ToString(packSize).Trim().ToLowerInvariant()
        If Not h.ContainsKey(k) Then Return ""
        Return "<span class='pf-muted' style='margin-left:8px;font-size:11px;'>old pack freight Rs " & Server.HtmlEncode(Convert.ToString(h(k))) & " was part of the stored price - enter freight per depot below</span>"
    End Function

    ''' <summary>HO ticks the raw materials to send for review: only on the newest revision waiting for HO (or already with the Material Dept).</summary>
    Private Function MatSelectMode() As Boolean
        Return Convert.ToString(ViewState("MatSelectMode")) = "Y"
    End Function

    ''' <summary>"|code|code|" of the raw materials selected in the latest send to the Material Dept (empty = no selection known).</summary>
    Private Function MatSelectedText() As String
        Return Convert.ToString(ViewState("MatSel"))
    End Function

    Private Function IsMatSelected(ByVal code As String) As Boolean
        Return MatSelectedText().IndexOf("|" & Convert.ToString(code).Trim().ToUpperInvariant() & "|", StringComparison.Ordinal) >= 0
    End Function

    Protected Sub Page_PreRender(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.PreRender
        If Not txtProductSearch.Enabled OrElse String.Equals(txtProductSearch.Attributes("readonly"), "readonly", StringComparison.OrdinalIgnoreCase) Then
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "lockProductSearch", "syncProductResetButtonState();", True)
        End If
        hdnSnapshot.Value = Convert.ToString(ViewState(SnapshotKey))
        ' raw material search shows the manual items of this vendor unit only (HO: the vendor selected on the page; the browser keeps it in sync when the dropdown changes)
        aceRawMaterialSearch.ContextKey = If(IsStdMode(), "STD", If(userInfo.userGroupCodeEntity = Constant.UserFormAccess.UNIT, Convert.ToString(userInfo.userBranchEntity).Trim(), ddlvendor.SelectedValue))
        aceProductSearch.ContextKey = ProductSearchContext()      ' product search = vendor's scope, limited to the selected brand's links
        hdnVendorUnit.Value = CurrentVendor()              ' the browser reads the vendor from here when the Vendor dropdown is not on the page (UNIT login)
        If IsPostBack AndAlso userInfo.userGroupCodeEntity = Constant.UserFormAccess.UNIT Then HideVendorColumn()
        If Not CanSeeInternal() OrElse IsStdMode() Then HideInternalColumns()      ' Material Dept figures are never rendered for a vendor (nor in the HO standard entry)
        If CanSeeInternal() AndAlso Not IsStdMode() Then pfSectionEntry.Attributes("class") = "pf-section pf-has-internal"      ' room for the two internal columns
        ' 17-12-2026: with FORMULATION_VR2 freight is a per-pack field for every vendor (the unit_freight_yn gate and the common box are gone)
        divFreight.Visible = If(Vr2(), False, FreightAllowed())          ' old: freight only for vendors onboarded with freight = Y
        ApplyModeUi()
        RenderDepotFreight()
        If LastSentRates().Count > 0 Then pfSectionEntry.Attributes("class") = Convert.ToString(pfSectionEntry.Attributes("class")).Replace(" pf-has-sent", "") & " pf-has-sent"      ' one more column: narrower ones
        LastApprovedRates()
        litLastPack.Text = ""      ' 09-12-2026: the figures now sit beside each pack's entry fields (Last sent / Last approved columns)
        ' 09-12-2026 MUKESH BHAGAT: when the pack list is locked (view / revision) only the packs of this version are listed - not the other sizes of the scope
        If Not cblPacks.Enabled Then
            For i As Integer = cblPacks.Items.Count - 1 To 0 Step -1
                If Not cblPacks.Items(i).Selected AndAlso cblPacks.Items.Cast(Of ListItem)().Any(Function(x) x.Selected) Then cblPacks.Items.RemoveAt(i)
            Next
        End If
    End Sub

    ''' <summary>HO standard formulation mode (02-11-2026): an HO / SYSADMIN user on the page without ?id (the old "new formulation" entry).
    ''' HO enters brand + product + shade and the raw materials with their percentage once; no vendor, price, supplier or packaging.
    ''' A vendor never sees this mode: its page is pre-filled from the standard and only prices and packaging are typed.</summary>
    Protected Function IsStdMode() As Boolean
        If Not IsHoUser() Then Return False
        Dim id As Integer = ParseInteger(hdnId.Value)
        If id = 0 AndAlso Not IsPostBack Then id = ParseInteger(Convert.ToString(Request.QueryString("id")))
        Return id = 0
    End Function

    ''' <summary>What the page shows in each mode. Runs in PreRender, after every event has been handled.</summary>
    Private Sub ApplyModeUi()
        Dim std As Boolean = IsStdMode()
        pfSectionRemarks.Visible = Not std
        Dim isNew As Boolean = ParseInteger(hdnId.Value) = 0
        For Each col As DataControlField In gvVendorRawMat.Columns
            If col.HeaderText.StartsWith("Price") Then col.Visible = Not std            ' the standard has no price
        Next
        tdRateEntry.Visible = Not std
        tblEntry.Visible = std                       ' raw materials are added by HO in the standard only; a vendor works on the lines HO defined
        btnNewRawMat.Visible = False                 ' no vendor-private raw materials in a formulation any more
        If gvVendorRawMat.FooterRow IsNot Nothing Then
            Dim pnlLoss As Panel = TryCast(gvVendorRawMat.FooterRow.FindControl("pnlLoss"), Panel)
            If pnlLoss IsNot Nothing Then pnlLoss.Visible = Not std
        End If
        If Vr2() Then spnPackHowTo.InnerText = "Tick the pack sizes below; each ticked size opens with its own packaging material lines, Processing fee and Discount (per pack)." &
                                               If(DepotShown(), " Freight is entered per depot and pack size in Location-wise freight below the packs (depots are picked after Shade).", "")      ' 17-12-2026: the per-pack Freight Cost box is gone
        divStep1.Visible = std AndAlso Vr2() : divStep3.Visible = std AndAlso Vr2() : pnlStdVendorPick.Visible = std AndAlso Vr2()          ' 21-12-2026: numbered steps + vendor picker of the HO entry
        pnlStdVendor.Visible = std AndAlso Vr2()          ' A1/A2: HO picks a vendor to give it its own copy of the standard
        pnlMatSelBar.Visible = MatSelectMode() AndAlso Not std
        If Not std AndAlso HidePackaging() Then pfSectionPack.Visible = False          ' A5: Material Dept never sees packaging prices
        If std Then
            divFxVendor.Visible = False : divFxSupplier.Visible = False
            pfSectionPack.Visible = False : divVerGrid.Visible = False
            btnSubmit.Visible = False
            ' vendor chosen without its own copy: the main formulation is shown for reference, HO first presses "Copy main formulation for this vendor"
            btnSaveStd.Visible = GetGridTable().Rows.Count > 0 AndAlso (Not Vr2() OrElse StdVendor() = "" OrElse Convert.ToString(ViewState("StdVendorSpecific")) = "Y" OrElse StdCopyPending() OrElse TickedStdVendors().Count > 0)      ' Modified by MUKESH BHAGAT 18-Dec-2026: a prepared (not yet saved) copy can be saved
            btnSaveStd.Text = If(Vr2(), "Save for the selected vendors", "Save standard formulation")
            btnStdVendorCopy.Visible = StdVendor() <> "" AndAlso Convert.ToString(ViewState("StdVendorSpecific")) <> "Y" AndAlso Not StdCopyPending()
            btnStdVendorRemove.Visible = StdVendor() <> "" AndAlso Convert.ToString(ViewState("StdVendorSpecific")) = "Y"
            btnStdCopyFrom.Visible = Vr2() : ddlStdCopyFrom.Visible = Vr2()          ' 18-12-2026: copy any formulation to the picked vendor
            lblEntryTitle.Text = "Standard formulation (HO)"
            lblEntrySub.Text = "Pick Brand, Product and Shade, then add the raw materials with their percentage. Total must be exactly 100 %. Vendors see these lines locked and only enter their price and packaging."
        Else
            btnSaveStd.Visible = False
            lblEntryTitle.Text = "SKU formulation"
            lblEntrySub.Text = If(isNew, "Raw materials and percentages are fixed by HO. Pick the fixed data below once, then enter your price for each raw material and the packaging cost.",
                                         "Raw materials and percentages are fixed by HO; only the prices and the packaging cost can be changed.")
            If userInfo.userGroupCodeEntity = Constant.UserFormAccess.UNIT Then divFxVendor.Visible = False
        End If
    End Sub

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        CheckLogin()
        Page.MaintainScrollPositionOnPostBack = True      ' 09-12-2026 MUKESH BHAGAT: ticking a pack / adding a line reloads the page - stay where the user was, not the top
        btnSubmit.Attributes.Add("onclick", "return validateSubmitAll();")
        btnAdd.Attributes.Add("onclick", "return validateAddRow();")

        ' 07-12-2026 MUKESH BHAGAT: the record id (hidden field) and the vendor dropdown come back from the browser - a vendor stays on its own unit
        If IsPostBack AndAlso IsUnitUser() Then
            Dim postedId As Integer = ParseInteger(hdnId.Value)
            Dim own As String = Convert.ToString(userInfo.userBranchEntity).Trim()
            If (postedId > 0 AndAlso Not IsOwnFormulation(postedId)) OrElse ddlvendor.Items.FindByValue(own) Is Nothing Then
                Response.Redirect("~/Product_Formulation.aspx", True)
            End If
            ddlvendor.SelectedValue = own
        End If

        If Not IsPostBack Then
            BrandDetailsListLoad()
            VendorDetailsListLoad()
            StdVendorListLoad()
            SupplierListLoad()
            LoadMaterialPeople()
            InitializeGridTable()
            InitializePackTables()
            ViewState(SnapshotKey) = ""
            hdnLossPct.Value = "0"
            Dim id As Integer = ParseInteger(Convert.ToString(Request.QueryString("id")))
            If id > 0 Then
                ' 26-10-2026: show the real error instead of the generic "Contact Administrator" page
                Try
                    Binddata(id)
                Catch ex As Exception
                    Session(Constant.SessionKeys.ErrMessage) = ErrorText(ex)
                    Response.Redirect("~/ExceptionPage.aspx", False)
                    Context.ApplicationInstance.CompleteRequest()
                    Exit Sub
                End Try
            Else
                Dim stdRow As DataRow = ApplyStandardFromQuery()      ' ?std= (from the "Standard formulations" list): brand + product preselected
                BindPacks()
                BindScopeLookups()
                If stdRow IsNot Nothing AndAlso ddlShade.Items.FindByValue(Convert.ToString(stdRow("ssf_shade_code")).Trim()) IsNot Nothing Then ddlShade.SelectedValue = Convert.ToString(stdRow("ssf_shade_code")).Trim()
                If Not IsStdMode() Then BindPackList() : BindPacks()      ' 07-12-2026 MUKESH BHAGAT: the shade is prefilled above, so its pack sizes must be listed now (18-Dec-2026: and opened by default - bound again)
                ReloadStandardRows()      ' the standard's lines (vendor: locked, price empty; HO: editable), or the "pick Brand, Product and Shade" note
            End If
        End If
    End Sub

    Private Function IsUnitUser() As Boolean
        Return userInfo.userGroupCodeEntity = Constant.UserFormAccess.UNIT
    End Function

    ''' <summary>07-12-2026 MUKESH BHAGAT: True when the formulation belongs to the logged-in vendor's unit.</summary>
    Private Function IsOwnFormulation(ByVal sfId As Integer) As Boolean
        Dim ds As DataSet = New OPC_VendorClass().GetSkuFormulation(sfId)
        Return ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 AndAlso IsOwnVendor(ds.Tables(0).Rows(0))
    End Function

    Private Function IsOwnVendor(ByVal h As DataRow) As Boolean
        Return String.Equals(Convert.ToString(h("sf_vendor_code")).Trim(), Convert.ToString(userInfo.userBranchEntity).Trim(), StringComparison.OrdinalIgnoreCase)
    End Function

    Private Sub CheckLogin()
        If (Not (Session(Constant.SessionKeys.UserInfo) Is Nothing)) Then
            userInfo = CType(Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
        Else
            Response.Redirect("~/Login.aspx")
        End If
    End Sub

#Region "autocomplete web methods"
    <System.Web.Script.Services.ScriptMethod(),
    System.Web.Services.WebMethod()>
    Public Shared Function ProductSearch(ByVal prefixText As String, ByVal count As Integer, ByVal contextKey As String) As String()
        Dim productDetails As List(Of String) = New List(Of String)()
        If String.IsNullOrWhiteSpace(prefixText) OrElse prefixText.Trim().Length < 3 OrElse String.IsNullOrWhiteSpace(contextKey) Then
            Return productDetails.ToArray()
        End If
        ' contextKey = "vendor|brandId" (30-10-2026: the brand limits the list to its Brand Product Linking; a bare vendor still works)
        Dim ctx() As String = contextKey.Split("|"c)
        Dim vendorCode As String = ctx(0).Trim()
        Dim brandId As Integer = 0
        If ctx.Length > 1 Then Integer.TryParse(ctx(1).Trim(), brandId)
        If vendorCode = "" Then Return productDetails.ToArray()
        Try
            Dim obj As New OPC_VendorClass()
            ' "STD" in place of the vendor = HO standard formulation entry (02-11-2026): every product of the brand, no vendor scope
            Dim ds As DataSet = If(vendorCode = "STD", obj.GetStdProductSearch(prefixText.Trim(), brandId), obj.GetScopeProductSearch(vendorCode, prefixText.Trim(), brandId))   ' vendor: products declared on Vendor Scope, within the brand's links
            If Not ds Is Nothing AndAlso ds.Tables.Count > 0 AndAlso Not ds.Tables(0) Is Nothing Then
                For Each dr As DataRow In ds.Tables(0).Rows
                    Dim productCode As String = Convert.ToString(dr("product_code")).Trim()
                    ' 08-12-2026 MUKESH BHAGAT: without the "(1 K, 5 K, ...)" pack list
                    Dim productName As String = System.Text.RegularExpressions.Regex.Replace(Convert.ToString(dr("product_name")).Trim(), "\s*\((\s*[\d.]+\s+[A-Za-z]+\s*,?)+\)$", "")
                    Dim sku_code As String = If(dr.Table.Columns.Contains("sku_code"), Convert.ToString(dr("sku_code")).Trim(), String.Empty)
                    If productName <> "" AndAlso productCode <> "" Then
                        productDetails.Add(AjaxControlToolkit.AutoCompleteExtender.CreateAutoCompleteItem(productName, productCode & "|" & sku_code))
                    End If
                Next
            End If
        Catch ex As Exception
            ' Keep autocomplete resilient; return collected items.
        End Try
        Return productDetails.ToArray()
    End Function

    <System.Web.Script.Services.ScriptMethod(),
    System.Web.Services.WebMethod()>
    Public Shared Function RawMaterialSearch(ByVal prefixText As String, ByVal count As Integer, ByVal contextKey As String) As String()
        Dim rawMaterialDetails As List(Of String) = New List(Of String)()
        If String.IsNullOrWhiteSpace(prefixText) OrElse prefixText.Trim().Length < 3 Then
            Return rawMaterialDetails.ToArray()
        End If
        Try
            Dim obj As New OPC_VendorClass()
            ' "STD" = HO standard formulation entry: the whole raw material master, any vendor unit (02-11-2026)
            Dim ds As DataSet = If(Convert.ToString(contextKey).Trim() = "STD", obj.SearchStdRawMaterial(prefixText.Trim()), obj.SearchRawMaterialForFormulation(prefixText.Trim(), contextKey))
            If Not ds Is Nothing AndAlso ds.Tables.Count > 0 AndAlso Not ds.Tables(0) Is Nothing Then
                For Each dr As DataRow In ds.Tables(0).Rows
                    Dim rawMaterialId As String = Convert.ToString(dr("Raw_Mat_Code")).Trim()
                    Dim rawMaterialName As String = Convert.ToString(dr("Raw_Mat_Name")).Trim()
                    If rawMaterialName <> "" AndAlso rawMaterialId <> "" Then
                        rawMaterialDetails.Add(AjaxControlToolkit.AutoCompleteExtender.CreateAutoCompleteItem(rawMaterialName, rawMaterialId))
                    End If
                Next
            End If
        Catch ex As Exception
            ' Keep autocomplete resilient; return whatever is already collected.
        End Try
        Return rawMaterialDetails.ToArray()
    End Function
#End Region

    ''' <summary>Freight rate (Rs per kg / litre) of the common charges; pack freight = rate x pack content (02-11-2026).</summary>
    Private Function FreightRate() As Decimal
        If Vr2() Then Return 0D          ' 17-12-2026: freight is per pack now (txtPackFreight); the common box is not used
        If Not FreightAllowed() Then Return 0D          ' vendor onboarded without freight: never saved, whatever the box holds
        Return Math.Max(0D, ParseDecimal(txtComFreight.Text))
    End Function

    ''' <summary>Discount (Rs per kg / litre) deducted from every pack price (07-12-2026, as per HO's Excel).</summary>
    Private Function DiscountRate() As Decimal
        ' Return Math.Max(0D, ParseDecimal(txtComDiscount.Text))      ' 07-12-2026: discount not needed now (box commented out in the page)
        Return 0D
    End Function

    ''' <summary>True when the vendor of this formulation was onboarded with freight = Y (Vendor Unit menu, vendor_mstr.unit_freight_yn).
    ''' Empty or N: the Freight field and the pack freight line are hidden and freight is saved as 0. Looked up once per vendor per request.</summary>
    Private _freightVendor As String = Nothing
    Private _freightAllowed As Boolean = False
    Protected Function FreightAllowed() As Boolean
        Dim v As String = CurrentVendor()
        If _freightVendor Is Nothing OrElse _freightVendor <> v Then
            _freightVendor = v
            Try
                _freightAllowed = New OPC_VendorClass().IsVendorFreightAllowed(v)
            Catch
                _freightAllowed = False          ' a failed lookup hides freight rather than letting it through
            End Try
        End If
        Return _freightAllowed
    End Function

    ''' <summary>Content of a pack in kg / litre from its text ("50 K", "20 L", "500 ML", "250 G"); anything else = 0. Mirrors dbo.fn_opc_pack_content.</summary>
    Private Shared Function PackContent(ByVal packSize As String) As Decimal
        Dim s As String = Convert.ToString(packSize).Trim()
        Dim sp As Integer = s.IndexOf(" "c)
        If sp <= 0 Then Return 0D
        Dim n As Double = 0
        If Not Double.TryParse(s.Substring(0, sp), NumberStyles.Float, CultureInfo.InvariantCulture, n) OrElse n < 0 Then Return 0D
        Select Case s.Substring(sp + 1).Trim().ToUpperInvariant()
            Case "K", "KG", "L", "LTR" : Return CDec(n)
            Case "G", "GM", "ML" : Return CDec(n / 1000.0R)
            Case Else : Return 0D
        End Select
    End Function

    ''' <summary>Pack content as the page script reads it (data-content of a pack).</summary>
    Protected Function PackContentText(ByVal packSize As Object) As String
        Return PackContent(Convert.ToString(packSize)).ToString("0.######", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Quick add of a raw material that is not in the list (the + button). Saved for one vendor unit only: a UNIT user always gets its own unit, HO passes the vendor selected on the page.</summary>
    <System.Web.Script.Services.ScriptMethod(),
    System.Web.Services.WebMethod(EnableSession:=True)>
    Public Shared Function AddManualRawMaterial(ByVal name As String, ByVal unit As String) As String()
        Try
            Dim user As VMSUserEntity = TryCast(System.Web.HttpContext.Current.Session(Constant.SessionKeys.UserInfo), VMSUserEntity)
            If user Is Nothing Then Return New String() {"0", "Session expired - please log in again.", "", ""}
            Dim unitCode As String = If(user.userGroupCodeEntity = Constant.UserFormAccess.UNIT, Convert.ToString(user.userBranchEntity).Trim(), Convert.ToString(unit).Trim())
            Return New OPC_VendorClass().AddManualRawMaterial(name, unitCode, user.userIDEntity)
        Catch ex As Exception
            Return New String() {"0", "Could not save the raw material.", "", ""}
        End Try
    End Function

#Region "section 1 - raw material grid"
    ''' <summary>Process loss % entered under the ratio total (Modified-by MUKESH BHAGAT 19-10-2026). SKU price = sum of prices x (1 + loss / 100).</summary>
    Private Function LossPct() As Decimal
        Dim v As Decimal = ParseDecimal(hdnLossPct.Value)
        Return If(v < 0D, 0D, v)
    End Function

    Private Sub InitializeGridTable()
        Dim dt As DataTable = New DataTable()
        dt.Columns.Add(New DataColumn("brand_code", GetType(String)))
        dt.Columns.Add(New DataColumn("brand_name", GetType(String)))
        dt.Columns.Add(New DataColumn("vendor_code", GetType(String)))
        dt.Columns.Add(New DataColumn("vendor_name", GetType(String)))
        dt.Columns.Add(New DataColumn("product_code", GetType(String)))
        dt.Columns.Add(New DataColumn("product_name", GetType(String)))
        dt.Columns.Add(New DataColumn("shade_code", GetType(String)))
        dt.Columns.Add(New DataColumn("shade_name", GetType(String)))
        dt.Columns.Add(New DataColumn("supplier_code", GetType(String)))
        dt.Columns.Add(New DataColumn("supplier_name", GetType(String)))
        dt.Columns.Add(New DataColumn("site_cost", GetType(String)))     ' Material Dept: nearest Berger site cost (internal)
        dt.Columns.Add(New DataColumn("mat_price", GetType(String)))     ' Material Dept: suggested price (internal)
        dt.Columns.Add(New DataColumn("site_info", GetType(String)))     ' RM cost at the vendor's linked factories, nearest first (internal, display only)
        dt.Columns.Add(New DataColumn("rawmat_code", GetType(String)))
        dt.Columns.Add(New DataColumn("rawmat_name", GetType(String)))
        dt.Columns.Add(New DataColumn("ratio", GetType(String)))
        dt.Columns.Add(New DataColumn("unit", GetType(String)))
        dt.Columns.Add(New DataColumn("rate", GetType(String)))
        dt.Columns.Add(New DataColumn("matrix_id", GetType(String)))
        dt.Columns.Add(New DataColumn("rev_flag", GetType(String)))      ' 04-11-2026: "Y" = HO opened this raw material's rate for revision
        ViewState(GridTableKey) = dt
    End Sub

    Private Function GetGridTable() As DataTable
        Dim dt As DataTable = TryCast(ViewState(GridTableKey), DataTable)
        If dt Is Nothing Then
            InitializeGridTable()
            dt = TryCast(ViewState(GridTableKey), DataTable)
        End If
        Return dt
    End Function

    Private Function LineSupplierTable() As DataTable
        Dim t As New DataTable()
        t.Columns.Add("rawmat_code", GetType(String))
        t.Columns.Add("supplier_code", GetType(String))
        t.Columns.Add("supplier_name", GetType(String))
        For Each r As DataRow In GetGridTable().Rows
            Dim sc As String = Convert.ToString(r("supplier_name")).Trim()
            If sc <> "" Then t.Rows.Add(Convert.ToString(r("rawmat_code")).Trim(), "", sc)
        Next
        Return t
    End Function

    Private Function LineSupplierNames() As String
        Dim names As New List(Of String)()
        For Each r As DataRow In GetGridTable().Rows
            Dim n As String = Convert.ToString(r("supplier_name")).Trim()
            If n <> "" AndAlso Not names.Contains(n) Then names.Add(n)
        Next
        Return String.Join(", ", names)
    End Function

    ' Modified by MUKESH BHAGAT 17-Dec-2026: rawmat_code (upper) -> HTML-encoded supplier / contact / phone of the raw materials sent to the Material Dept
    Private _matSup As New Dictionary(Of String, String)()
    Private Sub LoadMatSupplierInfo()
        _matSup.Clear()
        Dim sfId As Integer = ParseInteger(hdnId.Value)
        If sfId <= 0 OrElse Not Vr2() OrElse IsStdMode() OrElse Not CanSeeInternal() OrElse Not (MaterialMode() OrElse MatSelectMode()) Then Exit Sub
        Try
            For Each ir As DataRow In New OPC_VendorClass().GetFormulationMaterialItems(sfId).Rows
                Dim nm As String = Convert.ToString(ir("supplier_name")).Trim()
                Dim cp As String = Convert.ToString(ir("supplier_contact_person")).Trim()
                Dim ph As String = Convert.ToString(ir("supplier_mobile")).Trim()
                If nm = "" AndAlso cp = "" AndAlso ph = "" Then Continue For
                Dim t As String = Server.HtmlEncode(nm)
                If cp <> "" Then t &= "<br/>" & Server.HtmlEncode(cp)
                If ph <> "" Then t &= "<br/>Ph: " & Server.HtmlEncode(ph)
                _matSup(Convert.ToString(ir("rawmat_code")).Trim().ToUpperInvariant()) = t
            Next
        Catch
            _matSup.Clear()
        End Try
    End Sub

    Private Sub BindRawMatGrid()
        gridRatioTotal = 0D
        gridSkuPrice = 0D
        Dim dt As DataTable = GetGridTable()
        gvVendorRawMat.Columns(2).Visible = Not IsStdMode()      ' supplier per raw material: vendor side only
        For Each actCol As DataControlField In gvVendorRawMat.Columns
            If actCol.HeaderText = "Action" Then actCol.Visible = IsStdMode()      ' 04-12-2026: the only action is removing a raw material - HO in standard entry only
        Next
        For Each rateCol As DataControlField In gvVendorRawMat.Columns
            If rateCol.HeaderText.StartsWith("Rate (") Then rateCol.Visible = Not (IsStdMode() AndAlso Vr2())          ' 21-12-2026: HO enters raw materials and percentages only; vendors enter the prices
        Next
        Dim showLast As Boolean = LastApprovedRates().Count > 0      ' column only when there is an approved rate to compare with
        For Each lastCol As DataControlField In gvVendorRawMat.Columns
            If lastCol.HeaderText.StartsWith("Last approved") Then lastCol.Visible = showLast
        Next
        tdLastEntry.Visible = showLast
        Dim showSent As Boolean = LastSentRates().Count > 0
        For Each sentCol As DataControlField In gvVendorRawMat.Columns
            If sentCol.HeaderText.StartsWith("Last sent") Then sentCol.Visible = showSent
        Next
        tdSentEntry.Visible = showSent
        For Each selCol As DataControlField In gvVendorRawMat.Columns
            If selCol.HeaderText = "Review by Material Dept" Then selCol.Visible = MatSelectMode() AndAlso Not IsStdMode()      ' A5: HO ticks the raw materials to review
        Next
        ' Modified by MUKESH BHAGAT 17-Dec-2026: supplier name / contact / phone of the selected raw materials (Material Dept and HO)
        LoadMatSupplierInfo()
        For Each supCol As DataControlField In gvVendorRawMat.Columns
            If supCol.HeaderText = "Supplier / phone" Then supCol.Visible = _matSup.Count > 0
        Next
        gvVendorRawMat.DataSource = dt
        gvVendorRawMat.DataBind()
        If IsStdMode() AndAlso Vr2() AndAlso gvVendorRawMat.FooterRow IsNot Nothing Then
            Dim pl As Control = gvVendorRawMat.FooterRow.FindControl("pnlLoss")
            If pl IsNot Nothing Then pl.Visible = False          ' process loss is a vendor-side price item
        End If
        ' 07-12-2026 MUKESH BHAGAT: on a saved version SetEditable decides - re-binding must not show Submit to someone who cannot edit
        If ParseInteger(hdnId.Value) = 0 Then btnSubmit.Visible = dt.Rows.Count > 0
        lblNextSn.Text = (dt.Rows.Count + 1).ToString()      ' entry line shows the number the next raw material will get
        ' the text of a saved version is set by ApplyApprovalState (e.g. "Send revised rate to vendor" in HO revise mode); re-binding the grid must not overwrite it
        If ParseInteger(hdnId.Value) = 0 Then btnSubmit.Text = "Submit for HO approval"
        hdnSkuPrice.Value = CalculateSkuPrice(dt, LossPct()).ToString("0.0000", CultureInfo.InvariantCulture)      ' per kg, 4 decimals: it is multiplied by the pack weight
        lblSkuPriceInfo.Text = ParseDecimal(hdnSkuPrice.Value).ToString("0.00", CultureInfo.InvariantCulture)
        LockHeaderIfRowsExist(dt)
    End Sub

    ''' <summary>07-12-2026 MUKESH BHAGAT (as per HO's Excel): the entry is the rate per kg of the raw material.
    ''' SKU price per kg = sum(ratio % x rate) x (1 + loss % / 100). Mirrors opc_sku_formulation_save (v35).</summary>
    Private Shared Function CalculateSkuPrice(ByVal dt As DataTable, ByVal lossPct As Decimal) As Decimal
        Dim total As Decimal = 0D
        For Each row As DataRow In dt.Rows
            total += ParseDecimal(Convert.ToString(row("ratio"))) * ParseDecimal(Convert.ToString(row("rate"))) / 100D
        Next
        Return Math.Round(total * (1 + lossPct / 100D), 4)
    End Function

    ' ---- 08-12-2026 MUKESH BHAGAT: the version sent just before the opened one, in the same negotiation ----
    Private lastSent As Dictionary(Of String, Decimal)
    Private lastSentSku As String = ""
    Private lastSentUser As String = ""
    Private lastSentPackHtml As String = ""      ' packaging of that version, as a table

    ' 09-12-2026 MUKESH BHAGAT: packaging figures of the last sent / last approved version, shown beside each pack's entry fields
    Private Class PackRef
        Public Proc As Decimal
        Public Margin As Decimal
        Public Disc As Decimal          ' 17-12-2026: per-pack discount / freight cost (Rs per kg)
        Public Frt As Decimal
        Public Total As Decimal
        Public Lines As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)
    End Class
    Private sentPack As New Dictionary(Of String, PackRef)(StringComparer.OrdinalIgnoreCase)
    Private appPack As New Dictionary(Of String, PackRef)(StringComparer.OrdinalIgnoreCase)
    Private curPackTotal As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)

    Protected Function ShowSentPack() As Boolean
        LastSentRates()
        Return sentPack.Count > 0
    End Function

    Protected Function ShowAppPack() As Boolean
        LastApprovedRates()
        Return appPack.Count > 0
    End Function

    Private Shared Function PackKey(ByVal pack As Object) As String
        Return Convert.ToString(pack).Trim()
    End Function

    ''' <summary>One figure of a pack: field = proc | margin | total.</summary>
    Protected Function PackFigText(ByVal pack As Object, ByVal field As String, ByVal sent As Boolean) As String
        If sent Then LastSentRates() Else LastApprovedRates()
        Dim d As Dictionary(Of String, PackRef) = If(sent, sentPack, appPack)
        Dim r As PackRef = Nothing
        If Not d.TryGetValue(PackKey(pack), r) Then Return "<span class='pf-muted'>-</span>"
        Dim inv As CultureInfo = CultureInfo.InvariantCulture
        Select Case field
            Case "proc" : Return r.Proc.ToString("0.00", inv)
            Case "margin" : Return r.Margin.ToString("0.##", inv)
            Case "disc" : Return r.Disc.ToString("0.00", inv)
            Case "frt" : Return r.Frt.ToString("0.00", inv)
            Case Else
                Dim html As String = "<b>" & r.Total.ToString("0.00", inv) & "</b>"
                Dim now As Decimal = 0D
                If sent AndAlso curPackTotal.TryGetValue(PackKey(pack), now) AndAlso now <> r.Total Then
                    Dim diff As Decimal = now - r.Total
                    html &= "<span class='pf-sent-note " & If(diff > 0D, "up'>now &#9650; +", "down'>now &#9660; -") & Math.Abs(diff).ToString("0.00", inv) & "</span>"
                End If
                Return html
        End Select
    End Function

    ''' <summary>Amount of one packaging cost line in the other version; c = the line's repeater item (its pack is the outer item).</summary>
    Protected Function PackLineFigText(ByVal c As Object, ByVal costName As Object, ByVal sent As Boolean) As String
        If sent Then LastSentRates() Else LastApprovedRates()
        Dim d As Dictionary(Of String, PackRef) = If(sent, sentPack, appPack)
        Dim outer As RepeaterItem = DirectCast(DirectCast(c, RepeaterItem).NamingContainer.NamingContainer, RepeaterItem)
        Dim r As PackRef = Nothing
        Dim amt As Decimal = 0D
        If d.TryGetValue(PackKey(DataBinder.Eval(outer.DataItem, "pack_size")), r) AndAlso r.Lines.TryGetValue(Convert.ToString(costName).Trim(), amt) Then
            Return amt.ToString("0.00", CultureInfo.InvariantCulture)
        End If
        Return "<span class='pf-muted'>-</span>"
    End Function

    ''' <summary>Rates of the previous version of this negotiation: the vendor sees what it sent before HO revised, and HO what it
    ''' sent before the vendor answered. Empty for a first offer and for approved / closed versions.</summary>
    Private Function LastSentRates() As Dictionary(Of String, Decimal)
        If lastSent Is Nothing Then
            lastSent = New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)
            Dim sfId As Integer = ParseInteger(hdnId.Value)
            If sfId > 0 AndAlso Not IsStdMode() Then
                Dim obj As New OPC_VendorClass()
                Dim cur As DataSet = GetFormulationDs(sfId)
                If cur IsNot Nothing AndAlso cur.Tables.Count > 0 AndAlso cur.Tables(0).Rows.Count > 0 Then
                    Dim h As DataRow = cur.Tables(0).Rows(0)
                    Dim status As String = Convert.ToString(h("sf_status")).Trim().ToUpperInvariant()
                    Dim prevId As Integer = ParseInteger(Convert.ToString(h("sf_prev_sf_id")))
                    If prevId > 0 AndAlso (status.StartsWith("PENDING") OrElse status = "REJECTED") Then
                        Dim prev As DataSet = GetFormulationDs(prevId)
                        If prev IsNot Nothing AndAlso prev.Tables.Count > 1 AndAlso prev.Tables(0).Rows.Count > 0 Then
                            Dim p As DataRow = prev.Tables(0).Rows(0)
                            If Convert.ToString(p("sf_cycle_no")) = Convert.ToString(h("sf_cycle_no")) Then
                                For Each r As DataRow In prev.Tables(1).Rows
                                    lastSent(Convert.ToString(r("sfd_rawmat_code")).Trim()) = Convert.ToDecimal(r("sfd_price"))
                                Next
                                lastSentSku = Convert.ToDecimal(p("sf_sku_price")).ToString("0.00", CultureInfo.InvariantCulture)
                                lastSentUser = "sent by " & Convert.ToString(p("created_by")).Trim()
                                lastSentPackHtml = SentPackTable(prev, cur)
                                If prev.Tables.Count > 3 Then
                                    For Each pr As DataRow In prev.Tables(2).Rows
                                        Dim ref As New PackRef()
                                        ref.Proc = Convert.ToDecimal(pr("pch_processing_fee")) : ref.Margin = Convert.ToDecimal(pr("pch_margin_pct")) : ref.Total = Convert.ToDecimal(pr("pch_total"))
                                        If pr.Table.Columns.Contains("pch_discount_amt") Then ref.Disc = Convert.ToDecimal(pr("pch_discount_amt")) : ref.Frt = Convert.ToDecimal(pr("pch_freight_amt"))
                                        For Each l As DataRow In prev.Tables(3).Select("pcd_hdr_id = " & Convert.ToInt32(pr("pch_id")))
                                            ref.Lines(Convert.ToString(l("pcd_cost_name")).Trim()) = Convert.ToDecimal(l("pcd_amount"))
                                        Next
                                        sentPack(PackKey(pr("pch_pack_size"))) = ref
                                    Next
                                    If cur.Tables.Count > 2 Then
                                        For Each cr As DataRow In cur.Tables(2).Rows
                                            curPackTotal(PackKey(cr("pch_pack_size"))) = Convert.ToDecimal(cr("pch_total"))
                                        Next
                                    End If
                                End If
                            End If
                        End If
                    End If
                End If
            End If
        End If
        Return lastSent
    End Function

    ''' <summary>08-12-2026 MUKESH BHAGAT: packaging of the previous version (opc_sku_formulation_get: 2 = packs, 3 = cost lines),
    ''' with the change of this version's saved price per kg.</summary>
    Private Function SentPackTable(ByVal prev As DataSet, ByVal cur As DataSet) As String
        If prev.Tables.Count < 4 OrElse prev.Tables(2).Rows.Count = 0 Then Return ""
        Dim inv As CultureInfo = CultureInfo.InvariantCulture
        Dim sb As New StringBuilder()
        sb.Append("<div class='pf-last-pack'><b>Last sent packaging - " & Server.HtmlEncode(lastSentUser) & "</b>")
        Dim vr As Boolean = Vr2() AndAlso prev.Tables(2).Columns.Contains("pch_discount_amt")
        sb.Append("<table><tr><th>Pack size</th><th>Packaging material</th><th>Processing / kg</th>" & If(vr, "<th>Discount / kg</th>", "<th>Margin %</th>") & "<th>Price / kg (&#8377;)</th></tr>")
        For Each p As DataRow In prev.Tables(2).Rows
            Dim pack As String = Convert.ToString(p("pch_pack_size")).Trim()
            Dim lines As New List(Of String)()
            For Each l As DataRow In prev.Tables(3).Select("pcd_hdr_id = " & Convert.ToInt32(p("pch_id")), "pcd_srl")
                lines.Add(Server.HtmlEncode(Convert.ToString(l("pcd_cost_name"))) & " " & Convert.ToDecimal(l("pcd_amount")).ToString("0.00", inv))
            Next
            Dim old As Decimal = Convert.ToDecimal(p("pch_total")), change As String = ""
            For Each c As DataRow In cur.Tables(2).Rows
                If String.Equals(Convert.ToString(c("pch_pack_size")).Trim(), pack, StringComparison.OrdinalIgnoreCase) Then
                    Dim diff As Decimal = Convert.ToDecimal(c("pch_total")) - old
                    If diff <> 0D Then change = "<span class='pf-sent-note " & If(diff > 0D, "up'>now &#9650; +", "down'>now &#9660; -") & Math.Abs(diff).ToString("0.00", inv) & "</span>"
                End If
            Next
            sb.Append("<tr><td>" & Server.HtmlEncode(pack) & "</td><td>" & String.Join(", ", lines.ToArray()) & "</td><td class='r'>" & Convert.ToDecimal(p("pch_processing_fee")).ToString("0.00", inv) &
                      "</td>" & If(vr, "<td class='r'>" & Convert.ToDecimal(p("pch_discount_amt")).ToString("0.00", inv) & "</td>",
                                       "<td class='r'>" & Convert.ToDecimal(p("pch_margin_pct")).ToString("0.##", inv) & "</td>") & "<td class='r'><b>" & old.ToString("0.00", inv) & "</b>" & change & "</td></tr>")
        Next
        sb.Append("</table></div>")
        Return sb.ToString()
    End Function

    ''' <summary>The earlier rate and, when this version differs, by how much.</summary>
    Protected Function LastSentHtml(ByVal code As Object, ByVal rate As Object) As String
        Dim old As Decimal = 0D
        If Not LastSentRates().TryGetValue(Convert.ToString(code).Trim(), old) Then Return "<span class='pf-muted'>-</span>"
        Dim html As String = "<span class='pf-muted'>" & old.ToString("0.00", CultureInfo.InvariantCulture) & "</span>"
        Dim now As Decimal = ParseDecimal(Convert.ToString(rate)), diff As Decimal = now - old
        If now > 0D AndAlso diff <> 0D Then html &= "<span class='pf-sent-note " & If(diff > 0D, "up'>&#9650; +", "down'>&#9660; -") & Math.Abs(diff).ToString("0.00", CultureInfo.InvariantCulture) & "</span>"
        Return html
    End Function

    Protected Function LastSentSkuText() As String
        LastSentRates()
        Return lastSentSku
    End Function

    Protected Function LastSentBy() As String
        LastSentRates()
        Return Server.HtmlEncode(lastSentUser)
    End Function

    Private lastApproved As Dictionary(Of String, String)
    Private lastSkuPrice As String = ""       ' 08-12-2026 MUKESH BHAGAT: SKU price per kg of that release
    Private lastPackHtml As String = ""       ' and its packaging, as a table

    Protected Function LastSkuText() As String
        LastApprovedRates()
        Return lastSkuPrice
    End Function

    ''' <summary>08-12-2026 MUKESH BHAGAT: the packaging of the last approved release (results 2 and 3 of opc_sku_formulation_last_approved).</summary>
    Private Function LastPackTable(ByVal ds As DataSet) As String
        If ds.Tables.Count < 3 OrElse ds.Tables(1).Rows.Count = 0 OrElse Not ds.Tables(1).Columns.Contains("pack_total") Then Return ""
        Dim first As DataRow = ds.Tables(0).Rows(0)
        Dim sb As New StringBuilder()
        sb.Append("<div class='pf-last-pack'><b>Last approved packaging - Release " & Convert.ToString(first("release_no")) & "</b>")
        Dim vr As Boolean = Vr2() AndAlso ds.Tables(1).Columns.Contains("pch_discount_amt")
        sb.Append("<table><tr><th>Pack size</th><th>Packaging material</th><th>Processing / kg</th>" & If(vr, "<th>Discount / kg</th>", "<th>Margin %</th>") & "<th>Price / kg (&#8377;)</th></tr>")
        For Each p As DataRow In ds.Tables(1).Rows
            Dim pack As String = Convert.ToString(p("pack_size")).Trim()
            Dim lines As New List(Of String)()
            For Each l As DataRow In ds.Tables(2).Rows
                If String.Equals(Convert.ToString(l("pack_size")).Trim(), pack, StringComparison.OrdinalIgnoreCase) Then lines.Add(Server.HtmlEncode(Convert.ToString(l("cost_name"))) & " " & Convert.ToDecimal(l("amount")).ToString("0.00", CultureInfo.InvariantCulture))
            Next
            sb.Append("<tr><td>" & Server.HtmlEncode(pack) & "</td><td>" & String.Join(", ", lines.ToArray()) & "</td><td class='r'>" & Convert.ToDecimal(p("processing_fee")).ToString("0.00", CultureInfo.InvariantCulture) &
                      "</td>" & If(vr, "<td class='r'>" & Convert.ToDecimal(p("pch_discount_amt")).ToString("0.00", CultureInfo.InvariantCulture) & "</td>",
                                       "<td class='r'>" & Convert.ToDecimal(p("margin_pct")).ToString("0.##", CultureInfo.InvariantCulture) & "</td>") & "<td class='r'><b>" & Convert.ToDecimal(p("pack_total")).ToString("0.00", CultureInfo.InvariantCulture) & "</b></td></tr>")
        Next
        sb.Append("</table></div>")
        Return sb.ToString()
    End Function

    ''' <summary>07-12-2026: rate per raw material in the last approved release, for a version that is being revised (empty otherwise).</summary>
    Private Function LastApprovedRates() As Dictionary(Of String, String)
        If lastApproved Is Nothing Then
            lastApproved = New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            Dim sfId As Integer = ParseInteger(hdnId.Value)
            If sfId > 0 AndAlso Not IsStdMode() Then
                Dim ds As DataSet = If(Vr2(), New OPC_VendorClass().GetFormulationLastApprovedVr2(sfId), New OPC_VendorClass().GetFormulationLastApproved(sfId))
                If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then
                    For Each r As DataRow In ds.Tables(0).Rows
                        lastApproved(Convert.ToString(r("rawmat_code")).Trim()) = Convert.ToDecimal(r("price")).ToString("0.00", CultureInfo.InvariantCulture)
                    Next
                End If
                If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 AndAlso ds.Tables(0).Columns.Contains("sku_price") Then
                    lastSkuPrice = Convert.ToDecimal(ds.Tables(0).Rows(0)("sku_price")).ToString("0.00", CultureInfo.InvariantCulture)
                    lastPackHtml = LastPackTable(ds)
                    If ds.Tables.Count > 2 AndAlso ds.Tables(1).Columns.Contains("pack_total") Then
                        For Each ar As DataRow In ds.Tables(1).Rows
                            Dim aref As New PackRef()
                            aref.Proc = Convert.ToDecimal(ar("processing_fee")) : aref.Margin = Convert.ToDecimal(ar("margin_pct")) : aref.Total = Convert.ToDecimal(ar("pack_total"))
                            If ar.Table.Columns.Contains("pch_discount_amt") Then aref.Disc = Convert.ToDecimal(ar("pch_discount_amt")) : aref.Frt = Convert.ToDecimal(ar("pch_freight_amt"))
                            Dim pk As String = PackKey(ar("pack_size"))
                            For Each l As DataRow In ds.Tables(2).Rows
                                If String.Equals(PackKey(l("pack_size")), pk, StringComparison.OrdinalIgnoreCase) Then aref.Lines(Convert.ToString(l("cost_name")).Trim()) = Convert.ToDecimal(l("amount"))
                            Next
                            appPack(pk) = aref
                        Next
                    End If
                End If
                ' 07-12-2026: approved packaging figures, for the page script to highlight what differs (keys are lower case)
                hdnLastPack.Value = ""
                If ds IsNot Nothing AndAlso ds.Tables.Count > 2 AndAlso Not HidePackaging() Then   ' 17-12-2026 QA fix: no packaging figures in the page source of a Material Dept user
                    Dim map As New Dictionary(Of String, Decimal)()
                    For Each r As DataRow In ds.Tables(1).Rows
                        Dim pack As String = Convert.ToString(r("pack_size")).Trim().ToLowerInvariant()
                        map(pack & "##proc") = Convert.ToDecimal(r("processing_fee"))
                        map(pack & "##margin") = Convert.ToDecimal(r("margin_pct"))
                        If r.Table.Columns.Contains("pch_discount_amt") Then map(pack & "##disc") = Convert.ToDecimal(r("pch_discount_amt")) : map(pack & "##frt") = Convert.ToDecimal(r("pch_freight_amt"))
                    Next
                    For Each r As DataRow In ds.Tables(2).Rows
                        map(Convert.ToString(r("pack_size")).Trim().ToLowerInvariant() & "||" & Convert.ToString(r("cost_name")).Trim().ToLowerInvariant()) = Convert.ToDecimal(r("amount"))
                    Next
                    If map.Count > 0 Then hdnLastPack.Value = New System.Web.Script.Serialization.JavaScriptSerializer().Serialize(map)
                End If
            End If
        End If
        Return lastApproved
    End Function

    Protected Function LastApprovedText(ByVal code As Object) As String
        Dim v As String = ""
        Return If(LastApprovedRates().TryGetValue(Convert.ToString(code).Trim(), v), v, "-")
    End Function

    Protected ReadOnly Property SkuPriceText() As String
        Get
            Return ParseDecimal(hdnSkuPrice.Value).ToString("0.00", CultureInfo.InvariantCulture)
        End Get
    End Property

    Private Sub LockHeaderIfRowsExist(ByVal dt As DataTable)
        ' 02-11-2026: the lines come from the HO standard (vendor) or are typed freely (HO), so the fixed data stays changeable until a
        ' version is saved - picking another product / shade simply loads that standard. A saved version (id) is locked as before.
        Dim locked As Boolean = ParseInteger(hdnId.Value) > 0
        ddlBrand.Enabled = Not locked
        ddlvendor.Enabled = Not locked
        txtProductSearch.Enabled = Not locked
        ddlShade.Enabled = Not locked OrElse (ShadeRequired() AndAlso ddlShade.SelectedValue = "")      ' an old version saved without a shade must still be able to pick one
        ddlSupplier.Enabled = Not locked OrElse ddlSupplier.SelectedValue = ""      ' an old version saved without a supplier must still be able to pick one
        If locked Then
            txtProductSearch.Attributes("readonly") = "readonly"
        Else
            txtProductSearch.Attributes.Remove("readonly")
        End If
    End Sub

    Protected Sub gvVendorRawMat_RowDataBound(sender As Object, e As GridViewRowEventArgs) Handles gvVendorRawMat.RowDataBound
        If e.Row.RowType = DataControlRowType.Header Then
            e.Row.TableSection = TableRowSection.TableHeader
        ElseIf e.Row.RowType = DataControlRowType.DataRow Then
            Dim txtRowRatio As TextBox = TryCast(e.Row.FindControl("txtRowRatio"), TextBox)
            Dim txtRowRate As TextBox = TryCast(e.Row.FindControl("txtRowRate"), TextBox)
            Dim ratio As Decimal = If(txtRowRatio Is Nothing, 0D, ParseDecimal(txtRowRatio.Text))
            Dim rate As Decimal = If(txtRowRate Is Nothing, 0D, ParseDecimal(txtRowRate.Text))
            gridRatioTotal += ratio
            gridSkuPrice += ratio * rate / 100D      ' raw material cost in 1 kg of finished good
            If txtRowRatio IsNot Nothing Then
                txtRowRatio.Text = ratio.ToString("0.##", CultureInfo.InvariantCulture)
                txtRowRatio.ReadOnly = Not IsStdMode()       ' 02-11-2026: the percentage is HO's - read only for everyone else (a read-only box ignores any posted value)
            End If
            If txtRowRate IsNot Nothing Then txtRowRate.Text = If(rate > 0D, rate.ToString("0.00", CultureInfo.InvariantCulture), "")
            Dim txtRowSup As TextBox = TryCast(e.Row.FindControl("txtRowSupplier"), TextBox)
            Dim rv As DataRowView = TryCast(e.Row.DataItem, DataRowView)
            If txtRowSup IsNot Nothing AndAlso rv IsNot Nothing Then txtRowSup.Text = Convert.ToString(rv("supplier_name")).Trim()
            Dim btnDel As LinkButton = TryCast(e.Row.FindControl("btnDeleteRow"), LinkButton)
            If btnDel IsNot Nothing Then btnDel.Visible = IsStdMode()          ' only HO adds / removes raw materials, in the standard
            ' A5 (17-12-2026): the Material Dept sees only the raw materials HO selected; HO's tick boxes start from the previous selection
            Dim rowCode As String = If(rv Is Nothing, "", Convert.ToString(rv("rawmat_code")).Trim())
            If Vr2() AndAlso HidePackaging() AndAlso MatSelectedText() <> "" AndAlso Not IsMatSelected(rowCode) Then e.Row.Visible = False
            ' Modified by MUKESH BHAGAT 17-Dec-2026: supplier / phone text (already HTML-encoded in LoadMatSupplierInfo); blank when no data
            Dim lblSupPh As Label = TryCast(e.Row.FindControl("lblSupPhone"), Label)
            Dim supTxt As String = ""
            If lblSupPh IsNot Nothing AndAlso _matSup.TryGetValue(rowCode.ToUpperInvariant(), supTxt) Then lblSupPh.Text = supTxt
            Dim chkSel As CheckBox = TryCast(e.Row.FindControl("chkMatSel"), CheckBox)
            If chkSel IsNot Nothing Then chkSel.Checked = IsMatSelected(rowCode)
        ElseIf e.Row.RowType = DataControlRowType.Footer Then
            e.Row.TableSection = TableRowSection.TableFooter
            SetRatioFooterLabels(e.Row, gridRatioTotal, gridSkuPrice * (1 + LossPct() / 100D), gridSkuPrice)
            Dim txtLoss As TextBox = TryCast(e.Row.FindControl("txtLossPct"), TextBox)
            If txtLoss IsNot Nothing Then txtLoss.Text = If(LossPct() = 0D, "", LossPct().ToString("0.##", CultureInfo.InvariantCulture))
        End If
    End Sub

    Private Sub SetRatioFooterLabels(ByVal footerRow As GridViewRow, ByVal totalRatio As Decimal, ByVal skuPrice As Decimal, ByVal rawCost As Decimal)
        Dim lblRatioTotal As Label = TryCast(footerRow.FindControl("lblRatioTotal"), Label)
        Dim lblRatioStatus As Label = TryCast(footerRow.FindControl("lblRatioStatus"), Label)
        Dim lblSkuPrice As Label = TryCast(footerRow.FindControl("lblSkuPrice"), Label)
        If lblRatioTotal IsNot Nothing Then lblRatioTotal.Text = totalRatio.ToString("0.00") & "%"
        If lblRatioStatus IsNot Nothing Then
            If totalRatio > 100D Then
                lblRatioStatus.Text = "Exceed 100%" : lblRatioStatus.CssClass = "pf-status-bad"
            ElseIf totalRatio = 100D Then
                lblRatioStatus.Text = "= 100%" : lblRatioStatus.CssClass = "pf-status-ok"
            Else
                lblRatioStatus.Text = "Within 100%" : lblRatioStatus.CssClass = "pf-status-ok"
            End If
        End If
        If lblSkuPrice IsNot Nothing Then lblSkuPrice.Text = Math.Round(skuPrice, 2).ToString("0.00", CultureInfo.InvariantCulture)
        ' breakup (02-11-2026): raw material cost + loss amount = SKU price (loss amount = difference of the rounded figures, so the three always add up)
        Dim lblRm As Label = TryCast(footerRow.FindControl("lblRmCost"), Label)
        Dim lblLossAmt As Label = TryCast(footerRow.FindControl("lblLossAmt"), Label)
        Dim lblLossText As Label = TryCast(footerRow.FindControl("lblLossText"), Label)
        If lblRm IsNot Nothing Then lblRm.Text = Math.Round(rawCost, 2).ToString("0.00", CultureInfo.InvariantCulture)
        If lblLossAmt IsNot Nothing Then lblLossAmt.Text = (Math.Round(skuPrice, 2) - Math.Round(rawCost, 2)).ToString("0.00", CultureInfo.InvariantCulture)
        If lblLossText IsNot Nothing Then lblLossText.Text = If(LossPct() > 0D, "(" & LossPct().ToString("0.##", CultureInfo.InvariantCulture) & "%)", "")
    End Sub

    Private Function ValidateSubmitInputs() As Boolean
        ClearInlineValidation()
        Dim isValid As Boolean = True
        If ParseDecimal(hdnLossPct.Value) < 0D OrElse ParseDecimal(hdnLossPct.Value) > 100D Then AppendInlineValidation("Grid", "Loss % must be between 0 and 100.") : isValid = False
        If ShadeRequired() AndAlso ddlShade.SelectedValue = "" Then AppendInlineValidation("Shade", "Please select Shade.") : isValid = False
        ' 03-12-2026 MUKESH BHAGAT: Supplier is optional (shown beside the raw material list)
        If ddlBrand.SelectedIndex <= 0 Then AppendInlineValidation("Brand", "Please select Brand.") : isValid = False
        If ddlvendor.SelectedIndex <= 0 Then AppendInlineValidation("Vendor", "Please select Vendor.") : isValid = False
        If String.IsNullOrWhiteSpace(hdnProductCode.Value) Then AppendInlineValidation("Product", "Please enter Product.") : isValid = False

        Dim dt As DataTable = GetGridTable()
        Dim totalRatio As Decimal = 0D
        For Each row As DataRow In dt.Rows
            Dim ratioValue As Decimal = ParseDecimal(Convert.ToString(row("ratio")))
            If ratioValue <= 0D Then AppendInlineValidation("Grid", "Please enter valid Consumption Ratio.") : Return False
            If ParseDecimal(Convert.ToString(row("rate"))) <= 0D Then AppendInlineValidation("Grid", "Please enter a valid Price greater than 0 for all raw materials.") : Return False
            totalRatio += ratioValue
        Next
        If dt.Rows.Count = 0 Then
            AppendInlineValidation("Grid", "Please enter at least one record in the grid.") : isValid = False
        ElseIf Math.Round(totalRatio, 2) <> 100D Then
            AppendInlineValidation("Grid", "Total Consumption Ratio should be equal 100%.") : isValid = False
        End If
        Return isValid
    End Function

    ''' <summary>03-12-2026 MUKESH BHAGAT: a failed Submit shows its messages in the red popup (the field errors stay red under the fields too);
    ''' the grid message is moved out of the page bottom so the user cannot mistake it for an information note.</summary>
    Private Sub ShowSubmitErrorsPopup()
        Dim lines As New List(Of String)
        For Each lbl As Label In New Label() {valBrand, valVendor, valProduct, valShade, valGrid, valPack}
            If lbl IsNot Nothing AndAlso lbl.Text.Trim() <> "" Then lines.Add(lbl.Text.Trim())
        Next
        valGrid.Text = "" : valPack.Text = ""
        If lines.Count > 0 Then RmActionPopup.ShowError(Me, "Please correct the following:" & vbLf & String.Join(vbLf, lines.ConvertAll(Function(x) ChrW(8226) & " " & x)))
    End Sub

    Private Function ValidateAddInputs() As Boolean
        ClearInlineValidation()
        Dim isValid As Boolean = True
        If ShadeRequired() AndAlso ddlShade.SelectedValue = "" Then AppendInlineValidation("Shade", "Please select Shade.") : isValid = False
        ' 03-12-2026 MUKESH BHAGAT: Supplier is optional (shown beside the raw material list)
        If ddlBrand.SelectedIndex <= 0 Then AppendInlineValidation("Brand", "Please select Brand.") : isValid = False
        If ddlvendor.SelectedIndex <= 0 Then AppendInlineValidation("Vendor", "Please select Vendor.") : isValid = False
        If String.IsNullOrWhiteSpace(hdnProductCode.Value) Then AppendInlineValidation("Product", "Please enter Product.") : isValid = False
        If String.IsNullOrWhiteSpace(txtSearchText.Text.Trim()) Then
            AppendInlineValidation("RawMaterial", "Please enter Raw Material.") : isValid = False
        ElseIf String.IsNullOrWhiteSpace(txtrawmatid.Value) Then
            AppendInlineValidation("RawMaterial", "Please select Raw Material from the list.") : isValid = False
        End If
        Dim ratio As Decimal = ParseDecimal(txtRatio.Text)
        If String.IsNullOrWhiteSpace(txtRatio.Text) OrElse ratio <= 0D Then
            AppendInlineValidation("Ratio", "Please enter Consumption Ratio.") : isValid = False
        ElseIf CurrentRatioTotal() + ratio > 100D Then
            AppendInlineValidation("Ratio", "Total Consumption Ratio should not be greater than 100%.") : isValid = False
        End If
        If ParseDecimal(txtRate.Text) <= 0D Then AppendInlineValidation("Rate", "Please enter a valid Price greater than 0.") : isValid = False
        Return isValid
    End Function

    Private Function CurrentRatioTotal() As Decimal
        Dim total As Decimal = 0D
        For Each row As DataRow In GetGridTable().Rows
            total += ParseDecimal(Convert.ToString(row("ratio")))
        Next
        Return Math.Round(total, 2)
    End Function

    Private Sub ClearInlineValidation()
        ddlBrand.CssClass = "form-control select2"
        ddlvendor.CssClass = "form-control select2"
        ddlShade.CssClass = "form-control"
        valShade.Text = ""
        ddlSupplier.CssClass = "form-control select2"
        valSupplier.Text = ""
        txtProductSearch.CssClass = "form-control"
        txtSearchText.CssClass = "form-control"
        txtRatio.CssClass = "form-control pf-num"
        txtRate.CssClass = "form-control pf-num"
        valBrand.Text = "" : valVendor.Text = "" : valProduct.Text = "" : valSearchText.Text = "" : valRatio.Text = "" : valRate.Text = "" : valGrid.Text = ""
    End Sub

    Private Sub AppendInlineValidation(ByVal fieldKey As String, ByVal message As String)
        Select Case fieldKey
            Case "Shade" : ddlShade.CssClass = "form-control field-invalid" : valShade.Text = message
            Case "Supplier" : ddlSupplier.CssClass = "form-control select2 field-invalid" : valSupplier.Text = message
            Case "Brand" : ddlBrand.CssClass = "form-control select2 field-invalid" : valBrand.Text = message
            Case "Vendor" : ddlvendor.CssClass = "form-control select2 field-invalid" : valVendor.Text = message
            Case "Product" : txtProductSearch.CssClass = "form-control field-invalid" : valProduct.Text = message
            Case "RawMaterial" : txtSearchText.CssClass = "form-control field-invalid" : valSearchText.Text = message
            Case "Ratio" : txtRatio.CssClass = "form-control pf-num field-invalid" : valRatio.Text = message
            Case "Rate" : txtRate.CssClass = "form-control pf-num field-invalid" : valRate.Text = message
            Case "Grid" : valGrid.Text = message
        End Select
    End Sub

    Private Sub ShowInlineValidation(ByVal fieldKey As String, ByVal message As String)
        ClearInlineValidation()
        AppendInlineValidation(fieldKey, message)
    End Sub

    ''' <summary>HO standard entry (02-11-2026): brand, product, shade (when the product has shades), raw material and percentage - nothing else.</summary>
    Private Function ValidateStdAddInputs() As Boolean
        ClearInlineValidation()
        Dim isValid As Boolean = True
        If ShadeRequired() AndAlso ddlShade.SelectedValue = "" Then AppendInlineValidation("Shade", "Please select Shade.") : isValid = False
        If ddlBrand.SelectedIndex <= 0 Then AppendInlineValidation("Brand", "Please select Brand.") : isValid = False
        If String.IsNullOrWhiteSpace(hdnProductCode.Value) Then AppendInlineValidation("Product", "Please enter Product.") : isValid = False
        If String.IsNullOrWhiteSpace(txtSearchText.Text.Trim()) Then
            AppendInlineValidation("RawMaterial", "Please enter Raw Material.") : isValid = False
        ElseIf String.IsNullOrWhiteSpace(txtrawmatid.Value) Then
            AppendInlineValidation("RawMaterial", "Please select Raw Material from the list.") : isValid = False
        End If
        Dim ratio As Decimal = ParseDecimal(txtRatio.Text)
        If String.IsNullOrWhiteSpace(txtRatio.Text) OrElse ratio <= 0D Then
            AppendInlineValidation("Ratio", "Please enter the percentage.") : isValid = False
        ElseIf CurrentRatioTotal() + ratio > 100D Then
            AppendInlineValidation("Ratio", "Total percentage should not be greater than 100%.") : isValid = False
        End If
        Return isValid
    End Function

    Protected Sub btnAdd_Click(sender As Object, e As EventArgs)
        CapturePackInputs()
        If Not (If(IsStdMode(), ValidateStdAddInputs(), ValidateAddInputs())) Then BindPacks() : Exit Sub

        Dim dt As DataTable = GetGridTable()
        Dim selectedRawMatCode As String = txtrawmatid.Value.Trim()
        For Each row As DataRow In dt.Rows
            If Convert.ToString(row("rawmat_code")).Trim().Equals(selectedRawMatCode, StringComparison.OrdinalIgnoreCase) Then
                ShowInlineValidation("RawMaterial", "Selected Raw Material already added.")
                BindPacks()
                Exit Sub
            End If
        Next

        Dim rawMatName As String = txtSearchText.Text.Trim()
        If rawMatName.Contains("(") Then rawMatName = rawMatName.Substring(0, rawMatName.LastIndexOf("("c)).Trim()

        Dim dr As DataRow = dt.NewRow()
        dr("brand_code") = ddlBrand.SelectedValue
        dr("brand_name") = ddlBrand.SelectedItem.Text
        dr("vendor_code") = If(IsStdMode(), "", ddlvendor.SelectedValue)
        dr("vendor_name") = If(IsStdMode(), "", ddlvendor.SelectedItem.Text)
        dr("product_code") = hdnProductCode.Value
        dr("product_name") = hdnProductName.Value
        dr("shade_code") = ddlShade.SelectedValue
        dr("shade_name") = If(ddlShade.SelectedValue = "", "", ddlShade.SelectedItem.Text)
        dr("supplier_code") = ddlSupplier.SelectedValue
        dr("supplier_name") = If(ddlSupplier.SelectedValue = "", "", ddlSupplier.SelectedItem.Text)
        dr("site_cost") = "" : dr("mat_price") = "" : dr("site_info") = ""
        dr("rawmat_code") = selectedRawMatCode
        dr("rawmat_name") = rawMatName
        dr("ratio") = ParseDecimal(txtRatio.Text).ToString("0.##", CultureInfo.InvariantCulture)
        dr("unit") = ""
        dr("rate") = If(IsStdMode(), "", ParseDecimal(txtRate.Text).ToString("0.00", CultureInfo.InvariantCulture))
        dr("matrix_id") = "0"
        dt.Rows.Add(dr)
        ViewState(GridTableKey) = dt

        BindRawMatGrid()
        BindPacks()
        ClearInlineValidation()
        ClearControl()
    End Sub

    Protected Sub gvVendorRawMat_RowCommand(sender As Object, e As GridViewCommandEventArgs) Handles gvVendorRawMat.RowCommand
        If e.CommandName <> "DeleteRow" Then Exit Sub
        Dim rowIndex As Integer = 0
        If Not Integer.TryParse(Convert.ToString(e.CommandArgument), rowIndex) Then Exit Sub
        CapturePackInputs()
        Dim dt As DataTable = GetGridTable()
        If rowIndex < 0 OrElse rowIndex >= dt.Rows.Count Then Exit Sub
        dt.Rows.RemoveAt(rowIndex)
        dt.AcceptChanges()
        ViewState(GridTableKey) = dt
        BindRawMatGrid()
        BindPacks()
        lblErrorMessage.Text = ""
    End Sub

    Private Sub ClearControl()
        txtSearchText.Text = "" : txtrawmatid.Value = "" : txtRatio.Text = "" : txtRate.Text = "" : lblErrorMessage.Text = ""
    End Sub

#Region "standard formulation (HO) - Author: MUKESH BHAGAT 02-Nov-2026"
    ''' <summary>?std=&lt;ssf_id&gt; (opened from the "Standard formulations" view of the list): preselects Brand and Product of that standard; the shade follows once the
    ''' shade list is built. HO may open any standard (to edit it); a vendor only one inside its Vendor Scope - otherwise nothing is selected and the page says so.
    ''' Returns the standard's row, or Nothing.</summary>
    Private Function ApplyStandardFromQuery() As DataRow
        Dim stdId As Integer = ParseInteger(Convert.ToString(Request.QueryString("std")))
        If stdId <= 0 Then Return Nothing
        Dim vendor As String = If(IsHoUser(), "", CurrentVendor())
        Dim ds As DataSet = New OPC_VendorClass().GetStdFormulationHeader(stdId, vendor)
        If ds Is Nothing OrElse ds.Tables.Count = 0 OrElse ds.Tables(0).Rows.Count = 0 Then
            valGrid.Text = "This standard formulation is not available for you (it is not in your Vendor Scope)."
            Return Nothing
        End If
        Dim r As DataRow = ds.Tables(0).Rows(0)
        Dim brand As String = Convert.ToString(r("ssf_brand_code")).Trim()
        If ddlBrand.Items.FindByValue(brand) IsNot Nothing Then ddlBrand.SelectedValue = brand
        hdnProductCode.Value = Convert.ToString(r("ssf_product_code")).Trim()
        hdnProductName.Value = Convert.ToString(r("product_name")).Trim()
        txtProductSearch.Text = hdnProductName.Value
        txtProductSearch.Attributes("readonly") = "readonly"          ' the picked product stays; the reset button clears it
        Return r
    End Function

    ''' <summary>The shade the standard / the new formulation is for: "" when the product has no shades.</summary>
    Private Function CurrentShade() As String
        Return If(ShadeRequired(), ddlShade.SelectedValue.Trim(), "")
    End Function

    ''' <summary>True once brand, product and (when the product has shades) shade are picked - the key of a standard formulation.</summary>
    Private Function StdKeyReady() As Boolean
        Return ddlBrand.SelectedIndex > 0 AndAlso hdnProductCode.Value.Trim() <> "" AndAlso (Not ShadeRequired() OrElse ddlShade.SelectedValue <> "")
    End Function

    ''' <summary>Fills the grid of a NEW page (id = 0) with HO's standard formulation of the picked brand + product + shade.
    ''' Vendor: the lines arrive locked with an empty price. HO: the lines can be changed and saved as a new version of the standard.
    ''' Nothing is filled when the key is incomplete or HO has not defined the standard yet (the note says which).</summary>
    Private Sub ReloadStandardRows(Optional copySource As String = Nothing)          ' 18-12-2026: copySource = vendor code ("" = main) whose formulation HO loads into the picked vendor
        If ParseInteger(hdnId.Value) > 0 Then Exit Sub
        Dim dt As DataTable = GetGridTable()
        dt.Rows.Clear()
        Dim std As Boolean = IsStdMode()
        Dim note As String = "", warn As Boolean = False
        Dim vendorOwn As Boolean = False
        If Vr2() AndAlso std Then MarkStdVendors()
        If Not StdKeyReady() Then
            note = If(std, "Pick Brand, Product and Shade to load the standard formulation, or to define it.", "Pick Brand, Product and Shade: the raw materials and percentages defined by HO are loaded here.")
        Else
            ' 17-12-2026 A1/A2: the vendor's own copy of the standard when it has one (HO: the vendor picked in the selector), else the main standard
            Dim stdVendorCode As String = If(std, StdVendor(), CurrentVendor())
            Dim fetchVendor As String = If(copySource IsNot Nothing AndAlso std AndAlso Vr2(), copySource, stdVendorCode)
            Dim ds As DataSet = If(Vr2(), New OPC_VendorClass().GetStdFormulationVr2(ddlBrand.SelectedValue.Trim(), hdnProductCode.Value.Trim(), CurrentShade(), fetchVendor),
                                          New OPC_VendorClass().GetStdFormulation(ddlBrand.SelectedValue.Trim(), hdnProductCode.Value.Trim(), CurrentShade()))
            If ds IsNot Nothing AndAlso ds.Tables.Count > 1 AndAlso ds.Tables(0).Rows.Count > 0 AndAlso ds.Tables(1).Rows.Count > 0 Then
                Dim h As DataRow = ds.Tables(0).Rows(0)
                vendorOwn = ds.Tables(0).Columns.Contains("is_vendor_specific") AndAlso Not IsDBNull(h("is_vendor_specific")) AndAlso Convert.ToBoolean(h("is_vendor_specific"))
                If fetchVendor <> stdVendorCode Then vendorOwn = TargetHasOwnFormulation(stdVendorCode)          ' copy mode: "own" is about the picked vendor, not the source
                For Each src As DataRow In ds.Tables(1).Rows
                    Dim dr As DataRow = dt.NewRow()
                    dr("brand_code") = ddlBrand.SelectedValue : dr("brand_name") = ddlBrand.SelectedItem.Text
                    dr("vendor_code") = If(std, "", CurrentVendor()) : dr("vendor_name") = ""
                    dr("product_code") = hdnProductCode.Value : dr("product_name") = hdnProductName.Value
                    dr("shade_code") = CurrentShade() : dr("shade_name") = If(CurrentShade() = "", "", ddlShade.SelectedItem.Text)
                    dr("supplier_code") = "" : dr("supplier_name") = ""
                    dr("site_cost") = "" : dr("mat_price") = "" : dr("site_info") = ""
                    dr("rawmat_code") = Convert.ToString(src("rawmat_code")).Trim()
                    dr("rawmat_name") = Convert.ToString(src("rawmat_name")).Trim()
                    dr("ratio") = ParseDecimal(Convert.ToString(src("ratio_pct"))).ToString("0.##", CultureInfo.InvariantCulture)
                    dr("unit") = "" : dr("rate") = "" : dr("matrix_id") = "0"
                    dt.Rows.Add(dr)
                Next
                Dim v As String = "version " & Convert.ToString(h("ssf_version")) & ", saved by " & Convert.ToString(h("created_by")) & " on " & Convert.ToDateTime(h("created_on")).ToString("dd/MM/yyyy")
                note = If(std, If(Vr2(), "Formulation loaded (" & v & "). Change the lines if needed, tick the vendors below and press Save - nothing is stored until then.", "Current standard formulation (" & v & "). Change the lines and save to create a new version."),
                               "Standard formulation set by HO (" & v & "). Raw materials and percentages are locked - enter your price for each raw material.")
                If Vr2() AndAlso std AndAlso stdVendorCode <> "" Then
                    note = If(vendorOwn, "This vendor has its own formulation (" & v & "). Change the lines (raw materials / percentages) and save to create a new version for this vendor only.",
                                         If(StdCopyPending(), "Own formulation for this vendor is PREPARED, not saved yet. Change the raw materials / percentages and press 'Save vendor formulation' - nothing is stored until then.",
                                            "This vendor follows the MAIN formulation (" & v & "). Press 'Copy main formulation for this vendor' to give it its own formulation with different raw materials / percentages."))
                ElseIf Vr2() AndAlso vendorOwn Then
                    note = "This vendor has its own formulation. " & note
                End If
                If Vr2() AndAlso std AndAlso stdVendorCode <> "" AndAlso fetchVendor <> stdVendorCode Then
                    note = "LOADED, not saved yet: " & If(fetchVendor = "", "the main formulation", "the formulation of " & VendorText(fetchVendor)) & " (" & v & ") is shown for " & VendorText(stdVendorCode) &
                           ". Change the raw materials / percentages if needed and press 'Save vendor formulation' - nothing is stored until then" & If(vendorOwn, "; it will replace this vendor's current formulation as a new version.", ".")
                End If
            Else
                warn = True
                note = If(std, If(Vr2(), "No formulation exists yet for this brand / product / shade. Add the raw materials and their percentage (total 100 %), tick the vendors below and press Save - or load an existing formulation above.", "No standard formulation exists yet for this brand / product / shade. Add the raw materials and their percentage (total 100 %)."),
                               "HO has not defined the standard formulation for this brand / product / shade yet, so there is nothing to price. Please contact HO.")
            End If
        End If
        ViewState(GridTableKey) = dt
        ViewState("StdVendorSpecific") = If(vendorOwn, "Y", Nothing)
        lblStdNote.Text = Server.HtmlEncode(note)
        pnlStdNote.CssClass = If(warn, "pf-mode-note pf-warn", "pf-mode-note")
        pnlStdNote.Visible = note <> ""
        BindRawMatGrid()
    End Sub

    ''' <summary>"" when the grid is exactly HO's standard (same raw materials and percentages), otherwise the reason. A vendor cannot submit a new formulation without it.</summary>
    Private Function StandardMismatch() As String
        If Not StdKeyReady() Then Return "Pick Brand, Product and Shade first."
        ' 17-12-2026 A2: compared with the vendor's own copy when it has one (opc_sku_formulation_standard_for_vendor_vr1), else the main standard
        Dim stdTable As DataTable
        If Vr2() Then
            stdTable = New OPC_VendorClass().GetStandardForVendor(ddlBrand.SelectedValue.Trim(), hdnProductCode.Value.Trim(), CurrentShade(), CurrentVendor())
        Else
            Dim ds As DataSet = New OPC_VendorClass().GetStdFormulation(ddlBrand.SelectedValue.Trim(), hdnProductCode.Value.Trim(), CurrentShade())
            stdTable = If(ds Is Nothing OrElse ds.Tables.Count < 2, Nothing, ds.Tables(1))
        End If
        If stdTable Is Nothing OrElse stdTable.Rows.Count = 0 Then Return "HO has not defined the standard formulation for this brand / product / shade yet."
        Dim std As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)
        For Each r As DataRow In stdTable.Rows
            std(Convert.ToString(r("rawmat_code")).Trim()) = Math.Round(ParseDecimal(Convert.ToString(r("ratio_pct"))), 2)
        Next
        Dim grid As DataTable = GetGridTable()
        If grid.Rows.Count <> std.Count Then Return "The raw materials do not match the HO standard formulation. Please pick the product again."
        For Each r As DataRow In grid.Rows
            Dim code As String = Convert.ToString(r("rawmat_code")).Trim()
            If Not std.ContainsKey(code) OrElse std(code) <> Math.Round(ParseDecimal(Convert.ToString(r("ratio"))), 2) Then Return "The raw materials / percentages do not match the HO standard formulation. Please pick the product again."
        Next
        Return ""
    End Function

    ''' <summary>HO saves the standard formulation (new version) of brand + product + shade.</summary>
    Protected Sub btnSaveStd_Click(sender As Object, e As EventArgs)
        If Not IsStdMode() Then Exit Sub
        Try
            CapturePackInputs()
            ClearInlineValidation()
            Dim ok As Boolean = True
            If ShadeRequired() AndAlso ddlShade.SelectedValue = "" Then AppendInlineValidation("Shade", "Please select Shade.") : ok = False
            If ddlBrand.SelectedIndex <= 0 Then AppendInlineValidation("Brand", "Please select Brand.") : ok = False
            If String.IsNullOrWhiteSpace(hdnProductCode.Value) Then AppendInlineValidation("Product", "Please enter Product.") : ok = False
            Dim grid As DataTable = GetGridTable()
            Dim total As Decimal = 0D
            Dim lines As DataTable = OPC_VendorClass.NewStdFormulationLineTable()
            Dim srl As Integer = 0
            For Each r As DataRow In grid.Rows
                Dim ratio As Decimal = ParseDecimal(Convert.ToString(r("ratio")))
                If ratio <= 0D Then AppendInlineValidation("Grid", "Every raw material needs a percentage greater than 0.") : ok = False : Exit For
                total += ratio
                srl += 1
                lines.Rows.Add(srl, Convert.ToString(r("rawmat_code")).Trim(), ratio)
            Next
            If grid.Rows.Count = 0 Then AppendInlineValidation("Grid", "Please add at least one raw material.") : ok = False
            If ok AndAlso Math.Round(total, 2) <> 100D Then AppendInlineValidation("Grid", "Total percentage should be equal 100%.") : ok = False
            If Not ok Then BindRawMatGrid() : Exit Sub

            ' 21-12-2026 MUKESH BHAGAT: one or many vendors - the vendor picked above plus every ticked vendor get these lines as their own formulation
            Dim manyVendors As New List(Of String)
            If Vr2() Then
                If StdVendor() <> "" Then manyVendors.Add(StdVendor())
                For Each tv As String In TickedStdVendors()
                    If Not manyVendors.Contains(tv) Then manyVendors.Add(tv)
                Next
            End If
            If Vr2() AndAlso manyVendors.Count = 0 Then
                BindRawMatGrid()
                RmActionPopup.ShowError(Me, "Tick at least one vendor for this formulation (or use Select all).") : Exit Sub
            End If
            If Vr2() Then
                Dim summary As String = ""
                Dim savedCount As Integer = 0
                Dim allOk As Boolean = SaveStdForManyVendors(manyVendors, lines, summary, savedCount)
                ViewState("StdCopyPending") = Nothing
                If allOk AndAlso savedCount = 0 Then
                    BindRawMatGrid()          ' nothing was stored: keep what HO typed
                    RmActionPopup.ShowSuccess(Me, "Nothing to save - no change:<br/>" & summary)
                ElseIf allOk Then
                    For Each li As ListItem In cblStdVendors.Items
                        li.Selected = False
                    Next
                    RmActionPopup.ShowSuccess(Me, "Formulation given to " & manyVendors.Count & " vendor(s):<br/>" & summary, "Product_Formulation.aspx")          ' after OK the page starts clean: a refresh can not send the save again
                Else
                    BindRawMatGrid()
                    RmActionPopup.ShowError(Me, "Some vendors were not saved:<br/>" & summary)
                End If
                Exit Sub
            End If

            Dim vendorSave As Boolean = Vr2() AndAlso StdVendor() <> ""          ' A1/A2: this vendor's own copy
            ' Modified by MUKESH BHAGAT 18-Dec-2026: the copy is created here, together with the save, and taken back if the save stores nothing
            Dim createdNow As Boolean = False
            If vendorSave AndAlso Convert.ToString(ViewState("StdVendorSpecific")) <> "Y" Then
                If Not StdCopyPending() Then
                    BindRawMatGrid()
                    RmActionPopup.ShowError(Me, "Press 'Copy main formulation for this vendor' first.") : Exit Sub
                End If
                Dim cmsg As String = ""
                If Not New OPC_VendorClass().CopyStdFormulationForVendor(ddlBrand.SelectedValue.Trim(), hdnProductCode.Value.Trim(), CurrentShade(), StdVendor(), userInfo.userIDEntity, cmsg) Then
                    BindRawMatGrid()
                    RmActionPopup.ShowError(Me, Server.HtmlEncode(cmsg)) : Exit Sub
                End If
                createdNow = True
            End If
            Dim result As OPC_VendorClass.SkuFormulationSaveResult = If(vendorSave,
                New OPC_VendorClass().SaveStdFormulationForVendor(ddlBrand.SelectedValue.Trim(), hdnProductCode.Value.Trim(), CurrentShade(), StdVendor(), lines, userInfo.userIDEntity),
                New OPC_VendorClass().SaveStdFormulation(ddlBrand.SelectedValue.Trim(), hdnProductCode.Value.Trim(), CurrentShade(), lines, userInfo.userIDEntity))
            If createdNow Then
                If result.Status = 1 Then
                    ViewState("StdCopyPending") = Nothing
                Else
                    Dim rmsg As String = ""          ' nothing was stored (no change / error): take the just-created copy back
                    Dim removed As Boolean = New OPC_VendorClass().RemoveStdFormulationForVendor(ddlBrand.SelectedValue.Trim(), hdnProductCode.Value.Trim(), CurrentShade(), StdVendor(), userInfo.userIDEntity, rmsg)
                    If result.Status = 2 Then result.Message = "No change: the raw materials and percentages are the same as the main formulation, so no vendor formulation was created."
                End If
            End If
            Select Case result.Status
                Case 1
                    RmActionPopup.ShowSuccess(Me, If(vendorSave, "Vendor formulation saved (version " & result.Version & "). Only this vendor sees these raw materials and percentages, locked, when it enters its prices.",
                                                   "Standard formulation saved (version " & result.Version & "). Vendors see these raw materials and percentages, locked, when they enter their prices."), "Product_Formulation.aspx")
                Case 2
                    RmActionPopup.ShowError(Me, Server.HtmlEncode(result.Message))          ' Modified by MUKESH BHAGAT 17-Dec-2026: SP text may carry a posted value (depot code) - encoded
                    BindRawMatGrid()
                Case Else
                    RmActionPopup.ShowError(Me, If(result.Message = "", "Something went wrong. Try again.", Server.HtmlEncode(result.Message)))
                    BindRawMatGrid()
            End Select
        Catch ex As Exception
            Session(Constant.SessionKeys.ErrMessage) = ErrorText(ex)
            Response.Redirect("~/ExceptionPage.aspx")
        End Try
    End Sub
#End Region

    Private Sub BrandDetailsListLoad()
        Dim obj As New OPC_VendorClass()
        Dim ds As DataSet = obj.BindBrandMasterList()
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

    ''' <summary>Raw-material suppliers (opc_rawmaterial_vendor_mstr, RM001...) - one per formulation, fixed after the first line (19-10-2026).</summary>
    Private Sub SupplierListLoad()
        Dim ds As DataSet = New OPC_VendorClass().GetRawMaterialVendorList()
        ddlSupplier.Items.Clear()
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 Then
            ddlSupplier.DataSource = ds.Tables(0)
            ddlSupplier.DataTextField = "vendor_name"
            ddlSupplier.DataValueField = "vendor_code"
            ddlSupplier.DataBind()
        End If
        ddlSupplier.Items.Insert(0, New ListItem(Constant.Common.Selec, String.Empty, True))
    End Sub

    Private Sub VendorDetailsListLoad()
        Dim obj As New OPC_VendorClass()
        Dim ds As DataSet = obj.GetUnitName(Constant.Common.ActiveStatus)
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
        ' a vendor (UNIT) user always works for its own unit: preselected, dropdown hidden. HO and SYSADMIN choose the vendor.
        If userInfo.userGroupCodeEntity = Constant.UserFormAccess.UNIT Then
            Dim own As String = Convert.ToString(userInfo.userBranchEntity).Trim()
            If ddlvendor.Items.FindByValue(own) IsNot Nothing Then
                ddlvendor.SelectedValue = own
                HideVendorColumn()
            End If
        End If
    End Sub

    ''' <summary>One submit: raw materials + every pack -> [opc_sku_formulation_save] (new version).</summary>
    Protected Sub btnSubmit_Click(sender As Object, e As EventArgs) Handles btnSubmit.Click
        Try
            CapturePackInputs()
            If IsStdMode() Then Exit Sub                 ' HO saves the standard with its own button
            If Not ValidateSubmitInputs() Then BindPacks() : ShowSubmitErrorsPopup() : Exit Sub     ' 03-12-2026 MUKESH BHAGAT: errors in a red popup, not at the bottom
            ' 02-11-2026: a NEW formulation must carry exactly HO's standard raw materials and percentages (the boxes are read only; this also stops a stale page)
            If ParseInteger(hdnId.Value) = 0 Then
                Dim mismatch As String = StandardMismatch()
                If mismatch <> "" Then BindPacks() : RmActionPopup.ShowError(Me, mismatch) : Exit Sub
            End If
            Dim packError As String = ValidatePacks()
            If packError <> "" Then BindPacks() : RmActionPopup.ShowError(Me, packError) : Exit Sub
            ' 17-12-2026 (depot freight): every selected depot needs a freight (0 or more) for every pack size
            Dim depotError As String = ValidateDepotFreight()
            If depotError <> "" Then BindPacks() : RmActionPopup.ShowError(Me, depotError) : Exit Sub

            ' 03-12-2026 MUKESH BHAGAT: only the raw material suppliers changed -> they are plain information, so they are updated on this version (no new version / no HO approval round)
            If ParseInteger(hdnId.Value) > 0 AndAlso Not IsHoUser() AndAlso ViewState("LoadedSnapshotNoSup") IsNot Nothing AndAlso Convert.ToString(ViewState("LoadedSnapshotNoSup")) <> "" _
               AndAlso Convert.ToString(ViewState("LoadedSnapshotNoSup")) = BuildSnapshot(False) AndAlso Convert.ToString(ViewState(SnapshotKey)) <> BuildSnapshot() Then
                Dim supObj As New OPC_VendorClass()
                supObj.SetFormulationLineSuppliers(ParseInteger(hdnId.Value), LineSupplierTable())
                ViewState(SnapshotKey) = BuildSnapshot()
                BindPacks()
                RmActionPopup.ShowSuccess(Me, "Raw material suppliers updated.")
                Exit Sub
            End If
            ' no-change guard (server side; the SP checks again)
            If ViewState(SnapshotKey) IsNot Nothing AndAlso Convert.ToString(ViewState(SnapshotKey)) <> "" AndAlso Convert.ToString(ViewState(SnapshotKey)) = BuildSnapshot() Then
                RmActionPopup.ShowError(Me, "No changes to save - this formulation and packaging cost is identical to what is already recorded.")
                BindPacks()
                Exit Sub
            End If

            Dim grid As DataTable = GetGridTable()
            Dim dtl As DataTable = OPC_VendorClass.NewSkuFormulationDtlTable()
            Dim srl As Integer = 0
            For Each row As DataRow In grid.Rows
                srl += 1
                dtl.Rows.Add(srl, Convert.ToString(row("rawmat_code")).Trim(), ParseDecimal(Convert.ToString(row("ratio"))), ParseDecimal(Convert.ToString(row("rate"))), DBNull.Value)
            Next

            Dim useVr2 As Boolean = Vr2()
            Dim packs As DataTable = If(useVr2, OPC_VendorClass.NewPackagingPackTableVr2(), OPC_VendorClass.NewPackagingPackTable())
            Dim lines As DataTable = OPC_VendorClass.NewPackagingLineTable()
            For Each h As DataRow In PackRows()      ' Modified by MUKESH BHAGAT 18-Dec-2026: a ticked pack with no entry is skipped (not in the pack table, its lines or @depot_freight)
                Dim key As Integer = Convert.ToInt32(h("pack_key"))
                If useVr2 Then
                    ' 17-12-2026: no margin; discount (Rs/kg, deducted) and freight cost (Rs/kg, added) per pack -> opc_sku_formulation_save_vr2
                    ' depot freight addendum: the pack's own freight is always 0 now (freight is per depot x pack, sent in @depot_freight)
                    packs.Rows.Add(key, Convert.ToString(h("pack_size")).Trim(), ParseDecimal(Convert.ToString(h("processing_fee"))), ParseDecimal(Convert.ToString(h("labour_charge"))), ParseDecimal(Convert.ToString(h("discount_amt"))), 0D)
                Else
                    packs.Rows.Add(key, Convert.ToString(h("pack_size")).Trim(), ParseDecimal(Convert.ToString(h("processing_fee"))), ParseDecimal(Convert.ToString(h("labour_charge"))), ParseDecimal(Convert.ToString(h("margin_pct"))))
                End If
                Dim lsrl As Integer = 0
                For Each l As DataRow In PackDtl().Select("pack_key = " & key, "srl, line_key")
                    Dim name As String = Convert.ToString(l("cost_name")).Trim()
                    Dim amtText As String = Convert.ToString(l("amount")).Trim()
                    If name = "" AndAlso amtText = "" Then Continue For      ' blank line ignored
                    lsrl += 1
                    lines.Rows.Add(key, lsrl, name, ParseDecimal(amtText), Convert.ToString(l("item_code")).Trim())
                Next
            Next

            ' who is submitting: HO revising the vendor's proposal (goes to the vendor) or the vendor (goes to HO)
            Dim hoRevising As Boolean = Convert.ToString(ViewState("ReviseMode")) = "Y" AndAlso IsHoUser()
            If hoRevising AndAlso String.IsNullOrWhiteSpace(txtHoRemarks.Text) Then
                pnlApproval.Visible = True
                BindPacks()
                RmActionPopup.ShowError(Me, "Please write the reason / negotiated price for the vendor before sending the revised rate.")
                Exit Sub
            End If

            Dim obj As New OPC_VendorClass()
            Dim wasRenego As Boolean = hoRevising AndAlso RenegoMode()          ' HO sends its renegotiated price: the vendor must accept it inside VMS
            Dim result As OPC_VendorClass.SkuFormulationSaveResult
            If useVr2 AndAlso DepotShown() Then
                ' 17-12-2026: save_vr3 = save_vr2 + the depot x pack freight (submit, revise rate & send to vendor, counter-proposal and use-suggested all end here)
                result = obj.SaveSkuFormulationVr3(ddlBrand.SelectedValue.Trim(), ddlvendor.SelectedValue.Trim(), hdnProductCode.Value.Trim(), txtRemarks.Text, dtl, packs, lines, userInfo.userIDEntity,
                                                   BuildDepotFreightTable(), If(hoRevising, "HO", "VENDOR"), If(hoRevising, txtHoRemarks.Text, ""), LossPct(), "")
            ElseIf useVr2 Then
                result = obj.SaveSkuFormulationVr2(ddlBrand.SelectedValue.Trim(), ddlvendor.SelectedValue.Trim(), hdnProductCode.Value.Trim(), txtRemarks.Text, dtl, packs, lines, userInfo.userIDEntity,
                                                   If(hoRevising, "HO", "VENDOR"), If(hoRevising, txtHoRemarks.Text, ""), LossPct(), "")
            Else
                result = obj.SaveSkuFormulation(ddlBrand.SelectedValue.Trim(), ddlvendor.SelectedValue.Trim(), hdnProductCode.Value.Trim(), txtRemarks.Text, dtl, packs, lines, userInfo.userIDEntity,
                                       If(hoRevising, "HO", "VENDOR"), If(hoRevising, txtHoRemarks.Text, ""), LossPct(), "", FreightRate(), DiscountRate())
            End If

            Select Case result.Status
                Case 1
                    ClearInlineValidation()
                    obj.SetFormulationShade(result.HeaderId, ddlShade.SelectedValue)
                    obj.SetFormulationLineSuppliers(result.HeaderId, LineSupplierTable())
                    DropEmptyPacks()      ' Modified by MUKESH BHAGAT 18-Dec-2026: skipped packs (no entry) leave the page, tick included - before the mail is built
                    ViewState("ReviseMode") = Nothing
                    Dim mailNote As String = SendNegotiationMail(result.HeaderId, result.Cycle, result.Revision, hoRevising, If(hoRevising, txtHoRemarks.Text, ""), wasRenego)
                    RmActionPopup.ShowSuccess(Me, "Submitted as cycle " & result.Cycle & " / revision " & result.Revision &
                                              If(mailNote = "", If(hoRevising, If(wasRenego, " and sent to the vendor - the vendor must accept the revised price in VMS.", " and sent to the vendor for acceptance."), " and sent to HO for approval."), ". " & mailNote), "Product_Formulation.aspx?id=" & result.HeaderId)
                Case 2
                    RmActionPopup.ShowError(Me, Server.HtmlEncode(result.Message))          ' Modified by MUKESH BHAGAT 17-Dec-2026: SP text may carry a posted value (depot code) - encoded
                Case Else
                    RmActionPopup.ShowError(Me, If(result.Message = "", "Something went wrong. Try again.", Server.HtmlEncode(result.Message)))
            End Select
            BindPacks()
        Catch ex As Exception
            Session(Constant.SessionKeys.ErrMessage) = ErrorText(ex)
            Response.Redirect("~/ExceptionPage.aspx")
        End Try
    End Sub

    ''' <summary>Loads one version (sf_id) through [opc_sku_formulation_get] into both sections and freezes the snapshot.</summary>
    Private Sub Binddata(ByVal sfId As Integer)
        Dim obj As New OPC_VendorClass()
        Dim ds As DataSet = GetFormulationDs(sfId)          ' 17-12-2026: get_vr2 (discount / freight per pack, renegotiation columns) unless the switch is N
        If ds Is Nothing OrElse ds.Tables.Count = 0 OrElse ds.Tables(0).Rows.Count = 0 Then
            BindRawMatGrid() : BindPacks()
            valGrid.Text = "Formulation not found."
            Exit Sub
        End If

        Dim h As DataRow = ds.Tables(0).Rows(0)
        ' 07-12-2026 MUKESH BHAGAT: a vendor never sees another vendor's formulation (same answer as a wrong id)
        If IsUnitUser() AndAlso Not IsOwnVendor(h) Then
            BindRawMatGrid() : BindPacks()
            valGrid.Text = "Formulation not found."
            Exit Sub
        End If
        hdnId.Value = Convert.ToString(h("sf_id"))
        Dim brandCode As String = Convert.ToString(h("sf_brand_code")).Trim()
        Dim vendorCode As String = Convert.ToString(h("sf_vendor_code")).Trim()
        If ddlBrand.Items.FindByValue(brandCode) IsNot Nothing Then ddlBrand.SelectedValue = brandCode
        If ddlvendor.Items.FindByValue(vendorCode) IsNot Nothing Then ddlvendor.SelectedValue = vendorCode
        hdnProductCode.Value = Convert.ToString(h("sf_product_code")).Trim()
        hdnProductName.Value = Convert.ToString(h("product_name")).Trim()
        hdnLossPct.Value = If(h.Table.Columns.Contains("sf_loss_pct"), ParseDecimal(Convert.ToString(h("sf_loss_pct"))).ToString("0.##", CultureInfo.InvariantCulture), "0")
        txtProductSearch.Text = hdnProductCode.Value & "-" & hdnProductName.Value
        BindScopeLookups()
        Dim storedShade As String = obj.GetFormulationShade(sfId)
        If storedShade <> "" AndAlso ddlShade.Items.FindByValue(storedShade) Is Nothing Then ddlShade.Items.Add(New ListItem(storedShade, storedShade))
        ddlShade.SelectedValue = storedShade
        BindPackList()      ' packs of the product + the stored shade
        Dim storedShadeName As String = If(storedShade = "", "", ddlShade.SelectedItem.Text)
        Dim storedSupplier As String = If(h.Table.Columns.Contains("sf_supplier_code"), Convert.ToString(h("sf_supplier_code")).Trim(), "")
        If storedSupplier <> "" AndAlso ddlSupplier.Items.FindByValue(storedSupplier) Is Nothing Then ddlSupplier.Items.Add(New ListItem(If(h.Table.Columns.Contains("supplier_name"), Convert.ToString(h("supplier_name")), storedSupplier), storedSupplier))
        If ddlSupplier.Items.FindByValue(storedSupplier) IsNot Nothing Then ddlSupplier.SelectedValue = storedSupplier
        Dim storedSupplierName As String = If(storedSupplier = "", "", ddlSupplier.SelectedItem.Text)
        Dim status As String = If(h.Table.Columns.Contains("sf_status"), Convert.ToString(h("sf_status")).Trim().ToUpperInvariant(), "APPROVED")
        Dim hoRemarks As String = If(h.Table.Columns.Contains("sf_ho_remarks"), Convert.ToString(h("sf_ho_remarks")).Trim(), "")
        Dim approvedBy As String = If(h.Table.Columns.Contains("sf_approved_by"), Convert.ToString(h("sf_approved_by")).Trim(), "")
        Dim releaseNo As Integer = If(h.Table.Columns.Contains("sf_release_no") AndAlso Not IsDBNull(h("sf_release_no")), Convert.ToInt32(h("sf_release_no")), 0)
        Dim cycleNo As Integer = If(h.Table.Columns.Contains("sf_cycle_no"), ParseInteger(Convert.ToString(h("sf_cycle_no"))), 0)
        Dim revision As Integer = If(h.Table.Columns.Contains("sf_revision"), ParseInteger(Convert.ToString(h("sf_revision"))), 0)
        Dim isLatest As Boolean = Convert.ToString(h("sf_is_current")) = "Y"
        Dim activeId As Integer = If(h.Table.Columns.Contains("active_sf_id"), ParseInteger(Convert.ToString(h("active_sf_id"))), 0)
        Dim latestId As Integer = If(h.Table.Columns.Contains("latest_sf_id"), ParseInteger(Convert.ToString(h("latest_sf_id"))), 0)
        ' 17-12-2026 A4: price renegotiation by HO MAIN (opened on the approved release, carried by its revision)
        ViewState("RenegoMode") = Nothing : ViewState("RenegoInfo") = Nothing : ViewState("ActiveSfId") = If(activeId > 0, CObj(activeId), Nothing) : ViewState("SfIsActive") = If(h.Table.Columns.Contains("sf_is_active"), Convert.ToString(h("sf_is_active")).Trim(), "")
        If Vr2() AndAlso h.Table.Columns.Contains("sf_renego_yn") AndAlso Convert.ToString(h("sf_renego_yn")).Trim() = "Y" Then
            ViewState("RenegoMode") = "Y"
            Dim rb As String = If(IsDBNull(h("sf_renego_by")), "", Convert.ToString(h("sf_renego_by")).Trim())
            Dim ro As String = If(IsDBNull(h("sf_renego_on")), "", Convert.ToDateTime(h("sf_renego_on")).ToString("dd/MM/yyyy HH:mm"))
            Dim re As String = If(IsDBNull(h("sf_effective_from")), "on acceptance by the vendor", Convert.ToDateTime(h("sf_effective_from")).ToString("dd/MM/yyyy"))
            Dim rr As String = If(IsDBNull(h("sf_renego_remarks")), "", Convert.ToString(h("sf_renego_remarks")).Trim())
            ViewState("RenegoInfo") = "opened by " & rb & " on " & ro & ". Reason: " & rr & ". The revised price is effective from " & re & "."
        End If
        ' 17-12-2026 A5: the raw materials HO selected for the Material Dept (the Material Dept sees only these; HO's tick boxes start from them)
        ViewState("MatSelectMode") = If(Vr2() AndAlso IsHoUser() AndAlso isLatest AndAlso (status = "PENDING" OrElse status = "PENDING_MATERIAL"), "Y", Nothing)
        ViewState("MatSel") = Nothing
        If Vr2() AndAlso CanSeeInternal() AndAlso (status = "PENDING_MATERIAL" OrElse status = "PENDING_HO") Then
            Try
                Dim msb As New StringBuilder("|")
                For Each mr As DataRow In obj.GetFormulationMaterialItems(sfId).Rows
                    msb.Append(Convert.ToString(mr("rawmat_code")).Trim().ToUpperInvariant()).Append("|")
                Next
                If msb.Length > 1 Then ViewState("MatSel") = msb.ToString()
            Catch
            End Try
        End If
        If releaseNo > 0 Then
            ' 04-11-2026: release dates decide what is in force - SCHEDULED = approved, starts on its effective date; an approved release with an end date is replaced on that date
            Dim validFromTxt As String = If(IsDBNull(h("sf_valid_from")), "", Convert.ToDateTime(h("sf_valid_from")).ToString("dd/MM/yyyy"))
            Dim validToTxt As String = If(IsDBNull(h("sf_valid_to")), "", Convert.ToDateTime(h("sf_valid_to")).ToString("dd/MM/yyyy"))
            lblVersionInfo.Text = "Release " & releaseNo & If(status = "SCHEDULED", " - SCHEDULED: effective from " & validFromTxt & " (the previous release stays in force until then)",
                                  If(status = "APPROVED", " - ACTIVE since " & validFromTxt & If(validToTxt <> "", ", until " & validToTxt & " (the revised rates start then)", ""),
                                  " - INACTIVE (valid " & validFromTxt & " to " & validToTxt & ")")) &
                If(approvedBy <> "", ", approved by " & approvedBy, "")
        Else
            lblVersionInfo.Text = "Cycle " & cycleNo & " / Revision " & revision & " - " & StatusText(status, approvedBy)
        End If
        txtRemarks.Text = ""
        ' 07-12-2026 MUKESH BHAGAT: HO / Material Dept see what the vendor wrote with this version
        Dim vendorRemarks As String = If(h.Table.Columns.Contains("sf_remarks"), Convert.ToString(h("sf_remarks")).Trim(), "")
        pnlVendorRemarks.Visible = vendorRemarks <> "" AndAlso (IsHoUser() OrElse IsMaterialUser())
        lblVendorRemarks.Text = Server.HtmlEncode(vendorRemarks)

        Dim dtGrid As DataTable = GetGridTable()
        Dim lineSup As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Dim lineSupName As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Try
            For Each ls As DataRow In obj.GetFormulationLineSuppliers(sfId).Rows
                lineSup(Convert.ToString(ls("rawmat_code")).Trim()) = Convert.ToString(ls("supplier_name")).Trim()
                lineSupName(Convert.ToString(ls("rawmat_code")).Trim()) = Convert.ToString(ls("supplier_name"))
            Next
        Catch
        End Try
        dtGrid.Rows.Clear()
        If ds.Tables.Count > 1 Then
            For Each src As DataRow In ds.Tables(1).Rows
                Dim dr As DataRow = dtGrid.NewRow()
                dr("brand_code") = brandCode : dr("brand_name") = Convert.ToString(h("brand_name"))
                dr("vendor_code") = vendorCode : dr("vendor_name") = Convert.ToString(h("vendor_name"))
                dr("product_code") = hdnProductCode.Value : dr("product_name") = hdnProductName.Value
                dr("shade_code") = storedShade : dr("shade_name") = storedShadeName
                Dim rmKey As String = Convert.ToString(src("sfd_rawmat_code")).Trim()
                dr("supplier_code") = If(lineSup.ContainsKey(rmKey), lineSup(rmKey), "") : dr("supplier_name") = If(lineSupName.ContainsKey(rmKey), lineSupName(rmKey), "")
                dr("rawmat_code") = Convert.ToString(src("sfd_rawmat_code")).Trim()
                dr("rawmat_name") = Convert.ToString(src("rawmat_name"))
                dr("ratio") = ParseDecimal(Convert.ToString(src("sfd_ratio"))).ToString("0.##", CultureInfo.InvariantCulture)
                dr("unit") = Convert.ToString(src("sfd_uom"))
                dr("rate") = ParseDecimal(Convert.ToString(src("sfd_price"))).ToString("0.00", CultureInfo.InvariantCulture)
                dr("matrix_id") = "0"
                dr("rev_flag") = If(src.Table.Columns.Contains("sfd_rate_revision_yn"), Convert.ToString(src("sfd_rate_revision_yn")).Trim(), "")
                dtGrid.Rows.Add(dr)
            Next
        End If
        ViewState("MaterialInfo") = Nothing
        If CanSeeInternal() Then LoadMaterialReview(sfId, dtGrid)
        ViewState(GridTableKey) = dtGrid
        BindRawMatGrid()

        InitializePackTables()
        Dim hdr As DataTable = PackHdr()
        Dim dtl As DataTable = PackDtl()
        Dim keyByPchId As New Dictionary(Of Integer, Integer)()
        Dim legacyFrt As New Hashtable()
        If ds.Tables.Count > 2 Then
            For Each r As DataRow In ds.Tables(2).Rows
                Dim key As Integer = NextKey(hdr, "pack_key")
                hdr.Rows.Add(key, ParseInteger(Convert.ToString(r("pch_id"))), Convert.ToString(r("pch_pack_size")).Trim(),
                             ParseDecimal(Convert.ToString(r("pch_processing_fee"))).ToString("0.00", CultureInfo.InvariantCulture),
                             ParseDecimal(Convert.ToString(r("pch_labour_charge"))).ToString("0.00", CultureInfo.InvariantCulture),
                             ParseDecimal(Convert.ToString(r("pch_margin_pct"))).ToString("0.00", CultureInfo.InvariantCulture), "", "",
                             If(r.Table.Columns.Contains("pch_discount_amt"), ParseDecimal(Convert.ToString(r("pch_discount_amt"))).ToString("0.00", CultureInfo.InvariantCulture), "0.00"),
                             "0.00")      ' 17-12-2026 depot freight addendum: no per-pack freight any more (was: pch_freight_amt) - freight is per depot x pack, see LoadDepotSaved
                keyByPchId(ParseInteger(Convert.ToString(r("pch_id")))) = key
                ' Modified by MUKESH BHAGAT 17-Dec-2026: a legacy pack freight (> 0) is not carried on (stored as 0 on the next save) - remembered for the note on the pack
                If r.Table.Columns.Contains("pch_freight_amt") AndAlso ParseDecimal(Convert.ToString(r("pch_freight_amt"))) > 0D Then legacyFrt(Convert.ToString(r("pch_pack_size")).Trim().ToLowerInvariant()) = ParseDecimal(Convert.ToString(r("pch_freight_amt"))).ToString("0.00##", CultureInfo.InvariantCulture)
            Next
        End If
        ViewState("LegacyFrt") = legacyFrt
        If ds.Tables.Count > 3 Then
            For Each r As DataRow In ds.Tables(3).Rows
                Dim pchId As Integer = ParseInteger(Convert.ToString(r("pcd_hdr_id")))
                If Not keyByPchId.ContainsKey(pchId) Then Continue For
                dtl.Rows.Add(NextKey(dtl, "line_key"), keyByPchId(pchId), ParseInteger(Convert.ToString(r("pcd_id"))), Convert.ToString(r("pcd_cost_name")).Trim(),
                             ParseDecimal(Convert.ToString(r("pcd_amount"))).ToString("0.00", CultureInfo.InvariantCulture), ParseInteger(Convert.ToString(r("pcd_srl"))), "",
                             If(r.Table.Columns.Contains("pcd_item_code"), Convert.ToString(r("pcd_item_code")).Trim(), ""),
                             If(r.Table.Columns.Contains("pcd_rate_revision_yn"), Convert.ToString(r("pcd_rate_revision_yn")).Trim(), ""))
            Next
        End If
        ' 04-11-2026 RATE REVISION: HO opened some rates of this formulation - then only those can change (everything else is locked, also checked in the save procedure)
        ViewState("RevMode") = If(dtGrid.Select("rev_flag = 'Y'").Length > 0 OrElse dtl.Select("rev_flag = 'Y'").Length > 0, "Y", Nothing)
        ViewState("RevisionVersion") = If(h.Table.Columns.Contains("sf_rate_revision_yn") AndAlso Convert.ToString(h("sf_rate_revision_yn")).Trim() = "Y", "Y", Nothing)
        If CanSeeInternal() Then LoadMaterialPackReview(sfId, hdr, dtl)
        ViewState(PackHdrKey) = hdr
        ViewState(PackDtlKey) = dtl
        ' 02-11-2026: processing fee and margin % are common to all packs (saved identical on every pack row): show the first pack's values once;
        ' freight is a rate on the formulation
        ' 03-12-2026 MUKESH BHAGAT: processing fee and margin % are per pack again - each pack row carries its own values (bound in rptPack)
        txtComFreight.Text = ParseDecimal(Convert.ToString(If(h.Table.Columns.Contains("sf_freight_rate"), h("sf_freight_rate"), 0))).ToString("0.00", CultureInfo.InvariantCulture)
        ' txtComDiscount.Text = ParseDecimal(Convert.ToString(If(h.Table.Columns.Contains("sf_discount_rate"), h("sf_discount_rate"), 0))).ToString("0.00", CultureInfo.InvariantCulture)
        BindPacks()
        LoadDepotSaved(sfId)      ' 17-12-2026: depots + freight per depot x pack of this version (opc_sku_formulation_depot_freight_get_vr1)

        ' after both sections are bound: banner, HO panel, and who may edit this row
        ApplyApprovalState(status, hoRemarks, releaseNo, isLatest, sfId, activeId, latestId)
        ViewState(SnapshotKey) = BuildSnapshot()
        ViewState("LoadedSnapshotNoSup") = BuildSnapshot(False)
    End Sub

    ''' <summary>Canonical text of everything that is saved - compared against the loaded version to block "no change" submits.
    ''' Must stay in sync with buildSnapshot() in the page script.</summary>
    Private Function BuildSnapshot(Optional ByVal withSupplier As Boolean = True) As String
        Dim sb As New StringBuilder()
        For Each r As DataRow In GetGridTable().Rows
            sb.Append(Convert.ToString(r("rawmat_code")).Trim()).Append("|").Append(ParseDecimal(Convert.ToString(r("ratio"))).ToString("0.00", CultureInfo.InvariantCulture)).Append("|") _
              .Append(ParseDecimal(Convert.ToString(r("rate"))).ToString("0.00", CultureInfo.InvariantCulture)).Append("|").Append(If(withSupplier, Convert.ToString(r("supplier_code")).Trim(), "")).Append(";")
        Next
        sb.Append("L").Append(LossPct().ToString("0.00", CultureInfo.InvariantCulture)).Append("S").Append(ddlSupplier.SelectedValue).Append("F").Append(FreightRate().ToString("0.00", CultureInfo.InvariantCulture)).Append("D").Append(DiscountRate().ToString("0.00", CultureInfo.InvariantCulture)).Append("#")
        For Each h As DataRow In PackRows()      ' Modified by MUKESH BHAGAT 18-Dec-2026: packs with no entry are not in the snapshot (same rule as pfPackEntered in the page script)
            sb.Append(Convert.ToString(h("pack_size")).Trim()).Append("|").Append(ParseDecimal(Convert.ToString(h("processing_fee"))).ToString("0.00", CultureInfo.InvariantCulture)).Append("|") _
              .Append(ParseDecimal(Convert.ToString(h("labour_charge"))).ToString("0.00", CultureInfo.InvariantCulture)).Append("|").Append(If(Vr2(), "0.00", ParseDecimal(Convert.ToString(h("margin_pct"))).ToString("0.00", CultureInfo.InvariantCulture)))
            ' 17-12-2026: margin is not used with FORMULATION_VR2 (always 0.00 here, same as the page script); discount and freight are part of the snapshot
            If Vr2() Then sb.Append("|").Append(ParseDecimal(Convert.ToString(h("discount_amt"))).ToString("0.00", CultureInfo.InvariantCulture)).Append("|").Append(ParseDecimal(Convert.ToString(h("freight_amt"))).ToString("0.00", CultureInfo.InvariantCulture))
            sb.Append("{")
            For Each l As DataRow In PackDtl().Select("pack_key = " & Convert.ToInt32(h("pack_key")), "srl, line_key")
                Dim name As String = Convert.ToString(l("cost_name")).Trim()
                Dim amt As String = Convert.ToString(l("amount")).Trim()
                If name = "" AndAlso amt = "" Then Continue For
                sb.Append(name).Append("|").Append(ParseDecimal(amt).ToString("0.00", CultureInfo.InvariantCulture)).Append(",")
            Next
            sb.Append("};")
        Next
        sb.Append(DepotSnapshot())      ' 17-12-2026: depot x pack freight (same text as pfDepotSnapshot() in the page script; "" when the section is not on the page)
        Return sb.ToString()
    End Function

    Protected Sub btnCancel_Click1(sender As Object, e As EventArgs)
        Response.Redirect("~/FormulationMstrList.aspx")
    End Sub
#End Region

#Region "HO approval + mail"
#Region "Material Department review (Author: MUKESH BHAGAT 22-10-2026)"
    ''' <summary>Material Dept users (Modified-by MUKESH BHAGAT 28-10-2026): whoever holds the "Material Dept Rate Review" form in
    ''' User Form Access (UsrFrmAccssNewMod.aspx), or SYSADMIN - opc_formulation_material_access. No Web.config lists any more.
    ''' HO groups and SYSADMIN may also SEE the internal figures; only Material Dept users enter them. Looked up once per request.</summary>
    Private _isMaterialUser As Nullable(Of Boolean)
    Private Function IsMaterialUser() As Boolean
        If Not _isMaterialUser.HasValue Then
            Try
                _isMaterialUser = New OPC_VendorClass().IsFormulationMaterialUser(Convert.ToString(userInfo.userIDEntity).Trim(), Convert.ToString(userInfo.userGroupCodeEntity).Trim())
            Catch ex As Exception
                _isMaterialUser = False      ' lookup failure never breaks the page; the user simply gets no Material Dept entry
            End Try
        End If
        Return _isMaterialUser.Value
    End Function

    ''' <summary>Link to a formulation for the mails. Always the published VMS address, same as the requisition dispatch mail,
    ''' so a local browse does not put localhost in the message.</summary>
    Private Function FormulationLink(ByVal sfId As Integer) As String
        Dim redirectUrl As String = "Product_Formulation.aspx?id=" & sfId
        'Dim baseUrl As String = "https://bpilweb.bergerindia.com/vms/"
        Dim baseUrl As String = "https://bpilmobileuat.bergerindia.com/vmsdemo/"
        'Dim baseUrl As String = "http://localhost:64930/"
        Return New Uri(New Uri(baseUrl), redirectUrl).ToString()
    End Function

    ''' <summary>Who may see the nearest-site cost and the suggested price: HO and Material Dept. Never a vendor.</summary>
    Private Function CanSeeInternal() As Boolean
        Return IsHoUser() OrElse IsMaterialUser()
    End Function

    ''' <summary>True while the Material Dept user is answering (status PENDING_MATERIAL, latest revision).</summary>
    Private Function MaterialMode() As Boolean
        Return Convert.ToString(ViewState("MaterialMode")) = "Y"
    End Function

    Private Sub HideInternalColumns()
        For Each col As DataControlField In gvVendorRawMat.Columns
            If col.HeaderText = "Nearest site cost" OrElse col.HeaderText = "Suggested price" Then col.Visible = False
        Next
        tdSiteEntry.Visible = False
        tdMatEntry.Visible = False
    End Sub

    ''' <summary>Fills site_cost / mat_price of the grid lines from opc_sku_formulation_review and keeps the Material Dept note for the banner.</summary>
    Private Sub LoadMaterialReview(ByVal sfId As Integer, ByVal grid As DataTable)
        Dim ds As DataSet = If(Vr2(), New OPC_VendorClass().GetMaterialReviewVr2(sfId), New OPC_VendorClass().GetMaterialReview(sfId))
        If ds Is Nothing OrElse ds.Tables.Count < 2 Then Exit Sub
        If ds.Tables(0).Rows.Count > 0 Then
            Dim h As DataRow = ds.Tables(0).Rows(0)
            Dim info As String = ""
            If Not IsDBNull(h("sf_forwarded_on")) Then info &= "Sent to Material Dept by " & Convert.ToString(h("sf_forwarded_by")) & " on " & Convert.ToDateTime(h("sf_forwarded_on")).ToString("dd/MM/yyyy HH:mm") & ". "
            If Not IsDBNull(h("sf_material_on")) Then info &= "Material Dept (" & Convert.ToString(h("sf_material_by")) & ", " & Convert.ToDateTime(h("sf_material_on")).ToString("dd/MM/yyyy HH:mm") & "): " & Convert.ToString(h("sf_material_remarks"))
            ViewState("MaterialInfo") = info.Trim()
            Dim st As String = Convert.ToString(h("sf_status")).Trim().ToUpperInvariant()
            ViewState("MaterialMode") = If(st = "PENDING_MATERIAL" AndAlso IsMaterialUser() AndAlso MaterialAssignedToMe(sfId), "Y", Nothing)
        End If
        For Each r As DataRow In ds.Tables(1).Rows
            Dim code As String = Convert.ToString(r("rawmat_code")).Trim()
            For Each g As DataRow In grid.Rows
                If String.Equals(Convert.ToString(g("rawmat_code")).Trim(), code, StringComparison.OrdinalIgnoreCase) Then
                    g("site_cost") = If(IsDBNull(r("site_cost")), "", Convert.ToDecimal(r("site_cost")).ToString("0.00", CultureInfo.InvariantCulture))
                    g("mat_price") = If(IsDBNull(r("material_price")), "", Convert.ToDecimal(r("material_price")).ToString("0.00", CultureInfo.InvariantCulture))
                End If
            Next
        Next
        LoadFactoryCosts(sfId, grid)
    End Sub

    ''' <summary>RM cost of every raw material at the vendor's linked factory (Vendor Factory Link x LMIS PMAC_COST).
    ''' Shown under "Nearest site cost"; that column is pre-filled with the factory's cost when the Material Dept has not entered one.</summary>
    Private Sub LoadFactoryCosts(ByVal sfId As Integer, ByVal grid As DataTable)
        Dim ds As DataSet = New OPC_VendorClass().GetFormulationFactoryCosts(sfId, CurrentVendor())
        Dim factories As New List(Of String)()
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then
            For Each g As DataRow In grid.Rows
                Dim code As String = Convert.ToString(g("rawmat_code")).Trim()
                Dim vendorPrice As Decimal = ParseDecimal(Convert.ToString(g("rate")))
                Dim lines As New List(Of String)()
                Dim nearest As String = ""
                For Each r As DataRow In ds.Tables(0).Rows
                    If Not String.Equals(Convert.ToString(r("rawmat_code")).Trim(), code, StringComparison.OrdinalIgnoreCase) Then Continue For
                    Dim org As String = ShortOrgName(Convert.ToString(r("org_name")))
                    Dim km As String = ""      ' one factory per vendor, no distance (26-10-2026)
                    Dim tag As String = org & If(Convert.ToString(r("org_city")).Trim() <> "", " (" & Convert.ToString(r("org_city")).Trim() & ")", "")
                    If Not factories.Contains(tag) Then factories.Add(tag)
                    If IsDBNull(r("rm_cost")) Then Continue For      ' that site has no PMAC cost for this material: not listed (26-10-2026)
                    Dim cls As String, costHtml As String
                    If True Then
                        Dim cost As Decimal = Convert.ToDecimal(r("rm_cost"))
                        Dim isNearest As Boolean = (nearest = "")
                        If isNearest Then nearest = cost.ToString("0.00", CultureInfo.InvariantCulture)
                        ' colour = where the vendor's quote stands against this site: green = site cheaper (vendor dearer), red = site dearer
                        Dim diff As String = ""
                        If vendorPrice > 0D AndAlso cost > 0D Then
                            Dim pct As Decimal = Math.Round((vendorPrice - cost) / cost * 100D, 1)
                            cls = If(pct > 0.5D, "is-low", If(pct < -0.5D, "is-high", "is-same"))
                            diff = "<span class='pf-site-diff' title='vendor price vs this site'>" & If(pct > 0D, "+", "") & pct.ToString("0.#") & "%</span>"
                        Else
                            cls = "is-same"
                        End If
                        If isNearest Then cls &= " is-nearest"
                        costHtml = cost.ToString("0.00") & diff
                    End If
                    lines.Add("<div class='pf-site " & cls & "' title='" & Server.HtmlEncode(Convert.ToString(r("org_name")) & If(km <> "", ", " & km, "")) & "'><span class='pf-site-name'>" & Server.HtmlEncode(org) & "</span><span class='pf-site-km'>" & km & "</span><span class='pf-site-cost'>" & costHtml & "</span></div>")
                Next
                ' keep the cell short: 3 sites at most in view, the rest behind "more"
                Dim html As New StringBuilder()
                html.Append("<div class='pf-sites'>")
                For i As Integer = 0 To Math.Min(2, lines.Count - 1)
                    html.Append(lines(i))
                Next
                If lines.Count > 3 Then
                    html.Append("<details><summary>+" & (lines.Count - 3) & " more site(s)</summary>")
                    For i As Integer = 3 To lines.Count - 1
                        html.Append(lines(i))
                    Next
                    html.Append("</details>")
                End If
                html.Append("</div>")
                g("site_info") = If(lines.Count = 0, "", html.ToString())
                If Convert.ToString(g("site_cost")).Trim() = "" AndAlso nearest <> "" Then g("site_cost") = nearest
            Next
        End If
        lblFactories.Text = If(factories.Count = 0, "No factory is linked to this vendor yet (Vendor Factory Link) - the site cost has to be entered by hand.",
                               "Linked factory: " & Server.HtmlEncode(String.Join(", ", factories.ToArray())) & ". Nearest site cost is pre-filled with that factory's RM cost (&#9733;); under it the site shows its cost and how far the vendor's price is above (+) or below (-) it - <span style='color:#1e7e34;font-weight:600;'>green</span> = site cheaper than the vendor, <span style='color:#c62828;font-weight:600;'>red</span> = site costlier; sites with no cost for a material are not listed.")
    End Sub

    Private Sub ShowMaterialInfo(ByVal status As String)
        Dim info As String = Convert.ToString(ViewState("MaterialInfo"))
        pnlMaterialInfo.Visible = CanSeeInternal() AndAlso info <> "" AndAlso Not MaterialMode()
        If pnlMaterialInfo.Visible Then
            lblMaterialInfoTitle.Text = If(status = "PENDING_MATERIAL", "With Material Dept - ", "Material Dept comparison - ")
            lblMaterialInfo.Text = Server.HtmlEncode(info)
        End If
    End Sub

    ''' <summary>"300:Howrah - Mfg" -> "Howrah"; "410:British Hindupur - Mfg" -> "British Hindupur" (the code and the " - Mfg" suffix only add clutter in a narrow cell).</summary>
    Private Shared Function ShortOrgName(ByVal orgName As String) As String
        Dim s As String = Convert.ToString(orgName).Trim()
        If s.Contains(":") Then s = s.Substring(s.IndexOf(":"c) + 1).Trim()
        If s.Contains(" - ") Then s = s.Substring(0, s.IndexOf(" - ")).Trim()
        Return If(s = "", Convert.ToString(orgName).Trim(), s)
    End Function

    Private Function HasSuggestedPrices() As Boolean
        For Each r As DataRow In GetGridTable().Rows
            If ParseDecimal(Convert.ToString(r("mat_price"))) > 0D Then Return True
        Next
        For Each h As DataRow In PackHdr().Rows
            If ParseDecimal(Convert.ToString(h("md_processing"))) > 0D OrElse ParseDecimal(Convert.ToString(h("md_margin"))) > 0D Then Return True
        Next
        For Each l As DataRow In PackDtl().Rows
            If ParseDecimal(Convert.ToString(l("md_amount"))) > 0D Then Return True
        Next
        Return False
    End Function

    ''' <summary>Internal "Suggested" column of the pack tables is rendered for HO / Material Dept only (data-bound Visible in the markup).</summary>
    Protected ReadOnly Property ShowInternal() As Boolean
        Get
            Return CanSeeInternal()
        End Get
    End Property

    ''' <summary>Material Dept packaging suggestions of this version (result sets 3 and 4 of opc_sku_formulation_review_get) into the pack tables.</summary>
    Private Sub LoadMaterialPackReview(ByVal sfId As Integer, ByVal hdr As DataTable, ByVal dtl As DataTable)
        Dim ds As DataSet = If(Vr2(), New OPC_VendorClass().GetMaterialReviewVr2(sfId), New OPC_VendorClass().GetMaterialReview(sfId))
        If ds Is Nothing OrElse ds.Tables.Count < 4 Then Exit Sub
        For Each r As DataRow In ds.Tables(2).Rows
            For Each h As DataRow In hdr.Select("pch_id = " & ParseInteger(Convert.ToString(r("pch_id"))))
                h("md_processing") = If(IsDBNull(r("processing_fee")), "", Convert.ToDecimal(r("processing_fee")).ToString("0.00", CultureInfo.InvariantCulture))
                h("md_margin") = If(IsDBNull(r("margin_pct")), "", Convert.ToDecimal(r("margin_pct")).ToString("0.##", CultureInfo.InvariantCulture))
            Next
        Next
        For Each r As DataRow In ds.Tables(3).Rows
            For Each l As DataRow In dtl.Select("pcd_id = " & ParseInteger(Convert.ToString(r("pcd_id"))))
                l("md_amount") = If(IsDBNull(r("amount")), "", Convert.ToDecimal(r("amount")).ToString("0.00", CultureInfo.InvariantCulture))
            Next
        Next
    End Sub

    ''' <summary>04-12-2026 MUKESH BHAGAT: the people HO can send a formulation to (holders of the Material Dept Rate Review form). Filled on the first load only.</summary>
    Private Sub LoadMaterialPeople()
        ddlMaterialPerson.Items.Clear()
        ddlMaterialPerson.Items.Add(New ListItem("-- Select person --", ""))
        If Not IsHoUser() Then Exit Sub
        Try
            For Each r As DataRow In New OPC_VendorClass().GetFormulationMaterialUsers().Rows
                Dim nm As String = Convert.ToString(r("user_name")).Trim()
                Dim uid As String = Convert.ToString(r("user_id")).Trim()
                Dim mail As String = Convert.ToString(r("mail")).Trim()
                ddlMaterialPerson.Items.Add(New ListItem(If(nm = "", uid, nm & " (" & uid & ")") & If(mail = "", " - no e-mail on file", ""), uid))
            Next
            If ddlMaterialPerson.Items.Count > 2 Then ddlMaterialPerson.Items.Add(New ListItem("All Material Dept users", "ALL"))
        Catch ex As Exception
        End Try
    End Sub

    ''' <summary>"Sent to X by Y on date" for the latest send (and the earlier sends when history = True).</summary>
    Private Function MaterialSentText(ByVal sfId As Integer, ByVal history As Boolean) As String
        Try
            Dim ds As DataSet = New OPC_VendorClass().GetFormulationMaterialAssigned(sfId)
            If ds Is Nothing OrElse ds.Tables.Count < 2 OrElse ds.Tables(0).Rows.Count = 0 Then Return ""
            Dim r As DataRow = ds.Tables(0).Rows(0)
            Dim s As String = "Sent to " & Convert.ToString(r("to_name")).Trim() & " by " & Convert.ToString(r("sent_by")).Trim() & " on " & Convert.ToDateTime(r("sent_on")).ToString("dd/MM/yyyy HH:mm") & "."
            If history AndAlso ds.Tables(1).Rows.Count > 1 Then s &= " Sent " & ds.Tables(1).Rows.Count & " times so far."
            Return s
        Catch ex As Exception
            Return ""
        End Try
    End Function

    ''' <summary>True when the formulation was sent to this Material Dept user (or to everyone). SYSADMIN always may.</summary>
    Private Function MaterialAssignedToMe(ByVal sfId As Integer) As Boolean
        If Convert.ToString(userInfo.userGroupCodeEntity).Trim() = "SYSADMIN" Then Return True
        Try
            Dim ds As DataSet = New OPC_VendorClass().GetFormulationMaterialAssigned(sfId)
            If ds Is Nothing OrElse ds.Tables.Count = 0 OrElse ds.Tables(0).Rows.Count = 0 Then Return True          ' sent before the person choice existed: any Material Dept user
            Dim to_user As String = Convert.ToString(ds.Tables(0).Rows(0)("to_user_id")).Trim()
            Return String.Equals(to_user, "ALL", StringComparison.OrdinalIgnoreCase) OrElse String.Equals(to_user, Convert.ToString(userInfo.userIDEntity).Trim(), StringComparison.OrdinalIgnoreCase)
        Catch ex As Exception
            Return True
        End Try
    End Function

    ''' <summary>HO: PENDING / PENDING_MATERIAL -> PENDING_MATERIAL, to the chosen person (can be repeated while there is no reply).</summary>
    Protected Sub btnForwardConfirm_Click(sender As Object, e As EventArgs)
        Dim sfId As Integer = ParseInteger(hdnId.Value)
        If sfId <= 0 OrElse Not IsHoUser() Then Exit Sub
        If BlockedByUnsentChanges() Then Exit Sub
        If ddlMaterialPerson.SelectedValue = "" Then
            CapturePackInputs() : BindPacks()
            RmActionPopup.ShowError(Me, "Please select the Material Dept person.") : Exit Sub
        End If
        Dim msg As String = "", toMail As String = "", toName As String = ""
        Dim ok As Boolean
        If Vr2() Then
            ' 17-12-2026 A5: HO ticks the raw materials whose prices the Material Dept must review (at least one)
            Dim items As DataTable = OPC_VendorClass.NewMaterialItemTable()
            For Each gr As GridViewRow In gvVendorRawMat.Rows
                Dim chk As CheckBox = TryCast(gr.FindControl("chkMatSel"), CheckBox)
                Dim hc As HiddenField = TryCast(gr.FindControl("hdnRawMatCode"), HiddenField)
                If chk IsNot Nothing AndAlso hc IsNot Nothing AndAlso chk.Checked AndAlso hc.Value.Trim() <> "" Then items.Rows.Add(hc.Value.Trim())
            Next
            If items.Rows.Count = 0 Then
                CapturePackInputs() : BindPacks()
                RmActionPopup.ShowError(Me, "Tick at least one raw material in the grid (column 'Review by Material Dept') for the Material Dept to review.") : Exit Sub
            End If
            ok = New OPC_VendorClass().ForwardSkuFormulationToVr2(sfId, userInfo.userIDEntity, ddlMaterialPerson.SelectedValue, items, msg, toMail, toName)
        Else
            ok = New OPC_VendorClass().ForwardSkuFormulationTo(sfId, userInfo.userIDEntity, ddlMaterialPerson.SelectedValue, msg, toMail, toName)
        End If
        If ok Then
            Dim note As String = SendMaterialStepMail(sfId, True, toMail, ddlMaterialPerson.SelectedValue)
            RmActionPopup.ShowSuccess(Me, msg & If(note = "", " " & toName & " has been mailed.", " " & note), "Product_Formulation.aspx?id=" & sfId)
        Else
            CapturePackInputs() : BindPacks()
            pnlApproval.Visible = True : RmActionPopup.ShowError(Me, msg)
        End If
    End Sub


    ''' <summary>Material Dept: saves site cost + suggested price per raw material and remarks; PENDING_MATERIAL -> PENDING_HO.</summary>
    Protected Sub btnMaterialSend_Click(sender As Object, e As EventArgs)
        Dim sfId As Integer = ParseInteger(hdnId.Value)
        If sfId <= 0 OrElse Not IsMaterialUser() Then Exit Sub
        CapturePackInputs()
        Dim review As DataTable = OPC_VendorClass.NewMaterialReviewTable()
        For Each r As DataRow In GetGridTable().Rows
            ' 17-12-2026 A5: only the raw materials HO selected are answered (the procedure refuses any other)
            If Vr2() AndAlso MatSelectedText() <> "" AndAlso Not IsMatSelected(Convert.ToString(r("rawmat_code"))) Then Continue For
            Dim site As Decimal = ParseDecimal(Convert.ToString(r("site_cost"))), sug As Decimal = ParseDecimal(Convert.ToString(r("mat_price")))
            review.Rows.Add(Convert.ToString(r("rawmat_code")).Trim(), If(site > 0D, CObj(site), DBNull.Value), If(sug > 0D, CObj(sug), DBNull.Value))
        Next
        Dim msg As String = ""
        Dim packsReview As DataTable = OPC_VendorClass.NewMaterialReviewPackTable()
        For Each h As DataRow In PackHdr().Rows
            Dim pchId As Integer = ParseInteger(Convert.ToString(h("pch_id")))
            Dim mp As Decimal = ParseDecimal(Convert.ToString(h("md_processing"))), mm As Decimal = ParseDecimal(Convert.ToString(h("md_margin")))
            If pchId > 0 AndAlso (mp > 0D OrElse mm > 0D) Then packsReview.Rows.Add(pchId, If(mp > 0D, CObj(mp), DBNull.Value), If(mm > 0D, CObj(mm), DBNull.Value))
        Next
        Dim linesReview As DataTable = OPC_VendorClass.NewMaterialReviewLineTable()
        For Each l As DataRow In PackDtl().Rows
            Dim pcdId As Integer = ParseInteger(Convert.ToString(l("pcd_id")))
            Dim ma As Decimal = ParseDecimal(Convert.ToString(l("md_amount")))
            If pcdId > 0 AndAlso ma > 0D Then linesReview.Rows.Add(pcdId, ma)
        Next
        ' 07-12-2026 MUKESH BHAGAT: the site costs are filled automatically, so they alone are not an answer (same rule as the mail-link page)
        If review.Select("[" & review.Columns(2).ColumnName & "] IS NOT NULL").Length = 0 AndAlso packsReview.Rows.Count = 0 AndAlso linesReview.Rows.Count = 0 AndAlso String.IsNullOrWhiteSpace(txtMaterialRemarks.Text) Then
            BindRawMatGrid() : BindPacks()
            pnlMaterial.Visible = True : RmActionPopup.ShowError(Me, "Enter at least one suggested value, or remarks.")
            Exit Sub
        End If
        Dim ok As Boolean
        If Vr2() Then
            ok = New OPC_VendorClass().SaveMaterialReviewVr2(sfId, review, txtMaterialRemarks.Text, userInfo.userIDEntity, msg)      ' raw materials only, no packaging
        Else
            ok = New OPC_VendorClass().SaveMaterialReview(sfId, review, txtMaterialRemarks.Text, userInfo.userIDEntity, msg, packsReview, linesReview)
        End If
        If ok Then
            Dim note As String = SendMaterialStepMail(sfId, False)
            RmActionPopup.ShowSuccess(Me, msg & If(note = "", " HO has been mailed.", " " & note), "Product_Formulation.aspx?id=" & sfId)
        Else
            BindRawMatGrid() : BindPacks()
            pnlMaterial.Visible = True : RmActionPopup.ShowError(Me, msg)
        End If
    End Sub

    ''' <summary>Mail for the Material Dept step: toMaterial = HO forwarded the revision (recipients opc_sku_formulation_material_email),
    ''' else the Material Dept sent its comparison back (recipients opc_sku_formulation_ho_email). Internal figures are NOT put in the
    ''' mail - only a link; the page shows them to entitled users. Returns "" when sent, else a short note for the popup.</summary>
    Private Function SendMaterialStepMail(ByVal sfId As Integer, ByVal toMaterial As Boolean, Optional ByVal toOverride As String = "", Optional ByVal toUserId As String = "") As String
        Dim who As String = If(toMaterial, "Material Dept", "HO")
        Dim toAddress As String = "", ccAddress As String = "", bccAddress As String = ""
        Try
            Dim dsMail As DataSet = If(toMaterial, New OPC_VendorClass().GetSkuFormulationMaterialEmail(), New OPC_VendorClass().GetSkuFormulationHoEmail())
            If dsMail IsNot Nothing AndAlso dsMail.Tables.Count > 0 AndAlso dsMail.Tables(0).Rows.Count > 0 Then
                toAddress = Convert.ToString(dsMail.Tables(0).Rows(0)("TOAddr")).Trim()
                ccAddress = Convert.ToString(dsMail.Tables(0).Rows(0)("CCAddr")).Trim()
                bccAddress = Convert.ToString(dsMail.Tables(0).Rows(0)("BCCAddr")).Trim()
            End If
        Catch ex As Exception
            Return who & " mail NOT sent - recipient lookup failed."
        End Try
        If toMaterial Then toAddress = toOverride : ccAddress = "" : bccAddress = ""      ' 04-12-2026: only the person HO picked is mailed
        OPC_VendorClass.SplitExtraToCc(toAddress, ccAddress)      ' 09-12-2026: extra mail ids of a user go to CC, one mail only
        If toAddress = "" Then Return who & " mail NOT sent - no address configured" & If(toMaterial, " for the selected person.", ".")
        Try
            Dim link As String = FormulationLink(sfId)
            ' 07-12-2026 MUKESH BHAGAT: the Material Dept gets a one-time link that needs no login (same site as the normal link)
            If toMaterial Then link = New Uri(New Uri(link), "Material_Review_Link.aspx?t=" & MaterialLinkClass.Create(sfId, toUserId, userInfo.userIDEntity)).ToString()
            Dim td As String = "style='border:1px solid #999;padding:4px 8px;'"
            Dim sb As New StringBuilder()
            If toMaterial Then
                sb.Append("<p>Dear Material Department,</p><p>HO has sent a vendor's SKU formulation for rate comparison. Please open the link below (no login needed), compare the raw material prices with the nearest Berger site costs, enter your suggested prices and send it back to HO.</p><p>The link works once, for 7 days. Please do not forward it.</p>")
            Else
                sb.Append("<p>Dear HO team,</p><p>The Material Department has completed the rate comparison for a SKU formulation. Please open it in VMS to approve, reject or revise the rate for the vendor.</p>")
            End If
            sb.Append("<table style='border-collapse:collapse;font-family:Segoe UI,Arial;font-size:13px;'>")
            sb.Append("<tr><td " & td & "><b>Brand</b></td><td " & td & ">" & Server.HtmlEncode(ddlBrand.SelectedItem.Text) & "</td></tr>")
            sb.Append("<tr><td " & td & "><b>Vendor</b></td><td " & td & ">" & Server.HtmlEncode(ddlvendor.SelectedItem.Text) & "</td></tr>")
            sb.Append("<tr><td " & td & "><b>SKU</b></td><td " & td & ">" & Server.HtmlEncode(hdnProductCode.Value & " - " & hdnProductName.Value) & "</td></tr>")
            sb.Append("<tr><td " & td & "><b>Status</b></td><td " & td & ">" & Server.HtmlEncode(lblVersionInfo.Text) & "</td></tr>")
            If Not toMaterial AndAlso txtMaterialRemarks.Text.Trim() <> "" Then sb.Append("<tr><td " & td & "><b>Material Dept remarks</b></td><td " & td & ">" & Server.HtmlEncode(txtMaterialRemarks.Text.Trim()) & "</td></tr>")
            sb.Append("<tr><td " & td & "><b>By</b></td><td " & td & ">" & Server.HtmlEncode(userInfo.userIDEntity) & " on " & DateTime.Now.ToString("dd/MM/yyyy HH:mm") & "</td></tr>")
            sb.Append("</table><br/>")
            ' 17-12-2026 A5: the raw materials HO selected for review - code, name, current rate - and the supplier to call (name + phone)
            If toMaterial AndAlso Vr2() Then
                Dim items As DataTable = New OPC_VendorClass().GetFormulationMaterialItems(sfId)
                If items.Rows.Count > 0 Then
                    sb.Append("<p><b>Raw materials to review (" & items.Rows.Count & ")</b></p>")
                    sb.Append("<table style='border-collapse:collapse;font-family:Segoe UI,Arial;font-size:13px;'>")
                    sb.Append("<tr style='background:#375973;color:#fff;'><th " & td & ">Code</th><th " & td & ">Raw material</th><th " & td & ">Current rate (&#8377; per kg)</th><th " & td & ">Last approved rate</th><th " & td & ">Supplier</th><th " & td & ">Supplier phone</th></tr>")
                    For Each ir As DataRow In items.Rows
                        Dim cur As String = If(IsDBNull(ir("vendor_rate")), "-", Convert.ToDecimal(ir("vendor_rate")).ToString("0.00", CultureInfo.InvariantCulture))
                        Dim lastA As String = If(IsDBNull(ir("last_approved_rate")), "-", Convert.ToDecimal(ir("last_approved_rate")).ToString("0.00", CultureInfo.InvariantCulture))
                        Dim contact As String = Convert.ToString(ir("supplier_contact_person")).Trim()
                        Dim phone As String = Convert.ToString(ir("supplier_mobile")).Trim()
                        sb.Append("<tr><td " & td & ">" & Server.HtmlEncode(Convert.ToString(ir("rawmat_code")).Trim()) & "</td><td " & td & ">" & Server.HtmlEncode(Convert.ToString(ir("rawmat_name")).Trim()) & "</td><td " & td & " align='right'>" & cur & "</td><td " & td & " align='right'>" & lastA &
                                  "</td><td " & td & ">" & Server.HtmlEncode(Convert.ToString(ir("supplier_name")).Trim()) & "</td><td " & td & ">" & If(phone = "", "-", Server.HtmlEncode(phone)) & If(contact <> "", " (" & Server.HtmlEncode(contact) & ")", "") & "</td></tr>")
                    Next
                    sb.Append("</table><p style='font-size:12px;color:#555;'>Packaging prices are not part of this review. Contact the supplier on the phone number above if you need to check a rate.</p><br/>")
                End If
            End If
            sb.Append("<p><a href='" & link & "'>" & If(toMaterial, "Open the rate comparison (no login)", "Open the formulation in VMS") & "</a></p>")
            sb.Append("<h4 style='color:darkred;'>**This is an auto-generated mail. Please do not reply to this mail**</h4>")

            Dim mailEntity As New MailEntity()
            mailEntity.FromAddress = OPC_VendorClass.MailFromName
            mailEntity.ToAddress = toAddress
            mailEntity.CCAddress = ccAddress
            mailEntity.BCCAddress = bccAddress
            mailEntity.MailSubject = If(toMaterial, "SKU formulation - rate comparison requested: ", "SKU formulation - Material Dept comparison ready: ") & hdnProductCode.Value & " - " & ddlvendor.SelectedItem.Text
            mailEntity.MailBody = sb.ToString()
            mailEntity.Sender_App = "VMS"
            mailEntity.Sender_Task = "SkuFormulationMaterialReview"
            Dim rc As Integer = New EmailSMSsender().sendMail(mailEntity)
            If rc = 0 Then Return who & " mail NOT sent - mail service rejected it (to: " & toAddress & ")"
            Return ""
        Catch ex As Exception
            Return who & " mail NOT sent."       ' the status change itself is never undone by a mail failure
        End Try
    End Function

    ''' <summary>HO on PENDING_HO: copies the Material Dept suggested prices into the price column and opens revise mode;
    ''' HO can still change them, then presses "Send revised rate to vendor".</summary>
    Protected Sub btnUseSuggested_Click(sender As Object, e As EventArgs)
        If Not IsHoUser() Then Exit Sub
        ViewState("ReviseMode") = "Y"
        Dim remarks As String = txtHoRemarks.Text
        Binddata(ParseInteger(hdnId.Value))
        Dim grid As DataTable = GetGridTable()
        For Each r As DataRow In grid.Rows
            Dim sug As Decimal = ParseDecimal(Convert.ToString(r("mat_price")))
            If sug > 0D Then r("rate") = sug.ToString("0.00", CultureInfo.InvariantCulture)
        Next
        ViewState(GridTableKey) = grid
        Dim hdrS As DataTable = PackHdr(), dtlS As DataTable = PackDtl()
        For Each h As DataRow In hdrS.Rows
            Dim mp As Decimal = ParseDecimal(Convert.ToString(h("md_processing"))), mm As Decimal = ParseDecimal(Convert.ToString(h("md_margin")))
            If mp > 0D Then h("processing_fee") = mp.ToString("0.00", CultureInfo.InvariantCulture)      ' per pack: Material Dept's suggestion of that pack
            If mm > 0D Then h("margin_pct") = mm.ToString("0.##", CultureInfo.InvariantCulture)
        Next
        For Each l As DataRow In dtlS.Rows
            Dim ma As Decimal = ParseDecimal(Convert.ToString(l("md_amount")))
            If ma > 0D Then l("amount") = ma.ToString("0.00", CultureInfo.InvariantCulture)
        Next
        ViewState(PackHdrKey) = hdrS : ViewState(PackDtlKey) = dtlS
        BindRawMatGrid() : BindPacks()
        txtHoRemarks.Text = If(remarks <> "", remarks, "Rate revised as per Material Department comparison.")
        lblReviseNote.Text = "Suggested prices copied into the Price column and into the packaging (processing fee, margin %, cost lines). Adjust if needed, then press 'Revise rate & send to vendor'."
    End Sub
#End Region

    ''' <summary>HO side = HO groups and SYSADMIN. Everyone else is the vendor side: only they see
    ''' "Submit revised version", "Propose change", "Resubmit" and "Accept revised rate".
    ''' To test the vendor side, log in with the unit (vendor) user.</summary>
    Private Function IsHoUser() As Boolean
        Dim g As String = Convert.ToString(userInfo.userGroupCodeEntity)
        Return g = Constant.UserFormAccess.HO OrElse g = Constant.UserFormAccess.HOMARKETING OrElse g = Constant.UserFormAccess.HOACCOUNTS OrElse g = Constant.UserFormAccess.SYSADMIN
    End Function

    Private Shared Function StatusText(ByVal status As String, ByVal approvedBy As String) As String
        Select Case status
            Case "APPROVED" : Return "APPROVED" & If(approvedBy <> "", " by " & approvedBy, "")
            Case "SCHEDULED" : Return "APPROVED - SCHEDULED (the previous rates stay in force until the effective date)"
            Case "REJECTED" : Return "REJECTED" & If(approvedBy <> "", " by " & approvedBy, "")
            Case "PENDING_VENDOR" : Return "WAITING FOR VENDOR (HO revised the rate)"
            Case "PENDING_MATERIAL" : Return "UNDER REVIEW AT HO (with Material Dept)"
            Case "PENDING_HO" : Return "UNDER REVIEW AT HO (Material Dept replied)"
            Case "SUPERSEDED" : Return "EARLIER OFFER (the rate was changed after this)"
            Case "INACTIVE" : Return "INACTIVE (replaced by a newer release)"
            Case Else : Return "PENDING HO APPROVAL"
        End Select
    End Function

    ''' <summary>Status banner, HO approve/reject panel, and who may edit:
    ''' vendor edits only the newest revision (PENDING / REJECTED) or proposes a change on the active release;
    ''' old releases / superseded revisions are read-only with links to the active release and the latest revision;
    ''' HO (other than SYSADMIN) never edits.</summary>
    ''' <summary>True when HO has opened some rates of this formulation for revision (04-11-2026). Then ONLY those raw material prices / packaging amounts can change.</summary>
    Private Function RevMode() As Boolean
        Return Convert.ToString(ViewState("RevMode")) = "Y"
    End Function

    ''' <summary>True when this version belongs to a rate revision: HO's approval then needs an effective date.</summary>
    Private Function RevisionVersion() As Boolean
        Return Convert.ToString(ViewState("RevisionVersion")) = "Y"
    End Function

    Private Sub ApplyApprovalState(ByVal status As String, ByVal hoRemarks As String, ByVal releaseNo As Integer, ByVal isLatest As Boolean, ByVal sfId As Integer, ByVal activeId As Integer, ByVal latestId As Integer)
        pnlHoRemarks.Visible = hoRemarks <> ""
        If hoRemarks <> "" Then
            lblHoRemarksTitle.Text = If(status = "REJECTED", "HO rejected this revision - ", If(status = "PENDING_VENDOR", "HO revised the rate - ", "HO remarks - "))
            lblHoRemarks.Text = Server.HtmlEncode(hoRemarks)
            pnlHoRemarks.Style("background") = If(status = "REJECTED", "#f8d7da", If(status = "PENDING_VENDOR", "#e8f7fa", "#d4edda"))
            pnlHoRemarks.Style("color") = If(status = "REJECTED", "#721c24", If(status = "PENDING_VENDOR", "#0c5460", "#155724"))
        End If
        Dim reviseMode As Boolean = Convert.ToString(ViewState("ReviseMode")) = "Y"
        ' 27-10-2026: Material Dept users (own group HO-MATERIAL, not an HO group) are HO side too: never vendor editing / vendor buttons
        Dim hoOnly As Boolean = IsHoUser() OrElse IsMaterialUser()            ' HO side (HO groups + SYSADMIN + Material Dept): no vendor editing, no vendor buttons
        Dim inMaterialReview As Boolean = MaterialMode()
        pnlApproval.Visible = IsHoUser() AndAlso (status = "PENDING" OrElse status = "PENDING_HO") AndAlso isLatest
        ' 07-12-2026 MUKESH BHAGAT: HO changes the rates straight away - no separate "Revise rate" step. The submit button only sends the changed rates to the vendor.
        If pnlApproval.Visible Then ViewState("ReviseMode") = "Y" : reviseMode = True
        ' 17-12-2026 A4: HO MAIN's renegotiation is open on this approved release: HO edits the prices and sends them (remarks box, no approve / reject)
        Dim renegoOpenHere As Boolean = RenegoMode() AndAlso IsHoUser() AndAlso status = "APPROVED" AndAlso releaseNo > 0 AndAlso isLatest AndAlso HasRenegoAccess()
        If renegoOpenHere Then pnlApproval.Visible = True : ViewState("ReviseMode") = "Y" : reviseMode = True
        ShowRenegoState(status, releaseNo, isLatest, sfId, renegoOpenHere)
        btnForward.Visible = IsHoUser() AndAlso isLatest AndAlso (status = "PENDING" OrElse status = "PENDING_MATERIAL")      ' 04-12-2026: also while it is with Material Dept - re-send / change the person
        btnForward.Text = If(status = "PENDING_MATERIAL", "Re-send to Material Dept", "Send to Material Dept")
        lblMatPickTitle.Text = btnForward.Text
        lblMatPickPrev.Text = If(status = "PENDING_MATERIAL", Server.HtmlEncode(MaterialSentText(sfId, False)), "")
        btnUseSuggested.Visible = pnlApproval.Visible AndAlso status = "PENDING_HO" AndAlso HasSuggestedPrices()
        pnlMaterial.Visible = inMaterialReview
        ShowMaterialInfo(status)
        btnRevise.Visible = False      ' no longer needed: the fields are open, btnSubmit sends the revised rate
        btnApprove.Visible = pnlApproval.Visible AndAlso Not renegoOpenHere
        divEffective.Visible = btnApprove.Visible AndAlso IsHoUser()          ' 04-11-2026: HO gives the effective date when approving; 04-12-2026: also for the first approval (today is pre-filled)
        If divEffective.Visible Then
            txtEffectiveFrom.Attributes("min") = Date.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            If Not RevisionVersion() AndAlso Not IsPostBack AndAlso txtEffectiveFrom.Text.Trim() = "" Then txtEffectiveFrom.Text = Date.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        End If
        btnReject.Visible = pnlApproval.Visible AndAlso Not renegoOpenHere
        lblReviseNote.Text = If(reviseMode, "To revise: change the prices / packaging amounts / processing fee / " & If(Vr2(), "discount / freight", "margin") & ", write the reason in the remarks, then press 'Revise rate & send to vendor'. 'Approve' accepts the vendor's rates unchanged.", "")
        If renegoOpenHere Then lblReviseNote.Text = "Price renegotiation: change the raw material rates / packaging amounts / processing fee / discount / freight, write the negotiated price in the remarks, then press 'Revise rate & send to vendor'. The vendor must accept the revised price inside VMS."
        pnlVendorAccept.Visible = status = "PENDING_VENDOR" AndAlso isLatest AndAlso Not hoOnly
        lblVendorAcceptNote.Text = If(RenegoMode(), "<b>HO MAIN has renegotiated the price.</b> Acceptance is mandatory: press 'Accept revised rate' to accept it inside VMS" & If(Convert.ToString(ViewState("RenegoInfo")) <> "", " (" & Server.HtmlEncode(Convert.ToString(ViewState("RenegoInfo"))) & ")", "") & ", or change the rates above and submit a counter-proposal to HO.", "")
        lblVendorAcceptNote.Visible = lblVendorAcceptNote.Text <> ""
        lblVendorAcceptDefault.Visible = Not lblVendorAcceptNote.Visible
        btnAccept.Visible = pnlVendorAccept.Visible              ' 03-12-2026: the buttons now live in the bottom footer bar, outside these panels
        btnMaterialSend.Visible = pnlMaterial.Visible
        valHoRemarks.Text = ""

        ' navigation links to the other relevant rows of this SKU
        Dim links As New StringBuilder()
        If activeId > 0 AndAlso activeId <> sfId Then links.Append("<a href='Product_Formulation.aspx?id=" & activeId & "'>Open active release</a>&nbsp;&nbsp;")
        If latestId > 0 AndAlso latestId <> sfId Then links.Append("<a href='Product_Formulation.aspx?id=" & latestId & "'>Open latest revision</a>&nbsp;&nbsp;")
        links.Append("<a href='Product_Rate_Approval.aspx?id=" & sfId & "&from=form'><i class='fas fa-history'></i> Negotiation history</a>")      ' from=form: its Back returns here
        litLinks.Text = links.ToString()

        ' who may edit: a read-only row shows the grid/packs but no entry controls
        Dim editable As Boolean
        btnPropose.Visible = False
        If status = "APPROVED" AndAlso releaseNo > 0 Then
            ' active release: read-only, except for the rates HO has opened for revision (04-11-2026). 07-12-2026 MUKESH BHAGAT: those are
            ' editable straight away - no "Propose change" step; submit starts a new negotiation cycle.
            editable = isLatest AndAlso Not hoOnly AndAlso RevMode()
            btnSubmit.Text = "Submit change for HO approval"
            If renegoOpenHere Then editable = True : btnSubmit.Text = "Revise rate & send to vendor"      ' A4: HO edits the renegotiated prices
        ElseIf status = "PENDING" Then
            ' vendor may still replace their own proposal; HO edits only after "Revise rate"
            editable = isLatest AndAlso (reviseMode OrElse Not hoOnly)
            btnSubmit.Text = If(reviseMode, "Revise rate & send to vendor", "Submit revised version")
        ElseIf status = "PENDING_VENDOR" Then
            ' HO's counter-offer: vendor accepts (panel) or edits and counters; HO waits
            editable = isLatest AndAlso Not hoOnly
            btnSubmit.Text = "Submit counter-proposal to HO"
        ElseIf status = "REJECTED" Then
            editable = isLatest AndAlso Not hoOnly
            btnSubmit.Text = "Resubmit for HO approval"
        ElseIf status = "PENDING_MATERIAL" OrElse status = "PENDING_HO" Then
            ' with the Material Dept / back at HO: nobody edits the formulation except HO in revise mode (final price)
            editable = isLatest AndAlso reviseMode AndAlso hoOnly
            btnSubmit.Text = "Revise rate & send to vendor"
        Else
            editable = False                        ' INACTIVE release / SUPERSEDED revision: history only
        End If
        If hoOnly AndAlso Not reviseMode Then editable = False
        SetEditable(editable)
        If Not editable Then
            lblReadOnlyNote.Text = If(status = "INACTIVE" OrElse status = "SUPERSEDED", "This is a historical record and cannot be changed.",
                                   If(Not isLatest, "A newer revision exists - open it to make changes.",
                                   If(status = "SCHEDULED", "Approved: the revised rates start on their effective date. Until then the previous release stays in force.",
                                   If(status = "APPROVED" AndAlso Not RevMode() AndAlso Not hoOnly, "Approved and in force. A rate can be changed only after HO opens it for a rate revision - ask HO from the Formulation Rate Revision menu (Request rate change).",
                                   If(status = "PENDING_VENDOR", "Waiting for the vendor to accept or counter the revised rate.",
                                   If(status = "PENDING_MATERIAL", If(CanSeeInternal(), "With the Material Department for rate comparison. " & MaterialSentText(sfId, True) & If(IsHoUser(), " No reply yet? Use Re-send to Material Dept to send it again, to the same or another person.", ""), "Under review at HO."),
                                   If(status = "PENDING_HO", If(CanSeeInternal(), "Material Department has replied - HO to decide (approve, reject or revise the rate).", "Under review at HO."), "Read-only view.")))))))
        Else
            lblReadOnlyNote.Text = If(status = "APPROVED", "Approved and in force. HO has opened some rates for revision - change only the highlighted rates and press 'Submit change for HO approval'.", "")
        End If
    End Sub

    ''' <summary>07-12-2026 MUKESH BHAGAT: what is in a pack belongs to the vendor. While HO revises (and in a rate revision) pack sizes and
    ''' cost lines cannot be added or removed - HO changes only prices, amounts, processing fee and margin %.</summary>
    Private Function PackStructureLocked() As Boolean
        Return RevMode() OrElse RenegoMode() OrElse (Convert.ToString(ViewState("ReviseMode")) = "Y" AndAlso IsHoUser())          ' 17-12-2026: a price renegotiation changes prices only
    End Function

    Private Sub SetEditable(ByVal editable As Boolean)
        ' 04-11-2026 RATE REVISION: when HO opened some rates, only those can change; supplier, loss %, common charges, packs and lines are locked
        Dim rev As Boolean = RevMode()
        ViewState("DepotEdit") = If(editable AndAlso Not rev, "Y", "N")      ' 17-12-2026: the depot x pack freight grid is editable exactly where the packaging inputs are
        btnSubmit.Visible = editable AndAlso GetGridTable().Rows.Count > 0
        btnAdd.Visible = editable
        Dim packOpen As Boolean = editable AndAlso Not PackStructureLocked()      ' may packs / cost lines be added or removed?
        cblPacks.Enabled = packOpen      ' pack tick list: locked in view, in a rate revision and while HO revises
        pnlPackaging.CssClass = If(packOpen, "", "pf-pack-locked")
        spnPackHowTo.Visible = packOpen : spnPackSaveNote.Visible = packOpen
        txtSearchText.Enabled = editable : txtRatio.Enabled = editable : txtRate.Enabled = editable
        If gvVendorRawMat.FooterRow IsNot Nothing Then
            Dim txtLoss As TextBox = TryCast(gvVendorRawMat.FooterRow.FindControl("txtLossPct"), TextBox)
            If txtLoss IsNot Nothing Then txtLoss.ReadOnly = Not editable OrElse rev
        End If
        btnNewRawMat.Visible = False
        txtRemarks.Enabled = editable
        If rev Then ddlSupplier.Enabled = False : ddlShade.Enabled = False
        ' common charges (02-11-2026): HO / vendor edit them with the formulation; the Material Dept suggestion boxes only while it answers
        txtComFreight.ReadOnly = Not editable OrElse rev      ' processing fee / margin % are per pack (set in the pack loop below)
        ' txtComDiscount.ReadOnly = Not editable OrElse rev      ' discount not needed now
        ' row delete buttons and pack inputs
        Dim gridTbl As DataTable = GetGridTable()
        For Each row As GridViewRow In gvVendorRawMat.Rows
            Dim b As LinkButton = TryCast(row.FindControl("btnDeleteRow"), LinkButton)
            If b IsNot Nothing Then b.Visible = editable AndAlso IsStdMode()
            Dim dRs As TextBox = TryCast(row.FindControl("txtRowSupplier"), TextBox)
            If dRs IsNot Nothing Then dRs.ReadOnly = Not editable OrElse rev
            For Each id As String In New String() {"txtRowRate"}      ' 02-11-2026: txtRowRatio stays read only - the percentage belongs to HO's standard
                Dim t As TextBox = TryCast(row.FindControl(id), TextBox)
                If t Is Nothing Then Continue For
                Dim opened As Boolean = Not rev OrElse (row.RowIndex < gridTbl.Rows.Count AndAlso Convert.ToString(gridTbl.Rows(row.RowIndex)("rev_flag")) = "Y")
                t.ReadOnly = Not editable OrElse Not opened
                If rev AndAlso opened AndAlso editable AndAlso Not t.CssClass.Contains("pf-open") Then t.CssClass &= " pf-open"      ' highlighted: HO opened this rate
            Next
            For Each id As String In New String() {"txtSiteCost", "txtMatPrice"}
                Dim t As TextBox = TryCast(row.FindControl(id), TextBox)
                If t IsNot Nothing Then t.ReadOnly = Not MaterialMode()
            Next
        Next
        For Each item As RepeaterItem In rptPack.Items
            For Each id As String In New String() {"btnAddLine", "txtNewCostName", "txtNewAmount"}
                Dim c As Control = item.FindControl(id)
                If c IsNot Nothing Then c.Visible = packOpen
            Next
            For Each id As String In New String() {"txtPackProc", "txtPackMargin", "txtPackDisc", "txtPackFreight"}
                Dim tp As TextBox = TryCast(item.FindControl(id), TextBox)
                ' Modified by MUKESH BHAGAT 17-Dec-2026: discount / freight are not opened by a rate revision (save_vr2 / vr3 refuse a change) - read only there, same as the depot freight grid
                If tp IsNot Nothing Then tp.ReadOnly = Not editable OrElse (rev AndAlso (id = "txtPackDisc" OrElse id = "txtPackFreight"))
            Next
            For Each id As String In New String() {"txtMdPackProc", "txtMdPackMargin"}
                Dim tm As TextBox = TryCast(item.FindControl(id), TextBox)
                If tm IsNot Nothing Then tm.ReadOnly = Not MaterialMode()
            Next
            Dim rptLines As Repeater = CType(item.FindControl("rptLines"), Repeater)
            For Each li As RepeaterItem In rptLines.Items
                Dim r As Control = li.FindControl("btnRemoveLine")
                If r IsNot Nothing Then r.Visible = packOpen
                For Each id As String In New String() {"txtAmount"}      ' txtCostName stays read-only: the name is picked from the scope items
                    Dim t As TextBox = TryCast(li.FindControl(id), TextBox)
                    If t Is Nothing Then Continue For
                    Dim lineKey As Integer = ParseInteger(CType(li.FindControl("hdnLineKey"), HiddenField).Value)
                    Dim lr() As DataRow = PackDtl().Select("line_key = " & lineKey)
                    Dim opened As Boolean = Not rev OrElse (lr.Length > 0 AndAlso Convert.ToString(lr(0)("rev_flag")) = "Y")
                    t.ReadOnly = Not editable OrElse Not opened
                    If rev AndAlso opened AndAlso editable AndAlso Not t.CssClass.Contains("pf-open") Then t.CssClass &= " pf-open"
                Next
                Dim mdA As TextBox = TryCast(li.FindControl("txtMdAmount"), TextBox)
                If mdA IsNot Nothing Then mdA.ReadOnly = Not MaterialMode()
            Next
        Next
    End Sub

    ''' <summary>Unlocks an active release for editing; the next Submit opens a new negotiation cycle.</summary>
    Protected Sub btnPropose_Click(sender As Object, e As EventArgs)
        ViewState("ProposeMode") = "Y"
        Binddata(ParseInteger(hdnId.Value))
    End Sub

    Protected Sub btnApprove_Click(sender As Object, e As EventArgs)
        Decide("A", "HO")
    End Sub

    Protected Sub btnReject_Click(sender As Object, e As EventArgs)
        Decide("R", "HO")
    End Sub

    ''' <summary>HO: unlock the vendor's pending proposal for editing; the next Submit sends it to the vendor as a counter-offer.</summary>
    Protected Sub btnRevise_Click(sender As Object, e As EventArgs)
        ViewState("ReviseMode") = "Y"
        Dim remarks As String = txtHoRemarks.Text
        Binddata(ParseInteger(hdnId.Value))
        txtHoRemarks.Text = remarks
    End Sub

    ''' <summary>Vendor: accept HO's revised rate -> approved directly (HO proposed it, no second approval).</summary>
    Protected Sub btnAccept_Click(sender As Object, e As EventArgs)
        Decide("A", "VENDOR")
    End Sub

    ''' <summary>07-12-2026 MUKESH BHAGAT: HO's fields are open, so Approve / Send to Material Dept must not run while HO has changed something -
    ''' both work on the SAVED version and the change would be lost without notice.</summary>
    Private Function BlockedByUnsentChanges() As Boolean
        CapturePackInputs()
        Dim loaded As String = Convert.ToString(ViewState(SnapshotKey))
        If loaded = "" OrElse loaded = BuildSnapshot() Then Return False
        BindPacks()
        pnlApproval.Visible = True
        RmActionPopup.ShowError(Me, "You have changed some values. Press 'Revise rate & send to vendor' to send them, or reload the page to undo them first.")
        Return True
    End Function

    Private Sub Decide(ByVal action As String, ByVal role As String)
        Dim sfId As Integer = ParseInteger(hdnId.Value)
        If sfId <= 0 Then Exit Sub
        If role = "HO" AndAlso Not IsHoUser() Then Exit Sub
        If role = "HO" AndAlso action = "A" AndAlso BlockedByUnsentChanges() Then Exit Sub
        If action = "R" AndAlso String.IsNullOrWhiteSpace(txtHoRemarks.Text) Then
            CapturePackInputs() : BindPacks()
            pnlApproval.Visible = True
            RmActionPopup.ShowError(Me, "Please enter the remarks / negotiated price before rejecting.")
            Exit Sub
        End If
        ' 04-11-2026: approving a RATE REVISION needs HO's effective date (today or later); the previous release stays in force until then
        Dim effective As Nullable(Of Date) = Nothing
        If role = "HO" AndAlso action = "A" Then
            Dim d As Date
            If Not Date.TryParseExact(txtEffectiveFrom.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, d) Then
                CapturePackInputs() : BindPacks()
                pnlApproval.Visible = True : divEffective.Visible = True
                valEffective.Text = "Enter the effective date."
                Exit Sub
            End If
            If d < Date.Today Then
                CapturePackInputs() : BindPacks()
                pnlApproval.Visible = True : divEffective.Visible = True
                valEffective.Text = "The effective date cannot be in the past."
                Exit Sub
            End If
            effective = d
        End If
        Dim obj As New OPC_VendorClass()
        Dim okMessage As String = ""
        ' 17-12-2026 A4: approve_vr2 - a vendor accepting HO's renegotiated price goes straight to APPROVED (release max+1 on the effective date)
        Dim err As String = If(Vr2(), obj.ApproveSkuFormulationVr2(sfId, action, If(role = "HO", txtHoRemarks.Text, txtRemarks.Text), userInfo.userIDEntity, role, effective, okMessage),
                                      obj.ApproveSkuFormulation(sfId, action, If(role = "HO", txtHoRemarks.Text, txtRemarks.Text), userInfo.userIDEntity, role, effective, okMessage))
        If err <> "" Then
            CapturePackInputs() : BindPacks()
            If role = "HO" Then pnlApproval.Visible = True
            RmActionPopup.ShowError(Me, err)
            Exit Sub
        End If
        Dim msg As String
        If (RevisionVersion() OrElse effective.HasValue OrElse RenegoMode()) AndAlso okMessage <> "" Then
            msg = okMessage                       ' rate revision: the procedure says what happened (effective date / back to HO)
        ElseIf role = "VENDOR" Then
            msg = "Revised rate accepted - the formulation is approved and now in force."
        ElseIf action = "A" Then
            msg = "Formulation approved."
        Else
            msg = "Formulation rejected. The vendor will see your remarks when they open it."
        End If
        Dim note As String = SendDecisionMail(sfId, action, role, effective, If(role = "HO", txtHoRemarks.Text, txtRemarks.Text))
        msg &= " " & If(note <> "", note, If(role = "HO", "The vendor has been mailed.", "HO has been mailed."))
        RmActionPopup.ShowSuccess(Me, msg, "Product_Formulation.aspx?id=" & sfId)
    End Sub

    ''' <summary>07-12-2026 MUKESH BHAGAT: tells the other side about a decision - the vendor when HO approves or rejects, HO when the vendor accepts.</summary>
    ''' <returns>"" when the mail API accepted the mail, otherwise a short note for the popup (the decision itself is never undone).</returns>
    Private Function SendDecisionMail(ByVal sfId As Integer, ByVal action As String, ByVal role As String, ByVal effective As Nullable(Of Date), ByVal remarks As String) As String
        Dim toVendor As Boolean = (role = "HO")
        Dim who As String = If(toVendor, "Vendor", "HO")
        Try
            Dim obj As New OPC_VendorClass()
            Dim h As DataRow = obj.GetSkuFormulation(sfId).Tables(0).Rows(0)     ' read after the decision: status and vendor as saved
            Dim vendorCode As String = Convert.ToString(h("sf_vendor_code")).Trim()
            Dim product As String = Convert.ToString(h("sf_product_code")).Trim() & " - " & Convert.ToString(h("product_name")).Trim()
            Dim vendorName As String = vendorCode
            Dim item As ListItem = ddlvendor.Items.FindByValue(vendorCode)
            If item IsNot Nothing Then vendorName = item.Text

            Dim dsMail As DataSet = If(toVendor, obj.GetSkuFormulationVendorEmail(vendorCode), obj.GetSkuFormulationHoEmail())
            Dim toAddress As String = "", ccAddress As String = "", bccAddress As String = ""
            If dsMail IsNot Nothing AndAlso dsMail.Tables.Count > 0 AndAlso dsMail.Tables(0).Rows.Count > 0 Then
                toAddress = Convert.ToString(dsMail.Tables(0).Rows(0)("TOAddr")).Trim()
                ccAddress = Convert.ToString(dsMail.Tables(0).Rows(0)("CCAddr")).Trim()
                bccAddress = Convert.ToString(dsMail.Tables(0).Rows(0)("BCCAddr")).Trim()
            End If
            OPC_VendorClass.SplitExtraToCc(toAddress, ccAddress)      ' 09-12-2026: extra mail ids of a user go to CC, one mail only
            If toAddress = "" Then Return who & " mail NOT sent - no TOAddr returned"

            Dim subject As String, intro As String
            If Not toVendor Then
                Dim waiting As Boolean = Convert.ToString(h("sf_status")).Trim().ToUpperInvariant().StartsWith("PENDING")
                subject = "SKU formulation - vendor accepted the revised rate: "
                intro = "Dear HO team,</p><p>The vendor has accepted the revised rate. " & If(waiting, "It now needs your final approval.", "The formulation is approved.")
            ElseIf action = "A" Then
                subject = "SKU formulation approved: "
                intro = "Dear Vendor,</p><p>HO has approved your SKU formulation." & If(effective.HasValue, " The rates are effective from <b>" & effective.Value.ToString("dd/MM/yyyy") & "</b>.", "")
            Else
                subject = "SKU formulation rejected: "
                intro = "Dear Vendor,</p><p>HO has rejected your SKU formulation. Please open it in VMS, check the remarks and submit again."
            End If

            Dim td As String = "style='border:1px solid #999;padding:4px 8px;'"
            Dim sb As New StringBuilder()
            sb.Append("<p>" & intro & "</p><table style='border-collapse:collapse;font-family:Segoe UI,Arial;font-size:13px;'>")
            sb.Append("<tr><td " & td & "><b>Vendor</b></td><td " & td & ">" & Server.HtmlEncode(vendorName) & "</td></tr>")
            sb.Append("<tr><td " & td & "><b>SKU</b></td><td " & td & ">" & Server.HtmlEncode(product) & "</td></tr>")
            sb.Append("<tr><td " & td & "><b>By</b></td><td " & td & ">" & Server.HtmlEncode(userInfo.userIDEntity) & " on " & DateTime.Now.ToString("dd/MM/yyyy HH:mm") & "</td></tr>")
            If Not String.IsNullOrWhiteSpace(remarks) Then sb.Append("<tr><td " & td & "><b>Remarks</b></td><td " & td & ">" & Server.HtmlEncode(remarks.Trim()) & "</td></tr>")
            sb.Append("</table>")
            sb.Append(DepotFreightMailHtml(sfId))      ' 17-12-2026: location-wise freight (depot x pack) with the delivered prices, as saved
            sb.Append("<p><a href='" & FormulationLink(sfId) & "'>Open the formulation</a></p>")
            sb.Append("<h4 style='color:darkred;'>**This is an auto-generated mail. Please do not reply to this mail**</h4>")

            Dim mailEntity As New MailEntity()
            mailEntity.FromAddress = OPC_VendorClass.MailFromName
            mailEntity.ToAddress = toAddress
            mailEntity.CCAddress = ccAddress
            mailEntity.BCCAddress = bccAddress
            mailEntity.MailSubject = subject & Convert.ToString(h("sf_product_code")).Trim() & " - " & vendorName
            mailEntity.MailBody = sb.ToString()
            mailEntity.Sender_App = "VMS"
            mailEntity.Sender_Task = "SkuFormulationApproval"
            Dim mailobj As New EmailSMSsender()
            If mailobj.sendMail(mailEntity) = 0 Then Return who & " mail NOT sent - mail service rejected it (to: " & toAddress & ")"
            Return ""
        Catch ex As Exception
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - log the exception, do not show its text in the popup.
            ErrorLog.Write(ex, "Product_Formulation.SendDecisionMail")
            Return who & " mail NOT sent - the mail could not be sent (error logged)."
        End Try
    End Function

    ''' <summary>Mail to HO after a version is saved: header, raw materials with ratio/price, packs and a link.
    ''' Recipients come from SP [opc_sku_formulation_ho_email] (TOAddr/CCAddr/BCCAddr), the same way as Indent_HO_Email.</summary>
    ''' <returns>"" when the mail API accepted the mail, otherwise a short reason shown in the save popup (the save itself is never undone).</returns>
    Private Function SendNegotiationMail(ByVal sfId As Integer, ByVal cycle As Integer, ByVal revision As Integer, ByVal toVendor As Boolean, ByVal hoRemarks As String, Optional ByVal renego As Boolean = False) As String
        Dim who As String = If(toVendor, "Vendor", "HO")
        Dim toAddress As String = "", ccAddress As String = "", bccAddress As String = ""
        Try
            Dim dsMail As DataSet = If(toVendor, New OPC_VendorClass().GetSkuFormulationVendorEmail(ddlvendor.SelectedValue.Trim()), New OPC_VendorClass().GetSkuFormulationHoEmail())
            If dsMail IsNot Nothing AndAlso dsMail.Tables.Count > 0 AndAlso dsMail.Tables(0).Rows.Count > 0 Then
                toAddress = Convert.ToString(dsMail.Tables(0).Rows(0)("TOAddr")).Trim()
                ccAddress = Convert.ToString(dsMail.Tables(0).Rows(0)("CCAddr")).Trim()
                bccAddress = Convert.ToString(dsMail.Tables(0).Rows(0)("BCCAddr")).Trim()
            End If
        Catch ex As Exception
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - log the exception, do not show its text in the popup.
            ErrorLog.Write(ex, "Product_Formulation.SendNegotiationMail")
            Return who & " mail NOT sent - recipient lookup failed (error logged)."
        End Try
        OPC_VendorClass.SplitExtraToCc(toAddress, ccAddress)      ' 09-12-2026: extra mail ids of a user go to CC, one mail only
            If toAddress = "" Then Return who & " mail NOT sent - no TOAddr returned"
        Try
            Dim sb As New StringBuilder()
            Dim link As String = FormulationLink(sfId)
            Dim td As String = "style='border:1px solid #999;padding:4px 8px;'"
            If toVendor AndAlso renego Then
                ' 17-12-2026 A4: HO MAIN renegotiated an approved price - the vendor must accept it inside VMS
                sb.Append("<p>Dear Vendor,</p><p>HO MAIN has <b>renegotiated the price</b> of your approved SKU formulation. <b>Your acceptance is mandatory</b>: please open it in VMS and press <b>Accept revised rate</b> (or submit a counter-proposal).</p>")
                sb.Append("<p style='color:#0c5460;'><b>HO remarks:</b> " & Server.HtmlEncode(hoRemarks) & "</p>")
                If Convert.ToString(ViewState("RenegoInfo")) <> "" Then sb.Append("<p style='color:#0c5460;'><b>Renegotiation:</b> " & Server.HtmlEncode(Convert.ToString(ViewState("RenegoInfo"))) & "</p>")
            ElseIf toVendor Then
                sb.Append("<p>Dear Vendor,</p><p>HO has reviewed your SKU formulation and revised the rate. Please open it in VMS and either <b>accept</b> the revised rate or submit a counter-proposal.</p>")
                sb.Append("<p style='color:#0c5460;'><b>HO remarks:</b> " & Server.HtmlEncode(hoRemarks) & "</p>")
            Else
                sb.Append("<p>Dear HO team,</p><p>A SKU formulation has been submitted and needs your approval.</p>")
            End If
            sb.Append("<table style='border-collapse:collapse;font-family:Segoe UI,Arial;font-size:13px;'>")
            sb.Append("<tr><td " & td & "><b>Brand</b></td><td " & td & ">" & Server.HtmlEncode(ddlBrand.SelectedItem.Text) & "</td></tr>")
            sb.Append("<tr><td " & td & "><b>Vendor</b></td><td " & td & ">" & Server.HtmlEncode(ddlvendor.SelectedItem.Text) & "</td></tr>")
            If LineSupplierNames() <> "" Then sb.Append("<tr><td " & td & "><b>Supplier(s)</b></td><td " & td & ">" & Server.HtmlEncode(LineSupplierNames()) & "</td></tr>")
            sb.Append("<tr><td " & td & "><b>SKU</b></td><td " & td & ">" & Server.HtmlEncode(hdnProductCode.Value & " - " & hdnProductName.Value) & "</td></tr>")
            sb.Append("<tr><td " & td & "><b>Negotiation</b></td><td " & td & ">Cycle " & cycle & " / Revision " & revision & If(revision > 1, " (resubmission)", " (new)") & "</td></tr>")
            sb.Append("<tr><td " & td & "><b>Submitted by</b></td><td " & td & ">" & Server.HtmlEncode(userInfo.userIDEntity) & " on " & DateTime.Now.ToString("dd/MM/yyyy HH:mm") & "</td></tr>")
            If txtRemarks.Text.Trim() <> "" Then sb.Append("<tr><td " & td & "><b>Vendor remarks</b></td><td " & td & ">" & Server.HtmlEncode(txtRemarks.Text.Trim()) & "</td></tr>")
            sb.Append("</table><br/>")

            sb.Append("<b>Raw materials</b><table style='border-collapse:collapse;font-family:Segoe UI,Arial;font-size:13px;'>")
            sb.Append("<tr style='background:#375973;color:#fff;'><th " & td & ">Raw material</th><th " & td & ">Ratio %</th><th " & td & ">Rate per kg</th><th " & td & ">Cost in 1 kg</th></tr>")
            Dim skuPrice As Decimal = 0D
            For Each r As DataRow In GetGridTable().Rows
                Dim ratio As Decimal = ParseDecimal(Convert.ToString(r("ratio"))), price As Decimal = ParseDecimal(Convert.ToString(r("rate")))
                Dim amt As Decimal = Math.Round(ratio * price / 100D, 4) : skuPrice += amt
                sb.Append("<tr><td " & td & ">" & Server.HtmlEncode(Convert.ToString(r("rawmat_name"))) & " (" & Server.HtmlEncode(Convert.ToString(r("rawmat_code"))) & ")</td><td " & td & " align='right'>" & ratio.ToString("0.00") & "</td><td " & td & " align='right'>" & price.ToString("0.00") & "</td><td " & td & " align='right'>" & amt.ToString("0.00") & "</td></tr>")
            Next
            If LossPct() > 0D Then sb.Append("<tr><td " & td & " colspan='3' align='right'>Process loss " & LossPct().ToString("0.##") & " %</td><td " & td & " align='right'>" & Math.Round(skuPrice * LossPct() / 100D, 2).ToString("0.00") & "</td></tr>")
            skuPrice = Math.Round(skuPrice * (1 + LossPct() / 100D), 4)
            sb.Append("<tr><td " & td & " colspan='3' align='right'><b>SKU price per kg</b></td><td " & td & " align='right'><b>" & skuPrice.ToString("0.00") & "</b></td></tr></table><br/>")

            sb.Append("<b>Packaging cost</b><table style='border-collapse:collapse;font-family:Segoe UI,Arial;font-size:13px;'>")
            ' 17-12-2026: with FORMULATION_VR2 the Margin % column is replaced by Discount; Freight is the pack's own Freight Cost. total = base - discount + freight
            sb.Append("<tr style='background:#375973;color:#fff;'><th " & td & ">Pack size</th><th " & td & ">Material lines</th><th " & td & ">Processing per kg (incl. labour)</th>" & If(Vr2(), "<th " & td & ">Discount per kg (deducted)</th>", "<th " & td & ">Margin %</th><th " & td & ">Freight per kg</th>") & "<th " & td & ">Price per kg</th></tr>")
            For Each h As DataRow In PackHdr().Select("", "pack_key")
                Dim key As Integer = Convert.ToInt32(h("pack_key"))
                Dim material As Decimal = 0D
                Dim lines As New List(Of String)()
                For Each l As DataRow In PackDtl().Select("pack_key = " & key, "srl, line_key")
                    Dim name As String = Convert.ToString(l("cost_name")).Trim()
                    If name = "" Then Continue For
                    Dim amt As Decimal = ParseDecimal(Convert.ToString(l("amount")))
                    material += amt
                    lines.Add(Server.HtmlEncode(name) & " " & amt.ToString("0.00"))
                Next
                Dim proc As Decimal = ParseDecimal(Convert.ToString(h("processing_fee"))), lab As Decimal = ParseDecimal(Convert.ToString(h("labour_charge"))), pct As Decimal = ParseDecimal(Convert.ToString(h("margin_pct")))
                Dim weight As Decimal = PackContent(Convert.ToString(h("pack_size")))
                Dim baseAmt As Decimal = skuPrice + If(weight > 0D, (material + lab) / weight, 0D) + proc      ' 07-12-2026: price per kg, processing is per kg
                If Vr2() Then
                    Dim disc As Decimal = Math.Round(ParseDecimal(Convert.ToString(h("discount_amt"))), 4)
                    ' 17-12-2026 depot freight addendum: no per-pack freight (pch_freight_amt = 0); freight is per depot x pack - see the table that follows the packs
                    Dim totalV2 As Decimal = Math.Round(baseAmt - disc, 2)
                    sb.Append("<tr><td " & td & ">" & Server.HtmlEncode(Convert.ToString(h("pack_size"))) & "</td><td " & td & ">" & String.Join(", ", lines.ToArray()) & " (= " & material.ToString("0.00") & ")</td><td " & td & " align='right'>" & proc.ToString("0.00") & "</td><td " & td & " align='right'>" & disc.ToString("0.00") & "</td><td " & td & " align='right'><b>" & totalV2.ToString("0.00") & "</b></td></tr>")
                    Continue For
                End If
                Dim freight As Decimal = Math.Round(FreightRate(), 4)          ' freight rate per kg, added after margin
                Dim total As Decimal = Math.Round(baseAmt + baseAmt * pct / 100D - DiscountRate() + freight, 2)
                sb.Append("<tr><td " & td & ">" & Server.HtmlEncode(Convert.ToString(h("pack_size"))) & "</td><td " & td & ">" & String.Join(", ", lines.ToArray()) & " (= " & material.ToString("0.00") & ")</td><td " & td & " align='right'>" & proc.ToString("0.00") & "</td><td " & td & " align='right'>" & pct.ToString("0.00") & "</td><td " & td & " align='right'>" & freight.ToString("0.00") & "</td><td " & td & " align='right'><b>" & total.ToString("0.00") & "</b></td></tr>")
            Next
            sb.Append("</table><br/>")
            sb.Append(DepotFreightMailHtml(sfId))      ' 17-12-2026: location-wise freight (depot x pack) with the delivered prices
            sb.Append("<p><a href='" & link & "'>" & If(toVendor, "Open the formulation to accept or counter the revised rate", "Open the formulation to approve, reject or revise") & "</a></p>")
            sb.Append("<h4 style='color:darkred;'>**This is an auto-generated mail. Please do not reply to this mail**</h4>")

            Dim mailEntity As New MailEntity()
            mailEntity.FromAddress = OPC_VendorClass.MailFromName
            mailEntity.ToAddress = toAddress
            mailEntity.CCAddress = ccAddress
            mailEntity.BCCAddress = bccAddress
            mailEntity.MailSubject = If(toVendor, If(renego, "SKU formulation - price renegotiation, your acceptance is required: ", "SKU formulation - HO revised the rate: "), "SKU formulation approval required: ") & hdnProductCode.Value & " - " & ddlvendor.SelectedItem.Text & " (cycle " & cycle & " rev " & revision & ")"
            mailEntity.MailBody = sb.ToString()
            mailEntity.Sender_App = "VMS"
            mailEntity.Sender_Task = "SkuFormulationApproval"
            Dim mailobj As New EmailSMSsender()
            Dim rc As Integer = mailobj.sendMail(mailEntity)
            If rc = 0 Then Return who & " mail NOT sent - mail service rejected it (to: " & toAddress & ")"
            Return ""
        Catch ex As Exception
            ' a mail failure must never undo a saved formulation
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - log the exception, do not show its text in the popup.
            ErrorLog.Write(ex, "Product_Formulation.SendNegotiationMail")
            Return who & " mail NOT sent - the mail could not be sent (error logged)."
        End Try
    End Function
#End Region

#Region "section 2 - packaging cost"
    Private Sub InitializePackTables()
        Dim hdr As New DataTable()
        hdr.Columns.Add("pack_key", GetType(Integer))
        hdr.Columns.Add("pch_id", GetType(Integer))
        hdr.Columns.Add("pack_size", GetType(String))
        hdr.Columns.Add("processing_fee", GetType(String))
        hdr.Columns.Add("labour_charge", GetType(String))
        hdr.Columns.Add("margin_pct", GetType(String))
        hdr.Columns.Add("md_processing", GetType(String))     ' Material Dept suggested processing fee (internal)
        hdr.Columns.Add("md_margin", GetType(String))         ' Material Dept suggested margin % (internal)
        hdr.Columns.Add("discount_amt", GetType(String))      ' 17-12-2026: Discount, Rs per kg deducted (FORMULATION_VR2)
        hdr.Columns.Add("freight_amt", GetType(String))       ' 17-12-2026: Freight Cost, Rs per kg added
        ViewState(PackHdrKey) = hdr

        Dim dtl As New DataTable()
        dtl.Columns.Add("line_key", GetType(Integer))
        dtl.Columns.Add("pack_key", GetType(Integer))
        dtl.Columns.Add("pcd_id", GetType(Integer))
        dtl.Columns.Add("cost_name", GetType(String))
        dtl.Columns.Add("amount", GetType(String))
        dtl.Columns.Add("srl", GetType(Integer))
        dtl.Columns.Add("md_amount", GetType(String))         ' Material Dept suggested amount of the cost line (internal)
        dtl.Columns.Add("item_code", GetType(String))         ' 02-11-2026: the vendor's packaging item (opc_raw_material_mstr, type PKG); "" = an old line saved by name only
        dtl.Columns.Add("rev_flag", GetType(String))          ' 04-11-2026: "Y" = HO opened this packaging cost line's amount for revision
        ViewState(PackDtlKey) = dtl
    End Sub

    Private Function PackHdr() As DataTable
        If ViewState(PackHdrKey) Is Nothing Then InitializePackTables()
        Return CType(ViewState(PackHdrKey), DataTable)
    End Function

    Private Function PackDtl() As DataTable
        If ViewState(PackDtlKey) Is Nothing Then InitializePackTables()
        Return CType(ViewState(PackDtlKey), DataTable)
    End Function

    Private Function NextKey(ByVal dt As DataTable, ByVal col As String) As Integer
        Dim max As Integer = 0
        For Each r As DataRow In dt.Rows
            max = Math.Max(max, Convert.ToInt32(r(col)))
        Next
        Return max + 1
    End Function

    ' ---- Modified by MUKESH BHAGAT 18-Dec-2026: every declared pack size opens by default; a pack with no entry is silently skipped on Submit ----
    ''' <summary>True where the "skip a ticked pack with no entry" rule applies: new formulation switch on, vendor packaging entry (not HO standard, not Material Dept) and the pack list is editable
    ''' (cblPacks enabled - not a view, rate revision, renegotiation or HO revise). The page script gets the same answer in PF_SKIP.</summary>
    Protected Function PackSkipActive() As Boolean
        Return Vr2() AndAlso Not IsStdMode() AndAlso Not HidePackaging() AndAlso cblPacks.Enabled AndAlso Not PackStructureLocked()
    End Function

    ''' <summary>A pack is ENTERED when any of these is above 0: a packaging material line amount, processing fee, labour charge, discount, or the freight of any selected depot for that pack.</summary>
    Private Function PackEntered(ByVal h As DataRow) As Boolean
        If ParseDecimal(Convert.ToString(h("processing_fee"))) > 0D OrElse ParseDecimal(Convert.ToString(h("labour_charge"))) > 0D OrElse ParseDecimal(Convert.ToString(h("discount_amt"))) > 0D Then Return True
        For Each l As DataRow In PackDtl().Select("pack_key = " & Convert.ToInt32(h("pack_key")))
            If ParseDecimal(Convert.ToString(l("amount"))) > 0D Then Return True
        Next
        If DepotShown() Then
            Dim st As DepotSel = ReadDepotState()
            Dim ps As String = Convert.ToString(h("pack_size")).Trim()
            For Each c As String In st.Codes
                Dim canon As String = DepotCellCanon(st, c, ps)
                If canon <> "" AndAlso canon <> "?" AndAlso Decimal.Parse(canon, CultureInfo.InvariantCulture) > 0D Then Return True
            Next
        End If
        Return False
    End Function

    ''' <summary>The packs that count for validation, snapshot, the save and the mail: all ticked packs, except (where the skip rule applies) those with no entry. Ordered by pack_key.</summary>
    Private Function PackRows() As List(Of DataRow)
        Dim skip As Boolean = PackSkipActive()
        Dim res As New List(Of DataRow)()
        For Each h As DataRow In PackHdr().Select("", "pack_key")
            If Not skip OrElse PackEntered(h) Then res.Add(h)
        Next
        Return res
    End Function

    ''' <summary>After a successful save: the packs that were skipped (no entry) leave the page - pack, its lines and its tick.</summary>
    Private Sub DropEmptyPacks()
        If Not PackSkipActive() Then Exit Sub
        Dim hdr As DataTable = PackHdr()
        Dim dtl As DataTable = PackDtl()
        For Each h As DataRow In hdr.Select("", "pack_key")
            If PackEntered(h) Then Continue For
            For Each r As DataRow In dtl.Select("pack_key = " & Convert.ToInt32(h("pack_key")))
                dtl.Rows.Remove(r)
            Next
            hdr.Rows.Remove(h)
        Next
        ViewState(PackHdrKey) = hdr
        ViewState(PackDtlKey) = dtl
    End Sub

    ''' <summary>New entry (no saved packs yet) with an editable pack list: every pack size declared for the vendor is opened (ticked) once for the product + shade + vendor.
    ''' Un-ticking one afterwards is respected (done once per key).</summary>
    Private Sub DefaultOpenPacks()
        If Not Vr2() OrElse IsStdMode() OrElse HidePackaging() Then Exit Sub
        If ParseInteger(hdnId.Value) <> 0 OrElse Not cblPacks.Enabled OrElse PackStructureLocked() Then Exit Sub
        If cblPacks.Items.Count = 0 Then Exit Sub
        Dim key As String = CurrentVendor() & "|" & hdnProductCode.Value.Trim() & "|" & ddlShade.SelectedValue
        If Convert.ToString(ViewState("PackDefKey")) = key Then Exit Sub
        ViewState("PackDefKey") = key
        Dim hdr As DataTable = PackHdr()
        For Each li As ListItem In cblPacks.Items
            Dim size As String = li.Value.Trim()
            If hdr.Select("pack_size = '" & size.Replace("'", "''") & "'").Length = 0 Then hdr.Rows.Add(NextKey(hdr, "pack_key"), 0, size, "", "0", "", "", "", "", "")
        Next
        ViewState(PackHdrKey) = hdr
    End Sub

    Protected Function IsPackOpen(ByVal packKey As Object) As Boolean
        Return True      ' 03-12-2026 MUKESH BHAGAT: every ticked pack opens automatically (add, edit and view)
    End Function

    ''' <summary>Text of a pack number for its box: blank when empty / zero (a new pack starts blank).</summary>
    Protected Function NumText(ByVal v As Object, ByVal fmt As String) As String
        Dim d As Decimal = ParseDecimal(Convert.ToString(v))
        Return If(d > 0D, d.ToString(fmt, CultureInfo.InvariantCulture), "")
    End Function

    ''' <summary>Ticks exactly the packs that are in the packaging table (a pack that is saved but no longer in the scope list stays listed, ticked).</summary>
    Private Sub SyncPackTicks()
        Dim have As New List(Of String)
        For Each h As DataRow In PackHdr().Rows
            Dim ps As String = Convert.ToString(h("pack_size")).Trim()
            have.Add(ps.ToLowerInvariant())
            If cblPacks.Items.FindByValue(ps) Is Nothing Then cblPacks.Items.Add(New ListItem(ps, ps))
        Next
        For Each li As ListItem In cblPacks.Items
            li.Selected = have.Contains(li.Value.Trim().ToLowerInvariant())
        Next
        lblPackPickNote.Text = If(cblPacks.Items.Count = 0, If(ShadeRequired() AndAlso ddlShade.SelectedValue = "", "Select the Shade to see its pack sizes.", "No pack size is declared for this product on Vendor Scope."), "")
    End Sub

    Private Sub BindPacks()
        SyncPackTicks()
        BindCostNameList(Nothing)          ' loads the vendor's packaging items once (and sets the "no packaging item yet" note)
        rptPack.DataSource = PackHdr()
        rptPack.DataBind()
    End Sub

    Protected Sub rptPack_ItemDataBound(sender As Object, e As RepeaterItemEventArgs)
        If e.Item.ItemType <> ListItemType.Item AndAlso e.Item.ItemType <> ListItemType.AlternatingItem Then Exit Sub
        Dim packKey As Integer = Convert.ToInt32(DataBinder.Eval(e.Item.DataItem, "pack_key"))
        BindCostNameList(TryCast(e.Item.FindControl("txtNewCostName"), DropDownList))
        Dim rptLines As Repeater = CType(e.Item.FindControl("rptLines"), Repeater)
        Dim lines As DataTable = PackDtl().Clone()
        For Each r As DataRow In PackDtl().Select("pack_key = " & packKey, "srl, line_key")
            lines.ImportRow(r)
        Next
        rptLines.DataSource = lines
        rptLines.DataBind()
    End Sub

    ''' <summary>Copies the inline-edited ratio / price of every grid row, and every textbox of the packaging repeaters,
    ''' back into the ViewState tables before a command is handled.</summary>
    Private Sub CapturePackInputs()
        If gvVendorRawMat.FooterRow IsNot Nothing Then
            Dim txtLoss As TextBox = TryCast(gvVendorRawMat.FooterRow.FindControl("txtLossPct"), TextBox)
            If txtLoss IsNot Nothing Then hdnLossPct.Value = ParseDecimal(txtLoss.Text).ToString("0.##", CultureInfo.InvariantCulture)
        End If
        Dim grid As DataTable = GetGridTable()
        For i As Integer = 0 To gvVendorRawMat.Rows.Count - 1
            If i >= grid.Rows.Count Then Exit For
            Dim txtRowRatio As TextBox = TryCast(gvVendorRawMat.Rows(i).FindControl("txtRowRatio"), TextBox)
            Dim txtRowRate As TextBox = TryCast(gvVendorRawMat.Rows(i).FindControl("txtRowRate"), TextBox)
            If txtRowRatio IsNot Nothing Then grid.Rows(i)("ratio") = ParseDecimal(txtRowRatio.Text).ToString("0.##", CultureInfo.InvariantCulture)
            If txtRowRate IsNot Nothing Then grid.Rows(i)("rate") = ParseDecimal(txtRowRate.Text).ToString("0.00", CultureInfo.InvariantCulture)
            Dim txtRs As TextBox = TryCast(gvVendorRawMat.Rows(i).FindControl("txtRowSupplier"), TextBox)
            If txtRs IsNot Nothing AndAlso Not txtRs.ReadOnly Then grid.Rows(i)("supplier_code") = txtRs.Text.Trim() : grid.Rows(i)("supplier_name") = txtRs.Text.Trim()
            Dim txtSite As TextBox = TryCast(gvVendorRawMat.Rows(i).FindControl("txtSiteCost"), TextBox)
            Dim txtMat As TextBox = TryCast(gvVendorRawMat.Rows(i).FindControl("txtMatPrice"), TextBox)
            If txtSite IsNot Nothing AndAlso Not txtSite.ReadOnly Then grid.Rows(i)("site_cost") = If(ParseDecimal(txtSite.Text) > 0D, ParseDecimal(txtSite.Text).ToString("0.00", CultureInfo.InvariantCulture), "")
            If txtMat IsNot Nothing AndAlso Not txtMat.ReadOnly Then grid.Rows(i)("mat_price") = If(ParseDecimal(txtMat.Text) > 0D, ParseDecimal(txtMat.Text).ToString("0.00", CultureInfo.InvariantCulture), "")
        Next
        ViewState(GridTableKey) = grid

        Dim hdr As DataTable = PackHdr()
        Dim dtl As DataTable = PackDtl()
        ' 03-12-2026 MUKESH BHAGAT: processing fee, margin % and the Material Dept suggestions are per pack again
        For Each item As RepeaterItem In rptPack.Items
            Dim hk As HiddenField = TryCast(item.FindControl("hdnPackKey"), HiddenField)
            If hk Is Nothing Then Continue For
            Dim hrs() As DataRow = hdr.Select("pack_key = " & ParseInteger(hk.Value))
            If hrs.Length = 0 Then Continue For
            Dim hr As DataRow = hrs(0)
            Dim tProc As TextBox = TryCast(item.FindControl("txtPackProc"), TextBox), tMar As TextBox = TryCast(item.FindControl("txtPackMargin"), TextBox)
            If tProc IsNot Nothing Then hr("processing_fee") = tProc.Text.Trim()
            hr("labour_charge") = "0"      ' labour is part of the processing fee since 19-Oct-2026 (no separate input)
            If Vr2() Then
                ' 17-12-2026: no margin; per-pack discount (deducted) and freight cost (added), Rs per kg
                Dim tDisc As TextBox = TryCast(item.FindControl("txtPackDisc"), TextBox)
                If tDisc IsNot Nothing Then hr("discount_amt") = tDisc.Text.Trim()
                ' 17-12-2026 depot freight addendum: the per-pack Freight Cost box is gone - freight is per depot x pack (hdnDepotFreight)
                ' Dim tFrt As TextBox = TryCast(item.FindControl("txtPackFreight"), TextBox)
                ' If tFrt IsNot Nothing Then hr("freight_amt") = tFrt.Text.Trim()
                hr("freight_amt") = "0.00"
            ElseIf tMar IsNot Nothing Then
                hr("margin_pct") = tMar.Text.Trim()
            End If
            Dim mP As TextBox = TryCast(item.FindControl("txtMdPackProc"), TextBox), mM As TextBox = TryCast(item.FindControl("txtMdPackMargin"), TextBox)
            If mP IsNot Nothing AndAlso Not mP.ReadOnly Then hr("md_processing") = If(ParseDecimal(mP.Text) > 0D, ParseDecimal(mP.Text).ToString("0.00", CultureInfo.InvariantCulture), "")
            If mM IsNot Nothing AndAlso Not mM.ReadOnly Then hr("md_margin") = If(ParseDecimal(mM.Text) > 0D, ParseDecimal(mM.Text).ToString("0.##", CultureInfo.InvariantCulture), "")
        Next
        For Each item As RepeaterItem In rptPack.Items
            Dim rptLines As Repeater = CType(item.FindControl("rptLines"), Repeater)
            For Each li As RepeaterItem In rptLines.Items
                Dim lineKey As Integer = ParseInteger(CType(li.FindControl("hdnLineKey"), HiddenField).Value)
                Dim d() As DataRow = dtl.Select("line_key = " & lineKey)
                If d.Length > 0 Then
                    d(0)("cost_name") = CType(li.FindControl("txtCostName"), TextBox).Text.Trim()
                    d(0)("amount") = CType(li.FindControl("txtAmount"), TextBox).Text.Trim()
                    Dim mdA As TextBox = TryCast(li.FindControl("txtMdAmount"), TextBox)
                    If mdA IsNot Nothing AndAlso Not mdA.ReadOnly Then d(0)("md_amount") = If(ParseDecimal(mdA.Text) > 0D, ParseDecimal(mdA.Text).ToString("0.00", CultureInfo.InvariantCulture), "")
                End If
            Next
        Next
        ViewState(PackHdrKey) = hdr
        ViewState(PackDtlKey) = dtl
    End Sub

    ''' <summary>03-12-2026 MUKESH BHAGAT: the pack tick list changed - a ticked size gets a (blank) pack, an un-ticked one is removed with its lines.</summary>
    Protected Sub btnSyncPacks_Click(sender As Object, e As EventArgs)
        CapturePackInputs()
        valPack.Text = ""
        If PackStructureLocked() Then BindPacks() : Exit Sub
        Dim hdr As DataTable = PackHdr()
        Dim dtl As DataTable = PackDtl()
        For Each li As ListItem In cblPacks.Items
            Dim size As String = li.Value.Trim()
            Dim existing() As DataRow = hdr.Select("pack_size = '" & size.Replace("'", "''") & "'")
            If li.Selected AndAlso existing.Length = 0 Then
                hdr.Rows.Add(NextKey(hdr, "pack_key"), 0, size, "", "0", "", "", "", "", "")
            ElseIf Not li.Selected AndAlso existing.Length > 0 Then
                Dim pk As Integer = Convert.ToInt32(existing(0)("pack_key"))
                For Each r As DataRow In dtl.Select("pack_key = " & pk)
                    dtl.Rows.Remove(r)
                Next
                hdr.Rows.Remove(existing(0))
            End If
        Next
        ViewState(PackHdrKey) = hdr
        ViewState(PackDtlKey) = dtl
        BindPacks()
    End Sub

    Private Sub AddLine(ByVal packKey As Integer, Optional ByVal costName As String = "", Optional ByVal amount As String = "", Optional ByVal itemCode As String = "")
        Dim dtl As DataTable = PackDtl()
        dtl.Rows.Add(NextKey(dtl, "line_key"), packKey, 0, costName, amount, dtl.Select("pack_key = " & packKey).Length + 1, "", itemCode, "")
        ViewState(PackDtlKey) = dtl
    End Sub

    Protected Sub rptPack_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        CapturePackInputs()
        valPack.Text = ""
        Dim packKey As Integer = ParseInteger(Convert.ToString(e.CommandArgument))
        hdnOpenPack.Value = packKey.ToString()
        If PackStructureLocked() Then BindPacks() : Exit Sub
        Select Case e.CommandName
            Case "AddLine"
                ' values come from the entry line of that pack (like the SKU grid): name + amount required
                Dim item As RepeaterItem = TryCast(CType(source, Control).NamingContainer, RepeaterItem)
                If item Is Nothing Then item = TryCast(CType(e.CommandSource, Control).NamingContainer, RepeaterItem)
                Dim ddlName As DropDownList = If(item Is Nothing, Nothing, TryCast(item.FindControl("txtNewCostName"), DropDownList))
                Dim txtAmt As TextBox = If(item Is Nothing, Nothing, TryCast(item.FindControl("txtNewAmount"), TextBox))
                ' 02-11-2026: the dropdown lists the vendor's own packaging items: value = item code, text = item name (the name is what the line shows)
                Dim itemCode As String = If(ddlName Is Nothing, "", ddlName.SelectedValue.Trim())
                Dim name As String = If(ddlName Is Nothing OrElse ddlName.SelectedItem Is Nothing, "", ddlName.SelectedItem.Text.Trim())
                Dim amtText As String = If(txtAmt Is Nothing, "", txtAmt.Text.Trim())
                If itemCode = "" OrElse name = "" OrElse amtText = "" Then
                    valPack.Text = "Select the packaging item and enter the amount, then press Add."
                Else
                    AddLine(packKey, name, ParseDecimal(amtText).ToString("0.00", CultureInfo.InvariantCulture), itemCode)
                End If
            Case "RemovePack"
                Dim hdr As DataTable = PackHdr()
                For Each r As DataRow In hdr.Select("pack_key = " & packKey)
                    hdr.Rows.Remove(r)
                Next
                Dim dtl As DataTable = PackDtl()
                For Each r As DataRow In dtl.Select("pack_key = " & packKey)
                    dtl.Rows.Remove(r)
                Next
                ViewState(PackHdrKey) = hdr
                ViewState(PackDtlKey) = dtl
                hdnOpenPack.Value = ""
                BindPackList()      ' the removed size is offered again
        End Select
        BindPacks()
    End Sub

    Protected Sub rptLines_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        If e.CommandName <> "RemoveLine" Then Exit Sub
        CapturePackInputs()
        If PackStructureLocked() Then BindPacks() : Exit Sub
        Dim lineKey As Integer = ParseInteger(Convert.ToString(e.CommandArgument))
        Dim dtl As DataTable = PackDtl()
        For Each r As DataRow In dtl.Select("line_key = " & lineKey)
            hdnOpenPack.Value = Convert.ToString(r("pack_key"))
            dtl.Rows.Remove(r)
        Next
        ViewState(PackDtlKey) = dtl
        BindPacks()
    End Sub

    ''' <summary>Server-side check of the packs before submit; "" when valid. Packaging cost is mandatory.</summary>
    Private Function ValidatePacks() As String
        If PackHdr().Rows.Count = 0 Then Return "Packaging cost is required: tick at least one pack size."
        If PackRows().Count = 0 Then Return "Enter the packaging cost of at least one pack size."      ' Modified by MUKESH BHAGAT 18-Dec-2026: every ticked pack is empty
        For Each h As DataRow In PackRows()
            Dim packSize As String = Convert.ToString(h("pack_size"))
            If PackContent(packSize) <= 0D Then Return "Pack size " & packSize & " has no weight / volume, so its price cannot be calculated."
            For Each l As DataRow In PackDtl().Select("pack_key = " & Convert.ToInt32(h("pack_key")))
                Dim name As String = Convert.ToString(l("cost_name")).Trim()
                Dim amtText As String = Convert.ToString(l("amount")).Trim()
                If name = "" AndAlso amtText = "" Then Continue For
                If name = "" OrElse amtText = "" Then Return "Please fill Cost name and Amount for every line of " & packSize & " packaging."
            Next
        Next
        If Vr2() Then
            ' 17-12-2026: discount / freight cost per pack (same rules as opc_sku_formulation_save_vr2): not negative, discount not more than the price before discount
            Dim sku As Decimal = CalculateSkuPrice(GetGridTable(), LossPct())
            For Each h As DataRow In PackRows()
                Dim pk As Integer = Convert.ToInt32(h("pack_key"))
                Dim ps As String = Convert.ToString(h("pack_size"))
                Dim disc As Decimal = ParseDecimal(Convert.ToString(h("discount_amt"))), frt As Decimal = ParseDecimal(Convert.ToString(h("freight_amt")))
                If disc < 0D Then Return "Discount cannot be negative (" & ps & " packaging)."
                If frt < 0D Then Return "Freight cost cannot be negative (" & ps & " packaging)."
                Dim material As Decimal = 0D
                For Each l As DataRow In PackDtl().Select("pack_key = " & pk)
                    If Convert.ToString(l("cost_name")).Trim() <> "" Then material += ParseDecimal(Convert.ToString(l("amount")))
                Next
                Dim baseAmt As Decimal = sku + material / PackContent(ps) + ParseDecimal(Convert.ToString(h("processing_fee")))
                If Math.Round(disc, 4) > Math.Round(baseAmt, 4) Then Return "Discount is more than the price (" & ps & " packaging)."
            Next
            Return ""
        End If
        For Each h As DataRow In PackRows()
            Dim marginPct As Decimal = ParseDecimal(Convert.ToString(h("margin_pct")))
            If marginPct < 0D OrElse marginPct > 100D Then Return "Margin % must be between 0 and 100 (" & Convert.ToString(h("pack_size")) & " packaging)."
        Next
        Return ""
    End Function
#End Region

#Region "supplier scope (Author: MUKESH BHAGAT, 14-Oct-2026)"
    ''' <summary>Shade dropdown for the chosen product, limited to what the vendor declared on Vendor Scope (a scope with no shade rows = all shades of the product).
    ''' The cost-name dropdown of every pack is filled in rptPack_ItemDataBound (BindCostNameList).</summary>
    Private Sub BindScopeLookups()
        Dim prd As String = hdnProductCode.Value.Trim()
        Dim keepShade As String = ddlShade.SelectedValue
        ddlShade.Items.Clear()
        ddlShade.Items.Add(New ListItem(Constant.Common.Selec, ""))
        ViewState("HasShades") = "N"
        cblPacks.Items.Clear()
        If prd = "" Then Exit Sub

        Dim obj As New OPC_VendorClass()
        ' HO standard entry: every shade of the product (no vendor scope); vendor: the shades declared on Vendor Scope
        Dim dsS As DataSet = If(IsStdMode(), obj.GetStdShades(prd), obj.GetScopeFormulationShades(CurrentVendor(), prd))
        If dsS IsNot Nothing AndAlso dsS.Tables.Count > 0 Then
            For Each r As DataRow In dsS.Tables(0).Rows
                Dim code As String = Convert.ToString(r("shade_code")).Trim()
                ddlShade.Items.Add(New ListItem(code & " - " & Convert.ToString(r("shade_desc")).Trim(), code))
            Next
        End If
        If ddlShade.Items.FindByValue(keepShade) IsNot Nothing Then ddlShade.SelectedValue = keepShade
        ' a shade is mandatory (one only); when the product has a single shade it is selected automatically
        If ddlShade.SelectedValue = "" AndAlso ddlShade.Items.Count = 2 Then ddlShade.SelectedIndex = 1
        ' many products have no shade at all: then no shade is needed (and the pack list is not filtered by shade)
        If ddlShade.Items.Count = 1 Then ddlShade.Items(0).Text = "(no shade)"
        ViewState("HasShades") = If(ddlShade.Items.Count > 1, "Y", "N")

        If IsStdMode() Then Exit Sub          ' the standard has no packaging
        BindPackList()
    End Sub

    ''' <summary>Pack-size dropdown = the packs that exist for the chosen product and shade (a product with shades: empty until one shade is chosen; a product without shades: all its packs).</summary>
    Private Sub BindPackList()
        Dim prd As String = hdnProductCode.Value.Trim()
        cblPacks.Items.Clear()
        If prd = "" Then SyncPackTicks() : Exit Sub
        If ShadeRequired() AndAlso ddlShade.SelectedValue = "" Then SyncPackTicks() : Exit Sub      ' a product with shades: packs depend on the product and ONE shade
        Dim dsP As DataSet = New OPC_VendorClass().GetScopeFormulationPacks(CurrentVendor(), prd, ddlShade.SelectedValue)
        If dsP IsNot Nothing AndAlso dsP.Tables.Count > 0 Then
            For Each r As DataRow In dsP.Tables(0).Rows
                Dim desc As String = Convert.ToString(r("pack_desc")).Trim()
                If cblPacks.Items.FindByValue(desc) Is Nothing Then cblPacks.Items.Add(New ListItem(desc, desc))
            Next
        End If
        DefaultOpenPacks()      ' Modified by MUKESH BHAGAT 18-Dec-2026: every declared pack size is opened by default (new entry)
        SyncPackTicks()
    End Sub

    Private scopeItems As DataTable
    ''' <summary>Fills the cost-name dropdown of one pack with the packaging (PKG) items (all of them until the pack -> item master exists).</summary>
    Private Sub BindCostNameList(ByVal ddl As DropDownList)
        If scopeItems Is Nothing Then
            scopeItems = New DataTable()
            scopeItems.Columns.Add("item_code", GetType(String))
            scopeItems.Columns.Add("item_name", GetType(String))
            ' 02-11-2026: only the packaging items THIS vendor created (Raw Material List, type Packaging) - the Berger PKG list is no longer offered here
            Dim vendor As String = CurrentVendor()
            If vendor <> "" Then
                Dim ds As DataSet = New OPC_VendorClass().GetVendorPkgItems(vendor)
                If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then
                    For Each r As DataRow In ds.Tables(0).Rows
                        scopeItems.Rows.Add(Convert.ToString(r("item_code")).Trim(), Convert.ToString(r("item_name")).Trim())
                    Next
                End If
            End If
            lblPkgNote.Text = If(vendor <> "" AndAlso scopeItems.Rows.Count = 0, "No packaging item has been created for this vendor yet. The vendor creates them on Raw Material List (Add, Type = Packaging); they then appear in this list.", "")
        End If
        If ddl Is Nothing Then Exit Sub
        ddl.Items.Clear()
        ddl.Items.Add(New ListItem(Constant.Common.Selec, ""))
        For Each r As DataRow In scopeItems.Rows
            ddl.Items.Add(New ListItem(Convert.ToString(r("item_name")), Convert.ToString(r("item_code"))))
        Next
    End Sub

    ''' <summary>A vendor (UNIT) login never sees the Vendor column: the grid column and the entry cell are removed server-side
    ''' (hiding them with CSS leaves a gap in the fixed-layout table). Called on every load so it survives postbacks.</summary>
    Private Sub HideVendorColumn()
        divFxVendor.Visible = False          ' 02-11-2026: the vendor is a field of the fixed data block now (the grid has no Vendor column any more)
    End Sub

    ''' <summary>The vendor the formulation is for: a vendor (UNIT) login = its own unit, HO / SYSADMIN = the vendor picked on the page.</summary>
    Private Function CurrentVendor() As String
        If userInfo.userGroupCodeEntity = Constant.UserFormAccess.UNIT Then Return Convert.ToString(userInfo.userBranchEntity).Trim()
        Return ddlvendor.SelectedValue.Trim()
    End Function

    ''' <summary>Context key of the product autocomplete: "vendor|brandId". The browser rebuilds the same key when either dropdown changes (30-10-2026).</summary>
    Private Function ProductSearchContext() As String
        Return If(IsStdMode(), "STD", CurrentVendor()) & "|" & ddlBrand.SelectedValue.Trim()
    End Function

    ''' <summary>HO changed the vendor: product, shade and packs must be picked again from that vendor's scope.</summary>
    Protected Sub ddlvendor_SelectedIndexChanged(sender As Object, e As EventArgs)
        CapturePackInputs()
        txtProductSearch.Text = ""
        hdnProductCode.Value = ""
        hdnProductName.Value = ""
        hdnSkucode.Value = ""
        aceProductSearch.ContextKey = ProductSearchContext()
        aceRawMaterialSearch.ContextKey = CurrentVendor()
        BindScopeLookups()
        BindPacks()
        ReloadStandardRows()
    End Sub

    ''' <summary>A shade must be chosen only when the product has shades (many products have none).</summary>
    Private Function ShadeRequired() As Boolean
        Return Convert.ToString(ViewState("HasShades")) = "Y"
    End Function

    ''' <summary>Shade changed: the pack sizes depend on product + shade, so the pack list is rebuilt.</summary>
    Protected Sub ddlShade_SelectedIndexChanged(sender As Object, e As EventArgs)
        CapturePackInputs()
        If Not IsStdMode() Then BindPackList()
        BindPacks()
        ReloadStandardRows()          ' 02-11-2026: the shade completes the key of the HO standard
    End Sub

    ''' <summary>Raised from the client right after a product is picked: reload shade and pack lists, and the HO standard of the product.</summary>
    Protected Sub btnProductPicked_Click(sender As Object, e As EventArgs)
        CapturePackInputs()
        BindScopeLookups()
        BindPacks()
        ReloadStandardRows()
    End Sub
#End Region

#Region "formulation A1-A6 additions - Author: MUKESH BHAGAT 17-12-2026"
    ' ---- A1 / A2: vendor-specific standard formulation (HO standard mode) ----
    ''' <summary>The vendor HO picked in the "Vendor-specific" selector of the standard entry ("" = the main formulation).</summary>
    Private Function StdVendor() As String
        Return ""          ' 21-12-2026: the single-vendor picker is gone - HO ticks vendors (cblStdVendors); kept as "" so the old single-vendor paths stay dormant
    End Function

    Private Sub StdVendorListLoad()
        If Not IsHoUser() Then Exit Sub
        MarkStdVendors()
    End Sub

    ''' <summary>Rebuilds the vendor selector from the vendor dropdown; vendors that already have their own copy of the picked brand / product / shade are marked.</summary>
    Private Sub MarkStdVendors()
        Dim sel As String = ddlStdVendor.SelectedValue
        Dim own As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        If StdKeyReady() Then
            Try
                For Each r As DataRow In New OPC_VendorClass().GetStdFormulationVendorList(ddlBrand.SelectedValue.Trim(), hdnProductCode.Value.Trim(), CurrentShade()).Rows
                    own.Add(Convert.ToString(r("vendor_code")).Trim())
                Next
            Catch
            End Try
        End If
        ddlStdVendor.Items.Clear()
        ddlStdVendor.Items.Add(New ListItem("-- Main formulation (all vendors) --", ""))
        For Each it As ListItem In ddlvendor.Items
            If it.Value <> "" Then ddlStdVendor.Items.Add(New ListItem(it.Text & If(own.Contains(it.Value.Trim()), "  [own formulation]", ""), it.Value))
        Next
        If ddlStdVendor.Items.FindByValue(sel) IsNot Nothing Then ddlStdVendor.SelectedValue = sel
        ' 18-12-2026: "Copy formulation from" = the main formulation and every OTHER vendor that has its own formulation of this brand / product / shade
        Dim fromSel As String = ddlStdCopyFrom.SelectedValue
        ddlStdCopyFrom.Items.Clear()
        If StdKeyReady() AndAlso MainFormulationExists() Then ddlStdCopyFrom.Items.Add(New ListItem("-- Existing standard (main) formulation --", ""))          ' only when there is one (old data); a new product has none
        If ddlStdCopyFrom.Items.Count = 0 Then ddlStdCopyFrom.Items.Add(New ListItem("-- Pick a formulation to copy --", "#NONE"))
        Dim target As String = ddlStdVendor.SelectedValue.Trim()
        For Each it As ListItem In ddlvendor.Items
            If it.Value <> "" AndAlso own.Contains(it.Value.Trim()) AndAlso Not String.Equals(it.Value.Trim(), target, StringComparison.OrdinalIgnoreCase) Then ddlStdCopyFrom.Items.Add(New ListItem(it.Text, it.Value.Trim()))
        Next
        If ddlStdCopyFrom.Items.FindByValue(fromSel) IsNot Nothing Then ddlStdCopyFrom.SelectedValue = fromSel
        ' 21-12-2026: "Give this formulation to more vendors" - every vendor except the one picked above (that one is always included); ticks are kept
        Dim ticked As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each li As ListItem In cblStdVendors.Items
            If li.Selected Then ticked.Add(li.Value.Trim())
        Next
        Dim tickKey As String = ddlBrand.SelectedValue.Trim() & "|" & hdnProductCode.Value.Trim() & "|" & CurrentShade()
        If Convert.ToString(ViewState("StdTickKey")) <> tickKey Then ticked.Clear()          ' another brand / product / shade: the ticks of the previous one must not carry over
        ViewState("StdTickKey") = tickKey
        cblStdVendors.Items.Clear()
        For Each it As ListItem In ddlvendor.Items
            If it.Value <> "" AndAlso Not String.Equals(it.Value.Trim(), target, StringComparison.OrdinalIgnoreCase) Then
                cblStdVendors.Items.Add(New ListItem(it.Text & If(own.Contains(it.Value.Trim()), "  [own]", ""), it.Value.Trim()) With {.Selected = ticked.Contains(it.Value.Trim())})
            End If
        Next
    End Sub

    Private Function MainFormulationExists() As Boolean
        Try
            Dim ds As DataSet = New OPC_VendorClass().GetStdFormulationVr2(ddlBrand.SelectedValue.Trim(), hdnProductCode.Value.Trim(), CurrentShade(), "")
            Return ds IsNot Nothing AndAlso ds.Tables.Count > 1 AndAlso ds.Tables(0).Rows.Count > 0 AndAlso ds.Tables(1).Rows.Count > 0
        Catch
            Return False
        End Try
    End Function

    ''' <summary>Vendors HO ticked in "Give this formulation to more vendors".</summary>
    Private Function TickedStdVendors() As List(Of String)
        Dim l As New List(Of String)
        If Not IsStdMode() OrElse Not Vr2() Then Return l
        For Each li As ListItem In cblStdVendors.Items
            If li.Selected AndAlso li.Value.Trim() <> "" AndAlso Not l.Contains(li.Value.Trim()) Then l.Add(li.Value.Trim())
        Next
        Return l
    End Function

    ''' <summary>Saves the lines on screen as the own formulation of each vendor in the list (vendor picked above + ticked vendors).
    ''' A vendor without its own copy gets one created from the main formulation first and then changed to the lines; when the lines are the
    ''' same as the main formulation nothing is created (that vendor keeps following main). Returns True when no vendor failed.</summary>
    Private Function SaveStdForManyVendors(vendors As List(Of String), lines As DataTable, ByRef summary As String, ByRef savedCount As Integer) As Boolean
        Dim vc As New OPC_VendorClass()
        Dim brand As String = ddlBrand.SelectedValue.Trim(), prod As String = hdnProductCode.Value.Trim(), shade As String = CurrentShade()
        Dim sb As New StringBuilder()
        Dim allOk As Boolean = True
        Dim nSaved As Integer = 0, nSame As Integer = 0, nFail As Integer = 0
        Dim failLines As New StringBuilder()
        For Each v As String In vendors
            Dim before As Integer = sb.Length
            Dim name As String = Server.HtmlEncode(VendorText(v))
            Try
                Dim existed As Boolean = TargetHasOwnFormulation(v)
                Dim res As OPC_VendorClass.SkuFormulationSaveResult = vc.SaveStdFormulationForVendor(brand, prod, shade, v, lines, userInfo.userIDEntity, True)
                If res.Status = 1 Then
                    nSaved += 1
                    sb.Append("<b>").Append(name).Append("</b>: saved (").Append(If(existed, "new version ", "version ")).Append(res.Version).Append(")<br/>")
                ElseIf res.Status = 2 Then
                    nSame += 1
                    sb.Append("<b>").Append(name).Append("</b>: no change - already has these lines<br/>")
                Else
                    nFail += 1
                    sb.Append("<b>").Append(name).Append("</b>: not saved - ").Append(Server.HtmlEncode(If(res.Message = "", "something went wrong", res.Message))).Append("<br/>") : allOk = False
                End If
            Catch ex As Exception
                nFail += 1
                sb.Append("<b>").Append(name).Append("</b>: not saved - an error occurred<br/>") : allOk = False
            End Try
            If sb.ToString(before, sb.Length - before).Contains("not saved") Then failLines.Append(sb.ToString(before, sb.Length - before))
        Next
        savedCount = nSaved
        If vendors.Count > 10 Then          ' a long list: counts, and the vendors that failed
            summary = "Saved: " & nSaved & " &nbsp; No change: " & nSame & " &nbsp; Not saved: " & nFail & "<br/>" & failLines.ToString()
        Else
            summary = sb.ToString()
        End If
        Return allOk
    End Function

    ''' <summary>Name of a vendor code from the vendor dropdown (the code itself when not found).</summary>
    Private Function VendorText(code As String) As String
        Dim it As ListItem = ddlvendor.Items.FindByValue(code)
        Return If(it Is Nothing, code, it.Text)
    End Function

    ''' <summary>True when the vendor already has its own (active) formulation of the picked brand / product / shade.</summary>
    Private Function TargetHasOwnFormulation(vendorCode As String) As Boolean
        Try
            For Each r As DataRow In New OPC_VendorClass().GetStdFormulationVendorList(ddlBrand.SelectedValue.Trim(), hdnProductCode.Value.Trim(), CurrentShade()).Rows
                If String.Equals(Convert.ToString(r("vendor_code")).Trim(), vendorCode.Trim(), StringComparison.OrdinalIgnoreCase) Then Return True
            Next
        Catch
        End Try
        Return False
    End Function

    ''' <summary>HO loads the formulation of another vendor (or the main one) into the picked vendor; nothing is stored until Save.</summary>
    Protected Sub btnStdCopyFrom_Click(sender As Object, e As EventArgs)
        If Not IsStdMode() OrElse Not Vr2() Then Exit Sub
        CapturePackInputs()
        If Not StdKeyReady() Then
            BindRawMatGrid()
            RmActionPopup.ShowError(Me, "Pick Brand, Product and Shade first.") : Exit Sub
        End If
        If ddlStdCopyFrom.SelectedValue = "#NONE" Then
            BindRawMatGrid()
            RmActionPopup.ShowError(Me, "There is no existing formulation of this product to copy from. Add the raw materials in step 3.") : Exit Sub
        End If
        ReloadStandardRows(ddlStdCopyFrom.SelectedValue.Trim())
    End Sub

    Protected Sub ddlStdVendor_SelectedIndexChanged(sender As Object, e As EventArgs)
        If Not IsStdMode() Then Exit Sub
        CapturePackInputs()
        ReloadStandardRows()
    End Sub

    Protected Sub btnStdVendorCopy_Click(sender As Object, e As EventArgs)
        If Not IsStdMode() OrElse Not Vr2() Then Exit Sub
        CapturePackInputs()
        If Not StdKeyReady() OrElse StdVendor() = "" Then
            BindRawMatGrid()
            RmActionPopup.ShowError(Me, "Pick Brand, Product, Shade and the vendor first.") : Exit Sub
        End If
        ' Modified by MUKESH BHAGAT 18-Dec-2026: nothing is written here any more - the copy is only PREPARED on screen and created when
        ' HO presses "Save vendor formulation" (old: the copy was stored the moment this button was clicked).
        ViewState("StdCopyPending") = StdCopyKey()
        ReloadStandardRows()
        RmActionPopup.ShowSuccess(Me, "The main formulation is loaded for this vendor. Change its raw materials / percentages and press 'Save vendor formulation' - nothing is saved until then.")
    End Sub

    ''' <summary>Brand|product|shade|vendor of the copy that was prepared on screen (not stored yet).</summary>
    Private Function StdCopyKey() As String
        Return ddlBrand.SelectedValue.Trim() & "|" & hdnProductCode.Value.Trim() & "|" & CurrentShade() & "|" & StdVendor()
    End Function

    Private Function StdCopyPending() As Boolean
        Return IsStdMode() AndAlso Vr2() AndAlso StdVendor() <> "" AndAlso Convert.ToString(ViewState("StdVendorSpecific")) <> "Y" AndAlso Convert.ToString(ViewState("StdCopyPending")) = StdCopyKey()
    End Function

    Protected Sub btnStdVendorRemove_Click(sender As Object, e As EventArgs)
        If Not IsStdMode() OrElse Not Vr2() Then Exit Sub
        CapturePackInputs()
        If Not StdKeyReady() OrElse StdVendor() = "" Then
            BindRawMatGrid()
            RmActionPopup.ShowError(Me, "Pick Brand, Product, Shade and the vendor first.") : Exit Sub
        End If
        Dim msg As String = ""
        Dim ok As Boolean = New OPC_VendorClass().RemoveStdFormulationForVendor(ddlBrand.SelectedValue.Trim(), hdnProductCode.Value.Trim(), CurrentShade(), StdVendor(), userInfo.userIDEntity, msg)
        ReloadStandardRows()
        If ok Then RmActionPopup.ShowSuccess(Me, msg) Else RmActionPopup.ShowError(Me, msg)
    End Sub

'     ' ---- A3: location-wise freight (read only) ----
'     ''' <summary>Read-only "Location-wise freight" table: every depot of the vendor with its freight and the delivered price per pack
'     ''' (pack price + that depot's freight). The delivered cells are filled by the page script (pfRecalcDepot) from the live pack totals.</summary>
'     Private Sub RenderDepotFreight()
'         litDepotFreight.Text = ""
'         If Not Vr2() OrElse IsStdMode() OrElse HidePackaging() Then Exit Sub
'         Dim vendor As String = CurrentVendor()
'         If vendor = "" Then Exit Sub
'         Dim dt As DataTable = Nothing
'         Try
'             dt = New OPC_VendorClass().GetVendorDepotFreight(vendor)
'         Catch
'             Exit Sub          ' location freight is information only: a failed lookup never breaks the page
'         End Try
'         Dim inv As CultureInfo = CultureInfo.InvariantCulture
'         Dim sb As New StringBuilder()
'         sb.Append("<details class='pf-depot' open='open'><summary>Location-wise freight <span class='pf-muted'>(read only - set on the vendor's depot freight; delivered price per kg = pack price + the depot's freight)</span></summary>")
'         If dt Is Nothing OrElse dt.Rows.Count = 0 Then
'             sb.Append("<p class='pf-muted' style='margin:6px 0;'>No location-wise freight has been entered for this vendor.</p></details>")
'             litDepotFreight.Text = sb.ToString()
'             Exit Sub
'         End If
'         Dim packs As New List(Of String)()
'         For Each h As DataRow In PackHdr().Select("", "pack_key")
'             Dim ps As String = Convert.ToString(h("pack_size")).Trim()
'             If ps <> "" AndAlso Not packs.Contains(ps) Then packs.Add(ps)
'         Next
'         sb.Append("<div class='pf-table-wrap'><table class='pf-table pf-depot-table'><thead><tr><th>Depot</th><th>State</th><th class='pf-right'>Freight (&#8377; per kg)</th>")
'         For Each ps As String In packs
'             sb.Append("<th class='pf-right'>" & Server.HtmlEncode(ps) & " delivered (&#8377; per kg)</th>")
'         Next
'         sb.Append("</tr></thead><tbody>")
'         For Each r As DataRow In dt.Rows
'             Dim frt As Decimal = Convert.ToDecimal(r("freight_kg_rs"))
'             sb.Append("<tr data-frt='" & frt.ToString("0.####", inv) & "'><td>" & Server.HtmlEncode(Convert.ToString(r("depot_name")).Trim()) & "</td><td>" & Server.HtmlEncode(Convert.ToString(r("state")).Trim()) & "</td><td class='pf-right'>" & frt.ToString("0.00", inv) & "</td>")
'             For Each ps As String In packs
'                 sb.Append("<td class='pf-right'><span class='pf-depcell' data-pack='" & Server.HtmlEncode(ps) & "'>-</span></td>")
'             Next
'             sb.Append("</tr>")
'         Next
'         sb.Append("</tbody></table></div></details>")
'         litDepotFreight.Text = sb.ToString()
'     End Sub

    ' ---- Depot-wise freight INPUT - Author: MUKESH BHAGAT 17-12-2026 (depot freight addendum; replaces the read-only A3 table commented out above) ----
    ' After Shade the vendor picks depots (select2 multi-select, loaded from opc_depot_list_vr1); the page script builds the "Location-wise freight" grid from them:
    ' rows = selected depots, columns = ticked pack sizes, one box per cell (Rs per kg, 0 or more, up to 4 decimals) + the live delivered price.
    ' The hidden field hdnDepotFreight = {"d":["CODE",..],"c":{"CODE|pack lower":"1.2500"}} is the single source of truth: the script writes it, LoadDepotSaved sets it from the
    ' saved rows, it comes back with every postback (typed values survive ticking a pack, adding / removing a depot, shade change ...).
    Private _depotList As DataTable = Nothing
    Private _depotListVendor As String = Nothing
    Private _depotFail As Boolean = False
    Private _depotSaved As DataTable = Nothing
    Private _depotLast As Dictionary(Of String, String) = Nothing
    Private _depotNames As Dictionary(Of String, String) = Nothing

    Private Class DepotSel
        Public Codes As New List(Of String)()
        Public Cells As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    End Class

    ''' <summary>Active depots for the current vendor (opc_depot_list_vr1), once per request. A failing lookup (script F06 not deployed) switches the depot section off.</summary>
    Private Function DepotListTable() As DataTable
        Dim v As String = CurrentVendor()
        If _depotListVendor Is Nothing OrElse _depotListVendor <> v Then
            _depotListVendor = v
            _depotFail = False
            _depotNames = Nothing
            Try
                _depotList = New OPC_VendorClass().GetDepotListVr1(v)
            Catch
                _depotFail = True          ' the section is simply not offered and the save falls back to opc_sku_formulation_save_vr2
                _depotList = Nothing
            End Try
        End If
        Return If(_depotList, New DataTable())
    End Function

    ''' <summary>True when the depot dropdown + Location-wise freight grid are on the page: new formulation switch on, not the HO standard mode, not the Material Dept, a vendor known and the depot list available.</summary>
    Protected Function DepotShown() As Boolean
        If Not Vr2() OrElse IsStdMode() OrElse HidePackaging() Then Return False
        If CurrentVendor() = "" Then Return False
        DepotListTable()
        Return Not _depotFail
    End Function

    ''' <summary>Depot freight is editable exactly where the packaging inputs are (SetEditable stores it); a new formulation is always editable.</summary>
    Private Function DepotEditable() As Boolean
        If RevMode() Then Return False          ' Modified by MUKESH BHAGAT 17-Dec-2026: HO opened rates for a rate revision - depot freight is locked there (the save procedure refuses a change), like the discount
        If ParseInteger(hdnId.Value) = 0 Then Return True
        Return Convert.ToString(ViewState("DepotEdit")) = "Y"
    End Function

    Private Function ReadDepotState() As DepotSel
        Dim s As New DepotSel()
        Dim json As String = hdnDepotFreight.Value
        If String.IsNullOrWhiteSpace(json) Then Return s
        Try
            Dim root As Dictionary(Of String, Object) = TryCast(New System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(json), Dictionary(Of String, Object))
            If root Is Nothing Then Return s
            If root.ContainsKey("d") Then
                Dim arr As System.Collections.IEnumerable = TryCast(root("d"), System.Collections.IEnumerable)
                If arr IsNot Nothing Then
                    For Each o As Object In arr
                        Dim c As String = Convert.ToString(o).Trim()
                        If c <> "" AndAlso Not s.Codes.Contains(c) Then s.Codes.Add(c)
                    Next
                End If
            End If
            If root.ContainsKey("c") Then
                Dim cells As Dictionary(Of String, Object) = TryCast(root("c"), Dictionary(Of String, Object))
                If cells IsNot Nothing Then
                    For Each kv As KeyValuePair(Of String, Object) In cells
                        s.Cells(kv.Key) = If(kv.Value Is Nothing, "", Convert.ToString(kv.Value).Trim())
                    Next
                End If
            End If
        Catch
            s = New DepotSel()
        End Try
        Return s
    End Function

    Private Sub WriteDepotState(ByVal codes As List(Of String), ByVal cells As Dictionary(Of String, String))
        Dim o As New Dictionary(Of String, Object)()
        o("d") = codes
        o("c") = cells
        hdnDepotFreight.Value = New System.Web.Script.Serialization.JavaScriptSerializer().Serialize(o)
    End Sub

    ''' <summary>Canonical text of one cell: "" = empty, "?" = not a number, else 4 decimals (same as pfDepFmt4 in the page script).</summary>
    Private Shared Function DepotCellCanon(ByVal st As DepotSel, ByVal code As String, ByVal pack As String) As String
        Dim t As String = Nothing
        If Not st.Cells.TryGetValue(code & "|" & pack.Trim().ToLowerInvariant(), t) Then t = Nothing      ' TryGetValue leaves Nothing when missing
        If t Is Nothing OrElse t.Trim() = "" Then Return ""
        Dim d As Decimal = 0D
        If Decimal.TryParse(t.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, d) Then Return d.ToString("0.0000", CultureInfo.InvariantCulture)
        Return "?"
    End Function

    ''' <summary>Depots + freight of the snapshot: "Z" then for every selected depot (code order) and ticked pack: code|pack|value; - identical to pfDepotSnapshot() in the page script.</summary>
    Private Function DepotSnapshot() As String
        If Not DepotShown() Then Return ""
        Dim st As DepotSel = ReadDepotState()
        Dim codes As New List(Of String)(st.Codes)
        codes.Sort(StringComparer.Ordinal)
        Dim sb As New StringBuilder("Z")
        For Each c As String In codes
            For Each h As DataRow In PackRows()      ' Modified by MUKESH BHAGAT 18-Dec-2026: skipped (empty) packs are not checked
                Dim ps As String = Convert.ToString(h("pack_size")).Trim()
                sb.Append(c).Append("|").Append(ps).Append("|").Append(DepotCellCanon(st, c, ps)).Append(";")
            Next
        Next
        Return sb.ToString()
    End Function

    ''' <summary>Saved depot freight rows of the opened version (opc_sku_formulation_depot_freight_get_vr1); empty when none / not deployed.</summary>
    Private Function DepotSavedTable() As DataTable
        If _depotSaved Is Nothing Then
            _depotSaved = New DataTable()
            Dim sfId As Integer = ParseInteger(hdnId.Value)
            If sfId > 0 Then
                Try
                    _depotSaved = New OPC_VendorClass().GetFormulationDepotFreightVr1(sfId)
                Catch
                    _depotSaved = New DataTable()
                End Try
            End If
        End If
        Return _depotSaved
    End Function

    ''' <summary>The version's saved depots + freight become the page state (called by Binddata, after the packs are loaded).</summary>
    Private Sub LoadDepotSaved(ByVal sfId As Integer)
        hdnDepotFreight.Value = ""
        _depotSaved = Nothing : _depotLast = Nothing : _depotNames = Nothing
        If Not DepotShown() Then Exit Sub
        Dim codes As New List(Of String)()
        Dim cells As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        For Each r As DataRow In DepotSavedTable().Rows
            If IsDBNull(r("freight_amt")) Then Continue For
            Dim c As String = Convert.ToString(r("depot_code")).Trim()
            If c = "" Then Continue For
            If Not codes.Contains(c) Then codes.Add(c)
            cells(c & "|" & Convert.ToString(r("pack_size")).Trim().ToLowerInvariant()) = Convert.ToDecimal(r("freight_amt")).ToString("0.0000", CultureInfo.InvariantCulture)
        Next
        WriteDepotState(codes, cells)
    End Sub

    ''' <summary>"was" figures: freight per depot x pack of the in-force approved release (key code|pack lower -> 4 decimals).</summary>
    Private Function DepotLastApproved() As Dictionary(Of String, String)
        If _depotLast Is Nothing Then
            _depotLast = New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            Dim sfId As Integer = ParseInteger(hdnId.Value)
            If sfId > 0 Then
                Try
                    For Each r As DataRow In New OPC_VendorClass().GetFormulationDepotFreightLastApprovedVr1(sfId).Rows
                        If IsDBNull(r("freight_amt")) Then Continue For
                        _depotLast(Convert.ToString(r("depot_code")).Trim() & "|" & Convert.ToString(r("pack_size")).Trim().ToLowerInvariant()) = Convert.ToDecimal(r("freight_amt")).ToString("0.0000", CultureInfo.InvariantCulture)
                    Next
                Catch
                    _depotLast.Clear()          ' markers are information only
                End Try
            End If
        End If
        Return _depotLast
    End Function

    ''' <summary>depot code -> "code - name" for the vendor's depot list plus depots already saved on this version (made inactive since, still shown).</summary>
    Private Function DepotNameMap() As Dictionary(Of String, String)
        If _depotNames Is Nothing OrElse _depotListVendor <> CurrentVendor() Then
            DepotListTable()
            _depotNames = New Dictionary(Of String, String)(StringComparer.Ordinal)
            For Each r As DataRow In DepotListTable().Rows
                Dim c As String = Convert.ToString(r("depot_code")).Trim()
                If c <> "" AndAlso Not _depotNames.ContainsKey(c) Then _depotNames(c) = c & " - " & Convert.ToString(r("depot_name")).Trim()
            Next
            For Each r As DataRow In DepotSavedTable().Rows
                Dim c As String = Convert.ToString(r("depot_code")).Trim()
                If c <> "" AndAlso Not _depotNames.ContainsKey(c) Then _depotNames(c) = c & " - " & Convert.ToString(r("depot_name")).Trim()
            Next
        End If
        Return _depotNames
    End Function

    ''' <summary>Server check of the depot freight before a save: every selected depot must be known and have a freight of 0 to 99999.9999 for every ticked pack size. "" = valid.</summary>
    Private Function ValidateDepotFreight() As String
        If Not DepotShown() Then Return ""
        Dim st As DepotSel = ReadDepotState()
        If st.Codes.Count = 0 Then Return ""          ' Modified by MUKESH BHAGAT 17-Dec-2026: freight is optional - no depot = nothing to check (saving with no depot removes the saved depot freight)
        Dim names As Dictionary(Of String, String) = DepotNameMap()
        ' Modified by MUKESH BHAGAT 17-Dec-2026: depots saved on this version that are no longer active / in the depot list are named (from the database, HTML-encoded) so the vendor removes them
        Dim activeCodes As New HashSet(Of String)(StringComparer.Ordinal)
        For Each r As DataRow In DepotListTable().Rows
            activeCodes.Add(Convert.ToString(r("depot_code")).Trim())
        Next
        Dim gone As New List(Of String)()
        For Each r As DataRow In DepotSavedTable().Rows
            Dim sc As String = Convert.ToString(r("depot_code")).Trim()
            If sc <> "" AndAlso Not activeCodes.Contains(sc) AndAlso st.Codes.Contains(sc) AndAlso Not gone.Contains(sc) Then gone.Add(sc)
        Next
        If gone.Count > 0 Then
            Dim nm As New List(Of String)()
            For Each sc As String In gone
                nm.Add(If(names.ContainsKey(sc), names(sc), sc))
            Next
            Return "Saved depot(s) no longer active / not in the depot list: " & Server.HtmlEncode(String.Join(", ", nm.ToArray())) & ". Remove them from the Depots field, then save again."
        End If
        For Each c As String In st.Codes
            ' the posted depot code is never echoed (fixed text); only names read from the database are shown
            If Not names.ContainsKey(c) Then Return "A selected depot is not available for this vendor. Remove it from the Depots list and select the depots again."
            For Each h As DataRow In PackRows()      ' Modified by MUKESH BHAGAT 18-Dec-2026: skipped (empty) packs have no depot snapshot cells
                Dim ps As String = Server.HtmlEncode(Convert.ToString(h("pack_size")).Trim())
                Dim canon As String = DepotCellCanon(st, c, Convert.ToString(h("pack_size")).Trim())
                Dim dn As String = Server.HtmlEncode(names(c))
                If canon = "" Then Return "Location-wise freight: enter the freight (Rs per kg, 0 or more) for depot " & dn & ", pack " & ps & "."
                If canon = "?" Then Return "Location-wise freight: the freight of depot " & dn & ", pack " & ps & " is not a valid number."
                Dim v As Decimal = Decimal.Parse(canon, CultureInfo.InvariantCulture)
                If v < 0D OrElse v > 99999.9999D Then Return "Location-wise freight: the freight of depot " & dn & ", pack " & ps & " must be between 0 and 99999.9999 (Rs per kg)."
            Next
        Next
        Return ""
    End Function

    ''' <summary>Rows for @depot_freight of opc_sku_formulation_save_vr3 (one per selected depot x ticked pack); empty when no depot is selected.</summary>
    Private Function BuildDepotFreightTable() As DataTable
        Dim t As DataTable = OPC_VendorClass.NewDepotFreightTableVr1()
        If Not DepotShown() Then Return t
        Dim st As DepotSel = ReadDepotState()
        Dim codes As New List(Of String)(st.Codes)
        codes.Sort(StringComparer.Ordinal)
        For Each c As String In codes
            For Each h As DataRow In PackRows()      ' Modified by MUKESH BHAGAT 18-Dec-2026: skipped (empty) packs are not sent in @depot_freight
                Dim ps As String = Convert.ToString(h("pack_size")).Trim()
                Dim canon As String = DepotCellCanon(st, c, ps)
                If canon <> "" AndAlso canon <> "?" Then t.Rows.Add(ps, c, Decimal.Parse(canon, CultureInfo.InvariantCulture))
            Next
        Next
        Return t
    End Function

    ''' <summary>PreRender: the depot dropdown (select2, "code - name"), the data the page script needs (window.PF_DEPOT) and the section switches.</summary>
    Private Sub RenderDepotFreight()
        litDepotSelect.Text = "" : litDepotData.Text = ""
        pnlDepotFreight.Visible = False : divFxDepots.Visible = False
        If Not DepotShown() Then Exit Sub
        pnlDepotFreight.Visible = True : divFxDepots.Visible = True
        Dim inv As CultureInfo = CultureInfo.InvariantCulture
        Dim edit As Boolean = DepotEditable()
        Dim st As DepotSel = ReadDepotState()
        Dim seen As New HashSet(Of String)(StringComparer.Ordinal)
        Dim items As New List(Of Object())()          ' code, name, state, default freight text (or Nothing)
        For Each r As DataRow In DepotListTable().Rows
            Dim c As String = Convert.ToString(r("depot_code")).Trim()
            If c = "" OrElse seen.Contains(c) Then Continue For
            seen.Add(c)
            Dim def As Object = Nothing
            If r.Table.Columns.Contains("default_freight_kg_rs") AndAlso Not IsDBNull(r("default_freight_kg_rs")) Then def = Convert.ToDecimal(r("default_freight_kg_rs")).ToString("0.0000", inv)
            items.Add(New Object() {c, Convert.ToString(r("depot_name")).Trim(), If(r.Table.Columns.Contains("depot_state"), Convert.ToString(r("depot_state")).Trim(), ""), def})
        Next
        For Each r As DataRow In DepotSavedTable().Rows          ' saved on this version but no longer in the vendor's list: still shown
            Dim c As String = Convert.ToString(r("depot_code")).Trim()
            If c = "" OrElse seen.Contains(c) Then Continue For
            seen.Add(c)
            items.Add(New Object() {c, Convert.ToString(r("depot_name")).Trim(), If(r.Table.Columns.Contains("depot_state"), Convert.ToString(r("depot_state")).Trim(), ""), Nothing})
        Next
        Dim sb As New StringBuilder()
        sb.Append("<select id=""pfDepotSel"" class=""form-control select2"" multiple=""multiple"" style=""width:100%;"" data-placeholder=""Search and select depots (code - name)""" & If(edit, "", " disabled=""disabled""") & ">")
        Dim jl As New List(Of Object)()
        For Each it As Object() In items
            Dim c As String = Convert.ToString(it(0))
            sb.Append("<option value=""" & Server.HtmlEncode(c) & """" & If(st.Codes.Contains(c), " selected=""selected""", "") & ">" & Server.HtmlEncode(c & " - " & Convert.ToString(it(1))) & "</option>")
            Dim d As New Dictionary(Of String, Object)()
            d("c") = c : d("n") = it(1) : d("s") = it(2) : d("f") = it(3)
            jl.Add(d)
        Next
        sb.Append("</select>")
        litDepotSelect.Text = sb.ToString()
        Dim data As New Dictionary(Of String, Object)()
        data("on") = True
        data("edit") = edit
        data("list") = jl
        Dim la As Dictionary(Of String, String) = DepotLastApproved()
        data("la") = la
        data("hasLa") = la.Count > 0
        litDepotData.Text = "<script type='text/javascript'>window.PF_DEPOT = " & New System.Web.Script.Serialization.JavaScriptSerializer().Serialize(data).Replace("</", "<\/") & ";</script>"
    End Sub

    ''' <summary>Mail table "Location-wise freight": depot x pack size, freight and delivered price per kg (= the pack's price per kg + the depot's freight), read from what was saved.
    ''' Same formula as the page script: delivered = round(pack price + freight, 2). "" when the version has no depot freight (or the procedures are not deployed).</summary>
    Private Function DepotFreightMailHtml(ByVal sfId As Integer) As String
        If Not Vr2() OrElse sfId <= 0 Then Return ""
        Try
            Dim obj As New OPC_VendorClass()
            Dim fr As DataTable = obj.GetFormulationDepotFreightVr1(sfId)
            If fr Is Nothing OrElse fr.Rows.Count = 0 Then Return ""
            Dim ds As DataSet = obj.GetSkuFormulationVr2(sfId)
            If ds Is Nothing OrElse ds.Tables.Count < 3 Then Return ""
            Dim inv As CultureInfo = CultureInfo.InvariantCulture
            Dim packs As New List(Of String)()
            Dim price As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)
            For Each p As DataRow In ds.Tables(2).Rows
                Dim ps As String = Convert.ToString(p("pch_pack_size")).Trim()
                If Not packs.Contains(ps) Then packs.Add(ps)
                price(ps) = Math.Round(Convert.ToDecimal(p("pch_total")), 2, MidpointRounding.AwayFromZero)          ' Modified by MUKESH BHAGAT 17-Dec-2026: the 2dp pack total, as the page script shows it (delivered = round(pack total, 2) + freight)
            Next
            Dim depots As New List(Of String)()
            Dim label As New Dictionary(Of String, String)(StringComparer.Ordinal)
            Dim freight As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)
            For Each r As DataRow In fr.Rows
                Dim c As String = Convert.ToString(r("depot_code")).Trim()
                If Not depots.Contains(c) Then depots.Add(c)
                label(c) = c & " - " & Convert.ToString(r("depot_name")).Trim() & "|" & If(fr.Columns.Contains("depot_state"), Convert.ToString(r("depot_state")).Trim(), "")
                freight(c & "|" & Convert.ToString(r("pack_size")).Trim()) = Convert.ToDecimal(r("freight_amt"))
            Next
            depots.Sort(StringComparer.Ordinal)
            Dim td As String = "style='border:1px solid #999;padding:4px 8px;'"
            Dim sb As New StringBuilder()
            sb.Append("<b>Location-wise freight</b> <span style='font-size:12px;color:#555;'>(&#8377; per kg; delivered price per kg = the pack's price per kg + the depot's freight)</span>")
            sb.Append("<table style='border-collapse:collapse;font-family:Segoe UI,Arial;font-size:13px;'>")
            sb.Append("<tr style='background:#375973;color:#fff;'><th " & td & " rowspan='2'>Depot</th><th " & td & " rowspan='2'>State</th>")
            For Each ps As String In packs
                sb.Append("<th " & td & " colspan='2'>" & Server.HtmlEncode(ps) & " - price &#8377; " & price(ps).ToString("0.00", inv) & " / kg</th>")
            Next
            sb.Append("</tr><tr style='background:#375973;color:#fff;'>")
            For Each ps As String In packs
                sb.Append("<th " & td & ">Freight / kg</th><th " & td & ">Delivered / kg</th>")
            Next
            sb.Append("</tr>")
            For Each c As String In depots
                Dim lb() As String = label(c).Split("|"c)
                sb.Append("<tr><td " & td & ">" & Server.HtmlEncode(lb(0)) & "</td><td " & td & ">" & Server.HtmlEncode(If(lb.Length > 1, lb(1), "")) & "</td>")
                For Each ps As String In packs
                    Dim f As Decimal = 0D
                    If freight.TryGetValue(c & "|" & ps, f) Then
                        sb.Append("<td " & td & " align='right'>" & f.ToString("0.00##", inv) & "</td><td " & td & " align='right'><b>" & Math.Round(price(ps) + f, 2, MidpointRounding.AwayFromZero).ToString("0.00", inv) & "</b></td>")
                    Else
                        sb.Append("<td " & td & " align='right'>-</td><td " & td & " align='right'>-</td>")
                    End If
                Next
                sb.Append("</tr>")
            Next
            sb.Append("</table><br/>")
            Return sb.ToString()
        Catch
            Return ""          ' the mail goes out without the table rather than not at all
        End Try
    End Function

    ' ---- A4: HO MAIN renegotiation of an approved price ----
    Private _renegoAccess As Nullable(Of Boolean)
    ''' <summary>True when the logged-in user holds the "Formulation Renegotiation" form (opc_formulation_renego_access_vr1). Looked up once per request.</summary>
    Private Function HasRenegoAccess() As Boolean
        If Not Vr2() Then Return False
        If Not _renegoAccess.HasValue Then
            Try
                _renegoAccess = New OPC_VendorClass().HasFormulationRenegoAccess(Convert.ToString(userInfo.userIDEntity).Trim())
            Catch
                _renegoAccess = False
            End Try
        End If
        Return _renegoAccess.Value
    End Function

    ''' <summary>Buttons and status text of the renegotiation for the loaded row.</summary>
    Private Sub ShowRenegoState(ByVal status As String, ByVal releaseNo As Integer, ByVal isLatest As Boolean, ByVal sfId As Integer, ByVal openHere As Boolean)
        Dim ho As Boolean = Vr2() AndAlso IsHoUser() AndAlso HasRenegoAccess()
        Dim canOpen As Boolean = ho AndAlso status = "APPROVED" AndAlso releaseNo > 0 AndAlso isLatest AndAlso Convert.ToString(ViewState("SfIsActive")) = "Y" AndAlso Not RenegoMode()
        btnRenegotiate.Visible = canOpen
        pnlRenegoOpen.Visible = canOpen
        Dim activeId As Integer = ParseInteger(Convert.ToString(ViewState("ActiveSfId")))
        btnRenegoCancel.Visible = ho AndAlso RenegoMode() AndAlso activeId > 0 AndAlso (openHere OrElse (isLatest AndAlso (status = "PENDING_VENDOR" OrElse status = "PENDING" OrElse status = "PENDING_HO" OrElse status = "PENDING_MATERIAL")))      ' Modified by MUKESH BHAGAT 17-Dec-2026: also while a vendor counter-offer is pending (F02 cancel closes any pending revision)
        Dim txt As String = ""
        If RenegoMode() Then
            If openHere Then
                txt = "Price renegotiation OPEN - " & Convert.ToString(ViewState("RenegoInfo")) & " Edit the rates, write the negotiated price in the remarks and press 'Revise rate & send to vendor'."
            ElseIf status = "PENDING_VENDOR" Then
                txt = "Price renegotiation SENT TO THE VENDOR - waiting for the vendor's acceptance (mandatory, inside VMS). " & Convert.ToString(ViewState("RenegoInfo"))
            ElseIf status = "PENDING" OrElse status = "PENDING_HO" OrElse status = "PENDING_MATERIAL" Then
                txt = "Price renegotiation - the vendor answered with a counter-proposal. " & Convert.ToString(ViewState("RenegoInfo"))
            ElseIf status = "APPROVED" Then
                txt = "Price renegotiation was opened on this release - " & Convert.ToString(ViewState("RenegoInfo"))
            End If
        End If
        pnlRenegoInfo.Visible = txt <> ""
        lblRenegoInfo.Text = Server.HtmlEncode(txt)
    End Sub

    Protected Sub btnRenegoOpen_Click(sender As Object, e As EventArgs)
        Dim sfId As Integer = ParseInteger(hdnId.Value)
        If sfId <= 0 OrElse Not Vr2() OrElse Not IsHoUser() Then Exit Sub
        CapturePackInputs()
        If String.IsNullOrWhiteSpace(txtRenegoReason.Text) Then
            BindPacks() : ReShowRenego() : RmActionPopup.ShowError(Me, "Enter the reason for the renegotiation.") : Exit Sub
        End If
        Dim eff As Nullable(Of Date) = Nothing
        If txtRenegoEffective.Text.Trim() <> "" Then
            Dim d As Date
            If Not Date.TryParseExact(txtRenegoEffective.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, d) Then
                BindPacks() : ReShowRenego() : RmActionPopup.ShowError(Me, "Enter a valid effective date.") : Exit Sub
            End If
            eff = d
        End If
        Dim msg As String = ""
        Dim ok As Boolean = New OPC_VendorClass().RenegotiateSkuFormulation(sfId, userInfo.userIDEntity, txtRenegoReason.Text, eff, False, msg)
        If ok Then
            RmActionPopup.ShowSuccess(Me, msg, "Product_Formulation.aspx?id=" & sfId)
        Else
            BindPacks() : ReShowRenego() : RmActionPopup.ShowError(Me, msg)
        End If
    End Sub

    ' Modified by MUKESH BHAGAT 17-Dec-2026: after a failed validation the renegotiation box is shown again (the text boxes keep what was typed)
    Private Sub ReShowRenego()
        ScriptManager.RegisterStartupScript(Me, Me.GetType(), "pfReShowRenego", "if (typeof pfShowRenego === 'function') { pfShowRenego(); }", True)
    End Sub

    Protected Sub btnRenegoCancel_Click(sender As Object, e As EventArgs)
        Dim activeId As Integer = ParseInteger(Convert.ToString(ViewState("ActiveSfId")))
        If activeId <= 0 OrElse Not Vr2() OrElse Not IsHoUser() Then Exit Sub
        Dim msg As String = ""
        Dim ok As Boolean = New OPC_VendorClass().RenegotiateSkuFormulation(activeId, userInfo.userIDEntity, "", Nothing, True, msg)
        If ok Then
            RmActionPopup.ShowSuccess(Me, msg, "Product_Formulation.aspx?id=" & activeId)
        Else
            CapturePackInputs() : BindPacks() : RmActionPopup.ShowError(Me, msg)
        End If
    End Sub
#End Region

#Region "helpers"
    ''' <summary>Text shown on ExceptionPage for an unexpected error. The full exception (with stack trace) is shown ONLY while the
    ''' site runs with &lt;compilation debug="true"&gt; (development / UAT); on production (debug="false") users get the generic
    ''' message and nothing about the code or the database leaks to the screen. (26-10-2026)</summary>
    Private Shared Function ErrorText(ByVal ex As Exception) As String
        'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - the exception is never shown on screen, not even with
        'debug="true"; it is written to App_Data\Logs and the user always gets the generic message.
        ErrorLog.Write(ex, "Product_Formulation")
        Return Constant.ErrorMessages.GeneralError
    End Function

    Private Shared Function ParseInteger(ByVal value As String) As Integer
        Dim intValue As Integer = 0
        If Integer.TryParse(value, intValue) Then Return intValue
        Dim decimalValue As Decimal = 0D
        If Decimal.TryParse(value, decimalValue) Then Return CInt(decimalValue)
        Return 0
    End Function

    Private Shared Function ParseDecimal(ByVal value As String) As Decimal
        Dim d As Decimal = 0D
        If String.IsNullOrWhiteSpace(value) Then Return 0D
        If Decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, d) Then Return d
        If Decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, d) Then Return d
        Return 0D
    End Function
#End Region
End Class
