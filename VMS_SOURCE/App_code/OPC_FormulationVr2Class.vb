Imports System.Data
Imports System.Data.SqlClient
Imports VMS.DataAccess

''' <summary>Author: MUKESH BHAGAT, 17-Dec-2026. Data-access wrappers (FormulationVr2_ prefix) for the Material Dept review of
''' SELECTED raw materials (Scripts\SQL\F05_material_review_selected_vr2.sql). Used by Material_Review_Link.aspx.
''' Existing wrappers in OPC_VendorClass are not touched; rollback = point the page back to the old wrappers.</summary>
Public Class OPC_FormulationVr2Class

    ''' <summary>[opc_sku_formulation_material_items_vr1] the raw materials selected for review (raw materials only) with supplier name /
    ''' contact person / mobile. Columns: rawmat_code, rawmat_name, ratio_pct, vendor_rate, last_approved_rate, supplier_code, supplier_name,
    ''' supplier_contact_person, supplier_mobile, send_id.</summary>
    Public Function FormulationVr2_GetMaterialItems(ByVal sfId As Integer) As DataTable
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_material_items_vr1]", CommandType.StoredProcedure,
            New SqlParameter() {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}})
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then Return ds.Tables(0)
        Return New DataTable()
    End Function

    ''' <summary>[opc_sku_formulation_material_review_vr2] Material Dept answer for the selected raw materials. Returns ok + message.</summary>
    Public Function FormulationVr2_SaveMaterialReview(ByVal sfId As Integer, ByVal review As DataTable, ByVal remarks As String, ByVal userId As String, ByRef message As String) As Boolean
        Dim sqlConn As SqlConnection = Nothing
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection
            Dim sqlCmd As New SqlCommand("[dbo].[opc_sku_formulation_material_review_vr2]", sqlConn)
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.Parameters.Add("@sf_id", SqlDbType.Int).Value = sfId
            Dim pR As SqlParameter = sqlCmd.Parameters.Add("@review", SqlDbType.Structured) : pR.TypeName = "dbo.tbl_opc_sku_formulation_review" : pR.Value = review
            sqlCmd.Parameters.Add("@remarks", SqlDbType.VarChar, 1000).Value = If(String.IsNullOrWhiteSpace(remarks), CObj(DBNull.Value), remarks.Trim())
            sqlCmd.Parameters.Add("@user_id", SqlDbType.VarChar, 50).Value = If(String.IsNullOrWhiteSpace(userId), CObj(DBNull.Value), userId.Trim())
            Using dr As SqlDataReader = sqlCmd.ExecuteReader()
                If dr.Read() Then
                    message = Convert.ToString(dr("Message"))
                    Return Convert.ToInt32(dr("Status")) = 1
                End If
            End Using
            message = "No response from server." : Return False
        Finally
            If sqlConn IsNot Nothing Then sqlConn.Close()
        End Try
    End Function
End Class
