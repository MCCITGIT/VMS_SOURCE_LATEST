Imports System.Data
Imports System.Data.SqlClient
Imports Microsoft.VisualBasic
Imports NPOI.SS.Formula.Functions
Imports VMS.DataAccess

Public Class POLinkingRequestClass
    Public Function GetPOLinkingReqList(ByVal depotCode As String, ByVal vendorCode As String, ByVal status As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams As SqlParameter() = New SqlParameter(2) {}
        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@depotCode"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = System.Data.ParameterDirection.Input
        sqlParams(0).Value = If(depotCode = "", DBNull.Value, CObj(depotCode))

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@vendorCode"
        sqlParams(1).DbType = DbType.String
        sqlParams(1).Direction = System.Data.ParameterDirection.Input
        sqlParams(1).Value = If(vendorCode = "", DBNull.Value, CObj(vendorCode))

        sqlParams(2) = New SqlParameter()
        sqlParams(2).ParameterName = "@status"
        sqlParams(2).DbType = DbType.String
        sqlParams(2).Direction = System.Data.ParameterDirection.Input
        sqlParams(2).Value = If(status = "", DBNull.Value, CObj(status))
        DS = DBFactory.GetHelper().ExecuteDataSet("Get_POLinkingRequest_List", System.Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function
    Public Function GetToMailAddress() As DataSet
        Dim DS As System.Data.DataSet

        DS = DBFactory.GetHelper().ExecuteDataSet("[VMS].[dbo].[Get_To_Mail_Address]", System.Data.CommandType.StoredProcedure)
        Return DS
    End Function
    Public Function RejectPOLinking(ByVal hdrID As Long, ByVal userId As String) As Integer

        'sqlConn checks the status of Sql connection whether in open or close state
        Dim sqlConn As SqlConnection = Nothing
        'sqlTrans checks the type of operation to be performed for a particular Sql transaction
        Dim sqlTrans As SqlTransaction = Nothing
        Dim numRowsAffected As Integer
        Dim sqlParams(1) As SqlParameter
        Try

            sqlConn = DBFactory.GetHelper.OpenConnection()
            sqlTrans = sqlConn.BeginTransaction()

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@hdrID"
            sqlParams(0).DbType = DbType.Int64
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = hdrID

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@user"
            sqlParams(1).DbType = DbType.String
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = userId

            'sqlCmd is the object instance of the SqlCommand 
            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "Reject_POLinking"
            sqlCmd.Parameters.AddRange(sqlParams)
            numRowsAffected = sqlCmd.ExecuteNonQuery()

            'SqlTrans is set to commit to save the transaction
            sqlTrans.Commit()

        Catch ex As Exception
            If Not (sqlTrans Is Nothing) Then
                'SqlTrans is set to Rollback to go back to the beginning of the transaction
                sqlTrans.Rollback()
            End If
            Throw ex
        Finally
            If Not (sqlConn Is Nothing) Then
                'sqlConn is set to close state after completing the transaction
                sqlConn.Close()
            End If
        End Try

        Return numRowsAffected

    End Function

#Region "Kazi"
    Public Function GetDispatchList(ByVal rmVendorCode As String, ByVal dispatch_status As String) As DataSet
        Try
            'rmVendorCode = "RM001"
            Dim DS As DataSet
            Dim sqlParams(1) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@rm_vendor_code"
            sqlParams(0).DbType = DbType.String
            sqlParams(0).Direction = System.Data.ParameterDirection.Input
            sqlParams(0).Value = If(rmVendorCode = "", DBNull.Value, CObj(rmVendorCode))

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@dispatch_status"
            sqlParams(1).DbType = DbType.String
            sqlParams(1).Direction = System.Data.ParameterDirection.Input
            sqlParams(1).Value = If(dispatch_status = "", DBNull.Value, CObj(dispatch_status))

            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_request_list]", System.Data.CommandType.StoredProcedure, sqlParams)
            Return DS
        Catch ex As Exception
            Throw ex
        End Try
    End Function

    Public Function GetRequestDetails(ByVal orhId As Integer, ByVal vendorCode As String) As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(1) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@orh_id"
            sqlParams(0).DbType = DbType.Int32
            sqlParams(0).Direction = System.Data.ParameterDirection.Input
            sqlParams(0).Value = If(orhId > 0, CObj(orhId), DBNull.Value)

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@vendor_code"
            sqlParams(1).DbType = DbType.String
            sqlParams(1).Direction = System.Data.ParameterDirection.Input
            sqlParams(1).Value = If(vendorCode = "", DBNull.Value, CObj(vendorCode))

            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_request_dtls]", System.Data.CommandType.StoredProcedure, sqlParams)
            Return DS
        Catch ex As Exception
            Throw ex
        End Try
    End Function

    'Public Function InsertDispatchDetails(ByRef dispatchEntity As DistpacthDetailsEntity, ByVal dtDetails As DataTable) As Integer

    '    Dim sqlConn As SqlConnection = Nothing
    '    Dim sqlTrans As SqlTransaction = Nothing

    '    sqlConn = DBFactory.GetHelper.OpenConnection()

    '    Dim MsgID As Integer
    '    Dim sqlParams(17) As SqlParameter

    '    Try
    '        sqlTrans = sqlConn.BeginTransaction()

    '        sqlParams(0) = New SqlParameter()
    '        sqlParams(0).ParameterName = "@RequestID"
    '        sqlParams(0).SqlDbType = SqlDbType.Int
    '        sqlParams(0).Direction = Data.ParameterDirection.Input
    '        sqlParams(0).Value = dispatchEntity.ReqID

    '        sqlParams(1) = New SqlParameter()
    '        sqlParams(1).ParameterName = "@CourierID"
    '        sqlParams(1).SqlDbType = SqlDbType.Int
    '        sqlParams(1).Direction = Data.ParameterDirection.Input
    '        sqlParams(1).Value = dispatchEntity.CourierId

    '        sqlParams(2) = New SqlParameter()
    '        sqlParams(2).ParameterName = "@InvNo"
    '        sqlParams(2).SqlDbType = SqlDbType.VarChar
    '        sqlParams(2).Direction = Data.ParameterDirection.Input
    '        sqlParams(2).Value = dispatchEntity.InvoiceNo

    '        sqlParams(3) = New SqlParameter()
    '        sqlParams(3).ParameterName = "@InvDate"
    '        sqlParams(3).SqlDbType = SqlDbType.Date
    '        sqlParams(3).Direction = Data.ParameterDirection.Input
    '        If dispatchEntity.InvoiceDate = DateTime.MinValue Then
    '            sqlParams(3).Value = DBNull.Value
    '        Else
    '            sqlParams(3).Value = dispatchEntity.InvoiceDate
    '        End If

    '        sqlParams(4) = New SqlParameter()
    '        sqlParams(4).ParameterName = "@TransName"
    '        sqlParams(4).SqlDbType = SqlDbType.VarChar
    '        sqlParams(4).Direction = Data.ParameterDirection.Input
    '        sqlParams(4).Value = dispatchEntity.TransporterName

    '        sqlParams(5) = New SqlParameter()
    '        sqlParams(5).ParameterName = "@LRNo"
    '        sqlParams(5).SqlDbType = SqlDbType.VarChar
    '        sqlParams(5).Direction = Data.ParameterDirection.Input
    '        sqlParams(5).Value = dispatchEntity.LRNumber

    '        sqlParams(6) = New SqlParameter()
    '        sqlParams(6).ParameterName = "@LRDate"
    '        sqlParams(6).SqlDbType = SqlDbType.DateTime
    '        sqlParams(6).Direction = Data.ParameterDirection.Input
    '        If dispatchEntity.LRDt = DateTime.MinValue Then
    '            sqlParams(6).Value = DBNull.Value
    '        Else
    '            sqlParams(6).Value = dispatchEntity.LRDt
    '        End If

    '        sqlParams(7) = New SqlParameter()
    '        sqlParams(7).ParameterName = "@VehicleNo"
    '        sqlParams(7).SqlDbType = SqlDbType.VarChar
    '        sqlParams(7).Direction = Data.ParameterDirection.Input
    '        sqlParams(7).Value = dispatchEntity.VehicleNumber

    '        sqlParams(8) = New SqlParameter()
    '        sqlParams(8).ParameterName = "@LRDoc"
    '        sqlParams(8).SqlDbType = SqlDbType.VarChar
    '        sqlParams(8).Direction = Data.ParameterDirection.Input
    '        sqlParams(8).Value = dispatchEntity.LRDocument

    '        sqlParams(9) = New SqlParameter()
    '        sqlParams(9).ParameterName = "@DelType"
    '        sqlParams(9).SqlDbType = SqlDbType.VarChar
    '        sqlParams(9).Direction = Data.ParameterDirection.Input
    '        sqlParams(9).Value = dispatchEntity.DeliveryType

    '        sqlParams(10) = New SqlParameter()
    '        sqlParams(10).ParameterName = "@CreatedUser"
    '        sqlParams(10).SqlDbType = SqlDbType.VarChar
    '        sqlParams(10).Direction = Data.ParameterDirection.Input
    '        sqlParams(10).Value = dispatchEntity.CreatedUser

    '        sqlParams(11) = New SqlParameter()
    '        sqlParams(11).ParameterName = "@DispatchDate"
    '        sqlParams(11).SqlDbType = SqlDbType.Date
    '        sqlParams(11).Direction = Data.ParameterDirection.Input
    '        sqlParams(11).Value = DateTime.Today

    '        sqlParams(12) = New SqlParameter()
    '        sqlParams(12).ParameterName = "@Details"
    '        sqlParams(12).SqlDbType = SqlDbType.Structured
    '        sqlParams(12).TypeName = "dbo.udt_DispatchDetails"
    '        sqlParams(12).Direction = Data.ParameterDirection.Input
    '        sqlParams(12).Value = dtDetails

    '        sqlParams(13) = New SqlParameter()
    '        sqlParams(13).ParameterName = "@DocFileName"
    '        sqlParams(13).SqlDbType = SqlDbType.VarChar
    '        sqlParams(13).Direction = Data.ParameterDirection.Input
    '        sqlParams(13).Value = If(String.IsNullOrEmpty(dispatchEntity.DocFileName), CType(DBNull.Value, Object), dispatchEntity.DocFileName)

    '        sqlParams(14) = New SqlParameter()
    '        sqlParams(14).ParameterName = "@DocPath"
    '        sqlParams(14).SqlDbType = SqlDbType.VarChar
    '        sqlParams(14).Direction = Data.ParameterDirection.Input
    '        sqlParams(14).Value = If(String.IsNullOrEmpty(dispatchEntity.DocPath), CType(DBNull.Value, Object), dispatchEntity.DocPath)

    '        sqlParams(15) = New SqlParameter()
    '        sqlParams(15).ParameterName = "@NewHdrID"
    '        sqlParams(15).SqlDbType = SqlDbType.Int
    '        sqlParams(15).Direction = Data.ParameterDirection.Output

    '        sqlParams(16) = New SqlParameter()
    '        sqlParams(16).ParameterName = "@Status"
    '        sqlParams(16).SqlDbType = SqlDbType.Int
    '        sqlParams(16).Direction = Data.ParameterDirection.Output

    '        sqlParams(17) = New SqlParameter()
    '        sqlParams(17).ParameterName = "@ErrorMsg"
    '        sqlParams(17).SqlDbType = SqlDbType.NVarChar
    '        sqlParams(17).Size = 4000
    '        sqlParams(17).Direction = Data.ParameterDirection.Output

    '        Dim sqlCmd As New SqlCommand()
    '        sqlCmd.Connection = sqlConn
    '        sqlCmd.Transaction = sqlTrans
    '        sqlCmd.CommandType = CommandType.StoredProcedure
    '        sqlCmd.CommandText = "[dbo].[opc_insert_dispatch_dtls]"
    '        sqlCmd.Parameters.AddRange(sqlParams)
    '        sqlCmd.ExecuteNonQuery()

    '        MsgID = CType(sqlParams(16).Value, Integer) ' @Status

    '        ' -------- Commit or Rollback based on @Status --------
    '        If MsgID = 1 Then
    '            sqlTrans.Commit()

    '            If sqlParams(15).Value IsNot DBNull.Value Then          ' @NewHdrID — shifted from 13 to 15
    '                dispatchEntity.HdrID = CType(sqlParams(15).Value, Integer)
    '            End If
    '        Else
    '            sqlTrans.Rollback()

    '            If sqlParams(17).Value IsNot DBNull.Value Then
    '                dispatchEntity.Message = CType(sqlParams(17).Value, String)
    '            Else
    '                dispatchEntity.Message = "Dispatch not saved."
    '            End If
    '        End If

    '    Catch ex As Exception
    '        If (sqlTrans IsNot Nothing) Then
    '            sqlTrans.Rollback()
    '        End If
    '        MsgID = 0
    '        dispatchEntity.Message = ex.Message
    '        Throw ex
    '    Finally
    '        If (sqlConn IsNot Nothing) Then
    '            sqlConn.Close()
    '        End If
    '    End Try

    '    Return MsgID

    'End Function

    Public Function InsertDispatchDetails(ByRef dispatchEntity As DistpacthDetailsEntity, ByVal dtDetails As DataTable) As Integer

        Dim sqlConn As SqlConnection = Nothing
        Dim sqlTrans As SqlTransaction = Nothing

        sqlConn = DBFactory.GetHelper.OpenConnection()

        Dim MsgID As Integer
        Dim sqlParams(20) As SqlParameter

        Try
            sqlTrans = sqlConn.BeginTransaction()

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@RequestID"
            sqlParams(0).SqlDbType = SqlDbType.Int
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = dispatchEntity.ReqID

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@CourierID"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = dispatchEntity.CourierId

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@InvNo"
            sqlParams(2).SqlDbType = SqlDbType.VarChar
            sqlParams(2).Direction = Data.ParameterDirection.Input
            sqlParams(2).Value = dispatchEntity.InvoiceNo

            sqlParams(3) = New SqlParameter()
            sqlParams(3).ParameterName = "@InvDate"
            sqlParams(3).SqlDbType = SqlDbType.Date
            sqlParams(3).Direction = Data.ParameterDirection.Input
            If dispatchEntity.InvoiceDate = DateTime.MinValue Then
                sqlParams(3).Value = DBNull.Value
            Else
                sqlParams(3).Value = dispatchEntity.InvoiceDate
            End If

            sqlParams(4) = New SqlParameter()
            sqlParams(4).ParameterName = "@TransName"
            sqlParams(4).SqlDbType = SqlDbType.VarChar
            sqlParams(4).Direction = Data.ParameterDirection.Input
            sqlParams(4).Value = dispatchEntity.TransporterName

            sqlParams(5) = New SqlParameter()
            sqlParams(5).ParameterName = "@LRNo"
            sqlParams(5).SqlDbType = SqlDbType.VarChar
            sqlParams(5).Direction = Data.ParameterDirection.Input
            sqlParams(5).Value = dispatchEntity.LRNumber

            sqlParams(6) = New SqlParameter()
            sqlParams(6).ParameterName = "@LRDate"
            sqlParams(6).SqlDbType = SqlDbType.DateTime
            sqlParams(6).Direction = Data.ParameterDirection.Input
            If dispatchEntity.LRDt = DateTime.MinValue Then
                sqlParams(6).Value = DBNull.Value
            Else
                sqlParams(6).Value = dispatchEntity.LRDt
            End If

            sqlParams(7) = New SqlParameter()
            sqlParams(7).ParameterName = "@VehicleNo"
            sqlParams(7).SqlDbType = SqlDbType.VarChar
            sqlParams(7).Direction = Data.ParameterDirection.Input
            sqlParams(7).Value = dispatchEntity.VehicleNumber

            sqlParams(8) = New SqlParameter()
            sqlParams(8).ParameterName = "@DelType"
            sqlParams(8).SqlDbType = SqlDbType.VarChar
            sqlParams(8).Direction = Data.ParameterDirection.Input
            sqlParams(8).Value = dispatchEntity.DeliveryType

            sqlParams(9) = New SqlParameter()
            sqlParams(9).ParameterName = "@DispatchUser"
            sqlParams(9).SqlDbType = SqlDbType.VarChar
            sqlParams(9).Direction = Data.ParameterDirection.Input
            sqlParams(9).Value = If(String.IsNullOrEmpty(dispatchEntity.rmVendorCode), CType(DBNull.Value, Object), dispatchEntity.rmVendorCode)

            sqlParams(10) = New SqlParameter()
            sqlParams(10).ParameterName = "@CreatedUser"
            sqlParams(10).SqlDbType = SqlDbType.VarChar
            sqlParams(10).Direction = Data.ParameterDirection.Input
            sqlParams(10).Value = dispatchEntity.CreatedUser

            sqlParams(11) = New SqlParameter()
            sqlParams(11).ParameterName = "@DispatchDate"
            sqlParams(11).SqlDbType = SqlDbType.Date
            sqlParams(11).Direction = Data.ParameterDirection.Input
            sqlParams(11).Value = DateTime.Today

            sqlParams(12) = New SqlParameter()
            sqlParams(12).ParameterName = "@Details"
            sqlParams(12).SqlDbType = SqlDbType.Structured
            sqlParams(12).TypeName = "dbo.udt_DispatchDetails"
            sqlParams(12).Direction = Data.ParameterDirection.Input
            sqlParams(12).Value = dtDetails

            sqlParams(13) = New SqlParameter()
            sqlParams(13).ParameterName = "@LRDocFileName"
            sqlParams(13).SqlDbType = SqlDbType.VarChar
            sqlParams(13).Direction = Data.ParameterDirection.Input
            sqlParams(13).Value = If(String.IsNullOrEmpty(dispatchEntity.LRDocFileName), CType(DBNull.Value, Object), dispatchEntity.LRDocFileName)

            sqlParams(14) = New SqlParameter()
            sqlParams(14).ParameterName = "@LRDocPath"
            sqlParams(14).SqlDbType = SqlDbType.VarChar
            sqlParams(14).Direction = Data.ParameterDirection.Input
            sqlParams(14).Value = If(String.IsNullOrEmpty(dispatchEntity.LRDocPath), CType(DBNull.Value, Object), dispatchEntity.LRDocPath)

            sqlParams(15) = New SqlParameter()
            sqlParams(15).ParameterName = "@InvDocFileName"
            sqlParams(15).SqlDbType = SqlDbType.VarChar
            sqlParams(15).Direction = Data.ParameterDirection.Input
            sqlParams(15).Value = If(String.IsNullOrEmpty(dispatchEntity.InvDocFileName), CType(DBNull.Value, Object), dispatchEntity.InvDocFileName)

            sqlParams(16) = New SqlParameter()
            sqlParams(16).ParameterName = "@InvDocPath"
            sqlParams(16).SqlDbType = SqlDbType.VarChar
            sqlParams(16).Direction = Data.ParameterDirection.Input
            sqlParams(16).Value = If(String.IsNullOrEmpty(dispatchEntity.InvDocPath), CType(DBNull.Value, Object), dispatchEntity.InvDocPath)

            sqlParams(17) = New SqlParameter()
            sqlParams(17).ParameterName = "@NewHdrID"
            sqlParams(17).SqlDbType = SqlDbType.Int
            sqlParams(17).Direction = Data.ParameterDirection.Output

            sqlParams(18) = New SqlParameter()
            sqlParams(18).ParameterName = "@Status"
            sqlParams(18).SqlDbType = SqlDbType.Int
            sqlParams(18).Direction = Data.ParameterDirection.Output

            sqlParams(19) = New SqlParameter()
            sqlParams(19).ParameterName = "@ErrorMsg"
            sqlParams(19).SqlDbType = SqlDbType.NVarChar
            sqlParams(19).Size = 4000
            sqlParams(19).Direction = Data.ParameterDirection.Output

            sqlParams(20) = New SqlParameter()
            sqlParams(20).ParameterName = "@CourierDate"
            sqlParams(20).SqlDbType = SqlDbType.DateTime
            sqlParams(20).Direction = Data.ParameterDirection.Input

            If dispatchEntity.CourDt = DateTime.MinValue Then
                sqlParams(20).Value = DBNull.Value
            Else
                sqlParams(20).Value = dispatchEntity.CourDt
            End If

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_insert_dispatch_dtls]"
            sqlCmd.Parameters.AddRange(sqlParams)
            sqlCmd.ExecuteNonQuery()

            MsgID = CType(sqlParams(18).Value, Integer) ' @Status

            ' -------- Commit or Rollback based on @Status --------
            If MsgID = 1 Then
                sqlTrans.Commit()

                If sqlParams(17).Value IsNot DBNull.Value Then          ' @NewHdrID
                    dispatchEntity.HdrID = CType(sqlParams(17).Value, Integer)
                End If
            Else
                sqlTrans.Rollback()

                If sqlParams(19).Value IsNot DBNull.Value Then
                    dispatchEntity.Message = CType(sqlParams(19).Value, String)
                Else
                    dispatchEntity.Message = "Dispatch not saved."
                End If
            End If

        Catch ex As Exception
            If (sqlTrans IsNot Nothing) Then
                sqlTrans.Rollback()
            End If
            MsgID = 0
            'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT point 6 - log the exception; never carry its text to the screen.
            ErrorLog.Write(ex, "POLinkingRequestClass.InsertDispatchDetails")
            dispatchEntity.Message = ErrorLog.GenericMessage
            Throw ex
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try

        Return MsgID

    End Function

    Public Function GetLovDetails(ByVal lov_type As String, ByVal lov_status As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams As SqlParameter() = New SqlParameter(1) {}
        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@lov_type"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = System.Data.ParameterDirection.Input
        sqlParams(0).Value = If(lov_type = "", DBNull.Value, CObj(lov_type))

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@lov_status"
        sqlParams(1).DbType = DbType.String
        sqlParams(1).Direction = System.Data.ParameterDirection.Input
        sqlParams(1).Value = If(lov_status = "", DBNull.Value, CObj(lov_status))

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_lov_details]", System.Data.CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function

    Public Function GetDispatchDetails(ByVal orhId As Integer, ByVal vendorCode As String) As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(1) As SqlParameter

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

            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_dispatch_dtls]", System.Data.CommandType.StoredProcedure, sqlParams)
            Return DS
        Catch ex As Exception
            Throw ex
        End Try
    End Function

    Public Function GetRmConsumedDetails(ByVal userId As String, ByVal Year As String, ByVal Month As String) As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(2) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@user_id"
            sqlParams(0).DbType = DbType.String
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = If(String.IsNullOrEmpty(userId), DBNull.Value, CObj(userId))

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@year"
            sqlParams(1).DbType = DbType.String
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = If(String.IsNullOrEmpty(Year), DBNull.Value, CObj(Year))

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@month"
            sqlParams(2).DbType = DbType.String
            sqlParams(2).Direction = ParameterDirection.Input
            sqlParams(2).Value = If(String.IsNullOrEmpty(Month), DBNull.Value, CObj(Month))

            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_rm_consumed_dtls]", CommandType.StoredProcedure, sqlParams)

            Return DS

        Catch ex As Exception
            Throw
        End Try
    End Function

    Public Function GetPendingDispatchData(ByVal userId As String, ByVal Year As String, ByVal Month As String) As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(2) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@user_id"
            sqlParams(0).DbType = DbType.String
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = If(String.IsNullOrEmpty(userId), DBNull.Value, CObj(userId))

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@year"
            sqlParams(1).DbType = DbType.String
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = If(String.IsNullOrEmpty(Year), DBNull.Value, CObj(Year))

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@month"
            sqlParams(2).DbType = DbType.String
            sqlParams(2).Direction = ParameterDirection.Input
            sqlParams(2).Value = If(String.IsNullOrEmpty(Month), DBNull.Value, CObj(Month))

            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_rm_pending_transit_list]", CommandType.StoredProcedure, sqlParams)

            Return DS

        Catch ex As Exception
            Throw
        End Try
    End Function

    Public Function GetVerifiedVendorList(ByVal userId As String, ByVal Year As String, ByVal Month As String) As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(2) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@user_id"
            sqlParams(0).DbType = DbType.String
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = If(String.IsNullOrEmpty(userId), DBNull.Value, CObj(userId))

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@year"
            sqlParams(1).DbType = DbType.String
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = If(String.IsNullOrEmpty(Year), DBNull.Value, CObj(Year))

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@month"
            sqlParams(2).DbType = DbType.String
            sqlParams(2).Direction = ParameterDirection.Input
            sqlParams(2).Value = If(String.IsNullOrEmpty(Month), DBNull.Value, CObj(Month))

            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_verified_unverified_rm_vendor_list]", CommandType.StoredProcedure, sqlParams)

            Return DS

        Catch ex As Exception
            Throw
        End Try
    End Function

    Public Function Get_Rm_List(ByVal req_id As String, ByVal user_id As String, ByVal rm_code As String) As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(2) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@req_id"
            sqlParams(0).DbType = DbType.Int32
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = req_id

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@user_id"
            sqlParams(1).DbType = DbType.String
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = If(String.IsNullOrEmpty(user_id), DBNull.Value, CObj(user_id))

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@rm_code"
            sqlParams(2).DbType = DbType.String
            sqlParams(2).Direction = ParameterDirection.Input
            sqlParams(2).Value = If(String.IsNullOrEmpty(rm_code), DBNull.Value, CObj(rm_code))

            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_get_rm_list_details]", CommandType.StoredProcedure, sqlParams)

            Return DS

        Catch ex As Exception
            Throw
        End Try
    End Function

    Public Function GetVendorPaymentDashboardDetails(ByVal vendorName As String, ByVal fromDate As Nullable(Of DateTime), ByVal toDate As Nullable(Of DateTime), ByVal userId As String, Optional ByVal despatchType As String = "") As DataSet

        Try
            Dim DS As DataSet
            Dim sqlParams(4) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@from_date"
            sqlParams(0).DbType = DbType.DateTime
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = If(fromDate.HasValue, CType(fromDate.Value, Object), DBNull.Value)

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@to_date"
            sqlParams(1).DbType = DbType.DateTime
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = If(toDate.HasValue, CType(toDate.Value, Object), DBNull.Value)

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@user_id"
            sqlParams(2).DbType = DbType.String
            sqlParams(2).Direction = ParameterDirection.Input
            sqlParams(2).Value = If(String.IsNullOrEmpty(userId), DBNull.Value, CObj(userId))

            sqlParams(3) = New SqlParameter()
            sqlParams(3).ParameterName = "@vendor_name"
            sqlParams(3).DbType = DbType.String
            sqlParams(3).Direction = ParameterDirection.Input
            sqlParams(3).Value = If(String.IsNullOrEmpty(vendorName), DBNull.Value, CObj(vendorName))

            sqlParams(4) = DespatchTypeParam(despatchType)

            'sqlParams(4) = New SqlParameter()
            'sqlParams(4).ParameterName = "@page_number"
            'sqlParams(4).DbType = DbType.Int32
            'sqlParams(4).Direction = ParameterDirection.Input
            'sqlParams(4).Value = pageNo

            'sqlParams(5) = New SqlParameter()
            'sqlParams(5).ParameterName = "@page_size"
            'sqlParams(5).DbType = DbType.Int32
            'sqlParams(5).Direction = ParameterDirection.Input
            'sqlParams(5).Value = pageSize

            'Modified-by MUKESH BHAGAT on 01-12-2026 : new version. GRN Not Done and Manual GRN
            'counts match release id and depot. Roll-back = use "[dbo].[payment_reconciliation_dashboard_dtls]" again.
            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[payment_reconciliation_dashboard_dtls_vr1]", CommandType.StoredProcedure, sqlParams)
            Return DS

        Catch ex As Exception
            Throw
        End Try
    End Function

    Public Function GetGrnNotDoneList(ByVal unitCode As String, ByVal fromDate As String, ByVal toDate As String, ByVal pageNo As Integer, ByVal pageSize As Integer, Optional ByVal despatchType As String = "") As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(3) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@unit_code"
            sqlParams(0).DbType = DbType.String
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = unitCode

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@from_date"
            sqlParams(1).DbType = DbType.DateTime
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = fromDate

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@to_date"
            sqlParams(2).DbType = DbType.DateTime
            sqlParams(2).Direction = ParameterDirection.Input
            sqlParams(2).Value = toDate

            'sqlParams(3) = New SqlParameter()
            'sqlParams(3).ParameterName = "@page_number"
            'sqlParams(3).DbType = DbType.Int32
            'sqlParams(3).Direction = ParameterDirection.Input
            'sqlParams(3).Value = pageNo

            'sqlParams(4) = New SqlParameter()
            'sqlParams(4).ParameterName = "@page_size"
            'sqlParams(4).DbType = DbType.Int32
            'sqlParams(4).Direction = ParameterDirection.Input
            'sqlParams(4).Value = pageSize

            sqlParams(3) = DespatchTypeParam(despatchType)

            'Modified-by MUKESH BHAGAT on 01-12-2026 : new version. A depot stays on this list until
            'that same depot has a GRN. Roll-back = use "[dbo].[get_grn_not_done_details]" again.
            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[get_grn_not_done_details_vr1]", CommandType.StoredProcedure, sqlParams)
            Return DS

        Catch ex As Exception
            Throw
        End Try
    End Function

    Public Function GetManualGrnList(ByVal unitCode As String, ByVal fromDate As String, ByVal toDate As String, ByVal pageNo As Integer, ByVal pageSize As Integer, Optional ByVal despatchType As String = "") As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(3) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@unit_code"
            sqlParams(0).DbType = DbType.String
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = unitCode

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@from_date"
            sqlParams(1).DbType = DbType.DateTime
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = fromDate

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@to_date"
            sqlParams(2).DbType = DbType.DateTime
            sqlParams(2).Direction = ParameterDirection.Input
            sqlParams(2).Value = toDate

            'sqlParams(3) = New SqlParameter()
            'sqlParams(3).ParameterName = "@page_number"
            'sqlParams(3).DbType = DbType.Int32
            'sqlParams(3).Direction = ParameterDirection.Input
            'sqlParams(3).Value = pageNo

            'sqlParams(4) = New SqlParameter()
            'sqlParams(4).ParameterName = "@page_size"
            'sqlParams(4).DbType = DbType.Int32
            'sqlParams(4).Direction = ParameterDirection.Input
            'sqlParams(4).Value = pageSize

            sqlParams(3) = DespatchTypeParam(despatchType)

            'Modified-by MUKESH BHAGAT on 01-12-2026 : new version. A release row is hidden only when
            'a challan exists for that same depot. Roll-back = use "[dbo].[get_manual_grn_details]" again.
            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[get_manual_grn_details_vr1]", CommandType.StoredProcedure, sqlParams)
            Return DS

        Catch ex As Exception
            Throw
        End Try
    End Function

    Public Function GetInvPaymentList(ByVal unitCode As String, ByVal fromDate As String, ByVal toDate As String, ByVal pageNo As Integer, ByVal pageSize As Integer, Optional ByVal despatchType As String = "") As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(3) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@unit_code"
            sqlParams(0).DbType = DbType.String
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = unitCode

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@from_date"
            sqlParams(1).DbType = DbType.DateTime
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = fromDate

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@to_date"
            sqlParams(2).DbType = DbType.DateTime
            sqlParams(2).Direction = ParameterDirection.Input
            sqlParams(2).Value = toDate

            'sqlParams(3) = New SqlParameter()
            'sqlParams(3).ParameterName = "@page_number"
            'sqlParams(3).DbType = DbType.Int32
            'sqlParams(3).Direction = ParameterDirection.Input
            'sqlParams(3).Value = pageNo

            'sqlParams(4) = New SqlParameter()
            'sqlParams(4).ParameterName = "@page_size"
            'sqlParams(4).DbType = DbType.Int32
            'sqlParams(4).Direction = ParameterDirection.Input
            'sqlParams(4).Value = pageSize

            'Modified-by MUKESH BHAGAT on 24-09-2026 : _vr1 SP - the PAID tab now lists only FULLY PAID
            'invoices (invoice_amount - amount_paid = 0), the same rule as the dashboard tile count and
            'the Excel report. The old SP listed every release with a GRN, so GRN-done-but-unpaid rows
            'showed under Paid. Roll-back = use "[dbo].[get_inv_payment_details]" again.
            'Modified-by MUKESH BHAGAT on 01-12-2026 : _vr2. Paid and cancelled rows take the GRN for
            'that depot only. Roll-back = use "[dbo].[get_inv_payment_details_vr1]" again.
            sqlParams(3) = DespatchTypeParam(despatchType)

            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[get_inv_payment_details_vr2]", CommandType.StoredProcedure, sqlParams)
            Return DS

        Catch ex As Exception
            Throw
        End Try
    End Function

    Public Function GetDispatchList(ByVal unitCode As String, ByVal fromDate As String, ByVal toDate As String, ByVal pageNo As Integer, ByVal pageSize As Integer, Optional ByVal despatchType As String = "") As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(3) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@unit_code"
            sqlParams(0).DbType = DbType.String
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = unitCode

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@from_date"
            sqlParams(1).DbType = DbType.DateTime
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = fromDate

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@to_date"
            sqlParams(2).DbType = DbType.DateTime
            sqlParams(2).Direction = ParameterDirection.Input
            sqlParams(2).Value = toDate

            'sqlParams(3) = New SqlParameter()
            'sqlParams(3).ParameterName = "@page_number"
            'sqlParams(3).DbType = DbType.Int32
            'sqlParams(3).Direction = ParameterDirection.Input
            'sqlParams(3).Value = pageNo

            'sqlParams(4) = New SqlParameter()
            'sqlParams(4).ParameterName = "@page_size"
            'sqlParams(4).DbType = DbType.Int32
            'sqlParams(4).Direction = ParameterDirection.Input
            'sqlParams(4).Value = pageSize

            sqlParams(3) = DespatchTypeParam(despatchType)

            'Modified-by MUKESH BHAGAT on 01-12-2026 : new version. GRN number and GRN date are shown
            'only for that challan's depot. Roll-back = use "[dbo].[get_dispatched_details]" again.
            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[get_dispatched_details_vr1]", CommandType.StoredProcedure, sqlParams)
            Return DS

        Catch ex As Exception
            Throw
        End Try
    End Function

    Public Function GetDeliveredList(ByVal unitCode As String, ByVal fromDate As String, ByVal toDate As String, ByVal pageNo As Integer, ByVal pageSize As Integer, Optional ByVal despatchType As String = "") As DataSet
        Try
            Dim DS As DataSet
            Dim sqlParams(3) As SqlParameter

            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@unit_code"
            sqlParams(0).DbType = DbType.String
            sqlParams(0).Direction = ParameterDirection.Input
            sqlParams(0).Value = unitCode

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@from_date"
            sqlParams(1).DbType = DbType.DateTime
            sqlParams(1).Direction = ParameterDirection.Input
            sqlParams(1).Value = fromDate

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@to_date"
            sqlParams(2).DbType = DbType.DateTime
            sqlParams(2).Direction = ParameterDirection.Input
            sqlParams(2).Value = toDate

            'sqlParams(3) = New SqlParameter()
            'sqlParams(3).ParameterName = "@page_number"
            'sqlParams(3).DbType = DbType.Int32
            'sqlParams(3).Direction = ParameterDirection.Input
            'sqlParams(3).Value = pageNo

            'sqlParams(4) = New SqlParameter()
            'sqlParams(4).ParameterName = "@page_size"
            'sqlParams(4).DbType = DbType.Int32
            'sqlParams(4).Direction = ParameterDirection.Input
            'sqlParams(4).Value = pageSize

            sqlParams(3) = DespatchTypeParam(despatchType)

            DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[get_delivered_details]", CommandType.StoredProcedure, sqlParams)
            Return DS

        Catch ex As Exception
            Throw
        End Try
    End Function

    'Despatch type filter: "Depot Despatch" / "Direct Despatch"; empty = all.
    Private Shared Function DespatchTypeParam(ByVal despatchType As String) As SqlParameter
        Dim p As New SqlParameter()
        p.ParameterName = "@type"
        p.DbType = DbType.String
        p.Direction = ParameterDirection.Input
        p.Value = If(String.IsNullOrEmpty(despatchType), DBNull.Value, CObj(despatchType))
        Return p
    End Function

    Public Function InsertRawMaterialPo(ByVal vendor_code As String, ByVal supplier_code As String, ByVal user_id As String, ByVal tbl As DataTable, ByVal freightGst As Nullable(Of Decimal), ByVal freightCost As Decimal, Optional ByVal refPoNo As String = "") As String
        Dim sqlConn As SqlConnection = Nothing
        Dim sqlTrans As SqlTransaction = Nothing
        Dim poNo As String = String.Empty
        sqlConn = DBFactory.GetHelper.OpenConnection
        sqlTrans = sqlConn.BeginTransaction

        Dim sqlParams(6) As SqlParameter
        Try
            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@vendor_code"
            sqlParams(0).SqlDbType = SqlDbType.VarChar
            sqlParams(0).Size = 50
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = vendor_code

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@supplier_code"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Size = 50
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = supplier_code

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@gst"
            sqlParams(2).SqlDbType = SqlDbType.Decimal
            sqlParams(2).Precision = 18
            sqlParams(2).Scale = 2
            sqlParams(2).Direction = Data.ParameterDirection.Input
            sqlParams(2).Value = If(freightGst.HasValue, CObj(freightGst.Value), DBNull.Value)

            sqlParams(3) = New SqlParameter()
            sqlParams(3).ParameterName = "@freight"
            sqlParams(3).SqlDbType = SqlDbType.Decimal
            sqlParams(3).Precision = 18
            sqlParams(3).Scale = 2
            sqlParams(3).Direction = Data.ParameterDirection.Input
            sqlParams(3).Value = freightCost

            sqlParams(4) = New SqlParameter()
            sqlParams(4).ParameterName = "@created_user"
            sqlParams(4).SqlDbType = SqlDbType.VarChar
            sqlParams(4).Size = 50
            sqlParams(4).Direction = Data.ParameterDirection.Input
            sqlParams(4).Value = user_id

            sqlParams(5) = New SqlParameter()
            sqlParams(5).ParameterName = "@dtls"
            sqlParams(5).SqlDbType = SqlDbType.Structured
            sqlParams(5).TypeName = "dbo.tbl_raw_mtrl_po_dtls"
            sqlParams(5).Direction = Data.ParameterDirection.Input
            sqlParams(5).Value = tbl

            sqlParams(6) = New SqlParameter()
            sqlParams(6).ParameterName = "@ref_po_no"
            sqlParams(6).SqlDbType = SqlDbType.VarChar
            sqlParams(6).Size = 20
            sqlParams(6).Direction = Data.ParameterDirection.Input
            sqlParams(6).Value = If(String.IsNullOrWhiteSpace(refPoNo), CObj(DBNull.Value), refPoNo.Trim())

            Dim poNoParam As New SqlParameter()
            poNoParam.ParameterName = "@rmph_po_no"
            poNoParam.SqlDbType = SqlDbType.VarChar
            poNoParam.Size = 10
            poNoParam.Direction = Data.ParameterDirection.Output

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[raw_mtrl_po_insert]"
            sqlCmd.Parameters.AddRange(sqlParams)
            sqlCmd.Parameters.Add(poNoParam)
            sqlCmd.ExecuteNonQuery()

            poNo = Convert.ToString(poNoParam.Value).Trim()

            If poNo <> "" Then
                sqlTrans.Commit()
            Else
                sqlTrans.Rollback()
            End If
        Catch ex As SqlException
            If (sqlTrans IsNot Nothing) Then
                sqlTrans.Rollback()
            End If
            Throw
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try
        Return poNo
    End Function

    Public Function GetRawMaterialPoList(ByVal userId As String, ByVal vendorCode As String) As DataSet
        Dim sqlParams(1) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@user_id"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = ParameterDirection.Input
        sqlParams(0).Value = userId

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@vendor_code"
        sqlParams(1).DbType = DbType.String
        sqlParams(1).Direction = ParameterDirection.Input
        sqlParams(1).Value = If(String.IsNullOrWhiteSpace(vendorCode), CObj(DBNull.Value), vendorCode.Trim())

        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[raw_mtrl_po_list]", CommandType.StoredProcedure, sqlParams)
    End Function

    Public Function GetRawMaterialPoDocument(ByVal poNo As String) As DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@po_no"
        sqlParams(0).SqlDbType = SqlDbType.VarChar
        sqlParams(0).Size = 10
        sqlParams(0).Direction = ParameterDirection.Input
        sqlParams(0).Value = poNo

        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[raw_mtrl_po_doc_get]", CommandType.StoredProcedure, sqlParams)
    End Function

    Public Function UpdatePoDocPath(ByVal docPath As String, ByVal docName As String, ByVal poNo As String) As Integer
        Dim sqlConn As SqlConnection = Nothing
        Dim sqlTrans As SqlTransaction = Nothing
        Dim rowAffected As Integer
        sqlConn = DBFactory.GetHelper.OpenConnection
        sqlTrans = sqlConn.BeginTransaction

        Dim sqlParams(2) As SqlParameter
        Try
            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@doc_path"
            sqlParams(0).SqlDbType = SqlDbType.VarChar
            sqlParams(0).Size = 50
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = docPath

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@doc_name"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Size = -1
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = docName

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@po_no"
            sqlParams(2).SqlDbType = SqlDbType.VarChar
            sqlParams(2).Size = 10
            sqlParams(2).Direction = Data.ParameterDirection.Input
            sqlParams(2).Value = poNo

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[po_update_doc_path]"
            sqlCmd.Parameters.AddRange(sqlParams)
            rowAffected = sqlCmd.ExecuteNonQuery()

            If rowAffected > 0 Then
                sqlTrans.Commit()
            Else
                sqlTrans.Rollback()
            End If
        Catch ex As SqlException
            If (sqlTrans IsNot Nothing) Then
                sqlTrans.Rollback()
            End If
            Throw
        Finally
            If (sqlConn IsNot Nothing) Then
                sqlConn.Close()
            End If
        End Try
        Return poNo
    End Function

