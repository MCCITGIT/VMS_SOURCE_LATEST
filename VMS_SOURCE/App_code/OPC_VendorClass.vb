Imports System.Data
Imports System.Data.SqlClient
Imports VMS.DataAccess
Imports System.Data.SqlTypes
Imports Newtonsoft.Json
Imports System.Net
Imports System.IO
Imports Newtonsoft.Json.Linq
Imports System.Threading.Tasks

Public Class OPC_VendorClass
#Region "product master"
    Function InsertUpdateBrandMasterDtls(ByRef BrandMasterEntity As ProductMasterEntity) As Integer
        Dim sqlConn As SqlConnection = Nothing
        sqlConn = DBFactory.GetHelper.OpenConnection()
        'sqlTrans = sqlConn.BeginTransaction
        Dim MsgID As Integer

        Dim sqlParams(5) As SqlParameter
        Try
            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@brand_name"
            sqlParams(0).SqlDbType = SqlDbType.VarChar
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = BrandMasterEntity.PName

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@brand_id"
            sqlParams(1).SqlDbType = SqlDbType.Int
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = BrandMasterEntity.PID

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@active"
            sqlParams(2).SqlDbType = SqlDbType.VarChar
            sqlParams(2).Direction = Data.ParameterDirection.Input
            sqlParams(2).Value = BrandMasterEntity.ActiveStatus

            sqlParams(3) = New SqlParameter()
            sqlParams(3).ParameterName = "@user_id"
            sqlParams(3).SqlDbType = SqlDbType.VarChar
            sqlParams(3).Direction = Data.ParameterDirection.Input
            sqlParams(3).Value = BrandMasterEntity.CreatedUser

            sqlParams(4) = New SqlParameter()
            sqlParams(4).ParameterName = "@trantype"
            sqlParams(4).SqlDbType = SqlDbType.Int
            sqlParams(4).Direction = Data.ParameterDirection.Input
            sqlParams(4).Value = BrandMasterEntity.Trantype

            sqlParams(5) = New SqlParameter()
            sqlParams(5).ParameterName = "@outputCode"
            sqlParams(5).DbType = DbType.Int64
            sqlParams(5).Direction = Data.ParameterDirection.Output
            sqlParams(5).Size = 100

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            'sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_product_insertupdate]"
            sqlCmd.Parameters.AddRange(sqlParams)
            sqlCmd.ExecuteNonQuery()
            MsgID = CType(sqlParams(5).Value, Integer)
            'sqlTrans.Commit()
        Catch ex As Exception
            'If (sqlTrans IsNot Nothing) Then
            '    sqlTrans.Rollback()
            'End If
            Throw ex
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try
        Return MsgID
    End Function
    ''' <summary>09-12-2026 MUKESH BHAGAT: a user may keep a second mail id in user_profile as "main,extra" (users themselves are joined with ';').
    ''' One mail goes out: the main id of every user stays in To, the extra ids go to CC (no duplicates).</summary>
    Public Shared Sub SplitExtraToCc(ByRef toAddr As String, ByRef ccAddr As String)
        If String.IsNullOrWhiteSpace(toAddr) OrElse toAddr.IndexOf(","c) < 0 Then Exit Sub
        Dim toList As New List(Of String)(), ccList As New List(Of String)()
        For Each token As String In toAddr.Split(New Char() {";"c}, StringSplitOptions.RemoveEmptyEntries)
            Dim parts() As String = token.Split(New Char() {","c}, StringSplitOptions.RemoveEmptyEntries)
            For i As Integer = 0 To parts.Length - 1
                Dim a As String = parts(i).Trim()
                If a = "" Then Continue For
                If i = 0 Then
                    If Not toList.Contains(a, StringComparer.OrdinalIgnoreCase) Then toList.Add(a)
                ElseIf Not ccList.Contains(a, StringComparer.OrdinalIgnoreCase) Then
                    ccList.Add(a)
                End If
            Next
        Next
        For Each a As String In If(String.IsNullOrWhiteSpace(ccAddr), New String() {}, ccAddr.Split(New Char() {";"c, ","c}, StringSplitOptions.RemoveEmptyEntries))
            If Not ccList.Contains(a.Trim(), StringComparer.OrdinalIgnoreCase) Then ccList.Add(a.Trim())
        Next
        ccList.RemoveAll(Function(x) toList.Contains(x, StringComparer.OrdinalIgnoreCase))
        toAddr = String.Join(";", toList.ToArray())
        ccAddr = String.Join(";", ccList.ToArray())
    End Sub

    ' 09-12-2026 MUKESH BHAGAT: sender heading shown in the mailbox of the formulation mails (the mail service shows the From value as the name)
    Public Const MailFromName As String = "VMS MAIL SERVICE"

    Function GetBrandMasterList() As DataSet
        Dim DS As System.Data.DataSet
        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_brand_master_list]", Data.CommandType.StoredProcedure)
        Return DS
    End Function
    ' 08-12-2026 MUKESH BHAGAT: some procedures return the brand as "name-code"; screens show the name only
    Public Shared Function BrandWithoutCode(ByVal name As Object, ByVal code As Object) As String
        Dim text As String = Convert.ToString(name).Trim()
        Dim tail As String = "-" & Convert.ToString(code).Trim()
        If text.EndsWith(tail, StringComparison.OrdinalIgnoreCase) Then Return text.Substring(0, text.Length - tail.Length)
        Return text
    End Function
    Function BindBrandMasterList() As DataSet
        Dim DS As System.Data.DataSet
        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_bind_brand_list]", Data.CommandType.StoredProcedure)
        ' 08-12-2026 MUKESH BHAGAT: brand dropdowns show the name without the "-code" the procedure adds
        If DS IsNot Nothing AndAlso DS.Tables.Count > 0 AndAlso DS.Tables(0).Columns.Contains("brand_name") AndAlso DS.Tables(0).Columns.Contains("brand_id") Then
            DS.Tables(0).Columns("brand_name").ReadOnly = False
            For Each r As System.Data.DataRow In DS.Tables(0).Rows
                Dim name As String = Convert.ToString(r("brand_name")).Trim()
                Dim tail As String = "-" & Convert.ToString(r("brand_id")).Trim()
                If name.EndsWith(tail, StringComparison.OrdinalIgnoreCase) Then r("brand_name") = name.Substring(0, name.Length - tail.Length)
            Next
        End If
        Return DS
    End Function
#End Region

#Region "Raw Material Master"
    Public Function GetRawMatList(ByVal searchText As String) As DataSet
        Dim ds As DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@search_key"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(searchText), CObj(searchText.Trim()), DBNull.Value)

        ds = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetRawmaterialData]", CommandType.StoredProcedure, sqlParams)
        Return ds
    End Function
    Public Function GetRawMaterial_SearchList(ByVal searchText As String) As DataSet
        Dim ds As DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@search_key"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(searchText), CObj(searchText.Trim()), DBNull.Value)

        ds = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetRawmaterial]", CommandType.StoredProcedure, sqlParams)
        Return ds
    End Function
    Function InsertUpdateRawMatMasterDtls(ByRef entity As RawMaterialMasterEntity) As Integer
        Dim sqlConn As SqlConnection = Nothing
        sqlConn = DBFactory.GetHelper.OpenConnection()
        Dim MsgID As Integer

        Dim sqlParams(4) As SqlParameter
        Try
            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@rawmat_code"
            sqlParams(0).SqlDbType = SqlDbType.VarChar
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = entity.RawMatCode

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@active"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = entity.ActiveStatus

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@user_id"
            sqlParams(2).SqlDbType = SqlDbType.VarChar
            sqlParams(2).Direction = Data.ParameterDirection.Input
            sqlParams(2).Value = entity.CreatedUser

            sqlParams(3) = New SqlParameter()
            sqlParams(3).ParameterName = "@trantype"
            sqlParams(3).SqlDbType = SqlDbType.Int
            sqlParams(3).Direction = Data.ParameterDirection.Input
            sqlParams(3).Value = entity.Trantype

            sqlParams(4) = New SqlParameter()
            sqlParams(4).ParameterName = "@outputCode"
            sqlParams(4).DbType = DbType.Int64
            sqlParams(4).Direction = Data.ParameterDirection.Output
            sqlParams(4).Size = 100

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_rawmat_insertupdate]"
            sqlCmd.Parameters.AddRange(sqlParams)
            sqlCmd.ExecuteNonQuery()
            MsgID = CType(sqlParams(4).Value, Integer)
        Catch ex As Exception
            Throw ex
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try
        Return MsgID
    End Function
    Function GetRawmaterialMstrList() As DataSet
        Dim DS As System.Data.DataSet
        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetRawmaterialDataList]", Data.CommandType.StoredProcedure)
        Return DS
    End Function
    Public Function GetRawmaterialBergerCodeLinking(ByVal rmName As String, ByVal bergerCode As String, ByVal status As String, Optional ByVal itemType As String = "") As DataSet
        Dim ds As DataSet
        Dim sqlParams(3) As SqlParameter
        sqlParams(3) = ScopeParam("@item_type", itemType, 3)          ' 02-11-2026: 'RM' / 'PKG' / empty = both

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@rm_name"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(rmName), CObj(rmName.Trim()), DBNull.Value)

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@berger_code"
        sqlParams(1).DbType = DbType.String
        sqlParams(1).Direction = ParameterDirection.Input
        sqlParams(1).Value = If(Not String.IsNullOrWhiteSpace(bergerCode), CObj(bergerCode.Trim()), DBNull.Value)

        sqlParams(2) = New SqlParameter()
        sqlParams(2).ParameterName = "@status"
        sqlParams(2).DbType = DbType.String
        sqlParams(2).Direction = ParameterDirection.Input
        sqlParams(2).Value = If(Not String.IsNullOrWhiteSpace(status), CObj(status.Trim()), DBNull.Value)

        ds = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetRawmaterialBergerCodeLinking]", CommandType.StoredProcedure, sqlParams)
        Return ds
    End Function
    Public Function GetOpcSkuPrdCodeList() As DataSet
        Dim ds As DataSet
        ds = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_prd_code_list]", CommandType.StoredProcedure)
        Return ds
    End Function
    ''' <summary>[opc_rm_berger_item_list] Berger Code dropdown of RawMaterialCodeLinking.aspx: active raw material items of
    ''' RFQDB.MSTR.item_mstr (po_item_category 'RM'), columns prd_code / prd_name. Author: MUKESH BHAGAT 30-10-2026.</summary>
    Public Function GetRmBergerItemList() As DataSet
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_rm_berger_item_list]", CommandType.StoredProcedure)
    End Function
    ''' <summary>[opc_rm_berger_item_search] one page of RM items matching searchKey (code or description); total_rows for paging.
    ''' Lazy-loading Berger Code dropdown of RawMaterialCodeLinking.aspx. Author: MUKESH BHAGAT 30-10-2026.</summary>
    Public Function SearchRmBergerItems(ByVal searchKey As String, ByVal pageIndex As Integer, ByVal pageSize As Integer, Optional ByVal itemType As String = "RM") As DataSet
        Dim p() As SqlParameter = {ScopeParam("@search_key", searchKey, 100),
                                   New SqlParameter("@page_index", SqlDbType.Int) With {.Value = pageIndex},
                                   New SqlParameter("@page_size", SqlDbType.Int) With {.Value = pageSize},
                                   New SqlParameter("@item_type", SqlDbType.VarChar, 3) With {.Value = If(String.Equals(itemType, "PKG", StringComparison.OrdinalIgnoreCase), "PKG", "RM")}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_rm_berger_item_search]", CommandType.StoredProcedure, p)
    End Function
    ''' <summary>[opc_rm_berger_item_search @codes] labels of the given item codes (comma separated), for the rows already linked.</summary>
    Public Function GetRmBergerItemNames(ByVal codesCsv As String) As DataSet
        Dim p() As SqlParameter = {New SqlParameter("@codes", SqlDbType.VarChar, -1) With {.Value = If(String.IsNullOrWhiteSpace(codesCsv), CObj(DBNull.Value), codesCsv)}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_rm_berger_item_search]", CommandType.StoredProcedure, p)
    End Function
    Function InsertUpdateRawmaterialBergerCodeLinking(ByVal userId As String, ByVal tbl As DataTable) As Integer
        Dim sqlConn As SqlConnection = Nothing
        Dim sqlTrans As SqlTransaction = Nothing
        Dim numRowsAffected As Integer

        sqlConn = DBFactory.GetHelper.OpenConnection()
        sqlTrans = sqlConn.BeginTransaction()

        Dim sqlParams(1) As SqlParameter
        Try
            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@tbl"
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = tbl

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@user_id"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = userId

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[InsertUpdateRawmaterialBergerCodeLinking]"

            sqlCmd.Parameters.AddRange(sqlParams)
            numRowsAffected = sqlCmd.ExecuteNonQuery()
            sqlTrans.Commit()
        Catch ex As SqlException
            If (sqlTrans IsNot Nothing) Then
                sqlTrans.Rollback()
            End If
            Throw
        Catch ex As Exception
            If (sqlTrans IsNot Nothing) Then
                sqlTrans.Rollback()
            End If
            Throw
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try

        Return numRowsAffected
    End Function

#End Region

#Region "vendor rawmaterial linking"
    Function GetRawMaterialByVendorId(ByVal vendorid As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendorid"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = vendorid

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[get_rawmat_list_for_vendor_link]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function
    Function InsertVendorRawmaterialLink(ByVal user_id As String, ByVal tbl As DataTable) As Integer
        Dim sqlConn As SqlConnection = Nothing
        Dim sqlTrans As SqlTransaction = Nothing
        Dim numRowsAffected As Integer
        sqlConn = DBFactory.GetHelper.OpenConnection
        sqlTrans = sqlConn.BeginTransaction

        Dim sqlParams(1) As SqlParameter
        Try
            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@tbl"
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = tbl

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@userid"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = user_id

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[vendor_rawmaterial_link_insert]"

            sqlCmd.Parameters.AddRange(sqlParams)
            numRowsAffected = sqlCmd.ExecuteNonQuery()

            sqlTrans.Commit()
        Catch ex As SqlException
            If (sqlTrans IsNot Nothing) Then
                sqlTrans.Rollback()
            End If
            Throw
        Catch ex As Exception
            If (sqlTrans IsNot Nothing) Then
                sqlTrans.Rollback()
            End If
            Throw
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try
        Return numRowsAffected
    End Function
    Public Function GetVendorRawMatEditList(ByVal vendorid As String) As DataSet
        Dim ds As DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendor_id"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = ParameterDirection.Input
        sqlParams(0).Value = vendorid

        ds = DBFactory.GetHelper().ExecuteDataSet("[dbo].[getvendor_rawmateriallink_editdata]", CommandType.StoredProcedure, sqlParams)
        Return ds
    End Function
    Function GetRawmaterialList(ByVal vendorid As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendor_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(vendorid), CObj(vendorid.Trim()), DBNull.Value)

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[getvendor_rawmateriallist]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function
    Function UpdateVendorRawMaterialLink(ByVal linkId As Integer,
                                     ByVal active As String,
                                     ByVal userId As String) As Integer

        Dim sqlConn As SqlConnection = Nothing
        Dim rowsAffected As Integer = 0

        Try
            sqlConn = DBFactory.GetHelper.OpenConnection()

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[vendor_rawmaterial_link_update]"

            sqlCmd.Parameters.AddWithValue("@lin_id", linkId)
            sqlCmd.Parameters.AddWithValue("@active", active)
            sqlCmd.Parameters.AddWithValue("@user_id", userId)

            rowsAffected = sqlCmd.ExecuteNonQuery()

        Catch ex As Exception
            Throw ex

        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try

        Return rowsAffected

    End Function

    Function GetVendorList(ByVal searchText As String) As DataSet
        Dim ds As DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@search_key"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(searchText), CObj(searchText.Trim()), DBNull.Value)

        ds = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetVendor_List]", Data.CommandType.StoredProcedure, sqlParams)
        Return ds
    End Function
#End Region

#Region "formulation master"
    Function GetProduct(ByVal searchText As String) As DataSet
        'Dim DS As System.Data.DataSet
        'DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetProduct_List]", Data.CommandType.StoredProcedure)
        'Return DS
        Dim ds As DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@search_key"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(searchText), CObj(searchText.Trim()), DBNull.Value)

        ds = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetProduct_List]", Data.CommandType.StoredProcedure, sqlParams)
        Return ds
    End Function
    Function GetShadeCodeList(ByVal productcode As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@product_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = productcode

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetShade_List]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function
    Function GetRawMaterial() As DataSet
        Dim DS As System.Data.DataSet
        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetRawMaterialDtls]", Data.CommandType.StoredProcedure)
        Return DS
    End Function
    Public Function InsertFormulation(ByVal headerid As Integer, ByVal brandCode As String,
                                  ByVal rawMatCode As String,
                                  ByVal productCode As String,
                                  ByVal user_id As String,
                                  ByVal tbl As DataTable) As Integer

        Dim sqlConn As SqlConnection = Nothing
        Dim sqlTrans As SqlTransaction = Nothing
        Dim numRowsAffected As Integer

        sqlConn = DBFactory.GetHelper.OpenConnection
        sqlTrans = sqlConn.BeginTransaction

        Dim sqlParams(5) As SqlParameter

        Try

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@headerid"
            sqlParams(0).SqlDbType = SqlDbType.Int
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = headerid

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@opc_brand_code"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = brandCode

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@opc_rawmat_code"
            sqlParams(2).SqlDbType = SqlDbType.VarChar
            sqlParams(2).Direction = ParameterDirection.Input
            sqlParams(2).Value = rawMatCode

            sqlParams(3) = New SqlParameter()
            sqlParams(3).ParameterName = "@opc_product_code"
            sqlParams(3).SqlDbType = SqlDbType.VarChar
            sqlParams(3).Direction = ParameterDirection.Input
            sqlParams(3).Value = productCode

            sqlParams(4) = New SqlParameter()
            sqlParams(4).ParameterName = "@created_user"
            sqlParams(4).SqlDbType = SqlDbType.VarChar
            sqlParams(4).Direction = ParameterDirection.Input
            sqlParams(4).Value = user_id

            sqlParams(5) = New SqlParameter()
            sqlParams(5).ParameterName = "@FormulationDetails"
            sqlParams(5).SqlDbType = SqlDbType.Structured
            sqlParams(5).TypeName = "dbo.tbl_opc_formulation_dtls"
            sqlParams(5).Direction = ParameterDirection.Input
            sqlParams(5).Value = tbl

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_formulation_insert]"

            sqlCmd.Parameters.AddRange(sqlParams)
            Using dr As SqlDataReader = sqlCmd.ExecuteReader()
                If dr.Read() AndAlso Not IsDBNull(dr("Status")) Then
                    numRowsAffected = Convert.ToInt32(dr("Status"))
                Else
                    numRowsAffected = 0
                End If
            End Using
            sqlTrans.Commit()

        Catch ex As Exception

            If (sqlTrans IsNot Nothing) Then
                sqlTrans.Rollback()
            End If

            Throw ex

        Finally

            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If

        End Try

        Return numRowsAffected

    End Function
    Function GetFormulationDataList(ByVal brandcode As String, ByVal rawmatcode As String, ByVal productcode As String, ByVal vendorcode As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(3) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@brand_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(brandcode), CObj(brandcode.Trim()), DBNull.Value)

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@rawmat_code"
        sqlParams(1).DbType = DbType.String
        sqlParams(1).Direction = Data.ParameterDirection.Input
        sqlParams(1).Value = If(Not String.IsNullOrWhiteSpace(rawmatcode), CObj(rawmatcode.Trim()), DBNull.Value)

        sqlParams(2) = New SqlParameter()
        sqlParams(2).ParameterName = "@product_code"
        sqlParams(2).DbType = DbType.String
        sqlParams(2).Direction = Data.ParameterDirection.Input
        sqlParams(2).Value = If(Not String.IsNullOrWhiteSpace(productcode), CObj(productcode.Trim()), DBNull.Value)

        sqlParams(3) = New SqlParameter()
        sqlParams(3).ParameterName = "@vendor_code"
        sqlParams(3).DbType = DbType.String
        sqlParams(3).Direction = Data.ParameterDirection.Input
        sqlParams(3).Value = If(Not String.IsNullOrWhiteSpace(vendorcode), CObj(vendorcode.Trim()), DBNull.Value)

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[getformulation_datalist]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function
    Function GetFormulationEditList(ByVal brandcode As String, ByVal rawmatcode As Integer, ByVal productcode As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(2) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@brandcode"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(brandcode), CObj(brandcode.Trim()), DBNull.Value)

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@rawcode"
        sqlParams(1).DbType = DbType.Int32
        sqlParams(1).Direction = Data.ParameterDirection.Input
        sqlParams(1).Value = rawmatcode

        sqlParams(2) = New SqlParameter()
        sqlParams(2).ParameterName = "@producode"
        sqlParams(2).DbType = DbType.String
        sqlParams(2).Direction = Data.ParameterDirection.Input
        sqlParams(2).Value = If(Not String.IsNullOrWhiteSpace(productcode), CObj(productcode.Trim()), DBNull.Value)

        'DS = DBFactory.GetHelper().ExecuteDataSet("dbo.opc_get_formulation_for_edit", Data.CommandType.StoredProcedure, sqlParams)
        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_formulation_for_view]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function

    Public Function Insert_Formulation(ByVal headerid As Integer, ByVal brandCode As String, ByVal UnitCode As String, ByVal productCode As String, ByVal tbl As DataTable, ByVal user_id As String) As Integer
        Dim ignoredHeaderId As Integer = 0
        Return Insert_Formulation(headerid, brandCode, UnitCode, productCode, tbl, user_id, ignoredHeaderId)
    End Function

    ''' <summary>Same as above but also returns the HeaderID emitted by [opc_formulationinsert] (added by MUKESH BHAGAT on 09-Oct-2026 for Product_Formulation).</summary>
    Public Function Insert_Formulation(ByVal headerid As Integer, ByVal brandCode As String, ByVal UnitCode As String, ByVal productCode As String, ByVal tbl As DataTable, ByVal user_id As String, ByRef headerIdOut As Integer) As Integer

        Dim sqlConn As SqlConnection = Nothing
        Dim sqlTrans As SqlTransaction = Nothing
        Dim numRowsAffected As Integer
        headerIdOut = 0

        sqlConn = DBFactory.GetHelper.OpenConnection
        sqlTrans = sqlConn.BeginTransaction
        Dim sqlParams(5) As SqlParameter

        Try
            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@headerid"
            sqlParams(0).SqlDbType = SqlDbType.Int
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = headerid

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@opc_brand_code"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = brandCode

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@unit_code"
            sqlParams(2).SqlDbType = SqlDbType.VarChar
            sqlParams(2).Direction = ParameterDirection.Input
            sqlParams(2).Value = UnitCode

            sqlParams(3) = New SqlParameter()
            sqlParams(3).ParameterName = "@opc_product_code"
            sqlParams(3).SqlDbType = SqlDbType.VarChar
            sqlParams(3).Direction = ParameterDirection.Input
            sqlParams(3).Value = productCode

            sqlParams(4) = New SqlParameter()
            sqlParams(4).ParameterName = "@FormulationDetails"
            sqlParams(4).SqlDbType = SqlDbType.Structured
            sqlParams(4).TypeName = "dbo.tbl_opc_formula_dtls"
            sqlParams(4).Direction = ParameterDirection.Input
            sqlParams(4).Value = tbl

            sqlParams(5) = New SqlParameter()
            sqlParams(5).ParameterName = "@created_user"
            sqlParams(5).SqlDbType = SqlDbType.VarChar
            sqlParams(5).Direction = ParameterDirection.Input
            sqlParams(5).Value = user_id

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_formulationinsert]"

            sqlCmd.Parameters.AddRange(sqlParams)
            Using dr As SqlDataReader = sqlCmd.ExecuteReader()
                If dr.Read() AndAlso Not IsDBNull(dr("Status")) Then
                    numRowsAffected = Convert.ToInt32(dr("Status"))
                    ' the SP returns HeaderID only on success (Status = 1)
                    For i As Integer = 0 To dr.FieldCount - 1
                        If String.Equals(dr.GetName(i), "HeaderID", StringComparison.OrdinalIgnoreCase) AndAlso Not dr.IsDBNull(i) Then
                            headerIdOut = Convert.ToInt32(dr.GetValue(i))
                        End If
                    Next
                Else
                    numRowsAffected = 0
                End If
            End Using
            sqlTrans.Commit()

        Catch ex As Exception

            If (sqlTrans IsNot Nothing) Then
                sqlTrans.Rollback()
            End If
            Throw ex
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try
        Return numRowsAffected
    End Function
    Public Shared Async Function PostApiWithHeadersToDataSet(ByVal apiUrl As String, ByVal postBody As Object) As Task(Of DataSet)
        Dim ds As DataSet = New DataSet()

        Try
            Dim jsonBody As String = JsonConvert.SerializeObject(postBody)
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12
            Dim httpWReq As HttpWebRequest = CType(WebRequest.Create(apiUrl), HttpWebRequest)
            httpWReq.Accept = "application/json"
            httpWReq.Method = "POST"
            httpWReq.ContentType = "application/json"
            httpWReq.Headers.Add("Authorization", "Basic " & ConfigurationManager.AppSettings("BerGerWebAPIAuthToken").ToString())
            Dim encoding = New UTF8Encoding()
            Dim data = encoding.GetBytes(jsonBody)
            httpWReq.ContentLength = data.Length

            Using stream = httpWReq.GetRequestStream()
                stream.Write(data, 0, data.Length)
            End Using

            Dim httpResponse As HttpWebResponse = CType(httpWReq.GetResponse(), HttpWebResponse)
            Dim responseJson As String = New StreamReader(httpResponse.GetResponseStream()).ReadToEnd()
            Dim jObject As JObject = JObject.Parse(responseJson)
            Dim detailsArray As JArray = CType(jObject("Details"), JArray)
            Dim table As DataTable = detailsArray.ToObject(Of DataTable)()
            ds.Tables.Add(table)
            Return ds
        Catch ex As Exception
            Dim exMsg = ex.Message
        End Try

        Return ds
    End Function
