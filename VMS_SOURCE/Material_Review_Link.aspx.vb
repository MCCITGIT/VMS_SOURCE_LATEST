Imports System.Collections.Generic
Imports System.Configuration
Imports System.Data
Imports System.Globalization
Imports System.Text

''' <summary>Author: MUKESH BHAGAT, 07-12-2026. Material Dept rate comparison from the mail, without login.
''' The token in the link (?t=) is the only key; it gives access to that one formulation. Every submit re-reads the formulation
''' and takes only the boxes that belong to it. Saved through the same procedure as the logged-in page.</summary>
''' Modified by MUKESH BHAGAT 17-Dec-2026: shows only the raw materials HO selected (with supplier name / contact / phone), no packaging; saved through opc_sku_formulation_material_review_vr2.
Partial Class Material_Review_Link
    Inherits System.Web.UI.Page

    Private Const BadLink As String = "This link cannot be used. It may have expired, already been used, or HO may have sent a newer one."

    Private Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Response.Cache.SetCacheability(HttpCacheability.NoCache)
        Response.Cache.SetNoStore()
        Response.AppendHeader("Referrer-Policy", "no-referrer")
        Response.AppendHeader("X-Frame-Options", "DENY")
        Try
            Dim link As DataRow = MaterialLinkClass.Find(Token())
            If link Is Nothing Then ShowMessage(BadLink, False) : Exit Sub
            Render(Convert.ToInt32(link("sf_id")))
        Catch ex As Exception
            ShowMessage("The page could not be loaded. Please try again.", False)      ' no details to an anonymous visitor
        End Try
    End Sub

    Private Function Token() As String
        Return Convert.ToString(Request.QueryString("t")).Trim()
    End Function

    Private Sub ShowMessage(ByVal text As String, ByVal good As Boolean)
        lblMessage.Visible = True
        lblMessage.CssClass = "msg " & If(good, "good", "bad")
        lblMessage.Style("display") = "block"
        lblMessage.Text = Server.HtmlEncode(text)
    End Sub

    Private Shared Function H(ByVal value As Object) As String
        Return HttpUtility.HtmlEncode(Convert.ToString(value).Trim())
    End Function

    Private Shared Function N(ByVal value As Object, Optional ByVal format As String = "0.00") As String
        If value Is Nothing OrElse IsDBNull(value) Then Return "-"
        Return Convert.ToDecimal(value).ToString(format, CultureInfo.InvariantCulture)
    End Function

    ''' <summary>An entry box; keeps what was typed when the page comes back with an error.</summary>
    Private Function Box(ByVal name As String) As String
        Return "<input type='text' inputmode='decimal' class='num' maxlength='12' name='" & name & "' value='" & H(Request.Form(name)) & "' />"
    End Function

    ' ---- Modified by MUKESH BHAGAT 17-Dec-2026: Render / btnSend_Click now work on the raw materials HO selected only (raw materials, no packaging,
    ' ---- no processing fee / margin / vendor price per kg), with the supplier's name, contact person and mobile (shown as text). The previous
    ' ---- versions of Render and btnSend_Click are kept commented out below.
    Private Sub Render(ByVal sfId As Integer)
        Dim obj As New OPC_VendorClass()
        Dim ds As DataSet = obj.GetSkuFormulation(sfId)
        Dim head As DataRow = ds.Tables(0).Rows(0)
        Dim items As DataTable = New OPC_FormulationVr2Class().FormulationVr2_GetMaterialItems(sfId)
        Dim costs As DataSet = obj.GetFormulationFactoryCosts(sfId, Convert.ToString(head("sf_vendor_code")).Trim())

        litHead.Text = "<div><b>" & H(head("sf_product_code")) & " - " & H(head("product_name")) & "</b></div><div>Vendor: " & H(head("vendor_name")) &
                       " &nbsp;|&nbsp; Brand: " & H(head("brand_name")) & "</div>" &
                       "<div class='muted'>Please review the prices of the raw materials listed below.</div>"

        Dim sb As New StringBuilder("<table><tr><th>Raw material</th><th>Supplier / contact / phone</th><th class='num'>Ratio %</th><th class='num'>Vendor rate / kg</th><th class='num'>Last approved</th><th>Berger site cost</th><th>Your suggested rate / kg</th></tr>")
        For Each r As DataRow In items.Rows
            Dim code As String = Convert.ToString(r("rawmat_code")).Trim()
            Dim sites As New List(Of String)()
            For Each c As DataRow In costs.Tables(0).Rows
                If String.Equals(Convert.ToString(c("rawmat_code")).Trim(), code, StringComparison.OrdinalIgnoreCase) AndAlso Not IsDBNull(c("rm_cost")) Then
                    sites.Add(H(c("org_name")) & ": " & N(c("rm_cost")))
                End If
            Next
            Dim sup As String = "<b>" & H(r("supplier_name")) & "</b>"
            If Convert.ToString(r("supplier_contact_person")).Trim() <> "" Then sup &= "<br />" & H(r("supplier_contact_person"))
            If Convert.ToString(r("supplier_mobile")).Trim() <> "" Then sup &= "<br />Phone: " & H(r("supplier_mobile"))
            sb.Append("<tr><td>" & H(r("rawmat_name")) & "</td><td>" & sup & "</td><td class='num'>" & N(r("ratio_pct"), "0.##") & "</td><td class='num'>" & N(r("vendor_rate")) &
                      "</td><td class='num'>" & N(r("last_approved_rate")) & "</td><td>" & If(sites.Count = 0, "-", String.Join("<br />", sites.ToArray())) & "</td><td>" & Box("rm_" & H(code)) & "</td></tr>")
        Next
        litRaw.Text = sb.Append("</table>").ToString()
        pnlForm.Visible = True
    End Sub

'    Private Sub Render(ByVal sfId As Integer)
'        Dim obj As New OPC_VendorClass()
'        Dim ds As DataSet = obj.GetSkuFormulation(sfId)
'        Dim head As DataRow = ds.Tables(0).Rows(0)
'        Dim approved As DataSet = obj.GetFormulationLastApproved(sfId)
'        Dim costs As DataSet = obj.GetFormulationFactoryCosts(sfId, Convert.ToString(head("sf_vendor_code")).Trim())
'
'        litHead.Text = "<div><b>" & H(head("sf_product_code")) & " - " & H(head("product_name")) & "</b></div><div>Vendor: " & H(head("vendor_name")) &
'                       " &nbsp;|&nbsp; Brand: " & H(head("brand_name")) & " &nbsp;|&nbsp; SKU price per kg: &#8377; " & N(head("sf_sku_price")) &
'                       " &nbsp;|&nbsp; Loss: " & N(head("sf_loss_pct"), "0.##") & "%</div>"
'
'        Dim sb As New StringBuilder("<table><tr><th>Raw material</th><th class='num'>Ratio %</th><th class='num'>Vendor rate / kg</th><th class='num'>Last approved</th><th>Berger site cost</th><th>Your suggested rate / kg</th></tr>")
'        For Each r As DataRow In ds.Tables(1).Rows
'            Dim code As String = Convert.ToString(r("sfd_rawmat_code")).Trim()
'            Dim last As String = "-"
'            If approved IsNot Nothing AndAlso approved.Tables.Count > 0 Then
'                For Each a As DataRow In approved.Tables(0).Rows
'                    If String.Equals(Convert.ToString(a("rawmat_code")).Trim(), code, StringComparison.OrdinalIgnoreCase) Then last = N(a("price"))
'                Next
'            End If
'            Dim sites As New List(Of String)()
'            For Each c As DataRow In costs.Tables(0).Rows
'                If String.Equals(Convert.ToString(c("rawmat_code")).Trim(), code, StringComparison.OrdinalIgnoreCase) AndAlso Not IsDBNull(c("rm_cost")) Then
'                    sites.Add(H(c("org_name")) & ": " & N(c("rm_cost")))
'                End If
'            Next
'            sb.Append("<tr><td>" & H(r("rawmat_name")) & "</td><td class='num'>" & N(r("sfd_ratio"), "0.##") & "</td><td class='num'>" & N(r("sfd_price")) &
'                      "</td><td class='num'>" & last & "</td><td>" & If(sites.Count = 0, "-", String.Join("<br />", sites.ToArray())) & "</td><td>" & Box("rm_" & H(code)) & "</td></tr>")
'        Next
'        litRaw.Text = sb.Append("</table>").ToString()
'
'        sb = New StringBuilder("<table><tr><th>Pack size</th><th>Item</th><th class='num'>Vendor value</th><th>Your suggestion</th></tr>")
'        For Each p As DataRow In ds.Tables(2).Rows
'            Dim pchId As Integer = Convert.ToInt32(p("pch_id"))
'            For Each l As DataRow In ds.Tables(3).Select("pcd_hdr_id = " & pchId, "pcd_srl")
'                sb.Append("<tr><td>" & H(p("pch_pack_size")) & "</td><td>" & H(l("pcd_cost_name")) & " (&#8377; per pack)</td><td class='num'>" & N(l("pcd_amount")) & "</td><td>" & Box("line_" & Convert.ToInt32(l("pcd_id"))) & "</td></tr>")
'            Next
'            sb.Append("<tr><td>" & H(p("pch_pack_size")) & "</td><td>Processing fee (&#8377; per kg)</td><td class='num'>" & N(p("pch_processing_fee")) & "</td><td>" & Box("proc_" & pchId) & "</td></tr>")
'            sb.Append("<tr><td>" & H(p("pch_pack_size")) & "</td><td>Margin %</td><td class='num'>" & N(p("pch_margin_pct"), "0.##") & "</td><td>" & Box("mar_" & pchId) & "</td></tr>")
'            sb.Append("<tr><td></td><td class='muted'>Vendor's price per kg for this pack</td><td class='num'><b>" & N(p("pch_total")) & "</b></td><td></td></tr>")
'        Next
'        litPacks.Text = sb.Append("</table>").ToString()
'        pnlForm.Visible = True
'    End Sub


    ''' <summary>Nothing when the box is empty; False in ok when it holds something that is not a usable number.</summary>
    Private Function Entered(ByVal name As String, ByRef ok As Boolean, Optional ByVal max As Decimal = 10000000D) As Decimal?
        Dim text As String = Convert.ToString(Request.Form(name)).Trim()
        If text = "" Then Return Nothing
        Dim d As Decimal
        If Not Decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, d) OrElse d > max Then ok = False : Return Nothing
        Return d
    End Function

    Private Shared Function DbValue(ByVal d As Decimal?) As Object
        Return If(d.HasValue AndAlso d.Value > 0D, CObj(d.Value), DBNull.Value)
    End Function

    Protected Sub btnSend_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnSend.Click
        If Not pnlForm.Visible Then Exit Sub          ' Page_Load found the link unusable
        Dim linkId As Integer = 0
        Try
            Dim link As DataRow = MaterialLinkClass.Find(Token())
            If link Is Nothing Then pnlForm.Visible = False : ShowMessage(BadLink, False) : Exit Sub
            Dim sfId As Integer = Convert.ToInt32(link("sf_id"))

            Dim obj As New OPC_VendorClass()
            Dim ds As DataSet = obj.GetSkuFormulation(sfId)
            Dim head As DataRow = ds.Tables(0).Rows(0)
            Dim items As DataTable = New OPC_FormulationVr2Class().FormulationVr2_GetMaterialItems(sfId)      ' only the raw materials HO selected
            Dim costs As DataSet = obj.GetFormulationFactoryCosts(sfId, Convert.ToString(head("sf_vendor_code")).Trim())
            Dim ok As Boolean = True

            Dim review As DataTable = OPC_VendorClass.NewMaterialReviewTable()
            Dim reviewed As New List(Of String)()          ' for the HO mail: name (code): suggested rate
            For Each r As DataRow In items.Rows
                Dim code As String = Convert.ToString(r("rawmat_code")).Trim()
                Dim site As Object = DBNull.Value          ' the nearest site cost is recorded as on the logged-in page
                For Each c As DataRow In costs.Tables(0).Rows
                    If String.Equals(Convert.ToString(c("rawmat_code")).Trim(), code, StringComparison.OrdinalIgnoreCase) AndAlso Not IsDBNull(c("rm_cost")) Then site = c("rm_cost") : Exit For
                Next
                Dim suggested As Decimal? = Entered("rm_" & code, ok)
                review.Rows.Add(code, site, DbValue(suggested))
                If suggested.GetValueOrDefault() > 0D Then reviewed.Add(H(r("rawmat_name")) & " (" & H(code) & "): " & N(suggested.Value))
            Next
            If Not ok Then ShowMessage("Please enter numbers only.", False) : Exit Sub

            ' something must really be entered: the site costs recorded automatically do not count as an answer
            If reviewed.Count = 0 AndAlso txtRemarks.Text.Trim() = "" Then
                ShowMessage("Enter at least one suggested value, or remarks.", False) : Exit Sub
            End If

            ' use the link up BEFORE saving, so two clicks / two people cannot both submit
            link = MaterialLinkClass.Find(Token(), True, Request.UserHostAddress)
            If link Is Nothing Then pnlForm.Visible = False : ShowMessage(BadLink, False) : Exit Sub
            linkId = Convert.ToInt32(link("link_id"))

            Dim user As String = Convert.ToString(link("to_user_id")).Trim()
            If String.Equals(user, "ALL", StringComparison.OrdinalIgnoreCase) Then user = "MATERIAL_LINK"
            Dim person As String = "Material Dept"      ' 09-12-2026 MUKESH BHAGAT: no name is asked - the link itself identifies the department
            Dim remarks As String = (txtRemarks.Text.Trim() & " (entered by " & person & " from the mail link)").Trim()
            If remarks.Length > 1000 Then remarks = remarks.Substring(0, 1000)

            Dim msg As String = ""
            If Not New OPC_FormulationVr2Class().FormulationVr2_SaveMaterialReview(sfId, review, remarks, user, msg) Then
                MaterialLinkClass.Release(linkId)
                ShowMessage(If(msg = "", "Could not save. Please try again.", msg), False)
                Exit Sub
            End If
            linkId = 0
            Dim mailed As Boolean = MailHo(sfId, head, person, remarks, reviewed)
            pnlForm.Visible = False
            ShowMessage("Thank you. Your comparison has been sent to HO." & If(mailed, "", " (The mail to HO could not be sent - please inform HO.)"), True)
        Catch ex As Exception
            If linkId > 0 Then MaterialLinkClass.Release(linkId)
            ShowMessage("Could not save. Please try again.", False)
        End Try
    End Sub

