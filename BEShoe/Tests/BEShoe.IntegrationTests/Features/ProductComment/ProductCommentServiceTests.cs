using BEShoe.DTO;
using BEShoe.IntegrationTests.TestInfrastructure;
using BEShoe.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BEShoe.IntegrationTests.Features.ProductComment;

public class ProductCommentServiceTests
{
    [Fact]
    public async Task AddComment_ShouldPersistUnreadRootComment()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        var service = new ProductCommentService(database.Context);

        var result = await service.AddCommentAsync(user.User_Id, new CommentCreateRequestDto
        {
            Product_Id = catalog.Product.Product_Id,
            Comment = "San pham rat tot"
        });

        result.Success.Should().BeTrue();
        var saved = await database.Context.ProductComments.SingleAsync();
        saved.User_Id.Should().Be(user.User_Id);
        saved.Parent_Id.Should().BeNull();
        saved.IsRead.Should().BeFalse();
    }

    [Fact]
    public async Task AddComment_ShouldRejectUnknownProduct()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var user = await TestDataFactory.CreateUserAsync(database);

        var result = await new ProductCommentService(database.Context).AddCommentAsync(
            user.User_Id,
            new CommentCreateRequestDto { Product_Id = 999, Comment = "No product" });

        result.Success.Should().BeFalse();
        database.Context.ProductComments.Should().BeEmpty();
    }

    [Fact]
    public async Task ReplyComment_ShouldMarkParentReadAndExposeReply()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var customer = await TestDataFactory.CreateUserAsync(database);
        var admin = await TestDataFactory.CreateUserAsync(database);
        admin.Role_Id = 2;
        await database.Context.SaveChangesAsync();
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        var service = new ProductCommentService(database.Context);
        await service.AddCommentAsync(customer.User_Id, new CommentCreateRequestDto
        {
            Product_Id = catalog.Product.Product_Id,
            Comment = "Can tu van size"
        });
        var parentId = await database.Context.ProductComments.Select(x => x.Comment_Id).SingleAsync();

        var result = await service.ReplyCommentAsync(admin.User_Id, new CommentReplyRequestDto
        {
            Parent_Id = parentId,
            Comment = "Shop da tiep nhan"
        });

        result.Success.Should().BeTrue();
        var parent = await database.Context.ProductComments.SingleAsync(x => x.Comment_Id == parentId);
        parent.IsRead.Should().BeTrue();
        var comments = (await service.GetCommentsByProductIdAsync(catalog.Product.Product_Id)).ToList();
        comments.Should().ContainSingle();
        comments[0].Replies.Should().ContainSingle(x => x.Comment == "Shop da tiep nhan");
    }

    [Fact]
    public async Task UnreadSummary_ShouldGroupRootCommentsByProduct()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var firstUser = await TestDataFactory.CreateUserAsync(database);
        var secondUser = await TestDataFactory.CreateUserAsync(database);
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        var service = new ProductCommentService(database.Context);

        await service.AddCommentAsync(firstUser.User_Id, new CommentCreateRequestDto
        {
            Product_Id = catalog.Product.Product_Id,
            Comment = "Comment one"
        });
        await service.AddCommentAsync(secondUser.User_Id, new CommentCreateRequestDto
        {
            Product_Id = catalog.Product.Product_Id,
            Comment = "Comment two"
        });

        (await service.GetUnreadCountAsync()).Should().Be(2);
        var summary = (await service.GetUnreadSummaryAsync()).ToList();
        summary.Should().ContainSingle();
        summary[0].UnreadCount.Should().Be(2);
    }

    [Fact]
    public async Task DeleteComment_ShouldDeleteItsReplies()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var customer = await TestDataFactory.CreateUserAsync(database);
        var admin = await TestDataFactory.CreateUserAsync(database);
        var catalog = await TestDataFactory.CreateCatalogAsync(database);
        var service = new ProductCommentService(database.Context);
        await service.AddCommentAsync(customer.User_Id, new CommentCreateRequestDto
        {
            Product_Id = catalog.Product.Product_Id,
            Comment = "Root"
        });
        var parentId = await database.Context.ProductComments.Select(x => x.Comment_Id).SingleAsync();
        await service.ReplyCommentAsync(admin.User_Id, new CommentReplyRequestDto
        {
            Parent_Id = parentId,
            Comment = "Reply"
        });

        var result = await service.DeleteCommentAsync(parentId);

        result.Success.Should().BeTrue();
        database.Context.ProductComments.Should().BeEmpty();
    }
}
