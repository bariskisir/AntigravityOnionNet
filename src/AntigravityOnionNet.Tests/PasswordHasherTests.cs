using AntigravityOnionNet.Application.Helpers;

namespace AntigravityOnionNet.Tests
{
    public class PasswordHasherTests
    {
        [Fact]
        public void HashPassword_ShouldReturnDifferentHashAndSalt()
        {
            // Act
            var (hash1, salt1) = PasswordHasher.HashPassword("password123");
            var (hash2, salt2) = PasswordHasher.HashPassword("password123");

            // Assert — different salt means different hash each time
            Assert.NotEqual(salt1, salt2);
            Assert.NotEqual(hash1, hash2);
        }

        [Fact]
        public void VerifyPassword_WithCorrectPassword_ShouldReturnTrue()
        {
            // Arrange
            var (hash, salt) = PasswordHasher.HashPassword("CorrectPassword");

            // Act
            var result = PasswordHasher.VerifyPassword("CorrectPassword", hash, salt);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void VerifyPassword_WithWrongPassword_ShouldReturnFalse()
        {
            // Arrange
            var (hash, salt) = PasswordHasher.HashPassword("CorrectPassword");

            // Act
            var result = PasswordHasher.VerifyPassword("WrongPassword", hash, salt);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public void HashToken_ShouldReturnConsistentHash()
        {
            // Act
            var hash1 = PasswordHasher.HashToken("mytoken");
            var hash2 = PasswordHasher.HashToken("mytoken");

            // Assert — SHA256 is deterministic
            Assert.Equal(hash1, hash2);
        }

        [Fact]
        public void HashToken_DifferentTokens_ShouldReturnDifferentHashes()
        {
            // Act
            var hash1 = PasswordHasher.HashToken("token1");
            var hash2 = PasswordHasher.HashToken("token2");

            // Assert
            Assert.NotEqual(hash1, hash2);
        }
    }
}
