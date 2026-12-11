namespace CeyizTakip.Core.Models;

public class CoupleMember
{
    public Guid CoupleId { get; set; }
    public Guid UserId { get; set; }
    public MemberRole Role { get; set; }
    public DateTimeOffset JoinedAt { get; set; }
}