#End Region

#Region "Raw Material Vendor Master"
    Function InsertUpdateRawMaterialVendorMasterDtls(ByRef entity As RawMaterialVendorMasterEntity) As Integer
        Dim sqlConn As SqlConnection = Nothing
        sqlConn = DBFactory.GetHelper.OpenConnection()
        Dim MsgID As Integer

        Dim sqlParams(13) As SqlParameter
        Try
            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@vendor_code"
            sqlParams(0).SqlDbType = SqlDbType.VarChar
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = entity.VendorCode

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@vendor_name"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = entity.VendorName

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@gst_registration_number"
            sqlParams(2).SqlDbType = SqlDbType.VarChar
            sqlParams(2).Direction = Data.ParameterDirection.Input
            sqlParams(2).Value = entity.GstRegistrationNumber

            sqlParams(3) = New SqlParameter()
            sqlParams(3).ParameterName = "@address"
            sqlParams(3).SqlDbType = SqlDbType.VarChar
            sqlParams(3).Direction = Data.ParameterDirection.Input
            sqlParams(3).Value = entity.Address

            sqlParams(4) = New SqlParameter()
            sqlParams(4).ParameterName = "@city"
            sqlParams(4).SqlDbType = SqlDbType.VarChar
            sqlParams(4).Direction = Data.ParameterDirection.Input
            sqlParams(4).Value = entity.Vendor_City

            sqlParams(5) = New SqlParameter()
            sqlParams(5).ParameterName = "@state"
            sqlParams(5).SqlDbType = SqlDbType.VarChar
            sqlParams(5).Direction = Data.ParameterDirection.Input
            sqlParams(5).Value = entity.Vendor_State

            sqlParams(6) = New SqlParameter()
            sqlParams(6).ParameterName = "@pincode"
            sqlParams(6).SqlDbType = SqlDbType.VarChar
            sqlParams(6).Direction = Data.ParameterDirection.Input
            sqlParams(6).Value = entity.Vendor_PinCode

            sqlParams(7) = New SqlParameter()
            sqlParams(7).ParameterName = "@contact_person"
            sqlParams(7).SqlDbType = SqlDbType.VarChar
            sqlParams(7).Direction = Data.ParameterDirection.Input
            sqlParams(7).Value = entity.ContactPerson

            sqlParams(8) = New SqlParameter()
            sqlParams(8).ParameterName = "@mobile_number"
            sqlParams(8).SqlDbType = SqlDbType.VarChar
            sqlParams(8).Direction = Data.ParameterDirection.Input
            sqlParams(8).Value = entity.MobileNumber

            sqlParams(9) = New SqlParameter()
            sqlParams(9).ParameterName = "@email_address"
            sqlParams(9).SqlDbType = SqlDbType.VarChar
            sqlParams(9).Direction = Data.ParameterDirection.Input
            sqlParams(9).Value = entity.EmailAddress

            sqlParams(10) = New SqlParameter()
            sqlParams(10).ParameterName = "@active"
            sqlParams(10).SqlDbType = SqlDbType.VarChar
            sqlParams(10).Direction = Data.ParameterDirection.Input
            sqlParams(10).Value = entity.ActiveStatus

            sqlParams(11) = New SqlParameter()
            sqlParams(11).ParameterName = "@user_id"
            sqlParams(11).SqlDbType = SqlDbType.VarChar
            sqlParams(11).Direction = Data.ParameterDirection.Input
            sqlParams(11).Value = entity.CreatedUser

            sqlParams(12) = New SqlParameter()
            sqlParams(12).ParameterName = "@trantype"
            sqlParams(12).SqlDbType = SqlDbType.Int
            sqlParams(12).Direction = Data.ParameterDirection.Input
            sqlParams(12).Value = entity.Trantype

            sqlParams(13) = New SqlParameter()
            sqlParams(13).ParameterName = "@outputCode"
            sqlParams(13).DbType = DbType.Int64
            sqlParams(13).Direction = Data.ParameterDirection.Output
            sqlParams(13).Size = 100

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_rawmaterial_vendor_insertupdate]"
            sqlCmd.Parameters.AddRange(sqlParams)
            sqlCmd.ExecuteNonQuery()
            MsgID = CType(sqlParams(13).Value, Integer)
        Catch ex As Exception
            Throw ex
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try
        Return MsgID
    End Function
    Function GetRawMaterialVendorMasterList(Optional ByVal vendorName As String = "") As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendor_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(vendorName), CObj(vendorName.Trim()), DBNull.Value)

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_rawmaterial_vendor_list]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function
    Function GetRawMaterialVendorMasterEdit(ByVal vendorCode As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendor_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = vendorCode

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_rawmaterial_vendor_edit]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function
    Function GetNextRawMaterialVendorCode() As DataSet
        Dim DS As System.Data.DataSet

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_rawmaterial_vendor_next_code]", CommandType.StoredProcedure)

        'If Not (DS Is Nothing) AndAlso DS.Tables.Count > 0 AndAlso Not (DS.Tables(0) Is Nothing) AndAlso DS.Tables(0).Rows.Count > 0 Then
        '    Return Convert.ToString(DS.Tables(0).Rows(0)("vendor_code")).Trim()
        'End If

        'Return String.Empty
        Return DS
    End Function
    Function GetRawMaterialVendorList() As DataSet
        Dim DS As System.Data.DataSet
        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[getrawmat_vendorlist]", CommandType.StoredProcedure)
        Return DS
    End Function
    Function GetRawMaterialVendorList_vr1() As DataSet
        Dim DS As System.Data.DataSet
        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[getrawmat_vendorlist_vr1]", CommandType.StoredProcedure)
        Return DS
    End Function
#End Region

