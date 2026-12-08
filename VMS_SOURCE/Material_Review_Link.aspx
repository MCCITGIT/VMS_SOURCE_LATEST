<%@ Page Language="VB" AutoEventWireup="false" CodeFile="Material_Review_Link.aspx.vb" Inherits="Material_Review_Link" EnableViewState="false" %>
<%-- Author: MUKESH BHAGAT, 07-12-2026. Opened from the Material Dept mail WITHOUT login: deliberately no master page and no menu. --%>
<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <meta name="robots" content="noindex, nofollow" />
    <title>VMS - Rate comparison</title>
    <style>
        body { font-family: "Segoe UI", Arial, sans-serif; font-size: 14px; margin: 0; background: #f2f5f9; color: #1f2d3d; }
        .wrap { max-width: 1000px; margin: 0 auto; padding: 14px; }
        .card { background: #fff; border: 1px solid #dde4ec; border-radius: 8px; padding: 14px 16px; margin-bottom: 12px; }
        h1 { font-size: 18px; margin: 0 0 4px; color: #1c3d5a; }
        h2 { font-size: 15px; margin: 0 0 8px; color: #1c3d5a; }
        .muted { color: #6c757d; font-size: 12px; }
        .scroll { overflow-x: auto; }
        table { border-collapse: collapse; width: 100%; }
        th { background: #375973; color: #fff; font-size: 12px; text-align: left; padding: 7px 8px; }
        td { border-bottom: 1px solid #e5eaf0; padding: 6px 8px; vertical-align: top; }
        .num { text-align: right; white-space: nowrap; }
        input.num, input[type=text], textarea { box-sizing: border-box; border: 1px solid #b8c4d0; border-radius: 5px; padding: 6px 8px; font: inherit; }
        input.num { width: 110px; }
        textarea, input.wide { width: 100%; }
        .btn { background: #28a745; color: #fff; border: 0; border-radius: 6px; padding: 10px 24px; font-size: 15px; font-weight: 600; cursor: pointer; }
        .msg { border-radius: 6px; padding: 10px 14px; margin-bottom: 12px; font-weight: 600; }
        .bad { background: #fdecec; color: #b02a37; }
        .good { background: #e6f4ea; color: #1e7e34; }
    </style>
</head>
<body>
    <form id="form1" runat="server" autocomplete="off" onsubmit="if (!confirm('Send your comparison to HO? The link can be used only once.')) { return false; } var b = document.getElementById('btnSend'); setTimeout(function () { b.disabled = true; }, 0); return true;">
        <div class="wrap">
            <asp:Label ID="lblMessage" runat="server" Visible="false"></asp:Label>
            <asp:Panel ID="pnlForm" runat="server" Visible="false">
                <div class="card">
                    <h1>SKU formulation - rate comparison</h1>
                    <asp:Literal ID="litHead" runat="server"></asp:Literal>
                </div>
                <div class="card">
                    <h2>Raw materials</h2>
                    <div class="scroll"><asp:Literal ID="litRaw" runat="server"></asp:Literal></div>
                </div>
                <div class="card">
                    <h2>Packaging</h2>
                    <div class="scroll"><asp:Literal ID="litPacks" runat="server"></asp:Literal></div>
                </div>
                <div class="card">
                    <p><label>Your name *<br />
                        <asp:TextBox ID="txtName" runat="server" MaxLength="60" CssClass="wide"></asp:TextBox></label></p>
                    <p><label>Remarks<br />
                        <asp:TextBox ID="txtRemarks" runat="server" TextMode="MultiLine" Rows="3" MaxLength="900"></asp:TextBox></label></p>
                    <asp:Button ID="btnSend" runat="server" ClientIDMode="Static" Text="Send comparison to HO" CssClass="btn" UseSubmitBehavior="true" />
                    <p class="muted">Fill only the boxes where you want to suggest a value. This link can be used once.</p>
                </div>
            </asp:Panel>
        </div>
    </form>
</body>
</html>
