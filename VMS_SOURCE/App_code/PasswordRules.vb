' Author       : MUKESH BHAGAT
' Created on   : 22-12-2026
' Purpose      : Server-side check before a password is saved (Change_Password.aspx, ChangePasswordLink*.aspx).
'                The pages relied only on JavaScript, which did not run on Change_Password.aspx, so an empty
'                "New password" was saved as a blank password.
Public NotInheritable Class PasswordRules
    Private Sub New()
    End Sub

    ''' <summary>Returns an error message, or an empty string when the new password may be saved.</summary>
    Public Shared Function Validate(ByVal oldPwd As String, ByVal newPwd As String, ByVal confirmPwd As String) As String
        If String.IsNullOrWhiteSpace(oldPwd) Then Return "Enter the Old Password."
        If String.IsNullOrWhiteSpace(newPwd) Then Return "Enter the New Password."
        If String.IsNullOrWhiteSpace(confirmPwd) Then Return "Enter the Confirm Password."
        If Not String.Equals(newPwd, confirmPwd, StringComparison.Ordinal) Then Return "New Password and Confirm Password should be same."
        If String.Equals(newPwd, oldPwd, StringComparison.Ordinal) Then Return "New Password must be different from the Old Password."
        Return String.Empty
    End Function
End Class