#Region "Raw Material Requisition"
    Function InsertUpdateRawMaterialRequisition(ByRef entity As RawMaterialRequisitionHeaderEntity, ByVal dtDetails As DataTable) As Integer

        Dim sqlConn As SqlConnection = Nothing
        sqlConn = DBFactory.GetHelper.OpenConnection()
        Dim MsgID As Integer
        Dim sqlParams(7) As SqlParameter

        Try

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@orh_Id"
            sqlParams(0).SqlDbType = SqlDbType.Int
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = entity.RequestId

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@vendor_code"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Size = 50
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = entity.VendorCode

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@rawmaterial_vender_code"
            sqlParams(2).SqlDbType = SqlDbType.VarChar
            sqlParams(2).Size = 50
            sqlParams(2).Direction = Data.ParameterDirection.Input
            sqlParams(2).Value = entity.RawMaterialVendorCode

            sqlParams(3) = New SqlParameter()
            sqlParams(3).ParameterName = "@user_id"
            sqlParams(3).SqlDbType = SqlDbType.VarChar
            sqlParams(3).Size = 50
            sqlParams(3).Direction = Data.ParameterDirection.Input
            sqlParams(3).Value = entity.CreatedUser

            sqlParams(4) = New SqlParameter()
            sqlParams(4).ParameterName = "@tran_type"
            sqlParams(4).SqlDbType = SqlDbType.Int
            sqlParams(4).Direction = Data.ParameterDirection.Input
            sqlParams(4).Value = entity.Trantype

            sqlParams(5) = New SqlParameter()
            sqlParams(5).ParameterName = "@tbl_opc_request_dtls"
            sqlParams(5).SqlDbType = SqlDbType.Structured
            sqlParams(5).Direction = Data.ParameterDirection.Input
            sqlParams(5).TypeName = "dbo.tbl_opc_request_dtls"
            sqlParams(5).Value = dtDetails

            sqlParams(6) = New SqlParameter()
            sqlParams(6).ParameterName = "@outputCode"
            sqlParams(6).SqlDbType = SqlDbType.Int
            sqlParams(6).Direction = Data.ParameterDirection.Output

            sqlParams(7) = New SqlParameter()
            sqlParams(7).ParameterName = "@pono"
            sqlParams(7).SqlDbType = SqlDbType.VarChar
            sqlParams(7).Size = 50
            sqlParams(7).Direction = Data.ParameterDirection.Input
            sqlParams(7).Value = entity.PONO

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_rawmaterial_request_insert_update]"
            sqlCmd.Parameters.AddRange(sqlParams)
            sqlCmd.ExecuteNonQuery()

            If Not IsDBNull(sqlParams(6).Value) Then
                MsgID = Convert.ToInt32(sqlParams(6).Value)
                entity.RequestId = MsgID
            End If
        Catch ex As Exception
            Throw ex
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try
        Return MsgID
    End Function
    Function GetRawMaterialRequestList(ByVal vendorCode As String, ByVal rawmat_vendorCode As String, ByVal approval_status As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(2) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendor_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(vendorCode), CObj(vendorCode.Trim()), DBNull.Value)

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@rawmat_vendor_code"
        sqlParams(1).DbType = DbType.String
        sqlParams(1).Direction = Data.ParameterDirection.Input
        sqlParams(1).Value = If(Not String.IsNullOrWhiteSpace(rawmat_vendorCode), CObj(rawmat_vendorCode.Trim()), DBNull.Value)

        sqlParams(2) = New SqlParameter()
        sqlParams(2).ParameterName = "@approval_status"
        sqlParams(2).DbType = DbType.String
        sqlParams(2).Direction = Data.ParameterDirection.Input
        sqlParams(2).Value = If(Not String.IsNullOrWhiteSpace(approval_status), CObj(approval_status.Trim()), DBNull.Value)

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[getrawmaterial_requisitionlist]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function
    Function GetRawMaterialRequesteditt(ByVal requestid As Integer) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@requestid"
        sqlParams(0).DbType = DbType.Int32
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = requestid

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[getrawmaterial_requisition_editdata]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function
    Function ApproveRawMaterialRequest(ByVal userId As String, ByVal dtApprove As DataTable) As Integer
        Dim sqlConn As SqlConnection = Nothing
        Dim outputCode As Integer = 0
        Dim sqlParams(2) As SqlParameter

        Try
            If dtApprove Is Nothing OrElse dtApprove.Rows.Count = 0 Then
                Return 0
            End If

            sqlConn = DBFactory.GetHelper.OpenConnection()

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@user_id"
            sqlParams(0).SqlDbType = SqlDbType.VarChar
            sqlParams(0).Size = 50
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = userId

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@tbl_opc_request_approve"
            sqlParams(1).SqlDbType = SqlDbType.Structured
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).TypeName = "dbo.tbl_opc_request_approve"
            sqlParams(1).Value = dtApprove

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@outputCode"
            sqlParams(2).SqlDbType = SqlDbType.Int
            sqlParams(2).Direction = Data.ParameterDirection.Output

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_rawmaterial_request_approve]"
            sqlCmd.Parameters.AddRange(sqlParams)
            sqlCmd.ExecuteNonQuery()

            If Not IsDBNull(sqlParams(2).Value) Then
                outputCode = Convert.ToInt32(sqlParams(2).Value)
            End If
        Catch ex As Exception
            Throw ex
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try

        Return outputCode
    End Function
    Public Function GetUnitName(ByVal active As String) As DataSet
        Dim PrjectList As DataSet

        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@active"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = active

        PrjectList = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetUnitList]", Data.CommandType.StoredProcedure, sqlParams)
        Return PrjectList

    End Function

    Public Function GetFormulationList(ByVal fh_unit As String) As DataSet
        Dim PrjectList As DataSet

        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendor_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = fh_unit

        PrjectList = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_sku_list]", Data.CommandType.StoredProcedure, sqlParams)
        Return PrjectList

    End Function

    Public Function GetFormulationRateRevisionFlagged(ByVal vendor_code As String) As DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendor_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(vendor_code), CObj(vendor_code.Trim()), DBNull.Value)

        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_rate_revision_flagged]", Data.CommandType.StoredProcedure, sqlParams)
    End Function

    Public Function GetFormulationRawmatList(ByVal sf_id As Integer) As DataSet
        Dim PrjectList As DataSet

        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@sf_id"
        sqlParams(0).DbType = DbType.Int32
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = sf_id

        PrjectList = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_rawmat_list]", Data.CommandType.StoredProcedure, sqlParams)
        Return PrjectList

    End Function

    Public Function GetFormulationPackagingList(ByVal sf_id As Integer) As DataSet
        Dim PrjectList As DataSet

        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@sf_id"
        sqlParams(0).DbType = DbType.Int32
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = sf_id

        PrjectList = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_packaging_list]", Data.CommandType.StoredProcedure, sqlParams)
        Return PrjectList

    End Function

    Public Function GetFormulationRateRevisionList(ByVal vendor_code As String) As DataSet
        Dim PrjectList As DataSet

        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendor_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(vendor_code), CObj(vendor_code.Trim()), DBNull.Value)

        PrjectList = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_rate_revision_list]", Data.CommandType.StoredProcedure, sqlParams)
        Return PrjectList

    End Function

    ''' <summary>HO opens the formulations for a rate revision. 03-12-2026 MUKESH BHAGAT: the remark is mandatory (stored on the release, shown to the vendor).</summary>
    Function ApproveFormulationRateRevision(ByVal sfIds As DataTable, Optional ByVal userId As String = "", Optional ByVal remarks As String = "") As Integer
        Dim sqlConn As SqlConnection = Nothing
        Dim outputCode As Integer = 0
        Dim sqlParams(2) As SqlParameter

        Try
            If sfIds Is Nothing OrElse sfIds.Rows.Count = 0 Then
                Return 0
            End If

            sqlConn = DBFactory.GetHelper.OpenConnection()

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@sf_ids"
            sqlParams(0).SqlDbType = SqlDbType.Structured
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).TypeName = "dbo.tbl_opc_rate_revision_sf"
            sqlParams(0).Value = sfIds

            sqlParams(1) = New SqlParameter("@user_id", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(userId), CObj(DBNull.Value), userId.Trim())}
            sqlParams(2) = New SqlParameter("@remarks", SqlDbType.VarChar, 1000) With {.Value = If(String.IsNullOrWhiteSpace(remarks), CObj(DBNull.Value), remarks.Trim())}

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_sku_formulation_rate_revision]"
            sqlCmd.Parameters.AddRange(sqlParams)
            outputCode = sqlCmd.ExecuteNonQuery()
        Catch ex As Exception
            Throw ex
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try

        Return outputCode
    End Function

#Region "rate change request (vendor -> HO)  03-12-2026 MUKESH BHAGAT"
    ''' <summary>Pending / answered requests of a vendor (vendor user: always its own unit), HO: all or one vendor. status "" = all.</summary>
    Public Function GetRateChangeRequestList(ByVal vendorCode As String, Optional ByVal status As String = "") As DataSet
        Dim sqlParams(1) As SqlParameter
        sqlParams(0) = New SqlParameter("@vendor_code", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(vendorCode), CObj(DBNull.Value), vendorCode.Trim())}
        sqlParams(1) = New SqlParameter("@status", SqlDbType.VarChar, 12) With {.Value = If(String.IsNullOrWhiteSpace(status), CObj(DBNull.Value), status.Trim())}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_rate_change_request_list]", Data.CommandType.StoredProcedure, sqlParams)
    End Function

    ''' <summary>Vendor asks HO to open the selected formulations for a rate revision. Throws the procedure's message when a rule fails.</summary>
    Public Sub SaveRateChangeRequest(ByVal sfIds As DataTable, ByVal remarks As String, ByVal userId As String, ByVal vendorCode As String)
        RunRateChangeProc("[dbo].[opc_sku_rate_change_request_save]", sfIds, remarks, userId, vendorCode)
    End Sub

    ''' <summary>HO declines the pending request(s) of the selected formulations (remark mandatory). Throws the procedure's message when a rule fails.</summary>
    Public Sub DeclineRateChangeRequest(ByVal sfIds As DataTable, ByVal remarks As String, ByVal userId As String)
        RunRateChangeProc("[dbo].[opc_sku_rate_change_request_decline]", sfIds, remarks, userId, Nothing)
    End Sub

    Private Sub RunRateChangeProc(ByVal procName As String, ByVal sfIds As DataTable, ByVal remarks As String, ByVal userId As String, ByVal vendorCode As String)
        If sfIds Is Nothing OrElse sfIds.Rows.Count = 0 Then Throw New ApplicationException("Select at least one formulation.")
        Dim sqlConn As SqlConnection = Nothing
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection()
            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = procName
            Dim p As New SqlParameter("@sf_ids", SqlDbType.Structured) With {.TypeName = "dbo.tbl_opc_rate_revision_sf", .Value = sfIds}
            sqlCmd.Parameters.Add(p)
            sqlCmd.Parameters.Add(New SqlParameter("@remarks", SqlDbType.VarChar, 1000) With {.Value = If(remarks Is Nothing, "", remarks.Trim())})
            sqlCmd.Parameters.Add(New SqlParameter("@user_id", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(userId), CObj(DBNull.Value), userId.Trim())})
            If vendorCode IsNot Nothing Then sqlCmd.Parameters.Add(New SqlParameter("@vendor_code", SqlDbType.VarChar, 50) With {.Value = vendorCode.Trim()})
            sqlCmd.ExecuteNonQuery()
        Finally
            If sqlConn IsNot Nothing Then sqlConn.Close()
        End Try
    End Sub
#End Region

    'Function GetRawMaterial_Requesteditt(ByVal vendor_id As String, ByVal rawmat_vendorcode As String) As DataSet
    '    Dim DS As System.Data.DataSet
    '    Dim sqlParams(1) As SqlParameter

    '    sqlParams(0) = New SqlParameter()
    '    sqlParams(0).ParameterName = "@vendor_id"
    '    sqlParams(0).DbType = DbType.String
    '    sqlParams(0).Direction = Data.ParameterDirection.Input
    '    sqlParams(0).Value = vendor_id

    '    sqlParams(1) = New SqlParameter()
    '    sqlParams(1).ParameterName = "@rawmat_vendorcode"
    '    sqlParams(1).DbType = DbType.String
    '    sqlParams(1).Direction = Data.ParameterDirection.Input
    '    sqlParams(1).Value = rawmat_vendorcode

    '    DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[getrawmaterial_vendorlink_data]", Data.CommandType.StoredProcedure, sqlParams)
    '    Return DS
    'End Function
    Function GetRawMaterial_Requesteditt(ByVal vendor_id As String, ByVal pono As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(1) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendor_id"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = vendor_id

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@pono"
        sqlParams(1).DbType = DbType.String
        sqlParams(1).Direction = Data.ParameterDirection.Input
        sqlParams(1).Value = pono

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[getrawmaterial_vendorlink_data]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function

    Public Function GetPoList(ByVal unit As String, ByVal supplier As String) As DataSet
        Dim PrjectList As DataSet

        Dim sqlParams(1) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@unit"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = unit

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@supplier"
        sqlParams(1).DbType = DbType.String
        sqlParams(1).Direction = Data.ParameterDirection.Input
        sqlParams(1).Value = supplier

        PrjectList = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetVendorWisePo]", Data.CommandType.StoredProcedure, sqlParams)
        Return PrjectList

    End Function
    Public Function GetRequest_PendingCount(ByVal po As String) As DataSet
        Dim PrjectList As DataSet

        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@po_no"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = po

        PrjectList = DBFactory.GetHelper().ExecuteDataSet("dbo.Get_Latest_Approved_OPC_Request", Data.CommandType.StoredProcedure, sqlParams)
        Return PrjectList

    End Function
#End Region

#Region "Receipt Raw Material"
    Function GetRawMaterialReceiptList(ByVal rmvendorcode As String, ByVal status As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(1) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@rmVendor_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(rmvendorcode), CObj(rmvendorcode.Trim()), DBNull.Value)

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@status"
        sqlParams(1).DbType = DbType.String
        sqlParams(1).Direction = Data.ParameterDirection.Input
        sqlParams(1).Value = If(Not String.IsNullOrWhiteSpace(status), CObj(status.Trim()), DBNull.Value)

        'DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_bulkreceiptlist]", Data.CommandType.StoredProcedure, sqlParams)
        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_bulkreceiptlist_vr1]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function
    Function GetRawMaterial_DespatchHdrList(ByVal despatchid As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@despatchid"
        sqlParams(0).DbType = DbType.Int32
        sqlParams(0).Direction = Data.ParameterDirection.Input
        Dim despatchIdValue As Integer = 0
        Integer.TryParse(despatchid, despatchIdValue)
        sqlParams(0).Value = despatchIdValue

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_getdespatch_headerdtls]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function

    Function GetRawMaterial_ReceivedHdrList(ByVal receiveid As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@receiveid"
        sqlParams(0).DbType = DbType.Int32
        sqlParams(0).Direction = Data.ParameterDirection.Input
        Dim receiveIdValue As Integer = 0
        Integer.TryParse(receiveid, receiveIdValue)
        sqlParams(0).Value = receiveIdValue

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_getreceived_headerdtls]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function

    Function InsertRawMaterialReceipt(ByVal dispatchId As Integer, ByVal userId As String, ByVal dtDetails As DataTable) As Integer
        Dim sqlConn As SqlConnection = Nothing
        Dim receiveId As Integer = 0
        Dim sqlParams(3) As SqlParameter

        Try
            sqlConn = DBFactory.GetHelper.OpenConnection()

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@dispatch_id"
            sqlParams(0).SqlDbType = SqlDbType.Int
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = dispatchId

            'sqlParams(1) = New SqlParameter()
            'sqlParams(1).ParameterName = "@inv_no"
            'sqlParams(1).SqlDbType = SqlDbType.VarChar
            'sqlParams(1).Size = 100
            'sqlParams(1).Direction = Data.ParameterDirection.Input
            'sqlParams(1).Value = If(String.IsNullOrWhiteSpace(invNo), CObj(DBNull.Value), invNo)

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@user_id"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Size = 50
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = If(String.IsNullOrWhiteSpace(userId), CObj(DBNull.Value), userId)

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@tbl"
            sqlParams(2).SqlDbType = SqlDbType.Structured
            sqlParams(2).Direction = Data.ParameterDirection.Input
            sqlParams(2).TypeName = "dbo.tbl_received_dtls"
            sqlParams(2).Value = dtDetails

            sqlParams(3) = New SqlParameter()
            sqlParams(3).ParameterName = "@outputCode"
            sqlParams(3).SqlDbType = SqlDbType.Int
            sqlParams(3).Direction = Data.ParameterDirection.Output

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_rawmaterial_receipt_insert]"
            sqlCmd.Parameters.AddRange(sqlParams)
            sqlCmd.ExecuteNonQuery()

            If Not IsDBNull(sqlParams(3).Value) Then
                Integer.TryParse(Convert.ToString(sqlParams(3).Value), receiveId)
            End If
        Catch ex As Exception
            Throw ex
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try

        Return receiveId
    End Function
#End Region

