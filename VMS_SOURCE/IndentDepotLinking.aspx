<%@ Page Title="Indent Depot Linking" Language="VB" MasterPageFile="~/MasterPage.master" AutoEventWireup="false" MaintainScrollPositionOnPostBack="true" CodeFile="IndentDepotLinking.aspx.vb" Inherits="IndentDepotLinking" %>

<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="Server">
    <style type="text/css">
        .rm-module .select2-container--default .select2-selection--multiple { min-height: 34px; border-color: #ced4da; }
        .rm-module .select2-container--default .select2-selection--multiple .select2-selection__choice {
            background: #e8f1fb; border-color: #c9ddf3; color: #1f4e79; font-size: 12px; margin-top: 4px; }
        .idl-info { display: flex; flex-wrap: wrap; gap: 8px 28px; margin-bottom: 12px; }
        .idl-info div span { display: block; font-size: 11px; color: #6c757d; }
        .idl-info div b { font-size: 13px; }
        .idl-pill { display: inline-block; padding: 2px 8px; border-radius: 10px; font-size: 11.5px; font-weight: 600; }
        .idl-pill.is-open { background: #e9f7ef; color: #1e7e34; }
        .idl-pill.is-used { background: #fdecea; color: #b02a37; }
        .idl-pill.is-locked { background: #e9ecef; color: #495057; }
        .idl-sub { display: block; font-size: 11px; color: #6c757d; }
        .idl-hint { font-size: 11px; color: #6c757d; }
    </style>

    <div class="rm-module rm-compact rm-indent-link">
        <%-- the result popup (RmActionPopup.Show) needs rmShowResult from this script --%>
        <script type="text/javascript" src="Scripts/rm-status-confirm.js?v=<%= DateTime.Now.Ticks %>"></script>
        <div class="breadcrumbs">
            <div class="leftFung">
                <a href="Home.aspx" title="Home"><i class="fas fa-home"></i></a>
                <div class="diveider">/</div>
                <div class="pageTitleWrap">
                    <h3 class="pageTitle">Indent Depot Linking</h3>
                    <p class="pageSubTitle">Let one indent be used by several depots, and set how many times each depot can use it on Create Despatch Challan.</p>
                </div>
            </div>
            <div class="rightFung"></div>
        </div>

        <asp:Label ID="lblErrorMessage" runat="server" CssClass="errormsg"></asp:Label>

        <%-- ================= search ================= --%>
        <asp:Panel ID="pnlSearch" runat="server" CssClass="card" DefaultButton="btnSearch">
            <div class="card-body">
                <div class="row">
                    <div class="col-md-4">
                        <div class="form-group">
                            <label class="form-control-label">Vendor:<span class="mandatory">*</span></label>
                            <asp:DropDownList ID="ddlUnit" ClientIDMode="Static" CssClass="form-control select2" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlUnit_SelectedIndexChanged"></asp:DropDownList>
                        </div>
                    </div>
                    <div class="col-md-3">
                        <div class="form-group">
                            <label class="form-control-label">Indent / Vehicle No:</label>
                            <asp:DropDownList ID="ddlIndent" ClientIDMode="Static" CssClass="form-control select2" runat="server"></asp:DropDownList>
                        </div>
                    </div>
                    <div class="col-md-2">
                        <div class="form-group">
                            <label class="form-control-label">Indent date from:</label>
                            <asp:TextBox ID="txtFrom" ClientIDMode="Static" CssClass="form-control" runat="server" TextMode="Date"></asp:TextBox>
                        </div>
                    </div>
                    <div class="col-md-2">
                        <div class="form-group">
                            <label class="form-control-label">To:</label>
                            <asp:TextBox ID="txtTo" ClientIDMode="Static" CssClass="form-control" runat="server" TextMode="Date"></asp:TextBox>
                        </div>
                    </div>
                    <div class="col-md-1">
                        <div class="form-group">
                            <label class="form-control-label">&nbsp;</label>
                            <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn btn-info btn-sm btn-block" OnClick="btnSearch_Click" />
                        </div>
                    </div>
                </div>
            </div>
        </asp:Panel>

        <%-- ================= one indent ================= --%>
        <asp:Panel ID="pnlEdit" runat="server" CssClass="card" Visible="false">
            <div class="mst-panel-header">
                <div class="mst-panel-header-left">
                    <span class="mst-panel-icon"><i class="fas fa-link"></i></span>
                    <div>
                        <h5 class="mst-panel-title">Indent <asp:Literal ID="litIndent" runat="server" Mode="Encode"></asp:Literal></h5>
                        <p class="mst-panel-subtitle">The Pando depot always keeps the indent. A depot that has used it cannot be removed. Times allowed is 1 unless changed. All uses must be saved within 24 hours of the first challan; after that the indent is disabled. Once a challan is made with the indent, its linking cannot be changed.</p>
                    </div>
                </div>
            </div>
            <div class="card-body">
                <div class="idl-info">
                    <div><span>Indent date</span><b><asp:Literal ID="litDate" runat="server" Mode="Encode"></asp:Literal></b></div>
                    <div><span>Vehicle</span><b><asp:Literal ID="litVehicle" runat="server" Mode="Encode"></asp:Literal></b></div>
                    <div><span>Transporter</span><b><asp:Literal ID="litTransporter" runat="server" Mode="Encode"></asp:Literal></b></div>
                </div>

                <asp:Panel ID="pnlDisabled" runat="server" CssClass="alert alert-warning" Visible="false">
                    <asp:Literal ID="litDisabled" runat="server" Mode="Encode"></asp:Literal>
                </asp:Panel>

                <asp:Panel ID="pnlLocked" runat="server" CssClass="alert alert-info" Visible="false">
                    <asp:Literal ID="litLocked" runat="server" Mode="Encode"></asp:Literal>
                    <%-- 21-12-2026 MUKESH BHAGAT: HO can open this one indent for editing again (vendor linked only some depots before its first challan) --%>
                    <asp:Panel ID="pnlUnlockHo" runat="server" Visible="false" Style="margin-top: 8px;">
                        <asp:TextBox ID="txtUnlockReason" runat="server" CssClass="form-control form-control-sm" MaxLength="250" placeholder="Reason (e.g. vendor linked only 2 of 5 depots)" Style="max-width: 420px; display: inline-block;"></asp:TextBox>
                        <asp:Button ID="btnUnlock" runat="server" Text="Open for editing" CssClass="btn btn-warning btn-sm" OnClick="btnUnlock_Click" />
                    </asp:Panel>
                </asp:Panel>
                <asp:Panel ID="pnlUnlocked" runat="server" CssClass="alert alert-success" Visible="false">
                    <asp:Literal ID="litUnlocked" runat="server" Mode="Encode"></asp:Literal>
                    <asp:Button ID="btnRelock" runat="server" Text="Lock again" CssClass="btn btn-secondary btn-sm" OnClick="btnRelock_Click" Visible="false" />
                </asp:Panel>

                <div class="table-responsive">
                    <table class="table table-sm table-hover upgradDataGrid">
                        <thead>
                            <tr class="headerGrid">
                                <th>Invoicing Depot</th>
                                <th>Added by</th>
<%--                                <th style="width: 110px;">Times allowed</th>--%>
                                <th style="width: 150px;" title="How many Despatch Challans this depot can make with this indent">No. of challans allowed</th>
                                <th style="width: 260px;">Status</th>
                                <th style="width: 90px;" class="text-center">Remove</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptDepots" runat="server" OnItemDataBound="rptDepots_ItemDataBound">
                                <ItemTemplate>
                                    <tr>
                                        <td><%#: Eval("depot_name") %><asp:HiddenField ID="hdnDepot" runat="server" Value='<%# Eval("depot_code") %>' /></td>
                                        <td>
                                            <asp:Literal ID="litBy" runat="server" Mode="Encode"></asp:Literal>
                                            <span class="idl-sub"><asp:Literal ID="litOn" runat="server" Mode="Encode"></asp:Literal></span>
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtMax" runat="server" TextMode="Number" min="1" max="99" CssClass="form-control form-control-sm" Visible="false"></asp:TextBox>
                                            <asp:HiddenField ID="hdnMax" runat="server" />
                                        </td>
                                        <td><asp:Label ID="lblStatus" runat="server"></asp:Label></td>
                                        <td class="text-center"><asp:CheckBox ID="chkRemove" runat="server" Visible="false" /></td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>

                <div class="row" id="divAdd" runat="server">
                    <div class="col-md-12">
                        <div class="form-group">
                            <label class="form-control-label">Link more depots:</label>
                            <asp:ListBox ID="lstAdd" ClientIDMode="Static" runat="server" SelectionMode="Multiple" CssClass="form-control select2" data-placeholder="Type a depot code or name" Style="width: 100%;"></asp:ListBox>
                        </div>
                    </div>
                </div>
                <div class="text-center">
                    <asp:Button ID="btnSave" runat="server" Text="Save" CssClass="btn btn-primary btn-sm" OnClick="btnSave_Click" />
                    <asp:Button ID="btnClose" runat="server" Text="Close" CssClass="btn btn-secondary btn-sm" OnClick="btnClose_Click" />
                </div>
            </div>
        </asp:Panel>

        <%-- ================= indents ================= --%>
        <asp:Panel ID="pnlList" runat="server" CssClass="card rm-list-fill" Visible="false">
            <div class="mst-panel-header">
                <div class="mst-panel-header-left">
                    <span class="mst-panel-icon"><i class="fas fa-list"></i></span>
                    <div>
                        <h5 class="mst-panel-title">Indents</h5>
                        <p class="mst-panel-subtitle">Newest first, 20 at a time (more load as you scroll down), at most 500. Pick an indent above, or set the dates, to narrow the list.</p>
                    </div>
                </div>
            </div>
            <div class="card-body">
                <div class="table-responsive">
                    <asp:GridView ID="gvIndent" runat="server" AutoGenerateColumns="False" CssClass="table table-hover upgradDataGrid"
                        EmptyDataText="No indent found for these filters." GridLines="both"
                        OnRowCommand="gvIndent_RowCommand">
                        <RowStyle CssClass="tlrowlight" />
                        <HeaderStyle CssClass="headerGrid" />
                        <Columns>
                            <asp:TemplateField HeaderText="Indent">
                                <ItemTemplate><%#: Eval("indent_id") %><span class="idl-sub"><%#: Eval("created_date", "{0:dd-MMM-yyyy HH:mm}") %></span></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Vehicle">
                                <ItemTemplate><%#: Eval("vehicle_number") %><span class="idl-sub"><%#: Eval("vehicle_type") %></span></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Transporter">
                                <ItemTemplate><%#: Eval("transporter_name") %></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Linked Depot">
                                <ItemTemplate><%# PandoText(Eval("indent_id"), Eval("ship_to"), Eval("ship_to_name")) %></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Additional Depot">
                                <ItemTemplate><%# AdditionalText(Eval("indent_id"), Eval("linked_depots")) %></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Used by">
                                <ItemTemplate><%#: Eval("used_by") %></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Status" ItemStyle-HorizontalAlign="Center" ItemStyle-Width="90px">
                                <ItemTemplate><%# StatusPill(Eval("indent_id")) %></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Action" ItemStyle-HorizontalAlign="Center" ItemStyle-Width="80px">
                                <ItemTemplate>
                                    <asp:LinkButton ID="btnPick" runat="server" CommandName="PickIndent" CommandArgument='<%# Eval("indent_id") %>' CssClass="text-info" ToolTip='<%# If(IsClosed(Eval("indent_id"), Eval("used_by")), "View (locked: a challan was made or the indent is not active)", "Link depots") %>'><i class='<%# If(IsClosed(Eval("indent_id"), Eval("used_by")), "fas fa-eye", "fas fa-link") %>'></i></asp:LinkButton>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
                <div class="text-center mt-2">
                    <asp:Label ID="lblShown" runat="server" CssClass="text-muted small d-block"></asp:Label>
                    <asp:LinkButton ID="lnkMore" runat="server" CssClass="btn btn-outline-info btn-sm" OnClick="lnkMore_Click" Visible="false"><i class="fas fa-angle-double-down"></i> Load more</asp:LinkButton>
                </div>
            </div>
        </asp:Panel>
    </div>
</asp:Content>
