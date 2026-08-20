using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Models;
using BEShoe.Services.Chat;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.Chat;

public class ChatServiceTests
{
    [Fact]
    public async Task GetOrCreateUserSession_ShouldReuseCurrentActiveSession()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var service = new ChatService(database.Context);

        var first = await service.GetOrCreateUserSessionAsync(user.User_Id);
        var second = await service.GetOrCreateUserSessionAsync(user.User_Id);

        second.SessionId.Should().Be(first.SessionId);
        (await database.Context.ChatSessions.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task StartNewUserSession_ShouldCloseEveryPreviousActiveSession()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var service = new ChatService(database.Context);
        var previous = await service.GetOrCreateUserSessionAsync(user.User_Id);

        var current = await service.StartNewUserSessionAsync(user.User_Id);

        current.SessionId.Should().NotBe(previous.SessionId);
        current.IsActive.Should().BeTrue();
        var oldSession = await database.Context.ChatSessions.FindAsync(previous.SessionId);
        oldSession!.IsActive.Should().BeFalse();
        oldSession.ClosedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task GetMessagesHistory_ShouldEnforceOwnershipAndSortChronologically()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var owner = await TestDataFactory.CreateUserAsync(database);
        var stranger = await TestDataFactory.CreateUserAsync(database);
        var session = new ChatSession { User_Id = owner.User_Id };
        database.Context.ChatSessions.Add(session);
        database.Context.ChatMessages.AddRange(
            new ChatMessage { SessionId = session.SessionId, SenderType = "AI", Content = "second", Timestamp = DateTime.Now.AddMinutes(1) },
            new ChatMessage { SessionId = session.SessionId, SenderType = "Customer", Content = "first", Timestamp = DateTime.Now });
        await database.Context.SaveChangesAsync();
        var service = new ChatService(database.Context);

        var ownerHistory = await service.GetMessagesHistoryAsync(session.SessionId, owner.User_Id, false);
        var strangerHistory = await service.GetMessagesHistoryAsync(session.SessionId, stranger.User_Id, false);
        var adminHistory = await service.GetMessagesHistoryAsync(session.SessionId, stranger.User_Id, true);

        ownerHistory.Success.Should().BeTrue();
        ownerHistory.Messages.Select(message => message.Content).Should().Equal("first", "second");
        strangerHistory.Success.Should().BeFalse();
        strangerHistory.Messages.Should().BeEmpty();
        adminHistory.Success.Should().BeTrue();
    }

    [Fact]
    public async Task GetAllSessions_ShouldExcludeAdminUsersAndDetectAdminHandling()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var customer = await TestDataFactory.CreateUserAsync(database);
        var adminRole = await database.Context.Roles.SingleAsync(role => role.Role_Id == 2);
        var admin = new BEShoe.Models.User
        {
            User_Id = Guid.NewGuid(),
            Username = "chat-admin",
            Password = "test",
            Fullname = "Chat Admin",
            Email = "chat-admin@example.test",
            Role_Id = adminRole.Role_Id
        };
        database.Context.Users.Add(admin);
        var customerSession = new ChatSession { User_Id = customer.User_Id, IsBotActive = false };
        var adminSession = new ChatSession { User_Id = admin.User_Id };
        database.Context.ChatSessions.AddRange(customerSession, adminSession);
        database.Context.ChatMessages.Add(new ChatMessage
        {
            SessionId = customerSession.SessionId,
            SenderType = "Admin",
            Content = "Support response"
        });
        await database.Context.SaveChangesAsync();

        var sessions = (await new ChatService(database.Context).GetAllSessionsAsync()).ToList();

        sessions.Should().ContainSingle();
        sessions[0].SessionId.Should().Be(customerSession.SessionId);
        sessions[0].IsAdminHandling.Should().BeTrue();
    }
}
