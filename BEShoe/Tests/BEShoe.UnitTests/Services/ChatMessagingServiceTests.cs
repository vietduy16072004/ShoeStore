using BEShoe.Interfaces.Chat;
using BEShoe.Models;
using BEShoe.Services.Chat;
using BEShoe.UnitTests.TestHelpers;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace BEShoe.UnitTests.Services;

public class ChatMessagingServiceTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SendMessageAsync_WhenAdminSends_ShouldMarkSessionAsAdminHandling(bool isBotActive)
    {
        await using var database = await SqliteUnitTestDatabase.CreateAsync();
        var session = new ChatSession
        {
            SessionId = Guid.NewGuid(),
            IsBotActive = isBotActive,
            IsActive = true
        };
        database.Context.ChatSessions.Add(session);
        await database.Context.SaveChangesAsync();

        var botOrchestrator = new Mock<IChatBotOrchestrator>();
        var notificationService = new Mock<IChatNotificationService>();
        var messagingService = new ChatMessagingService(
            database.Context,
            botOrchestrator.Object,
            notificationService.Object);

        await messagingService.SendMessageAsync(
            session.SessionId,
            "Admin",
            "Nhân viên đã tiếp nhận phiên chat.",
            currentUserId: null,
            canManageChat: true);

        var storedSession = await database.Context.ChatSessions
            .AsNoTracking()
            .SingleAsync(item => item.SessionId == session.SessionId);
        var storedMessage = await database.Context.ChatMessages
            .AsNoTracking()
            .SingleAsync(item => item.SessionId == session.SessionId);
        var sessionDto = (await new ChatService(database.Context).GetAllSessionsAsync()).Single();

        storedSession.IsBotActive.Should().BeFalse();
        storedMessage.SenderType.Should().Be("Admin");
        sessionDto.IsAdminHandling.Should().BeTrue();
        botOrchestrator.Verify(
            service => service.ProcessCustomerMessageAsync(It.IsAny<Guid>(), It.IsAny<string>()),
            Times.Never);
        notificationService.Verify(
            service => service.SendMessageToSessionAsync(session.SessionId, "Admin", It.IsAny<string>()),
            Times.Once);
    }
}
