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
        ' Modified-by MUKESH BHAGAT 16-12-2026: _vr1 also returns the allowed and used count of each depot
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[indent_depot_link_detail_vr1]", CommandType.StoredProcedure, p)
    End Function

    ' Author: MUKESH BHAGAT  Created: 16-12-2026
    ''' <summary>limitCsv = "depot:times,..." for the changed values only. One row: changed, below_used, kept_ho, error_text.</summary>
    Public Function SaveLimits(ByVal unitCode As String, ByVal indentId As String, ByVal limitCsv As String,
                               ByVal side As String, ByVal userId As String) As DataSet
        Dim p(4) As SqlParameter
        p(0) = New SqlParameter("@unit", SqlDbType.VarChar, 10) With {.Value = unitCode}
        p(1) = New SqlParameter("@indent_id", SqlDbType.NVarChar, 100) With {.Value = indentId}
        p(2) = New SqlParameter("@limits", SqlDbType.VarChar, -1) With {.Value = limitCsv}
        p(3) = New SqlParameter("@side", SqlDbType.VarChar, 10) With {.Value = side}
        p(4) = New SqlParameter("@user_id", SqlDbType.VarChar, 50) With {.Value = userId}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[indent_depot_limit_save_vr2]", CommandType.StoredProcedure, p)
    End Function

    ' Author: MUKESH BHAGAT  Created: 17-12-2026
    ' Modified-by MUKESH BHAGAT 17-12-2026: Times allowed of every depot of the vendor, shown beside the depots in the indent list.
    Public Function GetLimits(ByVal unitCode As String) As DataSet
        Dim p(0) As SqlParameter
        p(0) = New SqlParameter("@unit", SqlDbType.VarChar, 10) With {.Value = unitCode}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[indent_depot_limit_list_vr1]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>Indents of the vendor disabled by the 24-hour scheduler: indent_id, first_challan_at, challan_count, disabled_at.</summary>
    Public Function GetDisabled(ByVal unitCode As String) As DataSet
        Dim p(0) As SqlParameter
        p(0) = New SqlParameter("@unit", SqlDbType.VarChar, 10) With {.Value = unitCode}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[indent_auto_disable_list]", CommandType.StoredProcedure, p)
    End Function

    ' Modified-by MUKESH BHAGAT 17-12-2026: the _vr1 save procedures refuse to change an indent once a challan was made with it.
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
        ' Modified-by MUKESH BHAGAT 21-12-2026: _vr2 = _vr1 + "HO opened this indent for editing" (X01)
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[indent_depot_link_save_vr2]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>Indents HO opened for editing after a challan: indent_id, unlocked_by, unlocked_on, reason.</summary>
    Public Function GetUnlocked(ByVal unitCode As String) As DataSet
        Dim p(0) As SqlParameter
        p(0) = New SqlParameter("@unit", SqlDbType.VarChar, 10) With {.Value = unitCode}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[indent_depot_unlock_list_vr1]", CommandType.StoredProcedure, p)
    End Function

    ''' <summary>openYN = "Y" opens the indent for editing, "N" locks it again. One row: status (1 ok), message.</summary>
    Public Function SetUnlock(ByVal unitCode As String, ByVal indentId As String, ByVal openYN As String, ByVal reason As String, ByVal userId As String) As DataSet
        Dim p(4) As SqlParameter
        p(0) = New SqlParameter("@unit", SqlDbType.VarChar, 10) With {.Value = unitCode}
        p(1) = New SqlParameter("@indent_id", SqlDbType.NVarChar, 100) With {.Value = indentId}
        p(2) = New SqlParameter("@open", SqlDbType.Char, 1) With {.Value = openYN}
        p(3) = New SqlParameter("@reason", SqlDbType.NVarChar, 300) With {.Value = If(reason, "")}
        p(4) = New SqlParameter("@user_id", SqlDbType.VarChar, 50) With {.Value = userId}
        Return DBFactory.GetHelper().ExecuteDataSet("[dbo].[indent_depot_unlock_set_vr1]", CommandType.StoredProcedure, p)
    End Function
End Class
