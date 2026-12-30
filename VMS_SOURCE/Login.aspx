<%@ Page Language="VB" AutoEventWireup="false" CodeFile="Login.aspx.vb" Inherits="Login" %>

<!doctype html>
<html lang="en">
<head runat="server">
    <!-- Required meta tags -->
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1, shrink-to-fit=no">
    <title>:: Welcome to Vendor Management System ::</title>
     <link rel="shortcut icon" href="images/favicon.png" type="image/x-icon" />
    <link href="includes/style.css?v=@DateTime.Now.ToString()" rel="stylesheet" type="text/css" />
    <link href="includes/bootstrap.min.css" rel="stylesheet" type="text/css" />
    <link href="includes/upgrad-style.css?v=@DateTime.Now.ToString()" rel="stylesheet" type="text/css" />

    <script type="text/javascript">
        var _gaq = _gaq || [];
        _gaq.push(['_setAccount', 'UA-33450822-1']);
        _gaq.push(['_trackPageview']);

        (function () {
            var ga = document.createElement('script'); ga.type = 'text/javascript'; ga.async = true;
            ga.src = ('https:' == document.location.protocol ? 'https://ssl' : 'http://www') + '.google-analytics.com/ga.js';
            var s = document.getElementsByTagName('script')[0]; s.parentNode.insertBefore(ga, s);
        })();
    </script>
    <script type="text/javascript" src="Scripts/Validate_support.js"></script>
    <script type="text/javascript" src="Scripts/FunctionValidator.js"></script>
    <script type="text/javascript" src="Scripts/ValidationLogin.js"></script>
    <script type="text/javascript" src="Scripts/Messages.js"></script>
    <script type="text/javascript">
        function newwindow(strUrl, strtarget) {
            var docwindow = window.open(strUrl, strtarget, 'width=600, height=400, toolbar=no, location=no, directories=yes , status=no, menubar=no, scrollbars=yes, copyhistory=yes, resizable=yes');
        }

        function fnWindowSpan(strUrl, strtarget) {
            window.open(strUrl, strtarget, "status=no,toolbar=no,menubar=no,location=no,scrollbars=no,modal=no,resizable=no");
        }
    </script>
    <script>
        function togglePasswordVisibility(inputId, iconContainer) {
            var input = document.getElementById(inputId);
            var eyeIcon = iconContainer.querySelector('.fa-eye');
            var eyeSlashIcon = iconContainer.querySelector('.fa-eye-slash');

            if (input.type === 'password') {
                input.type = 'text';
                eyeIcon.classList.add('d-none');
                eyeSlashIcon.classList.remove('d-none');
            } else {
                input.type = 'password';
                eyeIcon.classList.remove('d-none');
                eyeSlashIcon.classList.add('d-none');
            }
        }
    </script>
    <%-- Modified-by MUKESH BHAGAT on 28-12-2026 : mobile friendly login - on phones / short screens the page scrolls and the disclaimer
         sits below the form (it was fixed over the captcha and the Login button). Kept in the page so phones do not use an old cached css file. --%>
    <style type="text/css">
        @media (max-width: 768px), (max-height: 640px) {
            body.loginBg { height: auto; min-height: 100vh; }
            .loginFullBody { position: static; width: 100%; height: auto; padding: 12px 0; }
            .loginCBox { min-height: 0; margin-bottom: 0; }
            .loginFormArea { padding-bottom: 12px; }
            .copyRight { position: static; padding: 4px 10px 12px; }
            .transBg { position: static; }
        }

        @media (max-width: 768px), (max-width: 991px) and (max-height: 500px) {
            /* phone held sideways : same single column as upright */
            .mobDisplyNan { display: none; }
            .loginCBox .col-md-5 { flex: 0 0 100%; max-width: 100%; }
            .loginCBox { max-width: 460px; width: calc(100% - 20px); border-radius: 16px; background-color: rgba(255, 255, 255, 0.85); }
            .loginFormArea { padding: 14px 12px 8px; }
            #register { width: 100%; }
            .vmsLogo { height: 64px; }
            .vmsSubTitle { margin-bottom: 12px; }
            /* 16px stops the iPhone from zooming in when a box is tapped */
            #register .form-control { font-size: 16px; height: 44px; }
            .pwShowHideIcon { top: 41px; padding: 10px 6px; right: 2px; }
            #imgCaptcha { display: block; flex: 0 0 auto; width: 150px; height: 46px; }
            #lnkNewCode { padding: 12px 6px; font-size: 14px; white-space: nowrap; }
            .changPw { padding: 6px 0; font-size: 14px; }
            .loginBtnView { min-height: 46px; font-size: 16px; }
            .supportLink ul { margin-top: 14px; }
            .supportLink ul li a { display: inline-block; padding: 8px 0; }
        }
    </style>