#Region "SKU formulation V2 (Product_Formulation: ratio + price + packaging, versioned) - added by MUKESH BHAGAT on 09-Oct-2026"
    ''' <summary>Result of [opc_sku_formulation_save]: Status 1 saved, 2 no change, 0 error.</summary>
    Public Class SkuFormulationSaveResult
        Public Property Status As Integer
        Public Property Message As String = ""
        Public Property HeaderId As Integer
        Public Property Version As Integer
        Public Property Cycle As Integer        ' V3: negotiation cycle (= release being negotiated)
        Public Property Revision As Integer     ' V3: revision inside the cycle
    End Class

    ''' <summary>Empty TVP tables with the exact column layout of the three table types.</summary>
    Public Shared Function NewSkuFormulationDtlTable() As DataTable
        Dim t As New DataTable()
        t.Columns.Add("srl", GetType(Integer))
        t.Columns.Add("rawmat_code", GetType(String))
        t.Columns.Add("ratio", GetType(Decimal))
        t.Columns.Add("price", GetType(Decimal))
        t.Columns.Add("uom", GetType(String))
        ' 26-10-2026: tbl_opc_sku_formulation_dtl on VMS_TEST was given md_price / site_price (NOT NULL) on 22-Oct by a parallel change;
        ' the page sends 0 for both - Material Dept figures of this design live in opc_sku_formulation_review. Remove when the type is reverted.
        t.Columns.Add("md_price", GetType(Decimal)).DefaultValue = 0D
        t.Columns.Add("site_price", GetType(Decimal)).DefaultValue = 0D
        Return t
    End Function

    Public Shared Function NewPackagingPackTable() As DataTable
        Dim t As New DataTable()
        t.Columns.Add("pack_key", GetType(Integer))
        t.Columns.Add("pack_size", GetType(String))
        t.Columns.Add("processing_fee", GetType(Decimal))
        t.Columns.Add("labour_charge", GetType(Decimal))
        t.Columns.Add("margin_pct", GetType(Decimal))
        Return t
    End Function

    Public Shared Function NewPackagingLineTable() As DataTable
        Dim t As New DataTable()
        t.Columns.Add("pack_key", GetType(Integer))
        t.Columns.Add("srl", GetType(Integer))
        t.Columns.Add("cost_name", GetType(String))
        t.Columns.Add("amount", GetType(Decimal))
        t.Columns.Add("item_code", GetType(String))       ' 02-11-2026: dbo.tbl_opc_packaging_line_v2 - the vendor's packaging item (empty = old line by name)
        Return t
    End Function

    ''' <summary>[opc_vendor_pkg_item_list] the active packaging items (type PKG) of a vendor unit: item_code, item_name (cost-name dropdown of a pack).</summary>
    Function GetVendorPkgItems(ByVal unitCode As String) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@unit_code", unitCode, 20)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_pkg_item_list]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_sku_formulation_save] - new version of brand+vendor+product with raw materials and packaging in one transaction.</summary>
    Function SaveSkuFormulation(ByVal brandCode As String, ByVal vendorCode As String, ByVal productCode As String, ByVal remarks As String,
                                ByVal dtl As DataTable, ByVal packs As DataTable, ByVal lines As DataTable, ByVal userId As String,
                                Optional ByVal role As String = "VENDOR", Optional ByVal hoRemarks As String = "", Optional ByVal lossPct As Decimal = 0D, Optional ByVal supplierCode As String = "",
                                Optional ByVal freightRate As Decimal = 0D, Optional ByVal discountRate As Decimal = 0D) As SkuFormulationSaveResult
        Dim result As New SkuFormulationSaveResult()
        Dim sqlConn As SqlConnection = Nothing
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection
            Dim sqlCmd As New SqlCommand("[dbo].[opc_sku_formulation_save]", sqlConn)
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.Parameters.Add("@brand_code", SqlDbType.VarChar, 50).Value = brandCode
            sqlCmd.Parameters.Add("@vendor_code", SqlDbType.VarChar, 50).Value = vendorCode
            sqlCmd.Parameters.Add("@product_code", SqlDbType.VarChar, 50).Value = productCode
            sqlCmd.Parameters.Add("@remarks", SqlDbType.VarChar, 500).Value = If(String.IsNullOrWhiteSpace(remarks), CObj(DBNull.Value), remarks.Trim())
            Dim pDtl As SqlParameter = sqlCmd.Parameters.Add("@dtl", SqlDbType.Structured) : pDtl.TypeName = "dbo.tbl_opc_sku_formulation_dtl" : pDtl.Value = dtl
            Dim pPack As SqlParameter = sqlCmd.Parameters.Add("@packs", SqlDbType.Structured) : pPack.TypeName = "dbo.tbl_opc_packaging_pack" : pPack.Value = packs
            Dim pLine As SqlParameter = sqlCmd.Parameters.Add("@lines", SqlDbType.Structured) : pLine.TypeName = "dbo.tbl_opc_packaging_line_v2" : pLine.Value = lines
            sqlCmd.Parameters.Add("@user_id", SqlDbType.VarChar, 50).Value = userId
            sqlCmd.Parameters.Add("@role", SqlDbType.VarChar, 10).Value = If(role = "HO", "HO", "VENDOR")
            sqlCmd.Parameters.Add("@ho_remarks", SqlDbType.VarChar, 1000).Value = If(String.IsNullOrWhiteSpace(hoRemarks), CObj(DBNull.Value), hoRemarks.Trim())
            sqlCmd.Parameters.Add("@loss_pct", SqlDbType.Decimal).Value = lossPct      ' process loss %, added to the SKU price (19-Oct-2026)
            sqlCmd.Parameters.Add("@supplier_code", SqlDbType.VarChar, 50).Value = If(String.IsNullOrWhiteSpace(supplierCode), CObj(DBNull.Value), supplierCode.Trim())      ' raw-material supplier (19-Oct-2026)
            Dim pFreight As SqlParameter = sqlCmd.Parameters.Add("@freight_rate", SqlDbType.Decimal) : pFreight.Precision = 18 : pFreight.Scale = 4 : pFreight.Value = freightRate      ' Rs per kg / litre, common to every pack (02-Nov-2026)
            Dim pDisc As SqlParameter = sqlCmd.Parameters.Add("@discount_rate", SqlDbType.Decimal) : pDisc.Precision = 18 : pDisc.Scale = 4 : pDisc.Value = discountRate      ' Rs per kg / litre deducted (07-Dec-2026)
            Using dr As SqlDataReader = sqlCmd.ExecuteReader()
                If dr.Read() Then
                    result.Status = If(IsDBNull(dr("Status")), 0, Convert.ToInt32(dr("Status")))
                    result.Message = If(IsDBNull(dr("Message")), "", Convert.ToString(dr("Message")))
                    result.HeaderId = If(IsDBNull(dr("HeaderID")), 0, Convert.ToInt32(dr("HeaderID")))
                    For i As Integer = 0 To dr.FieldCount - 1
                        Select Case dr.GetName(i).ToUpperInvariant()
                            Case "VERSION" : result.Version = If(dr.IsDBNull(i), 0, Convert.ToInt32(dr.GetValue(i)))
                            Case "CYCLE" : result.Cycle = If(dr.IsDBNull(i), 0, Convert.ToInt32(dr.GetValue(i)))
                            Case "REVISION" : result.Revision = If(dr.IsDBNull(i), 0, Convert.ToInt32(dr.GetValue(i)))
                        End Select
                    Next
                End If
            End Using
        Finally
            If sqlConn IsNot Nothing Then sqlConn.Close()
        End Try
        Return result
    End Function

    ' ---- Standard (universal) formulation entered by HO (Author: MUKESH BHAGAT 02-Nov-2026) ----
    ''' <summary>Empty TVP table with the layout of dbo.tbl_opc_std_formulation_line.</summary>
    Public Shared Function NewStdFormulationLineTable() As DataTable
        Dim t As New DataTable()
        t.Columns.Add("srl", GetType(Integer))
        t.Columns.Add("rawmat_code", GetType(String))
        t.Columns.Add("ratio_pct", GetType(Decimal))
        Return t
    End Function

    ''' <summary>[opc_sku_std_formulation_get] - table 0 = active header (no row when HO has not defined it), table 1 = raw materials (rawmat_code, rawmat_name, ratio_pct).</summary>
    Function GetStdFormulation(ByVal brandCode As String, ByVal productCode As String, ByVal shadeCode As String) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@brand_code", brandCode), ScopeParam("@product_code", productCode), New SqlParameter("@shade_code", SqlDbType.VarChar, 50) With {.Value = If(shadeCode, "").Trim()}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_std_formulation_get]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_sku_std_formulation_save] - HO saves a new version of the standard formulation. Status 1 saved, 2 no change, 0 error (Message).</summary>
    Function SaveStdFormulation(ByVal brandCode As String, ByVal productCode As String, ByVal shadeCode As String, ByVal lines As DataTable, ByVal userId As String) As SkuFormulationSaveResult
        Dim result As New SkuFormulationSaveResult()
        Dim sqlConn As SqlConnection = Nothing
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection
            Dim sqlCmd As New SqlCommand("[dbo].[opc_sku_std_formulation_save]", sqlConn)
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.Parameters.Add("@brand_code", SqlDbType.VarChar, 50).Value = brandCode
            sqlCmd.Parameters.Add("@product_code", SqlDbType.VarChar, 50).Value = productCode
            sqlCmd.Parameters.Add("@shade_code", SqlDbType.VarChar, 50).Value = If(shadeCode, "").Trim()
            Dim pLines As SqlParameter = sqlCmd.Parameters.Add("@lines", SqlDbType.Structured) : pLines.TypeName = "dbo.tbl_opc_std_formulation_line" : pLines.Value = lines
            sqlCmd.Parameters.Add("@user_id", SqlDbType.VarChar, 50).Value = userId
            Using dr As SqlDataReader = sqlCmd.ExecuteReader()
                If dr.Read() Then
                    result.Status = If(IsDBNull(dr("Status")), 0, Convert.ToInt32(dr("Status")))
                    result.Message = If(IsDBNull(dr("Message")), "", Convert.ToString(dr("Message")))
                    result.HeaderId = If(IsDBNull(dr("HeaderID")), 0, Convert.ToInt32(dr("HeaderID")))
                    result.Version = If(IsDBNull(dr("Version")), 0, Convert.ToInt32(dr("Version")))
                End If
            End Using
        Finally
            If sqlConn IsNot Nothing Then sqlConn.Close()
        End Try
        Return result
    End Function

    ''' <summary>[opc_vendor_freight_allowed] True when the vendor unit was onboarded with freight = Y (vendor_mstr.unit_freight_yn); empty / N = False.</summary>
    Function IsVendorFreightAllowed(ByVal vendorCode As String) As Boolean
        If String.IsNullOrWhiteSpace(vendorCode) Then Return False
        Dim p() As SqlParameter = {ScopeParam("@vendor_code", vendorCode)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_freight_allowed]", CommandType.StoredProcedure, p)
        Return ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 AndAlso Convert.ToString(ds.Tables(0).Rows(0)("freight_allowed")).Trim() = "Y"
    End Function

    ''' <summary>[opc_sku_std_formulation_list] the "Standard formulations" view of the Product Formulation list. vendorCode (vendor login) limits it to its Vendor Scope.</summary>
    ''' <summary>04-12-2026: the vendor's own newest formulation of every standard (brand, product, shade) with its status.</summary>
    Function GetVendorCurrentPerStandard(ByVal vendorCode As String) As DataTable
        Dim p() As SqlParameter = {ScopeParam("@vendor_code", vendorCode)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_std_formulation_vendor_current]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then Return ds.Tables(0)
        Return New DataTable()
    End Function

    Function ListStdFormulations(ByVal brandCode As String, ByVal productCode As String, ByVal vendorCode As String) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@brand_code", brandCode), ScopeParam("@product_code", productCode), ScopeParam("@vendor_code", vendorCode)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_std_formulation_list]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_sku_std_formulation_header] key + names of one standard; for a vendor only when inside its Vendor Scope (no row otherwise).</summary>
    Function GetStdFormulationHeader(ByVal ssfId As Integer, ByVal vendorCode As String) As DataSet
        Dim p() As SqlParameter = {New SqlParameter("@ssf_id", SqlDbType.Int) With {.Value = ssfId}, ScopeParam("@vendor_code", vendorCode)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_std_formulation_header]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_std_product_search] product autocomplete of the HO standard entry (no vendor); brandId 0 = no brand limit.</summary>
    Function GetStdProductSearch(ByVal searchKey As String, Optional ByVal brandId As Integer = 0) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@search_key", searchKey), New SqlParameter("@brand_id", SqlDbType.Int) With {.Value = If(brandId > 0, CObj(brandId), DBNull.Value)}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_std_product_search]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_std_product_shades] every shade of a product (shade_code, shade_desc).</summary>
    Function GetStdShades(ByVal prdCode As String) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@prd_code", prdCode)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_std_product_shades]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_std_rawmat_search] raw material search of the HO standard entry: the whole master, any vendor unit.</summary>
    Function SearchStdRawMaterial(ByVal searchText As String) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@search_key", searchText)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_std_rawmat_search]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_sku_formulation_get] - table 0 header, 1 raw materials, 2 packs, 3 pack lines. Pass sfId, or 0 with the key for the current version.</summary>
    Function GetSkuFormulation(ByVal sfId As Integer, Optional ByVal brandCode As String = Nothing, Optional ByVal vendorCode As String = Nothing, Optional ByVal productCode As String = Nothing, Optional ByVal mode As String = "LATEST") As DataSet
        Dim sqlParams(4) As SqlParameter
        sqlParams(0) = New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = If(sfId > 0, CObj(sfId), DBNull.Value)}
        sqlParams(1) = New SqlParameter("@brand_code", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(brandCode), CObj(DBNull.Value), brandCode)}
        sqlParams(2) = New SqlParameter("@vendor_code", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(vendorCode), CObj(DBNull.Value), vendorCode)}
        sqlParams(3) = New SqlParameter("@product_code", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(productCode), CObj(DBNull.Value), productCode)}
        sqlParams(4) = New SqlParameter("@mode", SqlDbType.VarChar, 10) With {.Value = If(mode = "ACTIVE", "ACTIVE", "LATEST")}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_get]", Data.CommandType.StoredProcedure, sqlParams)
    End Function

    ''' <summary>[opc_sku_formulation_history] - table 0 SKU key + active release, table 1 every revision / release (newest first).</summary>
    Function GetSkuFormulationHistory(ByVal sfId As Integer) As DataSet
        Dim sqlParams(0) As SqlParameter
        sqlParams(0) = New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_history]", Data.CommandType.StoredProcedure, sqlParams)
    End Function

    ''' <summary>[opc_sku_formulation_ho_email] - TOAddr / CCAddr / BCCAddr for the approval mail (same pattern as Indent_HO_Email).</summary>
    ''' <summary>[opc_sku_formulation_vendor_email] - TOAddr / CCAddr / BCCAddr of the vendor for "HO revised the rate" mails.</summary>
    Function GetSkuFormulationVendorEmail(ByVal vendorCode As String) As DataSet
        Dim sqlParams(0) As SqlParameter
        sqlParams(0) = New SqlParameter("@vendor_code", SqlDbType.VarChar, 50) With {.Value = vendorCode}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_vendor_email]", Data.CommandType.StoredProcedure, sqlParams)
    End Function

    Function GetSkuFormulationHoEmail() As DataSet
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_ho_email]", Data.CommandType.StoredProcedure)
    End Function

    ''' <summary>[opc_sku_formulation_material_email] TOAddr/CCAddr/BCCAddr of the Material Department (26-10-2026).
    ''' Modified-by MUKESH BHAGAT 28-10-2026: recipients = holders of the "Material Dept Rate Review" form in User Form Access, mail ids from user_profile.</summary>
    Function GetSkuFormulationMaterialEmail() As DataSet
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_material_email]", Data.CommandType.StoredProcedure)
    End Function

    ''' <summary>[opc_formulation_material_access] True when the user holds the "Material Dept Rate Review" form in User Form Access
    ''' (UsrFrmAccssNewMod.aspx) or is SYSADMIN. Author: MUKESH BHAGAT 28-10-2026 - replaces the Web.config user / group lists.</summary>
    Function IsFormulationMaterialUser(ByVal userId As String, ByVal groupCode As String) As Boolean
        Dim sqlParams(1) As SqlParameter
        sqlParams(0) = New SqlParameter("@user_id", SqlDbType.VarChar, 50) With {.Value = If(userId, "")}
        sqlParams(1) = New SqlParameter("@group_code", SqlDbType.VarChar, 15) With {.Value = If(groupCode, "")}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_formulation_material_access]", Data.CommandType.StoredProcedure, sqlParams)
        If ds Is Nothing OrElse ds.Tables.Count = 0 OrElse ds.Tables(0).Rows.Count = 0 Then Return False
        Return Convert.ToInt32(ds.Tables(0).Rows(0)(0)) = 1
    End Function

    ''' <summary>[opc_sku_formulation_approve] - HO decision: action "A" approve / "R" reject (remarks mandatory). Returns the SP message; "" on success.</summary>
    Function ApproveSkuFormulation(ByVal sfId As Integer, ByVal action As String, ByVal remarks As String, ByVal userId As String, Optional ByVal role As String = "HO") As String
        Dim okMessage As String = ""
        Return ApproveSkuFormulation(sfId, action, remarks, userId, role, Nothing, okMessage)
    End Function

    ''' <summary>Same as above plus HO's EFFECTIVE DATE of a rate revision (04-Nov-2026) and the procedure's success message (returned in okMessage).
    ''' Returns "" on success, otherwise the reason.</summary>
    Function ApproveSkuFormulation(ByVal sfId As Integer, ByVal action As String, ByVal remarks As String, ByVal userId As String, ByVal role As String,
                                   ByVal effectiveFrom As Nullable(Of Date), ByRef okMessage As String) As String
        Dim sqlParams(5) As SqlParameter
        sqlParams(0) = New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}
        sqlParams(1) = New SqlParameter("@action", SqlDbType.Char, 1) With {.Value = action}
        sqlParams(2) = New SqlParameter("@remarks", SqlDbType.VarChar, 1000) With {.Value = If(String.IsNullOrWhiteSpace(remarks), CObj(DBNull.Value), remarks.Trim())}
        sqlParams(3) = New SqlParameter("@user_id", SqlDbType.VarChar, 50) With {.Value = userId}
        sqlParams(4) = New SqlParameter("@role", SqlDbType.VarChar, 10) With {.Value = If(role = "VENDOR", "VENDOR", "HO")}
        sqlParams(5) = New SqlParameter("@effective_from", SqlDbType.Date) With {.Value = If(effectiveFrom.HasValue, CObj(effectiveFrom.Value.Date), DBNull.Value)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_approve]", Data.CommandType.StoredProcedure, sqlParams)
        If ds Is Nothing OrElse ds.Tables.Count = 0 OrElse ds.Tables(0).Rows.Count = 0 Then Return "No response from the approval procedure."
        Dim r As DataRow = ds.Tables(0).Rows(0)
        okMessage = Convert.ToString(r("Message"))
        Return If(Convert.ToInt32(r("Status")) = 1, "", Convert.ToString(r("Message")))
    End Function

    ''' <summary>[opc_sku_formulation_list] - current versions (history = "N") or every version (history = "Y").</summary>
    Function ListSkuFormulation(ByVal brandCode As String, ByVal vendorCode As String, ByVal productCode As String, ByVal history As String, Optional ByVal view As String = "ACTIVE") As DataSet
        Dim sqlParams(4) As SqlParameter
        sqlParams(0) = New SqlParameter("@brand_code", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(brandCode), CObj(DBNull.Value), brandCode.Trim())}
        sqlParams(1) = New SqlParameter("@vendor_code", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(vendorCode), CObj(DBNull.Value), vendorCode.Trim())}
        sqlParams(2) = New SqlParameter("@product_code", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(productCode), CObj(DBNull.Value), productCode.Trim())}
        sqlParams(3) = New SqlParameter("@history", SqlDbType.Char, 1) With {.Value = If(history = "Y", "Y", "N")}
        sqlParams(4) = New SqlParameter("@view", SqlDbType.VarChar, 12) With {.Value = If(String.IsNullOrWhiteSpace(view), "ACTIVE", view)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_list]", Data.CommandType.StoredProcedure, sqlParams)
    End Function

    ' =====================================================================================================================
    ' Modified by MUKESH BHAGAT 17-12-2026 - formulation A1-A6 (vendor-specific standard, location freight, renegotiation,
    ' material review by selection, discount / freight per pack, no margin). NEW wrappers only: the old ones above are kept,
    ' the page picks between them with SupportOverrideClass.FormulationVr2 (switch FORMULATION_VR2; N = old procedures).
    ' =====================================================================================================================

    ''' <summary>Layout of dbo.tbl_opc_packaging_pack_vr2 (margin removed; discount_amt Rs/kg deducted, freight_amt Rs/kg added, per pack).</summary>
    Public Shared Function NewPackagingPackTableVr2() As DataTable
        Dim t As New DataTable()
        t.Columns.Add("pack_key", GetType(Integer))
        t.Columns.Add("pack_size", GetType(String))
        t.Columns.Add("processing_fee", GetType(Decimal))
        t.Columns.Add("labour_charge", GetType(Decimal))
        t.Columns.Add("discount_amt", GetType(Decimal))
        t.Columns.Add("freight_amt", GetType(Decimal))
        Return t
    End Function

    ''' <summary>[opc_sku_formulation_save_vr2] same as SaveSkuFormulation but packs carry discount / freight and no margin. packs must come from NewPackagingPackTableVr2.</summary>
    Function SaveSkuFormulationVr2(ByVal brandCode As String, ByVal vendorCode As String, ByVal productCode As String, ByVal remarks As String,
                                   ByVal dtl As DataTable, ByVal packs As DataTable, ByVal lines As DataTable, ByVal userId As String,
                                   Optional ByVal role As String = "VENDOR", Optional ByVal hoRemarks As String = "", Optional ByVal lossPct As Decimal = 0D, Optional ByVal supplierCode As String = "") As SkuFormulationSaveResult
        Dim result As New SkuFormulationSaveResult()
        Dim sqlConn As SqlConnection = Nothing
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection
            Dim sqlCmd As New SqlCommand("[dbo].[opc_sku_formulation_save_vr2]", sqlConn)
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.Parameters.Add("@brand_code", SqlDbType.VarChar, 50).Value = brandCode
            sqlCmd.Parameters.Add("@vendor_code", SqlDbType.VarChar, 50).Value = vendorCode
            sqlCmd.Parameters.Add("@product_code", SqlDbType.VarChar, 50).Value = productCode
            sqlCmd.Parameters.Add("@remarks", SqlDbType.VarChar, 500).Value = If(String.IsNullOrWhiteSpace(remarks), CObj(DBNull.Value), remarks.Trim())
            Dim pDtl As SqlParameter = sqlCmd.Parameters.Add("@dtl", SqlDbType.Structured) : pDtl.TypeName = "dbo.tbl_opc_sku_formulation_dtl" : pDtl.Value = dtl
            Dim pPack As SqlParameter = sqlCmd.Parameters.Add("@packs", SqlDbType.Structured) : pPack.TypeName = "dbo.tbl_opc_packaging_pack_vr2" : pPack.Value = packs
            Dim pLine As SqlParameter = sqlCmd.Parameters.Add("@lines", SqlDbType.Structured) : pLine.TypeName = "dbo.tbl_opc_packaging_line_v2" : pLine.Value = lines
            sqlCmd.Parameters.Add("@user_id", SqlDbType.VarChar, 50).Value = userId
            sqlCmd.Parameters.Add("@role", SqlDbType.VarChar, 10).Value = If(role = "HO", "HO", "VENDOR")
            sqlCmd.Parameters.Add("@ho_remarks", SqlDbType.VarChar, 1000).Value = If(String.IsNullOrWhiteSpace(hoRemarks), CObj(DBNull.Value), hoRemarks.Trim())
            sqlCmd.Parameters.Add("@loss_pct", SqlDbType.Decimal).Value = lossPct
            sqlCmd.Parameters.Add("@supplier_code", SqlDbType.VarChar, 50).Value = If(String.IsNullOrWhiteSpace(supplierCode), CObj(DBNull.Value), supplierCode.Trim())
            Using dr As SqlDataReader = sqlCmd.ExecuteReader()
                If dr.Read() Then
                    result.Status = If(IsDBNull(dr("Status")), 0, Convert.ToInt32(dr("Status")))
                    result.Message = If(IsDBNull(dr("Message")), "", Convert.ToString(dr("Message")))
                    result.HeaderId = If(IsDBNull(dr("HeaderID")), 0, Convert.ToInt32(dr("HeaderID")))
                    For i As Integer = 0 To dr.FieldCount - 1
                        Select Case dr.GetName(i).ToUpperInvariant()
                            Case "VERSION" : result.Version = If(dr.IsDBNull(i), 0, Convert.ToInt32(dr.GetValue(i)))
                            Case "CYCLE" : result.Cycle = If(dr.IsDBNull(i), 0, Convert.ToInt32(dr.GetValue(i)))
                            Case "REVISION" : result.Revision = If(dr.IsDBNull(i), 0, Convert.ToInt32(dr.GetValue(i)))
                        End Select
                    Next
                End If
            End Using
        Finally
            If sqlConn IsNot Nothing Then sqlConn.Close()
        End Try
        Return result
    End Function

    ''' <summary>[opc_sku_formulation_get_vr2] same four tables as GetSkuFormulation; packs also carry pch_discount_amt / pch_freight_amt, header the renegotiation columns.</summary>
    Function GetSkuFormulationVr2(ByVal sfId As Integer, Optional ByVal brandCode As String = Nothing, Optional ByVal vendorCode As String = Nothing, Optional ByVal productCode As String = Nothing, Optional ByVal mode As String = "LATEST") As DataSet
        Dim sqlParams(4) As SqlParameter
        sqlParams(0) = New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = If(sfId > 0, CObj(sfId), DBNull.Value)}
        sqlParams(1) = New SqlParameter("@brand_code", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(brandCode), CObj(DBNull.Value), brandCode)}
        sqlParams(2) = New SqlParameter("@vendor_code", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(vendorCode), CObj(DBNull.Value), vendorCode)}
        sqlParams(3) = New SqlParameter("@product_code", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(productCode), CObj(DBNull.Value), productCode)}
        sqlParams(4) = New SqlParameter("@mode", SqlDbType.VarChar, 10) With {.Value = If(mode = "ACTIVE", "ACTIVE", "LATEST")}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_get_vr2]", Data.CommandType.StoredProcedure, sqlParams)
    End Function

    ''' <summary>[opc_sku_formulation_history_vr2] same tables as GetSkuFormulationHistory plus discount / freight in the pack table.</summary>
    Function GetSkuFormulationHistoryVr2(ByVal sfId As Integer) As DataSet
        Dim sqlParams(0) As SqlParameter
        sqlParams(0) = New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_history_vr2]", Data.CommandType.StoredProcedure, sqlParams)
    End Function

    ''' <summary>[opc_sku_formulation_last_approved_vr2] last approved release; packs also pch_discount_amt / pch_freight_amt.</summary>
    Function GetFormulationLastApprovedVr2(ByVal sfId As Integer) As DataSet
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_last_approved_vr2]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_sku_formulation_approve_vr2] same contract as ApproveSkuFormulation (7 args): "" on success, else the reason; okMessage = success text.
    ''' A vendor accepting a renegotiated price goes straight to APPROVED inside the procedure.</summary>
    Function ApproveSkuFormulationVr2(ByVal sfId As Integer, ByVal action As String, ByVal remarks As String, ByVal userId As String, ByVal role As String,
                                      ByVal effectiveFrom As Nullable(Of Date), ByRef okMessage As String) As String
        Dim sqlParams(5) As SqlParameter
        sqlParams(0) = New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}
        sqlParams(1) = New SqlParameter("@action", SqlDbType.Char, 1) With {.Value = action}
        sqlParams(2) = New SqlParameter("@remarks", SqlDbType.VarChar, 1000) With {.Value = If(String.IsNullOrWhiteSpace(remarks), CObj(DBNull.Value), remarks.Trim())}
        sqlParams(3) = New SqlParameter("@user_id", SqlDbType.VarChar, 50) With {.Value = userId}
        sqlParams(4) = New SqlParameter("@role", SqlDbType.VarChar, 10) With {.Value = If(role = "VENDOR", "VENDOR", "HO")}
        sqlParams(5) = New SqlParameter("@effective_from", SqlDbType.Date) With {.Value = If(effectiveFrom.HasValue, CObj(effectiveFrom.Value.Date), DBNull.Value)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_approve_vr2]", Data.CommandType.StoredProcedure, sqlParams)
        If ds Is Nothing OrElse ds.Tables.Count = 0 OrElse ds.Tables(0).Rows.Count = 0 Then Return "No response from the approval procedure."
        Dim r As DataRow = ds.Tables(0).Rows(0)
        okMessage = Convert.ToString(r("Message"))
        Return If(Convert.ToInt32(r("Status")) = 1, "", Convert.ToString(r("Message")))
    End Function

    ''' <summary>[opc_formulation_renego_access_vr1] True when the user holds the "Formulation Renegotiation" form.</summary>
    Function HasFormulationRenegoAccess(ByVal userId As String) As Boolean
        If String.IsNullOrWhiteSpace(userId) Then Return False
        Try
            Dim p() As SqlParameter = {ScopeParam("@user_id", userId)}
            Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_formulation_renego_access_vr1]", CommandType.StoredProcedure, p)
            Return ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 AndAlso Convert.ToInt32(ds.Tables(0).Rows(0)("has_access")) = 1
        Catch
            Return False      ' procedure not deployed yet: no renegotiation
        End Try
    End Function

    ''' <summary>[opc_sku_formulation_renegotiate_vr1] opens (cancel = False) or withdraws (cancel = True) HO's renegotiation of the in-force approved release.</summary>
    Function RenegotiateSkuFormulation(ByVal sfId As Integer, ByVal userId As String, ByVal remarks As String, ByVal effectiveFrom As Nullable(Of Date), ByVal cancel As Boolean, ByRef message As String) As Boolean
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}, ScopeParam("@user_id", userId), ScopeParam("@remarks", remarks, 500),
                                   New SqlParameter("@effective_from", SqlDbType.Date) With {.Value = If(effectiveFrom.HasValue, CObj(effectiveFrom.Value.Date), DBNull.Value)},
                                   New SqlParameter("@cancel", SqlDbType.Bit) With {.Value = cancel}}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_renegotiate_vr1]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 Then
            message = Convert.ToString(ds.Tables(0).Rows(0)("Message"))
            Return Convert.ToInt32(ds.Tables(0).Rows(0)("Status")) = 1
        End If
        message = "No response from server." : Return False
    End Function

    ''' <summary>[opc_vendor_depot_freight_list_vr1] location-wise freight of a vendor: depot_code, depot_name, state, freight_kg_rs.</summary>
    Function GetVendorDepotFreight(ByVal vendorCode As String) As DataTable
        If String.IsNullOrWhiteSpace(vendorCode) Then Return New DataTable()
        Dim p() As SqlParameter = {ScopeParam("@vendor_code", vendorCode)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_depot_freight_list_vr1]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then Return ds.Tables(0)
        Return New DataTable()
    End Function

    ' ---- Modified by MUKESH BHAGAT 17-12-2026 - depot-wise freight (Location-wise freight): F06_formulation_depot_freight_vr1.sql ----
    ''' <summary>Layout of dbo.tbl_opc_depot_freight_vr1 (pack_size, depot_code, freight_amt Rs per kg).</summary>
    Public Shared Function NewDepotFreightTableVr1() As DataTable
        Dim t As New DataTable()
        t.Columns.Add("pack_size", GetType(String))
        t.Columns.Add("depot_code", GetType(String))
        t.Columns.Add("freight_amt", GetType(Decimal))
        Return t
    End Function

    ''' <summary>[opc_sku_formulation_save_vr3] = save_vr2 plus @depot_freight (a freight per depot x pack size; may be empty, never Nothing). Same result columns as SaveSkuFormulationVr2.</summary>
    Function SaveSkuFormulationVr3(ByVal brandCode As String, ByVal vendorCode As String, ByVal productCode As String, ByVal remarks As String,
                                   ByVal dtl As DataTable, ByVal packs As DataTable, ByVal lines As DataTable, ByVal userId As String,
                                   ByVal depotFreight As DataTable,
                                   Optional ByVal role As String = "VENDOR", Optional ByVal hoRemarks As String = "", Optional ByVal lossPct As Decimal = 0D, Optional ByVal supplierCode As String = "") As SkuFormulationSaveResult
        Dim result As New SkuFormulationSaveResult()
        Dim sqlConn As SqlConnection = Nothing
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection
            Dim sqlCmd As New SqlCommand("[dbo].[opc_sku_formulation_save_vr3]", sqlConn)
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.Parameters.Add("@brand_code", SqlDbType.VarChar, 50).Value = brandCode
            sqlCmd.Parameters.Add("@vendor_code", SqlDbType.VarChar, 50).Value = vendorCode
            sqlCmd.Parameters.Add("@product_code", SqlDbType.VarChar, 50).Value = productCode
            sqlCmd.Parameters.Add("@remarks", SqlDbType.VarChar, 500).Value = If(String.IsNullOrWhiteSpace(remarks), CObj(DBNull.Value), remarks.Trim())
            Dim pDtl As SqlParameter = sqlCmd.Parameters.Add("@dtl", SqlDbType.Structured) : pDtl.TypeName = "dbo.tbl_opc_sku_formulation_dtl" : pDtl.Value = dtl
            Dim pPack As SqlParameter = sqlCmd.Parameters.Add("@packs", SqlDbType.Structured) : pPack.TypeName = "dbo.tbl_opc_packaging_pack_vr2" : pPack.Value = packs
            Dim pLine As SqlParameter = sqlCmd.Parameters.Add("@lines", SqlDbType.Structured) : pLine.TypeName = "dbo.tbl_opc_packaging_line_v2" : pLine.Value = lines
            sqlCmd.Parameters.Add("@user_id", SqlDbType.VarChar, 50).Value = userId
            sqlCmd.Parameters.Add("@role", SqlDbType.VarChar, 10).Value = If(role = "HO", "HO", "VENDOR")
            sqlCmd.Parameters.Add("@ho_remarks", SqlDbType.VarChar, 1000).Value = If(String.IsNullOrWhiteSpace(hoRemarks), CObj(DBNull.Value), hoRemarks.Trim())
            sqlCmd.Parameters.Add("@loss_pct", SqlDbType.Decimal).Value = lossPct
            sqlCmd.Parameters.Add("@supplier_code", SqlDbType.VarChar, 50).Value = If(String.IsNullOrWhiteSpace(supplierCode), CObj(DBNull.Value), supplierCode.Trim())
            Dim pDep As SqlParameter = sqlCmd.Parameters.Add("@depot_freight", SqlDbType.Structured) : pDep.TypeName = "dbo.tbl_opc_depot_freight_vr1" : pDep.Value = If(depotFreight, NewDepotFreightTableVr1())
            Using dr As SqlDataReader = sqlCmd.ExecuteReader()
                If dr.Read() Then
                    result.Status = If(IsDBNull(dr("Status")), 0, Convert.ToInt32(dr("Status")))
                    result.Message = If(IsDBNull(dr("Message")), "", Convert.ToString(dr("Message")))
                    result.HeaderId = If(IsDBNull(dr("HeaderID")), 0, Convert.ToInt32(dr("HeaderID")))
                    For i As Integer = 0 To dr.FieldCount - 1
                        Select Case dr.GetName(i).ToUpperInvariant()
                            Case "VERSION" : result.Version = If(dr.IsDBNull(i), 0, Convert.ToInt32(dr.GetValue(i)))
                            Case "CYCLE" : result.Cycle = If(dr.IsDBNull(i), 0, Convert.ToInt32(dr.GetValue(i)))
                            Case "REVISION" : result.Revision = If(dr.IsDBNull(i), 0, Convert.ToInt32(dr.GetValue(i)))
                        End Select
                    Next
                End If
            End Using
        Finally
            If sqlConn IsNot Nothing Then sqlConn.Close()
        End Try
        Return result
    End Function

    ''' <summary>[opc_depot_list_vr1] active depots for a vendor: depot_code, depot_name, depot_state, depot_region, default_freight_kg_rs (NULL = no rate in unit_depot_freight_dtls). Throws when the procedure is not deployed.</summary>
    Function GetDepotListVr1(ByVal vendorCode As String) As DataTable
        If String.IsNullOrWhiteSpace(vendorCode) Then Return New DataTable()
        Dim p() As SqlParameter = {ScopeParam("@vendor_code", vendorCode)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_depot_list_vr1]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then Return ds.Tables(0)
        Return New DataTable()
    End Function

    ''' <summary>[opc_sku_formulation_depot_freight_get_vr1] saved depot freight of a version: pack_size, depot_code, depot_name, depot_state, freight_amt.</summary>
    Function GetFormulationDepotFreightVr1(ByVal sfId As Integer) As DataTable
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_depot_freight_get_vr1]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then Return ds.Tables(0)
        Return New DataTable()
    End Function

    ''' <summary>[opc_sku_formulation_depot_freight_last_approved_vr1] same columns, for the in-force approved release of the same brand / vendor / product / shade ('was' markers).</summary>
    Function GetFormulationDepotFreightLastApprovedVr1(ByVal sfId As Integer) As DataTable
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_depot_freight_last_approved_vr1]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then Return ds.Tables(0)
        Return New DataTable()
    End Function

    ''' <summary>[opc_sku_std_formulation_get_vr2] table 0 header (+ is_vendor_specific), table 1 raw materials: the vendor's own copy when it has one, else the main standard.</summary>
    Function GetStdFormulationVr2(ByVal brandCode As String, ByVal productCode As String, ByVal shadeCode As String, ByVal vendorCode As String) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@brand_code", brandCode), ScopeParam("@product_code", productCode), New SqlParameter("@shade_code", SqlDbType.VarChar, 50) With {.Value = If(shadeCode, "").Trim()}, New SqlParameter("@vendor_code", SqlDbType.VarChar, 50) With {.Value = If(vendorCode, "").Trim()}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_std_formulation_get_vr2]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_sku_std_formulation_vendor_list_vr1] vendors holding their own copy of brand + product + shade.</summary>
    Function GetStdFormulationVendorList(ByVal brandCode As String, ByVal productCode As String, ByVal shadeCode As String) As DataTable
        Dim p() As SqlParameter = {ScopeParam("@brand_code", brandCode), ScopeParam("@product_code", productCode), New SqlParameter("@shade_code", SqlDbType.VarChar, 50) With {.Value = If(shadeCode, "").Trim()}}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_std_formulation_vendor_list_vr1]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then Return ds.Tables(0)
        Return New DataTable()
    End Function

    ''' <summary>[opc_sku_std_formulation_vendor_copy_vr1] copies the main standard for one vendor. Returns Status = 1 ok; message = procedure text.</summary>
    Function CopyStdFormulationForVendor(ByVal brandCode As String, ByVal productCode As String, ByVal shadeCode As String, ByVal vendorCode As String, ByVal userId As String, ByRef message As String) As Boolean
        Dim p() As SqlParameter = {ScopeParam("@brand_code", brandCode), ScopeParam("@product_code", productCode), New SqlParameter("@shade_code", SqlDbType.VarChar, 50) With {.Value = If(shadeCode, "").Trim()}, ScopeParam("@vendor_code", vendorCode), ScopeParam("@user_id", userId)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_std_formulation_vendor_copy_vr1]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 Then
            message = Convert.ToString(ds.Tables(0).Rows(0)("Message"))
            Return Convert.ToInt32(ds.Tables(0).Rows(0)("Status")) = 1
        End If
        message = "No response from server." : Return False
    End Function

    ''' <summary>[opc_sku_std_formulation_vendor_save_vr1] saves a new version of the vendor's own standard. Status 1 saved, 2 no change, 0 error.</summary>
    Function SaveStdFormulationForVendor(ByVal brandCode As String, ByVal productCode As String, ByVal shadeCode As String, ByVal vendorCode As String, ByVal lines As DataTable, ByVal userId As String, Optional ByVal createIfMissing As Boolean = False) As SkuFormulationSaveResult
        Dim result As New SkuFormulationSaveResult()
        Dim sqlConn As SqlConnection = Nothing
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection
            Dim sqlCmd As New SqlCommand(If(createIfMissing, "[dbo].[opc_sku_std_formulation_vendor_save_vr2]", "[dbo].[opc_sku_std_formulation_vendor_save_vr1]"), sqlConn)          ' 21-12-2026: vr2 also creates version 1 for a vendor with no formulation yet
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.Parameters.Add("@brand_code", SqlDbType.VarChar, 50).Value = brandCode
            sqlCmd.Parameters.Add("@product_code", SqlDbType.VarChar, 50).Value = productCode
            sqlCmd.Parameters.Add("@shade_code", SqlDbType.VarChar, 50).Value = If(shadeCode, "").Trim()
            sqlCmd.Parameters.Add("@vendor_code", SqlDbType.VarChar, 50).Value = vendorCode
            Dim pLines As SqlParameter = sqlCmd.Parameters.Add("@lines", SqlDbType.Structured) : pLines.TypeName = "dbo.tbl_opc_std_formulation_line" : pLines.Value = lines
            sqlCmd.Parameters.Add("@user_id", SqlDbType.VarChar, 50).Value = userId
            Using dr As SqlDataReader = sqlCmd.ExecuteReader()
                If dr.Read() Then
                    result.Status = If(IsDBNull(dr("Status")), 0, Convert.ToInt32(dr("Status")))
                    result.Message = If(IsDBNull(dr("Message")), "", Convert.ToString(dr("Message")))
                    For i As Integer = 0 To dr.FieldCount - 1
                        Select Case dr.GetName(i).ToUpperInvariant()
                            Case "HEADERID" : result.HeaderId = If(dr.IsDBNull(i), 0, Convert.ToInt32(dr.GetValue(i)))
                            Case "VERSION" : result.Version = If(dr.IsDBNull(i), 0, Convert.ToInt32(dr.GetValue(i)))
                        End Select
                    Next
                End If
            End Using
        Finally
            If sqlConn IsNot Nothing Then sqlConn.Close()
        End Try
        Return result
    End Function

    ''' <summary>[opc_sku_std_formulation_vendor_remove_vr1] removes the vendor's own copy (the vendor follows the main standard again).</summary>
    Function RemoveStdFormulationForVendor(ByVal brandCode As String, ByVal productCode As String, ByVal shadeCode As String, ByVal vendorCode As String, ByVal userId As String, ByRef message As String) As Boolean
        Dim p() As SqlParameter = {ScopeParam("@brand_code", brandCode), ScopeParam("@product_code", productCode), New SqlParameter("@shade_code", SqlDbType.VarChar, 50) With {.Value = If(shadeCode, "").Trim()}, ScopeParam("@vendor_code", vendorCode), ScopeParam("@user_id", userId)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_std_formulation_vendor_remove_vr1]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 Then
            message = Convert.ToString(ds.Tables(0).Rows(0)("Message"))
            Return Convert.ToInt32(ds.Tables(0).Rows(0)("Status")) = 1
        End If
        message = "No response from server." : Return False
    End Function

    ''' <summary>[opc_sku_formulation_standard_for_vendor_vr1] rawmat_code, ratio_pct, is_vendor_specific the vendor's formulation is compared with (vendor copy, else main).</summary>
    Function GetStandardForVendor(ByVal brandCode As String, ByVal productCode As String, ByVal shadeCode As String, ByVal vendorCode As String) As DataTable
        Dim p() As SqlParameter = {ScopeParam("@brand_code", brandCode), ScopeParam("@product_code", productCode), New SqlParameter("@shade_code", SqlDbType.VarChar, 50) With {.Value = If(shadeCode, "").Trim()}, ScopeParam("@vendor_code", vendorCode)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_standard_for_vendor_vr1]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then Return ds.Tables(0)
        Return New DataTable()
    End Function

    ''' <summary>Layout of dbo.tbl_opc_sku_formulation_material_item_vr1: the raw materials HO selects for the Material Dept.</summary>
    Public Shared Function NewMaterialItemTable() As DataTable
        Dim dt As New DataTable()
        dt.Columns.Add("rawmat_code", GetType(String))
        Return dt
    End Function

    ''' <summary>[opc_sku_formulation_material_forward_to_vr2] sends the revision to the Material Dept with the selected raw materials.</summary>
    Function ForwardSkuFormulationToVr2(ByVal sfId As Integer, ByVal userId As String, ByVal toUserId As String, ByVal items As DataTable, ByRef message As String, ByRef toMail As String, ByRef toName As String) As Boolean
        Dim sqlConn As SqlConnection = Nothing
        toMail = "" : toName = ""
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection
            Dim sqlCmd As New SqlCommand("[dbo].[opc_sku_formulation_material_forward_to_vr2]", sqlConn)
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.Parameters.Add("@sf_id", SqlDbType.Int).Value = sfId
            sqlCmd.Parameters.Add("@user_id", SqlDbType.VarChar, 50).Value = userId
            sqlCmd.Parameters.Add("@to_user_id", SqlDbType.VarChar, 50).Value = If(toUserId, "")
            Dim pI As SqlParameter = sqlCmd.Parameters.Add("@items", SqlDbType.Structured) : pI.TypeName = "dbo.tbl_opc_sku_formulation_material_item_vr1" : pI.Value = items
            Using dr As SqlDataReader = sqlCmd.ExecuteReader()
                If dr.Read() Then
                    message = Convert.ToString(dr("Message"))
                    toMail = Convert.ToString(dr("ToMail")).Trim()
                    toName = Convert.ToString(dr("ToName")).Trim()
                    Return Convert.ToInt32(dr("Status")) = 1
                End If
            End Using
            message = "No response from server." : Return False
        Finally
            If sqlConn IsNot Nothing Then sqlConn.Close()
        End Try
    End Function

    ''' <summary>[opc_sku_formulation_material_items_vr1] the raw materials selected in the latest send: rawmat_code, rawmat_name, ratio_pct, vendor_rate, last_approved_rate,
    ''' supplier_code, supplier_name, supplier_contact_person, supplier_mobile, send_id. Raw materials only.</summary>
    Function GetFormulationMaterialItems(ByVal sfId As Integer) As DataTable
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_material_items_vr1]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then Return ds.Tables(0)
        Return New DataTable()
    End Function

    ''' <summary>[opc_sku_formulation_material_review_vr2] Material Dept answer for the selected raw materials only (no packaging). Returns ok + message.</summary>
    Function SaveMaterialReviewVr2(ByVal sfId As Integer, ByVal review As DataTable, ByVal remarks As String, ByVal userId As String, ByRef message As String) As Boolean
        Dim sqlConn As SqlConnection = Nothing
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection
            Dim sqlCmd As New SqlCommand("[dbo].[opc_sku_formulation_material_review_vr2]", sqlConn)
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.Parameters.Add("@sf_id", SqlDbType.Int).Value = sfId
            Dim pR As SqlParameter = sqlCmd.Parameters.Add("@review", SqlDbType.Structured) : pR.TypeName = "dbo.tbl_opc_sku_formulation_review" : pR.Value = review
            sqlCmd.Parameters.Add(ScopeParam("@remarks", remarks, 1000))
            sqlCmd.Parameters.Add(ScopeParam("@user_id", userId))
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

    ''' <summary>[opc_sku_formulation_review_get_vr2] table 0 forwarded / answered by + remarks, 1 per raw material figures, 2 and 3 empty, 4 the selected raw materials.</summary>
    Function GetMaterialReviewVr2(ByVal sfId As Integer) As DataSet
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_review_get_vr2]", CommandType.StoredProcedure, p)
    End Function