#End Region

#Region "Brand Product Linking"
    Public Function GetBrandProductLinkBrands() As DataSet
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_brand_product_linking_brand_list]", CommandType.StoredProcedure)
    End Function

    Public Function GetBrandProductLinkProducts() As DataSet
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_brand_product_linking_product_list]", CommandType.StoredProcedure)
    End Function

    Public Function InsertBrandProductLinks(ByVal userId As String, ByVal tbl As DataTable) As DataSet
        Dim sqlConn As SqlConnection = Nothing
        Dim sqlTrans As SqlTransaction = Nothing
        Dim ds As New DataSet()

        sqlConn = DBFactory.GetHelper.OpenConnection()
        sqlTrans = sqlConn.BeginTransaction()

        Dim sqlParams(1) As SqlParameter

        Try
            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@user_id"
            sqlParams(0).SqlDbType = SqlDbType.VarChar
            sqlParams(0).Size = 20
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = If(String.IsNullOrWhiteSpace(userId), CObj(DBNull.Value), userId.Trim())

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@tbl"
            sqlParams(1).SqlDbType = SqlDbType.Structured
            sqlParams(1).TypeName = "dbo.tbl_opc_brand_product_linking"
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = tbl

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_brand_product_linking_insert]"
            sqlCmd.Parameters.AddRange(sqlParams)

            Dim adapter As New SqlDataAdapter(sqlCmd)
            adapter.Fill(ds)

            sqlTrans.Commit()

        Catch ex As SqlException
            If sqlTrans IsNot Nothing Then
                sqlTrans.Rollback()
            End If
            Throw

        Finally
            If sqlConn IsNot Nothing Then
                sqlConn.Close()
            End If
        End Try

        Return ds
    End Function

    Public Function GetBrandProductLinkList(Optional ByVal brandId As String = "") As DataSet
        Dim sqlParams(0) As SqlParameter
        Dim parsedBrandId As Integer

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@brand_id"
        sqlParams(0).SqlDbType = SqlDbType.Int
        sqlParams(0).Direction = Data.ParameterDirection.Input
        If Integer.TryParse(Convert.ToString(brandId).Trim(), parsedBrandId) AndAlso parsedBrandId > 0 Then
            sqlParams(0).Value = parsedBrandId
        Else
            sqlParams(0).Value = DBNull.Value
        End If

        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_brand_product_linking_list]", CommandType.StoredProcedure, sqlParams)
    End Function

    Public Function GetBrandProductList() As DataSet
        Dim DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_brand_product_list]", CommandType.StoredProcedure)
        Return DS
    End Function

    Public Function GetBrandProductLinksByBrand(ByVal brandId As Integer) As DataSet
        Dim sqlParams(0) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@brand_id"
        sqlParams(0).SqlDbType = SqlDbType.Int
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = brandId

        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_brand_product_linking_get]", CommandType.StoredProcedure, sqlParams)
    End Function

    Public Function UpdateBrandProductLinks(ByVal brandId As Integer, ByVal userId As String, ByVal tbl As DataTable) As DataSet
        Dim sqlConn As SqlConnection = Nothing
        Dim sqlTrans As SqlTransaction = Nothing
        Dim ds As New DataSet()

        sqlConn = DBFactory.GetHelper.OpenConnection()
        sqlTrans = sqlConn.BeginTransaction()

        Dim sqlParams(2) As SqlParameter

        Try
            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@brand_id"
            sqlParams(0).SqlDbType = SqlDbType.Int
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = brandId

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@user_id"
            sqlParams(1).SqlDbType = SqlDbType.VarChar
            sqlParams(1).Size = 20
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = If(String.IsNullOrWhiteSpace(userId), CObj(DBNull.Value), userId.Trim())

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@tbl"
            sqlParams(2).SqlDbType = SqlDbType.Structured
            sqlParams(2).TypeName = "dbo.tbl_opc_brand_product_linking"
            sqlParams(2).Direction = Data.ParameterDirection.Input
            sqlParams(2).Value = tbl

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_brand_product_linking_update]"
            sqlCmd.Parameters.AddRange(sqlParams)

            Dim adapter As New SqlDataAdapter(sqlCmd)
            adapter.Fill(ds)

            sqlTrans.Commit()

        Catch ex As SqlException
            If sqlTrans IsNot Nothing Then
                sqlTrans.Rollback()
            End If
            Throw

        Finally
            If sqlConn IsNot Nothing Then
                sqlConn.Close()
            End If
        End Try

        Return ds
    End Function