'    Protected Sub btnSend_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnSend.Click
'        If Not pnlForm.Visible Then Exit Sub          ' Page_Load found the link unusable
'        Dim linkId As Integer = 0
'        Try
'            Dim link As DataRow = MaterialLinkClass.Find(Token())
'            If link Is Nothing Then pnlForm.Visible = False : ShowMessage(BadLink, False) : Exit Sub
'            Dim sfId As Integer = Convert.ToInt32(link("sf_id"))
'
'            Dim obj As New OPC_VendorClass()
'            Dim ds As DataSet = obj.GetSkuFormulation(sfId)
'            Dim head As DataRow = ds.Tables(0).Rows(0)
'            Dim costs As DataSet = obj.GetFormulationFactoryCosts(sfId, Convert.ToString(head("sf_vendor_code")).Trim())
'            Dim ok As Boolean = True
'
'            Dim review As DataTable = OPC_VendorClass.NewMaterialReviewTable()
'            For Each r As DataRow In ds.Tables(1).Rows
'                Dim code As String = Convert.ToString(r("sfd_rawmat_code")).Trim()
'                Dim site As Object = DBNull.Value          ' the nearest site cost is recorded as on the logged-in page
'                For Each c As DataRow In costs.Tables(0).Rows
'                    If String.Equals(Convert.ToString(c("rawmat_code")).Trim(), code, StringComparison.OrdinalIgnoreCase) AndAlso Not IsDBNull(c("rm_cost")) Then site = c("rm_cost") : Exit For
'                Next
'                review.Rows.Add(code, site, DbValue(Entered("rm_" & code, ok)))
'            Next
'            Dim packs As DataTable = OPC_VendorClass.NewMaterialReviewPackTable()
'            For Each p As DataRow In ds.Tables(2).Rows
'                Dim pchId As Integer = Convert.ToInt32(p("pch_id"))
'                Dim proc As Decimal? = Entered("proc_" & pchId, ok), margin As Decimal? = Entered("mar_" & pchId, ok, 100D)
'                If proc.GetValueOrDefault() > 0D OrElse margin.GetValueOrDefault() > 0D Then packs.Rows.Add(pchId, DbValue(proc), DbValue(margin))
'            Next
'            Dim lines As DataTable = OPC_VendorClass.NewMaterialReviewLineTable()
'            For Each l As DataRow In ds.Tables(3).Rows
'                Dim amt As Decimal? = Entered("line_" & Convert.ToInt32(l("pcd_id")), ok)
'                If amt.GetValueOrDefault() > 0D Then lines.Rows.Add(Convert.ToInt32(l("pcd_id")), amt.Value)
'            Next
'            If Not ok Then ShowMessage("Please enter numbers only (margin 0 to 100).", False) : Exit Sub
'
'            ' something must really be entered: the site costs recorded automatically do not count as an answer
'            Dim anyRate As Boolean = False
'            For Each r As DataRow In review.Rows
'                If Not IsDBNull(r(2)) Then anyRate = True
'            Next
'            If Not anyRate AndAlso packs.Rows.Count = 0 AndAlso lines.Rows.Count = 0 AndAlso txtRemarks.Text.Trim() = "" Then
'                ShowMessage("Enter at least one suggested value, or remarks.", False) : Exit Sub
'            End If
'
'            ' use the link up BEFORE saving, so two clicks / two people cannot both submit
'            link = MaterialLinkClass.Find(Token(), True, Request.UserHostAddress)
'            If link Is Nothing Then pnlForm.Visible = False : ShowMessage(BadLink, False) : Exit Sub
'            linkId = Convert.ToInt32(link("link_id"))
'
'            Dim user As String = Convert.ToString(link("to_user_id")).Trim()
'            If String.Equals(user, "ALL", StringComparison.OrdinalIgnoreCase) Then user = "MATERIAL_LINK"
'            Dim person As String = "Material Dept"      ' 09-12-2026 MUKESH BHAGAT: no name is asked - the link itself identifies the department
'            Dim remarks As String = (txtRemarks.Text.Trim() & " (entered by " & person & " from the mail link)").Trim()
'            If remarks.Length > 1000 Then remarks = remarks.Substring(0, 1000)
'
'            Dim msg As String = ""
'            If Not obj.SaveMaterialReview(sfId, review, remarks, user, msg, packs, lines) Then
'                MaterialLinkClass.Release(linkId)
'                ShowMessage(If(msg = "", "Could not save. Please try again.", msg), False)
'                Exit Sub
'            End If
'            linkId = 0
'            Dim mailed As Boolean = MailHo(sfId, head, person, remarks)
'            pnlForm.Visible = False
'            ShowMessage("Thank you. Your comparison has been sent to HO." & If(mailed, "", " (The mail to HO could not be sent - please inform HO.)"), True)
'        Catch ex As Exception
'            If linkId > 0 Then MaterialLinkClass.Release(linkId)
'            ShowMessage("Could not save. Please try again.", False)
'        End Try
'    End Sub

    ' Modified by MUKESH BHAGAT 17-Dec-2026: the HO mail lists the reviewed raw materials with the suggested prices (new "reviewed" parameter)
    Private Function MailHo(ByVal sfId As Integer, ByVal head As DataRow, ByVal person As String, ByVal remarks As String, ByVal reviewed As List(Of String)) As Boolean
        Try
            Dim dsMail As DataSet = New OPC_VendorClass().GetSkuFormulationHoEmail()
            If dsMail Is Nothing OrElse dsMail.Tables.Count = 0 OrElse dsMail.Tables(0).Rows.Count = 0 Then Return False
            Dim m As DataRow = dsMail.Tables(0).Rows(0)
            Dim url As String = New Uri(Request.Url, "Product_Formulation.aspx?id=" & sfId).ToString()
            Dim mail As New MailEntity()
            mail.FromAddress = OPC_VendorClass.MailFromName
            mail.ToAddress = Convert.ToString(m("TOAddr")).Trim()
            mail.CCAddress = Convert.ToString(m("CCAddr")).Trim()
            mail.BCCAddress = Convert.ToString(m("BCCAddr")).Trim()
            Dim toA As String = mail.ToAddress, ccA As String = mail.CCAddress
            OPC_VendorClass.SplitExtraToCc(toA, ccA)      ' 09-12-2026: extra mail ids of a user go to CC, one mail only
            mail.ToAddress = toA : mail.CCAddress = ccA
            If mail.ToAddress = "" Then Return False
            mail.MailSubject = "SKU formulation - Material Dept comparison ready: " & Convert.ToString(head("sf_product_code")) & " - " & Convert.ToString(head("vendor_name"))
            mail.MailBody = "<p>Dear HO team,</p><p>The Material Department has completed the rate comparison for " & H(head("sf_product_code")) & " - " & H(head("product_name")) &
                            " (" & H(head("vendor_name")) & ").</p>" &
                            If(reviewed IsNot Nothing AndAlso reviewed.Count > 0, "<p>Reviewed raw materials (suggested rate per kg):</p><ul><li>" & String.Join("</li><li>", reviewed.ToArray()) & "</li></ul>", "") &
                            "<p>By: " & H(person) & "<br />Remarks: " & H(remarks) & "</p><p><a href='" & H(url) & "'>Open the formulation in VMS</a></p>" &
                            "<h4 style='color:darkred;'>**This is an auto-generated mail. Please do not reply to this mail**</h4>"
            mail.Sender_App = "VMS"
            mail.Sender_Task = "SkuFormulationMaterialReview"
            Return New EmailSMSsender().sendMail(mail) <> 0
        Catch ex As Exception
            Return False
        End Try
    End Function
End Class