#End Region

#Region "formulation matrix"
    Function GetFormulation_MatrixBindList(ByVal productcode As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@product_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(productcode), CObj(productcode.Trim()), DBNull.Value)

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[getformulation_matrix_datalist]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function

    Function GetFormulationMatrixList(ByVal productcode As String, ByVal brandcode As String, ByVal vendorcode As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(2) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@product_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(productcode), CObj(productcode.Trim()), DBNull.Value)

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@vendor_code"
        sqlParams(1).DbType = DbType.String
        sqlParams(1).Direction = Data.ParameterDirection.Input
        sqlParams(1).Value = If(Not String.IsNullOrWhiteSpace(vendorcode), CObj(vendorcode.Trim()), DBNull.Value)

        sqlParams(2) = New SqlParameter()
        sqlParams(2).ParameterName = "@brand_code"
        sqlParams(2).DbType = DbType.String
        sqlParams(2).Direction = Data.ParameterDirection.Input
        sqlParams(2).Value = If(Not String.IsNullOrWhiteSpace(brandcode), CObj(brandcode.Trim()), DBNull.Value)

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[getformulation_matrix_list]", Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function

    Function InsertFormulationMatrix(ByVal userId As String, ByVal tbl As DataTable) As Integer
        Dim sqlConn As SqlConnection = Nothing
        Dim outputCode As Integer = 0
        Dim sqlParams(2) As SqlParameter

        Try
            If tbl Is Nothing OrElse tbl.Rows.Count = 0 Then
                Return 0
            End If

            sqlConn = DBFactory.GetHelper.OpenConnection()

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@tbl"
            sqlParams(0).SqlDbType = SqlDbType.Structured
            sqlParams(0).TypeName = "dbo.tbl_opc_formulation_matrix"
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = tbl

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@userid"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Size = 50
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = userId

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@outputCode"
            sqlParams(2).SqlDbType = SqlDbType.BigInt
            sqlParams(2).Direction = ParameterDirection.Output

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_formulationmatrix_insert]"
            sqlCmd.Parameters.AddRange(sqlParams)
            sqlCmd.ExecuteNonQuery()

            If sqlParams(2).Value IsNot Nothing AndAlso Not IsDBNull(sqlParams(2).Value) Then
                outputCode = Convert.ToInt32(sqlParams(2).Value)
            End If
        Catch ex As Exception
            Throw
        Finally
            If sqlConn IsNot Nothing Then
                sqlConn.Close()
            End If
        End Try

        Return outputCode
    End Function

    Function UpdateFormulationMatrix(ByVal matrixId As Integer, ByVal rate As String, ByVal userId As String) As Integer
        Dim sqlConn As SqlConnection = Nothing
        Dim rowsAffected As Integer = 0

        Try
            sqlConn = DBFactory.GetHelper.OpenConnection()

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_formulationmatrix_update]"
            sqlCmd.Parameters.AddWithValue("@id", matrixId)
            sqlCmd.Parameters.AddWithValue("@rate", If(String.IsNullOrWhiteSpace(rate), CObj(DBNull.Value), rate.Trim()))
            sqlCmd.Parameters.AddWithValue("@user_id", userId)

            Using dr As SqlDataReader = sqlCmd.ExecuteReader()
                If dr.Read() AndAlso Not IsDBNull(dr("Status")) Then
                    rowsAffected = Convert.ToInt32(dr("Status"))
                End If
            End Using
        Catch ex As Exception
            Throw
        Finally
            If sqlConn IsNot Nothing Then
                sqlConn.Close()
            End If
        End Try

        Return rowsAffected
    End Function
    'Function GetFormulation_MatrixList(ByVal productcode As String) As DataSet
    '    Dim DS As System.Data.DataSet
    '    Dim sqlParams(0) As SqlParameter

    '    sqlParams(0) = New SqlParameter()
    '    sqlParams(0).ParameterName = "@product_code"
    '    sqlParams(0).DbType = DbType.String
    '    sqlParams(0).Direction = Data.ParameterDirection.Input
    '    sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(productcode), CObj(productcode.Trim()), DBNull.Value)

    '    DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[getformulation_matrix_datalist]", Data.CommandType.StoredProcedure, sqlParams)
    '    Return DS
    'End Function