#End Region

#Region "Vendor Factory Linking"
    Public Function GetVendorFactoryLookup() As DataSet
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_factory_lookup]", CommandType.StoredProcedure)
    End Function

    Public Function GetVendorFactoryLinks(ByVal vendorCode As String) As DataSet
        Dim DS As System.Data.DataSet
        Dim sqlParams(1) As SqlParameter

        sqlParams(0) = New SqlParameter()
        sqlParams(0).ParameterName = "@vendor_code"
        sqlParams(0).DbType = DbType.String
        sqlParams(0).Direction = Data.ParameterDirection.Input
        sqlParams(0).Value = If(String.IsNullOrWhiteSpace(vendorCode), CObj(DBNull.Value), vendorCode.Trim())

        sqlParams(1) = New SqlParameter()
        sqlParams(1).ParameterName = "@active_only"
        sqlParams(1).DbType = DbType.String
        sqlParams(1).Direction = Data.ParameterDirection.Input
        sqlParams(1).Value = "Y"

        DS = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_vendor_factory_link_get]", CommandType.StoredProcedure, sqlParams)
        Return DS
    End Function

    Public Function SaveVendorFactoryLinks(ByVal vendorCode As String, ByVal tbl As DataTable, ByVal userId As String) As DataSet
        Dim sqlConn As SqlConnection = Nothing
        Dim sqlTrans As SqlTransaction = Nothing
        Dim ds As New DataSet()

        sqlConn = DBFactory.GetHelper.OpenConnection()
        sqlTrans = sqlConn.BeginTransaction()

        Dim sqlParams(2) As SqlParameter

        Try
            sqlParams(0) = New SqlParameter()
            sqlParams(0).ParameterName = "@vendor_code"
            sqlParams(0).SqlDbType = SqlDbType.VarChar
            sqlParams(0).Size = 50
            sqlParams(0).Direction = Data.ParameterDirection.Input
            sqlParams(0).Value = If(String.IsNullOrWhiteSpace(vendorCode), CObj(DBNull.Value), vendorCode.Trim())

            sqlParams(1) = New SqlParameter()
            sqlParams(1).ParameterName = "@links"
            sqlParams(1).SqlDbType = SqlDbType.Structured
            sqlParams(1).TypeName = "dbo.tbl_opc_vendor_factory_link"
            sqlParams(1).Direction = Data.ParameterDirection.Input
            sqlParams(1).Value = tbl

            sqlParams(2) = New SqlParameter()
            sqlParams(2).ParameterName = "@user_id"
            sqlParams(2).SqlDbType = SqlDbType.VarChar
            sqlParams(2).Size = 50
            sqlParams(2).Direction = Data.ParameterDirection.Input
            sqlParams(2).Value = If(String.IsNullOrWhiteSpace(userId), CObj(DBNull.Value), userId.Trim())

            Dim sqlCmd As New SqlCommand()
            sqlCmd.Connection = sqlConn
            sqlCmd.Transaction = sqlTrans
            sqlCmd.CommandType = CommandType.StoredProcedure
            sqlCmd.CommandText = "[dbo].[opc_vendor_factory_link_save]"
            sqlCmd.Parameters.AddRange(sqlParams)

            Dim adapter As New SqlDataAdapter(sqlCmd)
            adapter.Fill(ds)

            sqlTrans.Commit()

        Catch ex As SqlException
            If sqlTrans IsNot Nothing Then
                sqlTrans.Rollback()
            End If
            Throw

        Finally
            If sqlConn IsNot Nothing Then
                sqlConn.Close()
            End If
        End Try

        Return ds
    End Function
