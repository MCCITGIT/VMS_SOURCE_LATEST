<%@ Page Title="Exception Page" Language="VB" AutoEventWireup="false" CodeFile="ExceptionPage.aspx.vb" Inherits="ExceptionPage" EnableViewState="false" %>
<%-- Modified-by MUKESH BHAGAT on 22-12-2026 : VAPT points 2/6 - this page is now also the site-wide error page (customErrors / IIS httpErrors).
     It no longer uses MasterPage (the master needs Session and redirects anonymous users, which fails inside an error),
     has no server form / postback, and shows only a fixed friendly message - never the exception text.
     Old markup (MasterPage, UpdatePanel, lblErr with the Session error text, Back button) removed for that reason. --%>
<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>VMS - Error</title>
    <link rel="shortcut icon" href="<%= ResolveUrl("~/images/favicon.png") %>" type="image/x-icon" />
    <style type="text/css">
        body { margin: 0; font-family: "Segoe UI", Arial, sans-serif; background: #f4f6f9; color: #333; }
        .excpBox { max-width: 520px; margin: 80px auto; background: #fff; border-radius: 8px; padding: 32px; text-align: center; box-shadow: 0 2px 10px rgba(0,0,0,.08); }
        .excpBox img { max-width: 120px; margin-bottom: 16px; }
        .excpBox h3 { margin: 0 0 12px 0; font-size: 20px; }
        .excpBox p { margin: 0 0 24px 0; font-size: 15px; }
        .excpBox a { display: inline-block; margin: 0 6px; padding: 7px 18px; border-radius: 4px; text-decoration: none; font-size: 14px; color: #fff; background: #6c757d; }
        .excpBox a.primary { background: #0d6efd; }
    </style>
</head>
<body>
    <div class="excpBox">
        <img src="<%= ResolveUrl("~/images/exception.png") %>" alt="Error" />
        <h3>Sorry, something went wrong</h3>
        <p><%= HttpUtility.HtmlEncode(ErrorLog.GenericMessage) %></p>
        <a class="primary" href="<%= ResolveUrl("~/Home.aspx") %>">Home</a>
        <a href="<%= ResolveUrl("~/Login.aspx") %>">Login</a>
    </div>
</body>
</html>