#End Region
#Region "Reports"
    Function GetRawMeterial_ProcurementReport(ByVal vendorcode As String, ByVal rawmat_vendorcode As String, ByVal FromDate As SqlDateTime, ByVal ToDate As SqlDateTime) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(3) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendor_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(vendorcode), CObj(vendorcode.Trim()), DBNull.Value)

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@rmVendor_code"
        sqlParams(1).DbType = DbType.String
        sqlParams(1).Direction = Data.ParameterDirection.Input
        sqlParams(1).Value = If(Not String.IsNullOrWhiteSpace(rawmat_vendorcode), CObj(rawmat_vendorcode.Trim()), DBNull.Value)

        sqlParams(2) = New SqlParameter()
        sqlParams(2).ParameterName = "@fromDate"
        sqlParams(2).DbType = DbType.Date
        sqlParams(2).Direction = Data.ParameterDirection.Input
        sqlParams(2).Value = (If(FromDate <> SqlDateTime.MinValue, FromDate, CObj(DBNull.Value)))

        sqlParams(3) = New SqlParameter()
        sqlParams(3).ParameterName = "@toDate"
        sqlParams(3).DbType = DbType.Date
        sqlParams(3).Direction = Data.ParameterDirection.Input
        sqlParams(3).Value = (If(ToDate <> SqlDateTime.MinValue, ToDate, CObj(DBNull.Value)))

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetRawMetirialProcurementList]", Data.CommandType.StoredProcedure, sqlParams)

        'Dim detailParams(3) As SqlParameter
        'For i As Integer = 0 To sqlParams.Length - 1
        '    Dim src As SqlParameter = sqlParams(i)
        '    Dim dest As New SqlParameter()
        '    dest.ParameterName = src.ParameterName
        '    dest.DbType = src.DbType
        '    dest.Direction = src.Direction
        '    dest.Value = src.Value
        '    detailParams(i) = dest
        'Next

        'Dim dsDetails As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetRawMetirialProcurementDetailsList]", Data.CommandType.StoredProcedure, detailParams)
        'If Not (DS Is Nothing) AndAlso Not (dsDetails Is Nothing) AndAlso dsDetails.Tables.Count > 0 Then
        '    Dim dtDetails As DataTable = dsDetails.Tables(0).Copy()
        '    dtDetails.TableName = "Details"
        '    If DS.Tables.Count > 1 Then
        '        DS.Tables.RemoveAt(1)
        '    End If
        '    DS.Tables.Add(dtDetails)
        'End If

        Return DS
    End Function
#End Region