#End Region

#Region "Cancelled by Vendor (Vendor Payment Dashboard)"
    'Modified-by MUKESH BHAGAT on 11-09-2026 : "Cancelled by Vendor" on the Dispatch List.
    'The flag lives on despatch_hdr (desph_vendor_cancel_yn); the attached credit-note /
    'supporting PDFs live in dbo.vpr_vendor_cancellation_doc. One call per uploaded file.

    Public Function InsertVendorCancellationDoc(ByVal releaseId As Integer, ByVal unitCode As String, ByVal depotCode As String,
                                                ByVal invoiceNo As String, ByVal invoiceDate As Object, ByVal invoiceValue As Object,
                                                ByVal remarks As String, ByVal docType As String,
                                                ByVal fileName As String, ByVal orgFileName As String, ByVal docPath As String,
                                                ByVal userId As String) As DataSet
        Dim sqlParams(11) As SqlParameter

        sqlParams(0) = New SqlParameter("@release_id", SqlDbType.Int) With {.Value = releaseId}
        sqlParams(1) = New SqlParameter("@unit_code", SqlDbType.VarChar, 50) With {.Value = unitCode}
        sqlParams(2) = New SqlParameter("@depot_code", SqlDbType.VarChar, 10) With {.Value = If(String.IsNullOrEmpty(depotCode), DBNull.Value, CObj(depotCode))}
        sqlParams(3) = New SqlParameter("@invoice_no", SqlDbType.VarChar, 100) With {.Value = If(String.IsNullOrEmpty(invoiceNo), DBNull.Value, CObj(invoiceNo))}
        sqlParams(4) = New SqlParameter("@invoice_date", SqlDbType.DateTime) With {.Value = If(invoiceDate Is Nothing, DBNull.Value, invoiceDate)}
        sqlParams(5) = New SqlParameter("@invoice_value", SqlDbType.Decimal) With {.Precision = 18, .Scale = 2, .Value = If(invoiceValue Is Nothing, DBNull.Value, invoiceValue)}
        sqlParams(6) = New SqlParameter("@remarks", SqlDbType.VarChar, 500) With {.Value = If(String.IsNullOrEmpty(remarks), DBNull.Value, CObj(remarks))}
        sqlParams(7) = New SqlParameter("@doc_type", SqlDbType.VarChar, 50) With {.Value = docType}
        sqlParams(8) = New SqlParameter("@doc_file_name", SqlDbType.VarChar, 200) With {.Value = fileName}
        sqlParams(9) = New SqlParameter("@doc_org_filename", SqlDbType.VarChar, 200) With {.Value = orgFileName}
        sqlParams(10) = New SqlParameter("@doc_path", SqlDbType.VarChar, 500) With {.Value = docPath}
        sqlParams(11) = New SqlParameter("@user_id", SqlDbType.VarChar, 50) With {.Value = userId}

        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[vpr_vendor_cancellation_insert]", CommandType.StoredProcedure, sqlParams)
    End Function

    Public Function GetVendorCancellationDocs(ByVal releaseId As Integer, ByVal unitCode As String) As DataSet
        Dim sqlParams(1) As SqlParameter
        sqlParams(0) = New SqlParameter("@release_id", SqlDbType.Int) With {.Value = releaseId}
        sqlParams(1) = New SqlParameter("@unit_code", SqlDbType.VarChar, 50) With {.Value = unitCode}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[vpr_vendor_cancellation_get]", CommandType.StoredProcedure, sqlParams)
    End Function

    Public Function DeactivateVendorCancellation(ByVal releaseId As Integer, ByVal unitCode As String, ByVal userId As String) As DataSet
        Dim sqlParams(2) As SqlParameter
        sqlParams(0) = New SqlParameter("@release_id", SqlDbType.Int) With {.Value = releaseId}
        sqlParams(1) = New SqlParameter("@unit_code", SqlDbType.VarChar, 50) With {.Value = unitCode}
        sqlParams(2) = New SqlParameter("@user_id", SqlDbType.VarChar, 50) With {.Value = userId}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[vpr_vendor_cancellation_deactivate]", CommandType.StoredProcedure, sqlParams)
    End Function
