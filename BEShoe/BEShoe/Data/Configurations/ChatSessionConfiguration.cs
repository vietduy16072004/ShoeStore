using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class ChatSessionConfiguration : IEntityTypeConfiguration<ChatSession>
    {
        public void Configure(EntityTypeBuilder<ChatSession> builder)
        {
            builder.HasKey(session => session.SessionId);

            builder.Property(session => session.StartedAt)
                .IsRequired();

            builder.Property(session => session.LastMessageAt)
                .IsRequired();

            builder.Property(session => session.IsBotActive)
                .IsRequired();

            builder.Property(session => session.IsActive)
                .IsRequired();

            builder.HasOne(session => session.AppUser)
                .WithMany()
                .HasForeignKey(session => session.User_Id)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasIndex(session => session.LastMessageAt);
            builder.HasIndex(session => new { session.User_Id, session.IsActive });
        }
    }
}
