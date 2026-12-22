<%@ WebHandler Language="VB" Class="LoginCaptcha" %>
' Author       : MUKESH BHAGAT
' Created on   : 21-12-2026
' Purpose      : VAPT point 3 - self-hosted captcha image for the login page (no internet / third party needed).
'                The code is kept in Session("LOGIN_CAPTCHA") and is used once.
Imports System
Imports System.Web
Imports System.Web.SessionState
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.Security.Cryptography

Public Class LoginCaptcha : Implements IHttpHandler, IRequiresSessionState

    Private Const Chars As String = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"   ' no 0/O, 1/I look-alikes

    Public Sub ProcessRequest(ByVal context As HttpContext) Implements IHttpHandler.ProcessRequest
        Dim code As String = NewCode(5)
        context.Session("LOGIN_CAPTCHA") = code

        Using bmp As New Bitmap(150, 46), g As Graphics = Graphics.FromImage(bmp)
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.Clear(Color.FromArgb(245, 245, 248))
            Dim rnd As New Random(BitConverter.ToInt32(RandomBytes(4), 0))
            For i As Integer = 1 To 6                                     ' noise lines
                Using p As New Pen(Color.FromArgb(rnd.Next(120, 200), rnd.Next(120, 200), rnd.Next(120, 200)), 1.4F)
                    g.DrawLine(p, rnd.Next(150), rnd.Next(46), rnd.Next(150), rnd.Next(46))
                End Using
            Next
            For i As Integer = 0 To code.Length - 1                       ' each letter slightly rotated
                Using f As New Font("Arial", rnd.Next(18, 23), FontStyle.Bold), b As New SolidBrush(Color.FromArgb(rnd.Next(20, 90), rnd.Next(20, 90), rnd.Next(60, 140)))
                    Dim st As GraphicsState = g.Save()
                    g.TranslateTransform(12 + i * 26, 22)
                    g.RotateTransform(rnd.Next(-18, 18))
                    g.DrawString(code(i).ToString(), f, b, -2, -14)
                    g.Restore(st)
                End Using
            Next
            For i As Integer = 1 To 120                                   ' noise dots
                bmp.SetPixel(rnd.Next(150), rnd.Next(46), Color.FromArgb(rnd.Next(100, 220), rnd.Next(100, 220), rnd.Next(100, 220)))
            Next
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache)
            context.Response.Cache.SetNoStore()
            context.Response.ContentType = "image/png"
            Using ms As New System.IO.MemoryStream()
                bmp.Save(ms, ImageFormat.Png)
                ms.WriteTo(context.Response.OutputStream)
            End Using
        End Using
    End Sub

    Private Shared Function RandomBytes(ByVal n As Integer) As Byte()
        Dim b(n - 1) As Byte
        Using r As New RNGCryptoServiceProvider()
            r.GetBytes(b)
        End Using
        Return b
    End Function

    Private Shared Function NewCode(ByVal length As Integer) As String
        Dim b As Byte() = RandomBytes(length)
        Dim sb As New System.Text.StringBuilder()
        For Each x As Byte In b
            sb.Append(Chars(x Mod Chars.Length))
        Next
        Return sb.ToString()
    End Function

    Public ReadOnly Property IsReusable() As Boolean Implements IHttpHandler.IsReusable
        Get
            Return False
        End Get
    End Property
End Class
