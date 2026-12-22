' Author       : MUKESH BHAGAT
' Created on   : 21-12-2026
' Purpose      : VAPT point 3 - login lockout. 5 straight wrong passwords lock that user id on that IP for 5 minutes.
'                The lock is kept in the server cache (not the DB, not only the browser), so every browser and
'                private window from the same IP sees the same lock. A correct login clears it.
Imports System.Web
Imports System.Web.Caching

Public NotInheritable Class LoginLockout
    Public Const MaxFailures As Integer = 5
    Public Const LockMinutes As Integer = 5   ' Modified-by MUKESH BHAGAT on 22-12-2026 : was 15; VAPT tracker asks for 5 minutes
    Public Const LockCookieName As String = "VMS_LOGIN_LOCK"

    Private Class LockState
        Public Failures As Integer
        Public LockedUntil As DateTime = DateTime.MinValue
    End Class

    Private Shared ReadOnly Gate As New Object()

    Private Sub New()
    End Sub

    Private Shared Function CacheKey(ByVal userId As String, ByVal ip As String) As String
        Return "VMS_LOGIN_LOCK|" & If(userId, "").Trim().ToUpperInvariant() & "|" & If(ip, "")
    End Function

    Public Shared Function ClientIp(ByVal request As HttpRequest) As String
        Return If(request.UserHostAddress, "")
    End Function

    ''' <summary>Seconds left on the lock for this user id on this IP; 0 = not locked.</summary>
    Public Shared Function SecondsLeft(ByVal userId As String, ByVal ip As String) As Integer
        If String.IsNullOrWhiteSpace(userId) Then Return 0
        Dim st As LockState = TryCast(HttpRuntime.Cache(CacheKey(userId, ip)), LockState)
        If st Is Nothing Then Return 0
        Dim left As Double = (st.LockedUntil - DateTime.Now).TotalSeconds
        Return If(left > 0, CInt(Math.Ceiling(left)), 0)
    End Function

    ''' <summary>Counts one wrong password. Returns the lock end time when this failure locks the user, otherwise Nothing.</summary>
    Public Shared Function RegisterFailure(ByVal userId As String, ByVal ip As String) As DateTime?
        If String.IsNullOrWhiteSpace(userId) Then Return Nothing
        Dim key As String = CacheKey(userId, ip)
        SyncLock Gate
            Dim st As LockState = TryCast(HttpRuntime.Cache(key), LockState)
            If st Is Nothing OrElse (st.LockedUntil <> DateTime.MinValue AndAlso st.LockedUntil <= DateTime.Now) Then
                st = New LockState()          ' no record yet, or an old lock has run out: start counting again
            End If
            st.Failures += 1
            Dim result As DateTime? = Nothing
            If st.Failures >= MaxFailures Then
                st.LockedUntil = DateTime.Now.AddMinutes(LockMinutes)
                result = st.LockedUntil
            End If
            ' "5 straight" failures: the counter has no time window; it stays until a correct login (kept 24 h at most)
            HttpRuntime.Cache.Insert(key, st, Nothing, DateTime.Now.AddHours(24), Cache.NoSlidingExpiration)
            Return result
        End SyncLock
    End Function

    Public Shared Sub Clear(ByVal userId As String, ByVal ip As String)
        If String.IsNullOrWhiteSpace(userId) Then Return
        HttpRuntime.Cache.Remove(CacheKey(userId, ip))
    End Sub
End Class
