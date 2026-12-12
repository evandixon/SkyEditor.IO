using SkyEditor.IO.Binary;
using System;
using System.IO;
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
    }
}