#Region "FG Vebdor Despatch List"
    Public Function Get_FG_Vendor_DispatchList(ByVal unit As String, ByVal rmVendorCode As String, ByVal dispatch_status As String) As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(2) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@unitcode"
            sqlParams(0).DbType = DbType.String
            sqlParams(0).Direction = System.Data.ParameterDirection.Input
            sqlParams(0).Value = If(unit = "", DBNull.Value, CObj(unit))

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@rm_vendor_code"
            sqlParams(1).DbType = DbType.String
            sqlParams(1).Direction = System.Data.ParameterDirection.Input
            sqlParams(1).Value = If(rmVendorCode = "", DBNull.Value, CObj(rmVendorCode))

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@dispatch_status"
            sqlParams(2).DbType = DbType.String
            sqlParams(2).Direction = System.Data.ParameterDirection.Input
            sqlParams(2).Value = If(dispatch_status = "", DBNull.Value, CObj(dispatch_status))

            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_request_list_fgvendor]", System.Data.CommandType.StoredProcedure, sqlParams)
            Return DS
        Catch ex As Exception
            Throw ex
        End Try
    End Function
    Private Function NewReceivedDetailsTable() As DataTable
        Dim dt As New DataTable()
        dt.Columns.Add("rawmaterial_code", GetType(String))
        dt.Columns.Add("sub_inventory", GetType(String))
        dt.Columns.Add("locator", GetType(String))
        dt.Columns.Add("received_qty", GetType(Decimal))
        dt.Columns.Add("good_qty", GetType(Decimal))
        dt.Columns.Add("short_qty", GetType(Decimal))
        dt.Columns.Add("damage_qty", GetType(Decimal))
        Return dt
    End Function
    Function InsertDispatchAndReceipt(ByRef dispatchEntity As DistpacthDetailsEntity, ByVal dtDetails As DataTable, ByVal dtReceived As DataTable, ByVal UserID As String) As Integer
        Dim sqlConn As SqlConnection = Nothing
        Dim sqlTrans As SqlTransaction = Nothing
        Dim status As Integer = 0
        Dim sqlParams(22) As SqlParameter

        If dtReceived Is Nothing Then
            dtReceived = NewReceivedDetailsTable()
        End If

        Try
            sqlConn = DBFactory.GetHelper.OpenConnection()
            sqlTrans = sqlConn.BeginTransaction()

            sqlParams(0) = New SqlParameter("@RequestID", SqlDbType.Int)
            sqlParams(0).Value = dispatchEntity.ReqID

            sqlParams(1) = New SqlParameter("@DispatchDate", SqlDbType.Date)
            sqlParams(1).Value = DateTime.Today

            sqlParams(2) = New SqlParameter("@CourierID", SqlDbType.VarChar)
            sqlParams(2).Value = If(String.IsNullOrEmpty(dispatchEntity.CourierId), CObj(DBNull.Value), dispatchEntity.CourierId)

            sqlParams(3) = New SqlParameter("@CourierDate", SqlDbType.DateTime)
            sqlParams(3).Value = If(dispatchEntity.CourDt = DateTime.MinValue, CObj(DBNull.Value), dispatchEntity.CourDt)

            sqlParams(4) = New SqlParameter("@InvNo", SqlDbType.VarChar)
            sqlParams(4).Value = If(String.IsNullOrEmpty(dispatchEntity.InvoiceNo), CObj(DBNull.Value), dispatchEntity.InvoiceNo)

            sqlParams(5) = New SqlParameter("@InvDate", SqlDbType.Date)
            sqlParams(5).Value = If(dispatchEntity.InvoiceDate = DateTime.MinValue, CObj(DBNull.Value), dispatchEntity.InvoiceDate)

            sqlParams(6) = New SqlParameter("@TransName", SqlDbType.VarChar)
            sqlParams(6).Value = If(String.IsNullOrEmpty(dispatchEntity.TransporterName), CObj(DBNull.Value), dispatchEntity.TransporterName)

            sqlParams(7) = New SqlParameter("@LRNo", SqlDbType.VarChar)
            sqlParams(7).Value = If(String.IsNullOrEmpty(dispatchEntity.LRNumber), CObj(DBNull.Value), dispatchEntity.LRNumber)

            sqlParams(8) = New SqlParameter("@LRDate", SqlDbType.DateTime)
            sqlParams(8).Value = If(dispatchEntity.LRDt = DateTime.MinValue, CObj(DBNull.Value), dispatchEntity.LRDt)

            sqlParams(9) = New SqlParameter("@VehicleNo", SqlDbType.VarChar)
            sqlParams(9).Value = If(String.IsNullOrEmpty(dispatchEntity.VehicleNumber), CObj(DBNull.Value), dispatchEntity.VehicleNumber)

            sqlParams(10) = New SqlParameter("@DelType", SqlDbType.VarChar)
            sqlParams(10).Value = If(String.IsNullOrEmpty(dispatchEntity.DeliveryType), CObj(DBNull.Value), dispatchEntity.DeliveryType)

            sqlParams(11) = New SqlParameter("@DispatchUser", SqlDbType.VarChar)
            sqlParams(11).Value = If(String.IsNullOrEmpty(dispatchEntity.rmVendorCode), CObj(DBNull.Value), dispatchEntity.rmVendorCode)

            sqlParams(12) = New SqlParameter("@CreatedUser", SqlDbType.VarChar)
            sqlParams(12).Value = UserID

            sqlParams(13) = New SqlParameter("@Details", SqlDbType.Structured)
            sqlParams(13).TypeName = "dbo.udt_DispatchDetails"
            sqlParams(13).Value = dtDetails

            sqlParams(14) = New SqlParameter("@ReceivedDetails", SqlDbType.Structured)
            sqlParams(14).TypeName = "dbo.tbl_received_dtls"
            sqlParams(14).Value = dtReceived

            sqlParams(15) = New SqlParameter("@LRDocFileName", SqlDbType.VarChar)
            sqlParams(15).Value = If(String.IsNullOrEmpty(dispatchEntity.LRDocFileName), CObj(DBNull.Value), dispatchEntity.LRDocFileName)

            sqlParams(16) = New SqlParameter("@LRDocPath", SqlDbType.VarChar)
            sqlParams(16).Value = If(String.IsNullOrEmpty(dispatchEntity.LRDocPath), CObj(DBNull.Value), dispatchEntity.LRDocPath)

            sqlParams(17) = New SqlParameter("@InvDocFileName", SqlDbType.VarChar)
            sqlParams(17).Value = If(String.IsNullOrEmpty(dispatchEntity.InvDocFileName), CObj(DBNull.Value), dispatchEntity.InvDocFileName)

            sqlParams(18) = New SqlParameter("@InvDocPath", SqlDbType.VarChar)
            sqlParams(18).Value = If(String.IsNullOrEmpty(dispatchEntity.InvDocPath), CObj(DBNull.Value), dispatchEntity.InvDocPath)

            sqlParams(19) = New SqlParameter("@NewHdrID", SqlDbType.Int)
            sqlParams(19).Direction = Data.ParameterDirection.Output

            sqlParams(20) = New SqlParameter("@NewReceiptID", SqlDbType.Int)
            sqlParams(20).Direction = Data.ParameterDirection.Output

            sqlParams(21) = New SqlParameter("@Status", SqlDbType.Int)
            sqlParams(21).Direction = Data.ParameterDirection.Output

            sqlParams(22) = New SqlParameter("@ErrorMsg", SqlDbType.NVarChar, 4000)
            sqlParams(22).Direction = Data.ParameterDirection.Output

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_insert_dispatch_and_receipt]"
            sqlCmd.Parameters.AddRange(sqlParams)
            sqlCmd.ExecuteNonQuery()

            If sqlParams(21).Value IsNot Nothing AndAlso sqlParams(21).Value IsNot DBNull.Value Then
                status = CType(sqlParams(21).Value, Integer)
            End If

            If status = 1 Then
                sqlTrans.Commit()

                If sqlParams(19).Value IsNot DBNull.Value Then
                    dispatchEntity.HdrID = CType(sqlParams(19).Value, Integer)
                End If
                If sqlParams(20).Value IsNot DBNull.Value Then
                    dispatchEntity.ReceiptID = CType(sqlParams(20).Value, Integer)
                End If
            Else
                sqlTrans.Rollback()
                If sqlParams(22).Value IsNot Nothing AndAlso sqlParams(22).Value IsNot DBNull.Value Then
                    dispatchEntity.Message = CType(sqlParams(22).Value, String)
                Else
                    dispatchEntity.Message = "Dispatch and receipt not saved."
                End If
            End If
        Catch ex As Exception
            If sqlTrans IsNot Nothing Then
                sqlTrans.Rollback()
            End If
            status = 0
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - log the exception; never carry its text to the screen.
            ErrorLog.Write(ex, "OPC_VendorClass.InsertDispatchAndReceipt")
            dispatchEntity.Message = ErrorLog.GenericMessage
            Throw
        Finally
            If sqlConn IsNot Nothing Then
                sqlConn.Close()
            End If
        End Try

        Return status
    End Function
    Public Function GetDispatchDetails(ByVal orhId As Integer, ByVal vendorCode As String, ByVal status As String) As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(2) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@odh_id"
            sqlParams(0).DbType = DbType.Int32
            sqlParams(0).Direction = System.Data.ParameterDirection.Input
            sqlParams(0).Value = If(orhId > 0, CObj(orhId), DBNull.Value)

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@vendor_code"
            sqlParams(1).DbType = DbType.String
            sqlParams(1).Direction = System.Data.ParameterDirection.Input
            sqlParams(1).Value = If(vendorCode = "", DBNull.Value, CObj(vendorCode))

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@status"
            sqlParams(2).DbType = DbType.String
            sqlParams(2).Direction = System.Data.ParameterDirection.Input
            sqlParams(2).Value = If(status = "", DBNull.Value, CObj(status))

            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_dispatch_dtls_fgvendor]", System.Data.CommandType.StoredProcedure, sqlParams)
            Return DS
        Catch ex As Exception
            Throw ex
        End Try
    End Function
#End Region

#Region "Vendor Factory Link (Author: MUKESH BHAGAT 26-Oct-2026)"
    ' Which Berger factories are near an FG vendor (opc_vendor_factory_link). Used by VendorFactoryLink.aspx and by the
    ' HO / Material Dept price comparison (RM cost at those factories from LMIS_DB.dbo.PMAC_COST).
    ''' <summary>[opc_vendor_factory_lookup] factories (org_type FACTORY) matching code / name / city.</summary>
    Function GetVendorFactoryLookup(ByVal searchKey As String) As DataSet
        Dim p() As SqlParameter = {New SqlParameter("@search_key", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(searchKey), CObj(DBNull.Value), searchKey.Trim())}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_factory_lookup]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_vendor_factory_link_get] the vendor's factory (active row first).</summary>
    Function GetVendorFactoryLinks(ByVal vendorCode As String, ByVal activeOnly As String) As DataSet
        Dim p() As SqlParameter = {New SqlParameter("@vendor_code", SqlDbType.VarChar, 50) With {.Value = vendorCode}, New SqlParameter("@active_only", SqlDbType.Char, 1) With {.Value = If(activeOnly = "N", "N", "Y")}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_factory_link_get]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_vendor_factory_link_list] overview: one row per vendor with its factory.</summary>
    Function ListVendorFactoryLinks() As DataSet
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_factory_link_list]", CommandType.StoredProcedure)
    End Function

    ''' <summary>[opc_vendor_factory_link_save] sets THE factory of a vendor (one per vendor; the previous link is deactivated). Returns ok + message.</summary>
    Function SaveVendorFactoryLink(ByVal vendorCode As String, ByVal orgCode As String, ByVal remarks As String, ByVal userId As String, ByRef message As String) As Boolean
        Dim p() As SqlParameter = {New SqlParameter("@vendor_code", SqlDbType.VarChar, 50) With {.Value = vendorCode},
                                   New SqlParameter("@org_code", SqlDbType.VarChar, 50) With {.Value = orgCode},
                                   New SqlParameter("@remarks", SqlDbType.VarChar, 500) With {.Value = If(String.IsNullOrWhiteSpace(remarks), CObj(DBNull.Value), remarks.Trim())},
                                   New SqlParameter("@user_id", SqlDbType.VarChar, 50) With {.Value = userId}}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_factory_link_save]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 Then
            message = Convert.ToString(ds.Tables(0).Rows(0)("Message"))
            Return Convert.ToInt32(ds.Tables(0).Rows(0)("Status")) = 1
        End If
        message = "No response from server." : Return False
    End Function
#End Region

