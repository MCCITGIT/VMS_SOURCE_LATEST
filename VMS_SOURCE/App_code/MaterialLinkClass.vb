Imports System.Data
Imports System.Data.SqlClient
Imports System.Security.Cryptography
Imports System.Text
Imports VMS.DataAccess

''' <summary>Author: MUKESH BHAGAT, 07-12-2026. The no-login link of the Material Dept rate comparison (Material_Review_Link.aspx).
''' The token goes only into the mail; the database keeps its SHA-256 hash.</summary>
Public Class MaterialLinkClass

    Private Shared Function Hash(ByVal token As String) As Byte()
        Using sha As SHA256 = SHA256.Create()
            Return sha.ComputeHash(Encoding.UTF8.GetBytes(token))
        End Using
    End Function

    Private Shared Function HashParam(ByVal token As String) As SqlParameter
        Return New SqlParameter("@token_hash", SqlDbType.VarBinary, 32) With {.Value = Hash(token)}
    End Function

    ''' <summary>New link for this revision (any earlier unused one stops working). Returns the token.</summary>
    Public Shared Function Create(ByVal sfId As Integer, ByVal toUserId As String, ByVal createdBy As String) As String
        Dim bytes(31) As Byte
        Using rng As New RNGCryptoServiceProvider()
            rng.GetBytes(bytes)
        End Using
        Dim token As String = Convert.ToBase64String(bytes).TrimEnd("="c).Replace("+"c, "-"c).Replace("/"c, "_"c)
        DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_material_link_create]", CommandType.StoredProcedure,
            New SqlParameter() {New SqlParameter("@sf_id", SqlDbType.Int) With {.Value = sfId}, HashParam(token),
                                New SqlParameter("@to_user_id", SqlDbType.VarChar, 50) With {.Value = toUserId},
                                New SqlParameter("@created_by", SqlDbType.VarChar, 50) With {.Value = createdBy}})
        Return token
    End Function

    ''' <summary>The link's row (sf_id, to_user_id, expires_on, link_id) or Nothing when it cannot be used. claim = use it up.</summary>
    Public Shared Function Find(ByVal token As String, Optional ByVal claim As Boolean = False, Optional ByVal usedFrom As String = "") As DataRow
        If String.IsNullOrEmpty(token) OrElse token.Length > 100 Then Return Nothing
        Dim ds As DataSet = DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_material_link_use]", CommandType.StoredProcedure,
            New SqlParameter() {HashParam(token), New SqlParameter("@claim", SqlDbType.Bit) With {.Value = claim},
                                New SqlParameter("@used_from", SqlDbType.VarChar, 60) With {.Value = usedFrom}})
        If ds Is Nothing OrElse ds.Tables.Count = 0 OrElse ds.Tables(0).Rows.Count = 0 Then Return Nothing
        Return ds.Tables(0).Rows(0)
    End Function

    Public Shared Sub Release(ByVal linkId As Integer)
        DBFactory.GetHelper().ExecuteDataSet("[dbo].[opc_sku_formulation_material_link_release]", CommandType.StoredProcedure,
            New SqlParameter() {New SqlParameter("@link_id", SqlDbType.Int) With {.Value = linkId}})
    End Sub
End Class
