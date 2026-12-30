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

namespace DotNetNuke.Modules.ActiveForums.Entities
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Web.UI.WebControls;

    using DotNetNuke.Collections;
    using DotNetNuke.ComponentModel.DataAnnotations;
    using DotNetNuke.Modules.ActiveForums.Extensions;
    using DotNetNuke.Modules.ActiveForums.Helpers;
    using DotNetNuke.Modules.ActiveForums.Services.Cache;
    using DotNetNuke.Modules.ActiveForums.ViewModels;
    using DotNetNuke.Services.Tokens;

    [TableName("communityforums_Topics")]
    [PrimaryKey("TopicId", AutoIncrement = true)]
    public class TopicInfo : DotNetNuke.Modules.ActiveForums.Entities.IPostInfo
    {
        [IgnoreColumn]
        public class Category
        {
            public int id;
            public string name;
            public bool selected;

            [IgnoreColumn]
            public Category(int id, string name, bool selected)
            {
                this.id = id;
                this.name = name;
                this.selected = selected;
            }
        }

        private List<Category> categories;

        [IgnoreColumn] private string cacheKeyTemplate => CacheKeys.TopicInfo;

        private DotNetNuke.Modules.ActiveForums.Entities.ContentInfo contentInfo;
        private DotNetNuke.Modules.ActiveForums.Entities.ForumInfo forumInfo;
        private DotNetNuke.Modules.ActiveForums.Entities.ReplyInfo lastReply;
        private DotNetNuke.Modules.ActiveForums.Entities.AuthorInfo author;
        private DotNetNuke.Modules.ActiveForums.Entities.AuthorInfo lastReplyAuthor;
        private int forumId = -1;
        private string tags = string.Empty;
        private string selectedcategories;
        private int? subscriberCount;
        private int? likeCount;
        private int? lastReplyId;

        public int TopicId { get; set; }

        [IgnoreColumn]
        public bool IsTopic => true;

        [IgnoreColumn]
        public bool IsReply => false;

        [IgnoreColumn]
        public int ReplyId => 0;

        [IgnoreColumn]
        public int PostId => this.TopicId;

        [IgnoreColumn]
        public Uri RequestUri { get; set; }

        [IgnoreColumn]
        public string RawUrl { get; set; }

        [IgnoreColumn]
        public int ForumId
        {
            get
            {
                // TODO : clean this up to use DAL2
                if (this.forumId < 1 && this.TopicId > 0)
                {
                    this.forumId = Controllers.ForumController.Forum_GetByTopicId(this.ModuleId, this.TopicId);
                    this.Forum = DotNetNuke.Modules.ActiveForums.Controllers.ForumController.Instance.GetById(this.ModuleId, this.forumId);
                    this.UpdateCache();
                }

                return this.forumId;
            }
            set => this.forumId = value;
        }

        [IgnoreColumn]
        public int PortalId { get; set; }

        [IgnoreColumn]
        public int ModuleId { get; set; }

        public int ContentId { get; set; }

        public int ViewCount { get; set; }

        public int ReplyCount { get; set; }

        public bool IsLocked { get; set; }

        public bool IsPinned { get; set; }

        public string TopicIcon { get; set; }

        public int StatusId { get; set; }

        [IgnoreColumn]
        public string SearchScoreDisplay { get; set; } = string.Empty;

        [IgnoreColumn]
        public float SearchScore { get; set; } = 0;

        [IgnoreColumn]
        public string StatusCaption
        {
            get
            {
                switch (this.StatusId)
                {
                    case -1:
                        return string.Empty;
                    case 0:
                        return Utilities.GetSharedResource("[RESX:Informative]");
                    case 1:
                        return Utilities.GetSharedResource("[RESX:NotResolved]");
                    case 3:
                        return Utilities.GetSharedResource("[RESX:Resolved]");
                    default:
                        return string.Empty;
                }
            }
        }

        public bool IsApproved { get; set; }

        public bool IsRejected { get; set; }

        public bool IsDeleted { get; set; }

        public bool IsAnnounce { get; set; }

        public bool IsArchived { get; set; }

        public DateTime? AnnounceStart { get; set; }

        public DateTime? AnnounceEnd { get; set; }

        public TopicTypes TopicType { get; set; }

        public int Priority { get; set; } = 0;

        [ColumnName("URL")]
        public string TopicUrl { get; set; } = string.Empty;

        [IgnoreColumn]
        public string Subject => this.Content.Subject;

        [IgnoreColumn]
        public string Summary => this.Content.Summary;

        [IgnoreColumn]
        public string URL => !string.IsNullOrEmpty(this.TopicUrl) && !string.IsNullOrEmpty(this.ForumURL)
            ? this.ForumURL + this.TopicUrl
            : string.Empty;

        [IgnoreColumn]
        public string ForumURL => !string.IsNullOrEmpty(this.Forum.PrefixURL) && !string.IsNullOrEmpty(this.TopicUrl)
            ? "/" + this.Forum.PrefixURL + "/"
            : string.Empty;

        public int PrevTopic { get; set; }

        public int NextTopic { get; set; }

        [IgnoreColumn]
        public List<TopicPropertyInfo> TopicProperties { get; set; }

        [IgnoreColumn]
        public int? LastReplyId
        {
            get
            {
                if (this.lastReplyId.HasValue)
                {
                    return this.lastReplyId;
                }

                var forumTopic = DotNetNuke.Modules.ActiveForums.Controllers.ForumTopicController.Instance.GetByTopicId(this.ModuleId, this.TopicId);
                if (forumTopic != null && forumTopic.LastReplyId.HasValue)
                {
                    this.lastReplyId = forumTopic.LastReplyId;
                }
                else
                {
                    this.lastReplyId = 0;
                }

                this.UpdateCache();
                return this.lastReplyId;
            }
            set => this.lastReplyId = value;
        }

        [IgnoreColumn]
        public int Rating { get; set; }

        [IgnoreColumn]
        public TopicInfo Topic => this;

        public TopicInfo GetTopic()
        {
            return this;
        }

        [IgnoreColumn]
        public int SubscriberCount
        {
            get
            {
                if (this.subscriberCount == null)
                {
                    this.subscriberCount =
                        new DotNetNuke.Modules.ActiveForums.Controllers.SubscriptionController().Count(
                            this.PortalId,
                            this.ModuleId,
                            this.ForumId,
                            this.TopicId);
                    this.UpdateCache();
                }

                return (int)this.subscriberCount;
            }
        }

        [IgnoreColumn]
        public int LikeCount
        {
            get
            {
                if (this.likeCount == null)
                {
                    this.likeCount = DotNetNuke.Modules.ActiveForums.Controllers.LikeController.Instance.Count(this.ModuleId, this.ContentId);
                    this.UpdateCache();
                }

                return (int)this.likeCount;
            }
        }

        public bool IsLikedByUser(ForumUserInfo forumUser)
        {
            return DotNetNuke.Modules.ActiveForums.Controllers.LikeController.Instance.GetLikedByUser(this.PortalId, this.ModuleId, forumUser.UserId, this.ContentId);
        }

        [IgnoreColumn]
        public ContentInfo Content
        {
            get
            {
                if (this.contentInfo == null)
                {
                    this.contentInfo = this.GetContent();
                    this.UpdateCache();
                }

                return this.contentInfo;
            }

            set => this.contentInfo = value;
        }

        internal ContentInfo GetContent()
        {
            return this.contentInfo = DotNetNuke.Modules.ActiveForums.Controllers.ContentController.Instance.GetById(this.ModuleId, this.ContentId);
        }

        internal ReplyInfo GetLastReply()
        {
            if (this.lastReplyId.HasValue && this.lastReplyId > 0)
            {
                this.lastReply = DotNetNuke.Modules.ActiveForums.Controllers.ReplyController.Instance.GetById(this.ModuleId, replyId: (int)this.lastReplyId, topic: this);
                if (this.lastReply != null)
                {
                    // Break circular reference: inject this topic into the reply
                    // so ReplyInfo.Topic does not trigger another TopicController.GetById call
                    this.lastReply.Topic = this;
                }
            }

            return this.lastReply;
        }

        [IgnoreColumn]
        public ForumInfo Forum
        {
            get
            {
                if (this.forumInfo == null)
                {
                    this.forumInfo = DotNetNuke.Modules.ActiveForums.Controllers.ForumController.Instance.GetById(this.ModuleId, this.ForumId);
                    this.UpdateCache();
                }

                return this.forumInfo;
            }
            set => this.forumInfo = value;
        }

        [IgnoreColumn]
        public AuthorInfo Author
        {
            get
            {
                if (this.author == null)
                {
                    this.author = this.GetAuthor(this.PortalId, this.ModuleId, this.Content.AuthorId);
                    this.UpdateCache();
                }

                return this.author;
            }
            set => this.author = value;
        }

        [IgnoreColumn]
        public ReplyInfo LastReply
        {
            get
            {
                if (this.lastReply == null && this.lastReplyId.HasValue && this.lastReplyId > 0)
                {
                    this.GetLastReply();
                    this.UpdateCache();
                }

                return this.lastReply;
            }

            set => this.lastReply = value;
        }

        [IgnoreColumn]
        public AuthorInfo LastReplyAuthor
        {

            get
            {
                if (this.lastReplyAuthor == null)
                {
                    if (this.LastReply == null)
                    {
                        this.lastReplyAuthor = null;
                    }
                    else
                    {
                        this.lastReplyAuthor = this.GetAuthor(this.PortalId, this.ModuleId, this.LastReply.Content.AuthorId);
                    }

                    this.UpdateCache();
                }

                return this.lastReplyAuthor;
            }
            set => this.lastReplyAuthor = value;
        }

        [IgnoreColumn]
        internal AuthorInfo GetAuthor(int portalId, int moduleId, int authorId)
        {
            return new AuthorInfo(portalId, moduleId, authorId);
        }

        [IgnoreColumn]
        public string Tags
        {
            get
            {
                if (string.IsNullOrEmpty(this.tags))
                {
                    this.tags = string.Join(",", DotNetNuke.Modules.ActiveForums.Controllers.TopicTagController.Instance.GetForTopic(this.TopicId).Select(t => t.Tag.TagName));
                    if (string.IsNullOrEmpty(this.tags))
                    {
                        this.tags = string.Empty;
                    }

                    this.UpdateCache();
                }

                return this.tags;
            }
        }

        [IgnoreColumn]
        public IEnumerable<Category> Categories
        {
            // TODO: Clean this up
            get
            {
                if (this.categories == null)
                {
                    this.categories = DotNetNuke.Modules.ActiveForums.Controllers.CategoryController.Instance
                        .Find("WHERE ForumId IN (-1,@0) OR ForumGroupid IN (-1,@1)", this.ForumId, this.Forum.ForumGroupId).ToList()
                        .Select(c => new Category(c.CategoryId, c.CategoryName, false)).ToList();
                    var topicCategoryIds = Controllers.TopicCategoryController.Instance.GetForTopic(this.TopicId).ToList().Select(t => t.CategoryId);
                    topicCategoryIds.ForEach(tc =>
                        this.categories.Where(c => c.id == tc).ForEach(c => c.selected = true));
                    this.UpdateCache();
                }

                return this.categories;
            }
        }

        [IgnoreColumn]
        public IEnumerable<Category> SelectedCategories => this.Categories.Where(c => c.selected).ToList();

        [IgnoreColumn]
        public string SelectedCategoriesAsString
        {
            get => this.selectedcategories ?? (this.selectedcategories = string.Join(";", this.SelectedCategories.Select(c => c.id.ToString())));
            set => this.selectedcategories = value;
        }

        [IgnoreColumn]
        internal Enums.TopicStatus GetTopicStatusForUser(ForumUserInfo forumUser)
        {
            if (!Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ViewRoleIds, forumUser?.UserRoleIds))
            {
                return Enums.TopicStatus.Forbidden;
            }

            try
            {
                if (forumUser?.UserId == -1)
                {
                    return Enums.TopicStatus.Unread;
                }

                if (this.TopicId > forumUser?.GetLastTopicRead(this))
                {
                    return Enums.TopicStatus.New;
                }

                if (forumUser != null && forumUser.GetIsTopicRead(this))
                {
                    return Enums.TopicStatus.Read;
                }

                return Enums.TopicStatus.Unread;
            }
            catch
            {
                /* this is to handle some limited unit testing without retrieving data */
                return Enums.TopicStatus.Unread;
            }
        }

        public Enums.PostStatus GetPostStatusForUser(ForumUserInfo forumUser)
        {
            switch (this.GetTopicStatusForUser(forumUser))
            {
                case Enums.TopicStatus.Forbidden:
                    {
                        return Enums.PostStatus.Forbidden;
                    }

                case Enums.TopicStatus.New:
                    {
                        return Enums.PostStatus.New;
                    }

                case Enums.TopicStatus.Unread:
                    {
                        return Enums.PostStatus.Unread;
                    }

                case Enums.TopicStatus.Read:
                    {
                        return Enums.PostStatus.Read;
                    }

                default:
                    {
                        return Enums.PostStatus.Unread;
                    }
            }
        }

        internal string GetTopicStatusCss(ForumUserInfo forumUser)
        {
            string css;
            switch (this.GetTopicStatusForUser(forumUser))
            {
                case Enums.TopicStatus.Forbidden:
                    {
                        css = "dcf-topicstatus-no-access";
                        break;
                    }

                case Enums.TopicStatus.New:
                    {
                        css = "dcf-topicstatus-new";
                        break;
                    }

                case Enums.TopicStatus.Unread:
                    {
                        css = "dcf-topicstatus-unread";
                        break;
                    }

                case Enums.TopicStatus.Read:
                    {
                        css = "dcf-topicstatus-read";
                        break;
                    }

                default:
                    {
                        css = "dcf-topicstatus-unread";
                        break;
                    }
            }

            if (this.Author?.AuthorId == forumUser?.UserId)
            {
                css += " dcf-topicstatus-authored";
            }

            return css;
        }

        internal string GetTopicStatusIconCss(ForumUserInfo forumUser)
        {
            switch (this.GetTopicStatusForUser(forumUser))
            {
                case Enums.TopicStatus.Unread:
                    {
                        return "fa fa-file-o fa-2x fa-red";
                    }

                default:
                    {
                        return "fa fa-file-o fa-2x fa-grey";
                    }
            }
        }

        public string GetPostStatusCss(ForumUserInfo forumUser)
        {
            string css;
            switch (this.GetPostStatusForUser(forumUser))
            {
                case Enums.PostStatus.Forbidden:
                    {
                        css = "dcf-poststatus-no-access";
                        break;
                    }

                case Enums.PostStatus.New:
                    {
                        css = "dcf-poststatus-new";
                        break;
                    }

                case Enums.PostStatus.Unread:
                    {
                        css = "dcf-poststatus-unread";
                        break;
                    }

                case Enums.PostStatus.Read:
                    {
                        css = "dcf-poststatus-read";
                        break;
                    }

                default:
                    {
                        css = "dcf-poststatus-unread";
                        break;
                    }
            }

            if (this.Author?.AuthorId == forumUser?.UserId)
            {
                css += " dcf-poststatus-authored";
            }

            return css;
        }

        [IgnoreColumn]
        public bool RunningInViewer
        {
            get
            {
                var portalSettings = new DotNetNuke.Modules.ActiveForums.Helpers.PortalSettingsHelper().GetPortalSettings();
                if (portalSettings == null)
                {
                    portalSettings = this.Forum.PortalSettings;
                }

                return portalSettings.ActiveTab != null && portalSettings.ActiveTab.Modules.Cast<DotNetNuke.Entities.Modules.ModuleInfo>().Any(
                    m => m.ModuleDefinition.DefinitionName.Equals(Globals.ModuleFriendlyName + " Viewer", StringComparison.OrdinalIgnoreCase) ||
                    m.ModuleDefinition.DefinitionName.Equals(Globals.ModuleName + " Viewer", StringComparison.OrdinalIgnoreCase));
            }
        }

        [IgnoreColumn]
        public int ForumsOrViewerModuleId
        {
            get
            {
                if (!this.RunningInViewer)
                {
                    return this.ModuleId;
                }

                if (this.Forum.PortalSettings.ActiveTab != null)
                {
                    foreach (DotNetNuke.Entities.Modules.ModuleInfo module in this.Forum.PortalSettings.ActiveTab.Modules.Cast<DotNetNuke.Entities.Modules.ModuleInfo>().Where(m => m.ModuleDefinition.DefinitionName.Equals(Globals.ModuleFriendlyName + " Viewer", StringComparison.OrdinalIgnoreCase) || m.ModuleDefinition.DefinitionName.Equals(Globals.ModuleName + " Viewer", StringComparison.OrdinalIgnoreCase)))
                    {
                        return module.ModuleID;
                    }
                }

                return DotNetNuke.Common.Utilities.Null.NullInteger;
            }
        }

        /// <inheritdoc/>
        [IgnoreColumn]
        public CacheLevel Cacheability => CacheLevel.notCacheable;

        /// <inheritdoc/>
        [IgnoreColumn]
        public string GetProperty(string propertyName, string format, System.Globalization.CultureInfo formatProvider, DotNetNuke.Entities.Users.UserInfo accessingUser, Scope accessLevel, ref bool propertyNotFound)
        {
            if (this.Forum?.PortalSettings == null || this.Forum?.Security == null || string.IsNullOrWhiteSpace(propertyName))
            {
                propertyNotFound = true;
                return string.Empty;
            }

            if (!DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ReadRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser)))
            {
                propertyNotFound = true;
                return string.Empty;
            }

            // replace any embedded tokens in format string
            if (format.Contains("["))
            {
                var tokenReplacer = new Services.Tokens.TokenReplacer(this.Forum.PortalSettings, Controllers.ForumUserController.Instance.GetByUserId(accessingUser.PortalID, this.ModuleId, accessingUser.UserID), this, this.RequestUri, this.RawUrl)
                {
                    AccessingUser = accessingUser,
                };
                format = tokenReplacer.ReplaceEmbeddedTokens(format);
            }

            int length = -1;
            if (propertyName.Contains(":"))
            {
                var splitPropertyName = propertyName.Split(':');
                propertyName = splitPropertyName[0];
                length = Utilities.SafeConvertInt(splitPropertyName[1], -1);
            }

            propertyName = propertyName.ToLowerInvariant();
            try
            {
                switch (propertyName)
                {
                    case "postid":
                        return PropertyAccess.FormatString(this.PostId.ToString(), format);
                    case "topicid":
                        return PropertyAccess.FormatString(this.TopicId.ToString(), format);
                    case "contentid":
                        return PropertyAccess.FormatString(this.ContentId.ToString(), format);
                    case "forumid":
                        return PropertyAccess.FormatString(this.ForumId.ToString(), format);
                    case "subject":
                        {
                            string sPollImage = (this.Topic.TopicType == TopicTypes.Poll ? DotNetNuke.Modules.ActiveForums.Services.Tokens.TokenReplacer.GetTokenFormatString("[POLLIMAGE]", this.Forum.PortalSettings, accessingUser.Profile.PreferredLocale) : string.Empty);
                            return PropertyAccess.FormatString(Utilities.EncodeBrackets(length > 0 && this.Subject.Length > length ? string.Concat(Utilities.EncodeAngleBrackets(Utilities.StripHTMLTag(this.Subject)).Replace("[", "&#91").Replace("]", "&#93"), "...") : Utilities.EncodeAngleBrackets(Utilities.StripHTMLTag(this.Subject)).Replace("[", "&#91").Replace("]", "&#93") + sPollImage), format);
                        }

                    case "subjectlink":
                        {
                            string sPollImage = (this.Topic.TopicType == TopicTypes.Poll ? DotNetNuke.Modules.ActiveForums.Services.Tokens.TokenReplacer.GetTokenFormatString("[POLLIMAGE]", this.Forum.PortalSettings, accessingUser.Profile.PreferredLocale) : string.Empty);
                            return PropertyAccess.FormatString(this.GetLink(), format) + sPollImage;
                        }

                    case "lastreadurl":
                        {
                            int? userLastReplyRead = Controllers.ForumUserController.Instance.GetByUserId(accessingUser.PortalID, this.ModuleId, accessingUser.UserID).GetLastReplyRead(this);
                            if (userLastReplyRead.HasValue && userLastReplyRead > 0)
                            {
                                var lastReplyRead = DotNetNuke.Modules.ActiveForums.Controllers.ReplyController.Instance.GetById(moduleId: this.ModuleId, replyId: (int)userLastReplyRead, topic: this);
                                return PropertyAccess.FormatString(lastReplyRead?.GetLink(), format);
                            }

                            return string.Empty;
                        }

                    case "lastreplyurl":
                        if (this.LastReply != null)
                        {
                            return PropertyAccess.FormatString(this.LastReply?.GetLink(), format);
                        }

                        return string.Empty;


                    case "lastposturl":
                        if (this.LastReply != null)
                        {
                            return PropertyAccess.FormatString(this.LastReply?.GetLink(), format);
                        }
                        else
                        {
                            return PropertyAccess.FormatString(this.GetLink(), format);
                        }

                    case "bodytitle":
                        return PropertyAccess.FormatString(Utilities.EncodeBrackets(GetTopicTitle(this.Content.Body)), format);
                    case "summary":
                        return PropertyAccess.FormatString(
                            Utilities.EncodeBrackets(
                            !string.IsNullOrEmpty(this.Summary)
                            ? length > 0 && this.Summary.Length > length ? this.Summary.Substring(0, length) : this.Summary
                            : length > 0 && this.Content.Body.Length > length ? this.Content.Body.Substring(0, length) : this.Content.Body), format);
                    case "body":
                        return PropertyAccess.FormatString(Utilities.EncodeBrackets(Utilities.EncodeCodeBlocks(length > 0 && this.Content.Body.Length > length ? this.Content.Body.Substring(0, length) : this.Content.Body)), format);
                    case "lastreplyid":
                        return PropertyAccess.FormatString(this.LastReplyId.ToString(), format);
                    case "replycount":
                        return PropertyAccess.FormatString(this.ReplyCount.ToString(), format);
                    case "viewcount":
                        return PropertyAccess.FormatString(this.ViewCount.ToString(), format);
                    case "subscribercount":
                        return PropertyAccess.FormatString(this.SubscriberCount.ToString(), format);
                    case "isliked":
                        {
                            var forumUser = DotNetNuke.Modules.ActiveForums.Controllers.ForumUserController.Instance.GetByUserId(accessingUser.PortalID, this.ModuleId, accessingUser.UserID);
                            return !this.Forum.FeatureSettings.AllowLikes ? string.Empty : PropertyAccess.FormatString(this.IsLikedByUser(forumUser) ? true.ToString() : string.Empty, format);
                        }

                    case "likecount":
                        return !this.Forum.FeatureSettings.AllowLikes ? string.Empty : PropertyAccess.FormatString(this.LikeCount.ToString(), format);
                    case "likeonclick":
                        {
                            var bReply = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ReplyRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (this.Forum.FeatureSettings.AllowLikes)
                            {
                                return PropertyAccess.FormatString(bReply ? $"amaf_likePost({this.Forum.ForumsOrViewerModuleId},{this.Forum.ForumID},{this.ContentId})" : string.Empty, format);
                            }
                        }

                        return string.Empty;
                    case "searchscore":
                        return PropertyAccess.FormatString(this.SearchScore.ToString(), format);
                    case "searchscoredisplay":
                        return PropertyAccess.FormatString(!string.IsNullOrEmpty(this.SearchScoreDisplay) ? this.SearchScoreDisplay : this.SearchScore.ToString(), format);
                    case "status":
                        {
                            var bRead = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ReadRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bEdit = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.EditRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (((bRead && this.Content.AuthorId == accessingUser.UserID) || (bModerate && bEdit)) & this.StatusId >= 0)
                            {
                                return PropertyAccess.FormatString(this.StatusCaption, format);
                            }

                            return string.Empty;
                        }

                    case "statusid":
                        return PropertyAccess.FormatString(this.StatusId.ToString(), format);
                    case "previoustopic":
                        return PropertyAccess.FormatString(this.PrevTopic.ToString(), format);
                    case "previoustopiclink":
                        if (this.PrevTopic != 0)
                        {
                            var prevTopic = DotNetNuke.Modules.ActiveForums.Controllers.TopicController.Instance.GetById(this.ModuleId, this.PrevTopic, this.Forum);
                            return PropertyAccess.FormatString(prevTopic.GetLink(), format);
                        }

                        return string.Empty;
                    case "nexttopic":
                        return PropertyAccess.FormatString(this.NextTopic.ToString(), format);
                    case "nexttopiclink":
                        if (this.NextTopic != 0)
                        {
                            var nextTopic = DotNetNuke.Modules.ActiveForums.Controllers.TopicController.Instance.GetById(this.ModuleId, this.NextTopic, this.Forum);
                            return PropertyAccess.FormatString(nextTopic.GetLink(), format);
                        }

                        return string.Empty;
                    case "rating":
                        return this.Rating < 1 ? string.Empty : PropertyAccess.FormatString(this.Rating.ToString(), format);
                    case "url":
                        return PropertyAccess.FormatString(this.URL, format);
                    case "topicurl":
                        return PropertyAccess.FormatString(this.TopicUrl, format);
                    case "forumurl":
                        return PropertyAccess.FormatString(this.ForumURL, format);
                    case "link":
                        {
                            string subject = Utilities.StripHTMLTag(System.Net.WebUtility.HtmlDecode(this.Subject)).Replace("\"", string.Empty).Replace("#", string.Empty).Replace("%", string.Empty).Replace("+", string.Empty);
                            string sBodyTitle = GetTopicTitle(this.Content.Body);
                            var slink = "<a title=\"" + sBodyTitle + "\" href=\"" + this.GetLink() + "\">" + subject + "</a>";

                            return PropertyAccess.FormatString(slink, format);
                        }

                    case "likeslink":
                        {
                            if (this.Forum.FeatureSettings.AllowLikes)
                            {
                                string linkUrl = new ControlUtils().BuildUrl(
                                    this.Forum.PortalSettings.PortalId,
                                    tabId: this.GetTabId(),
                                    moduleId: this.Forum.ModuleId,
                                    groupPrefix: this.Forum.ForumGroup.PrefixURL,
                                    forumPrefix: this.Forum.PrefixURL,
                                    forumGroupId: this.Forum.ForumGroupId,
                                    forumID: this.Forum.ForumID,
                                    topicId: this.TopicId,
                                    topicURL: this.TopicUrl,
                                    tagId: -1,
                                    categoryId: -1,
                                    otherPrefix: Views.likes,
                                    pageId: 1,
                                    contentId: this.ContentId,
                                    socialGroupId: this.Forum.SocialGroupId);

                                if (string.IsNullOrEmpty(linkUrl))
                                {
                                    var @params = new List<string>
                                    {
                                        $"{ParamKeys.ViewType}={Views.Grid}", $"{ParamKeys.GridType}={Views.likes}", $"{ParamKeys.ContentId}={this.ContentId}",
                                    };

                                    if (this.Forum.SocialGroupId > 0)
                                    {
                                        @params.Add($"{Literals.GroupId}={this.Forum.SocialGroupId}");
                                    }

                                    linkUrl = Utilities.NavigateURL(this.GetTabId(), string.Empty, @params.ToArray());
                                }

                                return PropertyAccess.FormatString(linkUrl, format);
                            }

                            return string.Empty;
                        }

                    case "lastreplydisplayname":
                        return PropertyAccess.FormatString(this.LastReplyAuthor.DisplayName, format);
                    case "datecreated":
                        return PropertyAccess.FormatString(
                            Utilities.GetUserFormattedDateTime(
                                (DateTime?)this.Content.DateCreated,
                                formatProvider,
                                accessingUser.Profile.PreferredTimeZone.GetUtcOffset(DateTime.UtcNow)),
                            format);
                    case "dateupdated":
                        return PropertyAccess.FormatString(
                            Utilities.GetUserFormattedDateTime(
                                (DateTime?)this.Content.DateUpdated,
                                formatProvider,
                                accessingUser.Profile.PreferredTimeZone.GetUtcOffset(DateTime.UtcNow)),
                            format);
                    case "modipaddress":
                        {
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            return bModerate
                            ? PropertyAccess.FormatString(this.Content.IPAddress, format)
                            : string.Empty;
                        }

                    case "modeditdate":
                        {
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            return bModerate &&
                                   this.Content.DateUpdated != this.Content.DateCreated
                                ? PropertyAccess.FormatString(
                                    Utilities.GetUserFormattedDateTime(
                                        (DateTime?)this.Content.DateUpdated,
                                        formatProvider,
                                        accessingUser.Profile.PreferredTimeZone.GetUtcOffset(DateTime.UtcNow)),
                                    format)
                                : string.Empty;
                        }

                    case "lastpostdate":
                        return this.LastReply?.Content != null
                            ? PropertyAccess.FormatString(
                                Utilities.GetUserFormattedDateTime(
                                    (DateTime?)this.LastReply.Content.DateCreated,
                                    formatProvider,
                                    accessingUser.Profile.PreferredTimeZone.GetUtcOffset(DateTime.UtcNow)),
                                format)
                            : PropertyAccess.FormatString(
                                Utilities.GetUserFormattedDateTime(
                                    (DateTime?)this.Content.DateCreated,
                                    formatProvider,
                                    accessingUser.Profile.PreferredTimeZone.GetUtcOffset(DateTime.UtcNow)),
                                format);
                    case "editdate":
                        return PropertyAccess.FormatString(
                            Utilities.GetUserFormattedDateTime(
                                (DateTime?)this.Content.DateUpdated,
                                formatProvider,
                                accessingUser.Profile.PreferredTimeZone.GetUtcOffset(DateTime.UtcNow)),
                            format);
                    case "authorid":
                        return PropertyAccess.FormatString(this.Content.AuthorId.ToString(), format);
                    case "authorname":
                        return PropertyAccess.FormatString(this.Content.AuthorName, format);
                    case "authordisplaynamelink":
                        {
                            var forumUser = DotNetNuke.Modules.ActiveForums.Controllers.ForumUserController.Instance.GetByUserId(accessingUser.PortalID, this.ModuleId, accessingUser.UserID);
                            return PropertyAccess.FormatString(
                                Controllers.ForumUserController.CanLinkToProfile(
                                    this.Forum.PortalSettings,
                                    this.Forum.MainSettings,
                                    this.ModuleId,
                                    forumUser,
                                    this.Author.ForumUser)
                                    ? Utilities.NavigateURL(
                                        this.Forum.PortalSettings.UserTabId,
                                        string.Empty,
                                        $"userId={this.Content.AuthorId}")
                                    : string.Empty,
                                format);
                        }

                    case "authordisplayname":
                        {
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            return PropertyAccess.FormatString(
                            string.IsNullOrEmpty(this.Author?.DisplayName)
                                ? this.Content.AuthorName
                                : Controllers.ForumUserController.GetDisplayName(
                                        this.Forum.PortalSettings,
                                        this.Forum.MainSettings,
                                        bModerate,
                                        accessingUser.IsAdmin || accessingUser.IsSuperUser,
                                        this.Author.AuthorId,
                                        this.Author.Username,
                                        this.Author.FirstName,
                                        this.Author.LastName,
                                        this.Author.DisplayName).Replace("&amp;#", "&#")
                                    .Replace("Anonymous", this.Content.AuthorName),
                            format);
                        }

                    case "authorfirstname":
                        return PropertyAccess.FormatString(
                            string.IsNullOrEmpty(this.Author?.FirstName)
                                ? this.Content.AuthorName
                                : this.Author.FirstName,
                            format);
                    case "authorlastname":
                        return PropertyAccess.FormatString(
                            string.IsNullOrEmpty(this.Author?.LastName)
                                ? this.Content.AuthorName
                                : this.Author.LastName,
                            format);
                    case "authoremail":
                        return PropertyAccess.FormatString(string.IsNullOrEmpty(this.Author?.Email) ? string.Empty : this.Author.Email.ToString(), format);
                    case "lastreplyauthorid":
                        return PropertyAccess.FormatString(this.LastReply?.Author?.AuthorId.ToString(), format);
                    case "lastreplyauthorname":
                        return PropertyAccess.FormatString(
                            string.IsNullOrEmpty(this.LastReply?.Content?.AuthorName)
                                ? string.Empty
                                : this.LastReply?.Content?.AuthorName,
                            format);
                    case "lastreplyauthordisplayname":
                        return PropertyAccess.FormatString(
                            string.IsNullOrEmpty(this.LastReply?.Author?.DisplayName)
                                ? this.LastReply?.Content?.AuthorName
                                : this.LastReply?.Author?.DisplayName,
                            format);
                    case "lastreplyauthorfirstname":
                        return PropertyAccess.FormatString(
                            string.IsNullOrEmpty(this.LastReply?.Author?.FirstName)
                                ? this.LastReply?.Content?.AuthorName
                                : this.LastReply?.Author?.FirstName,
                            format);
                    case "lastreplyauthorlastname":
                        return PropertyAccess.FormatString(
                            string.IsNullOrEmpty(this.LastReply?.Author?.LastName)
                                ? this.LastReply?.Content?.AuthorName
                                : this.LastReply?.Author?.LastName,
                            format);
                    case "lastreplyauthoremail":
                        return this.LastReplyId > 0
                            ? PropertyAccess.FormatString(this.LastReply?.Author?.Email, format)
                            : string.Empty;
                    case "lastpostsubject":
                        {
                            var forumUser = DotNetNuke.Modules.ActiveForums.Controllers.ForumUserController.Instance.GetByUserId(accessingUser.PortalID, this.ModuleId, accessingUser.UserID);
                            int PageSize = this.Forum.MainSettings.PageSize;
                            if (forumUser.UserId > 0)
                            {
                                PageSize = forumUser.PrefPageSize;
                            }

                            if (PageSize < 5)
                            {
                                PageSize = 10;
                            }

                            return PropertyAccess.FormatString(
                                    this.LastReplyId > 0
                                    ? Utilities.GetLastPostSubject(this.ReplyId, this.TopicId, this.ForumId, this.GetTabId(), this.Content.Subject, length, pageSize: PageSize, replyCount: this.ReplyCount, canRead: true)
                                    : Utilities.GetLastPostSubject(this.TopicId, this.TopicId, this.ForumId, this.GetTabId(), this.Content.Subject, length, pageSize: PageSize, replyCount: this.ReplyCount, canRead: true),
                                    format);
                        }

                    case "lastpostauthordisplaynamelink":
                        {
                            var forumUser = DotNetNuke.Modules.ActiveForums.Controllers.ForumUserController.Instance.GetByUserId(accessingUser.PortalID, this.ModuleId, accessingUser.UserID);
                            return PropertyAccess.FormatString(
                                this.LastReplyId > 0 && this.LastReply?.Author?.AuthorId > 0
                                    ? Controllers.ForumUserController.CanLinkToProfile(
                                        this.Forum.PortalSettings,
                                        this.Forum.MainSettings,
                                        this.ModuleId,
                                        forumUser,
                                        this.LastReply?.Author?.ForumUser)
                                        ? Utilities.NavigateURL(
                                            this.Forum.PortalSettings.UserTabId,
                                            string.Empty,
                                            $"userId={this.LastReply?.Author?.AuthorId}")
                                        : string.Empty
                                    : Controllers.ForumUserController.CanLinkToProfile(
                                        this.Forum.PortalSettings,
                                        this.Forum.MainSettings,
                                        this.ModuleId,
                                        forumUser,
                                        this.Author.ForumUser)
                                        ? Utilities.NavigateURL(
                                            this.Forum.PortalSettings.UserTabId,
                                            string.Empty,
                                            $"userId={this.Content?.AuthorId}")
                                        : string.Empty,
                                format);
                        }

                    case "lastpostauthordisplayname":
                        {
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            return PropertyAccess.FormatString(
                                this.LastReplyId > 0
                                    ? this.LastReply.Author.AuthorId > 0
                                        ? Controllers.ForumUserController.GetDisplayName(
                                                this.Forum.PortalSettings,
                                                this.Forum.MainSettings,
                                                bModerate,
                                                accessingUser.IsAdmin || accessingUser.IsSuperUser,
                                                this.LastReply.Author.AuthorId,
                                                this.LastReply.Author.Username,
                                                this.LastReply.Author.FirstName,
                                                this.LastReply.Author.LastName,
                                                this.LastReply.Author.DisplayName).Replace("&amp;#", "&#")
                                            .Replace("Anonymous", this.LastReply.Content.AuthorName)
                                        : this.LastReply.Content.AuthorName
                                    : this.Author.AuthorId > 0
                                        ? Controllers.ForumUserController.GetDisplayName(
                                                this.Forum.PortalSettings,
                                                this.Forum.MainSettings,
                                                bModerate,
                                                accessingUser.IsAdmin || accessingUser.IsSuperUser,
                                                this.Author.AuthorId,
                                                this.Author.Username,
                                                this.Author.FirstName,
                                                this.Author.LastName,
                                                this.Author.DisplayName).Replace("&amp;#", "&#")
                                            .Replace("Anonymous", this.Content.AuthorName)
                                        : this.Content.AuthorName,
                                format);
                        }

                    case "statuscssclass":
                        {
                            var forumUser = DotNetNuke.Modules.ActiveForums.Controllers.ForumUserController.Instance.GetByUserId(accessingUser.PortalID, this.ModuleId, accessingUser.UserID);
                            return PropertyAccess.FormatString(
                                this.GetPostStatusCss(forumUser),
                                format);
                        }

                    case "posticoncss":
                        {
                            var forumUser = DotNetNuke.Modules.ActiveForums.Controllers.ForumUserController.Instance.GetByUserId(accessingUser.PortalID, this.ModuleId, accessingUser.UserID);
                            return PropertyAccess.FormatString(
                                this.GetTopicStatusIconCss(forumUser),
                                format);
                        }

                    case "posticon":
                        {
                            var forumUser = DotNetNuke.Modules.ActiveForums.Controllers.ForumUserController.Instance.GetByUserId(accessingUser.PortalID, this.ModuleId, accessingUser.UserID);
                            return PropertyAccess.FormatString(
                                this.GetTopicStatusIconCss(forumUser),
                                format);
                        }

                    case "iconpinned":
                        return this.IsPinned
                            ? PropertyAccess.FormatString(this.TopicId.ToString(), format)
                            : string.Empty;
                    case "iconunpinned":
                        return !this.IsPinned
                            ? PropertyAccess.FormatString(this.TopicId.ToString(), format)
                            : string.Empty;
                    case "iconlocked":
                        return this.IsLocked
                            ? PropertyAccess.FormatString(this.TopicId.ToString(), format)
                            : string.Empty;
                    case "iconunlocked":
                        return !this.IsLocked
                            ? PropertyAccess.FormatString(this.TopicId.ToString(), format)
                            : string.Empty;
                    case "selectedanswer": /* this applies only to replies not original topic */
                        return string.Empty;
                    case "actioneditonclick":
                        {
                            var bEdit = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.EditRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (bEdit &&
                                (bModerate ||
                                 ((this.Author.AuthorId == accessingUser.UserID) && (this.Forum.MainSettings.EditInterval == 0 || DateTime.UtcNow.Subtract(this.Content.DateCreated).TotalMinutes > this.Forum.MainSettings.EditInterval))))
                            {
                                var @params = new List<string>()
                                {
                                    $"{ParamKeys.ViewType}={Views.Post}",
                                    $"{ParamKeys.Action}={PostActions.TopicEdit}",
                                    $"{ParamKeys.ForumId}={this.ForumId}",
                                    $"{ParamKeys.TopicId}={this.TopicId}",
                                    $"{ParamKeys.PostId}={this.PostId}",
                                };
                                if (this.Forum.SocialGroupId > 0)
                                {
                                    @params.Add($"{Literals.GroupId}={this.Forum.SocialGroupId}");
                                }

                                return PropertyAccess.FormatString(
                                    Utilities.NavigateURL(this.GetTabId(), string.Empty, @params.ToArray()),
                                    format);
                            }

                            return string.Empty;
                        }

                    case "actionreplyonclick":
                        {
                            var forumUser = DotNetNuke.Modules.ActiveForums.Controllers.ForumUserController.Instance.GetByUserId(accessingUser.PortalID, this.ModuleId, accessingUser.UserID);
                            var bReply = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ReplyRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bTrust = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.TrustRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (bReply &&
                                (bTrust ||
                                 bModerate ||
                                 ((!this.Topic.IsLocked) &&
                                  (this.Forum.FeatureSettings.ReplyPostCount <= 0 || forumUser.PostCount >= this.Forum.FeatureSettings.ReplyPostCount))))
                            {
                                var @params = new List<string>()
                                {
                                    $"{ParamKeys.ViewType}={Views.Post}",
                                    $"{ParamKeys.Action}={PostActions.Reply}",
                                    $"{ParamKeys.ForumId}={this.ForumId}",
                                    $"{ParamKeys.TopicId}={this.TopicId}",
                                    $"{ParamKeys.ReplyId}={this.PostId}",
                                };
                                if (this.Forum.SocialGroupId > 0)
                                {
                                    @params.Add($"{Literals.GroupId}={this.Forum.SocialGroupId}");
                                }

                                return PropertyAccess.FormatString(
                                    Utilities.NavigateURL(this.GetTabId(), string.Empty, @params.ToArray()),
                                    format);
                            }

                            return string.Empty;
                        }

                    case "actionquoteonclick":
                        {
                            var forumUser = DotNetNuke.Modules.ActiveForums.Controllers.ForumUserController.Instance.GetByUserId(accessingUser.PortalID, this.ModuleId, accessingUser.UserID);
                            var bReply = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ReplyRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bTrust = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.TrustRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (bReply &&
                                (bTrust ||
                                 bModerate ||
                                 ((!this.Topic.IsLocked) &&
                                  (this.Forum.FeatureSettings.ReplyPostCount <= 0 || forumUser.PostCount >= this.Forum.FeatureSettings.ReplyPostCount))))
                            {
                                var @params = new List<string>()
                                {
                                    $"{ParamKeys.ViewType}={Views.Post}",
                                    $"{ParamKeys.Action}={PostActions.Reply}",
                                    $"{ParamKeys.ForumId}={this.ForumId}",
                                    $"{ParamKeys.TopicId}={this.TopicId}",
                                    $"{ParamKeys.QuoteId}={this.PostId}",
                                };
                                if (this.Forum.SocialGroupId > 0)
                                {
                                    @params.Add($"{Literals.GroupId}={this.Forum.SocialGroupId}");
                                }

                                return PropertyAccess.FormatString(
                                    Utilities.NavigateURL(this.GetTabId(), string.Empty, @params.ToArray()),
                                    format);
                            }

                            return string.Empty;
                        }

                    case "actionquickeditonclick":
                        {
                            var bEdit = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.EditRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (bEdit &&
                                (bModerate ||
                                 ((this.Author.AuthorId == accessingUser.UserID) && (this.Forum.MainSettings.EditInterval == 0 || DateTime.UtcNow.Subtract(this.Content.DateCreated).TotalMinutes > this.Forum.MainSettings.EditInterval))))
                            {
                                return PropertyAccess.FormatString(
                                    $"amaf_quickEdit({this.ForumsOrViewerModuleId},{this.ForumId},{this.TopicId});",
                                    format);
                            }

                            return string.Empty;
                        }

                    case "actiondeleteonclick":
                        {
                            var bDelete = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.DeleteRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (bDelete && (bModerate ||
                                            (this.Author.AuthorId == accessingUser.UserID && !this.Topic.IsLocked)))
                            {
                                return PropertyAccess.FormatString(
                                    $"amaf_topicDel({this.ForumsOrViewerModuleId},{this.ForumId},{this.TopicId});",
                                    format);
                            }

                            return string.Empty;
                        }

                    case "actionmoveonclick":
                        {
                            var bMove = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.MoveRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (bMove && (bModerate ||
                                          this.Author.AuthorId == accessingUser.UserID))
                            {
                                return PropertyAccess.FormatString(
                                    $"javascript:amaf_openMove({this.ForumsOrViewerModuleId},{this.ForumId},{this.TopicId});",
                                    format);
                            }

                            return string.Empty;
                        }

                    case "actionlockonclick":
                        {
                            var bLock = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.LockRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (!this.IsLocked && bLock && (bModerate || this.Author.AuthorId == accessingUser.UserID))
                            {
                                return PropertyAccess.FormatString(
                                    $"javascript:if(confirm('[RESX:Confirm:Lock]')){{amaf_Lock({this.ForumsOrViewerModuleId},{this.ForumId},{this.TopicId});}};",
                                    format);
                            }

                            return string.Empty;
                        }

                    case "actionunlockonclick":
                        {
                            var bLock = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.LockRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (this.IsLocked && bLock && (bModerate ||
                                                           this.Author.AuthorId == accessingUser.UserID))
                            {
                                return PropertyAccess.FormatString(
                                    $"javascript:if(confirm('[RESX:Confirm:UnLock]')){{amaf_Lock({this.ForumsOrViewerModuleId},{this.ForumId},{this.TopicId});}};",
                                    format);
                            }

                            return string.Empty;
                        }

                    case "actionpinonclick":
                        {
                            var bPin = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.PinRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));

                            if (!this.IsPinned && bPin && (bModerate ||
                                                           this.Author.AuthorId == accessingUser.UserID))
                            {
                                return PropertyAccess.FormatString(
                                    $"javascript:if(confirm('[RESX:Confirm:Pin]')){{amaf_Pin({this.ForumsOrViewerModuleId},{this.ForumId},{this.TopicId});}};",
                                    format);
                            }

                            return string.Empty;
                        }

                    case "actionunpinonclick":
                        {
                            var bPin = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.PinRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            var bModerate = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.ModerateRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (this.IsPinned && bPin && (bModerate ||
                                                          this.Author.AuthorId == accessingUser.UserID))
                            {
                                return PropertyAccess.FormatString(
                                    $"javascript:if(confirm('[RESX:Confirm:UnPin]')){{amaf_Pin({this.ForumsOrViewerModuleId},{this.ForumId},{this.TopicId});}};",
                                    format);
                            }

                            return string.Empty;
                        }

                    case "actionalertonclick":
                        {
                            if (accessingUser.UserID > 0)
                            {
                                var editParams = new List<string>()
                                {
                                    $"{ParamKeys.ViewType}={Views.ModerateReport}",
                                    $"{ParamKeys.ForumId}={this.ForumId}",
                                    $"{ParamKeys.TopicId}={this.TopicId}",
                                    $"{ParamKeys.ReplyId}={this.ReplyId}",
                                };
                                if (this.Forum.SocialGroupId > 0)
                                {
                                    editParams.Add($"{Literals.GroupId}={this.Forum.SocialGroupId}");
                                }

                                return PropertyAccess.FormatString(
                                    Utilities.NavigateURL(this.GetTabId(), string.Empty, editParams.ToArray()),
                                    format);
                            }

                            return string.Empty;
                        }

                    case "actionbanonclick":
                        {
                            // (Note: can't ban yourself or a superuser/admin)
                            var bBan = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.PinRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if ((bBan || accessingUser.IsAdmin || accessingUser.IsSuperUser) &&
                                (this.Author != null) && (this.Author.AuthorId != -1) && (this.Author.AuthorId != accessingUser.UserID) && (!this.Author.ForumUser.IsSuperUser) && (!this.Author.ForumUser.IsAdmin))
                            {
                                var @params = new List<string>()
                                {
                                    $"{ParamKeys.ViewType}={Views.ModerateBan}",
                                    $"{ParamKeys.ForumId}={this.ForumId}",
                                    $"{ParamKeys.TopicId}={this.TopicId}",
                                    $"{ParamKeys.ReplyId}={this.ReplyId}",
                                    $"{ParamKeys.AuthorId}={this.Author.AuthorId}",
                                };

                                return PropertyAccess.FormatString(
                                    Utilities.NavigateURL(this.GetTabId(), string.Empty, @params.ToArray()),
                                    format);
                            }

                            return string.Empty;
                        }

                    case "actionmarkansweronclick": /* this applies only to replies not original topic */
                        {
                                return string.Empty;
                        }

                    case "subscribed":
                        {
                            var bSubscribe = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.SubscribeRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (bSubscribe && !this.IsLocked)
                            {
                                return PropertyAccess.FormatString(
                                    new DotNetNuke.Modules.ActiveForums.Controllers.SubscriptionController().Subscribed(portalId: this.Forum.PortalSettings.PortalId, moduleId: this.ModuleId, userId: accessingUser.UserID, forumId: this.ForumId, topicId: this.TopicId)
                                        ? "true"
                                        : "false",
                                    format);
                            }

                            return string.Empty; 
                        }

                    case "subscribe-unsubscribe-label":
                        {
                            var bSubscribe = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.SubscribeRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (bSubscribe && !this.IsLocked)
                            {
                                return PropertyAccess.FormatString(
                                    !new DotNetNuke.Modules.ActiveForums.Controllers.SubscriptionController().Subscribed(portalId: this.Forum.PortalSettings.PortalId, moduleId: this.ModuleId, userId: accessingUser.UserID, forumId: this.ForumId, topicId: this.TopicId)
                                        ? Utilities.GetSharedResource("[RESX:Subscribe]")
                                        : Utilities.GetSharedResource("[RESX:Unsubscribe]"),
                                    format);
                            }

                            return string.Empty;
                        }

                    case "subscribe-unsubscribe-cssclass":
                        {
                            var bSubscribe = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.SubscribeRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (bSubscribe && !this.IsLocked)
                            {
                                return PropertyAccess.FormatString(
                                    !new DotNetNuke.Modules.ActiveForums.Controllers.SubscriptionController().Subscribed(portalId: this.Forum.PortalSettings.PortalId, moduleId: this.ModuleId, userId: accessingUser.UserID, forumId: this.ForumId, topicId: this.TopicId)
                                        ? "dnnPrimaryAction"
                                        : "dnnSecondaryAction",
                                    format);
                            }

                            return string.Empty;
                        }

                    case "subscribeonclick":
                        {
                            var bSubscribe = DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.HasRequiredPerm(this.Forum.Security.SubscribeRoleIds, DotNetNuke.Modules.ActiveForums.Controllers.PermissionController.GetUsersRoleIds(this.Forum.PortalSettings, accessingUser));
                            if (bSubscribe && !this.IsLocked)
                            {
                                return PropertyAccess.FormatString($"javascript:amaf_topicSubscribe({this.ForumsOrViewerModuleId},{this.ForumId},{this.TopicId});", format);
                            }

                            return string.Empty;
                        }
                    }
            }
            catch (Exception ex)
            {
                DotNetNuke.Modules.ActiveForums.Exceptions.LogException(ex);
                DotNetNuke.Modules.ActiveForums.Exceptions.LogException(new ArgumentException(string.Format(Utilities.GetSharedResource("[RESX:TokenReplacementException]"), "TopicInfo", this.TopicId, propertyName, format)));
                return string.Empty;
            }

            propertyNotFound = true;
            return string.Empty;
        }

        [IgnoreColumn]
        public string GetLink()
        {
            if (this.Forum == null || this.Forum.PortalSettings == null || this.Forum.PortalSettings.PortalId < 0)
            {
                // Return null or a basic URL if Forum/PortalSettings is unavailable
                return null;
            }

            string link = new ControlUtils().BuildUrl(portalId: this.Forum.PortalSettings.PortalId, tabId: this.GetTabId(), moduleId: this.Forum.ModuleId, groupPrefix: this.Forum.ForumGroup.PrefixURL, forumPrefix: this.Forum.PrefixURL, forumGroupId: this.Forum.ForumGroupId, forumID: this.Forum.ForumID, topicId: this.TopicId, topicURL: this.TopicUrl, tagId: -1, categoryId: -1, otherPrefix: string.Empty, pageId: 1, contentId: -1, socialGroupId: this.Forum.SocialGroupId);
            if (!string.IsNullOrEmpty(link))
            {
                return link;
            }

            var @params = new List<string>
            {
                $"{ParamKeys.ForumId}={this.ForumId}",
                $"{ParamKeys.TopicId}={this.TopicId}",
                $"{ParamKeys.ViewType}={Views.Topic}",
            };

            if (this.Forum.SocialGroupId > 0)
            {
                @params.Add($"{Literals.GroupId}={this.Forum.SocialGroupId}");
            }

            if (this.LastReplyId > 0)
            {
                @params.Add($"{ParamKeys.ContentJumpId}={this.LastReplyId}");
            }

            if (this.Forum.MainSettings.UseShortUrls)
            {
                @params.Clear();
                @params.Add($"{ParamKeys.ForumId}={this.ForumId}");
                @params.Add($"{ParamKeys.TopicId}={this.TopicId}");
            }

            return Utilities.NavigateURL(this.GetTabId(), string.Empty, @params.ToArray());
        }

        [IgnoreColumn]
        private int GetTabId()
        {
            return this.Forum.GetTabId();
        }

        [IgnoreColumn]
        private static string GetTopicTitle(string body)
        {
            if (!string.IsNullOrEmpty(body))
            {

                body = System.Net.WebUtility.HtmlDecode(body);
                body = body.Replace("<br>", System.Environment.NewLine);
                body = Utilities.StripHTMLTag(body);
                body = body.TruncateWithEllipsis(500);
                body = body.Replace("\"", "'");
                body = body.Replace("?", string.Empty);
                body = body.Replace("+", string.Empty);
                body = body.Replace("%", string.Empty);
                body = body.Replace("#", string.Empty);
                body = body.Replace("@", string.Empty);
                return Utilities.EncodeAngleBrackets(body.Trim());
            }

            return string.Empty;
        }

        internal string GetCacheKey() => string.Format(this.cacheKeyTemplate, this.ModuleId, this.TopicId);

        internal void UpdateCache() => DotNetNuke.Modules.ActiveForums.Services.Cache.ContentCache.Store(this.ModuleId, this.GetCacheKey(), this);
    }
}
