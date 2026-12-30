// Copyright (c) by DNN Community
//
// DNN Community licenses this file to you under the MIT license.
//
// See the LICENSE file in the project root for more information.
//
// Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated
// documentation files (the "Software"), to deal in the Software without restriction, including without limitation
// the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and
// to permit persons to whom the Software is furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all copies or substantial portions
// of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED
// TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL
// THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF
// CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
// DEALINGS IN THE SOFTWARE.

namespace DotNetNuke.Modules.ActiveForums
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Reflection;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Web;
    using System.Web.UI.WebControls;

    using DotNetNuke.Entities.Portals;
    using DotNetNuke.Entities.Users;
    using DotNetNuke.Framework;
    using DotNetNuke.Framework.Providers;
    using DotNetNuke.Modules.ActiveForums.Entities;
    using DotNetNuke.Modules.ActiveForums.Enums;
    using DotNetNuke.Modules.ActiveForums.Extensions;
    using DotNetNuke.Modules.ActiveForums.Helpers;
    using DotNetNuke.Modules.ActiveForums.Services.Cache;
    using DotNetNuke.Security.Permissions;

    public abstract partial class Utilities
    {
        internal static CultureInfo DateTimeStringCultureInfo = new CultureInfo("en-US", true);

        internal static string ParseTokenConfig(int moduleId, string template, string group, ControlsConfig config)
        {
            if (string.IsNullOrEmpty(template))
            {
                return string.Empty;
            }

            if (!template.Contains(Globals.ForumsControlsRegisterAMTag))
            {
                template = Globals.ForumsControlsRegisterAMTag + template;
            }

            template = ParseSpacer(template);

            var li = DotNetNuke.Modules.ActiveForums.Controllers.TokenController.TokensList(moduleId, group);
            if (li != null)
            {
                template = li.Aggregate(template, (current, tk) => current.Replace(tk.TokenTag, tk.TokenReplace));
            }

            template = template.Replace("[PARAMKEYS:GROUPID]", ParamKeys.GroupId);
            template = template.Replace("[PARAMKEYS:FORUMID]", ParamKeys.ForumId);
            template = template.Replace("[PARAMKEYS:TOPICID]", ParamKeys.TopicId);
            template = template.Replace("[PARAMKEYS:VIEWTYPE]", ParamKeys.ViewType);
            template = template.Replace("[PARAMKEYS:QUOTEID]", ParamKeys.QuoteId);
            template = template.Replace("[PARAMKEYS:REPLYID]", ParamKeys.ReplyId);
            template = template.Replace("[PARAMKEYS:AUTHORID]", ParamKeys.AuthorId);
            template = template.Replace("[VIEWS:TOPICS]", Views.Topics);
            template = template.Replace("[VIEWS:TOPIC]", Views.Topic);
            template = template.Replace("[PAGEID]", config.PageId.ToString());
            template = template.Replace("[SITEID]", config.PortalId.ToString());
            template = template.Replace("[INSTANCEID]", config.ModuleId.ToString());
            template = template.Replace("[PORTALID]", config.PortalId.ToString());
            template = template.Replace("[MODULEID]", config.ModuleId.ToString());

            return template;
        }

        internal static string GetTemplate(string filePath)
        {
            var sPath = filePath;

            if (!sPath.Contains(@"\\") && !sPath.Contains(@":\"))
            {
                sPath = DotNetNuke.Modules.ActiveForums.Utilities.MapPath(filePath);
            }

            var sContents = string.Empty;
            if (File.Exists(sPath))
            {
                try
                {
                    var objStreamReader = File.OpenText(sPath);
                    sContents = objStreamReader.ReadToEnd();
                    objStreamReader.Close();
                }
                catch (Exception exc)
                {
                    sContents = exc.Message;
                }
            }

            return sContents;
        }

        internal static string BuildToolbar(int portalId, int forumModuleId, int forumTabId, int moduleId, int tabId, ForumUserInfo forumUser, Uri requestUri, string rawUrl, string locale)
        {
            string cacheKey = string.Format(CacheKeys.Toolbar, moduleId, forumUser.CurrentUserType, locale);
            string sToolbar = SettingsBase.GetModuleSettings(moduleId).CacheTemplates ? Convert.ToString(DotNetNuke.Modules.ActiveForums.Services.Cache.SettingsCache.Retrieve(moduleId, cacheKey)) : string.Empty;
            if (string.IsNullOrEmpty(sToolbar))
            {
                sToolbar = DotNetNuke.Modules.ActiveForums.Controllers.TemplateController.Template_Get(forumModuleId, Enums.TemplateType.ToolBar, SettingsBase.GetModuleSettings(moduleId).DefaultFeatureSettings.TemplateFileNameSuffix, forumUser);
                sToolbar = Utilities.ParseToolBar(template: sToolbar, portalId: portalId, forumTabId: forumTabId, forumModuleId: forumModuleId, tabId: tabId, moduleId: moduleId, forumUser: forumUser, requestUri: requestUri, rawUrl: rawUrl);
                if (SettingsBase.GetModuleSettings(moduleId).CacheTemplates)
                {
                    DotNetNuke.Modules.ActiveForums.Services.Cache.SettingsCache.Store(moduleId: moduleId, cacheKey: cacheKey, sToolbar);
                }
            }

            return sToolbar;
        }

        internal static string ParseToolBar(string template, int portalId, int forumTabId, int forumModuleId, int tabId, int moduleId, ForumUserInfo forumUser, Uri requestUri, string rawUrl, int forumId = 0)
        {
            var portalSettings = new PortalSettingsHelper().GetPortalSettings(portalId);
            var language = forumUser?.UserInfo?.Profile?.PreferredLocale ?? portalSettings?.DefaultLanguage;
            StringBuilder templateStringBuilder = new StringBuilder(template);
            templateStringBuilder = DotNetNuke.Modules.ActiveForums.Services.Tokens.TokenReplacer.MapLegacyToolbarTokenSynonyms(templateStringBuilder, portalSettings, language);

            if (forumId > 0)
            {
                var forumInfo = DotNetNuke.Modules.ActiveForums.Controllers.ForumController.Instance.GetById(forumModuleId, forumId);
                templateStringBuilder = DotNetNuke.Modules.ActiveForums.Services.Tokens.TokenReplacer.ReplaceForumTokens(templateStringBuilder, forumInfo, new PortalSettingsHelper().GetPortalSettings(portalId), SettingsBase.GetModuleSettings(forumModuleId), new Services.URLNavigator().NavigationManager(), forumUser, tabId, forumUser.CurrentUserType, requestUri, rawUrl);
                templateStringBuilder = DotNetNuke.Modules.ActiveForums.Services.Tokens.TokenReplacer.RemovePrefixedToken(templateStringBuilder, "DCF:TOOLBAR-SEARCHTEXT");
            }
            else
            {
                templateStringBuilder = DotNetNuke.Modules.ActiveForums.Services.Tokens.TokenReplacer.RemovePrefixedToken(templateStringBuilder, "FORUM:TOOLBAR-SEARCHTEXT");
            }

            templateStringBuilder = DotNetNuke.Modules.ActiveForums.Services.Tokens.TokenReplacer.ReplaceForumControlTokens(templateStringBuilder, new PortalSettingsHelper().GetPortalSettings(portalId), forumUser, forumTabId, forumModuleId, tabId, moduleId, requestUri, rawUrl);
            return Utilities.LocalizeControl(templateStringBuilder.ToString());
        }

        public static string CleanStringForUrl(string text)
        {
            text = text.Trim();
            text = text.Replace(":", string.Empty);
            text = DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(@"[^\w]", RegexOptions.Compiled | RegexOptions.IgnoreCase).Replace(text, "-");
            text = DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(@"([-]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase).Replace(text, "-");
            if (text.EndsWith("-"))
            {
                text = text.Substring(0, text.Length - 1);
            }

            return text;
        }

        internal static bool HasFloodIntervalPassed(int floodInterval, DotNetNuke.Modules.ActiveForums.Entities.ForumUserInfo forumUser, DotNetNuke.Modules.ActiveForums.Entities.ForumInfo forumInfo)
        {
            /* flood interval check passes if
            1) flood interval <= 0 (disabled)
            2) user is unauthenticated; if not, captcha is enabled for anonymous users
            3) user is an admin or superuser
            4) user is designated as a trusted user for the forum
            5) user has moderator (edit, delete, approve) permissions for the forum
            6) user has never posted
            7) time span for since user's last post or reply exceeds flood interval*/
            return floodInterval <= 0
                   || forumUser == null
                   || forumUser.IsAnonymous
                   || forumUser.IsAdmin
                   || forumUser.IsSuperUser
                   || Utilities.IsTrusted((int)forumInfo.FeatureSettings.DefaultTrustValue, userTrustLevel: forumUser.TrustLevel, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(forumInfo.Security.TrustRoleIds, forumUser.UserRoleIds), forumInfo.FeatureSettings.AutoTrustLevel, forumUser.PostCount)
                   || DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(forumInfo.Security.ModerateRoleIds, forumUser.UserRoleIds)
                   || (forumUser.DateLastPost == null)
                   || (forumUser.DateLastPost != null && DateTime.UtcNow.Subtract((DateTime)forumUser.DateLastPost).TotalSeconds > floodInterval)
                   || (forumUser.DateLastReply != null && DateTime.UtcNow.Subtract((DateTime)forumUser.DateLastReply).TotalSeconds > floodInterval);
        }

        internal static bool HasEditIntervalPassed(int editInterval, DotNetNuke.Modules.ActiveForums.Entities.ForumUserInfo forumUser, DotNetNuke.Modules.ActiveForums.Entities.ForumInfo forumInfo, DotNetNuke.Modules.ActiveForums.Entities.IPostInfo postInfo)
        {
            /* edit interval check passes if
            1) edit interval <= 0 (disabled)
            2) user is unauthenticated; if not, captcha is enabled for anonymous users
            3) user is an admin or superuser
            4) user is designated as a trusted user for the forum
            5) user has moderator (edit, delete, approve) permissions for the forum
            6) time span since post exceeds edit interval
            */

            return editInterval <= 0
                   || forumUser == null
                   || forumUser.IsAdmin
                   || forumUser.IsSuperUser
                   || Utilities.IsTrusted((int)forumInfo.FeatureSettings.DefaultTrustValue, userTrustLevel: forumUser.TrustLevel, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(forumInfo.Security.TrustRoleIds, forumUser.UserRoleIds), forumInfo.FeatureSettings.AutoTrustLevel, forumUser.PostCount)
                   || DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(forumInfo.Security.ModerateRoleIds, forumUser.UserRoleIds)
                   || (postInfo?.Content?.DateCreated != null && DateTime.UtcNow.Subtract(postInfo.Content.DateCreated).TotalMinutes > editInterval);
        }

        public static bool IsTrusted(int forumTrustLevel, int userTrustLevel, bool isTrustedRole, int autoTrustLevel = 0, int userPostCount = 0)
        {
            // Never trust users with trust level -1 (This overrides everything)
            if (userTrustLevel == -1)
            {
                return false;
            }

            // Always trust users with trust level 1 or in a trusted role or the forum trusts by default
            if (userTrustLevel == 1 || isTrustedRole || forumTrustLevel > 0)
            {
                return true;
            }

            // Check to see if the user should be trusted based on post count settings
            if (autoTrustLevel > 0 && userPostCount >= autoTrustLevel)
            {
                return true;
            }

            // If we get this far, the user must not be trusted.
            return false;
        }

        public static DateTime NullDate() => new DateTime(1900, 1, 1).ToUniversalTime();


        public static string GetHost()
        {
            string strHost;
            if (HttpContext.Current.Request.IsSecureConnection)
            {
                strHost = string.Concat(Common.Globals.AddHTTP(Common.Globals.GetDomainName(HttpContext.Current.Request)), "/").Replace("http://", "https://");
            }
            else
            {
                strHost = string.Concat(Common.Globals.AddHTTP(Common.Globals.GetDomainName(HttpContext.Current.Request)), "/");
            }

            return strHost.ToLowerInvariant();
        }

        public static string NavigateURL(int tabId)
        {
            return new DotNetNuke.Modules.ActiveForums.Services.URLNavigator().NavigateURL(tabId);
        }

        public static string NavigateURL(int tabId, string controlKey, params string[] additionalParameters)
        {
            var ti = DotNetNuke.Entities.Tabs.TabController.Instance.GetTab(tabId, -1, false);
            if (ti == null)
            {
                return new DotNetNuke.Modules.ActiveForums.Services.URLNavigator().NavigateURL(-1);
            }
            else
            {
                DotNetNuke.Abstractions.Portals.IPortalSettings portalSettings = new PortalSettingsHelper().GetPortalSettings(ti.PortalID);
                return Utilities.NavigateURL(tabId, portalSettings, controlKey, additionalParameters);
            }
        }

        public static string NavigateURL(int tabId, DotNetNuke.Abstractions.Portals.IPortalSettings portalSettings, string controlKey, params string[] additionalParameters)
        {
            return new DotNetNuke.Modules.ActiveForums.Services.URLNavigator().NavigateURL(tabId, portalSettings, controlKey, additionalParameters);
        }

        public static string NavigateURL(int tabId, string controlKey, string pageName, int portalId, params string[] additionalParameters)
        {
            if (portalId == -1 || string.IsNullOrWhiteSpace(pageName))
            {
                return new DotNetNuke.Modules.ActiveForums.Services.URLNavigator().NavigateURL(tabId, controlKey, additionalParameters);
            }

            var ti = DotNetNuke.Entities.Tabs.TabController.Instance.GetTab(tabId, portalId, false);
            var sURL = additionalParameters.ToList().Aggregate(Common.Globals.ApplicationURL(tabId), (current, p) => current + "&" + p);

            pageName = CleanStringForUrl(pageName);
            DotNetNuke.Abstractions.Portals.IPortalSettings portalSettings = new PortalSettingsHelper().GetPortalSettings(portalId);
            return Common.Globals.FriendlyUrl(ti, sURL, pageName, portalSettings);
        }

        public static void BindEnum(DropDownList pDDL, Type enumType, string pColValue, bool addEmptyValue, bool localize, int excludeIndex)
        {
            pDDL.Items.Clear();

            var values = Enum.GetValues(enumType);

            if (addEmptyValue)
            {
                pDDL.Items.Add(new ListItem(string.Empty, "-1"));
            }

            for (var i = 0; i < values.Length; i++)
            {
                if (i == excludeIndex)
                {
                    continue;
                }

                var key = Convert.ToInt32(Enum.Parse(enumType, values.GetValue(i).ToString()));
                var text = Convert.ToString(Enum.Parse(enumType, values.GetValue(i).ToString()));
                if (localize)
                {
                    text = string.Concat("[RESX:", text, "]");
                }

                pDDL.Items.Add(new ListItem(text, key.ToString()));
            }

            if (pColValue != string.Empty)
            {
                pDDL.SelectedValue = Enum.Parse(enumType, pColValue).ToString();
            }
        }

        internal static string PrepareForEdit(int portalId, int moduleId, string themePath, string text, bool allowHTML, EditorType editorType)
        {
            if (!allowHTML || editorType == EditorType.TEXTBOX)
            {
                text = DecodeBrackets(text);
                text = ReplaceHtmlBreakTagWithNewLine(text);
                text = DotNetNuke.Modules.ActiveForums.Controllers.FilterController.RemoveFilterWords(portalId, moduleId, themePath, text, true, !allowHTML, HttpContext.Current.Request.Url);
            }

            return text;
        }

        internal static string ReplaceLink(Match match, string currentSite, string text)
        {
            const int maxLengthAutoLinkLabel = 47;
            const string outSite = "<a href=\"{0}\" target=\"_blank\" rel=\"nofollow\">{1}</a>";
            const string inSite = "<a href=\"{0}\">{1}</a>";
            var url = match.Value;

            if (url.ToLowerInvariant().Contains("jpg") || url.ToLowerInvariant().Contains("gif") || url.ToLowerInvariant().Contains("png") || url.ToLowerInvariant().Contains("jpeg"))
            {
                return url;
            }

            // Ignore it when there is a preceeding a or img.
            var xStart = 0;
            if ((match.Index - 10) > 0)
            {
                xStart = match.Index - 10;
            }

            if (text.Substring(xStart, 10).ToLowerInvariant().Contains("href"))
            {
                return url;
            }

            if (text.Substring(xStart, 10).ToLowerInvariant().Contains("src"))
            {
                return url;
            }

            if (text.Substring(xStart, 10).ToLowerInvariant().Contains("="))
            {
                return url;
            }

            var urlText = url;
            if (urlText.Length > maxLengthAutoLinkLabel)
            {
                urlText = string.Concat(url.Substring(0, maxLengthAutoLinkLabel - 22), "...", url.Substring(url.Length - 20));
            }

            var validUri = Uri.IsWellFormedUriString(url, UriKind.Absolute);
            if (validUri)
            {
                return url.ToLowerInvariant().Contains(currentSite.ToLowerInvariant()) ? string.Format(inSite, new Uri(url).AbsoluteUri, urlText) : string.Format(outSite, new Uri(url).AbsoluteUri, urlText);
            }

            return match.Value;
        }

        public static string AutoLinks(string text, string currentSite)
        {
            if (!string.IsNullOrEmpty(text))
            {
                var original = text;

                // Replace encoded url with decoded url
                const string EncodedHrefPattern = "&lt;a.*?href=[\"'](?<url>.*?)[\"'].*?&gt;(http[s]?.*?)&lt;/a&gt;";
                foreach (Match m in DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(EncodedHrefPattern, RegexOptions.IgnoreCase).Matches(text))
                {
                    text = text.Replace(m.Value, System.Net.WebUtility.HtmlDecode(m.Value));
                }

                const string HRefPattern = @"<a.*?href=[\""'](?<url>.*?)[\""'].*?>(?<inner>[http[s]?.*?.*?|.*?])</a>";

                // Remove all exiting <A> anchors, so they will be treated by the ReplaceLink function. (adding target=_blank & nofollow)
                foreach (Match m in DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(HRefPattern, RegexOptions.IgnoreCase).Matches(text))
                {
                    //-- if content between the tags contains href or src or =
                    if (m.Groups["inner"]?.Success == true)
                    {
                        var innerValue = m.Groups["inner"].Value.ToLowerInvariant();
                        if (innerValue.Contains("href") || innerValue.Contains("src") || innerValue.Contains("="))
                        {
                            continue;
                        }

                        var innerGroupValue = m.Groups["inner"].Value;
                        if (innerGroupValue.Contains("...") || innerGroupValue.ToLowerInvariant().StartsWith("http"))
                        {
                            text = text.Replace(m.Value, m.Groups["url"].Value);
                        }
                    }
                }

                // Handle Empty string
                if (string.IsNullOrEmpty(text))
                {
                    return original;
                }

                // Look for http(s) URLs that are not perceded by a quote or <a>.
                const string UrlPattern = @"(?<!['""]+|<a.*?>\s*)\bhttps?://[-A-Z0-9+&@#/%?=~_|$!:,.;]*[A-Z0-9+&@#/%=~_|$]";

                // Create auto link
                text = DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(UrlPattern, RegexOptions.IgnoreCase).Replace(text, m => ReplaceLink(m, currentSite, text));
                if (string.IsNullOrEmpty(text))
                {
                    return original;
                }
            }

            return text;
        }

        public static string CleanString(int portalId, string text, bool allowHTML, EditorType editorType, bool useFilter, bool allowScript, int moduleId, string themePath, bool processEmoticons)
        {
            var sClean = text;

            // If HTML is not allowed or if this comes from the TextBox editor (quick reply), the HTML needs to be encoded.
            if (sClean != string.Empty)
            {
                sClean = editorType == EditorType.TEXTBOX ? CleanTextBox(portalId, sClean, allowHTML, useFilter, moduleId, themePath, processEmoticons) : CleanEditor(portalId, sClean, useFilter, moduleId, themePath, processEmoticons);

                var pattern = @"(<a [^>]*>)(?'url'(\S*?))(</a>)";
                foreach (Match match in DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(pattern, RegexOptions.IgnoreCase).Matches(sClean))
                {
                    var sNewURL = match.Groups[0].Value;
                    var sStart = match.Groups[1].Value;
                    var sText = match.Groups[2].Value;
                    var sEnd = match.Groups[3].Value;

                    if (sText.Length > 55)
                    {
                        sClean = sClean.Replace(sNewURL, sStart + sText.TruncateWithEllipsis(35) + "..." + sText.Substring(sText.Length - 10) + sEnd);
                    }
                }

                // ALLOWSCRIPT-IGNORED: the allowScript parameter is no longer honored; scripts are always removed.
                // if (!allowScript)
                {
                    sClean = RemoveScriptTags(sClean);
                    sClean = DecodeBrackets(sClean);
                    sClean = XSSFilter(sClean);
                }

                sClean = RemoveJavaScript(sClean);
                sClean = EncodeBrackets(sClean);
            }

            return sClean;
        }

        private static string CleanTextBox(int portalId, string text, bool allowHTML, bool useFilter, int moduleId, string themePath, bool processEmoticons)
        {
            string strMessage = text;
            if (!string.IsNullOrEmpty(strMessage))
            {
                if (strMessage.ToUpper().Contains("[CODE]") | strMessage.ToUpper().Contains("<CODE"))
                {
                    var codes = new List<string>();
                    var i = 0;
                    var pattern = @"(\[CODE\](.*?)\[\/CODE\])";
                    foreach (Match m in DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(pattern, RegexOptions.Singleline | RegexOptions.IgnoreCase).Matches(strMessage))
                    {
                        strMessage = strMessage.Replace(m.Value, string.Concat("[CODEHOLDER", i, "]"));
                        codes.Add(m.Value);
                        i += 1;
                    }

                    strMessage = EncodeFormTags(strMessage);
                    if (useFilter)
                    {
                        strMessage = DotNetNuke.Modules.ActiveForums.Controllers.FilterController.RemoveFilterWords(portalId, moduleId, themePath, strMessage, processEmoticons, false, HttpContext.Current.Request.Url);
                    }

                    strMessage = ReplaceNewLineWithHtmlBreakTag(strMessage);

                    i = 0;
                    foreach (var s in codes)
                    {
                        strMessage = strMessage.Replace(string.Concat("[CODEHOLDER", i, "]"), System.Net.WebUtility.HtmlEncode(s));
                        i += 1;
                    }
                }
                else
                {
                    strMessage = EncodeFormTags(strMessage);
                    strMessage = System.Net.WebUtility.HtmlEncode(strMessage);

                    if (useFilter)
                    {
                        strMessage = DotNetNuke.Modules.ActiveForums.Controllers.FilterController.RemoveFilterWords(portalId, moduleId, themePath, strMessage, processEmoticons, false, HttpContext.Current.Request.Url);
                    }

                    strMessage = ReplaceNewLineWithHtmlBreakTag(strMessage);
                }
            }

            return strMessage;
        }

        internal static string EncodeCodeBlocks(string text)
        {
            string strMessage = text;
            if (!string.IsNullOrEmpty(strMessage) && (strMessage.ToUpperInvariant().Contains("[CODE]") || strMessage.ToUpperInvariant().Contains("<CODE")))
            {
                var pattern = @"[\[<]code[\]>](?<codeblock>(?s:.)*?)[\[<]\/code[\]>]";
                foreach (Match m in DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(pattern, RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture).Matches(strMessage))
                {
                    strMessage = strMessage.Replace(m.Value, $"<code>{System.Web.HttpUtility.HtmlEncode(m.Groups["codeblock"])}</code>");
                }
            }

            return strMessage;
        }

        internal static string ReplaceHtmlBreakTagWithNewLine(string text)
        {
            return text.Replace("<br>", System.Environment.NewLine).Replace("<br />", System.Environment.NewLine).Replace("<BR>", System.Environment.NewLine);
        }

        private static string ReplaceNewLineWithHtmlBreakTag(string text)
        {
            return DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(System.Environment.NewLine).Replace(text, " <br /> ");
        }

        internal static string EncodeBrackets(string text)
        {
            return text.Replace("[", "&#91;").Replace("]", "&#93;").Replace("{", "&#123;").Replace("}", "&#125;");
        }

        internal static string DecodeBrackets(string text)
        {
            return text.Replace("&#91;", "[").Replace("&#93;", "]").Replace("&#123;", "{").Replace("&#125;", "}");
        }

        internal static string NormalizeHtmlForStorage(string text)
        {
            return string.IsNullOrEmpty(text) ? string.Empty : WebUtility.HtmlDecode(text);
        }

        /// <summary>Decodes the body once for storage, then re-applies the script filters because decoding can turn encoded markup from the editor into live markup.</summary>
        /// <param name="body">The cleaned body.</param>
        /// <returns>The body to store.</returns>
        internal static string NormalizeBodyForStorage(string body)
        {
            return XSSFilter(RemoveScriptTags(NormalizeHtmlForStorage(body)));
        }

        /// <summary>Encodes angle brackets left over after tags are stripped so the text cannot start a tag when rendered.</summary>
        /// <param name="text">The text to encode.</param>
        /// <returns>The text with <c>&lt;</c> and <c>&gt;</c> encoded.</returns>
        internal static string EncodeAngleBrackets(string text)
        {
            return string.IsNullOrEmpty(text) ? string.Empty : text.Replace("<", "&lt;").Replace(">", "&gt;");
        }

        private static string CleanEditor(int portalId, string text, bool useFilter, int moduleId, string themePath, bool processEmoticons)
        {
            var strMessage = text;

            if (strMessage.ToUpper().IndexOf("<CODE", StringComparison.Ordinal) >= 0)
            {
                var intStart = strMessage.ToUpper().IndexOf("<CODE", StringComparison.Ordinal);
                var intEnd = strMessage.ToUpper().IndexOf("</CODE>", StringComparison.Ordinal) + 7;
                var sCode = strMessage.Substring(intStart, intEnd - intStart);
                strMessage = strMessage.Replace(sCode, "[CODEHOLDER]");
                if (useFilter)
                {
                    strMessage = DotNetNuke.Modules.ActiveForums.Controllers.FilterController.RemoveFilterWords(portalId, moduleId, themePath, strMessage, processEmoticons, false, HttpContext.Current.Request.Url);
                }

                strMessage = EncodeFormTags(strMessage);
                strMessage = strMessage.Replace("[CODEHOLDER]", sCode);
            }
            else
            {
                if (useFilter)
                {
                    strMessage = DotNetNuke.Modules.ActiveForums.Controllers.FilterController.RemoveFilterWords(portalId, moduleId, themePath, strMessage, processEmoticons, false, HttpContext.Current.Request.Url);
                }

                strMessage = EncodeFormTags(strMessage);
            }

            return strMessage;
        }

        private static string EncodeFormTags(string text)
        {
            text = DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex("<form>", RegexOptions.IgnoreCase).Replace(text, "&lt;form&gt;");
            text = DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex("</form>", RegexOptions.IgnoreCase).Replace(text, "&lt;/form&gt;");
            return text;
        }

        public static bool InputIsValid(string body)
        {
            if (string.IsNullOrEmpty(body))
            {
                return false;
            }

            body = body.Trim();

            if (string.IsNullOrEmpty(StripHTMLTag(body)) &&
                !body.ToUpper().Contains("<CODE") &&
                !Regex.IsMatch(body, @"<img\b", RegexOptions.IgnoreCase))
            {
                return false;
            }

            return !string.IsNullOrEmpty(body.Replace("&nbsp;", string.Empty));
        }

        internal static string StripQuoteTag(string text)
        {
            if (!string.IsNullOrEmpty(text))
            {
                var patterns = new[]
                {
                    @"(?<removequote><blockquote>.*</blockquote>).*?",
                    @"(?<removequote>\[quote\].*\[/quote\]).*?",
                };
                foreach (var pattern in patterns)
                {
                    foreach (Match match in DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.ExplicitCapture).Matches(text))
                    {
                        text = text.Replace(match.Groups["removequote"].Value, string.Empty);
                    }
                }
            }

            return text;
        }

        public static string StripHTMLTag(string sText)
        {
            if (string.IsNullOrEmpty(sText))
            {
                return string.Empty;
            }

            const string pattern = @"<(.|\n)*?>";
            return DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(pattern).Replace(sText, string.Empty).Trim();
        }

        public static bool HasHTML(string sText)
        {
            if (string.IsNullOrEmpty(sText))
            {
                return false;
            }

            const string pattern = @"<(.|\n)*?>";
            return DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(pattern).IsMatch(sText);
        }

        public static string StripTokens(string sText)
        {
            sText = sText.Replace("AF:DIR:", "AFHOLD:");
            string[] patterns = { @"(\[AF:.+?\])", @"(\[RESX:.+?\])", @"(\[RESX:.+?\])" };
            foreach (var pattern in patterns)
            {
                sText = DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(pattern).Replace(sText, string.Empty);
            }

            sText = sText.Replace("[ATTACHMENTS]", string.Empty);
            sText = sText.Replace("[MODEDITDATE]", string.Empty);
            sText = sText.Replace("[SIGNATURE]", string.Empty);
            sText = sText.Replace("AFHOLD:", "AF:DIR:");

            return sText;
        }

        private static readonly Lazy<Func<string, string>> DnnCleanOutOfJavascript = new Lazy<Func<string, string>>(() =>
        {
            // HtmlUtils.CleanOutOfJavascript only exists in newer DNN versions; the module still supports 9.13, where the regex filters are the only defense.
            var method = typeof(DotNetNuke.Common.Utilities.HtmlUtils).GetMethod("CleanOutOfJavascript", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
            return method == null ? null : (Func<string, string>)Delegate.CreateDelegate(typeof(Func<string, string>), method);
        });

        /// <summary>Removes JavaScript (script elements, event handler attributes, javascript: URLs) using DNN's HtmlUtils when the installed DNN version provides it.</summary>
        /// <param name="html">The HTML to clean.</param>
        /// <returns>The cleaned HTML, or the original HTML when DNN does not provide the API.</returns>
        internal static string RemoveJavaScript(string html)
        {
            return string.IsNullOrEmpty(html) || DnnCleanOutOfJavascript.Value == null ? html : DnnCleanOutOfJavascript.Value(html);
        }

        /// <summary>Treats a topic summary as plain text by stripping all tags with DNN's HtmlUtils and encoding any leftover angle brackets.</summary>
        /// <param name="summary">The summary text.</param>
        /// <returns>Plain text safe to render as HTML.</returns>
        internal static string CleanSummary(string summary)
        {
            return EncodeAngleBrackets(DotNetNuke.Common.Utilities.HtmlUtils.StripTags(NormalizeHtmlForStorage(summary), false));
        }

        public static string XSSFilter(string sText = "", bool removeHTML = false)
        {
            const string pattern = "<style.*/*>|</style>|<script.*/*>|</script>|<[a-zA-Z][^>]*=[`'\"]+javascript:\\w+.*[`'\"]+>|<\\w+[^>]*\\son\\w+.*[ /]*>|<[a-zA-Z][^>].*=javascript:.*>|<\\w+[^>]*[\\x00-\\x20]*=[\\x00-\\x20]*[`'\"]*[\\x00-\\x20]*j[\\x00-\\x20]*a[\\x00-\\x20]*v[\\x00-\\x20]*a[\\x00-\\x20]*s[\\x00-\\x20]*c[\\x00-\\x20]*r[\\x00-\\x20]*i[\\x00-\\x20]*p[\\x00-\\x20]*t[\\x00-\\x20]*(.|\\n)*?";
            foreach (Match m in DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(pattern, RegexOptions.IgnoreCase).Matches(sText))
            {
                sText = sText.Replace(m.Value, StrongEncode(m.Value));
            }

            if (removeHTML)
            {
                sText = StripHTMLTag(sText);
            }

            return sText;
        }

        internal static string RemoveScriptTags(string body = "")
        {
            if (!string.IsNullOrEmpty(body))
            {
                var tryEncoded = false;
                for (var i = 0; i < 2; i++)
                {
                    var codeTagStartEndPositions = new List<(int Start, int End)>();

                    const string codeTagPattern = @"<(?:code|pre)\b[^>]*>(.*?)</(?:code|pre)>";
                    foreach (Match m in DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(tryEncoded ? System.Net.WebUtility.HtmlEncode(codeTagPattern) : codeTagPattern, RegexOptions.IgnoreCase).Matches(body))
                    {
                        codeTagStartEndPositions.Add((m.Index, m.Index + m.Length));
                    }

                    const string scriptTagPattern = @"<script\b[^>]*>(.*?)</script>";
                    foreach (Match m in DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(tryEncoded ? System.Net.WebUtility.HtmlEncode(scriptTagPattern) : scriptTagPattern, RegexOptions.IgnoreCase).Matches(body))
                    {
                        bool insideCodeTag = m.Index >= 0 && codeTagStartEndPositions.Any(t => m.Index >= t.Start && m.Index < t.End);
                        if (!insideCodeTag)
                        {
                            body = body.Replace(m.Value, string.Empty);
                        }
                    }

                    tryEncoded = true;
                }
            }

            return body;
        }

        public static string StripExecCode(string sText)
        {
            var i = 0;
            while (i < sText.Length)
            {
                var aspTag = new System.Web.RegularExpressions.TagRegex();
                var m = aspTag.Match(sText, i);
                if (m.Success)
                {
                    i = m.Index + m.Length;
                    var tag = m.Value;
                    var aspRunAt = new System.Web.RegularExpressions.RunatServerRegex();
                    var mInner = aspRunAt.Match(m.Value, 0);
                    if (mInner.Success)
                    {
                        sText = sText.Replace(tag, System.Net.WebUtility.HtmlEncode(m.Value));
                        var endTag = new System.Web.RegularExpressions.EndTagRegex();
                        m = endTag.Match(sText, i);
                        if (m.Success)
                        {
                            i = m.Index + m.Length;
                            sText = sText.Replace(m.Value, System.Net.WebUtility.HtmlEncode(m.Value));
                        }
                    }

                    continue;
                }

                i += 1;
            }

            foreach (var m in DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex("<%(?!@)(?<code>.*?)%>", RegexOptions.IgnoreCase).Matches(sText))
            {
                sText = sText.Replace(m.ToString(), System.Net.WebUtility.HtmlEncode(m.ToString().Replace("<br />", System.Environment.NewLine)));
            }

            foreach (var m in DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex("<!--\\s*#(?i:include)\\s*(?<pathtype>[\\w]+)\\s*=\\s*[\"']?(?<filename>[^\\\"']*?)[\"']?\\s*-->", RegexOptions.IgnoreCase).Matches(sText))
            {
                sText = sText.Replace(m.ToString(), StrongEncode(m.ToString()));
            }

            sText = sText.Replace("<!--", "&lt;&#33;&#45;&#45;");
            sText = sText.Replace("-->", "&#45;&#45;&gt;");

            return sText;
        }

        public static string StrongEncode(string text)
        {
            return text.ToCharArray().Aggregate(string.Empty, (current, s) => current + "&#" + Convert.ToInt32(s) + ";");
        }

        public static string StrongDecode(string text)
        {
            var @out = string.Empty;
            foreach (Match m in DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex("&#[a-zA-Z0-9];").Matches(text))
            {
                var scode = m.Value.Replace("&#", string.Empty).Replace(";", string.Empty);
                text = text.Replace(m.Value, scode);
            }

            return text;
        }

        public static string CheckSqlString(string input)
        {
            input = input.Replace("\\", string.Empty);
            input = input.Replace("[", string.Empty);
            input = input.Replace("]", string.Empty);
            input = input.Replace("(", string.Empty);
            input = input.Replace(")", string.Empty);
            input = input.Replace("{", string.Empty);
            input = input.Replace("}", string.Empty);
            input = input.Replace("'", "''");
            input = input.Replace("UNION", string.Empty);
            input = input.Replace("TABLE", string.Empty);
            input = input.Replace("WHERE", string.Empty);
            input = input.Replace("DROP", string.Empty);
            input = input.Replace("EXECUTE", string.Empty);
            input = input.Replace("EXEC ", string.Empty);
            input = input.Replace("FROM ", string.Empty);
            input = input.Replace("CMD ", string.Empty);
            input = input.Replace(";", string.Empty);
            input = input.Replace("--", string.Empty);

            return input;
        }

        internal static string CleanName(string name)
        {
            var currentName = name;
            if (name == "-1")
            {
                return "-1";
            }

            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            name = name.Trim();
            name = name.Replace("\u0022", "-"); /* Unicode quotation mark (U+0022) */
            name = name.Replace("\u0027", "-"); /* Unicode apostrophe (U+0027) */
            name = name.Replace("\u0060", "-"); /* Unicode grave accent (U+0060) */
            name = name.Replace("\u00A0", "-"); /* Unicode non-breaking space (U+00A0) */
            name = name.Replace("\u00B4", "-"); /* Unicode accute accent (U+00b4) */
            name = name.Replace("\u180E", string.Empty);  // mongolian vowel separator
            name = name.Replace("\u2002", "-"); /* Unicode en space (U+2002) */
            name = name.Replace("\u2003", "-"); /* Unicode em space (U+2003) */
            name = name.Replace("\u2004", "-"); /* Unicode three-per-em space (U+2004) */
            name = name.Replace("\u2005", "-"); /* Unicode four-per-em space (U+2005) */
            name = name.Replace("\u2006", "-"); /* Unicode six-per-em space (U+2006) */
            name = name.Replace("\u2007", "-"); /* Unicode figure space (U+2007) */
            name = name.Replace("\u2008", "-"); /* Unicode punctuation space (U+2008) */
            name = name.Replace("\u2009", "-"); /* Unicode thin space (U+2009) */
            name = name.Replace("\u200A", "-"); /* Unicode hair space (U+200A) */
            name = name.Replace("\u200B", string.Empty); /* Unicode zero width space (U+200B) */
            name = name.Replace("\u200C", string.Empty);  // zero width non-joiner
            name = name.Replace("\u200D", string.Empty);  // zero width joiner
            name = name.Replace("\u2010", "-"); /* Unicode hyphen (U+2010) */
            name = name.Replace("\u2011", "-"); /* Unicode non-breaking hyphen (U+2011) */
            name = name.Replace("\u2012", "-"); // figure dash
            name = name.Replace("\u2013", "-"); /* Unicode en dash (U+2013) */
            name = name.Replace("\u2014", "-"); /* Unicode em dash (U+2014) */
            name = name.Replace("\u2015", "-"); /* Unicode horizontal bar (U+2015) */
            name = name.Replace("\u2018", "-"); /* Unicode left single quotation mark (U+2018) */
            name = name.Replace("\u2019", "-"); /* Unicode right single quotation mark (U+2019) */
            name = name.Replace("\u201C", "-"); /* Unicode left double quotation mark (U+201c) */
            name = name.Replace("\u201D", "-"); /* Unicode right double quotation mark (U+201d) */
            name = name.Replace("\u202F", "-"); /* Unicode narrow no-break space (U+202F) */
            name = name.Replace("\u2053", "-"); // swung dash
            name = name.Replace("\u205F", "-"); /* Unicode medium mathematical space (U+205F) */
            name = name.Replace("\u2212", "-"); /* Unicode minus sign (U+2212) */
            name = name.Replace("\u3000", "-"); // ideographic space
            name = name.Replace("\uFE63", "-"); // small hyphen-minus
            name = name.Replace("\uFEFF", string.Empty);  // zero width no-break space
            name = name.Replace("\uFF0D", "-"); // fullwidth hyphen-minus
            name = Regex.Replace(name, @"[\u0000-\u001F\u007F]", string.Empty);

            name = name.Replace(". ", ".");
            name = name.Replace(" .", ".");
            name = name.Replace("- ", "-");
            name = name.Replace(" -", "-");
            name = name.Replace(".", "-");
            name = name.Replace(" ", "-");
            var chars = "_$%#@!*?;:~`+=()[]{}|\\'<>,/^&\".".ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                var strChar = chars.GetValue(i).ToString();
                if (name.Contains(strChar))
                {
                    name = name.Replace(strChar, string.Empty);
                }
            }

            name = name.Replace("--", "-");
            name = name.Replace("---", "-");
            name = name.Replace("----", "-");
            name = name.Replace("-----", "-");
            name = name.Replace("----", "-");
            name = name.Replace("---", "-");
            name = name.Replace("--", "-");
            name = name.Trim('-');

            return name.Length > 0 ? name : currentName;
        }

        internal static bool IsRewriteLoaded()
        {
            return ConfigUtils.IsRewriterInstalled(System.Web.Hosting.HostingEnvironment.MapPath("~/web.config"));
        }

        internal static bool UseFriendlyURLs(int moduleId)
        {
            return IsRewriteLoaded() && SettingsBase.GetModuleSettings(moduleId).URLRewriteEnabled;
        }

        /// <summary>
        /// Get the template as a string from the specified path
        /// </summary>
        /// <param name="filePath">Physical path to file</param>
        /// <returns>String</returns>
        /// <remarks></remarks>
        internal static string GetFile(string filePath)
        {
            var sContents = string.Empty;
            if (File.Exists(filePath))
            {
                try
                {
                    using (var sr = new StreamReader(filePath))
                    {
                        sContents = sr.ReadToEnd();
                        sr.Close();
                    }
                }
                catch (Exception exc)
                {
                    sContents = exc.Message;
                }
            }

            return sContents;
        }

        internal static string ResolveRelativePath(string url)
        {
            try
            {
                return System.Web.VirtualPathUtility.ToAbsolute(url);
            }
            catch (Exception ex)
            {
                Exceptions.LogException(ex);
                return url;
            }
        }

        internal static string MapPath(string path)
        {
            try
            {
                /* handle situations where method is called without an HttpContext */
                return (HttpContext.Current != null) ? HttpContext.Current.Server.MapPath(path) : System.Web.Hosting.HostingEnvironment.MapPath(path);
            }
            catch (Exception ex)
            {
                Exceptions.LogException(ex);
                return path;
            }
        }

        public static string ManageImagePath(string sHTML, Uri hostUri)
        {
            if (!string.IsNullOrEmpty(sHTML))
            {
                string hostWithScheme =
                    hostUri.AbsoluteUri.Replace(hostUri.PathAndQuery, string.Empty).ToLowerInvariant();

                var iStart = sHTML.IndexOf("src='/", StringComparison.Ordinal);
                while (iStart != -1)
                {
                    sHTML = sHTML.Insert(iStart + 5, hostWithScheme);
                    iStart = sHTML.IndexOf("src='/", StringComparison.Ordinal);
                }

                iStart = sHTML.IndexOf("src=\"/", StringComparison.Ordinal);
                while (iStart != -1)
                {
                    sHTML = sHTML.Insert(iStart + 5, hostWithScheme);
                    iStart = sHTML.IndexOf("src=\"/", StringComparison.Ordinal);
                }
            }

            return sHTML;
        }

        internal static string GetUserFriendlyDateTimeString(DateTime datetime, int moduleId, UserInfo userInfo)
        {
            var mainSettings = SettingsBase.GetModuleSettings(moduleId);
            var displayDate = datetime.Add(GetTimeZoneOffsetForUser(userInfo));
            if (displayDate.Date == DateTime.UtcNow.Date)
            {
                return $"{GetSharedResource("Today")} @ {displayDate.ToString(mainSettings.TimeFormatString)}";
            }
            else if (datetime.Date == DateTime.UtcNow.AddDays(-1).Date)
            {
                return $"{GetSharedResource("Yesterday")} @ {displayDate.ToString(mainSettings.TimeFormatString)}";
            }
            else
            {
                return $"{displayDate.ToString(mainSettings.DateFormatString)} @ {displayDate.ToString(mainSettings.TimeFormatString)}";
            }
        }

        internal static string GetUserFormattedDateTime(DateTime? dateTime, DotNetNuke.Modules.ActiveForums.Entities.ForumUserInfo forumUser, string format)
        {
            if (dateTime != null)
            {
                CultureInfo userCultureInfo = GetCultureInfoForUser(forumUser.UserInfo);
                TimeZoneInfo userTimeZoneInfo = GetTimeZoneInfoForUser(forumUser.UserInfo);
                return GetUserFormattedDateTime(dateTime, userCultureInfo, userTimeZoneInfo.GetUtcOffset((DateTime)dateTime), format);
            }

            return string.Empty;
        }

        internal static string GetUserFormattedDateTime(DateTime? dateTime, DotNetNuke.Modules.ActiveForums.Entities.ForumUserInfo forumUser)
        {
            if (dateTime != null)
            {
                CultureInfo userCultureInfo = GetCultureInfoForUser(forumUser.UserInfo);
                TimeZoneInfo userTimeZoneInfo = GetTimeZoneInfoForUser(forumUser.UserInfo);
                return GetUserFormattedDateTime(dateTime, userCultureInfo, userTimeZoneInfo.GetUtcOffset((DateTime)dateTime));
            }

            return string.Empty;
        }

        internal static string GetUserFormattedDateTime(DateTime? dateTime, CultureInfo userCultureInfo, TimeSpan timeZoneOffset)
        {
            return GetUserFormattedDateTime(dateTime, userCultureInfo, timeZoneOffset, "g");
        }

        public static string GetUserFormattedDateTime(DateTime dateTime, CultureInfo userCultureInfo, TimeSpan timeZoneOffset)
        {
            return GetUserFormattedDateTime((DateTime?)dateTime, userCultureInfo, timeZoneOffset, "g");
        }

        internal static string GetUserFormattedDateTime(DateTime? dateTime, CultureInfo userCultureInfo, TimeSpan timeZoneOffset, string format)
        {
            if (dateTime != null)
            {
                try
                {
                    return ((DateTime)dateTime).Add(timeZoneOffset).ToString(format, userCultureInfo);
                }
                catch
                {
                    return ((DateTime)dateTime).ToString(format, CultureInfo.CurrentCulture);
                }
            }

            return string.Empty;
        }

        public static CultureInfo GetCultureInfoForUser(int portalId, int userId)
        {
            return GetCultureInfoForUser(DotNetNuke.Entities.Users.UserController.Instance.GetUser(portalId, userId));
        }

        public static CultureInfo GetCultureInfoForUser(UserInfo userInfo)
        {
            CultureInfo cultureInfo = null;
            try
            {
                string cacheKey = string.Format(CacheKeys.CultureInfoForUser, userInfo?.UserID == null ? -1 : userInfo?.UserID);
                object obj = DotNetNuke.Modules.ActiveForums.Services.Cache.SettingsCache.Retrieve(moduleId: -1, cacheKey);
                if (obj == null)
                {
                    if (userInfo?.Profile?.PreferredLocale != null)
                    {
                        cultureInfo = CultureInfo.GetCultureInfo(userInfo?.Profile?.PreferredLocale);
                    }

                    if (cultureInfo == null && userInfo?.PortalID >= 0)
                    {
                        cultureInfo = CultureInfo.GetCultureInfo(new PortalSettingsHelper().GetPortalSettings(userInfo.PortalID)?.CultureCode);
                    }

                    if (cultureInfo == null && ServiceLocator<IPortalController, PortalController>.Instance.GetCurrentSettings() != null)
                    {
                        cultureInfo = CultureInfo.GetCultureInfo(ServiceLocator<IPortalController, PortalController>.Instance.GetCurrentSettings()?.CultureCode);
                    }

                    if (cultureInfo == null)
                    {
                        cultureInfo = CultureInfo.CurrentCulture;
                    }

                    DotNetNuke.Modules.ActiveForums.Services.Cache.SettingsCache.Store(moduleId: -1, cacheKey, cacheObj: cultureInfo);
                }
                else
                {
                    cultureInfo = (CultureInfo)obj;
                }

                return cultureInfo;
            }
            catch
            {
                return CultureInfo.CurrentCulture;
            }
        }

        public static TimeZoneInfo GetTimeZoneInfoForUser(int portalId, int userId)
        {
            return GetTimeZoneInfoForUser(DotNetNuke.Entities.Users.UserController.Instance.GetUser(portalId, userId));
        }

        public static TimeZoneInfo GetTimeZoneInfoForUser(UserInfo userInfo)
        {
            /* AF now stores datetime in UTC, so this method returns timezoneoffset for current user if available or from portal settings as fallback */

            TimeZoneInfo timeZoneInfo = null;
            try
            {
                string cacheKey = string.Format(CacheKeys.TimeZoneInfoForUser, userInfo?.UserID == null ? -1 : userInfo?.UserID);
                object obj = DotNetNuke.Modules.ActiveForums.Services.Cache.SettingsCache.Retrieve(moduleId: -1, cacheKey);
                if (obj == null)
                {
                    if (userInfo?.Profile?.PreferredTimeZone != null)
                    {
                        timeZoneInfo = userInfo?.Profile?.PreferredTimeZone;
                    }

                    if (timeZoneInfo == null && userInfo?.PortalID >= 0)
                    {
                        timeZoneInfo = new PortalSettingsHelper().GetPortalSettings(userInfo.PortalID)?.TimeZone;
                    }

                    if (timeZoneInfo == null && ServiceLocator<IPortalController, PortalController>.Instance.GetCurrentSettings() != null)
                    {
                        timeZoneInfo = ServiceLocator<IPortalController, PortalController>.Instance.GetCurrentSettings()?.TimeZone;
                    }

                    if (timeZoneInfo == null)
                    {
                        timeZoneInfo = TimeZoneInfo.Utc;
                    }

                    DotNetNuke.Modules.ActiveForums.Services.Cache.SettingsCache.Store(moduleId: -1, cacheKey, cacheObj: timeZoneInfo);
                }
                else
                {
                    timeZoneInfo = (TimeZoneInfo)obj;
                }

                return timeZoneInfo;
            }
            catch
            {
                return timeZoneInfo = TimeZoneInfo.Utc;
            }
        }

        public static TimeSpan GetTimeZoneOffsetForUser(UserInfo userInfo)
        {
            return GetTimeZoneInfoForUser(userInfo).GetUtcOffset(DateTime.UtcNow);
        }

        public static TimeSpan GetTimeZoneOffsetForUser(int portalId, int userId)
        {
            return GetTimeZoneOffsetForUser(DotNetNuke.Entities.Users.UserController.Instance.GetUser(portalId, userId));
        }

        public static string GetLastPostSubject(int lastPostID, int parentPostID, int forumID, int tabID, string subject, int length, int pageSize, int replyCount, bool canRead)
        {
            if (lastPostID != 0)
            {
                var sb = new StringBuilder();
                var postId = lastPostID;
                subject = StripHTMLTag(subject);
                subject = subject.Replace("[", "&#91");
                subject = subject.Replace("]", "&#93");
                subject = subject.TruncateWithEllipsis(length);

                if (parentPostID != 0)
                {
                    lastPostID = parentPostID;
                }

                if (replyCount > 1)
                {
                    var intPages = Convert.ToInt32(Math.Ceiling(replyCount / (double)pageSize));
                    if (canRead)
                    {
                        string[] @params = { ParamKeys.ForumId + "=" + forumID, ParamKeys.ViewType + "=" + Views.Topic, ParamKeys.TopicId + "=" + lastPostID, ParamKeys.PageJumpId + "=" + intPages };
                        sb.AppendFormat("<a href=\"{0}#{1}\" rel=\"nofollow\">{2}</a>", Utilities.NavigateURL(tabID, string.Empty, @params), postId, System.Net.WebUtility.HtmlEncode(subject));
                    }
                    else
                    {
                        sb.Append(System.Net.WebUtility.HtmlEncode(subject));
                    }
                }
                else
                {
                    if (canRead)
                    {
                        string[] @params = { ParamKeys.ViewType + "=" + Views.Topic, ParamKeys.ForumId + "=" + forumID, ParamKeys.TopicId + "=" + lastPostID };
                        sb.AppendFormat("<a href=\"{0}#{1}\" rel=\"nofollow\">{2}</a>", Utilities.NavigateURL(tabID, string.Empty, @params), postId, System.Net.WebUtility.HtmlEncode(subject));
                    }
                    else
                    {
                        sb.Append(System.Net.WebUtility.HtmlEncode(subject));
                    }
                }
            
                return sb.ToString();
            }
            return string.Empty;
        }

        public static string ParseSpacer(string template)
        {
            var spacerTemplate = string.Format("<img src=\"{0}\" alt=\"--\" width=\"$2\" height=\"$1\" loading=\"lazy\" />", System.Web.VirtualPathUtility.ToAbsolute(string.Concat(Globals.ModuleImagesPath, "spacer.gif")));

            const string expression = @"\[SPACER\:(\d+)\:(\d+)\]";

            return DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(expression, RegexOptions.IgnoreCase).Replace(template, spacerTemplate);
        }

        public static string LocalizeControl(string controlText)
        {
            return LocalizeControl(controlText, string.Empty, false, false);
        }

        public static string LocalizeControl(string controlText, string resourceFile)
        {
            return LocalizeControl(controlText, resourceFile, false, false);
        }

        public static string LocalizeControl(string controlText, bool isAdmin)
        {
            return LocalizeControl(controlText, string.Empty, isAdmin, false);
        }

        public static string LocalizeControl(string controlText, bool isAdmin, bool scriptSafe)
        {
            return LocalizeControl(controlText, string.Empty, isAdmin, scriptSafe);
        }

        private static string LocalizeControl(string controlText, string resourceFile, bool isAdmin, bool scriptSafe)
        {
            controlText = controlText.Replace(" class=afquote", " class=\"afquote\"");
            var sourceText = controlText;
            var matches = DotNetNuke.Common.Utilities.RegexUtils.GetCachedRegex(@"(\[RESX:.+?\])", RegexOptions.Compiled).Matches(sourceText);
            foreach (Match match in matches)
            {
                var sKey = match.Value;
                string sReplace;

                if (isAdmin)
                {
                    sReplace = GetSharedResource(match.Value, true);
                }
                else if (resourceFile != string.Empty)
                {
                    sReplace = GetSharedResource(match.Value, resourceFile);
                }
                else
                {
                    sReplace = GetSharedResource(match.Value);
                }

                var newValue = match.Value;
                if (!string.IsNullOrEmpty(sReplace))
                {
                    newValue = sReplace;
                }

                if (scriptSafe)
                {
                    newValue = System.Net.WebUtility.HtmlEncode(newValue).Replace("'", @"\'");
                    newValue = newValue.Replace("[", @"\[").Replace("]", @"\]");
                    newValue = JSON.EscapeJsonString(newValue);
                }
                else if (IsInsideJavaScriptSingleQuotedString(sourceText, match.Index))
                {
                    newValue = EscapeJavaScriptSingleQuotedString(newValue);
                }

                controlText = controlText.Replace(sKey, newValue);
            }

            return controlText;
        }

        internal static string EscapeJavaScriptSingleQuotedString(string value)
        {
            return value.Replace(@"\", @"\\")
                .Replace("'", @"\'")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t")
                .Replace("\b", "\\b")
                .Replace("\f", "\\f")
                .Replace("\u2028", "\\u2028")
                .Replace("\u2029", "\\u2029")
                .Replace("</", "<\\/");
        }

        internal static bool IsInsideScriptBlock(string input, int index)
        {
            if (string.IsNullOrEmpty(input) || index < 0 || index >= input.Length)
            {
                return false;
            }

            int scriptStart = input.LastIndexOf("<script", index, StringComparison.OrdinalIgnoreCase);
            if (scriptStart < 0)
            {
                return false;
            }

            int scriptTagEnd = input.IndexOf('>', scriptStart);
            if (scriptTagEnd < 0 || scriptTagEnd >= index)
            {
                return false;
            }

            int scriptEnd = input.IndexOf("</script>", scriptTagEnd, StringComparison.OrdinalIgnoreCase);
            return scriptEnd < 0 || index < scriptEnd;
        }

        internal static bool IsInsideJavaScriptSingleQuotedString(string input, int index)
        {
            if (!IsInsideScriptBlock(input, index))
            {
                return false;
            }

            int scriptStart = input.LastIndexOf("<script", index, StringComparison.OrdinalIgnoreCase);
            int scriptTagEnd = input.IndexOf('>', scriptStart);
            if (scriptTagEnd < 0 || scriptTagEnd >= index)
            {
                return false;
            }

            bool inSingleQuote = false;
            bool inDoubleQuote = false;
            bool escaped = false;
            for (int i = scriptTagEnd + 1; i < index; i++)
            {
                char c = input[i];
                if (escaped)
                {
                    escaped = false;
                    continue;
                }

                if (c == '\\')
                {
                    escaped = true;
                    continue;
                }

                if (inSingleQuote)
                {
                    if (c == '\'')
                    {
                        inSingleQuote = false;
                    }

                    continue;
                }

                if (inDoubleQuote)
                {
                    if (c == '"')
                    {
                        inDoubleQuote = false;
                    }

                    continue;
                }

                if (c == '\'')
                {
                    inSingleQuote = true;
                }
                else if (c == '"')
                {
                    inDoubleQuote = true;
                }
            }

            return inSingleQuote;
        }

        public static string GetSharedResource(string key, string resourceFile)
        {
            return DotNetNuke.Services.Localization.Localization.GetString(key, string.Concat(Globals.ModulePath, "App_LocalResources/", resourceFile, ".resx"));
        }

        public static string GetSharedResource(string key, bool isAdmin = false)
        {
            string sValue = DotNetNuke.Services.Localization.Localization.GetString(key, isAdmin ? Globals.ControlPanelResourceFile : Globals.SharedResourceFile);
            return string.IsNullOrEmpty(sValue) ? key : sValue;
        }

        public static object ConvertFromHashTableToObject(Hashtable ht, object infoObject)
        {
            var myType = infoObject.GetType();
            var myProperties = myType.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (var pItem in myProperties)
            {
                var sValue = string.Empty;
                var sKey = pItem.Name.ToLower();
                foreach (string k in ht.Keys)
                {
                    if (k.ToLowerInvariant() != sKey.ToLowerInvariant())
                    {
                        continue;
                    }

                    sValue = ht[k].ToString();
                    break;
                }

                if (string.IsNullOrEmpty(sValue))
                {
                    continue;
                }

                object obj = null;
                switch (pItem.PropertyType.ToString())
                {
                    case "System.Int16":
                        obj = Convert.ToInt32(sValue);
                        break;
                    case "System.Int32":
                        obj = Convert.ToInt32(sValue);
                        break;
                    case "System.Int64":
                        obj = Convert.ToInt64(sValue);
                        break;
                    case "System.Single":
                        obj = Convert.ToSingle(sValue);
                        break;
                    case "System.Double":
                        obj = Convert.ToDouble(sValue);
                        break;
                    case "System.Decimal":
                        obj = Convert.ToDecimal(sValue);
                        break;
                    case "System.DateTime":
                        obj = Convert.ToDateTime(sValue);
                        break;
                    case "System.String":
                    case "System.Char":
                        obj = Convert.ToString(sValue);
                        break;
                    case "System.Boolean":
                        obj = Convert.ToBoolean(sValue);
                        break;
                    case "System.Guid":
                        obj = new Guid(sValue);

                        break;
                }

                if (obj != null)
                {
                    infoObject.GetType().GetProperty(pItem.Name).SetValue(infoObject, obj, BindingFlags.Public | BindingFlags.NonPublic, null, null, null);
                }
            }

            return infoObject;
        }

        internal static string GetFileResource(string resourceName)
        {
            string contents = null;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (s != null)
                {
                    using (var sr = new StreamReader(s))
                    {
                        contents = sr.ReadToEnd();
                        sr.Close();
                    }

                    s.Close();
                }
            }

            return contents;
        }

        public static bool SafeConvertBool(object value, bool defaultValue = false)
        {
            if (value == null || value is DBNull || Convert.IsDBNull(value))
            {
                return defaultValue;
            }

            if (value is bool)
            {
                return (bool)value;
            }

            var s = value as string;
            if (s != null)
            {
                switch (s)
                {
                    case "0":
                        return false;
                    case "1":
                        return true;
                    default:
                        bool parsedValue;
                        return bool.TryParse(s, out parsedValue) ? parsedValue : defaultValue;
                }
            }

            try
            {
                return Convert.ToBoolean(value);
            }
            catch (Exception)
            {
                return defaultValue;
            }
        }

        public static int SafeConvertInt(object value, int defaultValue = 0)
        {
            if (value == null || value is DBNull || Convert.IsDBNull(value))
            {
                return defaultValue;
            }

            if (value is int)
            {
                return (int)value;
            }

            var s = value as string;
            if (s != null)
            {
                int parsedValue;
                return int.TryParse(s, out parsedValue) ? parsedValue : defaultValue;
            }

            try
            {
                return Convert.ToInt32(value);
            }
            catch (Exception)
            {
                return defaultValue;
            }
        }

        public static long SafeConvertLong(object value, long defaultValue = 0)
        {
            if (value == null || value is DBNull || Convert.IsDBNull(value))
            {
                return defaultValue;
            }

            if (value is long)
            {
                return (long)value;
            }

            var s = value as string;
            if (s != null)
            {
                long parsedValue;
                return long.TryParse(s, out parsedValue) ? parsedValue : defaultValue;
            }

            try
            {
                return Convert.ToInt64(value);
            }
            catch (Exception)
            {
                return defaultValue;
            }
        }

        public static double SafeConvertDouble(object value, double defaultValue = 0.0)
        {
            if (value == null || value is DBNull || Convert.IsDBNull(value))
            {
                return defaultValue;
            }

            if (value is int)
            {
                return (int)value;
            }

            var s = value as string;
            if (s != null)
            {
                double parsedValue;
                return double.TryParse(s, out parsedValue) ? parsedValue : defaultValue;
            }

            try
            {
                return Convert.ToDouble(value);
            }
            catch (Exception)
            {
                return defaultValue;
            }
        }

        public static DateTime SafeConvertDateTime(object value, DateTime? defaultValue = null)
        {
            if (value == null || value is DBNull || Convert.IsDBNull(value))
            {
                return defaultValue.HasValue ? defaultValue.Value : NullDate();
            }

            if (value is DateTime)
            {
                return (DateTime)value;
            }

            var s = value as string;
            if (s != null)
            {
                DateTime parsedValue;

                if (DateTime.TryParse(s, DateTimeStringCultureInfo, DateTimeStyles.AssumeLocal, out parsedValue))
                {
                    return parsedValue;
                }
            }

            try
            {
                return Convert.ToDateTime(value);
            }
            catch (Exception)
            {
                return defaultValue.HasValue ? defaultValue.Value : NullDate();
            }
        }

        public static string SafeConvertString(object value, string defaultValue = null)
        {
            return (value == null || value is DBNull || Convert.IsDBNull(value)) ? defaultValue : value.ToString();
        }

        public static string SafeTrim(string input)
        {
            return input == null ? null : input.Trim();
        }

        public static void SelectListItemByValue(ListControl dropDownList, object value)
        {
            if (dropDownList == null)
            {
                return;
            }

            dropDownList.ClearSelection();

            var selectedItem = dropDownList.Items.FindByValue(value == null ? string.Empty : value.ToString());

            if (selectedItem != null)
            {
                selectedItem.Selected = true;
            }
        }

        public static void SelectListItemByValue(ListControl dropDownList, object value, object defaultValue)
        {
            if (dropDownList == null)
            {
                return;
            }

            dropDownList.ClearSelection();

            var selectedItem = dropDownList.Items.FindByValue(value == null ? (defaultValue == null ? string.Empty : defaultValue.ToString()) : value.ToString());

            if (selectedItem != null)
            {
                selectedItem.Selected = true;
            }
        }

        internal static int GetForumModuleId(DotNetNuke.Entities.Modules.ModuleInfo moduleInfo)
        {
            if (moduleInfo == null)
            {
                return DotNetNuke.Common.Utilities.Null.NullInteger;
            }

            var cacheKey = string.Format(CacheKeys.ForumModuleId, moduleInfo.ModuleID, moduleInfo.TabID);
            var forumModuleId = (int?)DotNetNuke.Modules.ActiveForums.Services.Cache.SettingsCache.Retrieve(moduleInfo.ModuleID, cacheKey);
            if (forumModuleId == null || !forumModuleId.HasValue)
            {
                forumModuleId = moduleInfo.ModuleID;
                if (moduleInfo.ModuleID > 0 && moduleInfo.TabID > 0)
                {
                    if (moduleInfo.DesktopModule?.ModuleName == $"{Globals.ModuleName} Viewer")
                    {
                        forumModuleId = Utilities.SafeConvertInt(moduleInfo.ModuleSettings[ForumViewerSettingsKeys.AFForumModuleId]);
                        DotNetNuke.Modules.ActiveForums.Services.Cache.SettingsCache.Store(moduleInfo.ModuleID, cacheKey, forumModuleId);
                    }
                }
            }

            return (int)forumModuleId;
        }

        internal static bool RunningInViewer(DotNetNuke.Entities.Modules.ModuleInfo moduleInfo)
        {
            var cacheKey = string.Format(CacheKeys.RunningInViewer, moduleInfo.ModuleID, moduleInfo.TabID);
            var runningInViewer = (bool?)DotNetNuke.Modules.ActiveForums.Services.Cache.SettingsCache.Retrieve(moduleInfo.ModuleID, cacheKey);
            if (runningInViewer == null || !runningInViewer.HasValue)
            {
            if (moduleInfo.ModuleID > 0 && moduleInfo.TabID > 0)
                {
                    runningInViewer = moduleInfo.DesktopModule?.ModuleName == $"{Globals.ModuleName} Viewer";
                    DotNetNuke.Modules.ActiveForums.Services.Cache.SettingsCache.Store(moduleInfo.ModuleID, cacheKey, runningInViewer);
                }
            }

            return (bool)runningInViewer;
        }

        internal static void CopyFolder(DirectoryInfo source, DirectoryInfo target)
        {
            try
            {
                if (!target.Exists)
                {
                    target.Create();
                }

                foreach (var file in source.GetFiles())
                {
                    file.CopyTo(destFileName: System.IO.Path.Combine(target.FullName, file.Name), overwrite: true);
                }

                foreach (var subDir in source.GetDirectories())
                {
                    CopyFolder(subDir, new DirectoryInfo(System.IO.Path.Combine(target.FullName, subDir.Name)));
                }
            }
            catch (Exception ex)
            {
                Exceptions.LogException(ex);
            }
        }

        internal static void DeleteFolder(DirectoryInfo dir)
        {
            try
            {
                if (dir.Exists)
                {
                    foreach (var file in dir.GetFiles())
                    {
                        file.Delete();
                    }

                    foreach (var subDir in dir.GetDirectories())
                    {
                        DeleteFolder(subDir);
                    }

                    dir.Delete();
                }
            }
            catch (Exception ex)
            {
                Exceptions.LogException(ex);
            }
        }

        internal static void UpdateModuleLastContentModifiedOnDate(int moduleId)
        {
            // signal to platform that module has updated content in order to be included in incremental search crawls
            DotNetNuke.Data.DataProvider.Instance().UpdateModuleLastContentModifiedOnDate(moduleId);
        }

        internal static string LocalizeString(string key, string resourceFile, DotNetNuke.Abstractions.Portals.IPortalSettings portalSettings, string language = "en-US")
        {
            return DotNetNuke.Services.Localization.Localization.GetString(key, resourceFile, (DotNetNuke.Entities.Portals.PortalSettings)portalSettings, language);
        }

        public static bool IsNumeric(object expression)
        {
            return expression != null && (double.TryParse(expression.ToString(), out _) || bool.TryParse(expression.ToString(), out _));
        }

        internal static string ResolveUrlInTag(string tag, DotNetNuke.Entities.Portals.PortalSettings portalSettings)
        {
            return ResolveUrlInTag(tag: tag, defaultPortalAlias: portalSettings?.DefaultPortalAlias, sslEnabled: portalSettings?.SSLEnabled ?? true);
        }

        internal static string ResolveUrlInTag(string tag, string defaultPortalAlias, bool sslEnabled = true)
        {
            const string linkRegex = "(href|src)=\"(/[^\"]*?)\"";
            var matches = Regex.Matches(tag, linkRegex, RegexOptions.Multiline | RegexOptions.IgnoreCase);
            foreach (Match match in matches)
            {
                tag = tag.Replace(match.Value, $"{match.Groups[1].Value}=\"{ResolveUrl(url: match.Groups[2].Value, defaultPortalAlias: defaultPortalAlias, sslEnabled: sslEnabled)}\"");
            }

            return tag;
        }

        /// <summary>Gets the URL suitable for an image, which must NOT contain culture/language and needs to properly handle child portals.</summary>
        /// <param name="imageUrl">The "FileUrl" for an image.</param>
        /// <param name="portalSettings">The portal settings.</param>
        /// <returns>A Url to the image.</returns>
        internal static string GetImageUrl(string imageUrl, DotNetNuke.Entities.Portals.PortalSettings portalSettings)
        {
            return GetImageUrl(imageUrl: imageUrl, defaultPortalAlias: portalSettings?.DefaultPortalAlias, cultureCode: portalSettings?.CultureCode, portalSettings.SSLEnabled);
        }

        /// <summary>Gets the URL suitable for an image, which must NOT contain culture/language and needs to properly handle child portals.</summary>
        /// <param name="imageUrl">The "FileUrl" for an image.</param>
        /// <param name="defaultPortalAlias">The default portal alias.</param>
        /// <param name="cultureCode">Portal culture code, e.g. en-US.</param>
        /// <param name="sslEnabled">Boolean if SSL enabled.</param>
        /// <returns>A Url to the image.</returns>
        internal static string GetImageUrl(string imageUrl, string defaultPortalAlias, string cultureCode, bool sslEnabled = true)
        {
            if (imageUrl.StartsWith("/", StringComparison.InvariantCultureIgnoreCase))
            {
                imageUrl = imageUrl.Substring(1);
            }

            var http_https = sslEnabled ? "https://" : "http://";
            return RemoveCultureFromUrl($"{http_https}{GetHostNameAndPortFromPortalAlias(defaultPortalAlias)}/{imageUrl}", cultureCode);
        }

        /// <summary>Gets the hostname portion of the default portal alias.</summary>
        /// <param name="portalSettings">The portal settings.</param>
        /// <returns>Resolves the host name portion of the default portal alias for the specified portal.</returns>
        internal static string GetHostNameFromPortalAlias(DotNetNuke.Entities.Portals.PortalSettings portalSettings)
        {
            return GetHostNameAndPortFromPortalAlias(portalSettings.DefaultPortalAlias);
        }

        /// <summary>Gets the hostname portion of the default portal alias.</summary>
        /// <param name="defaultPortalAlias">Default Portal Alias.</param>
        /// <returns>Resolves the host name portion of the default portal alias for the specified portal.</returns>
        internal static string GetHostNameAndPortFromPortalAlias(string defaultPortalAlias)
        {
            var uri = new UriBuilder($"https://{defaultPortalAlias}").Uri;
            return uri.IsDefaultPort ? uri.Host : $"{uri.Host}:{uri.Port}";
        }

        internal static string ResolveUrl(string url,  DotNetNuke.Entities.Portals.PortalSettings portalSettings)
        {
            return ResolveUrl(url: url, defaultPortalAlias: portalSettings?.DefaultPortalAlias, sslEnabled: portalSettings?.SSLEnabled ?? true);
        }

        internal static string ResolveUrl(string url, string defaultPortalAlias, bool sslEnabled = true)
        {
            var link = string.Empty;
            if (url.StartsWith("/", StringComparison.InvariantCultureIgnoreCase))
            {
                link = url;
            }
            else
            {
                var uriBuilder = new UriBuilder(url);
                var pathAndQuery = $"{uriBuilder.Path}{uriBuilder.Query}";
                link = pathAndQuery;
            }

            if (defaultPortalAlias.Contains("/"))
            {
                var subDomain = defaultPortalAlias.Substring(defaultPortalAlias.IndexOf("/", StringComparison.InvariantCultureIgnoreCase));
                if (link.StartsWith(subDomain, StringComparison.InvariantCultureIgnoreCase))
                {
                    link = link.Substring(subDomain.Length);
                }
            }

            var domain = DotNetNuke.Common.Globals.AddHTTP(defaultPortalAlias);
            url = url.Replace(url, $"{domain}{link}");

            if (sslEnabled && url.StartsWith("http://"))
            {
                url = url.Replace("http://", "https://");
            }
            else if (!sslEnabled && url.StartsWith("https://"))
            {
                url = url.Replace("https://", "http://");
            }

            return url;
        }

        internal static string RemoveCultureFromUrl(string url, string cultureCode)
        {
            if (!string.IsNullOrEmpty(cultureCode) && url.ToLowerInvariant().Contains($"/{cultureCode?.ToLowerInvariant()}/"))
            {
                url = url.ToLowerInvariant().Replace($"/{cultureCode.ToLowerInvariant()}/", "/");
            }

            return url;
        }

        internal static string RemoveCultureFromUrl(string url, DotNetNuke.Entities.Portals.PortalSettings portalSettings)
        {
            return RemoveCultureFromUrl(url: url, cultureCode: portalSettings?.CultureCode);
        }

        internal static string GetSha256Hash(string input)
        {
            using (var sha256Hash = SHA256.Create())
            {
                var inputBytes = Encoding.UTF8.GetBytes(input);
                var hashBytes = sha256Hash.ComputeHash(inputBytes);
                var sb = new StringBuilder();
                foreach (var b in hashBytes)
                {
                    sb.Append(b.ToString("x2"));
                }

                return sb.ToString();
            }
        }

        internal static bool CanUserPostHTML(DotNetNuke.Modules.ActiveForums.Entities.ForumInfo forumInfo, DotNetNuke.Modules.ActiveForums.Entities.ForumUserInfo forumUserInfo)
        {
            return forumInfo.FeatureSettings.AllowHTML && IsHtmlPermitted(forumInfo, forumUserInfo, UserIsTrusted(forumInfo, forumUserInfo), DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(forumInfo.Security.ModerateRoleIds, forumUserInfo.UserRoleIds));

        }

        internal static bool UserIsTrusted(DotNetNuke.Modules.ActiveForums.Entities.ForumInfo forumInfo, DotNetNuke.Modules.ActiveForums.Entities.ForumUserInfo forumUserInfo)
        {
            return IsTrusted((int)forumInfo.FeatureSettings.DefaultTrustValue, forumUserInfo.TrustLevel, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(forumInfo.Security.TrustRoleIds, forumUserInfo.UserRoleIds));
        }

        internal static bool IsHtmlPermitted(DotNetNuke.Modules.ActiveForums.Entities.ForumInfo forumInfo, DotNetNuke.Modules.ActiveForums.Entities.ForumUserInfo forumUserInfo, bool userIsTrusted, bool userIsModerator)
        {
            if (forumInfo.FeatureSettings.EditorPermittedUsers == HTMLPermittedUsers.AllUsers)
            {
                return true;
            }

            if (forumInfo.FeatureSettings.EditorPermittedUsers == HTMLPermittedUsers.AuthenticatedUsers && forumUserInfo.IsAuthenticated)
            {
                return true;
            }

            if (forumInfo.FeatureSettings.EditorPermittedUsers == HTMLPermittedUsers.TrustedUsers && userIsTrusted)
            {
                return true;
            }

            if (forumInfo.FeatureSettings.EditorPermittedUsers == HTMLPermittedUsers.Moderators && userIsModerator)
            {
                return true;
            }

            if (forumInfo.FeatureSettings.EditorPermittedUsers == HTMLPermittedUsers.Administrators && ModulePermissionController.HasModulePermission(forumInfo.ModuleInfo.ModulePermissions, "EDIT"))
            {
                return true;
            }

            return false;
        }

        internal static bool UseCkEditor4WithForumsPlugins(Entities.ForumInfo forumInfo, ForumUserInfo forumUserInfo, bool allowHTML)
        {
            if (allowHTML)
            {
                if (forumInfo.FeatureSettings.EditorType.Equals(EditorType.DNNCKEDITOR4PLUSFORUMSPLUGINS))
                {
                    var editorProvider = ProviderConfiguration.GetProviderConfiguration("htmlEditor");
                    if (editorProvider != null && !string.IsNullOrEmpty(editorProvider.DefaultProvider) && (editorProvider.DefaultProvider.Contains("CKHtmlEditorProvider") || editorProvider.DefaultProvider.Contains("DNNConnect.CKE")))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        internal static bool UseTipTapEditor(Entities.ForumInfo forumInfo, ForumUserInfo forumUserInfo, bool allowHTML)
        {
            if (allowHTML)
            {
                if (forumInfo.FeatureSettings.EditorType.Equals(EditorType.FORUMSTIPTAPEDITOR))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