#End Region

#Region "GRN upload (HO)"
    'Added by MUKESH BHAGAT on 04-11-2026 : HO uploads GRN No / GRN Date (Excel) for despatch releases that have no GRN number yet.
    'Table: vendor_despatch_release_dtls (vdr_grn_no / vdr_grn_date); every change is logged in vendor_grn_upload_log.

    ''' <summary>[grn_upload_pending_list] rows with no GRN number - the Excel template data. Empty filter = all.</summary>
    Public Function GetGrnUploadPendingList(ByVal depotCode As String, ByVal vendorCode As String, ByVal fromDate As Object, ByVal toDate As Object) As DataSet
        Dim p(3) As SqlParameter
        p(0) = New SqlParameter("@depot_code", SqlDbType.VarChar, 10) With {.Value = If(String.IsNullOrWhiteSpace(depotCode), DBNull.Value, CObj(depotCode.Trim()))}
        p(1) = New SqlParameter("@vendor_code", SqlDbType.VarChar, 50) With {.Value = If(String.IsNullOrWhiteSpace(vendorCode), DBNull.Value, CObj(vendorCode.Trim()))}
        p(2) = New SqlParameter("@from_date", SqlDbType.Date) With {.Value = If(fromDate, DBNull.Value)}
        p(3) = New SqlParameter("@to_date", SqlDbType.Date) With {.Value = If(toDate, DBNull.Value)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[grn_upload_pending_list]", CommandType.StoredProcedure, p)
    End Function

    Public Shared Function NewGrnUploadLineTable() As DataTable
        Dim t As New DataTable()
        t.Columns.Add("row_no", GetType(Integer))
        t.Columns.Add("vdr_id", GetType(Long))
        t.Columns.Add("grn_no", GetType(String))
        t.Columns.Add("grn_date", GetType(DateTime))
        Return t
    End Function

    ''' <summary>[grn_upload_apply] apply = False only checks; True checks and saves in one transaction (nothing is saved if any line is rejected).
    ''' Table 0 = summary (total_rows, ok_rows, rejected_rows, applied, batch_id), table 1 = one row per line with its result.</summary>
    Public Function ApplyGrnUpload(ByVal lines As DataTable, ByVal userId As String, ByVal fileName As String, ByVal apply As Boolean) As DataSet
        Dim ds As New DataSet()
        Dim sqlConn As SqlConnection = Nothing
        Try
            sqlConn = DBFactory.GetHelper.OpenConnection
            Dim cmd As New SqlCommand("[dbo].[grn_upload_apply]", sqlConn)
            cmd.CommandType = CommandType.StoredProcedure
            cmd.CommandTimeout = 300
            Dim pLines As SqlParameter = cmd.Parameters.Add("@lines", SqlDbType.Structured)
            pLines.TypeName = "dbo.tbl_grn_upload_line"
            pLines.Value = lines
            cmd.Parameters.Add("@user_id", SqlDbType.VarChar, 50).Value = userId
            cmd.Parameters.Add("@file_name", SqlDbType.VarChar, 260).Value = If(String.IsNullOrEmpty(fileName), DBNull.Value, CObj(fileName))
            cmd.Parameters.Add("@apply", SqlDbType.Bit).Value = apply
            Using da As New SqlDataAdapter(cmd)
                da.Fill(ds)
            End Using
        Finally
            If sqlConn IsNot Nothing Then sqlConn.Close()
        End Try
        Return ds
    End Function
#End Region
End Class
