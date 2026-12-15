using System;
using InstaLike.Core.SharedKernel;
using SkiaSharp;

namespace InstaLike.Web.Media
{
    /// <summary>
    /// Converts pictures to JPEG, the format browsers and vision models all accept.
    /// </summary>
    internal static class JpegPicture
    {
        public const string MediaType = "image/jpeg";

        // JPEG images quality. At 85 the loss is hardly visible, and files are far smaller than at 100.
        private const int QualityPercent = 85;

        // Maximum pixels a decode operation can produce: at 4 bytes per pixel, about 200 MB of memory.
        private const long MaxDecodedPixels = 50_000_000;

        private static readonly Error Unsupported =
            Error.Validation("Picture.Unsupported", "The picture format is not supported, or the picture is too large.");

        /// <summary>
        /// Shrinks the picture, when needed, so that its longest side fits in the given size;
        /// smaller pictures keep their size. A picture with an EXIF orientation is turned upright as it says;
        /// its colors are converted to sRGB, transparent areas become white and its metadata is dropped.
        /// </summary>
        public static Result<byte[]> Normalize(byte[] picture, int longestSide)
        {
            using var content = SKData.CreateCopy(picture);
            using var codec = SKCodec.Create(content);
            if (codec is null)
            {
                return Result.Failure<byte[]>(Unsupported);
            }

            var widthAndHeightSwapped = SwapsWidthAndHeight(codec.EncodedOrigin);
            var uprightWidth = widthAndHeightSwapped ? codec.Info.Height : codec.Info.Width;
            var uprightHeight = widthAndHeightSwapped ? codec.Info.Width : codec.Info.Height;
            var scale = Math.Min(1d, (double)longestSide / Math.Max(uprightWidth, uprightHeight));
            var width = Math.Max(1, (int)Math.Round(uprightWidth * scale));
            var height = Math.Max(1, (int)Math.Round(uprightHeight * scale));
            var storedWidth = widthAndHeightSwapped ? height : width;
            var storedHeight = widthAndHeightSwapped ? width : height;

            using var decoded = DecodePictureScaledBy(codec, scale);
            if (decoded is null)
            {
                return Result.Failure<byte[]>(Unsupported);
            }

            using var surface = SKSurface.Create(new SKImageInfo(width, height, SKImageInfo.PlatformColorType, SKAlphaType.Premul, SKColorSpace.CreateSrgb()));
            using var image = SKImage.FromBitmap(decoded);
            surface.Canvas.Clear(SKColors.White);
            TurnUpright(surface.Canvas, codec.EncodedOrigin, width, height);
            surface.Canvas.DrawImage(
                image,
                SKRect.Create(storedWidth, storedHeight),
                new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

            using var resized = surface.Snapshot();
            using var jpeg = resized.Encode(SKEncodedImageFormat.Jpeg, QualityPercent);
            return Result.Ok(jpeg.ToArray());
        }

        /// <summary>
        /// Decodes the picture at the smallest size the format supports that is not below the scale,
        /// so that large JPEG photos never take their full size in memory.
        /// </summary>
        private static SKBitmap? DecodePictureScaledBy(SKCodec codec, double scale)
        {
            var size = codec.GetScaledDimensions((float)scale);
            if ((long)size.Width * size.Height > MaxDecodedPixels)
            {
                return null;
            }

            var colorSpace = codec.Info.ColorSpace ?? SKColorSpace.CreateSrgb();
            return SKBitmap.Decode(codec, new SKImageInfo(size.Width, size.Height, SKImageInfo.PlatformColorType, SKAlphaType.Premul, colorSpace));
        }

        private static bool SwapsWidthAndHeight(SKEncodedOrigin origin) =>
            origin is SKEncodedOrigin.LeftTop
                or SKEncodedOrigin.RightTop
                or SKEncodedOrigin.RightBottom
                or SKEncodedOrigin.LeftBottom;

        /// <summary>
        /// Sets up the canvas so that the stored pixels are drawn upright in a picture of the given size.
        /// </summary>
        /// <remarks>
        /// Each mirror or rotation moves the picture out of the canvas: the translation brings it back.
        /// </remarks>
        private static void TurnUpright(SKCanvas canvas, SKEncodedOrigin origin, int width, int height)
        {
            switch (origin)
            {
                case SKEncodedOrigin.TopRight:
                    canvas.Translate(width, 0);
                    canvas.Scale(-1, 1);
                    break;
                case SKEncodedOrigin.BottomRight:
                    canvas.Translate(width, height);
                    canvas.RotateDegrees(180);
                    break;
                case SKEncodedOrigin.BottomLeft:
                    canvas.Translate(0, height);
                    canvas.Scale(1, -1);
                    break;
                case SKEncodedOrigin.LeftTop:
                    canvas.RotateDegrees(90);
                    canvas.Scale(1, -1);
                    break;
                case SKEncodedOrigin.RightTop:
                    canvas.Translate(width, 0);
                    canvas.RotateDegrees(90);
                    break;
                case SKEncodedOrigin.RightBottom:
                    canvas.Translate(width, height);
                    canvas.RotateDegrees(90);
                    canvas.Scale(-1, 1);
                    break;
                case SKEncodedOrigin.LeftBottom:
                    canvas.Translate(0, height);
                    canvas.RotateDegrees(-90);
                    break;
            }
        }
    }
}
