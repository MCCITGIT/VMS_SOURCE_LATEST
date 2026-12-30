<%@ Page Title="Product Formulation" Language="VB" MasterPageFile="~/MasterPage.master" AutoEventWireup="false" CodeFile="Product_Formulation.aspx.vb" Inherits="Product_Formulation" %>

<%@ Register Assembly="AjaxControlToolkit" Namespace="AjaxControlToolkit" TagPrefix="asp" %>

<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="Server">
    <link href="includes/rm-procurement.css?v=<%= DateTime.Now.Ticks %>" rel="stylesheet" type="text/css" />
    <link href="includes/product-formulation.css?v=<%= DateTime.Now.Ticks %>" rel="stylesheet" type="text/css" />
    <style type="text/css">
        /* ---------- Scoped to .pf so it doesn't clash with MasterPage styles ---------- */
        .pf {
            --pf-theme: #375973;
            --pf-theme-dark: #2b4659;
            --pf-theme-light: #eaf0f4;
            --pf-green: #28a745;
            --pf-green-dark: #218838;
            --pf-border: #d9dee3;
            color: #222;
            font-size: 13px;
        }

            .pf *, .pf *::before, .pf *::after {
                box-sizing: border-box;
            }

        .pf-section {
            background: #fafdff;
            border: 1px solid #ddd;
            border-radius: 8px;
            padding: 8px 10px;
            margin-bottom: 10px;
        }

        .pf-section-title {
            font-weight: 600;
            font-size: 13px;
            margin: 0 0 6px;
        }

        .pf-section-sub {
            font-size: 11px;
            color: #666;
            margin: -4px 0 8px;
        }

        /* ---------- Inputs / buttons ---------- */
        .pf input[type=text], .pf select {
            width: 100%;
            height: 26px;
            padding: 2px 6px;
            border: 1px solid #c4c4c4;
            border-radius: 4px;
            font-size: 12px;
            background: #fff;
            color: #222;
        }

            .pf input[type=text]:focus, .pf select:focus {
                outline: none;
                border-color: var(--pf-theme);
                box-shadow: 0 0 0 2px rgba(55, 89, 115, .18);
            }

            .pf input[type=text][readonly], .pf input[type=text][disabled], .pf select[disabled] {
                background: #f1f3f5 !important;
            }

        .pf .pf-num {
            text-align: right;
        }

        .pf .field-invalid {
            border: 1px solid #dc3545 !important;
            box-shadow: 0 0 0 3px rgba(220, 53, 69, 0.12) !important;
        }

        .pf .select2-container .select2-selection--single {
            height: 26px;
        }

        .pf .select2-container--default .select2-selection--single .select2-selection__rendered {
            line-height: 24px;
            font-size: 12px;
        }

        .pf .select2-container--default .select2-selection--single .select2-selection__arrow {
            height: 24px;
        }

        .dispatch-field-error {
    display: block;
    color: #dc3545;
    font-size: 11px;
    font-weight: 500;
    margin-top: 0px;
    line-height: 1;
        }

            .dispatch-field-error:empty {
                display: none;
            }

        .pf-btn {
            height: 26px;
            padding: 0 10px;
            border: 1px solid #c4c4c4;
            border-radius: 4px;
            background: #fff;
            font-size: 12px;
            cursor: pointer;
            white-space: nowrap;
            line-height: 24px;
            display: inline-block;
            text-decoration: none !important;
            color: #222;
        }

            .pf-btn:hover {
                background: #f4f4f4;
            }

        .pf .pf-btn-primary {
            background: var(--pf-theme);
            border-color: var(--pf-theme);
            color: #fff;
            font-weight: 600;
        }

            .pf .pf-btn-primary:hover {
                background: var(--pf-theme-dark);
                border-color: var(--pf-theme-dark);
            }

        .pf .pf-btn-save {
            background: var(--pf-green);
            border-color: var(--pf-green);
            color: #fff;
            font-weight: 600;
        }

            .pf .pf-btn-save:hover {
                background: var(--pf-green-dark);
                border-color: var(--pf-green-dark);
            }

        /* ---------- Header grid ---------- */
        .pf-head-grid {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 10px;
            margin-bottom: 8px;
        }

            /* version/status + remarks row: the status text is long, so it gets the wider column and may wrap */
            .pf-head-grid.pf-ver-grid {
                grid-template-columns: minmax(0, 3fr) minmax(0, 2fr);
                align-items: start;
            }

        .pf-label {
            display: block;
            font-size: 11.5px;
            font-weight: 600;
            margin-bottom: 2px;
            color: #333;
        }

            .pf-label .mandatory {
                color: #dc3545;
            }

        .pf-input-group {
            display: flex;
        }

            .pf-input-group input[type=text] {
                border-top-right-radius: 0;
                border-bottom-right-radius: 0;
            }

            .pf-input-group .pf-btn {
                border-top-left-radius: 0;
                border-bottom-left-radius: 0;
                border-left: 0;
                padding: 0 8px;
            }

        /* ---------- Tables ---------- */
        .pf-table-wrap {
            width: 100%;
            overflow-x: auto;
        }

        .pf-table {
            width: 100%;
            border-collapse: separate;
            border-spacing: 0;
            border: 1px solid var(--pf-border);
            border-radius: 6px;
            overflow: hidden;
            margin: 0;
        }

            .pf-table th, .pf-table td {
                padding: 3px 6px;
                border-bottom: 1px solid var(--pf-border);
                vertical-align: middle;
                text-align: left;
            }

            .pf-table thead th, .pf-table tr.headerGrid th {
                background: var(--pf-theme);
                color: #fff;
                font-size: 11.5px;
                font-weight: 600;
                white-space: nowrap;
                padding: 5px 6px;
            }

            .pf-table tbody tr:nth-child(even) td {
                background: #f8fafb;
            }

            .pf-table tbody tr:hover td {
                background: var(--pf-theme-light);
            }

            .pf-table tbody tr:last-child td {
                border-bottom: none;
            }

            .pf-table tfoot td {
                background: var(--pf-theme-light);
                font-weight: 700;
                color: var(--pf-theme);
                border-top: 1px solid var(--pf-border);
                border-bottom: none;
            }

            .pf-table .pf-col-sn {
                width: 40px;
                text-align: center;
            }

            .pf-table .pf-col-amt {
                width: 120px;
            }

            .pf-table .pf-col-act {
                width: 55px;
                text-align: center;
            }

            .pf-table .pf-col-btn {
                width: 70px;
                text-align: center;
            }

            .pf-table .pf-right {
                text-align: right;
            }

            .pf-table .pf-center {
                text-align: center;
            }

        .pf-entry-row td {
            background: #fffbe8 !important;
        }

        /* compact entry controls - beat the rm-module / bootstrap heights (38px) and select2 defaults */
        .rm-module .pf input[type=text],
        .rm-module .pf .form-control,
        .rm-module .pf select,
        .rm-module .pf .select2-container--default .select2-selection--single {
            height: 26px !important;
            min-height: 26px !important;
            padding: 2px 6px !important;
            font-size: 12px !important;
            line-height: 20px !important;
            border: 1px solid #c4c4c4 !important;
            border-radius: 4px !important;
            box-shadow: none !important;
            background-color: #fff;
        }

            .rm-module .pf input[type=text]:focus,
            .rm-module .pf .form-control:focus {
                border-color: var(--pf-theme) !important;
                box-shadow: 0 0 0 2px rgba(55, 89, 115, .18) !important;
            }

            .rm-module .pf .select2-container--default .select2-selection--single .select2-selection__rendered {
                line-height: 20px !important;
                padding-left: 0 !important;
                padding-right: 16px !important;
                font-size: 12px !important;
                color: #222;
            }

            .rm-module .pf .select2-container--default .select2-selection--single .select2-selection__arrow {
                height: 24px !important;
                top: 0 !important;
                right: 2px !important;
            }

        .rm-module .pf .pf-input-group {
            display: flex;
            align-items: stretch;
        }

            .rm-module .pf .pf-input-group input[type=text] {
                flex: 1 1 auto;
                min-width: 0;
                border-top-right-radius: 0 !important;
                border-bottom-right-radius: 0 !important;
            }

            .rm-module .pf .pf-input-group .pf-btn {
                flex: 0 0 auto;
                height: 26px;
                line-height: 24px;
                padding: 0 7px;
                border-top-left-radius: 0;
                border-bottom-left-radius: 0;
                border-left: 0;
                color: #555;
            }

        .rm-module .pf .pf-entry-row td {
            padding: 4px 4px !important;
            vertical-align: top;
        }

        .rm-module .pf .pf-entry-row .pf-btn-primary {
            height: 26px;
            line-height: 24px;
        }

        .rm-module .pf .field-invalid,
        .rm-module .pf .field-invalid + .select2-container .select2-selection--single {
            border-color: #dc3545 !important;
            box-shadow: 0 0 0 2px rgba(220, 53, 69, 0.12) !important;
        }

        /* 02-11-2026 MUKESH BHAGAT: the fixed data (Vendor, Brand, SKU, Shade, Supplier) is picked once in .pf-fixed-block above the grid;
           the grid / entry line only carry the raw material columns, so the page no longer needs a horizontal scroll bar. */
        .pf-fixed-block {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(190px, 1fr));
            gap: 6px 12px;
            align-items: start;
            padding: 8px 10px 6px;
            margin-bottom: 8px;
            background: #fff;
            border: 1px solid var(--pf-border);
            border-radius: 6px;
        }

            .pf-fixed-block .pf-fixed-sku {
                grid-column: span 2;
            }

            .pf-fixed-block .select2-container {
                width: 100% !important;
            }

        /* 21-12-2026: numbered steps of the HO formulation entry */
        .pf-step { display: flex; align-items: center; gap: 8px; margin: 12px 0 6px; font-weight: 700; color: #1c3d5a; font-size: 14px; }
        .pf-step .pf-muted { font-weight: 400; }
        .pf-step-no { display: inline-flex; width: 22px; height: 22px; border-radius: 50%; background: #1c6ea4; color: #fff; align-items: center; justify-content: center; font-size: 12px; flex: 0 0 22px; }
        .pf-vp-bar { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; margin: 0 0 6px 30px; }
        .pf-vp-bar input { max-width: 280px; }
        .pf-vp-bar .pf-btn { text-decoration: none; cursor: pointer; }
        .pf-vp-count { margin-left: auto; font-size: 13px; color: #1c3d5a; }
        .pf-vp-list { margin-left: 30px; max-height: 210px; overflow-y: auto; border: 1px solid #d6dde5; border-radius: 6px; padding: 6px 10px; background: #fff; }
        .pf-vp-list table { width: 100%; }
        .pf-vp-list td { padding: 2px 6px; font-size: 13px; }
        .pf-vp-list td label { margin: 0 0 0 4px; font-weight: 400; cursor: pointer; }
        .pf-ready { margin: 10px 0 0 30px; padding: 8px 12px; border-radius: 6px; background: #f4f7fa; border: 1px solid #d6dde5; font-size: 13px; }
        .pf-copy-wrap { position: relative; display: inline-block; width: 420px; max-width: 100%; vertical-align: middle; }
        .pf-copy-list { display: none; position: absolute; z-index: 50; left: 0; right: 0; max-height: 220px; overflow-y: auto; background: #fff; border: 1px solid #c5ced8; border-radius: 4px; box-shadow: 0 4px 12px rgba(0,0,0,.15); font-size: 13px; }
        .pf-copy-list div { padding: 5px 10px; cursor: pointer; }
        .pf-copy-list div:hover { background: #e8f0f8; }
        .pf-copy-list .pf-copy-none { color: #777; cursor: default; }
        .pf-ready span { margin-right: 18px; white-space: nowrap; }
        .pf-ready .ok { color: #1b7a3d; font-weight: 600; }
        .pf-ready .todo { color: #a15c00; font-weight: 600; }

        .pf-mode-note {
            margin: 0 0 8px;
            padding: 6px 10px;
            border-radius: 6px;
            font-size: 12px;
            background: #eaf0f4;
            color: #2b4659;
            border: 1px solid #cfdbe4;
        }

            .pf-mode-note.pf-warn {
                background: #fff3cd;
                color: #856404;
                border-color: #ffe08a;
            }

        /* one entry line: grid and entry table share these column widths */
        .pf-sku-table {
            table-layout: fixed;
            min-width: 520px;
        }

            .pf-sku-table .pf-c-sn {
                width: 40px;
                text-align: center;
            }

        .pf-sku-table .pf-c-rm {
            width: auto;
        }

        .pf-sku-table .pf-c-sup { width: 230px; }
        .pf-sku-table .pf-c-sup input { width: 100%; font-size: 12px; height: 30px; padding: 2px 6px; }

        .pf-sku-table .pf-c-ratio {
            width: 130px;
        }

        .pf-sku-table .pf-c-price {
            width: 160px;      /* 04-12-2026: wide enough for the RM cost / Loss / SKU price breakup under it */
        }

        .pf-sku-table .pf-c-site,
        .pf-sku-table .pf-c-mat {
            width: 105px;
            background: #fff8e6;
        }

        .pf-sku-table th.pf-c-site,
        .pf-sku-table th.pf-c-mat {
            background: #8a6d1f;
        }

        .pf-pack-table .pf-md {
            background: #fff8e6;
        }

        .pf-pack-table th.pf-md {
            background: #8a6d1f;
        }

        /* 07-12-2026: breathing space between the cost-name dropdown and the amount */
        .rm-module .pf .pf-pack-table th.pf-col-amt,
        .rm-module .pf .pf-pack-table td.pf-col-amt {
            width: 160px;
            padding-left: 24px;
        }

        .pf-pack-table .pf-md input {
            width: 90px;
        }

        /* HO / Material Dept: two more columns (Nearest site cost, Suggested price) */
        .pf-has-internal .pf-sku-table {
            min-width: 820px;
        }

            .pf-has-internal .pf-sku-table .pf-c-site,
            .pf-has-internal .pf-sku-table .pf-c-mat {
                width: 120px;
            }

        .pf-sku-table .pf-c-last {
            width: 105px;
        }

        .pf-sku-table .pf-site-info .pf-sites {
            margin-top: 0;
        }

        /* per-factory RM cost list under "Nearest site cost": one line per factory, colour = vendor price vs that site */
        .pf-sites {
            margin-top: 4px;
            font-size: 10.5px;
            line-height: 1.35;
            text-align: left;
        }

        .pf-site {
            display: flex;
            justify-content: space-between;
            gap: 6px;
            padding: 1px 4px;
            border-radius: 3px;
            margin-bottom: 1px;
            white-space: nowrap;
        }

            .pf-site .pf-site-name {
                flex: 1 1 auto;
                overflow: hidden;
                text-overflow: ellipsis;
                color: #444;
            }

            .pf-site .pf-site-km {
                color: #888;
            }

            .pf-site .pf-site-cost {
                font-weight: 700;
                min-width: 48px;
                text-align: right;
            }

            .pf-site.is-low {
                background: #e9f7ef;
            }

                .pf-site.is-low .pf-site-cost {
                    color: #1e7e34;
                }
            /* site cheaper than the vendor's price */
            .pf-site.is-high {
                background: #fdecea;
            }

                .pf-site.is-high .pf-site-cost {
                    color: #c62828;
                }
            /* site costlier than the vendor's price */
            .pf-site.is-same {
                background: #f1f3f5;
            }

                .pf-site.is-same .pf-site-cost {
                    color: #495057;
                }

            .pf-site.is-na .pf-site-cost {
                color: #adb5bd;
                font-weight: 400;
            }

            .pf-site.is-nearest .pf-site-name::before {
                content: "\2605 ";
                color: #8a6d1f;
            }

        .pf-sites details summary {
            cursor: pointer;
            color: #1f4e79;
            font-size: 10.5px;
            padding: 1px 4px;
        }

            .pf-sites details summary::-webkit-details-marker {
                display: none;
            }

        .pf-site-diff {
            color: #888;
            font-weight: 400;
            margin-left: 3px;
        }

        .pf-sku-table .pf-c-act {
            width: 70px;
        }

        .pf-sku-table tbody tr.tlrowlight td {
            overflow: hidden;
            text-overflow: ellipsis;
        }

        /* the autocomplete flyouts (SKU, raw material) render inside the entry cells - never clip them.
               22-10-2026: the wrap itself scrolls horizontally again (the flyouts and select2 lists attach to the page body, not the wrap) */
        .pf-sku-table,
        .pf-sku-table .pf-entry-row td {
            overflow: visible !important;
        }

        .pf-section .pf-table-wrap {
            overflow-x: auto;
            padding-bottom: 4px;
        }


        .pf-sku-table .select2-container {
            width: 100% !important;
        }

        .pf-remove {
            border: none;
            color: #ffffff;
            background: #db3625;
            cursor: pointer;
            border-radius: 30px;
            width: 20px;
            height: 20px;
            padding: 0;
            font-size: 14px;
            line-height: 1;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            text-decoration: none !important;
        }

            .pf-remove:hover {
                background: #eb4533;
                color: #fff;
            }

        .pf-status-ok {
            color: #28a745;
        }

        .pf-status-bad {
            color: #dc3545;
        }

        /* ---------- Packaging accordion (pure CSS, checkbox based) ---------- */
        .pf-pack {
            border: 1px solid var(--pf-border);
            border-radius: 6px;
            margin-bottom: 6px;
            overflow: hidden;
        }

        .pf-toggle {
            display: none;
        }

        .pf-pack-head {
            position: relative;
            background: var(--pf-theme-light);
            border-left: 4px solid var(--pf-theme);
        }

        .pf-pack-label {
            display: grid;
            grid-template-columns: 1fr 1fr 150px;
            align-items: center;
            padding: 5px 10px;
            margin: 0;
            cursor: pointer;
            user-select: none;
            color: var(--pf-theme);
            transition: background-color .2s ease;
        }

            .pf-pack-label:hover {
                background: #dde7ee;
            }

        .pf-pack-name {
            display: flex;
            align-items: center;
            gap: 10px;
            font-weight: 700;
            font-size: 12.5px;
        }

        .pf-pack-total {
            font-weight: 700;
            font-size: 12.5px;
        }

        .pf-caret {
            display: inline-block;
            width: 0;
            height: 0;
            border-left: 5px solid transparent;
            border-right: 5px solid transparent;
            border-top: 6px solid var(--pf-theme);
            transform: rotate(-90deg);
            transition: transform .3s ease;
        }

        /* Save / remove sit outside the label so clicking them doesn't toggle the accordion */
        .pf-pack-actions {
            position: absolute;
            right: 6px;
            top: 50%;
            transform: translateY(-50%);
            display: flex;
            gap: 6px;
            align-items: center;
        }

            .pf-pack-actions .pf-btn {
                height: 22px;
                line-height: 20px;
                padding: 0 10px;
                font-size: 11.5px;
            }

        .pf-pack-body {
            display: grid;
            grid-template-rows: 0fr;
            opacity: 0;
            transition: grid-template-rows .35s ease, opacity .3s ease;
        }

        .pf-pack-inner {
            overflow: hidden;
            min-height: 0;
        }

        .pf-pack-content {
            padding: 6px;
            transform: translateY(-6px);
            transition: transform .35s ease;
        }

        .pf-toggle:checked + .pf-pack-head .pf-caret {
            transform: rotate(0);
        }

        .pf-toggle:checked ~ .pf-pack-body {
            grid-template-rows: 1fr;
            opacity: 1;
        }

            .pf-toggle:checked ~ .pf-pack-body .pf-pack-content {
                transform: translateY(0);
            }

        @media (prefers-reduced-motion: reduce) {
            .pf-pack-body, .pf-pack-content, .pf-caret, .pf-pack-label {
                transition: none;
            }
        }

        .pf-pack-table .pf-fixed-line td {
            background: #f3f6f8 !important;
        }

        .pf-pack-table tfoot tr.pf-sub td {
            font-weight: 500;
            background: #f8fafb;
            color: #444;
        }

        .pf-muted {
            font-weight: 400;
            font-size: 11px;
            color: #777;
        }

        .pf-fixed-grid {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            gap: 8px;
            margin-top: 8px;
        }

        /* 04-11-2026: a rate HO opened for revision (the only editable ones in a rate revision) */
        .pf .pf-open {
            background: #e6f4ea !important;
            border-color: #28a745 !important;
            box-shadow: 0 0 0 2px rgba(40, 167, 69, .18) !important;
        }

        /* 07-12-2026 MUKESH BHAGAT: rate differs from the last approved one - red = increased, blue = decreased (wins over pf-open) */
        .pf input.pf-chg-up { background: #fdecec !important; border: 2px solid #dc3545 !important; box-shadow: none !important; color: #b02a37 !important; font-weight: 700; }
        .pf input.pf-chg-down { background: #e8f1ff !important; border: 2px solid #0d6efd !important; box-shadow: none !important; color: #0a58ca !important; font-weight: 700; }
        .pf-chg-note { display: block; font-size: 11px; font-weight: 700; white-space: nowrap; }
        .pf-chg-note.up { color: #b02a37; }
        .pf-chg-note.down { color: #0a58ca; }
        /* 08-12-2026 MUKESH BHAGAT: "Last sent" column - its own note, and narrower columns so the raw material name keeps room */
        .pf-sent-note { display: block; font-size: 11px; font-weight: 700; white-space: nowrap; }
        .pf-sent-note.up { color: #b02a37; }
        .pf-sent-note.down { color: #0a58ca; }
        .pf-section.pf-has-sent .pf-sku-table { min-width: 940px; }
        .pf-section.pf-has-sent .pf-sku-table .pf-c-sup { width: 120px; }
        .pf-section.pf-has-sent .pf-sku-table .pf-c-ratio { width: 115px; }
        .pf-section.pf-has-sent .pf-sku-table .pf-c-price { width: 150px; }
        .pf-section.pf-has-sent .pf-sku-table .pf-c-last { width: 112px; }
        .pf-section.pf-has-sent .pf-sku-table .pf-c-site, .pf-section.pf-has-sent .pf-sku-table .pf-c-mat { width: 105px; }

        /* SKU price breakup under the Price column: RM cost + loss = SKU price */
        .pf-breakup {
            min-width: 132px;
            font-size: 11px;
            font-weight: 500;
            line-height: 1.5;
            white-space: nowrap;
        }

            .pf-breakup > div {
                display: flex;
                justify-content: space-between;
                gap: 8px;
            }

            .pf-breakup .pf-breakup-total {
                margin-top: 2px;
                padding-top: 2px;
                border-top: 1px solid var(--pf-border);
                font-weight: 700;
            }

        /* 02-11-2026: Processing fee, Margin % and Freight are common to every pack size - entered once, after the packs */
        .pf-common {
            margin-top: 10px;
            padding: 8px 10px;
            background: #fff;
            border: 1px solid var(--pf-border);
            border-left: 4px solid var(--pf-theme);
            border-radius: 6px;
        }

            .pf-common h5 {
                margin: 0 0 6px;
                font-size: 12.5px;
                font-weight: 700;
                color: var(--pf-theme);
            }

        .pf-common-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
            gap: 8px 14px;
        }

            .pf-common-grid .pf-md-cell {
                margin-top: 3px;
                padding: 3px 6px;
                background: #fff8e6;
                border-radius: 4px;
                font-size: 11px;
                color: #8a6d1f;
            }

                .pf-common-grid .pf-md-cell input {
                    width: 90px;
                    margin-left: 4px;
                }

        .pf-summary {
            display: flex;
            justify-content: flex-end;
            gap: 18px;
            margin-top: 8px;
            font-size: 12px;
            font-weight: 600;
            color: var(--pf-theme);
        }

        .pf-pack-pick { margin: 10px 0; }
        .pf-hide-empty:empty { display: none !important; }
        /* 07-12-2026 MUKESH BHAGAT: packs that cannot be changed (view / rate revision): no empty "+" row, no Action column (always the last cell), no how-to text */
        .pf-pack-locked .pf-line-entry, .pf-pack-locked .pf-pack-table tr > :last-child, .pf-pack-locked .pf-pack-pick .pf-label .pf-muted, .pf-pack-locked > .pf-hint { display: none !important; }
        .rm-module .pf input.pf-row-rate.field-invalid, .rm-module .pf input.pf-row-ratio.field-invalid { border: 2px solid #dc3545 !important; background: #fff1f2 !important; }
        .pf-pack-cbl input { margin-right: 5px; }
        .pf-pack-cbl label { font-weight: 600; cursor: pointer; margin-right: 20px; }
        .pf-add-pack {
            display: flex;
            column-gap: 8px;
            align-items: center;
            margin-top: 8px;
        }

            .pf-add-pack input[type=text] {
                width: 200px;
            }

        .pf-hint {
            font-size: 11px;
            color: #666;
            margin: 6px 0 0;
        }

        /* 03-12-2026: optional Supplier beside the raw material list, right aligned */
        .pf-supplier-row {
            display: flex;
            align-items: center;
            justify-content: flex-end;
            flex-wrap: wrap;
            gap: 8px;
            margin: 0 0 6px;
        }

            .pf-supplier-row .pf-label {
                margin: 0;
            }

            .pf-supplier-row .form-control,
            .pf-supplier-row .select2-container {
                width: 300px !important;
                max-width: 100%;
            }

        /* the footer bar centres whatever buttons are visible (one or several) */
        .pf-footer-bar .pf-actions {
            display: flex;
            align-items: center;
            justify-content: center;
            flex-wrap: wrap;
            gap: 8px;
            margin: 0;
            padding: 0 12px;
            text-align: center;
        }

        .pf-footer-bar {
            position: sticky;
            bottom: 0;
            z-index: 50;
            background: #fff;
            border-top: 1px solid #d9dee5;
            box-shadow: 0 -2px 8px rgba(0,0,0,.08);
            padding: 8px 0;
            margin-top: 12px;
        }

        /* 08-12-2026 MUKESH BHAGAT: last approved packaging, for comparison */
        .pf-pack-table .pf-lastc { width: 118px; color: #6c757d; font-size: 12px; white-space: nowrap; }
        .rm-module .pf .pf-pack-table th.pf-lastc { color: #fff; font-size: 11.5px; font-weight: 600; width: 130px; }
        .rm-module .pf .pf-pack-table td.pf-lastc { color: #3d4b57; font-size: 12.5px; font-weight: 600; }
        .rm-module .pf .pf-pack-table tfoot tr:last-child td.pf-lastc { color: var(--pf-theme); font-size: 13px; font-weight: 700; padding-top: 6px; padding-bottom: 6px; }
        .pf-pack-table td.pf-lastc .pf-muted { font-size: 12.5px; color: inherit; }
        .pf-depot { margin: 12px 0; padding: 8px 10px; border: 1px solid #cfd8e3; border-radius: 6px; background: #f4f6f8; font-size: 12px; }
        .pf-depot summary { cursor: pointer; font-weight: 600; }
        .pf-depot-table { margin-top: 6px; background: #fff; }
        /* 17-12-2026 MUKESH BHAGAT: depot multi-select after Shade + depot x pack freight input grid */
        .pf-fixed-block .pf-fixed-depots { grid-column: span 2; }
        .pf .select2-container--default .select2-selection--multiple { min-height: 30px; border: 1px solid #c4c4c4; border-radius: 4px; font-size: 12px; }
        .pf .select2-container--default .select2-selection--multiple .select2-selection__choice { margin-top: 3px; font-size: 11.5px; }
        .pf-depot-table th, .pf-depot-table td { vertical-align: top; }
        .pf-depot-table td.pf-dep-cell { min-width: 110px; }
        .pf-depot-table input.pf-dep-in { width: 100%; text-align: right; }
        .pf-dep-deliv { display: block; font-size: 11px; color: #375973; font-weight: 600; white-space: nowrap; margin-top: 2px; }
        .pf-dep-val { display: block; text-align: right; }
        .pf-matsel input { width: 16px; height: 16px; cursor: pointer; }
        .pf-matsel-bar { margin-bottom: 6px; }
        .pf-last-pack { margin: 0 0 10px; padding: 8px 10px; border: 1px solid #cfd8e3; border-radius: 6px; background: #f4f6f8; font-size: 12px; overflow-x: auto; }
        .pf-last-pack table { width: 100%; margin-top: 4px; border-collapse: collapse; background: #fff; }
        .pf-last-pack th, .pf-last-pack td { padding: 3px 8px; border: 1px solid #dde3ea; text-align: left; }
        .pf-last-pack th.r, .pf-last-pack td.r { text-align: right; }

        .pf-actions {
            text-align: center;
            margin-top: 10px;
        }

        /* 08-12-2026 MUKESH BHAGAT: Back is highlighted, same look as Product_Rate_Approval.aspx */
        .rm-module .pf-footer-bar .pf-back {
            padding-left: 24px;
            padding-right: 24px;
            border: 1px solid #375973 !important;
            background: #375973 !important;
            color: #fff !important;
            font-weight: 600;
        }

            .rm-module .pf-footer-bar .pf-back:hover {
                border-color: #2a465c !important;
                background: #2a465c !important;
            }

        @media (max-width: 768px) {
            .pf-head-grid, .pf-fixed-grid {
                grid-template-columns: 1fr;
            }

                .pf-head-grid.pf-ver-grid {
                    grid-template-columns: 1fr;
                }

            .pf-pack-label {
                grid-template-columns: 1fr auto;
                padding-right: 150px;
                gap: 8px;
            }
        }

        .select2-container--default .select2-selection--single .select2-selection__rendered {
            white-space: nowrap;
        }
    </style>
    <script type="text/javascript" src="Scripts/rm-status-confirm.js?v=<%= DateTime.Now.Ticks %>"></script>
    <script type="text/javascript" src="Scripts/FunctionValidator.js"></script>
    <script type="text/javascript" src="Scripts/ValidateFormulationMstr.js?time=<%= DateTime.Now.ToString("yyyy.MM.dd-HH.mm.ss.fff") %>"></script>
    <script type="text/javascript">
        /* Modified by MUKESH BHAGAT 18-Dec-2026: newer Edge / Chrome report fractional positions (e.g. y = 722.25). The Ajax Control Toolkit
           autocomplete then fails with "Sys.ArgumentOutOfRangeException: Value must be an integer" and the suggestion list never opens
           (raw material / product search). Round the position the toolkit asks for. */
        (function () {
            if (!window.Sys || !Sys.UI || !Sys.UI.Point || Sys.UI.Point.__pfRounded) { return; }
            var Old = Sys.UI.Point;
            var P = function (x, y) { this.x = Math.round(x); this.y = Math.round(y); };
            P.prototype = Old.prototype;
            P.__pfRounded = true;
            Sys.UI.Point = P;
        })();
        /* ---------- product / raw material autocomplete (same as pre-redesign page) ---------- */
        function setProductSearchState(isLocked) {
            var txtProduct = document.getElementById('txtProductSearch');
            var btnReset = document.getElementById('btnResetProduct');
            if (btnReset) { btnReset.disabled = !!isLocked; }
            if (txtProduct && isLocked) { txtProduct.setAttribute('readonly', 'readonly'); }
        }

        function onProductSelected(sender, e) {
            var value = e.get_value();
            var text = e.get_text();
            var values = value.split('|');            // productCode|sku_code
            document.getElementById('<%=hdnProductCode.ClientID%>').value = values[0];
                document.getElementById('<%=txtProductSearch.ClientID%>').value = text;
                document.getElementById('<%=hdnProductName.ClientID%>').value = text;
                document.getElementById('<%=hdnSkucode.ClientID%>').value = values.length > 1 ? values[1] : '';
                setProductSearchState(true);
                if (typeof clearProductValidation === 'function') { clearProductValidation(); }
                sender.get_element().value = text;
                __doPostBack('<%=btnProductPicked.UniqueID%>', '');   // reload the shade and pack lists of the supplier scope
            }

            function clearProductSelection() {
                document.getElementById('<%=hdnProductCode.ClientID%>').value = '';
                if (typeof clearProductValidation === 'function') { clearProductValidation(); }
            }

            function resetProductField() {
                var txtProduct = document.getElementById('txtProductSearch');
                if (txtProduct) { txtProduct.value = ''; txtProduct.disabled = false; txtProduct.removeAttribute('readonly'); }
                document.getElementById('<%=hdnProductCode.ClientID%>').value = '';
                document.getElementById('<%=hdnProductName.ClientID%>').value = '';
                document.getElementById('<%=hdnSkucode.ClientID%>').value = '';
                setProductSearchState(false);
                return false;
            }

            function syncProductResetButtonState() {
                var txtProduct = document.getElementById('txtProductSearch');
                var btnReset = document.getElementById('btnResetProduct');
                if (!txtProduct || !btnReset) { return; }
                btnReset.disabled = txtProduct.disabled || txtProduct.readOnly || txtProduct.getAttribute('readonly') === 'readonly';
            }

            function onRawMaterialSelected(sender, e) {
                document.getElementById('<%=txtrawmatid.ClientID%>').value = e.get_value();
                document.getElementById('<%=txtSearchText.ClientID%>').value = e.get_text();
                sender.get_element().value = e.get_text();
                if (typeof clearRawMaterialValidation === 'function') { clearRawMaterialValidation(); }
            }

            function clearRawMaterialSelection() {
                document.getElementById('<%=txtrawmatid.ClientID%>').value = '';
                if (typeof clearRawMaterialValidation === 'function') { clearRawMaterialValidation(); }
            }

            function resetRawMaterialField() {
                document.getElementById('<%=txtSearchText.ClientID%>').value = '';
                document.getElementById('<%=txtrawmatid.ClientID%>').value = '';
                if (typeof clearRawMaterialValidation === 'function') { clearRawMaterialValidation(); }
                return false;
            }

            /* ---------- numeric helpers (same rules as FormulationMatrix rate box) ---------- */
            function allowRateTwoDecimal(evt, control) {
                var charCode = evt.which ? evt.which : evt.keyCode;
                if (charCode === 8 || charCode === 9 || charCode === 13 || charCode === 37 || charCode === 39 || charCode === 46) { return true; }
                var charValue = String.fromCharCode(charCode);
                if (!/[0-9.]/.test(charValue)) { return false; }
                var value = control.value || "";
                if (charValue === ".") { return value.indexOf(".") === -1; }
                var dotIndex = value.indexOf(".");
                if (dotIndex !== -1) {
                    var decimals = value.substring(dotIndex + 1);
                    var hasSelection = control.selectionStart !== control.selectionEnd;
                    if (!hasSelection && control.selectionStart > dotIndex && decimals.length >= 2) { return false; }
                }
                return true;
            }

            function sanitizeRateTwoDecimal(control) {
                var value = (control.value || "").replace(/[^0-9.]/g, "");
                if (value.indexOf(".") !== -1) { var parts = value.split("."); value = parts[0] + "." + parts.slice(1).join(""); }
                var dotIndex = value.indexOf(".");
                if (dotIndex !== -1) { value = value.substring(0, dotIndex) + "." + value.substring(dotIndex + 1, dotIndex + 3); }
                control.value = value;
            }

            function formatRateTwoDecimal(control) {
                var value = (control.value || "").trim();
                if (value === "") { return; }
                var numValue = parseFloat(value);
                control.value = isNaN(numValue) ? "" : numValue.toFixed(2);
            }

            /* 04-11-2026: approving a rate revision needs the effective date (today or later) */
            function pfCheckEffective() {
                var t = document.getElementById('txtEffectiveFrom');
                if (!t) { return true; }                                   // not a rate revision: no date field on the page
                var v = document.getElementById('valEffective'), val = (t.value || '').trim();
                var today = new Date(); today.setHours(0, 0, 0, 0);
                var picked = val ? new Date(val + 'T00:00:00') : null;
                if (!picked) { t.classList.add('field-invalid'); if (v) { v.innerHTML = 'Enter the effective date.'; } t.focus(); return false; }
                if (picked < today) { t.classList.add('field-invalid'); if (v) { v.innerHTML = 'The effective date cannot be in the past.'; } t.focus(); return false; }
                t.classList.remove('field-invalid'); if (v) { v.innerHTML = ''; }
                return true;
            }

            /* 02-11-2026: HO standard formulation mode (HO, new page): raw materials + percentage only, no vendor / supplier / price */
            var PF_STD = <%= IsStdMode().ToString().ToLowerInvariant() %>;
            /* Modified by MUKESH BHAGAT 18-Dec-2026: true where a ticked pack with no entry is skipped on Submit (same rule as PackSkipActive in the code-behind) */
            var PF_SKIP = <%= PackSkipActive().ToString().ToLowerInvariant() %>;

            function validateAddStdRow() {
                var hasError = false;
                clearFormulationValidation();
                var lbl = document.getElementById('lblErrorMessage'); if (lbl) { lbl.innerHTML = ''; }
                var b = document.getElementById('ddlBrand');
                if (!b || b.value === '') { setFieldError('ddlBrand', 'valBrand', 'Please select Brand.', false); hasError = true; }
                var hp = document.getElementById('hdnProductCode');
                if (!hp || (hp.value || '').trim() === '') { setFieldError('txtProductSearch', 'valProduct', 'Please enter Product.', false); hasError = true; }
                clearFieldValidation('ddlShade', 'valShade');
                var sh = document.getElementById('ddlShade');
                if (sh && sh.options.length > 1 && sh.value === '') { setFieldError('ddlShade', 'valShade', 'Please select Shade.', false); hasError = true; }
                var tx = document.getElementById('txtSearchText'), id = document.getElementById('txtrawmatid');
                if (!tx || (tx.value || '').trim() === '') { setFieldError('txtSearchText', 'valSearchText', 'Please enter Raw Material.', false); hasError = true; }
                else if (!id || (id.value || '').trim() === '') { setFieldError('txtSearchText', 'valSearchText', 'Please select Raw Material from the list.', false); hasError = true; }
                var tr = document.getElementById('txtRatio');
                var ratio = parseFloat(((tr && tr.value) || '').trim());
                if (!tr || (tr.value || '').trim() === '') { setFieldError('txtRatio', 'valRatio', 'Please enter the percentage.', false); hasError = true; }
                else if (isNaN(ratio) || ratio <= 0) { setFieldError('txtRatio', 'valRatio', 'Percentage must be greater than 0.', false); hasError = true; }
                else if (Math.round((getVendorRawMatGridRatioTotal() + ratio) * 100) / 100 > 100) { setFieldError('txtRatio', 'valRatio', 'Total percentage should not be greater than 100%.', false); hasError = true; }
                if (hasError) { scrollToFirstInvalidField(); return false; }
                return rmConfirmPostback('btnAdd', 'add');
            }

            /* 21-12-2026: vendor picker of the HO formulation entry */
            function pfVenBoxes() { return document.querySelectorAll('#cblStdVendors input[type=checkbox]'); }
            function pfStdVen(on) {
                var c = pfVenBoxes();
                for (var i = 0; i < c.length; i++) { var td = c[i].closest('td'); if (!on || !td || td.style.display !== 'none') c[i].checked = on; }
                pfStdReady();
                return false;
            }
            function pfStdVenFilter() {
                var q = ((document.getElementById('pfStdVenFind') || {}).value || '').trim().toLowerCase(), c = pfVenBoxes();
                for (var i = 0; i < c.length; i++) {
                    var td = c[i].closest('td'); if (!td) continue;
                    td.style.display = (q === '' || td.innerText.toLowerCase().indexOf(q) >= 0) ? '' : 'none';
                }
                var h = document.getElementById('pfVenAllHint'); if (h) h.innerText = q === '' ? '' : ' (shown)';
            }
            function pfStdReady() {
                var box = document.getElementById('pfStdReady'); if (!box) return;
                var c = pfVenBoxes(), n = 0, i; for (i = 0; i < c.length; i++) if (c[i].checked) n++;
                var t = document.getElementById('pfStdVenTotal'); if (t) t.innerText = c.length;
                var cn = document.getElementById('pfStdVenCount'); if (cn) cn.innerText = n;
                var hp = document.getElementById('hdnProductCode'), prodOk = !!(hp && (hp.value || '').trim() !== '') && document.getElementById('ddlBrand').value !== '';
                var sh = document.getElementById('ddlShade'); var shOk = !(sh && sh.options.length > 1 && sh.value === '');
                var rows = 0, tot = 0; try { rows = pfGridRows().length; tot = getVendorRawMatGridRatioTotal(); } catch (e) { }
                var p100 = Math.round(tot * 100) / 100;
                function item(ok, okTxt, todoTxt) { return '<span class="' + (ok ? 'ok' : 'todo') + '">' + (ok ? '&#10003; ' + okTxt : '&#9675; ' + todoTxt) + '</span>'; }
                var html = item(prodOk && shOk, 'Product picked', 'Pick brand, product and shade (step 1)') +
                    item(rows > 0 && p100 === 100, rows + ' raw material(s), total 100 %', rows === 0 ? 'Add the raw materials (step 3)' : 'Total is ' + p100 + ' % - it must be 100 % (step 3)') +
                    item(n > 0, n + ' vendor(s) selected', 'Tick at least one vendor (step 4)');
                if (box.getAttribute('data-h') !== html) { box.setAttribute('data-h', html); box.innerHTML = html; }
                var b = document.getElementById('btnSaveStd'); if (b && n > 0) b.value = 'Save for ' + n + ' vendor' + (n === 1 ? '' : 's');
            }
            setInterval(pfStdReady, 700); document.addEventListener('change', function (e) { if (e.target && e.target.type === 'checkbox') pfStdReady(); });          /* the box does not exist yet when this script runs: pfStdReady returns when it is missing */

            /* Modified by MUKESH BHAGAT 23-Dec-2026: 'Start from' is a search box - matches are listed only after 3 letters are typed. The drop-down stays (hidden) and carries the value. */
            function pfCopyBox() {
                var sel = document.getElementById('ddlStdCopyFrom'); if (!sel || sel.getAttribute('data-pf')) return;
                sel.setAttribute('data-pf', '1'); sel.style.display = 'none';
                var wrap = document.createElement('div'); wrap.className = 'pf-copy-wrap';
                var box = document.createElement('input'); box.type = 'text'; box.id = 'pfCopyText'; box.className = 'form-control'; box.placeholder = 'Type 3+ letters'; box.autocomplete = 'off';
                var list = document.createElement('div'); list.className = 'pf-copy-list';
                wrap.appendChild(box); wrap.appendChild(list); sel.parentNode.insertBefore(wrap, sel);
                var o = sel.options[sel.selectedIndex];
                if (sel.selectedIndex > 0 && o.value !== '#NONE') { box.value = o.text; box.setAttribute('data-picked', '1'); }
                function pick(opt) { sel.value = opt.value; box.value = opt.text; box.setAttribute('data-picked', '1'); list.style.display = 'none'; }
                function matches() {
                    var q = box.value.replace(/^\s+|\s+$/g, '').toLowerCase(), r = [], i;
                    if (q.length < 3) return null;
                    for (i = 0; i < sel.options.length; i++) if (sel.options[i].value !== '#NONE' && sel.options[i].text.toLowerCase().indexOf(q) >= 0) r.push(sel.options[i]);
                    return r;
                }
                box.addEventListener('input', function () {
                    box.removeAttribute('data-picked'); list.innerHTML = '';
                    var r = matches(); if (r === null) { list.style.display = 'none'; return; }
                    r.forEach(function (opt) {
                        var d = document.createElement('div'); d.textContent = opt.text;
                        d.addEventListener('mousedown', function (e) { e.preventDefault(); pick(opt); });
                        list.appendChild(d);
                    });
                    if (!r.length) { var none = document.createElement('div'); none.className = 'pf-copy-none'; none.textContent = 'No formulation found for this product.'; list.appendChild(none); }
                    list.style.display = 'block';
                });
                box.addEventListener('keydown', function (e) {
                    if (e.key === 'Escape') list.style.display = 'none';
                    if (e.key !== 'Enter') return;
                    e.preventDefault(); var r = matches(); if (r && r.length && list.style.display === 'block') pick(r[0]);
                });
                box.addEventListener('blur', function () { list.style.display = 'none'; });
            }
            function pfCopyCheck() {
                var box = document.getElementById('pfCopyText'); if (!box || box.getAttribute('data-picked')) return true;
                box.focus(); box.placeholder = 'Type 3+ letters and pick from the list'; box.value = ''; return false;
            }
            setInterval(pfCopyBox, 500);

            function validateStdSave() {
                var hasError = false;
                clearFormulationValidation();
                var lbl = document.getElementById('lblErrorMessage'); if (lbl) { lbl.innerHTML = ''; }
                var b = document.getElementById('ddlBrand');
                if (!b || b.value === '') { setFieldError('ddlBrand', 'valBrand', 'Please select Brand.', false); hasError = true; }
                var hp = document.getElementById('hdnProductCode');
                if (!hp || (hp.value || '').trim() === '') { setFieldError('txtProductSearch', 'valProduct', 'Please enter Product.', false); hasError = true; }
                clearFieldValidation('ddlShade', 'valShade');
                var sh = document.getElementById('ddlShade');
                if (sh && sh.options.length > 1 && sh.value === '') { setFieldError('ddlShade', 'valShade', 'Please select Shade.', false); hasError = true; }
                var rows = pfGridRows(), bad = false;
                rows.forEach(function (x) { x.ratioEl.classList.remove('field-invalid'); if (x.ratio <= 0) { x.ratioEl.classList.add('field-invalid'); bad = true; } });
                if (rows.length === 0) { setGridFieldError('Please add at least one raw material.'); hasError = true; }
                else if (bad) { setGridFieldError('Every raw material needs a percentage greater than 0.'); hasError = true; }
                else if (getVendorRawMatGridRatioTotal() !== 100) { setGridFieldError('Total percentage should be equal 100%.'); hasError = true; }
                var vb = pfVenBoxes(), vn = 0; for (var vi = 0; vi < vb.length; vi++) if (vb[vi].checked) vn++;
                var vv = document.getElementById('valStdVendors'); if (vv) vv.innerText = '';
                if (vb.length > 0 && vn === 0) { if (vv) vv.innerText = 'Please tick at least one vendor.'; hasError = true; }
                if (hasError) { scrollToFirstInvalidField(); if (vv && vv.innerText) { vv.scrollIntoView({ block: 'center' }); } return false; }
                return rmConfirmPostback('btnSaveStd', 'submit');
            }

            /* ---------- section 1 validation (wraps ValidateFormulationMstr.js) ---------- */
            function validateAddRow() {
                if (PF_STD) { return validateAddStdRow(); }
                var shadeEl = document.getElementById('ddlShade');
                if (typeof clearFieldValidation === 'function') { clearFieldValidation('ddlShade', 'valShade'); }
                if (shadeEl && shadeEl.options.length > 1 && shadeEl.value === '') { setFieldError('ddlShade', 'valShade', 'Please select Shade.', true); return false; }   // only products that have shades need one
                /* 03-12-2026: Supplier is optional - no validation */
                var txtRate = document.getElementById('txtRate');
                var rate = parseFloat((txtRate.value || '').trim());
                if (typeof clearFieldValidation === 'function') { clearFieldValidation('txtRate', 'valRate'); }
                var ok = validateAddRawMaterial();          // returns false (shows confirm) or false on error
                if (document.querySelector('#valRatio:not(:empty), #valSearchText:not(:empty), #valBrand:not(:empty), #valVendor:not(:empty), #valProduct:not(:empty)')) {
                    return false;
                }
                if (isNaN(rate) || rate <= 0) {
                    setFieldError('txtRate', 'valRate', 'Please enter a valid Price greater than 0.', true);
                    return false;
                }
                return ok;
            }

            /* ---------- section 2: live totals ---------- */
            function pfNum(el) { var v = parseFloat((el && el.value ? el.value : '').toString().replace(/[^0-9.]/g, '')); return isNaN(v) ? 0 : v; }

            /* 02-11-2026: Processing fee, Margin % and Freight are common to all packs (inputs below the packs).
               07-12-2026 (as per HO's Excel): PER KG = (SKU price + packaging material / pack weight + processing per kg) x (1 + margin %) - discount per kg + freight per kg.
               Material is typed per pack, processing per kg; data-content = pack weight. Mirrors opc_sku_formulation_save (v35). */
            function pfCommonVals() {
                return { frt: pfNum(document.getElementById('txtComFreight')), disc: pfNum(document.getElementById('txtComDiscount')) };
            }
            /* packaging figures that differ from the last approved release: red = increased, blue = decreased, with the approved value under the box */
            function pfMarkBox(input, old, isNewLine) {
                if (!input) { return; }
                var note = input.parentNode.querySelector('.pf-chg-note');
                var diff = old === undefined ? 0 : Math.round((pfNum(input) - old) * 100) / 100;
                var up = diff > 0 || isNewLine, down = diff < 0;
                input.classList.toggle('pf-chg-up', up);
                input.classList.toggle('pf-chg-down', down);
                if (!note) { if (!up && !down) { return; } note = document.createElement('span'); input.parentNode.appendChild(note); }
                note.className = 'pf-chg-note' + (up ? ' up' : down ? ' down' : '');
                note.innerText = isNewLine ? 'New line' : (up || down) ? (up ? '▲' : '▼') + ' was ' + old.toFixed(2) : '';
            }
            function pfMarkPack(pack) {
                var h = document.getElementById('hdnLastPack');
                if (!h || !h.value) { return; }
                var map = JSON.parse(h.value), name = (pack.getAttribute('data-name') || '').trim().toLowerCase();
                if (map[name + '##proc'] === undefined) { return; }       // pack size that was not in the approved release
                pfMarkBox(pack.querySelector('input.pf-proc-in'), map[name + '##proc'], false);
                pfMarkBox(pack.querySelector('input.pf-margin-in'), map[name + '##margin'], false);
                pfMarkBox(pack.querySelector('input.pf-disc-in'), map[name + '##disc'], false);
                pfMarkBox(pack.querySelector('input.pf-frt-in'), map[name + '##frt'], false);
                pack.querySelectorAll('tr.pf-line').forEach(function (tr) {
                    var line = (tr.querySelector('input.pf-name').value || '').trim().toLowerCase(), old = map[name + '||' + line];
                    pfMarkBox(tr.querySelector('input.pf-amt'), old, line !== '' && old === undefined);
                });
            }
            function pfRecalcPack(pack) {
                pfMarkPack(pack);
                var skuPrice = parseFloat(document.getElementById('hdnSkuPrice').value) || 0;
                var c = pfCommonVals();
                var material = 0;
                pack.querySelectorAll('input.pf-amt').forEach(function (i) { material += pfNum(i); });
                var content = parseFloat(pack.getAttribute('data-content')) || 0;
                var proc = pfNum(pack.querySelector('input.pf-proc-in')), pct = pfNum(pack.querySelector('input.pf-margin-in'));
                var materialKg = content > 0 ? material / content : 0;
                var base = skuPrice + materialKg + proc;
                var marginExact = base * pct / 100, marginAmt = Math.round(marginExact * 100) / 100;
                var freight = content > 0 ? c.frt : 0;
                var total = Math.round((base + marginExact - c.disc + freight) * 100) / 100;
                /* 17-12-2026 (FORMULATION_VR2): no margin; per-pack Discount (deducted) and Freight Cost (added), Rs per kg.
                   total = base - discount + freight - identical to opc_sku_formulation_save_vr2 and the mail. The old formula above runs only when the pack has no discount box (switch N). */
                var discIn = pack.querySelector('input.pf-disc-in'), frtIn = pack.querySelector('input.pf-frt-in');
                if (discIn) {
                    /* 17-12-2026 (depot freight addendum): the per-pack Freight Cost box is gone - freight is entered per depot x pack in "Location-wise freight".
                       total = base - discount (pch_freight_amt is saved as 0).
                    var disc = pfNum(discIn), frt = content > 0 ? pfNum(frtIn) : 0;
                    total = Math.round((base - disc + frt) * 100) / 100; */
                    var disc = pfNum(discIn), frt = 0;
                    total = Math.round((base - disc) * 100) / 100;
                    marginAmt = 0; freight = frt;
                    pack.setAttribute('data-base', base.toFixed(4));
                    discIn.classList.toggle('field-invalid', Math.round(disc * 10000) / 10000 > Math.round(base * 10000) / 10000);
                }
                pack.querySelectorAll('.pf-discount-amt').forEach(function (s) { s.innerText = c.disc.toFixed(2); });
                pack.querySelectorAll('.pf-skupack-amt').forEach(function (s) { s.innerText = skuPrice.toFixed(2); });
                pack.querySelectorAll('.pf-material-pack').forEach(function (s) { s.innerText = material.toFixed(2); });
                pack.querySelectorAll('.pf-material-amt').forEach(function (s) { s.innerText = materialKg.toFixed(2); });
                pack.querySelectorAll('.pf-margin-amt').forEach(function (s) { s.innerText = marginAmt.toFixed(2); });
                pack.querySelectorAll('.pf-freight-amt').forEach(function (s) { s.innerText = freight.toFixed(2); });
                pack.querySelectorAll('.pf-pack-total').forEach(function (s) { s.innerText = 'Price \u20B9 ' + total.toFixed(2) + ' / kg'; });
                pack.querySelectorAll('.pf-total-amt').forEach(function (s) { s.innerText = total.toFixed(2); });
                pack.setAttribute('data-packfrt', (discIn ? freight : 0).toFixed(4));   /* 17-12-2026 QA fix: the depot table must not count the pack's own freight twice */
            }
            function pfRecalc(el) {       // any amount / common charge changed: every pack is recalculated (cheap, and the common values affect all of them)
                document.querySelectorAll('.pf-pack').forEach(pfRecalcPack);
                pfRecalcDepot();
            }
            /* 17-12-2026 (A3, read-only table) - replaced by the depot x pack freight INPUT grid below (pfDepotRecalc); kept for history:
            function pfRecalcDepot() {
                document.querySelectorAll('.pf-depcell').forEach(function (cell) {
                    var name = (cell.getAttribute('data-pack') || '').trim().toLowerCase(), tr = cell.closest('tr'), frt = parseFloat(tr ? tr.getAttribute('data-frt') : '0') || 0, tot = null;
                    document.querySelectorAll('.pf-pack').forEach(function (p) { if ((p.getAttribute('data-name') || '').trim().toLowerCase() === name) { var t = p.querySelector('.pf-total-amt'); tot = t ? parseFloat(t.innerText) - (parseFloat(p.getAttribute('data-packfrt')) || 0) : null; } });
                    cell.innerText = tot === null || isNaN(tot) ? '-' : (Math.round((tot + frt) * 100) / 100).toFixed(2);
                });
            } */
            function pfRecalcDepot() { pfDepotRecalc(); }

            /* ---------- 17-12-2026 MUKESH BHAGAT: depot-wise freight (Rs per kg) per pack size ----------
               Depots are picked in #pfDepotSel (select2, after Shade); the grid below is built here: rows = selected depots, columns = ticked pack sizes.
               State lives in the hidden field hdnDepotFreight = {"d":[depot codes],"c":{"CODE|pack lower":"1.2500"}} so typed values survive postbacks,
               ticking / un-ticking a pack and adding / removing a depot. Delivered price per kg = pack price per kg (base - discount) + the depot's freight.
               window.PF_DEPOT = { on, edit, list:[{c,n,s,f}], la:{"CODE|pack lower":"1.2500"}, hasLa } is written by the server. */
            function pfDepD() { var D = window.PF_DEPOT; return D && D.on ? D : null; }
            function pfDepState() {
                var s = { d: [], c: {} }, h = document.getElementById('hdnDepotFreight');
                try { if (h && h.value) { var o = JSON.parse(h.value); if (o && o.d) { s.d = o.d; } if (o && o.c) { s.c = o.c; } } } catch (e) { }
                return s;
            }
            function pfDepSave(s) { var h = document.getElementById('hdnDepotFreight'); if (h) { h.value = JSON.stringify(s); } }
            function pfDepFmt4(v) { v = (v === undefined || v === null ? '' : String(v)).trim(); if (v === '') { return ''; } var n = parseFloat(v); return isNaN(n) ? '?' : n.toFixed(4); }
            function pfDepShow(v) {      // 2 to 4 decimals as typed
                var n = parseFloat(v); if (isNaN(n)) { return ''; }
                var dp = (String(n).split('.')[1] || '').length; return n.toFixed(Math.min(4, Math.max(2, dp)));
            }
            function pfDepEsc(t) { return String(t).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;'); }
            function pfDepPacks() {
                var a = [];
                document.querySelectorAll('.pf-pack').forEach(function (p) { var n = (p.getAttribute('data-name') || '').trim(); if (n !== '') { a.push({ name: n, key: n.toLowerCase() }); } });
                return a;
            }
            function pfDepotRender() {
                var D = pfDepD(), box = document.getElementById('pfDepotGrid'); if (!D || !box) { return; }
                var st = pfDepState(), packs = pfDepPacks(), rows = [], i;
                D.list.forEach(function (x) { if (st.d.indexOf(x.c) >= 0) { rows.push(x); } });
                if (rows.length === 0) { box.innerHTML = '<p class="pf-muted" style="margin:6px 0;">' + (D.edit ? 'Select the depots above (after Shade); their freight is entered here for every pack size.' : 'No depot freight has been entered for this formulation.') + '</p>'; return; }
                if (packs.length === 0) { box.innerHTML = '<p class="pf-muted" style="margin:6px 0;">Tick the pack sizes in Packaging cost: the freight is entered here for every depot and pack size.</p>'; return; }
                var changed = false, h = '<div class="pf-table-wrap"><table class="pf-table pf-depot-table"><thead><tr><th>Depot</th><th>State</th>';
                packs.forEach(function (p) { h += '<th class="pf-right">' + pfDepEsc(p.name) + ' <span class="pf-muted" style="color:inherit;font-weight:400;">&#8377; per kg</span></th>'; });
                h += '</tr></thead><tbody>';
                rows.forEach(function (x) {
                    h += '<tr><td>' + pfDepEsc(x.c + ' - ' + x.n) + '</td><td>' + pfDepEsc(x.s || '') + '</td>';
                    packs.forEach(function (p) {
                        var k = x.c + '|' + p.key;
                        if (D.edit && !(k in st.c)) { st.c[k] = (x.f === null || x.f === undefined || x.f === '') ? '' : pfDepShow(x.f); changed = true; }      // new depot: its default freight (unit_depot_freight_dtls), editable
                        var v = (k in st.c) ? String(st.c[k]) : '';
                        h += '<td class="pf-dep-cell" data-k="' + pfDepEsc(k) + '" data-v="' + pfDepEsc(v) + '">';
                        h += D.edit ? '<input type="text" class="pf-num pf-dep-in" maxlength="10" inputmode="decimal" autocomplete="off" placeholder="0.00" value="' + pfDepEsc(v) + '" />'
                                    : '<span class="pf-dep-val">' + (v === '' ? '-' : pfDepEsc(pfDepShow(v))) + '</span>';
                        h += '<span class="pf-chg-note"></span><span class="pf-dep-deliv">-</span></td>';
                    });
                    h += '</tr>';
                });
                h += '</tbody></table></div>';
                box.innerHTML = h;
                if (changed) { pfDepSave(st); }
                pfDepotRecalc();
            }
            /* delivered price per cell (live) + "was" marker against the last approved release */
            function pfDepotRecalc() {
                var D = pfDepD(), box = document.getElementById('pfDepotGrid'); if (!D || !box) { return; }
                var totals = {};
                document.querySelectorAll('.pf-pack').forEach(function (p) { var t = p.querySelector('.pf-total-amt'); totals[(p.getAttribute('data-name') || '').trim().toLowerCase()] = t ? parseFloat(t.innerText) : NaN; });
                box.querySelectorAll('td.pf-dep-cell').forEach(function (td) {
                    var k = td.getAttribute('data-k'), pack = k.substring(k.indexOf('|') + 1), inp = td.querySelector('input'), v = inp ? inp.value : td.getAttribute('data-v');
                    var n = parseFloat(v), tot = totals[pack], dl = td.querySelector('.pf-dep-deliv'), note = td.querySelector('.pf-chg-note');
                    dl.innerText = (isNaN(n) || isNaN(tot) || n < 0) ? '-' : 'Delivered ₹ ' + (Math.round((tot + n) * 100 + 1e-7) / 100).toFixed(2);
                    var up = false, down = false, txt = '';
                    if (!isNaN(n) && n >= 0 && D.hasLa) {
                        if (D.la && (k in D.la)) {
                            var old = parseFloat(D.la[k]), diff = Math.round((n - old) * 10000) / 10000;
                            if (diff > 0) { up = true; } else if (diff < 0) { down = true; }
                            if (up || down) { txt = (up ? '▲' : '▼') + ' was ' + pfDepShow(old); }
                        } else { up = true; txt = 'New'; }
                    }
                    if (inp) { inp.classList.toggle('pf-chg-up', up); inp.classList.toggle('pf-chg-down', down); }
                    note.className = 'pf-chg-note' + (up ? ' up' : down ? ' down' : '');
                    note.innerText = txt;
                });
            }
            function pfDepotPicked() {
                var sel = document.getElementById('pfDepotSel'), st = pfDepState(), d = [];
                if (!sel) { return; }
                for (var i = 0; i < sel.options.length; i++) { if (sel.options[i].selected) { d.push(sel.options[i].value); } }
                st.d = d; pfDepSave(st);
                var v = document.getElementById('valDepot'); if (v) { v.innerText = ''; }
                pfDepotRender();
            }
            function pfDepotInit() {
                var D = pfDepD(), box = document.getElementById('pfDepotGrid'), sel = document.getElementById('pfDepotSel'); if (!D || !box) { return; }
                if (sel) { if (window.jQuery) { window.jQuery(sel).on('change', pfDepotPicked); } else { sel.addEventListener('change', pfDepotPicked); } }
                box.addEventListener('input', function (e) {
                    var t = e.target; if (!t || !t.classList.contains('pf-dep-in')) { return; }
                    var v = (t.value || '').replace(/[^0-9.]/g, ''), p = v.indexOf('.');
                    if (p >= 0) { v = v.substring(0, p + 1) + v.substring(p + 1).replace(/\./g, '').substring(0, 4); }
                    if (v !== t.value) { t.value = v; }
                    var st = pfDepState(); st.c[t.parentNode.getAttribute('data-k')] = v; pfDepSave(st);
                    t.classList.remove('field-invalid'); pfDepotRecalc();
                });
                box.addEventListener('focusout', function (e) {
                    var t = e.target; if (!t || !t.classList.contains('pf-dep-in')) { return; }
                    var v = (t.value || '').trim(); if (v === '') { return; }
                    var f = pfDepShow(v); if (f !== '' && f !== t.value) { t.value = f; var st = pfDepState(); st.c[t.parentNode.getAttribute('data-k')] = f; pfDepSave(st); pfDepotRecalc(); }
                });
                pfDepotRender();
            }
            /* Modified by MUKESH BHAGAT 18-Dec-2026: a pack is ENTERED when a material line amount, processing fee, discount or the freight of any selected depot for that pack is above 0
               (same rule as PackEntered in the code-behind). Where PF_SKIP is false every pack counts. A pending 'new line' box that was not added with Add is ignored, as on the server. */
            function pfPackEntered(pack) {
                if (!PF_SKIP) { return true; }
                var pos = function (el) { var n = el ? parseFloat((el.value || '').toString().replace(/[^0-9.\-]/g, '')) : 0; return !isNaN(n) && n > 0; };
                if (pos(pack.querySelector('input.pf-proc-in')) || pos(pack.querySelector('input.pf-disc-in'))) { return true; }
                var any = false;
                pack.querySelectorAll('tr.pf-line input.pf-amt').forEach(function (i) { if (pos(i)) { any = true; } });
                if (any) { return true; }
                var D = pfDepD();
                if (D) {
                    var st = pfDepState(), key = (pack.getAttribute('data-name') || '').trim().toLowerCase();
                    st.d.forEach(function (c) { var v = parseFloat(st.c[c + '|' + key]); if (!isNaN(v) && v > 0) { any = true; } });
                }
                return any;
            }
            function pfEnteredPacks() { var a = []; document.querySelectorAll('.pf-pack').forEach(function (p) { if (pfPackEntered(p)) { a.push(p); } }); return a; }
            function pfEnteredPackKeys() { var o = {}; pfEnteredPacks().forEach(function (p) { o[(p.getAttribute('data-name') || '').trim().toLowerCase()] = true; }); return o; }
            /* every selected depot needs a freight (0 or more, up to 4 decimals) for every ticked pack size */
            function pfDepotValidate() {
                var D = pfDepD(), box = document.getElementById('pfDepotGrid'); if (!D || !D.edit || !box) { return true; }
                var bad = null, n = 0, live = pfEnteredPackKeys();      /* 18-12-2026: packs with no entry are skipped on save - their cells are not checked */
                box.querySelectorAll('input.pf-dep-in').forEach(function (i) {
                    i.classList.remove('field-invalid');
                    var kk = i.parentNode.getAttribute('data-k') || ''; if (!live[kk.substring(kk.indexOf('|') + 1)]) { return; }
                    var v = (i.value || '').trim(), x = parseFloat(v);
                    if (v === '' || isNaN(x) || x < 0 || x > 99999.9999) { i.classList.add('field-invalid'); n++; if (!bad) { bad = i; } }
                });
                if (bad) {
                    bad.scrollIntoView({ behavior: 'smooth', block: 'center' });
                    rmFailValidation('Location-wise freight: enter the freight (₹ per kg, 0 or more) for every selected depot and pack size. ' + n + ' box(es) are empty or wrong - marked in red.');
                    return false;
                }
                return true;
            }
            /* canonical text of the depot freight - same as DepotSnapshot() in the code-behind */
            function pfDepotSnapshot() {
                var D = pfDepD(); if (!D) { return ''; }
                var st = pfDepState(), codes = [], s = 'Z', live = pfEnteredPackKeys(), packs = pfDepPacks().filter(function (p) { return !!live[p.key]; });      /* 18-12-2026: entered packs only */
                st.d.forEach(function (c) { if (codes.indexOf(c) < 0) { codes.push(c); } });
                codes.sort();
                codes.forEach(function (c) { packs.forEach(function (p) { s += c + '|' + p.name + '|' + pfDepFmt4(st.c[c + '|' + p.key]) + ';'; }); });
                return s;
            }
            /* 17-12-2026 (A5): HO ticks the raw materials to send to the Material Dept */
            function pfMatCount() {
                var n = document.querySelectorAll('#gvVendorRawMat .pf-matsel input:checked').length;
                document.querySelectorAll('.pf-matsel-count').forEach(function (s) { s.innerText = n; });
                return n;
            }
            function pfMatAll(on) {
                document.querySelectorAll('#gvVendorRawMat .pf-matsel input[type=checkbox]').forEach(function (c) { c.checked = on; });
                pfMatCount();
                return false;
            }
            /* 17-12-2026 (A4): HO MAIN opens a renegotiation of the approved price */
            function pfShowRenego() {
                var p = document.getElementById('pnlRenegoOpen');
                if (p) { p.style.display = 'block'; p.scrollIntoView({ behavior: 'smooth', block: 'center' }); var r = document.getElementById('txtRenegoReason'); if (r) { r.focus(); } }
                return false;
            }
            function pfRenegoCheck() {
                var r = document.getElementById('txtRenegoReason'), v = document.getElementById('valRenego');
                if (v) { v.innerText = ''; }
                if (!r || (r.value || '').trim() === '') { if (v) { v.innerText = 'Enter the reason for the renegotiation.'; } if (r) { r.focus(); } return false; }
                var e = document.getElementById('txtRenegoEffective');
                if (e && e.value) { var t = new Date(); var today = t.getFullYear() + '-' + ('0' + (t.getMonth() + 1)).slice(-2) + '-' + ('0' + t.getDate()).slice(-2); if (e.value < today) { if (v) { v.innerText = 'The effective date cannot be in the past.'; } return false; } }
                return true;
            }

            function pfToggle(cb, key) {
                document.getElementById('hdnOpenPack').value = cb.checked ? key : '';
            }

            /* entry line of a pack: both fields required before the Add postback */
            function validateNewLine(btn) {
                var tr = btn.closest('tr'), n = tr.querySelector('.pf-new-name'), a = tr.querySelector('input.pf-new-amt'), ok = true;
                if ((n.value || '').trim() === '') { n.classList.add('field-invalid'); ok = false; }
                if ((a.value || '').trim() === '' || isNaN(parseFloat(a.value))) { a.classList.add('field-invalid'); ok = false; }
                if (!ok) { n.focus(); }
                return ok;
            }

            /* pack list: ticking a size adds its pack, un-ticking removes it (confirmed when the pack exists); the hidden button posts the change */
            function pfPackPick(ev) {
                var t = ev.target || ev.srcElement;
                if (!t || t.tagName !== 'INPUT' || t.type !== 'checkbox') { return true; }
                var lbl = t.parentNode.querySelector('label[for="' + t.id + '"]'), name = lbl ? lbl.innerText.trim() : '';
                if (!t.checked) {
                    var has = false;
                    document.querySelectorAll('.pf-pack').forEach(function (p) { if ((p.getAttribute('data-name') || '').trim().toLowerCase() === name.toLowerCase()) { has = true; } });
                    if (has && !confirm('Remove the ' + name + ' packaging and everything entered in it?')) { t.checked = true; return true; }
                }
                document.getElementById('btnSyncPacks').click();
                return true;
            }

            /* every pack must have complete lines and a margin between 0 and 100; packs are saved with the formulation */
            function validateAllPacks() {
                var ok = true, firstBad = null;
                document.querySelectorAll('.pf-pack').forEach(function (pack) {
                    if (!pfPackEntered(pack)) { return; }      /* 18-12-2026: a pack with no entry is skipped on save - not validated */
                    pack.querySelectorAll('.field-invalid').forEach(function (e) { e.classList.remove('field-invalid'); });
                    var bad = false;
                    pack.querySelectorAll('tr.pf-line').forEach(function (tr) {
                        var name = tr.querySelector('input.pf-name'), amt = tr.querySelector('input.pf-amt');
                        var nEmpty = (name.value || '').trim() === '', aEmpty = (amt.value || '').trim() === '' || isNaN(parseFloat(amt.value));
                        if (nEmpty && aEmpty) { return; }           // blank line is ignored on save
                        if (nEmpty) { name.classList.add('field-invalid'); bad = true; }
                        if (aEmpty) { amt.classList.add('field-invalid'); bad = true; }
                    });
                    if (bad) { ok = false; if (!firstBad) { firstBad = pack; } }
                });
                /* 17-12-2026: discount must not exceed the price before discount (same rule as the procedure) */
                var badDisc = null;
                document.querySelectorAll('.pf-pack').forEach(function (pack) {
                    if (!pfPackEntered(pack)) { return; }
                    var d = pack.querySelector('input.pf-disc-in'); if (!d) { return; }
                    var base = parseFloat(pack.getAttribute('data-base')) || 0;
                    if (!badDisc && Math.round(pfNum(d) * 10000) / 10000 > Math.round(base * 10000) / 10000) { badDisc = d; }
                });
                if (badDisc) {
                    badDisc.classList.add('field-invalid'); badDisc.scrollIntoView({ behavior: 'smooth', block: 'center' });
                    rmFailValidation('Discount is more than the price of the pack.');
                    return false;
                }
                var badMar = null;
                document.querySelectorAll('.pf-pack input.pf-margin-in').forEach(function (m) { m.classList.remove('field-invalid'); if (!badMar && pfNum(m) > 100) { badMar = m; } });
                if (badMar) {
                    badMar.classList.add('field-invalid'); badMar.scrollIntoView({ behavior: 'smooth', block: 'center' });
                    rmFailValidation('Margin must be between 0 and 100 %.');
                    return false;
                }
                if (!ok) {
                    var cb = firstBad.querySelector('input.pf-toggle'); if (cb) { cb.checked = true; }
                    firstBad.scrollIntoView({ behavior: 'smooth', block: 'center' });
                    rmFailValidation('Packaging cost: please fill Cost name and Amount for every line.');
                }
                return ok;
            }

            /* ---------- inline editing of ratio / price in the grid (overrides the span-based helpers of ValidateFormulationMstr.js) ---------- */
            function pfGridRows() {
                var rows = [];
                document.querySelectorAll('#gvVendorRawMat tbody tr.tlrowlight').forEach(function (tr) {
                    var r = tr.querySelector('input.pf-row-ratio'), p = tr.querySelector('input.pf-row-rate');      // standard (HO) mode has no price column
                    if (r) { rows.push({ tr: tr, ratio: pfNum(r), rate: p ? pfNum(p) : 0, ratioEl: r, rateEl: p }); }
                });
                return rows;
            }
            function getVendorRawMatGridRatioTotal() {
                var t = 0; pfGridRows().forEach(function (x) { t += x.ratio; }); return Math.round(t * 100) / 100;
            }
            /* colours a rate that differs from the "Last approved" column and shows by how much */
            function pfMarkChange(x) {
                var la = x.tr.querySelector('.pf-last-val'), note = x.tr.querySelector('.pf-chg-note');
                if (!la || !note || !x.rateEl) { return; }
                var old = parseFloat(la.innerText), diff = !isNaN(old) && x.rate > 0 ? Math.round((x.rate - old) * 100) / 100 : 0;
                x.rateEl.classList.toggle('pf-chg-up', diff > 0);
                x.rateEl.classList.toggle('pf-chg-down', diff < 0);
                note.className = 'pf-chg-note' + (diff > 0 ? ' up' : diff < 0 ? ' down' : '');
                note.innerText = diff === 0 ? '' : (diff > 0 ? '▲ +' : '▼ -') + Math.abs(diff).toFixed(2) + (old > 0 ? ' (' + Math.abs(diff / old * 100).toFixed(1) + '%)' : '');
            }
            function pfGridRecalc() {
                var total = 0, sku = 0;
                pfGridRows().forEach(function (x) {      // rate is per kg of the raw material: its cost in 1 kg of finished good = ratio % x rate
                    var cost = x.ratio * x.rate / 100;
                    total += x.ratio; sku += cost;
                    var c = x.tr.querySelector('.pf-row-cost');
                    if (c) { c.innerText = x.rate > 0 ? x.ratio + '% = ₹ ' + cost.toFixed(4) : ''; }
                    pfMarkChange(x);
                });
                var rawSum = sku;                                 // raw material cost before loss
                sku = sku * (1 + pfLoss() / 100);                 // process loss % is added to the SKU price
                var skuExact = Math.round(sku * 10000) / 10000;      // kept to 4 decimals for the pack totals
                total = Math.round(total * 100) / 100; sku = Math.round(sku * 100) / 100;
                var lt = document.getElementById('lblRatioTotal'), ls = document.getElementById('lblRatioStatus'), lp = document.getElementById('lblSkuPrice');
                var raw = Math.round(rawSum * 100) / 100, lossAmt = Math.round((sku - raw) * 100) / 100, lr = document.getElementById('lblRmCost'), la = document.getElementById('lblLossAmt'), lx = document.getElementById('lblLossText');
                if (lr) { lr.innerText = raw.toFixed(2); }
                if (la) { la.innerText = lossAmt.toFixed(2); }
                if (lx) { lx.innerText = pfLoss() > 0 ? '(' + pfLoss() + '%)' : ''; }
                if (lt) { lt.innerText = total.toFixed(2) + '%'; }
                if (ls) { ls.innerText = total > 100 ? 'Exceed 100%' : (total === 100 ? '= 100%' : 'Within 100%'); ls.className = total > 100 ? 'pf-status-bad' : 'pf-status-ok'; }
                if (lp) { lp.innerText = sku.toFixed(2); }
                document.getElementById('hdnSkuPrice').value = skuExact.toFixed(4);
                pfRecalc();
            }
            function pfLoss() { var l = document.getElementById('txtLossPct'); return l ? pfNum(l) : 0; }
            function pfLossChanged(el) {
                el.classList.remove('field-invalid');
                var h = document.getElementById('hdnLossPct'); if (h) { h.value = (el.value || '').trim(); }
                pfGridRecalc();
            }
            function updateVendorRawMatRatioTotal() { pfGridRecalc(); }
            function validateFormulationSubmit() {
                var hasError = false, rows = pfGridRows(), lblErrorMessage = document.getElementById('lblErrorMessage');
                clearFormulationValidation();
                if (lblErrorMessage) { lblErrorMessage.innerHTML = ''; }
                var ddlBrand = document.getElementById('ddlBrand'), ddlvendor = document.getElementById('ddlvendor'), hdnProductCode = document.getElementById('hdnProductCode');
                if (!ddlBrand || ddlBrand.value === '') { setFieldError('ddlBrand', 'valBrand', 'Please select Brand.', false); hasError = true; }
                if (currentVendorUnit() === '') { setFieldError('ddlvendor', 'valVendor', 'Please select Vendor.', false); hasError = true; }
                if (!hdnProductCode || hdnProductCode.value.trim() === '') { setFieldError('txtProductSearch', 'valProduct', 'Please enter Product.', false); hasError = true; }
                var shadeSel = document.getElementById('ddlShade');
                clearFieldValidation('ddlShade', 'valShade');
                if (shadeSel && shadeSel.options.length > 1 && shadeSel.value === '') { setFieldError('ddlShade', 'valShade', 'Please select Shade.', false); hasError = true; }
                /* 03-12-2026: Supplier is optional - no validation */
                var lossEl = document.getElementById('txtLossPct');
                if (lossEl && (pfLoss() < 0 || pfLoss() > 100)) { lossEl.classList.add('field-invalid'); rmFailValidation('Loss % must be between 0 and 100.'); hasError = true; }
                rows.forEach(function (x) { x.ratioEl.classList.remove('field-invalid'); x.rateEl.classList.remove('field-invalid'); });
                var bad = false;
                rows.forEach(function (x) { if (x.ratio <= 0) { x.ratioEl.classList.add('field-invalid'); bad = true; } if (x.rate <= 0) { x.rateEl.classList.add('field-invalid'); bad = true; } });
                var gridMsg = '';      /* 07-12-2026 MUKESH BHAGAT: grid errors also open the red popup, so they cannot be missed */
                if (rows.length === 0) { gridMsg = 'Please enter at least one record in the grid.'; }
                else if (bad) { gridMsg = 'Every raw material needs a Consumption Ratio and a Price greater than 0.'; }
                else if (getVendorRawMatGridRatioTotal() !== 100) { gridMsg = 'Total Consumption Ratio should be equal 100%.'; }
                if (gridMsg !== '') { setGridFieldError(gridMsg); hasError = true; }
                if (hasError) {
                    scrollToFirstInvalidField();
                    var firstBad = document.querySelector('#gvVendorRawMat input.field-invalid');
                    if (firstBad) { firstBad.scrollIntoView({ block: 'center' }); }
                    if (gridMsg !== '') { rmFailValidation(bad ? pfMissingText(rows) : gridMsg); }
                    return false;
                }
                return rmConfirmPostback('btnSubmit', 'submit');
            }

            /* names the raw materials whose price (or ratio) is still empty / 0; the first 5 by name */
            function pfMissingText(rows) {
                var names = [], priceOnly = true;
                rows.forEach(function (x) {
                    if (x.ratio > 0 && x.rate > 0) { return; }
                    if (x.ratio <= 0) { priceOnly = false; }
                    var l = x.tr.querySelector("[id*='lblRawMatName']");
                    names.push(l ? l.textContent.trim() : 'row ' + (rows.indexOf(x) + 1));
                });
                var list = names.slice(0, 5).join(', ') + (names.length > 5 ? ' and ' + (names.length - 5) + ' more' : '');
                return (priceOnly ? 'Please enter the Price for ' : 'Please enter the Ratio and Price for ') + names.length + ' raw material(s): ' + list + '. The boxes are marked in red.';
            }

            /* canonical text of the data - must stay in sync with BuildSnapshot() in the code-behind */
            function f2(v) { var n = parseFloat((v || '').toString().replace(/[^0-9.\-]/g, '')); return (isNaN(n) ? 0 : n).toFixed(2); }
            function buildSnapshot() {
                var s = '';
                document.querySelectorAll('#gvVendorRawMat tbody tr.tlrowlight').forEach(function (tr) {
                    var code = tr.querySelector("input[id$='hdnRawMatCode']"), ratio = tr.querySelector('input.pf-row-ratio'), rate = tr.querySelector('input.pf-row-rate'), sup = tr.querySelector('input.pf-row-sup');
                    if (code) { s += code.value.trim() + '|' + f2(ratio ? ratio.value : '') + '|' + f2(rate ? rate.value : '') + '|' + (sup ? (sup.value || '').trim() : '') + ';'; }
                });
                var supSnap = document.getElementById('ddlSupplier');
                var cf = document.getElementById('txtComFreight');
                var cd = document.getElementById('txtComDiscount');
                s += 'L' + f2(pfLoss()) + 'S' + (supSnap ? (supSnap.value || '') : '') + 'F' + f2(cf ? cf.value : '') + 'D' + f2(cd ? cd.value : '') + '#';
                document.querySelectorAll('.pf-pack').forEach(function (pack) {
                    if (!pfPackEntered(pack)) { return; }      /* 18-12-2026: packs with no entry are not part of the snapshot (see PackRows in the code-behind) */
                    s += (pack.getAttribute('data-name') || '').trim() + '|' + f2((pack.querySelector('input.pf-proc-in') || {}).value) + '|' + f2('0') + '|' + f2((pack.querySelector('input.pf-margin-in') || {}).value);
                    if (pack.querySelector('input.pf-disc-in')) { s += '|' + f2(pack.querySelector('input.pf-disc-in').value) + '|' + f2((pack.querySelector('input.pf-frt-in') || {}).value); }      /* FORMULATION_VR2 (see BuildSnapshot) */
                    s += '{';
                    pack.querySelectorAll('tr.pf-line').forEach(function (tr) {
                        var n = (tr.querySelector('input.pf-name').value || '').trim(), a = (tr.querySelector('input.pf-amt').value || '').trim();
                        if (n === '' && a === '') { return; }
                        s += n + '|' + f2(a) + ',';
                    });
                    s += '};';
                });
                s += pfDepotSnapshot();      /* 17-12-2026: depot freight is part of the snapshot (see DepotSnapshot in the code-behind) */
                return s;
            }

            function validateSubmitAll() {
                if (document.querySelectorAll('.pf-pack').length === 0) {
                    rmFailValidation('Packaging cost is required: tick at least one pack size before submitting.');
                    return false;
                }
                if (pfEnteredPacks().length === 0) {      /* 18-12-2026: every ticked pack is empty */
                    rmFailValidation('Enter the packaging cost of at least one pack size.');
                    return false;
                }
                if (!validateAllPacks()) { return false; }
                if (!pfDepotValidate()) { return false; }      /* 17-12-2026: depot x pack freight */
                var snap = document.getElementById('hdnSnapshot').value;
                if (snap !== '' && snap === buildSnapshot()) {
                    rmFailValidation('No changes to save - this formulation and packaging cost is identical to what is already recorded.');
                    return false;
                }
                return validateFormulationSubmit();
            }

            /* ---------- add a raw material that is not in the list (saved for this vendor only) ---------- */
            /* a vendor (UNIT) login has no Vendor dropdown on the page (it is removed server-side), so fall back to the hidden field that carries its own unit */
            function currentVendorUnit() {
                var d = document.getElementById('ddlvendor');
                if (d) { return d.value || ''; }
                var h = document.getElementById('hdnVendorUnit');
                return h ? (h.value || '') : '';
            }
            function currentBrandId() { var d = document.getElementById('ddlBrand'); return d ? (d.value || '') : ''; }
            function setRawMatContext() {       // raw material search (manual items) depends on the vendor; product search on vendor + brand ("vendor|brandId")
                if (typeof $find !== 'function') { return; }
                var b = $find('bhvRawMat');
                if (b) { b.set_contextKey(PF_STD ? 'STD' : currentVendorUnit()); }       // STD = HO standard entry: the whole raw material master
                var p = $find('bhvProduct');
                if (p) { p.set_contextKey((PF_STD ? 'STD' : currentVendorUnit()) + '|' + currentBrandId()); }
            }
            function onBrandChanged() {         // 30-10-2026: a product picked under another brand may not belong to this one - clear it (unless the row is locked)
                setRawMatContext();
                var t = document.getElementById('txtProductSearch'), h = document.getElementById('<%=hdnProductCode.ClientID%>');
                if (t && h && !t.disabled && !t.readOnly && h.value !== '') { resetProductField(); }
            }
            /* 04-12-2026: Send to Material Dept - pick the person first */
            function pfOpenMatPick() {
                var m = document.getElementById('pfMatPickModal'); if (!m) { return false; }
                /* 17-12-2026 (A5): with the selection column on the page at least one raw material must be ticked */
                if (document.querySelector('.pf-matsel-bar') && pfMatCount() === 0) { rmFailValidation('Tick at least one raw material (column "Review by Material Dept") for the Material Dept to review.'); return false; }
                pfMatCount();
                document.getElementById('lblMatPickMsg').innerText = '';
                m.style.display = 'block';
                var d = document.getElementById('ddlMaterialPerson'); if (d) { d.focus(); }
                return false;
            }
            function pfCloseMatPick() { document.getElementById('pfMatPickModal').style.display = 'none'; return false; }
            function pfMatPickCheck() {
                var d = document.getElementById('ddlMaterialPerson');
                if (!d || d.value === '') { document.getElementById('lblMatPickMsg').innerText = 'Please select the Material Dept person.'; return false; }
                if (document.querySelector('.pf-matsel-bar') && pfMatCount() === 0) { document.getElementById('lblMatPickMsg').innerText = 'Tick at least one raw material in the grid.'; return false; }
                return true;
            }
            function openNewRawMat() {
                if (currentVendorUnit() === '') { setFieldError('ddlvendor', 'valVendor', 'Please select Vendor first.', false); return false; }
                document.getElementById('txtNewRawMatName').value = '';
                document.getElementById('lblNewRawMatMsg').innerText = '';
                document.getElementById('pfRawMatModal').style.display = 'block';
                document.getElementById('txtNewRawMatName').focus();
                return false;
            }
            function closeNewRawMat() { document.getElementById('pfRawMatModal').style.display = 'none'; return false; }
            function saveNewRawMat() {
                var name = (document.getElementById('txtNewRawMatName').value || '').trim(), msg = document.getElementById('lblNewRawMatMsg');
                msg.innerText = '';
                if (name === '') { msg.innerText = 'Enter the raw material name.'; return false; }
                var btn = document.getElementById('btnSaveNewRawMat'); btn.disabled = true;
                fetch('<%= ResolveUrl("~/Product_Formulation.aspx") %>/AddManualRawMaterial', {
                    method: 'POST', credentials: 'same-origin',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({ name: name, unit: currentVendorUnit() })
                }).then(function (r) { return r.json(); }).then(function (j) {
                    btn.disabled = false;
                    var a = j.d || [];                       // status, message, code, display name
                    if (a[0] === '1' || a[0] === '2') {
                        document.getElementById('<%=txtrawmatid.ClientID%>').value = a[2];
                        document.getElementById('<%=txtSearchText.ClientID%>').value = a[3];
                        if (typeof clearFieldValidation === 'function') { clearFieldValidation('txtSearchText', 'valSearchText'); }
                        closeNewRawMat();
                    } else { msg.innerText = a[1] || 'Could not save. Try again.'; }
                }).catch(function () { btn.disabled = false; msg.innerText = 'Could not save. Try again.'; });
                return false;
            }
            document.addEventListener('DOMContentLoaded', function () {
                syncProductResetButtonState();
                setRawMatContext();
                var dv = document.getElementById('ddlvendor');
                if (dv) {
                    if (window.jQuery) { window.jQuery(dv).on('change', setRawMatContext); } else { dv.addEventListener('change', setRawMatContext); }
                }
                var db = document.getElementById('ddlBrand');      // select2 fires jQuery change, not the native event
                if (db) {
                    if (window.jQuery) { window.jQuery(db).on('change', onBrandChanged); } else { db.addEventListener('change', onBrandChanged); }
                }
                if (window.Sys && Sys.Application) { Sys.Application.add_load(setRawMatContext); }
                pfDepotInit();      // 17-12-2026: depot x pack freight grid (built before the first recalculation, which fills the delivered prices)
                if (document.querySelector('#gvVendorRawMat input.pf-row-rate')) { pfGridRecalc(); } else { pfRecalc(); }      // also fills the cost under every rate
                pfMatCount();
            });
    </script>

    <div class="rm-module rm-compact">
        <%-- quick add of a raw material that is not in the list: saved for the selected vendor only --%>
        <%-- 04-12-2026 MUKESH BHAGAT: HO picks which Material Dept person gets the formulation (can be re-sent / changed while it is still with Material Dept) --%>
        <div id="pfMatPickModal" style="display: none; position: fixed; top: 0; left: 0; right: 0; bottom: 0; background: rgba(0,0,0,.45); z-index: 2000;">
            <div style="background: #fff; max-width: 460px; margin: 12vh auto 0; padding: 18px 20px; border-radius: 10px; box-shadow: 0 8px 30px rgba(0,0,0,.25);">
                <h5 style="margin: 0 0 4px;"><asp:Label ID="lblMatPickTitle" runat="server" Text="Send to Material Dept"></asp:Label></h5>
                <p style="font-size: 12px; color: #666; margin: 0 0 10px;">Choose who in the Material Department should compare the rates. Only that person is mailed. If there is no reply you can send it again, to the same or another person.</p>
                <asp:Label ID="lblMatPickPrev" runat="server" Style="display: block; font-size: 12px; color: #8a6d1f; margin-bottom: 8px;"></asp:Label>
                <p style="font-size: 12px; margin: 0 0 8px;" id="pfMatPickCountLine">Raw materials selected for review: <b class="pf-matsel-count">0</b> <span class="pf-muted">(ticked in the grid; the Material Dept sees only these, raw material prices only - no packaging)</span></p>
                <label class="pf-label">Material Dept person <span class="mandatory">*</span></label>
                <asp:DropDownList ID="ddlMaterialPerson" runat="server" ClientIDMode="Static" CssClass="form-control"></asp:DropDownList>
                <span id="lblMatPickMsg" class="dispatch-field-error"></span>
                <div style="text-align: right; margin-top: 14px;">
                    <asp:Button ID="btnForwardConfirm" runat="server" Text="Send" CssClass="pf-btn pf-btn-primary" ClientIDMode="Static" OnClick="btnForwardConfirm_Click" OnClientClick="return pfMatPickCheck();" />
                    <button type="button" class="pf-btn" onclick="return pfCloseMatPick();">Cancel</button>
                </div>
            </div>
        </div>

        <div id="pfRawMatModal" style="display: none; position: fixed; top: 0; left: 0; right: 0; bottom: 0; background: rgba(0,0,0,.45); z-index: 2000;">
            <div style="background: #fff; max-width: 440px; margin: 12vh auto 0; padding: 16px 18px; border-radius: 8px; box-shadow: 0 8px 30px rgba(0,0,0,.25);">
                <h5 style="margin: 0 0 4px;">Add new raw material</h5>
                <p style="font-size: 11.5px; color: #666; margin: 0 0 10px;">Use this only when the raw material is not found in the search. It is saved for your vendor only; other vendors cannot see it.</p>
                <input type="text" id="txtNewRawMatName" maxlength="200" class="form-control" placeholder="Raw material name" autocomplete="off" onkeydown="if(event.key==='Enter'){return saveNewRawMat();}" />
                <span id="lblNewRawMatMsg" class="dispatch-field-error"></span>
                <div style="text-align: right; margin-top: 12px;">
                    <button type="button" id="btnSaveNewRawMat" class="pf-btn pf-btn-primary" onclick="return saveNewRawMat();">Save</button>
                    <button type="button" class="pf-btn" onclick="return closeNewRawMat();">Cancel</button>
                </div>
            </div>
        </div>

        <div class="breadcrumbs">
            <div class="leftFung">
                <a href="Home.aspx" title="Home">
                    <i class="fas fa-home"></i>
                </a>
                <div class="diveider">/</div>
                <div class="pageTitleWrap">
                    <h3 class="pageTitle">Product Formulation Master</h3>
                    <p class="pageSubTitle">Define the raw material formulation and packaging cost of a product</p>
                </div>
                <div style="padding: 6px 10px; background: #4b6a8133; border-radius: 8px; margin-left: auto; cursor: pointer;">
                    <img src="images/table.png" alt="Alternate Text" style="width: 20px;" />
                </div>
            </div>
            <div class="rightFung"></div>
        </div>

        <div class="card">
            <div class="pf">
                <asp:HiddenField ID="hdnId" runat="server" ClientIDMode="Static" />
                <asp:HiddenField ID="hdnProductCode" ClientIDMode="Static" runat="server" />
                <asp:HiddenField ID="hdnProductName" ClientIDMode="Static" runat="server" />
                <asp:HiddenField ID="hdnVendorUnit" ClientIDMode="Static" runat="server" />
                <asp:Button ID="btnProductPicked" runat="server" ClientIDMode="Static" Style="display: none;" OnClick="btnProductPicked_Click" UseSubmitBehavior="false" CausesValidation="false" />
                <asp:HiddenField ID="hdnSkucode" runat="server" ClientIDMode="Static" />
                <asp:HiddenField ID="txtrawmatid" ClientIDMode="Static" runat="server" />
                <asp:HiddenField ID="hdnSkuPrice" ClientIDMode="Static" runat="server" Value="0" />
                <asp:HiddenField ID="hdnLossPct" ClientIDMode="Static" runat="server" Value="0" />
                <asp:HiddenField ID="hdnOpenPack" ClientIDMode="Static" runat="server" />
                <%-- 17-12-2026: depot freight state {"d":[codes],"c":{"CODE|pack":"value"}} - written by the page script, posted back with every request --%>
                <asp:HiddenField ID="hdnDepotFreight" ClientIDMode="Static" runat="server" />

                <!-- ================= 1. SKU formulation entry ================= -->
                <div class="pf-section" id="pfSectionEntry" runat="server">
                    <h4 class="pf-section-title">
                        <asp:Label ID="lblEntryTitle" runat="server" Text="SKU formulation entry"></asp:Label></h4>
                    <p class="pf-section-sub">
                        <asp:Label ID="lblEntrySub" runat="server" Text="The raw materials and their percentage are fixed by HO. Pick the fixed data below once, then enter your price for each raw material."></asp:Label></p>

                    <%-- 02-11-2026 MUKESH BHAGAT: the data that is selected ONCE sits here on top; the grid below only carries the raw material lines
                         (many lines can be added), so nothing needs a horizontal scroll bar. The controls keep their old ids. --%>
                    <div id="divStep1" runat="server" class="pf-step" visible="false"><span class="pf-step-no">1</span> Pick the product <span class="pf-muted">- Brand, Product and Shade</span></div>
                    <div class="pf-fixed-block">
                        <div id="divFxVendor" runat="server">
                            <label class="pf-label">Vendor <span class="mandatory">*</span></label>
                            <asp:Panel ID="pnlVendorDdl" runat="server">
                                <asp:DropDownList ID="ddlvendor" ClientIDMode="Static" CssClass="form-control select2" TabIndex="1" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlvendor_SelectedIndexChanged"
                                    onchange="if(typeof clearVendorValidation==='function')clearVendorValidation();">
                                </asp:DropDownList>
                            </asp:Panel>
                            <asp:Label ID="lblVendorFixed" runat="server" Visible="false" Style="display: block; padding: 6px 4px; font-weight: 600;"></asp:Label>
                            <asp:Label ID="valVendor" runat="server" ClientIDMode="Static" CssClass="dispatch-field-error"></asp:Label>
                        </div>
                        <div>
                            <label class="pf-label">Brand <span class="mandatory">*</span></label>
                            <asp:DropDownList ID="ddlBrand" ClientIDMode="Static" CssClass="form-control select2" TabIndex="2" runat="server"
                                onchange="if(typeof clearBrandValidation==='function')clearBrandValidation();">
                            </asp:DropDownList>
                            <asp:Label ID="valBrand" runat="server" ClientIDMode="Static" CssClass="dispatch-field-error"></asp:Label>
                        </div>
                        <div class="pf-fixed-sku">
                            <label class="pf-label">SKU / Product <span class="mandatory">*</span></label>
                            <div class="pf-input-group">
                                <asp:TextBox ID="txtProductSearch" ClientIDMode="Static" CssClass="form-control" TabIndex="3" runat="server" AutoComplete="Off"
                                    Placeholder="Type 3+ letters" onkeyup="clearProductSelection();"></asp:TextBox>
                                <button type="button" id="btnResetProduct" class="pf-btn" onclick="return resetProductField();" title="Reset Product"><i class="fas fa-sync-alt fa-xs"></i></button>
                            </div>
                            <asp:AutoCompleteExtender ID="aceProductSearch" runat="server" TargetControlID="txtProductSearch" ServiceMethod="ProductSearch" UseContextKey="true" BehaviorID="bhvProduct" CompletionInterval="200" EnableCaching="false" CompletionSetCount="20" FirstRowSelected="true" OnClientItemSelected="onProductSelected"
                                CompletionListCssClass="vmsAutoComplete" CompletionListItemCssClass="vmsAutoCompleteItem" CompletionListHighlightedItemCssClass="vmsAutoCompleteItemHighlight">
                            </asp:AutoCompleteExtender>
                            <asp:Label ID="valProduct" runat="server" ClientIDMode="Static" CssClass="dispatch-field-error"></asp:Label>
                        </div>
                        <div>
                            <label class="pf-label">Shade <span class="mandatory">*</span></label>
                            <asp:DropDownList ID="ddlShade" runat="server" ClientIDMode="Static" CssClass="form-control" TabIndex="4" AutoPostBack="true" OnSelectedIndexChanged="ddlShade_SelectedIndexChanged"></asp:DropDownList>
                            <asp:Label ID="valShade" runat="server" ClientIDMode="Static" CssClass="dispatch-field-error"></asp:Label>
                        </div>
                        <%-- 17-12-2026 MUKESH BHAGAT (depot freight): depots of this vendor, multi-select with search, right after Shade; the picked depots get their freight per pack size in "Location-wise freight" below.
                             Not in HO standard mode, not for the Material Dept (the server hides this block). --%>
                        <div id="divFxDepots" runat="server" class="pf-fixed-depots" visible="false">
                            <label class="pf-label" for="pfDepotSel">Depots <span class="pf-muted">- pick the depots you deliver to; their freight is entered below</span></label>
                            <asp:Literal ID="litDepotSelect" runat="server"></asp:Literal>
                            <span id="valDepot" class="dispatch-field-error"></span>
                            <%-- Modified by MUKESH BHAGAT 17-Dec-2026: freight is optional --%>
                            <span class="pf-muted" style="display:block;font-size:11px;margin-top:2px;">Freight is optional: leave empty if you do not quote a delivered price; saving with no depot removes all saved depot freight.</span>
                        </div>
                    </div>
                    <asp:Panel ID="pnlStdNote" runat="server" Visible="false" CssClass="pf-mode-note">
                        <asp:Label ID="lblStdNote" runat="server"></asp:Label>
                    </asp:Panel>
                    <%-- 17-12-2026 MUKESH BHAGAT (A1/A2): HO gives one vendor its own copy of the standard (different raw materials / percentages); the vendor then follows that copy, every other vendor the main one --%>
                    <asp:Panel ID="pnlStdVendor" runat="server" CssClass="pf-mode-note" Style="display: block;">
                        <%-- 21-12-2026: the single-vendor picker and the "Main formulation" choice are gone - HO ticks the vendors below (one, many or all) --%>
                        <asp:DropDownList ID="ddlStdVendor" runat="server" ClientIDMode="Static" Visible="false"></asp:DropDownList>
                        <asp:Button ID="btnStdVendorCopy" runat="server" ClientIDMode="Static" Visible="false" Text="Copy" CausesValidation="false" OnClick="btnStdVendorCopy_Click" />
                        <asp:Button ID="btnStdVendorRemove" runat="server" ClientIDMode="Static" Visible="false" Text="Remove" CausesValidation="false" OnClick="btnStdVendorRemove_Click" />
                        <div class="pf-step" style="margin-top: 0;"><span class="pf-step-no">2</span> Start from <span class="pf-muted">- optional</span></div>
                        <div class="pf-muted" style="margin: 0 0 6px 30px;">Typing the raw materials yourself? Skip this step. To start from a formulation that already exists, type 3 letters of its name, pick it and press Load; then change it in step 3 if you need to. Nothing is stored until you save in step 4.</div>
                        <div style="margin-left: 30px;">
                            <asp:DropDownList ID="ddlStdCopyFrom" runat="server" ClientIDMode="Static" CssClass="form-control" Style="max-width: 420px; display: inline-block;"></asp:DropDownList>
                            <asp:Button ID="btnStdCopyFrom" runat="server" ClientIDMode="Static" Text="Load" CssClass="pf-btn pf-btn-primary" CausesValidation="false" OnClick="btnStdCopyFrom_Click" OnClientClick="return pfCopyCheck();" />
                        </div>
                    </asp:Panel>

                    <%-- 03-12-2026 MUKESH BHAGAT: Supplier moved beside the raw material list and made optional (the supplier the raw materials are bought from) --%>
                    <div id="divFxSupplier" runat="server" visible="false" class="pf-supplier-row">
                        <label class="pf-label" for="ddlSupplier">Supplier <span class="pf-muted">(optional) - from whom you buy the raw materials</span></label>
                        <asp:DropDownList ID="ddlSupplier" runat="server" ClientIDMode="Static" CssClass="form-control select2" TabIndex="5"
                            onchange="if(typeof clearFieldValidation==='function')clearFieldValidation('ddlSupplier','valSupplier');">
                        </asp:DropDownList>
                        <asp:Label ID="valSupplier" runat="server" ClientIDMode="Static" CssClass="dispatch-field-error"></asp:Label>
                    </div>
                    <%-- 17-12-2026 MUKESH BHAGAT (A5): HO ticks the raw materials whose prices the Material Dept must review --%>
                    <asp:Panel ID="pnlMatSelBar" runat="server" CssClass="pf-mode-note pf-matsel-bar" Style="display: block;">
                        <b>Material Dept review</b> - tick the raw materials (column "Review by Material Dept") whose prices must be reviewed, then press "Send to Material Dept".
                        <a href="#" onclick="return pfMatAll(true);">Select all</a> | <a href="#" onclick="return pfMatAll(false);">Clear</a> -
                        <b><span class="pf-matsel-count">0</span> raw material(s) selected</b>
                    </asp:Panel>
                    <div id="divStep3" runat="server" class="pf-step" visible="false"><span class="pf-step-no">3</span> Raw materials and percentages <span class="pf-muted">- add each raw material with its percentage; the total must be exactly 100 %</span></div>
                    <div class="pf-table-wrap">
                        <asp:GridView ID="gvVendorRawMat" ClientIDMode="Static" runat="server" AutoGenerateColumns="False" CssClass="pf-table pf-sku-table"
                            GridLines="None" ShowFooter="true" ShowHeaderWhenEmpty="true" EmptyDataText="">
                            <RowStyle CssClass="tlrowlight" />
                            <HeaderStyle CssClass="headerGrid" />
                            <Columns>
                                <asp:TemplateField HeaderText="S.No">
                                    <ItemTemplate>
                                        <%# Container.DataItemIndex + 1 %>
                                        <asp:HiddenField ID="hdnBrandCode" runat="server" Value='<%# Bind("brand_code") %>' />
                                        <asp:HiddenField ID="hdnProductCode" runat="server" Value='<%# Bind("product_code") %>' />
                                        <asp:HiddenField ID="hdnRawMatCode" runat="server" Value='<%# Bind("rawmat_code") %>' />
                                        <asp:HiddenField ID="hdnVendorCode" runat="server" Value='<%# Bind("vendor_code") %>' />
                                        <asp:HiddenField ID="hdnMatrixId" runat="server" Value='<%# Bind("matrix_id") %>' />
                                    </ItemTemplate>
                                    <HeaderStyle CssClass="pf-c-sn" />
                                    <ItemStyle CssClass="pf-c-sn" />
                                    <FooterStyle CssClass="pf-c-sn" />
                                </asp:TemplateField>
                                <%-- 02-11-2026: Vendor / Brand / SKU / Shade / Supplier columns removed - they are the fixed data block above the grid --%>
                                <asp:TemplateField HeaderText="Raw Material *">
                                    <ItemTemplate>
                                        <asp:Label ID="lblRawMatName" runat="server" Text='<%# Bind("rawmat_name") %>'></asp:Label>
                                    </ItemTemplate>
                                    <FooterTemplate>Total</FooterTemplate>
                                    <HeaderStyle CssClass="pf-c-rm" />
                                    <ItemStyle CssClass="pf-c-rm" />
                                    <FooterStyle CssClass="pf-c-rm pf-right" />
                                </asp:TemplateField>
                                <%-- 03-12-2026 MUKESH BHAGAT: optional supplier per raw material (different raw materials can come from different suppliers) --%>
                                <asp:TemplateField HeaderText="Supplier (optional)">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtRowSupplier" runat="server" CssClass="form-control pf-row-sup" MaxLength="100" Placeholder="Supplier name (optional)" AutoComplete="Off"></asp:TextBox>
                                    </ItemTemplate>
                                    <HeaderStyle CssClass="pf-c-sup" />
                                    <ItemStyle CssClass="pf-c-sup" />
                                    <FooterStyle CssClass="pf-c-sup" />
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Ratio (%) *">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtRowRatio" runat="server" CssClass="pf-num pf-row-ratio" Text='<%# Bind("ratio") %>' AutoComplete="Off"
                                            onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this); pfGridRecalc();" onblur="formatRateTwoDecimal(this); pfGridRecalc();"></asp:TextBox>
                                        <asp:Label ID="lblUnit" runat="server" Text='<%# Bind("unit") %>' Visible="false"></asp:Label>
                                    </ItemTemplate>
                                    <FooterTemplate>
                                        <asp:Label ID="lblRatioTotal" runat="server" ClientIDMode="Static"></asp:Label>
                                        <br />
                                        <asp:Label ID="lblRatioStatus" runat="server" ClientIDMode="Static" Text="Within 100%" Style="font-size: 11px;"></asp:Label>
                                        <%-- Modified-by MUKESH BHAGAT on 19-10-2026 : process loss %, added to the SKU price (sum of prices x (1 + loss/100)) --%>
                                        <asp:Panel ID="pnlLoss" runat="server" CssClass="pf-loss" Style="margin-top: 5px; white-space: nowrap;">
                                            <span style="font-size: 11px; color: #555;">Loss %</span>
                                            <asp:TextBox ID="txtLossPct" runat="server" ClientIDMode="Static" CssClass="pf-num" Style="width: 62px; display: inline-block; margin-left: 4px;" Placeholder="0.00" AutoComplete="Off" MaxLength="6"
                                                onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this); pfLossChanged(this);" onblur="formatRateTwoDecimal(this); pfLossChanged(this);"></asp:TextBox>
                                        </asp:Panel>
                                    </FooterTemplate>
                                    <HeaderStyle CssClass="pf-c-ratio pf-right" />
                                    <ItemStyle CssClass="pf-c-ratio pf-right" />
                                    <FooterStyle CssClass="pf-c-ratio pf-right" />
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Rate (&#8377; per kg) *">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtRowRate" runat="server" CssClass="pf-num pf-row-rate" Text='<%# Bind("rate") %>' Placeholder="0.00" AutoComplete="Off"
                                            onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this); pfGridRecalc();" onblur="formatRateTwoDecimal(this); pfGridRecalc();"></asp:TextBox>
                                        <div class="pf-row-cost pf-muted" style="font-size: 11px; white-space: nowrap;" title="Cost of this material in 1 kg of finished good (ratio x rate)"></div>
                                    </ItemTemplate>
                                    <FooterTemplate>
                                        <%-- 02-11-2026: breakup of the SKU price - raw material cost + loss amount = SKU price --%>
                                        <div class="pf-breakup">
                                            <div title="Sum of ratio x rate for every raw material"><span>RM cost</span><span>&#8377; <asp:Label ID="lblRmCost" runat="server" ClientIDMode="Static" Text="0.00"></asp:Label></span></div>
                                            <div title="Process loss % of the raw material cost"><span>Loss <asp:Label ID="lblLossText" runat="server" ClientIDMode="Static" Text=""></asp:Label></span><span>+ &#8377; <asp:Label ID="lblLossAmt" runat="server" ClientIDMode="Static" Text="0.00"></asp:Label></span></div>
                                            <div class="pf-breakup-total"><span>SKU price / kg</span><span>&#8377; <asp:Label ID="lblSkuPrice" runat="server" ClientIDMode="Static" Text="0.00"></asp:Label></span></div>
                                        </div>
                                    </FooterTemplate>
                                    <HeaderStyle CssClass="pf-c-price pf-right" />
                                    <ItemStyle CssClass="pf-c-price pf-right" />
                                    <FooterStyle CssClass="pf-c-price pf-right" />
                                </asp:TemplateField>
                                <%-- 08-12-2026 MUKESH BHAGAT : rate of the version sent just before this one (only that one), while negotiating --%>
                                <asp:TemplateField HeaderText="Last sent (&#8377;)">
                                    <ItemTemplate><%# LastSentHtml(Eval("rawmat_code"), Eval("rate")) %></ItemTemplate>
                                    <FooterTemplate><span class="pf-muted">SKU price / kg</span><br /><b>&#8377; <%# LastSentSkuText() %></b><br /><span class="pf-muted"><%# LastSentBy() %></span></FooterTemplate>
                                    <HeaderStyle CssClass="pf-c-last pf-right" />
                                    <ItemStyle CssClass="pf-c-last pf-right" />
                                    <FooterStyle CssClass="pf-c-last" />
                                </asp:TemplateField>
                                <%-- 07-12-2026 MUKESH BHAGAT : rate of the last approved release, shown only while a revision is open --%>
                                <asp:TemplateField HeaderText="Last approved (&#8377;)">
                                    <ItemTemplate><span class="pf-muted pf-last-val"><%# LastApprovedText(Eval("rawmat_code")) %></span><span class="pf-chg-note"></span></ItemTemplate>
                                    <FooterTemplate><span class="pf-muted">SKU price / kg</span><br /><b>&#8377; <%# LastSkuText() %></b></FooterTemplate>
                                    <HeaderStyle CssClass="pf-c-last pf-right" />
                                    <ItemStyle CssClass="pf-c-last pf-right" />
                                    <FooterStyle CssClass="pf-c-last" />
                                </asp:TemplateField>
                                <%-- Modified-by MUKESH BHAGAT on 22-10-2026 : Material Dept comparison - INTERNAL, removed server-side for vendor logins --%>
                                <asp:TemplateField HeaderText="Nearest site cost">
                                    <ItemTemplate>
                                        <%-- 07-12-2026: reference only, not typed. The box is hidden: it only carries the value that is saved with the review --%>
                                        <asp:TextBox ID="txtSiteCost" runat="server" CssClass="pf-site-value" Style="display: none;" Text='<%# Eval("site_cost") %>' ReadOnly="true"></asp:TextBox>
                                        <div class="pf-sub pf-site-info" style="white-space: normal; text-align: left; line-height: 1.3;"><%# If(Convert.ToString(Eval("site_info")) <> "", Convert.ToString(Eval("site_info")), If(Convert.ToString(Eval("site_cost")) <> "", Convert.ToString(Eval("site_cost")), "-")) %></div>
                                    </ItemTemplate>
                                    <FooterTemplate><span class="pf-muted">Material Dept</span></FooterTemplate>
                                    <HeaderStyle CssClass="pf-c-site pf-right" />
                                    <ItemStyle CssClass="pf-c-site pf-right" />
                                    <FooterStyle CssClass="pf-c-site pf-center" />
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Suggested price">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtMatPrice" runat="server" CssClass="pf-num pf-mat" Text='<%# Eval("mat_price") %>' Placeholder="-" AutoComplete="Off" ReadOnly="true"
                                            onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this);" onblur="formatRateTwoDecimal(this);"></asp:TextBox>
                                    </ItemTemplate>
                                    <FooterTemplate><span class="pf-muted">internal</span></FooterTemplate>
                                    <HeaderStyle CssClass="pf-c-mat pf-right" />
                                    <ItemStyle CssClass="pf-c-mat pf-right" />
                                    <FooterStyle CssClass="pf-c-mat pf-center" />
                                </asp:TemplateField>
                                <%-- 17-12-2026 MUKESH BHAGAT (A5): visible for HO while the revision can be sent to the Material Dept --%>
                                <asp:TemplateField HeaderText="Review by Material Dept" Visible="false">
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkMatSel" runat="server" CssClass="pf-matsel" onclick="pfMatCount();" />
                                    </ItemTemplate>
                                    <HeaderStyle CssClass="pf-c-act pf-center" />
                                    <ItemStyle CssClass="pf-c-act pf-center" />
                                    <FooterStyle CssClass="pf-c-act" />
                                </asp:TemplateField>
                                <%-- Modified by MUKESH BHAGAT 17-Dec-2026: read-only supplier name / contact / phone of the raw materials sent for review (never packaging) --%>
                                <asp:TemplateField HeaderText="Supplier / phone" Visible="false">
                                    <ItemTemplate>
                                        <asp:Label ID="lblSupPhone" runat="server" CssClass="pf-sup-phone"></asp:Label>
                                    </ItemTemplate>
                                    <HeaderStyle CssClass="pf-c-sup" />
                                    <ItemStyle CssClass="pf-c-sup" />
                                    <FooterStyle CssClass="pf-c-sup" />
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Action">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="btnDeleteRow" runat="server" CommandName="DeleteRow" CommandArgument='<%# Container.DataItemIndex %>' CausesValidation="false"
                                            CssClass="pf-remove" ToolTip="Remove" OnClientClick="return rmConfirmAction(this, 'delete');">&times;</asp:LinkButton>
                                    </ItemTemplate>
                                    <HeaderStyle CssClass="pf-c-act pf-center" />
                                    <ItemStyle CssClass="pf-c-act pf-center" />
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>

                        <%-- entry line - same column widths as the grid above --%>
                        <table id="tblEntry" runat="server" class="pf-table pf-sku-table" style="margin-top: -1px; border-top-left-radius: 0; border-top-right-radius: 0;">
                            <tbody>
                                <tr class="pf-entry-row">
                                    <td class="pf-c-sn pf-center">
                                        <asp:Label ID="lblNextSn" runat="server" Text="1" CssClass="pf-muted"></asp:Label></td>
                                    <td class="pf-c-rm">
                                        <div class="pf-input-group">
                                            <asp:TextBox ID="txtSearchText" ClientIDMode="Static" CssClass="form-control" runat="server" AutoComplete="Off" onkeyup="clearRawMaterialSelection();"
                                                Placeholder="Type 3+ letters"></asp:TextBox>
                                            <button type="button" class="pf-btn" onclick="return resetRawMaterialField();" title="Reset Raw Material"><i class="fas fa-sync-alt fa-xs"></i></button>
                                            <button type="button" runat="server" id="btnNewRawMat" clientidmode="Static" class="pf-btn" onclick="return openNewRawMat();" title="Add a raw material that is not in the list (visible to you only)"><i class="fas fa-plus fa-xs"></i></button>
                                        </div>
                                        <asp:AutoCompleteExtender ID="aceRawMaterialSearch" runat="server" TargetControlID="txtSearchText" ServiceMethod="RawMaterialSearch" UseContextKey="true" BehaviorID="bhvRawMat" CompletionInterval="200"
                                            EnableCaching="false" CompletionSetCount="20" FirstRowSelected="true" OnClientItemSelected="onRawMaterialSelected"
                                            CompletionListCssClass="vmsAutoComplete" CompletionListItemCssClass="vmsAutoCompleteItem" CompletionListHighlightedItemCssClass="vmsAutoCompleteItemHighlight">
                                        </asp:AutoCompleteExtender>
                                        <asp:Label ID="valSearchText" runat="server" ClientIDMode="Static" CssClass="dispatch-field-error"></asp:Label>
                                    </td>
                                    <td class="pf-c-ratio">
                                        <asp:TextBox ID="txtRatio" ClientIDMode="Static" CssClass="form-control pf-num" runat="server" AutoComplete="Off" Placeholder="0.00"
                                            onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this); if(typeof clearRatioValidation==='function')clearRatioValidation();"></asp:TextBox>
                                        <asp:Label ID="valRatio" runat="server" ClientIDMode="Static" CssClass="dispatch-field-error"></asp:Label>
                                    </td>
                                    <td class="pf-c-price" id="tdRateEntry" runat="server">
                                        <asp:TextBox ID="txtRate" ClientIDMode="Static" CssClass="form-control pf-num" runat="server" AutoComplete="Off" Placeholder="0.00"
                                            onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this);" onblur="formatRateTwoDecimal(this);"></asp:TextBox>
                                        <asp:Label ID="valRate" runat="server" ClientIDMode="Static" CssClass="dispatch-field-error"></asp:Label>
                                    </td>
                                    <%-- entry-row cells under the two internal columns (removed with them for vendor logins) so the columns line up --%>
                                    <td class="pf-c-last" id="tdSentEntry" runat="server" visible="false"></td>
                                    <td class="pf-c-last" id="tdLastEntry" runat="server" visible="false"></td>
                                    <td class="pf-c-site" id="tdSiteEntry" runat="server"></td>
                                    <td class="pf-c-mat" id="tdMatEntry" runat="server"></td>
                                    <td class="pf-c-act pf-center">
                                        <asp:Button ID="btnAdd" runat="server" Text="Add" CssClass="pf-btn pf-btn-primary" ClientIDMode="Static" OnClick="btnAdd_Click" />
                                    </td>
                                </tr>
                            </tbody>
                        </table>
                    </div>

                    <asp:HiddenField ID="hdnSnapshot" ClientIDMode="Static" runat="server" />
                    <asp:HiddenField ID="hdnLastPack" ClientIDMode="Static" runat="server" />
                    <asp:Label ID="valGrid" runat="server" ClientIDMode="Static" CssClass="dispatch-field-error"></asp:Label>
                    <asp:Label ID="lblErrorMessage" ClientIDMode="Static" CssClass="errormsg" runat="server" Style="font-size: 11px; font-weight: bold;" Text=""></asp:Label>

                </div>

                <!-- ================= 2. Packaging cost (per pack size) ================= -->
                <div class="pf-section" id="pfSectionPack" runat="server">
                    <h4 class="pf-section-title">Packaging cost</h4>
                    <p class="pf-section-sub">
                        <span id="spnPackHowTo" runat="server">Tick the pack sizes below; each ticked size opens with its own packaging material lines, Processing fee and Margin %. Freight is common to every pack.</span>
                        Price per kg = (SKU price per kg &#8377;
                        <asp:Label ID="lblSkuPriceInfo" runat="server" Text="0.00"></asp:Label>
                        + packaging material &divide; pack weight + processing per kg) <%= If(Vr2(), "- discount per kg." & If(DepotShown(), " Freight is added per depot: pick the depots after Shade and enter their freight for every pack size in Location-wise freight (delivered price per kg = price per kg + that depot's freight).", ""), "+ margin % + freight per kg.") %>
                        <span id="spnPackSaveNote" runat="server">The SKU formulation and all packs are saved together with the Submit button.</span>
                    </p>

                    <asp:Literal ID="litLastPack" runat="server"></asp:Literal>

                    <asp:Panel ID="pnlPackaging" runat="server">
                        <div class="pf-pack-pick">
                            <label class="pf-label">Pack sizes <span class="pf-muted">- tick a size to open its packaging cost below</span></label>
                            <div id="divPackPick" onclick="return pfPackPick(event);">
                                <asp:CheckBoxList ID="cblPacks" runat="server" RepeatLayout="Flow" RepeatDirection="Horizontal" CssClass="pf-pack-cbl"></asp:CheckBoxList>
                            </div>
                            <asp:Label ID="lblPackPickNote" runat="server" CssClass="pf-mode-note pf-warn pf-hide-empty" Style="display: block;"></asp:Label>
                            <asp:Button ID="btnSyncPacks" runat="server" Text="sync" Style="display: none;" CausesValidation="false" UseSubmitBehavior="false" ClientIDMode="Static" OnClick="btnSyncPacks_Click" />
                        </div>
                        <p class="pf-hint">Pack sizes are the ones declared for this vendor on Vendor Scope (product + shade); the packaging cost lines are picked from the packaging items the vendor created on Raw Material List (Type = Packaging).</p>
                        <asp:Label ID="lblPkgNote" runat="server" CssClass="pf-mode-note pf-warn pf-hide-empty" Style="display: block;"></asp:Label>

                        <asp:Repeater ID="rptPack" runat="server" OnItemDataBound="rptPack_ItemDataBound" OnItemCommand="rptPack_ItemCommand">
                            <ItemTemplate>
                                <div class="pf-pack" data-name='<%# Eval("pack_size") %>' data-content='<%# PackContentText(Eval("pack_size")) %>'>
                                    <asp:HiddenField ID="hdnPackKey" runat="server" Value='<%# Eval("pack_key") %>' />
                                    <asp:HiddenField ID="hdnPchId" runat="server" Value='<%# Eval("pch_id") %>' />
                                    <input type="checkbox" class="pf-toggle" id='pfPack<%# Eval("pack_key") %>' onchange='pfToggle(this, "<%# Eval("pack_key") %>")' <%# If(IsPackOpen(Eval("pack_key")), "checked='checked'", "") %> />
                                    <div class="pf-pack-head">
                                        <label class="pf-pack-label" for='pfPack<%# Eval("pack_key") %>'>
                                            <span class="pf-pack-name"><span class="pf-caret"></span><%# Eval("pack_size") %> packaging</span>
                                            <span class="pf-pack-total">Total &#8377; 0.00</span><%# LegacyMarginNote(Eval("margin_pct")) %><%# LegacyFreightNote(Eval("pack_size")) %>
                                            <span></span>
                                        </label>
                                        <div class="pf-pack-actions">
                                            <%-- a pack is removed by un-ticking it in the pack list above --%>
                                        </div>
                                    </div>
                                    <div class="pf-pack-body">
                                        <div class="pf-pack-inner">
                                            <div class="pf-pack-content">
                                                <div class="pf-table-wrap">
                                                    <table class="pf-table pf-pack-table">
                                                        <thead>
                                                            <tr>
                                                                <th class="pf-col-sn">S.No</th>
                                                                <th>Cost name</th>
                                                                <th class="pf-col-amt pf-right">Amount (&#8377; per pack)</th>
                                                                <th class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'>Last sent (&#8377;)</th>
                                                                <th class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'>Last approved (&#8377;)</th>
                                                                <th class="pf-col-amt pf-right pf-md" runat="server" visible='<%# ShowInternal %>'>Suggested (&#8377;) <span class="pf-muted" style="color: #f5e6c0;">Material Dept</span></th>
                                                                <th class="pf-col-act">Action</th>
                                                            </tr>
                                                        </thead>
                                                        <tbody>
                                                            <asp:Repeater ID="rptLines" runat="server" OnItemCommand="rptLines_ItemCommand">
                                                                <ItemTemplate>
                                                                    <tr class="pf-line">
                                                                        <td class="pf-col-sn"><%# Container.ItemIndex + 1 %>
                                                                            <asp:HiddenField ID="hdnLineKey" runat="server" Value='<%# Eval("line_key") %>' />
                                                                        </td>
                                                                        <td>
                                                                            <asp:TextBox ID="txtCostName" runat="server" CssClass="pf-name" ReadOnly="true" Text='<%# Eval("cost_name") %>' MaxLength="100" Placeholder="e.g. Cap, Bottle, Label" AutoComplete="Off"></asp:TextBox>
                                                                        </td>
                                                                        <td class="pf-col-amt">
                                                                            <asp:TextBox ID="txtAmount" runat="server" CssClass="pf-num pf-amt" Text='<%# Eval("amount") %>' Placeholder="0.00" AutoComplete="Off"
                                                                                onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this); pfRecalc(this);" onblur="formatRateTwoDecimal(this); pfRecalc(this);"></asp:TextBox>
                                                                        </td>
                                                                        <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'><%# PackLineFigText(Container, Eval("cost_name"), True) %></td>
                                                                        <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'><%# PackLineFigText(Container, Eval("cost_name"), False) %></td>
                                                                        <td class="pf-col-amt pf-md" runat="server" visible='<%# ShowInternal %>'>
                                                                            <asp:TextBox ID="txtMdAmount" runat="server" CssClass="pf-num pf-md-in" Text='<%# Eval("md_amount") %>' Placeholder="-" AutoComplete="Off" ReadOnly="true"
                                                                                onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this);" onblur="formatRateTwoDecimal(this);"></asp:TextBox>
                                                                        </td>
                                                                        <td class="pf-col-act">
                                                                            <asp:LinkButton ID="btnRemoveLine" runat="server" CssClass="pf-remove" CommandName="RemoveLine" CommandArgument='<%# Eval("line_key") %>' ToolTip="Remove">&times;</asp:LinkButton>
                                                                        </td>
                                                                    </tr>
                                                                </ItemTemplate>
                                                            </asp:Repeater>
                                                            <%-- entry line: type a cost and press Add (same pattern as the SKU grid) --%>
                                                            <tr class="pf-entry-row pf-line-entry">
                                                                <td class="pf-col-sn"><i class="fas fa-plus"></i></td>
                                                                <td>
                                                                    <asp:DropDownList ID="txtNewCostName" runat="server" CssClass="pf-new-name select2" Style="width: 100%;" data-placeholder="Search cost name (cap, bottle, carton ...)" onchange="this.classList.remove('field-invalid');"></asp:DropDownList>
                                                                </td>
                                                                <td class="pf-col-amt">
                                                                    <asp:TextBox ID="txtNewAmount" runat="server" CssClass="pf-num pf-new-amt" Placeholder="0.00 per pack" AutoComplete="Off"
                                                                        onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this); this.classList.remove('field-invalid');" onblur="formatRateTwoDecimal(this);"></asp:TextBox>
                                                                </td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'></td>
                                                                <td class="pf-md" runat="server" visible='<%# ShowInternal %>'></td>
                                                                <td class="pf-col-act">
                                                                    <asp:LinkButton ID="btnAddLine" runat="server" CssClass="pf-btn pf-btn-primary" CommandName="AddLine" CommandArgument='<%# Eval("pack_key") %>' Text="Add"
                                                                        OnClientClick="return validateNewLine(this);"></asp:LinkButton>
                                                                </td>
                                                            </tr>
                                                            <%-- 02-11-2026 MUKESH BHAGAT: Processing fee / Margin % / Freight are common to every pack - see "Common charges" below the packs.
                                                                 (Labour is part of the processing fee since 19-10-2026; pch_labour_charge is saved as 0.) --%>
                                                        </tbody>
                                                        <tfoot>
                                                            <tr class="pf-sub">
                                                                <td colspan="2" class="pf-right">SKU price <span class="pf-muted">(per kg)</span></td>
                                                                <td class="pf-right">&#8377; <span class="pf-skupack-amt">0.00</span></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'></td>
                                                                <td class="pf-md" runat="server" visible='<%# ShowInternal %>'></td>
                                                                <td></td>
                                                            </tr>
                                                            <tr class="pf-sub">
                                                                <td colspan="2" class="pf-right">Packaging material per kg <span class="pf-muted">(&#8377; <span class="pf-material-pack">0.00</span> per pack &divide; <%# PackContentText(Eval("pack_size")) %>)</span></td>
                                                                <td class="pf-right">&#8377; <span class="pf-material-amt">0.00</span></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'></td>
                                                                <td class="pf-md" runat="server" visible='<%# ShowInternal %>'></td>
                                                                <td></td>
                                                            </tr>
                                                            <tr class="pf-sub">
                                                                <td colspan="2" class="pf-right">Processing fee <span class="pf-muted">(&#8377; per kg, labour included)</span></td>
                                                                <td class="pf-right"><asp:TextBox ID="txtPackProc" runat="server" CssClass="pf-num pf-proc-in" Text='<%# NumText(Eval("processing_fee"), "0.00") %>' Placeholder="0.00" AutoComplete="Off"
                                                                    onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this); pfRecalc(this);" onblur="formatRateTwoDecimal(this); pfRecalc(this);"></asp:TextBox></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'><%# PackFigText(Eval("pack_size"), "proc", True) %></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'><%# PackFigText(Eval("pack_size"), "proc", False) %></td>
                                                                <td class="pf-col-amt pf-md" runat="server" visible='<%# ShowInternal %>'><asp:TextBox ID="txtMdPackProc" runat="server" CssClass="pf-num pf-md-in" Text='<%# NumText(Eval("md_processing"), "0.00") %>' Placeholder="-" AutoComplete="Off" ReadOnly="true"
                                                                    onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this);" onblur="formatRateTwoDecimal(this);"></asp:TextBox></td>
                                                                <td></td>
                                                            </tr>
                                                            <%-- 17-12-2026 MUKESH BHAGAT (formulation A6): Margin % and Margin amount are no longer used - the two rows below are rendered only when FORMULATION_VR2 = N
                                                                 (old screen); with the switch on they are replaced by the per-pack Discount and Freight Cost rows that follow. --%>
                                                            <tr class="pf-sub" runat="server" visible='<%# Not Vr2() %>'>
                                                                <td colspan="2" class="pf-right">Margin (%) <span class="pf-muted">on SKU price + material + processing</span></td>
                                                                <td class="pf-right"><asp:TextBox ID="txtPackMargin" runat="server" CssClass="pf-num pf-margin-in" Text='<%# NumText(Eval("margin_pct"), "0.##") %>' Placeholder="0.00 %" AutoComplete="Off"
                                                                    onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this); pfRecalc(this);" onblur="formatRateTwoDecimal(this); pfRecalc(this);"></asp:TextBox></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'><%# PackFigText(Eval("pack_size"), "margin", True) %></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'><%# PackFigText(Eval("pack_size"), "margin", False) %></td>
                                                                <td class="pf-col-amt pf-md" runat="server" visible='<%# ShowInternal %>'><asp:TextBox ID="txtMdPackMargin" runat="server" CssClass="pf-num pf-md-in" Text='<%# NumText(Eval("md_margin"), "0.##") %>' Placeholder="- %" AutoComplete="Off" ReadOnly="true"
                                                                    onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this);" onblur="formatRateTwoDecimal(this);"></asp:TextBox></td>
                                                                <td></td>
                                                            </tr>
                                                            <tr class="pf-sub" runat="server" visible='<%# Not Vr2() %>'>
                                                                <td colspan="2" class="pf-right">Margin amount per kg</td>
                                                                <td class="pf-right">&#8377; <span class="pf-margin-amt">0.00</span></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'></td>
                                                                <td class="pf-md" runat="server" visible='<%# ShowInternal %>'></td>
                                                                <td></td>
                                                            </tr>
                                                            <%-- 07-12-2026 MUKESH BHAGAT: Discount commented out - not needed now
                                                            <tr class="pf-sub">
                                                                <td colspan="2" class="pf-right">Discount <span class="pf-muted">(per kg, deducted)</span></td>
                                                                <td class="pf-right">- &#8377; <span class="pf-discount-amt">0.00</span></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'></td>
                                                                <td class="pf-md" runat="server" visible='<%# ShowInternal %>'></td>
                                                                <td></td>
                                                            </tr>
                                                            --%>
                                                            <%-- 17-12-2026 MUKESH BHAGAT (formulation A6): per-pack Discount (deducted) and Freight Cost (added), Rs per kg. total = base - discount + freight --%>
                                                            <tr class="pf-sub" runat="server" visible='<%# Vr2() %>'>
                                                                <td colspan="2" class="pf-right">Discount <span class="pf-muted">(&#8377; per kg, deducted)</span></td>
                                                                <td class="pf-right"><asp:TextBox ID="txtPackDisc" runat="server" CssClass="pf-num pf-disc-in" Text='<%# NumText(Eval("discount_amt"), "0.00") %>' Placeholder="0.00" AutoComplete="Off"
                                                                    onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this); pfRecalc(this);" onblur="formatRateTwoDecimal(this); pfRecalc(this);"></asp:TextBox></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'><%# PackFigText(Eval("pack_size"), "disc", True) %></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'><%# PackFigText(Eval("pack_size"), "disc", False) %></td>
                                                                <td class="pf-md" runat="server" visible='<%# ShowInternal %>'></td>
                                                                <td></td>
                                                            </tr>
                                                            <%-- 17-12-2026 MUKESH BHAGAT (depot freight addendum): the per-pack Freight Cost box and row are removed - freight is entered per depot x pack size in "Location-wise freight" below the packs (pch_freight_amt is saved as 0).
                                                            <tr class="pf-sub" runat="server" visible='<%# Vr2() %>'>
                                                                <td colspan="2" class="pf-right">Freight Cost <span class="pf-muted">(&#8377; per kg, added)</span></td>
                                                                <td class="pf-right"><asp:TextBox ID="txtPackFreight" runat="server" CssClass="pf-num pf-frt-in" Text='<%# NumText(Eval("freight_amt"), "0.00") %>' Placeholder="0.00" AutoComplete="Off"
                                                                    onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this); pfRecalc(this);" onblur="formatRateTwoDecimal(this); pfRecalc(this);"></asp:TextBox></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'><%# PackFigText(Eval("pack_size"), "frt", True) %></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'><%# PackFigText(Eval("pack_size"), "frt", False) %></td>
                                                                <td class="pf-md" runat="server" visible='<%# ShowInternal %>'></td>
                                                                <td></td>
                                                            </tr>
                                                            --%>
                                                            <tr class="pf-sub" runat="server" visible='<%# Not Vr2() AndAlso FreightAllowed() %>'>
                                                                <td colspan="2" class="pf-right">Freight <span class="pf-muted">(per kg)</span></td>
                                                                <td class="pf-right">&#8377; <span class="pf-freight-amt">0.00</span></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'></td>
                                                                <td class="pf-md" runat="server" visible='<%# ShowInternal %>'></td>
                                                                <td></td>
                                                            </tr>
                                                            <tr>
                                                                <td colspan="2" class="pf-right">Price per kg</td>
                                                                <td class="pf-right">&#8377; <span class="pf-total-amt">0.00</span></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowSentPack() %>'><%# PackFigText(Eval("pack_size"), "total", True) %></td>
                                                                <td class="pf-col-amt pf-right pf-lastc" runat="server" visible='<%# ShowAppPack() %>'><%# PackFigText(Eval("pack_size"), "total", False) %></td>
                                                                <td class="pf-md" runat="server" visible='<%# ShowInternal %>'></td>
                                                                <td></td>
                                                            </tr>
                                                        </tfoot>
                                                    </table>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>

                                                <%-- 02-11-2026 MUKESH BHAGAT: common to every pack size, entered after the packs (saved on every pack row; freight rate is saved on the formulation) --%>
                        <%-- 07-12-2026 MUKESH BHAGAT: Discount commented out - not needed now
                                <div>
                                    <label class="pf-label">Discount (&#8377; per kg / litre) <span class="pf-muted">deducted from the price</span></label>
                                    <asp:TextBox ID="txtComDiscount" runat="server" ClientIDMode="Static" CssClass="pf-num" Placeholder="0.00" AutoComplete="Off"
                                        onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this); pfRecalc(this);" onblur="formatRateTwoDecimal(this); pfRecalc(this);"></asp:TextBox>
                                </div>
                        --%>
                        <div class="pf-common" id="divFreight" runat="server">
                            <h5>Freight <span class="pf-muted">- common to every pack size</span></h5>
                            <div class="pf-common-grid">
                                <div>
                                    <label class="pf-label">Freight (&#8377; per kg / litre) <span class="pf-muted">added after margin</span></label>
                                    <asp:TextBox ID="txtComFreight" runat="server" ClientIDMode="Static" CssClass="pf-num" Placeholder="0.00" AutoComplete="Off"
                                        onkeypress="return allowRateTwoDecimal(event, this);" oninput="sanitizeRateTwoDecimal(this); pfRecalc(this);" onblur="formatRateTwoDecimal(this); pfRecalc(this);"></asp:TextBox>
                                </div>
                            </div>
                        </div>
                        <asp:Label ID="valPack" runat="server" ClientIDMode="Static" CssClass="dispatch-field-error"></asp:Label>
                    </asp:Panel>
                    <%-- 17-12-2026 MUKESH BHAGAT (depot freight addendum): "Location-wise freight" = INPUT grid, one row per depot picked after Shade, one column per ticked pack size,
                         Rs per kg (0 or more, up to 4 decimals). Built by the page script (pfDepotRender); read-only text wherever the packaging is read-only; the Material Dept never gets this section. --%>
                    <div id="pnlDepotFreight" runat="server" class="pf-depot" visible="false">
                        <div class="pf-depot-title"><b>Location-wise freight</b> <span class="pf-muted">- freight (&#8377; per kg) for every depot x pack size. Delivered price per kg = the pack's price per kg (after discount) + that depot's freight.</span></div>
                        <asp:Literal ID="litDepotData" runat="server"></asp:Literal>
                        <div id="pfDepotGrid"></div>
                    </div>
                </div>
                <%-- 08-12-2026 MUKESH BHAGAT: remarks, status and approval come after the packaging cost, just above the buttons --%>
                <div class="pf-section" id="pfSectionRemarks" runat="server">
                    <%-- 07-12-2026 MUKESH BHAGAT: the vendor's remarks, for HO / Material Dept --%>
                    <asp:Panel ID="pnlVendorRemarks" runat="server" Visible="false" Style="margin-top: 10px; padding: 8px 10px; border: 1px solid #b8daff; background: #eaf4ff; color: #004085; border-radius: 6px;">
                        <b>Vendor remarks - </b><asp:Label ID="lblVendorRemarks" runat="server"></asp:Label>
                    </asp:Panel>
                    <asp:Panel ID="pnlHoRemarks" runat="server" Visible="false" Style="margin-top: 8px; padding: 8px 10px; border-radius: 6px; font-size: 12px;">
                        <b>
                            <asp:Label ID="lblHoRemarksTitle" runat="server"></asp:Label></b>
                        <asp:Label ID="lblHoRemarks" runat="server"></asp:Label>
                    </asp:Panel>
                    <div id="divVerGrid" runat="server" class="pf-head-grid pf-ver-grid" style="margin-top: 8px;">
                        <div>
                            <label class="pf-label">Version / Status</label>
                            <div style="min-height: 26px; line-height: 1.4; font-weight: 600; color: var(--pf-theme);">
                                <asp:Label ID="lblVersionInfo" runat="server" Text="New - goes to HO for approval on submit"></asp:Label>
                            </div>
                            <div style="font-size: 11.5px; margin-top: 4px; line-height: 1.5;">
                                <asp:Literal ID="litLinks" runat="server"></asp:Literal>
                                <asp:Label ID="lblReadOnlyNote" runat="server" Style="color: #856404;"></asp:Label>
                            </div>
                        </div>
                        <div>
                            <label class="pf-label">Remarks / reason for change</label>
                            <asp:TextBox ID="txtRemarks" runat="server" MaxLength="500" AutoComplete="Off" Placeholder="Optional - stored with this version"></asp:TextBox>
                        </div>
                    </div>


                    <%-- 17-12-2026 MUKESH BHAGAT (A4): HO MAIN's renegotiation of an approved price --%>
                    <asp:Panel ID="pnlRenegoInfo" runat="server" Visible="false" Style="margin-top: 10px; padding: 8px 10px; border: 1px solid #c9b3f0; background: #f5efff; color: #3d2a66; border-radius: 6px; font-size: 12px;">
                        <b>Price renegotiation - </b><asp:Label ID="lblRenegoInfo" runat="server"></asp:Label>
                    </asp:Panel>
                    <asp:Panel ID="pnlRenegoOpen" runat="server" Visible="false" ClientIDMode="Static" Style="display: none; margin-top: 10px; padding: 10px; border: 1px solid #6f42c1; background: #f5efff; border-radius: 6px;">
                        <b>Renegotiate price (HO MAIN)</b> <span class="pf-muted">- opens this approved release so you can change the rates and send them to the vendor. The vendor must accept the revised price inside VMS.</span>
                        <label class="pf-label" style="margin-top: 6px;">Reason <span class="mandatory">*</span></label>
                        <asp:TextBox ID="txtRenegoReason" runat="server" ClientIDMode="Static" TextMode="MultiLine" Rows="2" MaxLength="500" Style="width: 100%;"></asp:TextBox>
                        <label class="pf-label" style="margin-top: 6px;">Effective from <span class="pf-muted">(optional - empty = on the vendor's acceptance; not in the past)</span></label>
                        <asp:TextBox ID="txtRenegoEffective" runat="server" ClientIDMode="Static" TextMode="Date" Style="width: 180px;"></asp:TextBox>
                        <span id="valRenego" class="dispatch-field-error"></span>
                        <div style="margin-top: 8px;">
                            <asp:Button ID="btnRenegoOpen" runat="server" ClientIDMode="Static" Text="Open renegotiation" CssClass="pf-btn pf-btn-primary" CausesValidation="false" OnClick="btnRenegoOpen_Click" OnClientClick="return pfRenegoCheck();" />
                        </div>
                    </asp:Panel>

                    <%-- HO approval (visible to HO only while the version is pending) --%>
                    <asp:Panel ID="pnlApproval" runat="server" Visible="false" Style="margin-top: 10px; padding: 10px; border: 1px solid #ffc107; background: #fffbe8; border-radius: 6px;">
                        <label class="pf-label">HO approval - remarks (mandatory to reject or to send a revised rate; e.g. the negotiated price)</label>
                        <asp:TextBox ID="txtHoRemarks" runat="server" TextMode="MultiLine" Rows="2" MaxLength="1000" Style="width: 100%;"></asp:TextBox>
                        <asp:Label ID="valHoRemarks" runat="server" CssClass="dispatch-field-error"></asp:Label>
                        <%-- 04-11-2026 MUKESH BHAGAT: a RATE REVISION is approved with an effective date; until then the previous release stays in force --%>
                        <div id="divEffective" runat="server" visible="false" style="margin-top: 8px;">
                            <label class="pf-label">Effective date <span class="mandatory">*</span> <span class="pf-muted">- the approved rates start on this date (today = at once); a release already in force stays until then</span></label>
                            <asp:TextBox ID="txtEffectiveFrom" runat="server" ClientIDMode="Static" TextMode="Date" Style="width: 180px;" onchange="var v=document.getElementById('valEffective'); if(v){v.innerHTML='';}"></asp:TextBox>
                            <asp:Label ID="valEffective" runat="server" ClientIDMode="Static" CssClass="dispatch-field-error"></asp:Label>
                        </div>
                        <asp:Label ID="lblReviseNote" runat="server" CssClass="pf-muted" Style="display: block; margin-top: 4px;"></asp:Label>
                    </asp:Panel>

                    <%-- Material Dept: compare with the nearest Berger site rate and suggest a price (internal - never shown to a vendor) --%>
                    <asp:Panel ID="pnlMaterial" runat="server" Visible="false" Style="margin-top: 10px; padding: 10px; border: 1px solid #8a6d1f; background: #fff8e6; border-radius: 6px;">
                        <b>Material Department review.</b> Compare with the Berger site cost shown and enter your suggested price for each raw material above, add remarks, then send to HO. The vendor will not see these figures.
                        <div style="margin-top: 4px;">
                            <asp:Label ID="lblFactories" runat="server" CssClass="pf-muted"></asp:Label>
                        </div>
                        <label class="pf-label" style="margin-top: 6px;">Remarks for HO</label>
                        <asp:TextBox ID="txtMaterialRemarks" runat="server" TextMode="MultiLine" Rows="2" MaxLength="1000" Style="width: 100%;"></asp:TextBox>
                        <asp:Label ID="valMaterial" runat="server" CssClass="dispatch-field-error"></asp:Label>
                    </asp:Panel>
                    <asp:Panel ID="pnlMaterialInfo" runat="server" Visible="false" Style="margin-top: 8px; padding: 8px 10px; border-radius: 6px; font-size: 12px; background: #fff8e6; color: #5c4a12; border: 1px solid #e6d9b0;">
                        <b>
                            <asp:Label ID="lblMaterialInfoTitle" runat="server"></asp:Label></b>
                        <asp:Label ID="lblMaterialInfo" runat="server"></asp:Label>
                    </asp:Panel>

                    <%-- vendor side of a HO counter-offer --%>
                    <asp:Panel ID="pnlVendorAccept" runat="server" Visible="false" Style="margin-top: 10px; padding: 10px; border: 1px solid #17a2b8; background: #e8f7fa; border-radius: 6px;">
                        <asp:Label ID="lblVendorAcceptNote" runat="server" Visible="false"></asp:Label>
                        <asp:Label ID="lblVendorAcceptDefault" runat="server"><b>HO has revised the rate.</b> Accept it as-is (for a rate revision HO then gives the final approval and the effective date), or change the opened rates above and submit a counter-proposal to HO.</asp:Label>
                    </asp:Panel>
                </div>
                <%-- 21-12-2026 MUKESH BHAGAT: step 4 - HO ticks the vendors that get this formulation (one, many or all) --%>
                <asp:Panel ID="pnlStdVendorPick" runat="server" CssClass="pf-section pf-vendor-pick" Visible="false">
                    <div class="pf-step" style="margin-top: 0;"><span class="pf-step-no">4</span> Choose the vendors <span class="pf-muted">- tick the vendors that get this formulation</span></div>
                    <div class="pf-vp-bar">
                        <input type="text" id="pfStdVenFind" class="form-control" placeholder="Search vendor name or code..." autocomplete="off" oninput="pfStdVenFilter();" />
                        <a href="#" class="pf-btn" onclick="return pfStdVen(true);">Select all<span id="pfVenAllHint"></span></a>
                        <a href="#" class="pf-btn" onclick="return pfStdVen(false);">Clear</a>
                        <span class="pf-vp-count"><b id="pfStdVenCount">0</b> of <span id="pfStdVenTotal">0</span> selected</span>
                    </div>
                    <div class="pf-vp-list">
                        <asp:CheckBoxList ID="cblStdVendors" runat="server" ClientIDMode="Static" RepeatColumns="3" RepeatLayout="Table" CellPadding="2"></asp:CheckBoxList>
                    </div>
                    <div class="pf-muted" style="margin-top: 4px;"><b>[own]</b> = this vendor already has a formulation for this product: it gets a new version and the old one is kept as history.</div>
                    <span id="valStdVendors" class="dispatch-field-error"></span>
                    <div id="pfStdReady" class="pf-ready"></div>
                </asp:Panel>
                <%-- 03-12-2026 MUKESH BHAGAT: every action button of the page sits in this footer bar at the bottom --%>
                <div class="pf-footer-bar"><div class="pf-actions">
                            <asp:Button ID="btnApprove" runat="server" Visible="false" Text="Approve" CssClass="pf-btn pf-btn-save" ClientIDMode="Static" OnClick="btnApprove_Click" OnClientClick="return pfCheckEffective() && rmConfirmPostback('btnApprove', 'approve');" />
                            <asp:Button ID="btnReject" runat="server" Visible="false" Text="Reject" CssClass="pf-btn" Style="background: #dc3545; border-color: #dc3545; color: #fff; font-weight: 600;" ClientIDMode="Static" OnClick="btnReject_Click" OnClientClick="return rmConfirmPostback('btnReject', 'submit');" />
                            <asp:Button ID="btnRenegotiate" runat="server" Visible="false" Text="Renegotiate price" CssClass="pf-btn" Style="background: #6f42c1; border-color: #6f42c1; color: #fff; font-weight: 600;" ClientIDMode="Static" CausesValidation="false" OnClientClick="return pfShowRenego();" />
                            <asp:Button ID="btnRenegoCancel" runat="server" Visible="false" Text="Cancel renegotiation" CssClass="pf-btn" Style="background: #6c757d; border-color: #6c757d; color: #fff;" ClientIDMode="Static" CausesValidation="false" OnClick="btnRenegoCancel_Click" OnClientClick="return confirm('Withdraw the price renegotiation? A revision already sent to the vendor is closed.');" />
                            <asp:Button ID="btnRevise" runat="server" Visible="false" Text="Revise rate &amp; send to vendor" CssClass="pf-btn pf-btn-primary" ClientIDMode="Static" OnClick="btnRevise_Click" />
                            <asp:Button ID="btnForward" runat="server" Visible="false" Text="Send to Material Dept" CssClass="pf-btn" Style="background: #8a6d1f; border-color: #8a6d1f; color: #fff; font-weight: 600;" ClientIDMode="Static" OnClientClick="return pfOpenMatPick();" />
                            <asp:Button ID="btnUseSuggested" runat="server" Visible="false" Text="Use suggested prices &amp; revise" CssClass="pf-btn" Style="background: #8a6d1f; border-color: #8a6d1f; color: #fff; font-weight: 600;" ClientIDMode="Static" OnClick="btnUseSuggested_Click" />
                            <asp:Button ID="btnMaterialSend" runat="server" Visible="false" Text="Send comparison to HO" CssClass="pf-btn pf-btn-save" ClientIDMode="Static" OnClick="btnMaterialSend_Click" OnClientClick="return rmConfirmPostback('btnMaterialSend', 'sendho');" />
                            <asp:Button ID="btnAccept" runat="server" Visible="false" Text="Accept revised rate" CssClass="pf-btn pf-btn-save" ClientIDMode="Static" OnClick="btnAccept_Click" OnClientClick="return rmConfirmPostback('btnAccept', 'approve');" />
                        <asp:Button ID="btnPropose" runat="server" Text="Propose change to this release" CssClass="pf-btn pf-btn-primary" ClientIDMode="Static" Visible="false" OnClick="btnPropose_Click" />
                        <asp:Button ID="btnSubmit" runat="server" Text="Submit" CssClass="pf-btn pf-btn-save" ClientIDMode="Static" Visible="false" OnClick="btnSubmit_Click" />
                        <asp:Button ID="btnSaveStd" runat="server" Text="Save standard formulation" CssClass="pf-btn pf-btn-save" ClientIDMode="Static" Visible="false" OnClick="btnSaveStd_Click" OnClientClick="return validateStdSave();" />
                        <asp:Button ID="btnCancel" runat="server" Text="Back" CssClass="pf-btn pf-back" OnClick="btnCancel_Click1" />
                </div></div>
            </div>
        </div>
    </div>
    <%-- 07-12-2026 MUKESH BHAGAT: "please wait" screen while a save / send / approve is running; blocks a second click --%>
    <style>
        #pfBusy { display: none; position: fixed; top: 0; left: 0; right: 0; bottom: 0; z-index: 100000; background: rgba(15, 30, 50, .45); align-items: center; justify-content: center; cursor: wait; }
        #pfBusy .pf-busy-box { background: #fff; border-radius: 12px; padding: 22px 34px; text-align: center; font-weight: 600; color: #1c3d5a; box-shadow: 0 10px 30px rgba(0, 0, 0, .25); }
        #pfBusy .pf-busy-spin { width: 38px; height: 38px; margin: 0 auto 12px; border: 4px solid #dbe4ee; border-top-color: #007bff; border-radius: 50%; animation: pfSpin .8s linear infinite; }
        @keyframes pfSpin { to { transform: rotate(360deg); } }
    </style>
    <div id="pfBusy" role="alert" aria-live="assertive">
        <div class="pf-busy-box"><div class="pf-busy-spin"></div>Please wait, saving...</div>
    </div>
    <script type="text/javascript">
        (function () {
            var names = ['btnRenegoOpen', 'btnRenegoCancel', 'btnStdVendorCopy', 'btnStdVendorRemove', 'btnStdCopyFrom', 'btnSubmit', 'btnSaveStd', 'btnApprove', 'btnReject', 'btnAccept', 'btnRevise', 'btnUseSuggested', 'btnPropose', 'btnMaterialSend', 'btnForwardConfirm'];
            var busy = false;
            function isSave(id) { return names.indexOf((id || '').split(/[$]/).pop()) >= 0; }
            function show() {
                busy = true;
                if (document.activeElement && document.activeElement.blur) { document.activeElement.blur(); }
                document.getElementById('pfBusy').style.display = 'flex';
            }
            /* buttons that post directly; a handler that returned false (validation / confirm cancelled) has prevented the default */
            document.addEventListener('click', function (e) {
                var t = e.target;
                if (!e.defaultPrevented && t && t.type === 'submit' && isSave(t.id)) { show(); }
            });
            /* buttons that confirm in a popup first and then call __doPostBack */
            function hook() {
                var original = window.__doPostBack;
                if (typeof original !== 'function') { return; }
                window.__doPostBack = function (target, argument) {
                    if (isSave(target)) { show(); }
                    return original(target, argument);
                };
            }
            if (document.readyState === 'loading') { document.addEventListener('DOMContentLoaded', hook); } else { hook(); }
            document.addEventListener('keydown', function (e) { if (busy && (e.key === 'Enter' || e.key === ' ')) { e.preventDefault(); } }, true);
            window.addEventListener('pageshow', function () { busy = false; document.getElementById('pfBusy').style.display = 'none'; });   /* browser Back must not show the loader */
        })();
    </script>
</asp:Content>
