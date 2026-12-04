using System.IO;

namespace InstaLike.Web.Tests
{
    /// <summary>
    /// Pictures embedded from the Assets folder into the test assembly.
    /// </summary>
    internal static class TestPictures
    {
        /// <summary>
        /// A real JPEG photo.
        /// </summary>
        public static byte[] GrumpyCat { get; } = ReadTestPicture("grumpy_cat.jpg");

        /// <summary>
        /// A 200 × 100 JPEG, red in its top-left quarter and blue elsewhere, useful
        /// for testing image orientation.
        /// </summary>
        public static byte[] RedTopLeft { get; } = ReadTestPicture("red_top_left.jpg");

        /// <summary>
        /// A fully transparent 100 × 100 PNG.
        /// </summary>
        public static byte[] Transparent { get; } = ReadTestPicture("transparent.png");

        private static byte[] ReadTestPicture(string fileName)
        {
            using var resource = typeof(TestPictures).Assembly.GetManifestResourceStream(fileName)
                ?? throw new FileNotFoundException("The picture is not embedded in the test assembly.", fileName);
            using var content = new MemoryStream();
            resource.CopyTo(content);

            return content.ToArray();
        }
    }
}
