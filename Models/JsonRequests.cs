using System.ComponentModel.DataAnnotations;

namespace KSM.Presentation.Models
{
    /// <summary>A wrapped forum request from the forum pages.</summary>
    public sealed record ForumRequest
    {
        [Required]
        public ForumRequestData ForumModel { get; init; }
    }

    /// <summary>The fields submitted for a forum post, comment, like, or deletion.</summary>
    public sealed record ForumRequestData
    {
        public int UserId { get; init; }
        public int FromUserId { get; init; }
        public string Subject { get; init; }
        public int ForumId { get; init; }
        public int LastpostId { get; init; }
        public int ForumType { get; init; }
        public int GameMarketId { get; init; }
        public string LatestComment { get; init; }
        public int LikeCount { get; init; }

        public ForumModel ToModel() => new ForumModel
        {
            UserId = UserId,
            FromUserId = FromUserId,
            Subject = Subject,
            ForumId = ForumId,
            LastpostId = LastpostId,
            ForumType = ForumType,
            GameMarketId = GameMarketId,
            LatestComment = LatestComment,
            LikeCount = LikeCount
        };
    }

    /// <summary>A wrapped market-result request.</summary>
    public sealed record ResultMenuRequest
    {
        [Required]
        public ResultMenuModel ResultMenuModel { get; init; }
    }

    /// <summary>A wrapped free-game request.</summary>
    public sealed record FreeGameRequest
    {
        [Required]
        public FreeGameRequestData MenuModel { get; init; }
    }

    /// <summary>Free-game values submitted by the dashboard.</summary>
    public sealed record FreeGameRequestData
    {
        public int Id { get; init; }
        public string Open { get; init; }
        public string Jodi { get; init; }
        public string Panna { get; init; }
        public int MenuId { get; init; }
        public string FreeGameMenuDate { get; init; }
    }

    /// <summary>A wrapped chart or market request.</summary>
    public sealed record GameRequest
    {
        [Required]
        public GameModel GameModel { get; init; }
    }

    /// <summary>A wrapped social-links request.</summary>
    public sealed record SocialLinksRequest
    {
        [Required]
        public SocialLink Model { get; init; }
    }

    /// <summary>A wrapped request to delete chat history.</summary>
    public sealed record DeleteChatHistoryRequest
    {
        [Required]
        public DeleteChatHistoryRequestData Model { get; init; }
    }

    /// <summary>The forum and cutoff date submitted for chat-history deletion.</summary>
    public sealed record DeleteChatHistoryRequestData
    {
        public int Id { get; init; }
        public string SelectedDate { get; init; }
    }

    /// <summary>A request to send an OTP to a mobile number.</summary>
    public sealed record SendOtpRequest
    {
        [Required]
        public string MobileNumber { get; init; }
    }

    /// <summary>A request to record OTP verification.</summary>
    public sealed record VerifyOtpRequest
    {
        [Required]
        public string MobileNumber { get; init; }
        [Required]
        public string Otp { get; init; }
    }

    /// <summary>A request identifying a user.</summary>
    public sealed record UserIdRequest
    {
        [Range(1, int.MaxValue)]
        public int UserId { get; init; }
    }

    /// <summary>A request to save a client's selected markets.</summary>
    public sealed record ClientMarketsRequest
    {
        [Required]
        public string SelectedMarketList { get; init; }
        [Range(1, int.MaxValue)]
        public int ClientUserId { get; init; }
    }

    /// <summary>A request to change a user's password.</summary>
    public sealed record UserPasswordRequest
    {
        [Range(1, int.MaxValue)]
        public int UserId { get; init; }
        [Required]
        public string NewUserName { get; init; }
    }

    /// <summary>A request identifying a market to delete.</summary>
    public sealed record MarketIdRequest
    {
        [Range(1, int.MaxValue)]
        public int MarketId { get; init; }
    }

    /// <summary>Pagination and filtering for expert forum posts.</summary>
    public sealed record BestForumSearchRequest
    {
        public int PageNo { get; init; }
        public bool ShowOriginal { get; init; }
        public int UserId { get; init; }
        public string SearchString { get; init; } = "";
    }
}
