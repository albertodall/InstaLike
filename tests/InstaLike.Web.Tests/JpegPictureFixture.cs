using System.Linq;
using FluentAssertions;
using FluentAssertions.Execution;
using InstaLike.Web.Media;
using SkiaSharp;
using Xunit;

namespace InstaLike.Web.Tests
{
    public sealed class JpegPictureFixture
    {
        [Fact]
        public void Picture_Already_Fitting_In_The_Size_Should_Keep_Its_Size()
        {
            var jpeg = JpegPicture.Normalize(TestPictures.GrumpyCat, 1000);

            using var picture = SKBitmap.Decode(jpeg.Value);
            (picture.Width, picture.Height).Should().Be((700, 933));
        }

        [Fact]
        public void Picture_Larger_Than_The_Size_Should_Be_Shrunk_Keeping_Its_Proportions()
        {
            var jpeg = JpegPicture.Normalize(TestPictures.GrumpyCat, 300);

            using var picture = SKBitmap.Decode(jpeg.Value);
            (picture.Width, picture.Height).Should().Be((225, 300));
        }

        [Fact]
        public void Unsupported_Picture_Should_Return_A_Failure()
        {
            var jpeg = JpegPicture.Normalize([1, 2, 3], 300);

            jpeg.IsFailure.Should().BeTrue();
        }

        [Fact]
        public void Picture_In_Another_Format_Should_Become_A_Jpeg()
        {
            var jpeg = JpegPicture.Normalize(TestPictures.Transparent, 1000);

            using var codec = SKCodec.Create(new SKMemoryStream(jpeg.Value));
            codec.EncodedFormat.Should().Be(SKEncodedImageFormat.Jpeg);
        }

        [Theory]
        [InlineData(1, 200, 100, true, true)]
        [InlineData(2, 200, 100, false, true)]
        [InlineData(3, 200, 100, false, false)]
        [InlineData(4, 200, 100, true, false)]
        [InlineData(5, 100, 200, true, true)]
        [InlineData(6, 100, 200, false, true)]
        [InlineData(7, 100, 200, false, false)]
        [InlineData(8, 100, 200, true, false)]
        public void Picture_Should_Be_Turned_Upright_As_Its_Exif_Orientation_Says(ushort orientation, int width, int height, bool redOnTheLeft, bool redOnTop)
        {
            var stored = WithExifOrientation(TestPictures.RedTopLeft, orientation);

            var jpeg = JpegPicture.Normalize(stored, 1000);

            using var picture = SKBitmap.Decode(jpeg.Value);
            using (new AssertionScope())
            {
                (picture.Width, picture.Height).Should().Be((width, height));
                var pixel = picture.GetPixel(redOnTheLeft ? width / 4 : width * 3 / 4, redOnTop ? height / 4 : height * 3 / 4);
                pixel.Red.Should().BeGreaterThan(200, "the red quarter should be there");
                pixel.Blue.Should().BeLessThan(60, "the red quarter should be there");
            }
        }

        [Fact]
        public void Transparent_Areas_Should_Become_White()
        {
            var jpeg = JpegPicture.Normalize(TestPictures.Transparent, 1000);

            using var picture = SKBitmap.Decode(jpeg.Value);
            var pixel = picture.GetPixel(50, 50);
            new[] { pixel.Red, pixel.Green, pixel.Blue }.Should().OnlyContain(channel => channel > 245);
        }

        /// <summary>
        /// Adds an EXIF segment with only the orientation tag right after the JPEG start marker, as cameras write it.
        /// </summary>
        private static byte[] WithExifOrientation(byte[] jpeg, ushort orientation)
        {
            byte[] exif =
            [
                0xFF, 0xE1, 0x00, 0x22,
                (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0x00, 0x00,
                (byte)'I', (byte)'I', 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00,
                0x01, 0x00,
                0x12, 0x01, 0x03, 0x00, 0x01, 0x00, 0x00, 0x00, (byte)orientation, 0x00, 0x00, 0x00,
                0x00, 0x00, 0x00, 0x00
            ];

            return jpeg.Take(2).Concat(exif).Concat(jpeg.Skip(2)).ToArray();
        }
    }
}
