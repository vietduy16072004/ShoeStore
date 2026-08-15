using BEShoe.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BEShoe.Data.Configurations
{
    public class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
    {
        public void Configure(EntityTypeBuilder<ChatMessage> builder)
        {
            builder.HasKey(message => message.MessageId);

            builder.Property(message => message.SenderType)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(message => message.Content)
                .IsRequired();

            builder.Property(message => message.Timestamp)
                .IsRequired();

            builder.HasOne(message => message.ChatSession)
                .WithMany(session => session.Messages)
                .HasForeignKey(message => message.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(message => new { message.SessionId, message.Timestamp });
        }
    }
}
