<%@ Page Title="Formulation Rate Revision" Language="VB" MasterPageFile="~/MasterPage.master" AutoEventWireup="false" CodeFile="Formulation_Rate_Revision.aspx.vb" Inherits="Formulation_Rate_Revision" %>

<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="Server">
    <div class="rm-module rm-compact rsm-page frm-rate-revision">
        <script type="text/javascript" src="Scripts/rm-status-confirm.js?v=<%= DateTime.Now.Ticks %>"></script>
        <script type="text/javascript">
            /* 03-12-2026 MUKESH BHAGAT: the action buttons stay disabled until a formulation is ticked and a remark is written;
               Decline request needs every ticked formulation to have a pending request from the vendor. The server checks all of it again. */
            function pfRrSet(id, on) {
                var e = document.getElementById(id);
                if (!e) return;
                e.style.pointerEvents = on ? '' : 'none';
                e.style.opacity = on ? '' : '0.5';
                e.setAttribute('aria-disabled', on ? 'false' : 'true');
            }
            /* 04-12-2026: every formulation row has its OWN remark - a ticked row needs its remark before the buttons become active */
            function pfRrState() {
                var rows = document.querySelectorAll('#frmRows .frm-row');
                var n = 0, req = 0, missing = 0;
                for (var i = 0; i < rows.length; i++) {
                    var cb = rows[i].querySelector('input[type=checkbox]');
                    var tb = rows[i].querySelector('textarea');
                    if (cb && cb.checked && !cb.disabled) {
                        n++;
                        if (rows[i].getAttribute('data-req') === '1') req++;
                        if (!tb || (tb.value || '').replace(/\s+/g, '') === '') missing++;
                        if (tb) tb.style.borderColor = ((tb.value || '').replace(/\s+/g, '') === '') ? '#dc3545' : '';
                    } else if (tb) { tb.style.borderColor = ''; }
                }
                var ok = n > 0 && missing === 0;
                pfRrSet('btnApprove', ok);
                pfRrSet('btnRequest', ok);
                pfRrSet('btnDecline', ok && req === n);
            }
            document.addEventListener('DOMContentLoaded', function () {
                var list = document.getElementById('frmRows');
                if (list) { list.addEventListener('change', pfRrState); list.addEventListener('input', pfRrState); }
                var all = document.getElementById('chkSelectAll');
                if (all) all.addEventListener('click', pfRrState);
                pfRrState();
            });
            function checkAllFormulation(checkbox) {
                var boxes = document.querySelectorAll('#frmRows .frm-row input[type=checkbox]');
                for (var i = 0; i < boxes.length; i++) { if (!boxes[i].disabled) boxes[i].checked = checkbox.checked; }
                pfRrState();
            }
        </script>
        <style type="text/css">
            .frm-rate-revision .CheckBoxList { padding: 10px 12px 12px; }
            .frm-rate-revision .CheckBoxList .checkAll { display: block; margin: 0 0 12px 0; }
            .frm-rate-revision #frmRows .frm-row { display: flex; align-items: flex-start; gap: 14px; padding: 8px 0; border-top: 1px solid #e6ebf0; }
            .frm-rate-revision #frmRows .frm-row:first-child { border-top: 0; }
            .frm-rate-revision #frmRows .frm-pick { flex: 0 0 46%; display: flex; flex-wrap: wrap; align-items: flex-start; align-content: flex-start; min-width: 0; }
            .frm-rate-revision #frmRows .frm-pick input[type="checkbox"] { width: 16px; height: 16px; margin: 2px 8px 0 0; flex-shrink: 0; }
            .frm-rate-revision #frmRows .frm-pick label { font-weight: 500; color: #495057; font-size: 12px; line-height: 16px; margin: 0; white-space: normal; }
            .frm-rate-revision #frmRows .frm-pick > label, .frm-rate-revision #frmRows .frm-pick > span { flex: 1 1 0; min-width: 0; }      /* name stays beside its tick box */
            .frm-rate-revision #frmRows .frm-rem { flex: 1 1 auto; }
            .frm-rate-revision #frmRows .frm-rem textarea { width: 100%; font-size: 12px; }
            .frm-rate-revision .frm-head { display: flex; gap: 14px; font-size: 11px; font-weight: 600; color: #6c757d; padding: 0 0 4px; }
        </style>
        <div class="breadcrumbs">
            <div class="leftFung">
                <a href="Home.aspx" title="Home"><i class="fas fa-home"></i></a>
                <div class="diveider">/</div>
                <div class="pageTitleWrap">
                    <h3 class="pageTitle"><asp:Label ID="lblPageTitle" runat="server" Text="Formulation Rate Revision"></asp:Label></h3>
                    <p class="pageSubTitle"><asp:Label ID="lblPageSub" runat="server" Text="Manage formulation rates vendor wise"></asp:Label></p>
                </div>
            </div>
            <div class="rightFung"></div>
        </div>

        <div class="card">
            <div class="card-body">
                <asp:Label ID="lblErrorMessage" CssClass="errormsg" Visible="true" runat="server"></asp:Label>
                <div class="row">
                    <div class="col-md-3" id="colVendorFilter" runat="server">
                        <div class="form-group">
                            <label class="form-control-label">Vendor:</label>
                            <asp:DropDownList ID="ddlVendor" ClientIDMode="Static" CssClass="form-control select2" TabIndex="1" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlVendor_SelectedIndexChanged"></asp:DropDownList>
                        </div>
                    </div>
                </div>
                <div class="row">
                    <div class="col-md-12">
                        <div class="form-group">
                            <label class="form-control-label">Formulation:</label>
                            <div class="CheckBoxList">
                                <asp:Label ID="lblNoFormulation" runat="server" Visible="false" CssClass="text-muted" Style="font-size: 13px;"></asp:Label>
                                <asp:CheckBox ID="chkSelectAll" ClientIDMode="Static" runat="server" CssClass="checkAll" Text="Select All" onclick="checkAllFormulation(this)" />
                                <%-- 04-12-2026 MUKESH BHAGAT: one remark per formulation (HO's remark when giving permission / declining, the vendor's reason when asking) --%>
                                <div class="frm-head" id="frmHead" runat="server"><span style="flex: 0 0 46%;">Formulation</span><span style="flex: 1 1 auto;"><asp:Label ID="lblRemarkLabel" runat="server" Text="Remark *"></asp:Label></span></div>
                                <div id="frmRows" runat="server" clientidmode="Static">
                                    <asp:Repeater ID="rptFormulation" runat="server">
                                        <ItemTemplate>
                                            <div class="frm-row" data-req='<%# Eval("req") %>'>
                                                <div class="frm-pick">
                                                    <asp:HiddenField ID="hdnSfId" runat="server" Value='<%# Eval("sf_id") %>' />
                                                    <asp:CheckBox ID="chkSel" runat="server" Checked='<%# Convert.ToBoolean(Eval("selected")) %>' Enabled='<%# Convert.ToBoolean(Eval("enabled")) %>' Text='<%# Eval("text") %>' />
                                                    <div style="flex: 0 0 100%; font-size: 12px; margin: 2px 0 0 24px;"><%# Eval("reason") %></div>
                                                </div>
                                                <div class="frm-rem">
                                                    <asp:TextBox ID="txtRowRemark" runat="server" TextMode="MultiLine" Rows="2" MaxLength="1000" CssClass="form-control" Enabled='<%# Convert.ToBoolean(Eval("enabled")) %>' placeholder="Required - remark for this formulation"></asp:TextBox>
                                                </div>
                                            </div>
                                        </ItemTemplate>
                                    </asp:Repeater>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
                <div class="row">
                    <div class="col-md-12">
                        <p class="text-muted" style="font-size: 12px;"><asp:Label ID="lblHelp" runat="server"></asp:Label></p>
                    </div>
                </div>
                <div class="row">
                    <div class="col-md-8 form-btn-mt">
                        <asp:LinkButton ID="btnApprove" runat="server" CssClass="btn btn-success btn-sm" ClientIDMode="Static" OnClick="btnApprove_Click" ToolTip="Let the vendor change the rates of the selected formulations"> Give permission
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnRequest" runat="server" CssClass="btn btn-success btn-sm" ClientIDMode="Static" OnClick="btnRequest_Click" ToolTip="Ask HO to open the selected formulations for a rate revision"> Send request to HO
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnDecline" runat="server" CssClass="btn btn-warning btn-sm" ClientIDMode="Static" OnClick="btnDecline_Click" ToolTip="Refuse the vendor's request (the remark is sent to the vendor)"> Decline request
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-danger btn-sm" ClientIDMode="Static" ToolTip="Back" OnClick="btnBack_Click">Back
                        </asp:LinkButton>
                    </div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
