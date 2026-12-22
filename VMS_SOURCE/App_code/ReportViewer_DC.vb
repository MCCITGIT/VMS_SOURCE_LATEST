Imports Microsoft.VisualBasic
Imports System
Imports System.Data
Imports System.Data.SqlClient
Imports System.Data.SqlTypes
Imports System.Configuration


Public Class ReportViewer_DC
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - report settings are stored per user in Session (key "RV_" + name) instead of Shared fields.
    'Outside a web request / without a session nothing is stored and Nothing (0 for Integer) is returned.
    Private Shared Function RV_Get(ByVal name As String) As Object
        Dim ctx As System.Web.HttpContext = System.Web.HttpContext.Current
        If ctx Is Nothing OrElse ctx.Session Is Nothing Then Return Nothing
        Return ctx.Session("RV_" & name)
    End Function

    Private Shared Sub RV_Set(ByVal name As String, ByVal value As Object)
        Dim ctx As System.Web.HttpContext = System.Web.HttpContext.Current
        If ctx Is Nothing OrElse ctx.Session Is Nothing Then Return
        ctx.Session("RV_" & name) = value
    End Sub

    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property GetSet_ReportCase() As String
        Get
            Return CType(RV_Get("GetSet_ReportCase"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("GetSet_ReportCase", value)
        End Set
    End Property

    Public Property ReportCase() As String
        Get
            Return GetSet_ReportCase
        End Get
        Set(ByVal value As String)
            GetSet_ReportCase = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property GetSet_ReportFileName() As String
        Get
            Return CType(RV_Get("GetSet_ReportFileName"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("GetSet_ReportFileName", value)
        End Set
    End Property
    Public Property ReportFileName() As String
        Get
            Return GetSet_ReportFileName
        End Get
        Set(ByVal value As String)
            GetSet_ReportFileName = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property GetSet_TableName() As String
        Get
            Return CType(RV_Get("GetSet_TableName"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("GetSet_TableName", value)
        End Set
    End Property

    Public Property TableName() As String
        Get
            Return GetSet_TableName
        End Get
        Set(ByVal value As String)
            GetSet_TableName = value
        End Set
    End Property

    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property GetSet_Company() As String
        Get
            Return CType(RV_Get("GetSet_Company"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("GetSet_Company", value)
        End Set
    End Property
    Public Property Company() As String
        Get
            Return GetSet_Company
        End Get
        Set(ByVal value As String)
            GetSet_Company = value
        End Set
    End Property

    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property GetSet_ReportType() As String
        Get
            Return CType(RV_Get("GetSet_ReportType"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("GetSet_ReportType", value)
        End Set
    End Property

    Public Property ReportType() As String
        Get
            Return GetSet_ReportType
        End Get
        Set(ByVal value As String)
            GetSet_ReportType = value
        End Set
    End Property

    'Shared GetSet_Active As String
    'Public Property Active() As String
    '    Get
    '        Return GetSet_Active
    '    End Get
    '    Set(ByVal value As String)
    '        GetSet_Active = value
    '    End Set
    'End Property

    'Added by Debayan Biswas on 07-11-2011 For Estimated_Data_Despatched_Status_Report
    'Start
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Estmtd_Data_Depot() As String
        Get
            Return CType(RV_Get("Estmtd_Data_Depot"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Estmtd_Data_Depot", value)
        End Set
    End Property
    Public Property EstmtdDataDepot() As String
        Get
            Return Estmtd_Data_Depot
        End Get
        Set(ByVal value As String)
            Estmtd_Data_Depot = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Estmtd_Data_Unit() As String
        Get
            Return CType(RV_Get("Estmtd_Data_Unit"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Estmtd_Data_Unit", value)
        End Set
    End Property
    Public Property EstmtdDataUnit() As String
        Get
            Return Estmtd_Data_Unit
        End Get
        Set(ByVal value As String)
            Estmtd_Data_Unit = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Estmtd_Data_SKU_Code() As String
        Get
            Return CType(RV_Get("Estmtd_Data_SKU_Code"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Estmtd_Data_SKU_Code", value)
        End Set
    End Property
    Public Property EstmtdDataSKUCode() As String
        Get
            Return Estmtd_Data_SKU_Code
        End Get
        Set(ByVal value As String)
            Estmtd_Data_SKU_Code = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Estmtd_Data_Fin_Year() As String
        Get
            Return CType(RV_Get("Estmtd_Data_Fin_Year"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Estmtd_Data_Fin_Year", value)
        End Set
    End Property
    Public Property EstmtdDataFinYear() As String
        Get
            Return Estmtd_Data_Fin_Year
        End Get
        Set(ByVal value As String)
            Estmtd_Data_Fin_Year = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Estmtd_Data_Month() As String
        Get
            Return CType(RV_Get("Estmtd_Data_Month"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Estmtd_Data_Month", value)
        End Set
    End Property
    Public Property EstmtdDataMonth() As String
        Get
            Return Estmtd_Data_Month
        End Get
        Set(ByVal value As String)
            Estmtd_Data_Month = value
        End Set
    End Property
    'End

    'Added by Debayan Biswas on 10-11-2011 For Depot_Despatch_Unitwise_Report
    'Start
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Dpt_Dsptchd_UntWise_Depot() As String
        Get
            Return CType(RV_Get("Dpt_Dsptchd_UntWise_Depot"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Dpt_Dsptchd_UntWise_Depot", value)
        End Set
    End Property
    Public Property DptDsptchdUntWiseDepot() As String
        Get
            Return Dpt_Dsptchd_UntWise_Depot
        End Get
        Set(ByVal value As String)
            Dpt_Dsptchd_UntWise_Depot = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Dpt_Dsptchd_UntWise_Unit() As String
        Get
            Return CType(RV_Get("Dpt_Dsptchd_UntWise_Unit"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Dpt_Dsptchd_UntWise_Unit", value)
        End Set
    End Property
    Public Property DptDsptchdUntWiseUnit() As String
        Get
            Return Dpt_Dsptchd_UntWise_Unit
        End Get
        Set(ByVal value As String)
            Dpt_Dsptchd_UntWise_Unit = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Dpt_Dsptchd_UntWise_Fin_Year() As String
        Get
            Return CType(RV_Get("Dpt_Dsptchd_UntWise_Fin_Year"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Dpt_Dsptchd_UntWise_Fin_Year", value)
        End Set
    End Property
    Public Property DptDsptchdUntWiseFinYear() As String
        Get
            Return Dpt_Dsptchd_UntWise_Fin_Year
        End Get
        Set(ByVal value As String)
            Dpt_Dsptchd_UntWise_Fin_Year = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Dpt_Dsptchd_UntWise_Fin_Month() As String
        Get
            Return CType(RV_Get("Dpt_Dsptchd_UntWise_Fin_Month"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Dpt_Dsptchd_UntWise_Fin_Month", value)
        End Set
    End Property
    Public Property DptDsptchdUntWiseFinMonth() As String
        Get
            Return Dpt_Dsptchd_UntWise_Fin_Month
        End Get
        Set(ByVal value As String)
            Dpt_Dsptchd_UntWise_Fin_Month = value
        End Set
    End Property
    'End

    'Added by Debayan Biswas on 10-11-2011 For StockUploadSummary_Report
    'Start
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Stck_Upld_Process_Year() As String
        Get
            Return CType(RV_Get("Stck_Upld_Process_Year"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Stck_Upld_Process_Year", value)
        End Set
    End Property
    Public Property StckUpldProcessYear() As String
        Get
            Return Stck_Upld_Process_Year
        End Get
        Set(ByVal value As String)
            Stck_Upld_Process_Year = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Stck_Upld_Process_Month() As String
        Get
            Return CType(RV_Get("Stck_Upld_Process_Month"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Stck_Upld_Process_Month", value)
        End Set
    End Property
    Public Property StckUpldProcessMonth() As String
        Get
            Return Stck_Upld_Process_Month
        End Get
        Set(ByVal value As String)
            Stck_Upld_Process_Month = value
        End Set
    End Property
    'End

    'Added by Debayan Biswas on 17-12-2011 For Despatched_Advice_Report
    'Start

    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Dsptchd_Advice_Depot() As String
        Get
            Return CType(RV_Get("Dsptchd_Advice_Depot"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Dsptchd_Advice_Depot", value)
        End Set
    End Property
    Public Property DsptchdAdviceDepot() As String
        Get
            Return Dsptchd_Advice_Depot
        End Get
        Set(ByVal value As String)
            Dsptchd_Advice_Depot = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Dsptchd_Advice_Unit() As String
        Get
            Return CType(RV_Get("Dsptchd_Advice_Unit"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Dsptchd_Advice_Unit", value)
        End Set
    End Property
    Public Property DsptchdAdviceUnit() As String
        Get
            Return Dsptchd_Advice_Unit
        End Get
        Set(ByVal value As String)
            Dsptchd_Advice_Unit = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Dsptchd_Advice_FinYear() As String
        Get
            Return CType(RV_Get("Dsptchd_Advice_FinYear"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Dsptchd_Advice_FinYear", value)
        End Set
    End Property
    Public Property DsptchdAdviceFinYear() As String
        Get
            Return Dsptchd_Advice_FinYear
        End Get
        Set(ByVal value As String)
            Dsptchd_Advice_FinYear = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Dsptchd_Advice_ChlnNo() As Integer
        Get
            Return CType(RV_Get("Dsptchd_Advice_ChlnNo"), Integer)
        End Get
        Set(ByVal value As Integer)
            RV_Set("Dsptchd_Advice_ChlnNo", value)
        End Set
    End Property
    Public Property DsptchdAdviceChlnNo() As Integer
        Get
            Return Dsptchd_Advice_ChlnNo
        End Get
        Set(ByVal value As Integer)
            Dsptchd_Advice_ChlnNo = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Dsptchd_ID() As String
        Get
            Return CType(RV_Get("Dsptchd_ID"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Dsptchd_ID", value)
        End Set
    End Property
    Public Property DsptchId() As String
        Get
            Return Dsptchd_ID
        End Get
        Set(ByVal value As String)
            Dsptchd_ID = value
        End Set
    End Property

    'End

    'created by deeepak for MonthlyUnitDespatch
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property GetSet_Active() As String
        Get
            Return CType(RV_Get("GetSet_Active"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("GetSet_Active", value)
        End Set
    End Property

    Public Property Active() As String
        Get
            Return GetSet_Active
        End Get
        Set(ByVal value As String)
            GetSet_Active = value
        End Set
    End Property

    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property GetSET_Region() As String
        Get
            Return CType(RV_Get("GetSET_Region"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("GetSET_Region", value)
        End Set
    End Property

    Public Property Region() As String
        Get
            Return GetSET_Region
        End Get
        Set(ByVal value As String)
            GetSET_Region = value
        End Set
    End Property

    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property GetSET_Depot() As String
        Get
            Return CType(RV_Get("GetSET_Depot"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("GetSET_Depot", value)
        End Set
    End Property

    Public Property Depot() As String
        Get
            Return GetSET_Depot
        End Get
        Set(ByVal value As String)
            GetSET_Depot = value
        End Set
    End Property

    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property GetSET_Unit() As String
        Get
            Return CType(RV_Get("GetSET_Unit"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("GetSET_Unit", value)
        End Set
    End Property
    Public Property Unit() As String
        Get
            Return GetSET_Unit
        End Get
        Set(ByVal value As String)
            GetSET_Unit = value
        End Set
    End Property

    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property GetSET_ProcessYr() As String
        Get
            Return CType(RV_Get("GetSET_ProcessYr"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("GetSET_ProcessYr", value)
        End Set
    End Property
    Public Property ProcessYr() As String
        Get
            Return GetSET_ProcessYr
        End Get
        Set(ByVal value As String)
            GetSET_ProcessYr = value
        End Set
    End Property

    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property GetSET_ProcessMnth() As String
        Get
            Return CType(RV_Get("GetSET_ProcessMnth"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("GetSET_ProcessMnth", value)
        End Set
    End Property
    Public Property ProcessMnth() As String
        Get
            Return GetSET_ProcessMnth
        End Get
        Set(ByVal value As String)
            GetSET_ProcessMnth = value
        End Set
    End Property

    'Added by Debayan Biswas on 21-12-2011 For Unitwise_SKU_Despatched_Report
    'Start
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Unitwise_SKU_Dsptch_Unit() As String
        Get
            Return CType(RV_Get("Unitwise_SKU_Dsptch_Unit"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Unitwise_SKU_Dsptch_Unit", value)
        End Set
    End Property
    Public Property UnitwiseSKUDsptch_Unit() As String
        Get
            Return Unitwise_SKU_Dsptch_Unit
        End Get
        Set(ByVal value As String)
            Unitwise_SKU_Dsptch_Unit = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Unitwise_SKU_Dsptch_FinYear() As String
        Get
            Return CType(RV_Get("Unitwise_SKU_Dsptch_FinYear"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Unitwise_SKU_Dsptch_FinYear", value)
        End Set
    End Property
    Public Property UnitwiseSKUDsptch_FinYear() As String
        Get
            Return Unitwise_SKU_Dsptch_FinYear
        End Get
        Set(ByVal value As String)
            Unitwise_SKU_Dsptch_FinYear = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Unitwise_SKU_Dsptch_Month() As String
        Get
            Return CType(RV_Get("Unitwise_SKU_Dsptch_Month"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Unitwise_SKU_Dsptch_Month", value)
        End Set
    End Property
    Public Property UnitwiseSKUDsptch_Month() As String
        Get
            Return Unitwise_SKU_Dsptch_Month
        End Get
        Set(ByVal value As String)
            Unitwise_SKU_Dsptch_Month = value
        End Set
    End Property
    'End

    'Added by Debayan Biswas on 15-11-2011 For Monthly_Depot_Indent_List_Report
    'Start
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Mnthly_Dpt_Indnt_Lst_Rpt_Region() As String
        Get
            Return CType(RV_Get("Mnthly_Dpt_Indnt_Lst_Rpt_Region"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Mnthly_Dpt_Indnt_Lst_Rpt_Region", value)
        End Set
    End Property
    Public Property MnthlyDptIndntLstRptRegion() As String
        Get
            Return Mnthly_Dpt_Indnt_Lst_Rpt_Region
        End Get
        Set(ByVal value As String)
            Mnthly_Dpt_Indnt_Lst_Rpt_Region = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Mnthly_Dpt_Indnt_Lst_Rpt_Depot() As String
        Get
            Return CType(RV_Get("Mnthly_Dpt_Indnt_Lst_Rpt_Depot"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Mnthly_Dpt_Indnt_Lst_Rpt_Depot", value)
        End Set
    End Property
    Public Property MnthlyDptIndntLstRptDepot() As String
        Get
            Return Mnthly_Dpt_Indnt_Lst_Rpt_Depot
        End Get
        Set(ByVal value As String)
            Mnthly_Dpt_Indnt_Lst_Rpt_Depot = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Mnthly_Dpt_Indnt_Lst_Rpt_FinYear() As String
        Get
            Return CType(RV_Get("Mnthly_Dpt_Indnt_Lst_Rpt_FinYear"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Mnthly_Dpt_Indnt_Lst_Rpt_FinYear", value)
        End Set
    End Property
    Public Property MnthlyDptIndntLstRptFinYear() As String
        Get
            Return Mnthly_Dpt_Indnt_Lst_Rpt_FinYear
        End Get
        Set(ByVal value As String)
            Mnthly_Dpt_Indnt_Lst_Rpt_FinYear = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property Mnthly_Dpt_Indnt_Lst_Rpt_Month() As String
        Get
            Return CType(RV_Get("Mnthly_Dpt_Indnt_Lst_Rpt_Month"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("Mnthly_Dpt_Indnt_Lst_Rpt_Month", value)
        End Set
    End Property
    Public Property MnthlyDptIndntLstRptMonth() As String
        Get
            Return Mnthly_Dpt_Indnt_Lst_Rpt_Month
        End Get
        Set(ByVal value As String)
            Mnthly_Dpt_Indnt_Lst_Rpt_Month = value
        End Set
    End Property
    'End

    'Added by Debayan Biswas on 07-01-2012 For User_Profile_List_Report
    'Start
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property _up_Company() As String
        Get
            Return CType(RV_Get("_up_Company"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("_up_Company", value)
        End Set
    End Property
    Public Property up_Company() As String
        Get
            Return _up_Company
        End Get
        Set(ByVal value As String)
            _up_Company = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property _up_Region() As String
        Get
            Return CType(RV_Get("_up_Region"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("_up_Region", value)
        End Set
    End Property
    Public Property up_Region() As String
        Get
            Return _up_Region
        End Get
        Set(ByVal value As String)
            _up_Region = value
        End Set
    End Property
    'Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT M2 - was an application-wide Shared field (one user saw another user's last report); now kept in the current user's Session
    Private Shared Property _up_Depot() As String
        Get
            Return CType(RV_Get("_up_Depot"), String)
        End Get
        Set(ByVal value As String)
            RV_Set("_up_Depot", value)
        End Set
    End Property
    Public Property up_Depot() As String
        Get
            Return _up_Depot
        End Get
        Set(ByVal value As String)
            _up_Depot = value
        End Set
    End Property
    'End

End Class


