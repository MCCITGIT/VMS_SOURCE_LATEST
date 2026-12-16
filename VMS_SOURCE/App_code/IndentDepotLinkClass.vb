Imports System.Data
Imports System.Data.SqlClient
Imports VMS.DataAccess

' Author: MUKESH BHAGAT  Created: 10-12-2026
' Data access for IndentDepotLinking.aspx - one Pando indent offered to several depots (table indent_depot_link).
Public Class IndentDepotLinkClass

    Public Function GetUnits() As DataSet
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[indent_depot_link_units]", CommandType.StoredProcedure)
    End Function

    ''' <summary>All indents of the vendor for the dropdown: indent_id, indent_text.</summary>
    Public Function GetIndents(ByVal unitCode As String) As DataSet
        Dim p(0) As SqlParameter
        p(0) = New SqlParameter("@unit", SqlDbType.VarChar, 10) With {.Value = unitCode}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[indent_depot_link_indents]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>indentId empty = every indent in the date range (newest 500).</summary>
    Public Function GetList(ByVal unitCode As String, ByVal indentId As String, ByVal dateFrom As Date?, ByVal dateTo As Date?) As DataSet
        Dim p(3) As SqlParameter
        p(0) = New SqlParameter("@unit", SqlDbType.VarChar, 10) With {.Value = unitCode}
        p(1) = New SqlParameter("@indent_id", SqlDbType.NVarChar, 100) With {.Value = If(String.IsNullOrEmpty(indentId), CObj(DBNull.Value), indentId)}
        p(2) = New SqlParameter("@date_from", SqlDbType.Date) With {.Value = If(dateFrom.HasValue, CObj(dateFrom.Value), DBNull.Value)}
        p(3) = New SqlParameter("@date_to", SqlDbType.Date) With {.Value = If(dateTo.HasValue, CObj(dateTo.Value), DBNull.Value)}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[indent_depot_link_list]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>Table 0 = the indent (no row when it is not this unit's), table 1 = its depots.</summary>
    Public Function GetDetail(ByVal unitCode As String, ByVal indentId As String) As DataSet
        Dim p(1) As SqlParameter
        p(0) = New SqlParameter("@unit", SqlDbType.VarChar, 10) With {.Value = unitCode}
        p(1) = New SqlParameter("@indent_id", SqlDbType.NVarChar, 100) With {.Value = indentId}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[indent_depot_link_detail]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>side = HO or VENDOR. One row: added, removed, kept_used, kept_other, error_text.</summary>
    Public Function Save(ByVal unitCode As String, ByVal indentId As String, ByVal addCsv As String, ByVal removeCsv As String,
                         ByVal side As String, ByVal userId As String) As DataSet
        Dim p(5) As SqlParameter
        p(0) = New SqlParameter("@unit", SqlDbType.VarChar, 10) With {.Value = unitCode}
        p(1) = New SqlParameter("@indent_id", SqlDbType.NVarChar, 100) With {.Value = indentId}
        p(2) = New SqlParameter("@add", SqlDbType.VarChar, -1) With {.Value = addCsv}
        p(3) = New SqlParameter("@remove", SqlDbType.VarChar, -1) With {.Value = removeCsv}
        p(4) = New SqlParameter("@side", SqlDbType.VarChar, 10) With {.Value = side}
        p(5) = New SqlParameter("@user_id", SqlDbType.VarChar, 50) With {.Value = userId}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[indent_depot_link_save]", CommandType.StoredProcedure, p)
    End Function
End Class
