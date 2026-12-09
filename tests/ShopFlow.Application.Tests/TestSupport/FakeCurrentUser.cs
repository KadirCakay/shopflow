using NSubstitute;
using ShopFlow.Application.Common.Exceptions;
using ShopFlow.Application.Common.Interfaces;

namespace ShopFlow.Application.Tests.TestSupport;

internal static class FakeCurrentUser
{
    public static ICurrentUser For(Guid userId)
    {
        var user = Substitute.For<ICurrentUser>();
        user.UserId.Returns(userId);
        user.IsAuthenticated.Returns(true);
        user.RequiredUserId.Returns(userId);
        user.Email.Returns("ada@test.local");
        user.FullName.Returns("Ada Lovelace");
        return user;
    }

    public static ICurrentUser Anonymous()
    {
        var user = Substitute.For<ICurrentUser>();
        user.RequiredUserId.Returns(_ => throw new UnauthorizedException("Authentication is required."));
        return user;
    }
}