</head>
<body class="loginBg">
    <form id="form1" runat="server">
        <div class="loginFullBody">
            <div class="loginCBox" id="page_content">
                <div class="row">
                    <div class="col-md-7 mobDisplyNan">
                        <div class="leftSubBg">
                            <div class="compyDtls">
                                <img id="logo" class="bLogo" src="images/logo-new.jpg" alt="Best Wall Paint Colors, House Painting Colors" title="Lewis Berger Paints" />
                                <h3 class="bTitle" id="since">Berger Paints India Limited</h3>
                            </div>
                        </div>
                    </div>
                    <div class="col-md-5">
                        <div class="loginFormArea">
                            <div class="vmsCompanyDtls">
                                <img class="vmsLogo" src="images/globe.jpg" alt="Logo" />
                                <h3 class="vmsTitle">VENDOR MANAGEMENT SYSTEM</h3>
                                <p class="vmsSubTitle">This platform facilitates supply management of Vendor produced FG products</p>
                                <div id="register">
                                    <div class="row">
                                        <div class="col-md-12">
                                            <div class="form-group">
                                                <label class="form-control-label">Username:<span class="mandatory">*</span></label>
                                                <asp:TextBox ID="txtUserId" MaxLength="20" class="form-control" runat="server" placeholder="Enter here..."></asp:TextBox>
                                            </div>
                                        </div>
                                        <div class="col-md-12">
                                            <div class="pRelative">
                                                <label class="form-control-label">Password:<span class="mandatory">*</span></label>
                                                <asp:TextBox ID="txtPassword" MaxLength="20" class="form-control" runat="server" TextMode="Password" placeholder="Enter here..."></asp:TextBox>
                                                <div class="pwShowHideIcon" onclick="togglePasswordVisibility('<%= txtPassword.ClientID %>', this)">
                                                    <i class="fas fa-eye"></i>
                                                    <i class="fas fa-eye-slash d-none"></i>
                                                </div>
                                            </div>
                                        </div>
                                        <%-- Modified-by MUKESH BHAGAT on 21-12-2026 : VAPT point 3 - captcha --%>
                                        <div class="col-md-12">
                                            <div class="form-group mt-2">
                                                <label class="form-control-label">Enter the code shown:<span class="mandatory">*</span></label>
                                                <div class="d-flex align-items-center" style="gap:8px">
                                                    <img id="imgCaptcha" src="LoginCaptcha.ashx" alt="Captcha" width="150" height="46" style="border:1px solid #ddd;border-radius:4px" />
                                                    <a id="lnkNewCode" href="#" onclick="document.getElementById('imgCaptcha').src='LoginCaptcha.ashx?r='+new Date().getTime();return false;" title="Show another code">&#x21bb; New code</a>
                                                </div>
                                                <asp:TextBox ID="txtCaptcha" MaxLength="5" class="form-control mt-1" runat="server" autocomplete="off" placeholder="Enter code..."></asp:TextBox>
                                            </div>
                                        </div>
                                        <div class="col-md-12">
                                            <div class="form-group">
                                                <a href="ChangePasswordLink_New.aspx" class="changPw">Change Password ?</a>
                                            </div>
                                        </div>
                                        <div class="col-md-12">
                                            <asp:Button ID="imgbtnLogin" runat="server" Text="Login" CssClass="btn btn-primary loginBtnView" />
                                            <asp:Label ID="lblError" CssClass="errormsg" Visible="true" runat="server"></asp:Label>
                                            <%-- Modified-by MUKESH BHAGAT on 22-12-2026 : countdown shown as a clear warning box (was an xx-small red line) --%>
                                        <div id="divLockMsg" role="alert" style="display:none;width:100%;margin-top:12px;padding:12px 14px;border:1px solid #f5c2c0;border-left:5px solid #d32f2f;border-radius:8px;background:#fdecea;color:#b71c1c;font-family:inherit;font-size:15px;font-weight:600;line-height:1.4;text-align:center;"></div>
                                        </div>
                                        <asp:HiddenField ID="hdnNavgr" runat="server" />
                                        <span id="UsrErrMsg" class="errormsg"></span>
                                        <asp:Label ID="lblErrorMessage" Visible="false" runat="server" CssClass="errormsg"></asp:Label>
                                        <%-- Modified-by MUKESH BHAGAT on 21-12-2026 : VAPT point 3 - lockout countdown (seconds come from the server) --%>
                                        <asp:HiddenField ID="hdnLockSeconds" runat="server" Value="0" />
                                    </div>
                                    <script type="text/javascript">
                                        (function () {
                                            var left = parseInt(document.getElementById('<%= hdnLockSeconds.ClientID %>').value, 10) || 0;
                                            if (left <= 0) return;
                                            var btn = document.getElementById('<%= imgbtnLogin.ClientID %>');
                                            var box = document.getElementById('divLockMsg');
                                            var end = Date.now() + left * 1000;
                                            function pad(n) { return (n < 10 ? '0' : '') + n; }
                                            function tick() {
                                                var s = Math.max(0, Math.ceil((end - Date.now()) / 1000));
                                                if (s <= 0) { box.style.display = 'none'; btn.disabled = false; return; }
                                                box.style.display = 'block';
                                                box.innerHTML = '&#9888; Too many failed attempts.<br/>Login is locked. Try again in <span style="font-size:22px;font-weight:700;letter-spacing:1px;">' + pad(Math.floor(s / 60)) + ':' + pad(s % 60) + '</span>';
                                                btn.disabled = true;
                                                setTimeout(tick, 500);
                                            }
                                            tick();
                                        })();
                                    </script>
                                </div>
                                <div class="supportLink">
                                    <ul>
                                        <li>
                                            <a href="Contacts.html" target="_blank" title="Contact Us">Contact Us</a>
                                        </li>
                                        <li>
                                            <a href="Faqs_info.html" target="_blank" title="Help">Help</a>
                                        </li>
                                    </ul>
                                </div>
                            </div>
                            <div id="tralert" runat="server" style="display: none;">
                                <img alt="" src="images/warning_logo.jpg" />
                                <img alt="" src="images/ie_logo.jpg" /><br />
                                <span style="background-color: #FFFFFF; color: #CC3300; font-size: 11pt; font-weight: bold;">Use Internet Explorer 6 or Higher Version</span>
                                <img alt="" src="images/mozilla_logo.jpg" />&nbsp;&nbsp;<img alt="" src="images/opera_logo.png" />
                                <img alt="" src="images/google-chrome_logo.jpg" />
                                <img alt="" src="images/netscape_logo.png" /><br />
                                <span>If You Use Other Browsers Application may not work properly</span>
                            </div>
                        </div>
                        <p class="copyRight">© Copyright 2012 Management and Computer Consultant. <a href="https://mccit.co.in/" target="_blank" title="Management and Computer Consultants">www.mccit.co.in</a></p>
                    </div>
                </div>
            </div>
        </div>
        <div class="transBg">
            <div id="notice" class="disclaimerTx">
                <ul id="notice_nav">
                    <li><a id="current" href="#" title="Disclaimer">Disclaimer</a></li>
                </ul>
            </div>
            <p class="dclimCont" id="notice_content">Use of this system is restricted to Authorized Users only. This computer system is a private property of the company and may only be used those individuals authorized by the company management in accordance with Management and Computer Consultants, system policies. Unauthorized, illegal or improper use of this system may result in disciplinary action against the violators and may also lead to criminal prosecution. All the users of this computer system should be aware that any information placed in the system is subject to close monitoring and is not subject to any expectation of privacy. By accessing this system, the User Agrees to The Terms &amp; Conditions of the firm.</p>
        </div>
        <%-- Modified-by MUKESH BHAGAT on 22-12-2026 : login messages shown as a pop-up (was a small red line under the button) --%>
        <div id="vmsMsgOverlay" style="display:none;position:fixed;inset:0;background:rgba(0,0,0,.45);z-index:9999;align-items:center;justify-content:center;">
            <div role="alertdialog" aria-modal="true" aria-labelledby="vmsMsgTitle" style="background:#fff;border-radius:10px;max-width:380px;width:90%;padding:24px 22px 18px;box-shadow:0 8px 30px rgba(0,0,0,.25);text-align:center;font-family:inherit;">
                <div style="width:46px;height:46px;border-radius:50%;background:#fdecea;color:#c62828;font-size:26px;line-height:46px;margin:0 auto 10px;font-weight:700;">!</div>
                <div id="vmsMsgTitle" style="font-size:17px;font-weight:600;color:#222;margin-bottom:6px;">Login</div>
                <div id="vmsMsgText" style="font-size:14px;color:#444;margin-bottom:18px;"></div>
                <button type="button" id="vmsMsgOk" class="btn btn-primary" style="min-width:110px;" onclick="vmsCloseLoginPopup()">OK</button>
            </div>
        </div>
        <script type="text/javascript">
            function vmsLoginPopup(msg) {
                document.getElementById("vmsMsgText").textContent = msg;
                document.getElementById("vmsMsgOverlay").style.display = "flex";
                document.getElementById("vmsMsgOk").focus();
            }
            function vmsCloseLoginPopup() {
                document.getElementById("vmsMsgOverlay").style.display = "none";
                var c = document.getElementById("<%= txtCaptcha.ClientID %>"); if (c) { c.value = ""; }
            }
            document.addEventListener("keydown", function (e) {
                if (document.getElementById("vmsMsgOverlay").style.display === "flex" && (e.key === "Escape" || e.key === "Enter")) { e.preventDefault(); vmsCloseLoginPopup(); }
            });
        </script>
    </form>
</body>
</html>