#Region "Vendor Scope (Author: MUKESH BHAGAT 14-Oct-2026; Modified-by MUKESH BHAGAT 15-Oct-2026: supplier -> vendor, packaging items removed)"
    ' A vendor (FG vendor unit) declares what it makes: vertical > product > shade > pack (VendorScope.aspx).
    ' Product_Formulation offers that vendor only what is declared here.
    Private Function ScopeParam(ByVal name As String, ByVal value As String, Optional ByVal size As Integer = 50) As SqlParameter
        Return New SqlParameter(name, SqlDbType.VarChar, size) With {.Value = If(String.IsNullOrWhiteSpace(value), CObj(DBNull.Value), value.Trim())}
    End Function

    Function GetScopeVerticals() As DataSet
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_scope_lookup_vertical]", CommandType.StoredProcedure)
    End Function

    ' 08-12-2026 MUKESH BHAGAT: optional brand (limits to its Brand Product Linking)
    Function GetScopeProducts(ByVal sbl As String, ByVal searchKey As String, Optional ByVal brandId As Integer = 0) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@sbl", sbl), ScopeParam("@search_key", searchKey)}
        If brandId > 0 Then p = New SqlParameter() {p(0), p(1), New SqlParameter("@brand_id", SqlDbType.Int) With {.Value = brandId}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_scope_lookup_product]", CommandType.StoredProcedure, p)
    End Function

    Function GetScopePacks(ByVal sbl As String, ByVal prdCode As String) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@sbl", sbl), ScopeParam("@prd_code", prdCode)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_scope_lookup_pack]", CommandType.StoredProcedure, p)
    End Function

    Function GetScopeList(ByVal vendorCode As String, ByVal activeOnly As String, Optional ByVal brandId As Integer = 0) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@vendor_code", vendorCode), ScopeParam("@active_only", activeOnly, 1)}
        If brandId > 0 Then p = New SqlParameter() {p(0), p(1), New SqlParameter("@brand_id", SqlDbType.Int) With {.Value = brandId}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_scope_list]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_vendor_scope_get] - tables 0 header, 1 shades, 2 packs.</summary>
    Function GetScope(ByVal vsId As Integer) As DataSet
        Dim p() As SqlParameter = {New SqlParameter("@vs_id", SqlDbType.Int) With {.Value = vsId}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_scope_get]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_vendor_scope_deactivate] - returns the SP message.</summary>
    Function SetScopeActive(ByVal vsId As Integer, ByVal active As String, ByVal userId As String) As String
        Dim p() As SqlParameter = {New SqlParameter("@vs_id", SqlDbType.Int) With {.Value = vsId}, ScopeParam("@active", active, 1), ScopeParam("@user_id", userId)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_scope_deactivate]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 Then Return Convert.ToString(ds.Tables(0).Rows(0)("Message"))
        Return "No response from server."
    End Function

    ''' <summary>[opc_vendor_scope_save] - shades / packs are single-column tables of codes (empty = all). Returns Status (1 = ok) and Message.</summary>
    Function SaveScope(ByVal vendorCode As String, ByVal sbl As String, ByVal prdCode As String, ByVal shades As DataTable, ByVal packs As DataTable, ByVal userId As String, ByRef message As String) As Boolean
        Dim sqlConn As SqlConnection = Nothing
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection
            Dim sqlCmd As New SqlCommand("[dbo].[opc_vendor_scope_save]", sqlConn)
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.Parameters.Add(ScopeParam("@vendor_code", vendorCode))
            sqlCmd.Parameters.Add(ScopeParam("@sbl", sbl))
            sqlCmd.Parameters.Add(ScopeParam("@prd_code", prdCode))
            Dim pS As SqlParameter = sqlCmd.Parameters.Add("@shades", SqlDbType.Structured) : pS.TypeName = "dbo.tbl_opc_vendor_scope_shade" : pS.Value = shades
            Dim pP As SqlParameter = sqlCmd.Parameters.Add("@packs", SqlDbType.Structured) : pP.TypeName = "dbo.tbl_opc_vendor_scope_pack" : pP.Value = packs
            sqlCmd.Parameters.Add(ScopeParam("@user_id", userId))
            Using dr As SqlDataReader = sqlCmd.ExecuteReader()
                If dr.Read() Then
                    message = Convert.ToString(dr("Message"))
                    Return Convert.ToInt32(dr("Status")) = 1
                End If
            End Using
            message = "No response from server."
            Return False
        Finally
            If sqlConn IsNot Nothing Then sqlConn.Close()
        End Try
    End Function

    ' ---- used by Product_Formulation: product / shade / pack are limited to the vendor's scope ----
    ''' <summary>Modified-by MUKESH BHAGAT 30-10-2026: brandId (0 = none) limits the products to the Brand Product Linking of that brand.</summary>
    Function GetScopeProductSearch(ByVal vendorCode As String, ByVal searchKey As String, Optional ByVal brandId As Integer = 0) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@vendor_code", vendorCode), ScopeParam("@search_key", searchKey),
                                   New SqlParameter("@brand_id", SqlDbType.Int) With {.Value = If(brandId > 0, CObj(brandId), DBNull.Value)}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_scope_product_search]", CommandType.StoredProcedure, p)
    End Function

    Function GetScopeFormulationShades(ByVal vendorCode As String, ByVal prdCode As String) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@vendor_code", vendorCode), ScopeParam("@prd_code", prdCode)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_scope_formulation_shades]", CommandType.StoredProcedure, p)
    End Function

    Function GetScopeFormulationPacks(ByVal vendorCode As String, ByVal prdCode As String, Optional ByVal shadeCode As String = Nothing) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@vendor_code", vendorCode), ScopeParam("@prd_code", prdCode), ScopeParam("@shd_code", shadeCode, 10)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_scope_formulation_packs]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>Cost names of a pack = every active packaging (PKG) item, until the pack -> item master exists.</summary>
    Function GetPackagingItemList() As DataSet
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_packaging_item_list]", CommandType.StoredProcedure)
    End Function

    ' ---- 03-12-2026 (MUKESH BHAGAT): optional supplier per raw material line ----
    Sub SetFormulationLineSuppliers(ByVal sfId As Integer, ByVal lines As DataTable)
        Dim pl As New SqlParameter("@lines", SqlDbType.Structured) With {.TypeName = "dbo.tbl_opc_sku_line_supplier", .Value = lines}
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}, pl}
        DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_set_line_suppliers]", CommandType.StoredProcedure, p)
    End Sub

    Function GetFormulationLineSuppliers(ByVal sfId As Integer) As DataTable
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_get_line_suppliers]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then Return ds.Tables(0)
        Return New DataTable()
    End Function

    Sub SetFormulationShade(ByVal sfId As Integer, ByVal shadeCode As String)
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}, ScopeParam("@shade_code", shadeCode)}
        DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_shade_set]", CommandType.StoredProcedure, p)
    End Sub

    Function GetFormulationShade(ByVal sfId As Integer) As String
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_shade_get]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 Then Return Convert.ToString(ds.Tables(0).Rows(0)("shade_code")).Trim()
        Return ""
    End Function

    ' ---- Material Department review step (Author: MUKESH BHAGAT 22-10-2026) ----
    Public Shared Function NewMaterialReviewTable() As DataTable
        Dim dt As New DataTable()
        dt.Columns.Add("rawmat_code", GetType(String))
        dt.Columns.Add("site_cost", GetType(Decimal))
        dt.Columns.Add("material_price", GetType(Decimal))
        Return dt
    End Function

    ''' <summary>[opc_sku_formulation_forward] HO sends the latest PENDING revision to the Material Dept. Returns ok + message.</summary>
    ' ---- 04-12-2026 (MUKESH BHAGAT): HO chooses which Material Dept person gets the formulation ----
    Function GetFormulationMaterialUsers() As DataTable
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_material_users]", CommandType.StoredProcedure)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 Then Return ds.Tables(0)
        Return New DataTable()
    End Function

    Function ForwardSkuFormulationTo(ByVal sfId As Integer, ByVal userId As String, ByVal toUserId As String, ByRef message As String, ByRef toMail As String, ByRef toName As String) As Boolean
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}, ScopeParam("@user_id", userId), ScopeParam("@to_user_id", toUserId)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_material_forward_to]", CommandType.StoredProcedure, p)
        toMail = "" : toName = ""
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 Then
            message = Convert.ToString(ds.Tables(0).Rows(0)("Message"))
            toMail = Convert.ToString(ds.Tables(0).Rows(0)("ToMail")).Trim()
            toName = Convert.ToString(ds.Tables(0).Rows(0)("ToName")).Trim()
            Return Convert.ToInt32(ds.Tables(0).Rows(0)("Status")) = 1
        End If
        message = "No response from server." : Return False
    End Function

    Function GetFormulationMaterialAssigned(ByVal sfId As Integer) As DataSet
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_material_assigned]", CommandType.StoredProcedure, p)
    End Function

    ' 07-12-2026 MUKESH BHAGAT: rates of the last approved release, shown beside a revision
    Function GetFormulationLastApproved(ByVal sfId As Integer) As DataSet
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_last_approved]", CommandType.StoredProcedure, p)
    End Function

    Function ForwardSkuFormulation(ByVal sfId As Integer, ByVal userId As String, ByRef message As String) As Boolean
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}, ScopeParam("@user_id", userId)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_forward]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 Then
            message = Convert.ToString(ds.Tables(0).Rows(0)("Message"))
            Return Convert.ToInt32(ds.Tables(0).Rows(0)("Status")) = 1
        End If
        message = "No response from server." : Return False
    End Function

    Public Shared Function NewMaterialReviewPackTable() As DataTable
        Dim dt As New DataTable()
        dt.Columns.Add("pch_id", GetType(Integer))
        dt.Columns.Add("processing_fee", GetType(Decimal))
        dt.Columns.Add("margin_pct", GetType(Decimal))
        Return dt
    End Function

    Public Shared Function NewMaterialReviewLineTable() As DataTable
        Dim dt As New DataTable()
        dt.Columns.Add("pcd_id", GetType(Integer))
        dt.Columns.Add("amount", GetType(Decimal))
        Return dt
    End Function

    ''' <summary>[opc_sku_formulation_material_review] Material Dept answer: per raw material site cost + suggested price, per pack
    ''' suggested processing fee / margin %, per cost line suggested amount, remarks (packaging added 26-10-2026). Returns ok + message.</summary>
    Function SaveMaterialReview(ByVal sfId As Integer, ByVal review As DataTable, ByVal remarks As String, ByVal userId As String, ByRef message As String,
                                Optional ByVal packsReview As DataTable = Nothing, Optional ByVal linesReview As DataTable = Nothing) As Boolean
        Dim sqlConn As SqlConnection = Nothing
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection
            Dim sqlCmd As New SqlCommand("[dbo].[opc_sku_formulation_material_review]", sqlConn)
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.Parameters.Add("@sf_id", SqlDbType.Int).Value = sfId
            Dim pR As SqlParameter = sqlCmd.Parameters.Add("@review", SqlDbType.Structured) : pR.TypeName = "dbo.tbl_opc_sku_formulation_review" : pR.Value = review
            Dim pP As SqlParameter = sqlCmd.Parameters.Add("@packs_review", SqlDbType.Structured) : pP.TypeName = "dbo.tbl_opc_sku_formulation_review_pack" : pP.Value = If(packsReview, NewMaterialReviewPackTable())
            Dim pL As SqlParameter = sqlCmd.Parameters.Add("@lines_review", SqlDbType.Structured) : pL.TypeName = "dbo.tbl_opc_sku_formulation_review_line" : pL.Value = If(linesReview, NewMaterialReviewLineTable())
            sqlCmd.Parameters.Add(ScopeParam("@remarks", remarks, 1000))
            sqlCmd.Parameters.Add(ScopeParam("@user_id", userId))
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

    ''' <summary>[opc_sku_formulation_factory_costs] RM cost per raw material at the vendor's linked factories, nearest first. HO / Material Dept only.</summary>
    Function GetFormulationFactoryCosts(ByVal sfId As Integer, ByVal vendorCode As String) As DataSet
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}, ScopeParam("@vendor_code", vendorCode)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_factory_costs]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>[opc_sku_formulation_review_get] table 0 = forwarded / answered by + remarks, table 1 = per raw material figures. HO / Material Dept only.</summary>
    Function GetMaterialReview(ByVal sfId As Integer) As DataSet
        Dim p() As SqlParameter = {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_review_get]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>Raw material search of Product_Formulation: the usual list plus the manual items of one vendor unit only.</summary>
    Function SearchRawMaterialForFormulation(ByVal searchText As String, ByVal unitCode As String) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@search_key", searchText), ScopeParam("@unit_code", unitCode, 20)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_rawmat_search_formulation]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>Adds a raw material that is not in the master, visible to @unitCode only. Returns {status, message, code, display name}; status 1 added, 2 already added, 0 error.</summary>
    Function AddManualRawMaterial(ByVal name As String, ByVal unitCode As String, ByVal userId As String) As String()
        Dim p() As SqlParameter = {ScopeParam("@name", name, 200), ScopeParam("@unit_code", unitCode, 20), ScopeParam("@user_id", userId, 20)}
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_rawmat_add_manual]", CommandType.StoredProcedure, p)
        If ds IsNot Nothing AndAlso ds.Tables.Count > 0 AndAlso ds.Tables(0).Rows.Count > 0 Then
            Dim r As DataRow = ds.Tables(0).Rows(0)
            Return New String() {Convert.ToString(r("Status")), Convert.ToString(r("Message")), Convert.ToString(r("Code")), Convert.ToString(r("Name"))}
        End If
        Return New String() {"0", "No response from server.", "", ""}
    End Function
#End Region

#Region "OPC Raw Material Creation"
    Function GetOpcRawMaterialCreationList(ByVal unitCode As String, ByVal searchKey As String, Optional ByVal itemType As String = "") As DataSet
        Dim p() As SqlParameter = {ScopeParam("@unit_code", unitCode, 20), ScopeParam("@search_key", searchKey, 200), ScopeParam("@item_type", itemType, 3)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_raw_material_creation_list]", CommandType.StoredProcedure, p)
    End Function

    Function GetOpcRawMaterialCreation(ByVal rmmCode As String) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@rmm_code", rmmCode, 50)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_raw_material_creation_get]", CommandType.StoredProcedure, p)
    End Function

    'Modified-by MUKESH BHAGAT on 04-11-2026 : unitCode "ALL" = raw material entered by HO for every vendor; bergerCode / bergerNotBuy link the Berger code
    '(or "Berger doesn't buy this product") at creation - same columns as the Raw Material Code Linking page.
    Function InsertOpcRawMaterialCreation(ByVal name As String, ByVal unitCode As String, ByVal userId As String, Optional ByVal itemType As String = "RM", Optional ByVal bergerCode As String = "", Optional ByVal bergerNotBuy As Boolean = False) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@name", name, 200), ScopeParam("@unit_code", unitCode, 20), ScopeParam("@user_id", userId, 20), New SqlParameter("@item_type", SqlDbType.VarChar, 3) With {.Value = If(String.Equals(itemType, "PKG", StringComparison.OrdinalIgnoreCase), "PKG", "RM")},
                                   ScopeParam("@berger_code", bergerCode, 50), New SqlParameter("@berger_not_buy", SqlDbType.Char, 1) With {.Value = If(bergerNotBuy, "Y", "N")}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_raw_material_creation_insert]", CommandType.StoredProcedure, p)
    End Function

    'setBerger = True (HO edit of a raw material) also saves the Berger code / "doesn't buy".
    Function UpdateOpcRawMaterialCreation(ByVal rmmCode As String, ByVal name As String, ByVal active As String, ByVal userId As String, Optional ByVal setBerger As Boolean = False, Optional ByVal bergerCode As String = "", Optional ByVal bergerNotBuy As Boolean = False) As DataSet
        Dim p() As SqlParameter = {ScopeParam("@rmm_code", rmmCode, 50), ScopeParam("@name", name, 200), ScopeParam("@active", active, 1), ScopeParam("@user_id", userId, 20),
                                   New SqlParameter("@set_berger", SqlDbType.Bit) With {.Value = setBerger}, ScopeParam("@berger_code", bergerCode, 50), New SqlParameter("@berger_not_buy", SqlDbType.Char, 1) With {.Value = If(bergerNotBuy, "Y", "N")}}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_raw_material_creation_update]", CommandType.StoredProcedure, p)
    End Function
#End Region
#Region "FG Vendor Master"
    Public Function Vendor_List_Get(ByVal unitcode As String) As DataSet
        Dim VendorListSet As New DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@unit_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = System.Data.ParameterDirection.Input
        sqlParams(0).Value = If(Not String.IsNullOrWhiteSpace(unitcode), CObj(unitcode.Trim()), DBNull.Value)

        VendorListSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[FG_VendorUnit_List]", Data.CommandType.StoredProcedure, sqlParams)
        Return VendorListSet
    End Function
    Public Function RFQ_Vendor_List(ByVal searchcode As String) As DataSet
        Dim VendorListSet As New DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@searchcode"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = System.Data.ParameterDirection.Input
        sqlParams(0).Value = searchcode

        VendorListSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[fg_getVendorList]", Data.CommandType.StoredProcedure, sqlParams)
        Return VendorListSet
    End Function
    Public Function Get_FG_Vendor_dtlsList(ByVal vendorcode As Integer) As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(0) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@vendor_id"
            sqlParams(0).DbType = DbType.String
            sqlParams(0).Direction = System.Data.ParameterDirection.Input
            sqlParams(0).Value = vendorcode

            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[Get_Vendor_Site_Details]", System.Data.CommandType.StoredProcedure, sqlParams)
            Return DS
        Catch ex As Exception
            Throw ex
        End Try
    End Function

    Public Function InsertFGVendor(ByVal unitCompany As String, ByVal unitName As String, ByVal unitRegn As String, ByVal add1 As String, ByVal add2 As String, ByVal add3 As String, ByVal stateName As String, ByVal cityName As String, ByVal pinCode As String, ByVal oracleId As String, ByVal siteId As Long, ByVal siteCode As String, ByVal createdUser As String, ByRef errorMessage As String) As Integer
        Dim sqlConn As SqlConnection = Nothing
        Dim status As Integer = 0

        Try
            sqlConn = DBFactory.GetHelper.OpenConnection()
            Dim sqlParams(14) As SqlParameter

            sqlParams(0) = New SqlParameter("@unit_company", SqlDbType.VarChar, 15)
            sqlParams(0).Value = If(unitCompany = "", DBNull.Value, CObj(unitCompany))

            sqlParams(1) = New SqlParameter("@unit_name", SqlDbType.VarChar, 50)
            sqlParams(1).Value = unitName

            sqlParams(2) = New SqlParameter("@unit_regn", SqlDbType.VarChar, 2)
            sqlParams(2).Value = If(unitRegn = "", "00", CObj(Left(unitRegn, 2)))

            sqlParams(3) = New SqlParameter("@unit_add_1", SqlDbType.VarChar, 30)
            sqlParams(3).Value = If(add1 = "", DBNull.Value, CObj(Left(add1, 30)))

            sqlParams(4) = New SqlParameter("@unit_add_2", SqlDbType.VarChar, 30)
            sqlParams(4).Value = If(add2 = "", DBNull.Value, CObj(Left(add2, 30)))

            sqlParams(5) = New SqlParameter("@unit_add_3", SqlDbType.VarChar, 30)
            sqlParams(5).Value = If(add3 = "", DBNull.Value, CObj(Left(add3, 30)))

            sqlParams(6) = New SqlParameter("@unit_state", SqlDbType.VarChar, 20)
            sqlParams(6).Value = If(stateName = "", DBNull.Value, CObj(Left(stateName, 20)))

            sqlParams(7) = New SqlParameter("@unit_city", SqlDbType.VarChar, 20)
            sqlParams(7).Value = If(cityName = "", DBNull.Value, CObj(Left(cityName, 20)))

            sqlParams(8) = New SqlParameter("@unit_pin", SqlDbType.VarChar, 6)
            sqlParams(8).Value = If(pinCode = "", DBNull.Value, CObj(Left(pinCode, 6)))

            sqlParams(9) = New SqlParameter("@unit_oracle_id", SqlDbType.VarChar, 10)
            sqlParams(9).Value = oracleId

            sqlParams(10) = New SqlParameter("@site_id", SqlDbType.BigInt)
            sqlParams(10).Value = If(siteId > 0, CObj(siteId), DBNull.Value)

            sqlParams(11) = New SqlParameter("@site_code", SqlDbType.VarChar, 500)
            sqlParams(11).Value = If(siteCode = "", DBNull.Value, CObj(siteCode))

            sqlParams(12) = New SqlParameter("@created_user", SqlDbType.VarChar, 20)
            sqlParams(12).Value = createdUser

            sqlParams(13) = New SqlParameter("@Status", SqlDbType.Int)
            sqlParams(13).Direction = ParameterDirection.Output

            sqlParams(14) = New SqlParameter("@ErrorMsg", SqlDbType.VarChar, 500)
            sqlParams(14).Direction = ParameterDirection.Output

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[fg_vendor_mstr_insert]"
            sqlCmd.Parameters.AddRange(sqlParams)
            sqlCmd.ExecuteNonQuery()

            If sqlParams(13).Value IsNot Nothing AndAlso sqlParams(13).Value IsNot DBNull.Value Then
                status = Convert.ToInt32(sqlParams(13).Value)
            End If

            If sqlParams(14).Value IsNot Nothing AndAlso sqlParams(14).Value IsNot DBNull.Value Then
                errorMessage = Convert.ToString(sqlParams(14).Value)
            Else
                errorMessage = String.Empty
            End If
        Finally
            If sqlConn IsNot Nothing Then
                sqlConn.Close()
            End If
        End Try

        Return status
    End Function
    Public Function SiteDetailsList(ByVal searchcode As Integer) As DataSet
        Dim VendorListSet As New DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendorcode"
        sqlParams(0).DbType = DbType.Int32
        sqlParams(0).Direction = System.Data.ParameterDirection.Input
        sqlParams(0).Value = searchcode

        VendorListSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[GetSiteDtls]", Data.CommandType.StoredProcedure, sqlParams)
        Return VendorListSet
    End Function
    Public Function VendorList() As DataSet
        Dim VendorListSet As New DataSet
        VendorListSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[FG_Vendor_List]", Data.CommandType.StoredProcedure)
        Return VendorListSet
    End Function
#End Region
End Class
