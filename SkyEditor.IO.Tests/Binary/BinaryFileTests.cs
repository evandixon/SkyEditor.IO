using SkyEditor.IO.Binary;
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace SkyEditor.IO.Tests.Binary
{
    public class BinaryFileTests
    {
        private class TrackingMemoryStream : MemoryStream
        {
            public TrackingMemoryStream(byte[] buffer) : base(buffer)
            {
            }

            public bool IsDisposed { get; private set; }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    IsDisposed = true;
                }
                base.Dispose(disposing);
            }
        }

        [Fact]
        public void Filename_CanBeSetAfterConstruction()
        {
            using var stream = new MemoryStream(new byte[] { 1, 2, 3, 4 });
            using var file = new BinaryFile(stream);
            file.Filename = "file.sav";

            Assert.Equal("file.sav", file.Filename);
            Assert.Equal(4, file.Length);
        }

        [Fact]
        public void StreamConstructor_DoesntOwnStreamByDefault()
        {
            var stream = new TrackingMemoryStream(new byte[] { 1, 2, 3 });
            var file = new BinaryFile(stream);
            file.Dispose();

            Assert.False(stream.IsDisposed);
        }

        [Fact]
        public void StreamConstructor_WhenOwnsStreamTrue_DisposesStream()
        {
            var stream = new TrackingMemoryStream(new byte[] { 1, 2, 3 });
            var file = new BinaryFile(stream, ownsStream: true);
            file.Dispose();

            Assert.True(stream.IsDisposed);
        }

        [Fact]
        public void StreamConstructor_WhenOwnsStreamFalse_DoesNotDisposeStream()
        {
            using var stream = new TrackingMemoryStream(new byte[] { 1, 2, 3 });
            var file = new BinaryFile(stream, ownsStream: false);
            file.Dispose();

            Assert.False(stream.IsDisposed);
        }

        [Fact]
        public async Task SaveWithoutFileSystem_ThrowsEvenWhenFilenameIsSet()
        {
            using var stream = new MemoryStream(new byte[] { 1, 2, 3 });
            using var file = new BinaryFile(stream) { Filename = "file.sav" };

            await Assert.ThrowsAsync<InvalidOperationException>(() => file.Save());
        }

        [Fact]
        public void ReadNullTerminatedString_WithMaxLength_HandlesNullAndLengthBounds()
        {
            var data = Encoding.ASCII.GetBytes("ABC\0XYZ12345");
            using var file = new BinaryFile(data);

            Assert.Equal("ABC", file.ReadNullTerminatedString(0, 12, Encoding.ASCII));
            Assert.Equal("AB", file.ReadNullTerminatedString(0, 2, Encoding.ASCII));
            Assert.Equal("XYZ12", file.ReadNullTerminatedString(4, 5, Encoding.ASCII));
            Assert.Equal(string.Empty, file.ReadNullTerminatedString(3, 5, Encoding.ASCII));
            Assert.Equal(string.Empty, file.ReadNullTerminatedString(0, 0, Encoding.ASCII));
            Assert.Throws<ArgumentOutOfRangeException>(() => file.ReadNullTerminatedString(0, -1, Encoding.ASCII));

            var unicodeData = Encoding.Unicode.GetBytes("Hi\0World");
            using var unicodeFile = new BinaryFile(unicodeData);
            Assert.Equal("Hi", unicodeFile.ReadNullTerminatedString(0, unicodeData.Length, Encoding.Unicode));
            Assert.Equal("H", unicodeFile.ReadNullTerminatedString(0, 2, Encoding.Unicode));
        }

        [Fact]
        public async Task ReadNullTerminatedStringAsync_WithMaxLength_HandlesNullAndLengthBounds()
        {
            var data = Encoding.ASCII.GetBytes("ABC\0XYZ12345");
            using var file = new BinaryFile(data);

            Assert.Equal("ABC", await file.ReadNullTerminatedStringAsync(0, 12, Encoding.ASCII));
            Assert.Equal("AB", await file.ReadNullTerminatedStringAsync(0, 2, Encoding.ASCII));
            Assert.Equal("XYZ12", await file.ReadNullTerminatedStringAsync(4, 5, Encoding.ASCII));
            Assert.Equal(string.Empty, await file.ReadNullTerminatedStringAsync(3, 5, Encoding.ASCII));
            Assert.Equal(string.Empty, await file.ReadNullTerminatedStringAsync(0, 0, Encoding.ASCII));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => file.ReadNullTerminatedStringAsync(0, -1, Encoding.ASCII));

            var unicodeData = Encoding.Unicode.GetBytes("Hi\0World");
            using var unicodeFile = new BinaryFile(unicodeData);
            Assert.Equal("Hi", await unicodeFile.ReadNullTerminatedStringAsync(0, unicodeData.Length, Encoding.Unicode));
            Assert.Equal("H", await unicodeFile.ReadNullTerminatedStringAsync(0, 2, Encoding.Unicode));
        }

        [Fact]
        public async Task ReadNullTerminatedString_LongStringAcrossChunks_ReadsUntilNull()
        {
            var expected = new string('A', 300);
            var data = Encoding.ASCII.GetBytes(expected + "\0TRAILING");
            using var file = new BinaryFile(data);

            Assert.Equal(expected, file.ReadNullTerminatedString(0, Encoding.ASCII));
            Assert.Equal(expected, await file.ReadNullTerminatedStringAsync(0, Encoding.ASCII));
        }

        [Fact]
        public async Task ReadNullTerminatedUnicodeString_WithAndWithoutMaxLength_ReadsExpectedStrings()
        {
            var unicodeData = Encoding.Unicode.GetBytes("Hello\0World");
            using var file = new BinaryFile(unicodeData);

            Assert.Equal("Hello", file.ReadNullTerminatedUnicodeString(0));
            Assert.Equal("Hello", file.ReadNullTerminatedUnicodeString(0, 10));
            Assert.Equal("Hel", file.ReadNullTerminatedUnicodeString(0, 3));
            Assert.Equal("World", file.ReadNullTerminatedUnicodeString(12, 5));
            Assert.Equal(string.Empty, file.ReadNullTerminatedUnicodeString(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => file.ReadNullTerminatedUnicodeString(0, -1));

            Assert.Equal("Hello", await file.ReadNullTerminatedUnicodeStringAsync(0));
            Assert.Equal("Hello", await file.ReadNullTerminatedUnicodeStringAsync(0, 10));
            Assert.Equal("Hel", await file.ReadNullTerminatedUnicodeStringAsync(0, 3));
            Assert.Equal("World", await file.ReadNullTerminatedUnicodeStringAsync(12, 5));
            Assert.Equal(string.Empty, await file.ReadNullTerminatedUnicodeStringAsync(0, 0));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => file.ReadNullTerminatedUnicodeStringAsync(0, -1));
        }
    }
}
